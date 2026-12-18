using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// Seritler = gitar telleri. Tel sayisi oyun sirasinda degisir: 1 (giris) -> 3 -> 4 -> 5 -> 6.
// Her serit gercek bir gitar teline karsilik gelir (kalin Mi'den ince Mi'ye: E A D G B e):
// kalinligi, rengi ve uzerine ziplayinca calan nota o tele gore. 6 tel = tam bir gitar.
// Konumlar animasyonla kayar; engeller, kivilcimlar ve oyuncu x konumlarini buradan okur.
public class LaneField : MonoBehaviour
{
    [SerializeField] private GuitarString stringTemplate;
    [SerializeField] private Texture woundTexture;
    [SerializeField] private Texture plainTexture;
    [Tooltip("Tel sayisina gore iki tel arasi mesafe (index = tel sayisi). Ekran 1080 genislikte.")]
    [SerializeField] private float[] spacingByCount = { 270f, 270f, 270f, 270f, 230f, 190f, 160f };
    [Tooltip("Tel kalinliklari: kalin Mi (E) -> ince Mi (e).")]
    [SerializeField] private float[] thickness = { 17f, 15f, 13.5f, 12f, 10.5f, 9.5f }; // kalin: acik sapta da teller hemen secilsin
    [Tooltip("0'dan buyukse sahne acilinca bu kadar tel kurulur (menu).")]
    [SerializeField] private int buildOnStart;
    [Tooltip("-1 = oyuncunun secili gitari")]
    [SerializeField] private int designIndex = -1;

    // Acik tel notalari, Sol (G3) teline gore yarim ses farki: E2 A2 D3 G3 B3 E4.
    private static readonly int[] Tuning = { -15, -10, -5, 0, 4, 9 };
    private static readonly string[] StringNames = { "StringLowE", "StringA", "StringD", "StringG", "StringB", "StringHighE" };
    private const int StringCount = 6;
    // Tek cizgi girisi Re (D) telidir; 3 tel = La, Re, Sol. Sonra Si, kalin Mi, ince Mi eklenir.
    private const int CenterString = 2;

    private class Lane
    {
        public float X;
        public int String;
        public GuitarString View;
        public readonly List<Vector2> Gaps = new List<Vector2>();
    }

    private readonly List<Lane> lanes = new List<Lane>();
    private Color woundColor = new Color(0.8f, 0.62f, 0.38f);
    private Color plainColor = new Color(0.9f, 0.92f, 0.95f);
    private bool initialized;

    public int Count => lanes.Count;
    public int MaxLanes => spacingByCount.Length - 1;
    public float Spacing { get; private set; }

    private void Awake()
    {
        Init();
    }

    private void Start()
    {
        if (buildOnStart > 0 && lanes.Count == 0) Build(buildOnStart);
    }

    private void Init()
    {
        if (initialized) return;
        initialized = true;
        stringTemplate.gameObject.SetActive(false);
        ApplyDesign();
    }

    // Secili gitarin tel renklerini uygular (magazada gitar degisince de cagrilir).
    public void ApplyDesign()
    {
        GuitarLibrary library = GuitarLibrary.Instance;
        if (library != null && library.Count > 0)
        {
            GuitarDesign design = library.Get(designIndex < 0 ? PlayerData.SelectedGuitar : designIndex);
            woundColor = design.woundString;
            plainColor = design.plainString;
        }
        foreach (Lane lane in lanes) Style(lane);
    }

    // Ozel tel renkleri (piyano: kalinlar bakir, inceler altin).
    public void SetStringColors(Color wound, Color plain)
    {
        woundColor = wound;
        plainColor = plain;
        foreach (Lane lane in lanes) Style(lane);
    }

    private static bool IsWound(int stringIndex) => stringIndex <= 2;

    private int ClampLane(int lane) => Mathf.Clamp(lane, 0, Count - 1);

    public Color StringColor(int lane)
    {
        if (Count == 0) return plainColor;
        return IsWound(lanes[ClampLane(lane)].String) ? woundColor : plainColor;
    }

    // Bu serit uzerine ziplayinca calacak notanin perdesi (Hop sesi Sol teline gore uretildi).
    public float Pitch(int lane)
    {
        if (Count == 0) return 1f;
        return Mathf.Pow(2f, Tuning[lanes[ClampLane(lane)].String] / 12f);
    }

    private float SpacingFor(int count) => spacingByCount[Mathf.Clamp(count, 0, MaxLanes)];

    private static float TargetX(int index, int count, float spacing) => (index - (count - 1) * 0.5f) * spacing;

    private static int FirstString(int count) => Mathf.Clamp(CenterString - (count - 1) / 2, 0, StringCount - count);

