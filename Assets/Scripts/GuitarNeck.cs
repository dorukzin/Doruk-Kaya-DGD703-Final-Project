using UnityEngine;
using UnityEngine.UI;

// Arka plan: gitar sapi (tahta, perdeler, isaret noktalari) ve ekranin altinda gitarin govdesi.
// Sap pistin hiziyla asagi akar (hiz hissini perdeler verir), govde sabit durur.
// Hangi gitarin gorunecegi magazadan secilir (PlayerData.SelectedGuitar).
// Kayma miktari sahneler arasinda korunur: menuden oyuna geciste perdeler ziplamaz.
public class GuitarNeck : MonoBehaviour
{
    [SerializeField] private RawImage neck;
    [SerializeField] private Image body;
    [Tooltip("Kendi kendine akma hizi (px/s). Menude yavas akar, oyunda 0 (GameManager kaydirir).")]
    [SerializeField] private float idleSpeed;
    [Tooltip("-1 = oyuncunun secili gitari")]
    [SerializeField] private int designIndex = -1;

    private static float offset;
    private float period = 1600f;

    private void Start()
    {
        Apply();
    }

    public void Apply()
    {
        Apply(designIndex < 0 ? PlayerData.SelectedGuitar : designIndex);
    }

    public void Apply(int index)
    {
        GuitarLibrary library = GuitarLibrary.Instance;
        if (library == null || library.Count == 0) return;

        GuitarDesign design = library.Get(index);
        period = Mathf.Max(1f, library.neckPeriod);
        if (neck != null) neck.texture = design.neckTexture;
        if (body != null)
        {
            body.sprite = design.bodySprite;
            body.enabled = design.bodySprite != null;
        }
        UpdateUv();
    }

    // Ozel sahne (50. bolum piyanonun ici): sap dokusu ve alttaki govde disaridan verilir.
    public void ApplyCustom(Texture texture, Sprite bodySprite)
    {
        if (neck != null && texture != null) neck.texture = texture;
        if (body != null && bodySprite != null)
        {
            body.sprite = bodySprite;
            body.enabled = true;
        }
        UpdateUv();
    }

    private void Update()
    {
        if (idleSpeed != 0f) Scroll(idleSpeed * Time.unscaledDeltaTime);
    }

    // Pist kadar asagi kaydirir (piksel).
    public void Scroll(float pixels)
    {
        offset = Mathf.Repeat(offset + pixels / period, 1f);
        UpdateUv();
    }

    private void OnRectTransformDimensionsChange()
    {
        UpdateUv();
    }

    private void UpdateUv()
    {
        if (neck == null) return;
        float height = neck.rectTransform.rect.height;
        neck.uvRect = new Rect(0f, offset, 1f, height / period);
    }
}
