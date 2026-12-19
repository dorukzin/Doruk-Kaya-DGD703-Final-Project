using System;
using UnityEngine;

[Serializable]
public class SkinData
{
    public string name;
    public int price;
    public Sprite sprite;
    public Color color = Color.white;
    [Tooltip("Derece / saniye. Yuvarlak olmayan sekiller yavasca doner.")]
    public float spin;
    [Tooltip("Renk surekli gokkusagi gibi degisir.")]
    public bool rainbow;
    [Tooltip("Sprite kendi renginde (boyali pena): cekirdek boyanmaz, renk sadece arkadaki isiga gider.")]
    public bool fullColor;
}

// Magazadaki penalarin listesi (eskiden toplardi). Assets/Resources/SkinLibrary.asset olarak durur,
// Tools > LEAPLINE > Build All Scenes ile (sekil sprite'lari dahil) uretilir.
[CreateAssetMenu(fileName = "SkinLibrary", menuName = "LEAPLINE/Skin Library")]
public class SkinLibrary : ScriptableObject
{
    public SkinData[] skins;

    private static SkinLibrary instance;

    public static SkinLibrary Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<SkinLibrary>("SkinLibrary");
            return instance;
        }
    }

    public int Count => skins == null ? 0 : skins.Length;

    public SkinData Get(int index) => Count == 0 ? null : skins[Mathf.Clamp(index, 0, Count - 1)];
}
