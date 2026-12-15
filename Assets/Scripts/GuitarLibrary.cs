using System;
using UnityEngine;

public enum GuitarBody
{
    Acoustic,
    Electric
}

[Serializable]
public class GuitarDesign
{
    public string name;
    public int price;
    public GuitarBody body;
    [Tooltip("Gitar sapi: tahta, perdeler ve isaret noktalari. Dikeyde tekrar eder ve oyunda asagi akar.")]
    public Texture2D neckTexture;
    [Tooltip("Ekranin altindaki gitar govdesi (ses deligi ya da manyetikler).")]
    public Sprite bodySprite;
    [Tooltip("Magaza kartindaki kucuk gitar.")]
    public Sprite previewSprite;
    [Tooltip("Kalin (sarimli) tellerin rengi: E, A, D.")]
    public Color woundString = new Color(0.8f, 0.62f, 0.38f);
    [Tooltip("Ince (duz) tellerin rengi: G, B, e.")]
    public Color plainString = new Color(0.9f, 0.92f, 0.95f);
}

// Magazadaki gitarlarin listesi (arka plan). Assets/Resources/GuitarLibrary.asset olarak durur,
// Tools > LEAPLINE > Build All Scenes ile (dokular ve sprite'lar dahil) uretilir.
[CreateAssetMenu(fileName = "GuitarLibrary", menuName = "LEAPLINE/Guitar Library")]
public class GuitarLibrary : ScriptableObject
{
    public GuitarDesign[] guitars;
    [Tooltip("Sap dokusunun bir tekrarinin ekrandaki yuksekligi (px). 4 perde araligi.")]
    public float neckPeriod = 1600f;

    private static GuitarLibrary instance;

    public static GuitarLibrary Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<GuitarLibrary>("GuitarLibrary");
            return instance;
        }
    }

    public int Count => guitars == null ? 0 : guitars.Length;

    public GuitarDesign Get(int index) => Count == 0 ? null : guitars[Mathf.Clamp(index, 0, Count - 1)];

    public static GuitarDesign Selected => Instance == null ? null : Instance.Get(PlayerData.SelectedGuitar);
}
