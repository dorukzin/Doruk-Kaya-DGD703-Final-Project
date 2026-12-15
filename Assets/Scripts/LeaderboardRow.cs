using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Liderlik tablosunda bir satir: sira rozeti (ilk uce altin / gumus / bronz, birinciye tac), isim ve skor.
// Oyuncunun kendi satiri altin renkli kart olur.
public class LeaderboardRow : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Sprite rowSprite;
    [SerializeField] private Sprite meSprite;
    [SerializeField] private Image badge;
    [SerializeField] private TextMeshProUGUI rank;
    [SerializeField] private GameObject crown;
    [SerializeField] private TextMeshProUGUI playerName;
    [SerializeField] private TextMeshProUGUI score;
    [SerializeField] private Color goldColor = new Color(1f, 0.79f, 0.29f);
    [SerializeField] private Color silverColor = new Color(0.85f, 0.87f, 0.95f);
    [SerializeField] private Color bronzeColor = new Color(0.9f, 0.6f, 0.36f);
    [SerializeField] private Color plainColor = new Color(0.16f, 0.13f, 0.35f);
    [SerializeField] private Color medalText = new Color(0.11f, 0.07f, 0.21f);
    [SerializeField] private Color plainText = Color.white;

    public void Show(BoardRow row)
    {
        bool ranked = row.Rank > 0;
        rank.text = ranked ? row.Rank.ToString() : "-";
        playerName.text = row.IsMe ? row.Name + "  (YOU)" : row.Name;
        score.text = row.Score >= 0 ? row.Score.ToString() : "-";

        Color color = row.Rank == 1 ? goldColor : row.Rank == 2 ? silverColor : row.Rank == 3 ? bronzeColor : plainColor;
        badge.color = color;
        rank.color = ranked && row.Rank <= 3 ? medalText : plainText;
        if (crown != null) crown.SetActive(row.Rank == 1);
        if (background != null) background.sprite = row.IsMe ? meSprite : rowSprite;
    }
}
