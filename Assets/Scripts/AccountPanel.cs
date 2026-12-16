using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HESAP paneli (AYARLAR > HESAP). Iki hal:
// - Hesap yok: kullanici adi + sifre yazip HESAP OLUSTUR (bu telefondaki ilerleme buluta yedeklenir)
//   ya da GIRIS YAP (baska telefonda acilmis hesabin ilerlemesi buraya gelir).
// - Hesap var: son yedek zamani, SIMDI YEDEKLE ve HESABI SIL (iki kez basilir).
public class AccountPanel : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private TextMeshProUGUI info;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button createButton;
    [SerializeField] private Button signInButton;
    [SerializeField] private Button backupButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private TextMeshProUGUI deleteLabel;
    [SerializeField] private Color goodColor = new Color(0.64f, 0.93f, 0.37f);
    [SerializeField] private Color badColor = new Color(1f, 0.52f, 0.45f);

    private bool deleteArmed;

    public bool IsOpen => panel != null && panel.IsOpen;

    private void OnEnable()
    {
        OnlineService.Changed += Refresh;
        CloudSync.Changed += Refresh;
    }

    private void OnDisable()
    {
        OnlineService.Changed -= Refresh;
        CloudSync.Changed -= Refresh;
    }

    public void Open()
    {
        panel.Open();
        deleteArmed = false;
        SetStatus("", true);
        if (passwordInput != null) passwordInput.text = "";
        OnlineService.EnsureStarted();
        Refresh();
    }

    public void Close() => panel.Hide();

    private void Refresh()
    {
        if (this == null) return;
        bool online = OnlineService.IsSignedIn;
        bool hasAccount = CloudSync.HasAccount;

        if (!online)
            info.text = Loc.T(OnlineService.State == OnlineState.Connecting ? "CONNECTING..." : "YOU ARE OFFLINE.\nCONNECT TO THE INTERNET TO USE YOUR ACCOUNT.");
        else if (hasAccount)
            info.text = Loc.F("SIGNED IN AS {0}", CloudSync.Username) + "\n" + BackupLine();
        else
            info.text = Loc.T("YOUR PROGRESS IS ONLY ON THIS PHONE.\nCREATE AN ACCOUNT TO KEEP IT IF YOU CHANGE PHONES.");

        bool showForm = online && !hasAccount;
        usernameInput.gameObject.SetActive(showForm);
        passwordInput.gameObject.SetActive(showForm);
        createButton.gameObject.SetActive(showForm);
        signInButton.gameObject.SetActive(showForm);
        backupButton.gameObject.SetActive(online && hasAccount);
        deleteButton.gameObject.SetActive(online && hasAccount);
        deleteLabel.text = Loc.T(deleteArmed ? "TAP AGAIN TO DELETE" : "DELETE ACCOUNT");

        bool idle = !CloudSync.Busy;
        createButton.interactable = idle;
        signInButton.interactable = idle;
        backupButton.interactable = idle;
        deleteButton.interactable = idle;
    }

    private static string BackupLine()
    {
        if (CloudSync.LastBackupUtc == null) return Loc.T("YOUR PROGRESS IS BACKED UP AUTOMATICALLY.");
        DateTime local = CloudSync.LastBackupUtc.Value.ToLocalTime();
        return Loc.F("LAST BACKUP: {0}", local.ToString("HH:mm"));
    }

    public async void CreateAccount()
    {
        SetStatus(Loc.T("PLEASE WAIT"), true);
        string result = await CloudSync.CreateAccountAsync(usernameInput.text, passwordInput.text);
        if (this == null) return;
        if (result == "ACCOUNT CREATED!") passwordInput.text = "";
        SetStatus(Loc.T(result), result == "ACCOUNT CREATED!");
        Refresh();
    }

    public async void SignIn()
    {
        SetStatus(Loc.T("PLEASE WAIT"), true);
        string result = await CloudSync.SignInAsync(usernameInput.text, passwordInput.text);
        if (this == null) return; // giris basariliysa menu yeniden acildi
        SetStatus(Loc.T(result), result == "WELCOME BACK!");
        Refresh();
    }

    public async void BackupNow()
    {
        SetStatus(Loc.T("PLEASE WAIT"), true);
        bool ok = await CloudSync.BackupAsync();
        if (this == null) return;
        SetStatus(Loc.T(ok ? "BACKED UP!" : "BACKUP FAILED"), ok);
        Refresh();
    }

    public async void DeleteAccount()
    {
        if (!deleteArmed)
        {
            deleteArmed = true;
            SetStatus(Loc.T("THIS DELETES YOUR ACCOUNT AND ALL PROGRESS."), false);
            Refresh();
            return;
        }
        deleteArmed = false;
        SetStatus(Loc.T("PLEASE WAIT"), true);
        string result = await CloudSync.DeleteAccountAsync();
        if (this == null) return;
        SetStatus(Loc.T(result), result == "ACCOUNT DELETED");
        Refresh();
    }

    private void SetStatus(string text, bool good)
    {
        status.text = text;
        status.color = good ? goodColor : badColor;
    }
}
