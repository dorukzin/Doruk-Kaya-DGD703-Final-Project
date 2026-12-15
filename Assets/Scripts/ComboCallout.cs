using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Kombo yazisi ("GOOD!", "PERFECT!"...): bir sablon yazidan kopyalanir, arkasinda donen isinlar,
// hafif egik ve renk gecisli gelir, zipla, yukari suzulup kaybolur. Ust uste birden fazlasi cikabilir.
// Bulmaca ve ADVENTURE ayni yardimciyi kullanir.
public static class ComboCallout
{
    private static Sprite white;
    private static RectTransform current;

    // Kombo seviyesine gore yazi ve renk (1 = en zayif).
    public static string Word(int level)
    {
        switch (Mathf.Clamp(level, 1, 6))
        {
            case 1: return "GOOD!";
            case 2: return "GREAT!";
            case 3: return "EXCELLENT!";
            case 4: return "PERFECT!";
            case 5: return "AMAZING!";
            default: return "INCREDIBLE!";
        }
    }

    public static void Colors(int level, out Color top, out Color bottom)
    {
        switch (Mathf.Clamp(level, 1, 6))
        {
            case 1: top = new Color(1f, 0.97f, 0.85f); bottom = new Color(0.98f, 0.78f, 0.38f); break;
            case 2: top = new Color(1f, 0.95f, 0.6f); bottom = new Color(1f, 0.62f, 0.2f); break;
            case 3: top = new Color(0.85f, 1f, 0.7f); bottom = new Color(0.35f, 0.8f, 0.3f); break;
            case 4: top = new Color(1f, 0.9f, 0.45f); bottom = new Color(0.95f, 0.42f, 0.18f); break;
            case 5: top = new Color(1f, 0.8f, 0.9f); bottom = new Color(0.9f, 0.25f, 0.45f); break;
            default: top = new Color(0.95f, 0.85f, 1f); bottom = new Color(0.55f, 0.3f, 0.95f); break;
        }
    }

    public static void Show(TextMeshProUGUI template, int level, Vector2 offset)
    {
        Colors(level, out Color top, out Color bottom);
        Show(template, Word(level), top, bottom, 0.85f + 0.08f * Mathf.Clamp(level, 1, 6), level >= 3, offset);
    }

    public static void Show(TextMeshProUGUI template, string key, Color top, Color bottom, float size, bool rays, Vector2 offset)
    {
        if (template == null) return;
        // Onceki yazi hemen kuculup kaybolsun: ust uste binmesin.
        if (current != null)
        {
            var old = current;
            DOTween.Kill(old);
            old.DOKill();
            old.DOScale(0f, 0.12f).SetEase(Ease.InBack).SetLink(old.gameObject).OnComplete(() => Object.Destroy(old.gameObject));
        }
        var parent = (RectTransform)template.transform.parent;

        // Kap: yazi + isinlar birlikte hareket eder.
        var holder = new GameObject("Callout", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(parent, false);
        var tr = template.rectTransform;
        holder.anchorMin = tr.anchorMin;
        holder.anchorMax = tr.anchorMax;
        holder.pivot = new Vector2(0.5f, 0.5f);
        holder.sizeDelta = tr.sizeDelta;
        holder.anchoredPosition = tr.anchoredPosition + offset;
        holder.SetAsLastSibling();
        current = holder;

        if (rays) AddRays(holder, top, size);

        var text = Object.Instantiate(template, holder);
        text.name = "CalloutText";
        text.gameObject.SetActive(true);
        text.DOKill();
        text.transform.DOKill();
        var rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1000f, 220f);
        rt.localScale = Vector3.one;
        text.text = Loc.T(key);
        text.fontSize = template.fontSize * size;
        text.color = Color.white;
        text.alpha = 1f;
        text.enableVertexGradient = true;
        text.colorGradient = new VertexGradient(top, top, bottom, bottom);
        text.raycastTarget = false;

        float tilt = Random.Range(-7f, 7f);
        holder.localScale = Vector3.zero;
        holder.localEulerAngles = new Vector3(0f, 0f, -tilt * 2f);
        var group = holder.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;

        DOTween.Sequence()
            .Append(holder.DOScale(1.25f, 0.16f).SetEase(Ease.OutQuad))
            .Join(holder.DOLocalRotate(new Vector3(0f, 0f, tilt), 0.25f).SetEase(Ease.OutBack))
            .Append(holder.DOScale(1f, 0.18f).SetEase(Ease.OutBack))
            .Append(rt.DOPunchScale(new Vector3(0.06f, -0.06f, 0f), 0.3f, 4))
            .AppendInterval(0.35f)
            .Append(holder.DOAnchorPosY(holder.anchoredPosition.y + 90f, 0.4f).SetEase(Ease.InQuad))
            .Join(group.DOFade(0f, 0.4f))
            .SetTarget(holder)
            .SetLink(holder.gameObject)
            .OnComplete(() => Object.Destroy(holder.gameObject));
    }

    // Yazinin arkasinda yavasca donen, buyuyup kaybolan isinlar.
    private static void AddRays(RectTransform holder, Color color, float size)
    {
        if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        var rays = new GameObject("Rays", typeof(RectTransform)).GetComponent<RectTransform>();
        rays.SetParent(holder, false);
        rays.sizeDelta = Vector2.zero;
        const int count = 12;
        for (int i = 0; i < count; i++)
        {
            var ray = new GameObject("Ray", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            ray.SetParent(rays, false);
            ray.pivot = new Vector2(0.5f, 0f);
            ray.sizeDelta = new Vector2(i % 2 == 0 ? 26f : 14f, (i % 2 == 0 ? 330f : 230f) * size);
            ray.localEulerAngles = new Vector3(0f, 0f, i * 360f / count);
            var img = ray.GetComponent<Image>();
            img.sprite = white;
            img.color = new Color(color.r, color.g, color.b, i % 2 == 0 ? 0.3f : 0.18f);
            img.raycastTarget = false;
        }
        rays.localScale = Vector3.one * 0.2f;
        rays.DOScale(1f, 0.35f).SetEase(Ease.OutCubic).SetLink(rays.gameObject);
        rays.DOLocalRotate(new Vector3(0f, 0f, 60f), 1.4f, RotateMode.LocalAxisAdd).SetEase(Ease.Linear).SetLink(rays.gameObject);
    }
}
