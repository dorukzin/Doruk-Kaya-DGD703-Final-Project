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
    public Sprite SuperPick;
    public Sprite Firework;
    public Sprite Smoke;
    public Sprite Ice1;
    public Sprite Ice2;
    public Sprite Chain;
    public Sprite ChainLink;
    public Sprite Box1;
    public Sprite Box2;
    public Sprite Crate1;
    public Sprite Crate2;
    public Sprite Crate3;
    public Sprite Drum;
    public Sprite Cable;
    public Sprite ConveyorArrow;
    public Sprite Teleport;
    public Sprite SmokeCloud;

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
            case Special.SuperPick: return SuperPick != null ? SuperPick : Pick;
            case Special.Firework: return Firework != null ? Firework : Amp;
            case Special.Smoke: return Smoke != null ? Smoke : Amp;
            default: return null;
        }
    }

    public Sprite IceSprite(int layers) => layers >= 2 ? Ice2 : layers == 1 ? Ice1 : null;

    public Sprite BlockSprite(Block block)
    {
        switch (block.Type)
        {
            case BlockType.Crate: return block.Hp >= 3 ? Crate3 : block.Hp == 2 ? Crate2 : Crate1;
            case BlockType.Drum: return Drum;
            default: return block.Hp >= 2 ? Box2 : Box1;
        }
    }

    public Sprite GoalSprite(PuzzleGoal goal)
    {
        switch (goal.Type)
        {
            case GoalType.Curtain: return Curtain1;
            case GoalType.Ice: return Ice1;
            case GoalType.Chain: return Chain;
            case GoalType.Box: return Box1;
            default: return ColorSprite(goal.Color);
        }
    }

    public Sprite CurtainSprite(int layers) => layers >= 2 ? Curtain2 : layers == 1 ? Curtain1 : null;
}
