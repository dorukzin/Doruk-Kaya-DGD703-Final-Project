using System;
using UnityEngine;

// Eslestirme gorselleri (sahne kurucusu doldurur).
[Serializable]
public class PuzzleArt
{
    public Sprite[] Colors = new Sprite[6];
    public Color[] Tints = new Color[6];
    public Sprite SpeakerRow;
    public Sprite SpeakerColumn;
    public Sprite Amp;
    public Sprite Pick;
    public Sprite Cell;
    public Sprite Curtain1;
    public Sprite Curtain2;
    public Sprite Burst;
    public Sprite Beam;
    public Sprite Ring;

    public Sprite ColorSprite(int color) => color >= 0 && color < Colors.Length ? Colors[color] : null;
    public Color Tint(int color) => color >= 0 && color < Tints.Length ? Tints[color] : Color.white;

    public Sprite SpecialSprite(Special special)
    {
        switch (special)
        {
            case Special.SpeakerRow: return SpeakerRow;
            case Special.SpeakerColumn: return SpeakerColumn;
            case Special.Amp: return Amp;
            case Special.Pick: return Pick;
            default: return null;
        }
    }

    public Sprite CurtainSprite(int layers) => layers >= 2 ? Curtain2 : layers == 1 ? Curtain1 : null;
}
