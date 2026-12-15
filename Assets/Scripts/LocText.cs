using TMPro;
using UnityEngine;

// Sahnedeki sabit bir yaziyi secili dile cevirir. Sahne kurucusu her yaziya ekler;
// anahtar, yazinin kuruldugu andaki Ingilizce hali.
// Bir script yaziyi kendisi degistirdiyse (ornek: "LEVEL 7") ona dokunmaz.
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text label;
    private string lastWritten;

    public void SetKey(string english)
    {
        key = english;
    }

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
        lastWritten = key;
        Apply();
        Loc.Changed += Apply;
    }

    private void OnDestroy()
    {
        Loc.Changed -= Apply;
    }

    private void Apply()
    {
        if (label == null || string.IsNullOrEmpty(key)) return;
        if (label.text != lastWritten) return; // baska bir script yaziyi kendine almis
        label.text = Loc.T(key);
        lastWritten = label.text;
    }
}
