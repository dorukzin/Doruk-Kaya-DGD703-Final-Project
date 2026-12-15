using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tek bir gitar teli. Kendi mesh'ini uretir (ince dikey serit + altinda yumusak golge), bu sayede:
// - tel titreyebilir: Pluck ile dalga gibi salinir ve yavasca soner,
// - kopuk tel engelinin oldugu yerde kesilir (SetGaps ile bosluk acilir),
// - yeni tel eklenirken yukaridan asagi cizilerek gelir (Reveal).
// Doku: sol yarisi telin kendisi (sarimli ya da duz), sag yarisi golge. Dikeyde tekrar eder.
public class GuitarString : MaskableGraphic
{
    [SerializeField] private Texture texture;
    [SerializeField] private float thickness = 6f;
    [SerializeField] private int segments = 40;
    [SerializeField] private Vector2 shadowOffset = new Vector2(9f, -6f);
    [SerializeField] private float shadowScale = 2.6f;
    [SerializeField] private float shadowAlpha = 0.55f;
    [Tooltip("Titresimin gorunen hizi (salinim / saniye).")]
    [SerializeField] private float wobbleRate = 9f;
    [Tooltip("Titresimin sonme suresi (saniye).")]
    [SerializeField] private float decayTime = 0.45f;
    [Tooltip("Bosluga bu kadar yakin yerde tel titremez (kopuk uclar sabit durur).")]
    [SerializeField] private float gapCalm = 120f;

    private readonly List<Vector2> gaps = new List<Vector2>();
    private readonly List<Vector2> visible = new List<Vector2>();
    private float amplitude;
    private float age;
    private float reveal = 1f;

    public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

    public float Thickness
    {
        get => thickness;
        set
        {
            thickness = value;
            SetVerticesDirty();
        }
    }

    // 0 = hic gorunmuyor, 1 = tamami. Ust uctan asagi dogru acilir.
    public float Reveal
    {
        get => reveal;
        set
        {
            reveal = Mathf.Clamp01(value);
            SetVerticesDirty();
        }
    }

    public void SetTexture(Texture value)
    {
        if (texture == value) return;
        texture = value;
        SetMaterialDirty();
    }

    // Juice: tel cekilir, salinim guclu baslar ve soner. Ust uste cekmeler birbirini ezmez.
    public void Pluck(float strength)
    {
        float current = amplitude * Mathf.Exp(-age / decayTime);
        amplitude = Mathf.Max(current, strength);
        age = 0f;
        SetVerticesDirty();
    }

    // Bosluklar telin kendi yerel y koordinatinda (alt, ust).
    public void SetGaps(List<Vector2> newGaps)
    {
        if (newGaps.Count == 0 && gaps.Count == 0) return;
        gaps.Clear();
        gaps.AddRange(newGaps);
        SetVerticesDirty();
    }

    private void Update()
    {
        if (amplitude <= 0f) return;
        age += Time.deltaTime;
        if (amplitude * Mathf.Exp(-age / decayTime) < 0.05f) amplitude = 0f;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = rectTransform.rect;
        float top = rect.yMax;
        float bottom = Mathf.Lerp(rect.yMax, rect.yMin, reveal);
        if (top - bottom < 0.5f) return;

        visible.Clear();
        visible.Add(new Vector2(bottom, top));
        foreach (Vector2 gap in gaps) Cut(gap);

        Color tint = color;
        Color shade = new Color(0f, 0f, 0f, tint.a * shadowAlpha);
        float step = rect.height / Mathf.Max(1, segments);
        float x = rect.center.x;
        AddStrip(vh, rect, x + shadowOffset.x, shadowOffset.y, thickness * shadowScale, 0.5f, 1f, shade, step);
        AddStrip(vh, rect, x, 0f, thickness, 0f, 0.5f, tint, step);
    }

    // Gorunen parcalardan bir boslugu cikarir.
    private void Cut(Vector2 gap)
    {
        for (int i = visible.Count - 1; i >= 0; i--)
        {
            Vector2 part = visible[i];
            if (gap.y <= part.x || gap.x >= part.y) continue;
            visible.RemoveAt(i);
            if (gap.y < part.y) visible.Insert(i, new Vector2(gap.y, part.y));
            if (gap.x > part.x) visible.Insert(i, new Vector2(part.x, gap.x));
        }
    }

    private void AddStrip(VertexHelper vh, Rect rect, float centerX, float shiftY, float width, float u0, float u1, Color32 tint, float step)
    {
        float half = width * 0.5f;
        float tile = Mathf.Max(4f, thickness * 2.2f);
        foreach (Vector2 part in visible)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt((part.y - part.x) / step));
            int first = vh.currentVertCount;
            for (int i = 0; i <= count; i++)
            {
                float y = Mathf.Lerp(part.x, part.y, i / (float)count);
                float x = centerX + Offset(y, rect);
                float v = y / tile;
                vh.AddVert(new Vector3(x - half, y + shiftY), tint, new Vector4(u0, v));
                vh.AddVert(new Vector3(x + half, y + shiftY), tint, new Vector4(u1, v));
                if (i == 0) continue;
                int a = first + (i - 1) * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }

    // Duran dalga: telin ortasi en cok, uclari hic oynamaz. Ustune biraz ikinci harmonik.
    private float Offset(float y, Rect rect)
    {
        if (amplitude <= 0f) return 0f;
        float u = Mathf.InverseLerp(rect.yMin, rect.yMax, y);
        float envelope = amplitude * Mathf.Exp(-age / decayTime);
        float phase = age * wobbleRate * Mathf.PI * 2f;
        float offset = envelope * (Mathf.Sin(Mathf.PI * u) * Mathf.Sin(phase)
                                   + 0.3f * Mathf.Sin(2f * Mathf.PI * u) * Mathf.Sin(phase * 1.7f));
        foreach (Vector2 gap in gaps)
        {
            float distance = y < gap.x ? gap.x - y : (y > gap.y ? y - gap.y : 0f);
            offset *= Mathf.SmoothStep(0f, 1f, distance / gapCalm);
        }
        return offset;
    }
}
