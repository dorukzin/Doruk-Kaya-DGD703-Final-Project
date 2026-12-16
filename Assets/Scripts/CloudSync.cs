using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

// PlayerPrefs'i SaveSnapshot'a baglar.
public class UnityPrefStore : IPrefStore
{
    public bool HasKey(string key) => PlayerPrefs.HasKey(key);
    public int GetInt(string key) => PlayerPrefs.GetInt(key, 0);
    public string GetString(string key) => PlayerPrefs.GetString(key, "");
    public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
    public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
    public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
}

// Hesap + bulut kaydi (Unity Authentication kullanici adi/sifre + Cloud Save).
// Herkes once anonim oynar. Oyuncu AYARLAR > HESAP'tan kullanici adi ve sifre koyarsa ilerlemesi buluta
// yedeklenir; telefon degistirince ayni bilgilerle girip ilerlemesini geri alir.
// Yedekleme: uygulama arka plana gecince, kapanirken, sahne degisince (en sik 30 saniyede bir) ve satin almadan sonra.
// Yedek sadece telefondan buluta gider; buluttan telefona sadece oyuncu GIRIS YAP dediginde gelir.
public class CloudSync : MonoBehaviour
{
    private const string CloudKey = "progress";
    private const float MinUploadGap = 30f;

    public static event Action Changed;
    public static DateTime? LastBackupUtc { get; private set; }
    public static bool Busy { get; private set; }

