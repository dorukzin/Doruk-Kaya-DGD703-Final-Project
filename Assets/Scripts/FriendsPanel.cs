using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Arkadaslar paneli (ust cubuktaki arkadas butonu):
// - Senin adin + #numaran (COPY ile kopyalanir, arkadasina gonderirsin), istersen adini degistirirsin.
// - "Isim#1234" yazip istek gonderirsin; karsi taraf kabul edince FRIENDS tablosunda yarisirsiniz.
// - Gelen istekler (kabul / ret) ve arkadas listesi (cevrimici noktasi, sil).
public class FriendsPanel : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private TextMeshProUGUI myName;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField addInput;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private RectTransform listContent;
    [SerializeField] private FriendRow rowTemplate;
    [SerializeField] private TextMeshProUGUI headerTemplate;
    [SerializeField] private TextMeshProUGUI emptyText;
    [SerializeField] private Color goodColor = new Color(0.64f, 0.93f, 0.37f);
    [SerializeField] private Color badColor = new Color(1f, 0.52f, 0.45f);

    private readonly List<GameObject> spawned = new List<GameObject>();

    public bool IsOpen => panel != null && panel.IsOpen;

    private void OnEnable()
    {
        OnlineService.Changed += OnOnlineChanged;
    }

    private void OnDisable()
    {
        OnlineService.Changed -= OnOnlineChanged;
    }

    private void OnOnlineChanged()
    {
        if (this != null && IsOpen) Rebuild();
    }

    public void Open()
    {
        panel.Open();
        SetStatus("", true);
        OnlineService.EnsureStarted();
        Rebuild();
        RefreshFromServer();
    }

    public void Close()
    {
        panel.Hide();
    }

    public void HideInstant()
    {
        panel.HideInstant();
    }

    private async void RefreshFromServer()
    {
        if (await OnlineService.WaitReadyAsync()) await OnlineService.RefreshFriendsAsync();
    }

    public void CopyName()
    {
        if (string.IsNullOrEmpty(OnlineService.PlayerName)) return;
        GUIUtility.systemCopyBuffer = OnlineService.PlayerName;
        SetStatus("COPIED! SEND IT TO YOUR FRIEND", true);
    }

    public async void SaveName()
    {
        if (nameInput == null) return;
        SetStatus("SAVING...", true);
        string message = await OnlineService.RenameAsync(nameInput.text);
        if (this == null) return;
        SetStatus(message, message == "NAME SAVED!");
        if (message == "NAME SAVED!") nameInput.text = "";
        Rebuild();
    }

    public async void AddFriend()
    {
        if (addInput == null) return;
        SetStatus("SENDING...", true);
        string message = await OnlineService.AddFriendAsync(addInput.text);
        if (this == null) return;
        bool good = message == "REQUEST SENT!" || message == "YOU ARE NOW FRIENDS!";
        SetStatus(message, good);
        if (good) addInput.text = "";
    }

    public async void Accept(string memberId)
    {
        await OnlineService.AcceptAsync(memberId);
        if (this == null) return;
        SetStatus("YOU ARE NOW FRIENDS!", true);
        AudioManager.Play(Sfx.Buy, 1f, 0.7f);
        Rebuild();
    }

    public async void Decline(string memberId)
    {
        await OnlineService.DeclineAsync(memberId);
        if (this != null) Rebuild();
    }

    public async void Remove(string memberId)
    {
        await OnlineService.RemoveAsync(memberId);
        if (this != null) Rebuild();
    }

    // Juice: durum yazisi kucuk bir punch ile gelir; hata pembe, basari yesil.
    private void SetStatus(string text, bool good)
    {
        if (status == null) return;
        status.text = Loc.T(text);
        status.color = good ? goodColor : badColor;
        if (string.IsNullOrEmpty(text)) return;
        status.transform.DOKill(true);
        status.transform.localScale = Vector3.one;
        status.transform.DOPunchScale(Vector3.one * 0.12f, 0.25f, 6, 0.8f).SetUpdate(true).SetLink(status.gameObject);
    }

    private void Rebuild()
    {
        if (myName != null)
        {
            myName.text = OnlineService.State switch
            {
                OnlineState.Ready => OnlineService.PlayerName.ToUpperInvariant(),
                OnlineState.Connecting => Loc.T("CONNECTING..."),
                _ => Loc.T("OFFLINE")
            };
        }

        foreach (GameObject go in spawned) Destroy(go);
        spawned.Clear();

        List<FriendInfo> requests = OnlineService.Requests;
        List<FriendInfo> friends = OnlineService.Friends;

        if (requests.Count > 0)
        {
            AddHeader(Loc.T("REQUESTS") + "  (" + requests.Count + ")");
            foreach (FriendInfo info in requests) AddRow(info, true);
        }
        if (friends.Count > 0)
        {
            AddHeader(Loc.T("FRIENDS") + "  (" + friends.Count + ")");
            foreach (FriendInfo info in friends) AddRow(info, false);
        }

        if (emptyText == null) return;
        emptyText.gameObject.SetActive(requests.Count == 0 && friends.Count == 0);
        emptyText.text = Loc.T(OnlineService.IsSignedIn && !OnlineService.FriendsReady
            ? "FRIENDS ARE NOT SET UP YET"
            : "NO FRIENDS YET\nCOPY YOUR NAME AND SEND IT TO A FRIEND");
    }

    private void AddHeader(string text)
    {
        TextMeshProUGUI header = Instantiate(headerTemplate, listContent);
        header.gameObject.SetActive(true);
        header.text = text;
        spawned.Add(header.gameObject);
    }

    private void AddRow(FriendInfo info, bool isRequest)
    {
        FriendRow row = Instantiate(rowTemplate, listContent);
        row.gameObject.SetActive(true);
        row.Show(info, isRequest, this);
        spawned.Add(row.gameObject);
    }
}
