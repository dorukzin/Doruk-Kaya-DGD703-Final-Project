using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Eslestirme ust paneli: kalan hamle, hedef kutulari (ikon + kalan sayi, bitince tik), puan cubugu + 3 yildiz.
public class PuzzleHud : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI movesText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image scoreFill;
    [SerializeField] private RectTransform scoreTrack;
    [SerializeField] private Image[] starMarks;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private RectTransform goalRow;
    [SerializeField] private RectTransform goalTemplate;
    [SerializeField] private Color lowMovesColor = new Color(1f, 0.43f, 0.48f);

    private readonly List<(RectTransform root, TextMeshProUGUI count, Image check)> goals = new List<(RectTransform, TextMeshProUGUI, Image)>();
    private int[] thresholds;
    private int shownScore;
    private int starsShown;
    private Color movesColor;
    private Tween scoreTween;

    public void Setup(PuzzleLevel level, PuzzleArt art)
    {
        if (levelText != null) levelText.text = Loc.F("LEVEL {0}", level.Number);
        movesColor = movesText.color;
        thresholds = level.StarScores;
        float max = Mathf.Max(1, thresholds[thresholds.Length - 1]) * 1.08f;
        float width = scoreTrack.rect.width;
        for (int i = 0; i < starMarks.Length && i < thresholds.Length; i++)
        {
            var rt = starMarks[i].rectTransform;
            rt.anchoredPosition = new Vector2(thresholds[i] / max * width - width * 0.5f, rt.anchoredPosition.y);
            starMarks[i].sprite = starEmpty;
        }

        foreach (var g in goals) Destroy(g.root.gameObject);
        goals.Clear();
        foreach (PuzzleGoal goal in level.Goals)
        {
            RectTransform slot = Instantiate(goalTemplate, goalRow);
            slot.gameObject.SetActive(true);
            var icon = slot.Find("Icon").GetComponent<Image>();
            icon.sprite = goal.Type == GoalType.Curtain ? art.Curtain1 : art.ColorSprite(goal.Color);
            var count = slot.Find("Count").GetComponent<TextMeshProUGUI>();
            var check = slot.Find("Check").GetComponent<Image>();
            check.gameObject.SetActive(false);
            count.text = goal.Amount.ToString();
            goals.Add((slot, count, check));
        }
        shownScore = 0;
        starsShown = 0;
        scoreText.text = "0";
        scoreFill.fillAmount = 0f;
    }

    public void SetMoves(int moves, bool punch)
    {
        movesText.text = moves.ToString();
        movesText.color = moves <= 5 ? lowMovesColor : movesColor;
        if (!punch) return;
        movesText.rectTransform.DOKill(true);
        movesText.rectTransform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 6, 0.6f).SetLink(movesText.gameObject);
    }

    public void SetGoal(int index, int remaining)
    {
        if (index < 0 || index >= goals.Count) return;
        var g = goals[index];
        string text = Mathf.Max(0, remaining).ToString();
        if (g.count.text == text) return;
        g.count.text = text;
        g.root.DOKill(true);
        g.root.DOPunchScale(Vector3.one * 0.18f, 0.22f, 6, 0.6f).SetLink(g.root.gameObject);
        if (remaining <= 0 && !g.check.gameObject.activeSelf)
        {
            g.count.gameObject.SetActive(false);
            g.check.gameObject.SetActive(true);
            g.check.transform.localScale = Vector3.zero;
            g.check.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(g.check.gameObject);
            AudioManager.Play(Sfx.Buy, 1.2f, 0.7f);
        }
    }

    public void SetScore(int score)
    {
        float max = Mathf.Max(1, thresholds[thresholds.Length - 1]) * 1.08f;
        scoreTween?.Kill();
        int from = shownScore;
        shownScore = score;
        scoreTween = DOTween.To(() => from, v => { from = v; scoreText.text = v.ToString(); }, score, 0.35f).SetLink(gameObject);
        if (score > from)
        {
            scoreText.rectTransform.DOKill(true);
            scoreText.rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f).SetLink(scoreText.gameObject);
        }
        scoreFill.DOKill();
        scoreFill.DOFillAmount(Mathf.Clamp01(score / max), 0.35f).SetLink(scoreFill.gameObject);

        while (starsShown < starMarks.Length && starsShown < thresholds.Length && score >= thresholds[starsShown])
        {
            Image star = starMarks[starsShown++];
            star.sprite = starFull;
            star.transform.DOKill(true);
            star.transform.DOPunchScale(Vector3.one * 0.6f, 0.35f, 6, 0.5f).SetLink(star.gameObject);
        }
    }
}
