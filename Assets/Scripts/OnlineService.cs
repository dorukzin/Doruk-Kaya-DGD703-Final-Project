using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Friends;
using Unity.Services.Friends.Exceptions;
using Unity.Services.Friends.Models;
using Unity.Services.Friends.Options;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

public enum OnlineState
{
    Offline,
    Connecting,
    Ready,
    Failed
}

// Liderlik tablosunda bir satir.
public class BoardRow
{
    public int Rank;      // 1'den baslar; 0 = hic skor gondermemis
    public string Name;
    public int Score;
    public string PlayerId;
    public bool IsMe;
}

// Arkadas listesi ya da gelen istek.
public class FriendInfo
{
    public string Id;
    public string Name;
    public bool Online;
}

// Unity Gaming Services baglantisi: anonim giris, ADVENTURE rekor tablosu ve arkadaslar.
// Internet yoksa ya da servis acik degilse oyun normal calisir, menu sadece "OFFLINE" yazar.
// Async cagrilar Unity'nin ana thread'ine geri doner, bu yuzden sonuclar dogrudan UI'a yazilabilir.
public static class OnlineService
{
    // Tablonun kimligi = Assets/Online/AdventureBest.lb dosyasinin adi.
    public const string LeaderboardId = "AdventureBest";

    public static OnlineState State { get; private set; }
    public static bool IsSignedIn => State == OnlineState.Ready;
    public static bool FriendsReady { get; private set; }

    // Durum, isim, arkadas listesi ya da gelen istekler degisince.
    public static event Action Changed;

    public static string PlayerName { get; private set; } = "";
    public static string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

    private static Task startTask;

