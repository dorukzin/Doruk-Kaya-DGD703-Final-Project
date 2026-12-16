using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bolum karti: haritada bir penaya dokununca acilir. Hedef, kurallar (etiketler), en iyi yildizlar,
// odul ve PLAY. BOSS bolumlerinde serit kirmizi olur.
public class LevelPopup : MonoBehaviour
{
    [SerializeField] private PanelAnimator panel;
    [SerializeField] private MainMenuController menu;
    [SerializeField] private Image ribbon;
    [SerializeField] private Color ribbonNormal = Color.white;
    [SerializeField] private Color ribbonBoss = new Color(0.62f, 0.5f, 1f);
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI subtitle;
    [SerializeField] private TextMeshProUGUI goal;
    [SerializeField] private RectTransform tagRow;
    [SerializeField] private RectTransform tagTemplate;
    [SerializeField] private Image[] stars;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private TextMeshProUGUI reward;
    [Tooltip("Bolum oncesi guclendirici secimi (Super Pena, Havai Fisek, Duman).")]
    [SerializeField] private BoosterPicker boosters;

    private readonly List<GameObject> tags = new List<GameObject>();
    private int level;

    public bool IsOpen => panel != null && panel.IsOpen;

    public void Show(int number)
    {
        level = Mathf.Clamp(number, 1, PuzzleCatalog.Count);
        PuzzleLevel data = PuzzleCatalog.Get(level);

        title.text = Loc.F("LEVEL {0}", level);
        subtitle.text = Loc.T(PuzzleCatalog.StageName(level)) + "  -  " + Loc.T(data.Title);
        goal.text = data.GoalText;
        if (ribbon != null) ribbon.color = data.IsHard ? ribbonBoss : ribbonNormal;

        foreach (GameObject old in tags) Destroy(old);
        tags.Clear();
        foreach (string tag in data.Tags)
        {
            RectTransform chip = Instantiate(tagTemplate, tagRow);
            chip.gameObject.SetActive(true);
            chip.GetComponentInChildren<TextMeshProUGUI>().text = Loc.T(tag);
            tags.Add(chip.gameObject);
        }
        tagRow.gameObject.SetActive(tags.Count > 0);

        int best = PlayerData.LevelStars(level);
        for (int i = 0; i < stars.Length; i++)
        {
            Image star = stars[i];
            star.sprite = i < best ? starFull : starEmpty;
            // Juice: kazanilmis yildizlar sirayla "pop" eder.
            star.transform.DOKill();
            star.transform.localScale = i < best ? Vector3.zero : Vector3.one;
            if (i < best)
                star.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetDelay(0.15f + i * 0.1f).SetUpdate(true).SetLink(star.gameObject);
        }

        int bonus = PlayerData.IsLevelCleared(level) ? PuzzleLevel.ReplayReward : data.Reward;
        reward.text = "+" + bonus;

        Boosters.ClearSelection();
        if (boosters != null) boosters.Refresh();

        AudioManager.Play(Sfx.Click, 1.2f, 0.6f);
        panel.Open();
    }

    public void Play()
    {
        if (!IsOpen) return;
        panel.Hide();
        if (menu != null) menu.PlayLevel(level);
    }

    public void Close()
    {
        Boosters.ClearSelection();
        panel.Hide();
    }

    public void HideInstant()
    {
        panel.HideInstant();
    }
}