    public float X(int lane) => Count == 0 ? 0f : lanes[ClampLane(lane)].X;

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
        int first = FirstString(count);
        for (int i = 0; i < count; i++) lanes.Add(CreateLane(TargetX(i, count, Spacing), first + i));
        ApplyPositions();
    }

    // Juice: tek tel ortadan ayrilir, yeni teller merkezden yanlara kayar ve hepsi tinlar.
    public void SplitFromCenter(int count, float duration)
    {
        Init();
        Clear();
        Spacing = SpacingFor(count);
        int first = FirstString(count);
        for (int i = 0; i < count; i++)
        {
            Lane lane = CreateLane(0f, first + i);
            lanes.Add(lane);
            MoveLane(lane, TargetX(i, count, Spacing), duration, Ease.OutBack);
        }
        ApplyPositions();
        Strum(14f, 0.03f);
    }

    // Juice: yeni tel yukaridan asagi beyaz parlayarak gerilir, sonra tinlar; digerleri kayip yer acar.
    public void AddLane(bool onLeft, float duration)
    {
        if (Count >= MaxLanes) return;

        int newCount = Count + 1;
        float newSpacing = SpacingFor(newCount);
        int newIndex = onLeft ? 0 : Count;
        int stringIndex = Mathf.Clamp(onLeft ? lanes[0].String - 1 : lanes[Count - 1].String + 1, 0, StringCount - 1);

        Lane added = CreateLane(TargetX(newIndex, newCount, newSpacing), stringIndex);
        lanes.Insert(newIndex, added);
        for (int i = 0; i < lanes.Count; i++)
            if (lanes[i] != added) MoveLane(lanes[i], TargetX(i, newCount, newSpacing), duration, Ease.OutCubic);

        DOTween.To(() => Spacing, value => Spacing = value, newSpacing, duration)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);

        GuitarString view = added.View;
        view.Reveal = 0f;
        DOTween.To(() => view.Reveal, value => view.Reveal = value, 1f, duration * 1.3f)
            .SetEase(Ease.OutQuad)
            .SetLink(view.gameObject)
            .OnComplete(() => view.Pluck(18f));

        Color target = view.color;
        view.color = Color.white;
        DOTween.To(() => view.color, value => view.color = value, target, duration * 2.5f)
            .SetEase(Ease.InQuad)
            .SetLink(view.gameObject);

        ApplyPositions();
        Strum(6f, 0.04f);
    }

    // Menuden oyuna gecis: yan teller ortadaki tele cekilip kaybolur, tek tel kalir.
    public void MergeToCenter(float duration)
    {
        if (Count <= 1) return;
        int keep = Count / 2;
        for (int i = 0; i < Count; i++)
        {
            Lane lane = lanes[i];
            MoveLane(lane, 0f, duration, Ease.InCubic);
            if (i == keep) continue;
            GuitarString view = lane.View;
            DOTween.To(() => view.color.a, value =>
                {
                    Color c = view.color;
                    c.a = value;
                    view.color = c;
                }, 0f, duration)
                .SetLink(view.gameObject);
        }

        Lane kept = lanes[keep];
        DOVirtual.DelayedCall(duration, () =>
        {
            for (int i = lanes.Count - 1; i >= 0; i--)
            {
                if (lanes[i] == kept) continue;
                Destroy(lanes[i].View.gameObject);
                lanes.RemoveAt(i);
            }
        }).SetLink(gameObject);
    }

    public void Pluck(int lane, float strength)
    {
        if (lane < 0 || lane >= Count) return;
        lanes[lane].View.Pluck(strength);
    }

    // Juice: butun teller soldan saga sirayla tinlar (akor calar gibi).
    public void Strum(float strength, float stagger)
    {
        for (int i = 0; i < lanes.Count; i++)
        {
            GuitarString view = lanes[i].View;
            if (i == 0) view.Pluck(strength);
            else DOVirtual.DelayedCall(i * stagger, () => view.Pluck(strength)).SetLink(view.gameObject);
        }
    }

    // Kopuk tel: bu karede seridin teli centerY etrafinda (alttan olculur) kesik gorunur.
    public void AddGap(int lane, float centerY, float halfHeight)
    {
        if (lane < 0 || lane >= Count) return;
        float y = centerY + ((RectTransform)transform).rect.yMin;
        lanes[lane].Gaps.Add(new Vector2(y - halfHeight, y + halfHeight));
    }

    private void LateUpdate()
    {
        ApplyPositions();
        foreach (Lane lane in lanes)
        {
            lane.View.SetGaps(lane.Gaps);
            lane.Gaps.Clear();
        }
    }

    private void ApplyPositions()
    {
        foreach (Lane lane in lanes)
            lane.View.rectTransform.anchoredPosition = new Vector2(lane.X, 0f);
    }

    private void MoveLane(Lane lane, float target, float duration, Ease ease)
    {
        DOTween.To(() => lane.X, value => lane.X = value, target, duration)
            .SetEase(ease)
            .SetLink(lane.View.gameObject);
    }

    private Lane CreateLane(float x, int stringIndex)
    {
        GuitarString view = Instantiate(stringTemplate, transform);
        view.gameObject.name = StringNames[stringIndex];
        view.gameObject.SetActive(true);
        view.color = Color.white;
        var lane = new Lane { X = x, String = stringIndex, View = view };
        Style(lane);
        return lane;
    }

    private void Style(Lane lane)
    {
        bool wound = IsWound(lane.String);
        lane.View.SetTexture(wound ? woundTexture : plainTexture);
        lane.View.Thickness = thickness[lane.String];
        Color tint = wound ? woundColor : plainColor;
        tint.a = lane.View.color.a;
        lane.View.color = tint;
    }

    private void Clear()
    {
        foreach (Lane lane in lanes) Destroy(lane.View.gameObject);
        lanes.Clear();
    }
}
