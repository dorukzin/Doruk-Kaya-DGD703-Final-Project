using System;
using System.Collections.Generic;

// Eslestirme tahtasinin temel tipleri (saf C#, Unity'den bagimsiz).

public struct GridPos : IEquatable<GridPos>
{
    public int X;
    public int Y; // 0 = alt satir

    public GridPos(int x, int y) { X = x; Y = y; }

    public bool IsAdjacent(GridPos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y) == 1;

    public bool Equals(GridPos other) => X == other.X && Y == other.Y;
    public override bool Equals(object obj) => obj is GridPos g && Equals(g);
    public override int GetHashCode() => X * 397 + Y;
    public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
    public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
    public override string ToString() => "(" + X + "," + Y + ")";
}

public enum Special { None, SpeakerRow, SpeakerColumn, Amp, Pick, SuperPick, Firework, Smoke }

// Bolumle acilan yeni guclendirmeler (acik degilse eski kurallar: 5+3 -> Pena, kare -> Amfi, T -> Amfi).
[Flags]
public enum SpecialUnlock { None = 0, SuperPick = 1, Firework = 2, Smoke = 4 }

public struct Piece
{
    public int Color;       // -1 = renksiz (bos ya da guclendirme: hoparlor, amfi, pena renksiz esyadir)
    public Special Special;

    public Piece(int color, Special special) { Color = color; Special = special; }

    public bool IsEmpty => Color < 0 && Special == Special.None;
    public bool IsSpecial => Special != Special.None;

    public static readonly Piece Empty = new Piece(-1, Special.None);
    public override string ToString() => IsEmpty ? "." : Special == Special.None ? Color.ToString() : Special + ":" + Color;
}

public class MatchGroup
{
    public List<GridPos> Cells = new List<GridPos>();
    public Special Creates;
    public GridPos Origin;
    public int Color;
}

public enum ClearReason { Match, Speaker, Amp, Pick, Combo, Firework, Smoke }

// Bir zincir halkasi: gorunum bunu sirayla canlandirir.
public class ResolveStep
{
    public List<(GridPos pos, Piece piece, ClearReason reason)> Cleared = new List<(GridPos, Piece, ClearReason)>();
    public List<(GridPos pos, Piece piece)> Created = new List<(GridPos, Piece)>();
    public List<(GridPos pos, Piece piece)> Changed = new List<(GridPos, Piece)>(); // sis: tas yerinde baska tasa donustu
    public List<(GridPos from, GridPos to)> Falls = new List<(GridPos, GridPos)>();
    public List<(GridPos pos, Piece piece)> Spawned = new List<(GridPos, Piece)>();
    public List<(GridPos pos, int left)> CurtainHits = new List<(GridPos, int)>(); // left = kalan kat
    public List<(GridPos pos, int left)> IceHits = new List<(GridPos, int)>();      // left = kalan buz kati
    public List<GridPos> ChainBreaks = new List<GridPos>();
    public List<(int id, int left)> BlockHits = new List<(int, int)>();            // left = kalan can
    public List<Block> BlockGone = new List<Block>();
    public List<(GridPos from, GridPos to)> Moves = new List<(GridPos, GridPos)>(); // bant / teleport kaymasi
    public List<(GridPos from, GridPos to)> Flights = new List<(GridPos, GridPos)>(); // havai fisek ucusu
    public int Combo;
}

// Hucrede tas yerine duran engel (tek ya da cok hucreli). Tek can sayaci vardir.
public enum BlockType { Box, Crate, Drum }

public class Block
{
    public int Id;
    public BlockType Type;
    public int Hp;
    public List<GridPos> Cells = new List<GridPos>();
}

public class SwapResult
{
    public bool Valid;
    public List<ResolveStep> Steps = new List<ResolveStep>();
}
