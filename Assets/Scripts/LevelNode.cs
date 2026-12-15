using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Haritadaki tek bir bolum: gitar penasi, ustunde numara, altinda yildizlar.
// Altin = bitti, yesil = siradaki, koyu + kilit = kilitli, kirmizi + tac = BOSS bolumu.
public class LevelNode : MonoBehaviour
{
    [SerializeField] private Image pick;
    [SerializeField] private TextMeshProUGUI number;
    [SerializeField] private Image[] stars;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private GameObject crown;
    [SerializeField] private Button button;

    public int Level { get; private set; }
    public Button Button => button;
    public RectTransform Rect => (RectTransform)transform;

    public void Show(int level, Sprite pickSprite, bool locked, int starCount, Sprite starFull, Sprite starEmpty, bool boss)
    {
        Level = level;
        pick.sprite = pickSprite;
        number.text = level.ToString();
        number.gameObject.SetActive(!locked);
        if (lockIcon != null) lockIcon.SetActive(locked);
        if (crown != null) crown.SetActive(boss);

        bool cleared = starCount > 0;
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].gameObject.SetActive(cleared);
            stars[i].sprite = i < starCount ? starFull : starEmpty;
        }
    }
}
