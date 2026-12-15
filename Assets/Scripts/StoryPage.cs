using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HIKAYE sekmesi: 10 perde karti. Kilitli perde "N SEVIYE DAHA GEC!" der; acik perde OYNA ile
// ROKO'lu hikaye panelini acar, SOVU BASLAT ile piyano sahne sovuna (StageShow sahnesi) gecer.
// Odul sov ilk kez tamamlaninca verilir.
public class StoryPage : MonoBehaviour
{
    private const string ReadPrefix = "StoryRead_";

    [SerializeField] private Button[] readButtons;
    [SerializeField] private TextMeshProUGUI[] readLabels;
    [SerializeField] private TextMeshProUGUI[] titleTexts;
    [SerializeField] private TextMeshProUGUI[] statusTexts;
    [SerializeField] private Image[] cardImages;
    [SerializeField] private GameObject[] lockIcons;
    [SerializeField] private PanelAnimator storyPanel;
    [SerializeField] private TextMeshProUGUI panelTitle;
    [SerializeField] private TextMeshProUGUI panelText;
    [SerializeField] private TextMeshProUGUI panelReward;
    [SerializeField] private Button continueButton;
    [SerializeField] private RectTransform panelMascot;
    [SerializeField] private TextMeshProUGUI walletText;

    private int openAct = -1;

    public static bool IsRead(int act) => PlayerPrefs.GetInt(ReadPrefix + act, 0) == 1;
    public static void MarkRead(int act) => PlayerPrefs.SetInt(ReadPrefix + act, 1);
    private static int LevelsBeaten => PlayerData.UnlockedLevel - 1 + (PlayerData.LevelStars(PuzzleCatalog.Count) > 0 ? 1 : 0);

    private void Awake()
    {
        for (int i = 0; i < readButtons.Length; i++)
        {
            int act = i;
            readButtons[i].onClick.AddListener(() => Open(act));
        }
        if (continueButton != null) continueButton.onClick.AddListener(CloseStory);
    }

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        int beaten = LevelsBeaten;
        for (int i = 0; i < readButtons.Length && i < StoryBook.ActCount; i++)
        {
            bool open = StoryBook.IsUnlocked(i, beaten);
            bool read = IsRead(i);
            titleTexts[i].text = Loc.F("ACT {0}", i + 1) + "\n<size=80%>" + Loc.T(StoryBook.Title(i)) + "</size>";
            readButtons[i].gameObject.SetActive(open);
            if (readLabels[i] != null) readLabels[i].text = Loc.T(read ? "REPLAY" : "PLAY");
            if (lockIcons[i] != null) lockIcons[i].SetActive(!open);
            statusTexts[i].text = open
                ? (read ? Loc.F("{0}/3 STARS", StageShowController.BestStars(i)) : Loc.T("STAGE SHOW") + "  +" + StoryBook.Reward(i))
                : Loc.F("{0} LEVELS TO GO!", StoryBook.LevelsToGo(i, beaten));
            if (cardImages[i] != null) cardImages[i].color = open ? Color.white : new Color(0.62f, 0.55f, 0.52f, 1f);
        }
    }

    private void Open(int act)
    {
        openAct = act;
        panelTitle.text = Loc.F("ACT {0}", act + 1) + ": " + Loc.T(StoryBook.Title(act));
        panelText.text = Loc.T(StoryBook.Text(act));
        bool firstRead = !IsRead(act);
        if (panelReward != null)
        {
            panelReward.gameObject.SetActive(firstRead);
            panelReward.text = "+" + StoryBook.Reward(act);
        }
        var label = continueButton != null ? continueButton.GetComponentInChildren<TextMeshProUGUI>() : null;
        if (label != null) label.text = Loc.T("START SHOW");
        storyPanel.Open();
        if (panelMascot != null)
        {
            panelMascot.DOKill(true);
            panelMascot.DOPunchScale(new Vector3(0.08f, -0.08f, 0f), 0.5f, 5).SetDelay(0.15f).SetLink(panelMascot.gameObject);
        }
    }

    // Hikaye okundu: piyano sahne sovuna gec. Odul sov bitince StageShowController'da verilir.
    private void CloseStory()
    {
        if (openAct < 0) return;
        GameSession.StageAct = openAct;
        openAct = -1;
        AudioManager.Play(Sfx.Go, 1f, 0.8f);
        SceneManager.LoadScene("StageShow");
    }
}
