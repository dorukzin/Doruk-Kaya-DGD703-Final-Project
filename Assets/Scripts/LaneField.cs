using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Oyundaki seritler. Serit sayisi oyun sirasinda degisir: 1 (giris) -> 3 -> 4 -> 5 -> 6.
// Her seridin ince bir cizgisi ve arkasinda yumusak bir glow'u var; konumlar animasyonla kayar.
// Engeller, kivilcimlar ve oyuncu x konumlarini buradan okur, boylece seritlerle birlikte kayarlar.
public class LaneField : MonoBehaviour
{
    [SerializeField] private Image lineTemplate;
    [SerializeField] private Image glowTemplate;
    [Tooltip("Serit sayisina gore iki serit arasi mesafe (index = serit sayisi). Ekran 1080 genislikte.")]
    [SerializeField] private float[] spacingByCount = { 270f, 270f, 270f, 270f, 230f, 190f, 160f };

    private class Lane
    {
        public float X;
        public Image Line;
        public Image Glow;
    }

    private readonly List<Lane> lanes = new List<Lane>();
    private Color lineColor;
    private Color glowColor;
    private bool initialized;

    public int Count => lanes.Count;
    public int MaxLanes => spacingByCount.Length - 1;
    public float Spacing { get; private set; }

    private void Awake()
    {
        Init();
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;
        lineColor = lineTemplate.color;
        glowColor = glowTemplate.color;
        lineTemplate.gameObject.SetActive(false);
        glowTemplate.gameObject.SetActive(false);
    }

    private float SpacingFor(int count) => spacingByCount[Mathf.Clamp(count, 0, MaxLanes)];

    private static float TargetX(int index, int count, float spacing) => (index - (count - 1) * 0.5f) * spacing;

    public float X(int lane) => Count == 0 ? 0f : lanes[Mathf.Clamp(lane, 0, Count - 1)].X;

    // Kesirli serit (ziplama sirasinda): iki seridin arasindaki x.
    public float XAt(float lane)
    {
        if (Count == 0) return 0f;
        lane = Mathf.Clamp(lane, 0f, Count - 1);
        int a = Mathf.FloorToInt(lane);
        int b = Mathf.Min(a + 1, Count - 1);
        return Mathf.Lerp(lanes[a].X, lanes[b].X, lane - a);
    }

    // Animasyonsuz kurulum.
    public void Build(int count)
    {
        Init();
        Clear();
        Spacing = SpacingFor(count);
        for (int i = 0; i < count; i++) lanes.Add(CreateLane(TargetX(i, count, Spacing)));
        ApplyPositions();
    }

    // Juice: tek cizgi ortadan ayrilir, yeni cizgiler merkezden yanlara kayar.
    public void SplitFromCenter(int count, float duration)
    {
        Init();
        Clear();
        Spacing = SpacingFor(count);
        for (int i = 0; i < count; i++)
        {
            Lane lane = CreateLane(0f);
            lanes.Add(lane);
            MoveLane(lane, TargetX(i, count, Spacing), duration, Ease.OutBack);
        }
        ApplyPositions();
        Flash();
    }

    // Juice: yeni serit cizgisi yukaridan asagi isik gibi cizilir, digerleri kayip yer acar.
    public void AddLane(bool onLeft, float duration)
    {
        if (Count >= MaxLanes) return;

        int newCount = Count + 1;
        float newSpacing = SpacingFor(newCount);
        int newIndex = onLeft ? 0 : Count;

        Lane added = CreateLane(TargetX(newIndex, newCount, newSpacing));
        lanes.Insert(newIndex, added);
        for (int i = 0; i < lanes.Count; i++)
            if (lanes[i] != added) MoveLane(lanes[i], TargetX(i, newCount, newSpacing), duration, Ease.OutCubic);

        DOTween.To(() => Spacing, value => Spacing = value, newSpacing, duration)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);

        Image line = added.Line;
        line.type = Image.Type.Filled;
        line.fillMethod = Image.FillMethod.Vertical;
        line.fillOrigin = (int)Image.OriginVertical.Top;
        line.fillAmount = 0f;
        DOTween.To(() => line.fillAmount, value => line.fillAmount = value, 1f, duration * 1.3f)
            .SetEase(Ease.OutQuad)
            .SetLink(line.gameObject);

        Image glow = added.Glow;
        Color brightGlow = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Min(1f, glowColor.a * 4f));
        glow.color = brightGlow;
        DOTween.To(() => glow.color, color => glow.color = color, glowColor, duration * 2f)
            .SetEase(Ease.InQuad)
            .SetLink(glow.gameObject);

        ApplyPositions();
        Flash();
    }

    // Juice: butun cizgiler bir anlik tam parlakliga cikip geri soner.
    public void Flash()
    {
        foreach (Lane lane in lanes)
        {
            Image line = lane.Line;
            DOTween.Kill(line);
            DOTween.Sequence()
                .Append(DOTween.To(() => line.color, color => line.color = color, new Color(lineColor.r, lineColor.g, lineColor.b, 1f), 0.12f))
                .Append(DOTween.To(() => line.color, color => line.color = color, lineColor, 0.7f))
                .SetTarget(line)
                .SetLink(line.gameObject);
        }
    }

    private void LateUpdate()
    {
        ApplyPositions();
    }

    private void ApplyPositions()
    {
        foreach (Lane lane in lanes)
        {
            lane.Line.rectTransform.anchoredPosition = new Vector2(lane.X, 0f);
            lane.Glow.rectTransform.anchoredPosition = new Vector2(lane.X, 0f);
        }
    }

    private void MoveLane(Lane lane, float target, float duration, Ease ease)
    {
        DOTween.To(() => lane.X, value => lane.X = value, target, duration)
            .SetEase(ease)
            .SetLink(lane.Line.gameObject);
    }

    private Lane CreateLane(float x)
    {
        Image glow = Instantiate(glowTemplate, transform);
        glow.gameObject.SetActive(true);
        glow.color = glowColor;
        Image line = Instantiate(lineTemplate, transform);
        line.gameObject.SetActive(true);
        line.color = lineColor;
        return new Lane { X = x, Line = line, Glow = glow };
    }

    private void Clear()
    {
        foreach (Lane lane in lanes)
        {
            Destroy(lane.Line.gameObject);
            Destroy(lane.Glow.gameObject);
        }
        lanes.Clear();
    }
}