    private static CloudSync instance;
    private static float lastUploadTime = -999f;
    private static readonly UnityPrefStore Prefs = new UnityPrefStore();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("CloudSync");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CloudSync>();
        SceneManager.sceneLoaded += (_, _) => RequestBackup();
        Store.Granted += _ => RequestBackup(true);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        Changed = null;
        LastBackupUtc = null;
        Busy = false;
        lastUploadTime = -999f;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) RequestBackup(true);
    }

    private void OnApplicationQuit() => RequestBackup(true);

    // ------------------------------------------------------------ DURUM

    public static string Username
    {
        get
        {
            if (!OnlineService.IsSignedIn) return null;
            string name = AuthenticationService.Instance.PlayerInfo?.Username;
            return string.IsNullOrEmpty(name) ? null : name;
        }
    }

    public static bool HasAccount => Username != null;

    // ------------------------------------------------------------ YEDEKLEME

    public static void RequestBackup(bool force = false)
    {
        if (!HasAccount) return;
        if (!force && Time.realtimeSinceStartup - lastUploadTime < MinUploadGap) return;
        lastUploadTime = Time.realtimeSinceStartup;
        _ = BackupAsync();
    }

    public static async Task<bool> BackupAsync()
    {
        if (!HasAccount) return false;
        try
        {
            PlayerPrefs.Save();
            string text = SaveSnapshot.Capture(Prefs, PuzzleCatalog.Count).Serialize();
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { [CloudKey] = text });
            LastBackupUtc = DateTime.UtcNow;
            Changed?.Invoke();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Cloud] Backup failed: " + e.Message);
            return false;
        }
    }

    private static async Task<SaveSnapshot> LoadCloudAsync()
    {
        Dictionary<string, Item> items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });
        return items.TryGetValue(CloudKey, out Item item) ? SaveSnapshot.Parse(item.Value.GetAsString()) : null;
    }

    // ------------------------------------------------------------ HESAP

    // Kullanici adi 3-20 harf (harf, rakam, . - @ _). Sifre 8-30 karakter; buyuk harf, kucuk harf, rakam ve sembol.
    public static string CheckUsername(string name)
    {
        name = (name ?? "").Trim();
        if (name.Length < 3 || name.Length > 20) return "USERNAME MUST BE 3-20 CHARACTERS";
        foreach (char c in name)
            if (!(char.IsLetterOrDigit(c) && c < 128) && c != '.' && c != '-' && c != '@' && c != '_')
                return "USE ONLY LETTERS, NUMBERS AND . - @ _";
        return null;
    }

    public static string CheckPassword(string password)
    {
        password ??= "";
        if (password.Length < 8 || password.Length > 30) return "PASSWORD MUST BE 8-30 CHARACTERS";
        bool upper = false, lower = false, digit = false, symbol = false;
        foreach (char c in password)
        {
            if (char.IsUpper(c)) upper = true;
            else if (char.IsLower(c)) lower = true;
            else if (char.IsDigit(c)) digit = true;
            else symbol = true;
        }
        return upper && lower && digit && symbol ? null : "PASSWORD NEEDS A-Z, a-z, 0-9 AND A SYMBOL";
    }

    // Bu telefondaki anonim oyuncuya kullanici adi + sifre baglar ve ilk yedegi alir.
    public static async Task<string> CreateAccountAsync(string username, string password)
    {
        username = (username ?? "").Trim();
        string problem = CheckUsername(username) ?? CheckPassword(password);
        if (problem != null) return problem;
        if (Busy) return "PLEASE WAIT";
        if (!await OnlineService.WaitReadyAsync()) return "OFFLINE";
        Busy = true;
        try
        {
            await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
            await AuthenticationService.Instance.GetPlayerInfoAsync();
            await BackupAsync();
            return "ACCOUNT CREATED!";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Cloud] Create account failed: " + e.Message);
            return "THAT USERNAME IS TAKEN";
        }
        finally
        {
            Busy = false;
            Changed?.Invoke();
        }
    }

    // Var olan hesaba girer. Buluttaki ilerleme bu telefondakinin yerine gecer, sonra menu yeniden acilir.
    // Giris olmazsa telefondaki eski (anonim) oyuncuya geri donulur.
    public static async Task<string> SignInAsync(string username, string password)
    {
        username = (username ?? "").Trim();
        if (username.Length == 0 || string.IsNullOrEmpty(password)) return "TYPE YOUR USERNAME AND PASSWORD";
        if (Busy) return "PLEASE WAIT";
        if (!await OnlineService.WaitReadyAsync()) return "OFFLINE";
        Busy = true;
        try
        {
            AuthenticationService.Instance.SignOut(false);
            try
            {
                await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Cloud] Sign in failed: " + e.Message);
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return "WRONG USERNAME OR PASSWORD";
            }

            await AuthenticationService.Instance.GetPlayerInfoAsync();
            SaveSnapshot cloud = await LoadCloudAsync();
            if (cloud != null)
            {
                cloud.ApplyTo(Prefs, PuzzleCatalog.Count);
                PlayerPrefs.Save();
            }
            else
            {
                await BackupAsync();
            }
            await OnlineService.RefreshAfterAccountChangeAsync();
            SceneManager.LoadScene("MainMenu");
            return "WELCOME BACK!";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Cloud] Restore failed: " + e.Message);
            return "COULD NOT LOAD YOUR SAVE";
        }
        finally
        {
            Busy = false;
            Changed?.Invoke();
        }
    }

    // Hesabi ve buluttaki kaydi siler, bu telefondaki ilerlemeyi de sifirlar (App Store kurali: hesap silinebilmeli).
    public static async Task<string> DeleteAccountAsync()
    {
        if (Busy) return "PLEASE WAIT";
        if (!await OnlineService.WaitReadyAsync()) return "OFFLINE";
        Busy = true;
        try
        {
            try
            {
                await CloudSaveService.Instance.Data.Player.DeleteAllAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Cloud] Cloud data delete failed: " + e.Message);
            }
            await AuthenticationService.Instance.DeleteAccountAsync();

            new SaveSnapshot().ApplyTo(Prefs, PuzzleCatalog.Count);
            PlayerPrefs.Save();
            LastBackupUtc = null;

            AuthenticationService.Instance.SignOut(true);
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            await OnlineService.RefreshAfterAccountChangeAsync();
            SceneManager.LoadScene("MainMenu");
            return "ACCOUNT DELETED";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Cloud] Delete account failed: " + e.Message);
            return "COULD NOT DELETE THE ACCOUNT";
        }
        finally
        {
            Busy = false;
            Changed?.Invoke();
        }
    }
}
