using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// LEADERBOARD sayfasi: ADVENTURE rekorlari. ALL TIME = tum oyuncular, FRIENDS = arkadaslar + sen.
// Altta oyuncunun kendi sirasi sabit durur. Internet yoksa "OFFLINE" ve RETRY gorunur.
public class LeaderboardPage : MonoBehaviour
{
    [SerializeField] private RectTransform listContent;
    [SerializeField] private LeaderboardRow rowTemplate;
    [SerializeField] private LeaderboardRow myRow;
    [SerializeField] private TextMeshProUGUI myHint;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private GameObject retryButton;
    [SerializeField] private Image[] tabImages;
    [SerializeField] private TextMeshProUGUI[] tabLabels;
    [SerializeField] private Sprite tabActive;
    [SerializeField] private Sprite tabIdle;
    [SerializeField] private int topCount = 50;
    [Tooltip("Sayfaya her gelindiginde degil, en fazla bu kadar saniyede bir yenilenir.")]
    [SerializeField] private float refreshEvery = 15f;

    private readonly List<LeaderboardRow> rows = new List<LeaderboardRow>();
    private int tab;
    private int request;
    private float lastLoad = -999f;

    private void Start()
    {
        UpdateTabs();
        myRow.gameObject.SetActive(false);
        if (myHint != null) myHint.gameObject.SetActive(false);
        if (retryButton != null) retryButton.SetActive(false);
    }

    // Menu bu sayfaya gelince cagirir.
    public void Refresh()
    {
        if (Time.unscaledTime - lastLoad > refreshEvery) Load();
    }

    // Sekme butonlarinin OnClick'ine bagli: 0 = ALL TIME, 1 = FRIENDS.
    public void ShowTab(int index)
    {
        if (index == tab && Time.unscaledTime - lastLoad < 2f) return;
        tab = Mathf.Clamp(index, 0, 1);
        UpdateTabs();
        Load();
    }

    public void Retry()
    {
        OnlineService.EnsureStarted();
        Load();
    }

    private void UpdateTabs()
    {
        for (int i = 0; i < tabImages.Length; i++)
        {
            tabImages[i].sprite = i == tab ? tabActive : tabIdle;
            if (i < tabLabels.Length) tabLabels[i].alpha = i == tab ? 1f : 0.7f;
        }
    }

    private void SetStatus(string text, bool showRetry)
    {
        status.text = Loc.T(text);
        status.gameObject.SetActive(!string.IsNullOrEmpty(text));
        if (retryButton != null) retryButton.SetActive(showRetry);
    }

    private async void Load()
    {
        int id = ++request;
        lastLoad = Time.unscaledTime;
        if (rows.Count == 0) SetStatus("CONNECTING...", false);

        bool online = await OnlineService.WaitReadyAsync();
        if (this == null || id != request) return;
        if (!online)
        {
            Fill(new List<BoardRow>());
            myRow.gameObject.SetActive(false);
            if (myHint != null) myHint.gameObject.SetActive(false);
            SetStatus("OFFLINE\nCHECK YOUR CONNECTION", true);
            lastLoad = -999f; // geri donunce tekrar denesin
            return;
        }

        List<BoardRow> list = tab == 0 ? await OnlineService.GetTopAsync(topCount) : await OnlineService.GetFriendsBoardAsync();
        BoardRow me = tab == 0 ? await OnlineService.GetMyRowAsync() : null;
        if (this == null || id != request) return;

        if (list == null)
        {
            SetStatus("COULD NOT LOAD THE LEADERBOARD", true);
            lastLoad = -999f;
            return;
        }

        Fill(list);
        if (list.Count == 0)
            SetStatus(tab == 0 ? "NO SCORES YET\nBE THE FIRST!" : "NO FRIENDS YET\nTAP THE FRIENDS BUTTON AT THE TOP", false);
        else if (tab == 1 && list.Count == 1)
            SetStatus("ADD FRIENDS TO RACE THEM", false);
        else
            SetStatus("", false);

        // Alttaki sabit satir: sadece ALL TIME'da (FRIENDS listesinde zaten varsin).
        bool showMe = tab == 0;
        myRow.gameObject.SetActive(showMe && me != null);
        if (showMe && me != null) myRow.Show(me);
        if (myHint != null)
        {
            myHint.gameObject.SetActive(showMe && me == null);
            myHint.text = Loc.T("PLAY ADVENTURE TO GET RANKED");
        }
    }

    // Juice: satirlar yukaridan asagi sirayla kayarak gelir.
    private void Fill(List<BoardRow> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (i >= rows.Count)
            {
                LeaderboardRow created = Instantiate(rowTemplate, listContent);
                rows.Add(created);
            }
            LeaderboardRow row = rows[i];
            row.gameObject.SetActive(true);
            row.Show(list[i]);

            Transform t = row.transform;
            t.DOKill(true);
            t.localScale = new Vector3(0.9f, 0.9f, 1f);
            t.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetDelay(Mathf.Min(i, 12) * 0.03f).SetLink(row.gameObject);
        }
        for (int i = list.Count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
    }
}
