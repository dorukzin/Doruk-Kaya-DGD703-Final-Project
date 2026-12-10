using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// UI icin hafif "parcacik patlamasi": kucuk kareler merkezden disari firlar, doner, kuculur ve kaybolur.
// Canvas Screen Space Overlay oldugu icin ParticleSystem yerine DOTween ile yapildi.
public static class UIBurst
{
    public static void Spawn(RectTransform layer, Vector2 position, Sprite sprite, Color color, int count, float distance)
    {
        if (layer == null) return;

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("BurstPiece", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(layer, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            float size = Random.Range(12f, 26f);
            rect.sizeDelta = new Vector2(size, size);
            rect.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 90f));

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;

            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
            Vector2 target = position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance * Random.Range(0.6f, 1.1f);
            float duration = Random.Range(0.35f, 0.55f);

            DOTween.Sequence()
                .Join(DOTween.To(() => rect.anchoredPosition, value => rect.anchoredPosition = value, target, duration).SetEase(Ease.OutCubic))
                .Join(rect.DOScale(0f, duration).SetEase(Ease.InQuad))
                .Join(rect.DORotate(new Vector3(0f, 0f, Random.Range(-240f, 240f)), duration, RotateMode.LocalAxisAdd))
                .SetLink(go)
                .OnComplete(() => Object.Destroy(go));
        }
    }
}
