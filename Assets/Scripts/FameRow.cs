using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sohret Yolu satiri: ortada basamak numarasi, solda bedava, sagda Superstar odulu.
public class FameRow : MonoBehaviour
{
    [System.Serializable]
    public class Cell
    {
        public Button button;
        public Image background;
        public Image icon;
        public TextMeshProUGUI amount;
        public GameObject check;
        public GameObject lockIcon;
    }

    public TextMeshProUGUI tierText;
    public Image tierBadge;
    public Cell free;
    public Cell star;
}
