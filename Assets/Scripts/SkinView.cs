using UnityEngine;
using UnityEngine.UI;

// Bir penayi (cekirdek + glow) secili ya da verilen skin'e boyar.
// Menudeki pena, oyuncunun penasi ve magaza kartlarindaki onizlemeler bunu kullanir.
public class SkinView : MonoBehaviour
{
    [SerializeField] private Image core;
    [SerializeField] private Image glow;
    [SerializeField] private float glowAlpha = 0.6f;
    [Tooltip("-1 = oyuncunun secili topu")]
    [SerializeField] private int skinIndex = -1;

    private SkinData skin;

    private void Start()
    {
        if (skin == null) Apply();
    }

    public void Apply()
    {
        Apply(skinIndex < 0 ? PlayerData.SelectedSkin : skinIndex);
    }

    public void Apply(int index)
    {
        SkinLibrary library = SkinLibrary.Instance;
        if (library == null || library.Count == 0 || core == null) return;

        skin = library.Get(index);
        if (skin.sprite != null) core.sprite = skin.sprite;
        core.rectTransform.localEulerAngles = Vector3.zero;
        SetColor(skin.color);
    }

    private void Update()
    {
        if (skin == null) return;
        if (skin.rainbow) SetColor(Color.HSVToRGB(Mathf.Repeat(Time.time * 0.25f, 1f), 0.6f, 1f));
        if (skin.spin != 0f) core.rectTransform.Rotate(0f, 0f, -skin.spin * Time.deltaTime);
    }

    // Cekirdegin alfasi korunur: oyuncu carpinca yapilan yanip sonme bozulmasin.
    private void SetColor(Color color)
    {
        Color tint = skin != null && skin.fullColor ? Color.white : color;
        tint.a = core.color.a;
        core.color = tint;
        if (glow != null) glow.color = new Color(color.r, color.g, color.b, glowAlpha);
    }
}