    // Play Mode'a "domain reload" kapaliyken girildiginde eski durum kalmasin.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        State = OnlineState.Offline;
        FriendsReady = false;
        PlayerName = "";
        startTask = null;
        Changed = null;
    }

    // ------------------------------------------------------------ GIRIS

    public static void EnsureStarted()
    {
        if (State == OnlineState.Ready || State == OnlineState.Connecting) return;
        startTask = StartAsync();
    }

    public static async Task<bool> WaitReadyAsync()
    {
        EnsureStarted();
        if (startTask != null) await startTask;
        return IsSignedIn;
    }

    private static async Task StartAsync()
    {
        SetState(OnlineState.Connecting);
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            PlayerName = await AuthenticationService.Instance.GetPlayerNameAsync(true) ?? "";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Could not sign in: " + e.Message);
            SetState(OnlineState.Failed);
            return;
        }

        SetState(OnlineState.Ready);

        // Cevrimdisiyken kirilan rekor de tabloya gitsin (tablo her oyuncunun en iyisini tutar).
        if (PlayerData.BestScore > 0) await SubmitInternalAsync(PlayerData.BestScore);
        await StartFriendsAsync();
    }

    // Hesap degisti (giris yapildi ya da hesap silindi): isim, rekor ve arkadaslar yeni oyuncudan okunur.
    public static async Task RefreshAfterAccountChangeAsync()
    {
        try
        {
            PlayerName = await AuthenticationService.Instance.GetPlayerNameAsync(true) ?? "";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Name refresh failed: " + e.Message);
        }
        SetState(AuthenticationService.Instance.IsSignedIn ? OnlineState.Ready : OnlineState.Failed);
        if (PlayerData.BestScore > 0) await SubmitInternalAsync(PlayerData.BestScore);
        await RefreshFriendsAsync();
    }

    private static void SetState(OnlineState state)
    {
        State = state;
        Changed?.Invoke();
    }

    // "BraveFox#1234" -> "BraveFox". Arkadas eklemek icin tam isim gerekir, tabloda kisa isim yeter.
    public static string ShortName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "PLAYER";
        int hash = name.LastIndexOf('#');
        return (hash > 0 ? name.Substring(0, hash) : name).ToUpperInvariant();
    }

    // Isim degistir. Bosluk olamaz, en fazla 20 harf. Sonuna servis yeni bir #numara ekler.
    public static async Task<string> RenameAsync(string name)
    {
        name = (name ?? "").Trim().Replace(" ", "");
        if (name.Length < 3) return "NAME IS TOO SHORT";
        if (name.Length > 20) name = name.Substring(0, 20);
        if (!await WaitReadyAsync()) return "OFFLINE";
        try
        {
            PlayerName = await AuthenticationService.Instance.UpdatePlayerNameAsync(name);
            Changed?.Invoke();
            return "NAME SAVED!";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Rename failed: " + e.Message);
            return "THAT NAME DID NOT WORK";
        }
    }

    // ------------------------------------------------------------ LIDERLIK TABLOSU

    // Rekoru gonderir; dunya sirasini dondurur (0 = gonderilemedi).
    public static async Task<int> SubmitAsync(int score)
    {
        if (!await WaitReadyAsync()) return 0;
        return await SubmitInternalAsync(score);
    }

    // Oyun sonu ekrani icin: sonuc gelince callback ile sira yazilir.
    public static async void SubmitBest(int score, Action<int> done)
    {
        int rank = await SubmitAsync(score);
        done?.Invoke(rank);
    }

    private static async Task<int> SubmitInternalAsync(int score)
    {
        try
        {
            LeaderboardEntry entry = await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score);
            return entry.Rank + 1; // servis sirayi 0'dan sayar
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Score submit failed: " + e.Message);
            return 0;
        }
    }

    // Tum zamanlarin en iyileri. null = alinamadi.
    public static async Task<List<BoardRow>> GetTopAsync(int count)
    {
        if (!await WaitReadyAsync()) return null;
        try
        {
            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(LeaderboardId,
                new GetScoresOptions { Limit = count });
            var rows = new List<BoardRow>();
            foreach (LeaderboardEntry entry in page.Results) rows.Add(ToRow(entry));
            return rows;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Leaderboard read failed: " + e.Message);
            return null;
        }
    }

    // Oyuncunun kendi satiri. Daha once skor gondermediyse null.
    public static async Task<BoardRow> GetMyRowAsync()
    {
        if (!await WaitReadyAsync()) return null;
        try
        {
            return ToRow(await LeaderboardsService.Instance.GetPlayerScoreAsync(LeaderboardId));
        }
        catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound)
        {
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Own score read failed: " + e.Message);
            return null;
        }
    }

    // Sadece arkadaslar + oyuncu, kendi aralarinda siralanir. Skoru olmayan arkadas en altta "-" ile gorunur.
    public static async Task<List<BoardRow>> GetFriendsBoardAsync()
    {
        if (!await WaitReadyAsync()) return null;
        var names = new Dictionary<string, string> { [PlayerId] = PlayerName };
        foreach (FriendInfo friend in Friends) names[friend.Id] = friend.Name;

        try
        {
            LeaderboardScoresWithNotFoundPlayerIds result = await LeaderboardsService.Instance
                .GetScoresByPlayerIdsAsync(LeaderboardId, new List<string>(names.Keys));
            var rows = new List<BoardRow>();
            foreach (LeaderboardEntry entry in result.Results) rows.Add(ToRow(entry));
            rows.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < rows.Count; i++) rows[i].Rank = i + 1;

            if (result.EntriesNotFoundForPlayerIds != null)
                foreach (string id in result.EntriesNotFoundForPlayerIds)
                    rows.Add(new BoardRow { Rank = 0, Name = ShortName(names[id]), Score = -1, PlayerId = id, IsMe = id == PlayerId });
            return rows;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Friends board read failed: " + e.Message);
            return null;
        }
    }

    private static BoardRow ToRow(LeaderboardEntry entry)
    {
        return new BoardRow
        {
            Rank = entry.Rank + 1,
            Name = ShortName(entry.PlayerName),
            Score = Mathf.RoundToInt((float)entry.Score),
            PlayerId = entry.PlayerId,
            IsMe = entry.PlayerId == PlayerId
        };
    }

    // ------------------------------------------------------------ ARKADASLAR

    private static async Task StartFriendsAsync()
    {
        try
        {
            await FriendsService.Instance.InitializeAsync(new InitializeOptions()
                .WithMemberProfile(true)
                .WithMemberPresence(true)
                .WithEvents(true));
            FriendsService.Instance.RelationshipAdded += _ => Changed?.Invoke();
            FriendsService.Instance.RelationshipDeleted += _ => Changed?.Invoke();
            FriendsService.Instance.PresenceUpdated += _ => Changed?.Invoke();
            FriendsReady = true;
            Changed?.Invoke();
            await FriendsService.Instance.SetPresenceAvailabilityAsync(Availability.Online);
        }
        catch (Exception e)
        {
            // Friends servisi projede acik degilse burada durur; tablo yine calisir.
            Debug.LogWarning("[Online] Friends unavailable: " + e.Message);
        }
    }

    public static List<FriendInfo> Friends => FriendsReady ? ToInfo(FriendsService.Instance.Friends) : new List<FriendInfo>();

    public static List<FriendInfo> Requests =>
        FriendsReady ? ToInfo(FriendsService.Instance.IncomingFriendRequests) : new List<FriendInfo>();

    private static List<FriendInfo> ToInfo(IReadOnlyList<Relationship> relationships)
    {
        var list = new List<FriendInfo>();
        if (relationships == null) return list;
        foreach (Relationship relationship in relationships)
        {
            Member member = relationship.Member;
            if (member == null) continue;
            list.Add(new FriendInfo
            {
                Id = member.Id,
                Name = member.Profile != null && !string.IsNullOrEmpty(member.Profile.Name) ? member.Profile.Name : "PLAYER",
                Online = member.Presence != null && member.Presence.Availability == Availability.Online
            });
        }
        return list;
    }

    // "Isim#1234" ile istek gonderir. Karsi taraf da istek gonderdiyse dogrudan arkadas olunur.
    public static async Task<string> AddFriendAsync(string fullName)
    {
        fullName = (fullName ?? "").Trim();
        if (!fullName.Contains("#")) return "TYPE THE FULL NAME, LIKE NAME#1234";
        if (!await WaitReadyAsync()) return "OFFLINE";
        if (!FriendsReady) return "FRIENDS ARE NOT AVAILABLE";
        if (string.Equals(fullName, PlayerName, StringComparison.OrdinalIgnoreCase)) return "THAT IS YOU!";
        try
        {
            Relationship relationship = await FriendsService.Instance.AddFriendByNameAsync(fullName);
            Changed?.Invoke();
            return relationship.Type == RelationshipType.Friend ? "YOU ARE NOW FRIENDS!" : "REQUEST SENT!";
        }
        catch (FriendsServiceException e)
        {
            return e.ErrorCode switch
            {
                FriendsErrorCode.UnknownProfileName => "NO PLAYER WITH THAT NAME",
                FriendsErrorCode.FriendshipAlreadyExists => "ALREADY FRIENDS",
                FriendsErrorCode.RelationshipAlreadyExists => "REQUEST ALREADY SENT",
                FriendsErrorCode.UserTargetingSelf => "THAT IS YOU!",
                _ => "COULD NOT SEND THE REQUEST"
            };
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Add friend failed: " + e.Message);
            return "COULD NOT SEND THE REQUEST";
        }
    }

    public static async Task AcceptAsync(string memberId)
    {
        await RunFriendAction(() => FriendsService.Instance.AddFriendAsync(memberId));
    }

    public static async Task DeclineAsync(string memberId)
    {
        await RunFriendAction(() => FriendsService.Instance.DeleteIncomingFriendRequestAsync(memberId));
    }

    public static async Task RemoveAsync(string memberId)
    {
        await RunFriendAction(() => FriendsService.Instance.DeleteFriendAsync(memberId));
    }

    public static async Task RefreshFriendsAsync()
    {
        await RunFriendAction(() => FriendsService.Instance.ForceRelationshipsRefreshAsync());
    }

    private static async Task RunFriendAction(Func<Task> action)
    {
        if (!FriendsReady) return;
        try
        {
            await action();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Online] Friend action failed: " + e.Message);
        }
        Changed?.Invoke();
    }
}
