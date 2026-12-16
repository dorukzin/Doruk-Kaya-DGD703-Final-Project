using System;
using System.Collections.Generic;
using System.Globalization;

public enum GoalType { Collect, Curtain, Ice, Chain, Box }

public class PuzzleGoal
{
    public GoalType Type;
    public int Color;
    public int Amount;
}

// Bir eslestirme bolumu (Resources/PuzzleLevels.txt'den okunur).
// Bicim: "level N" ile baslar; title, moves, colors, goal collect <renk> n | goal curtain|ice|chain|box n,
// stars a b c, reward n, intro <mekanik>, wall x y, conveyor x1 y1 x2 y2 ..., teleport x1 y1 x2 y2,
// place <guc> x y, unlock superpick|firework|smoke; en sonda board + satirlar (ustten alta):
// . normal, # delik, C perde, D cift perde, I buz, J cift buz, Z zincirli tas, B kutu, K cift kutu,
// X kasa (2x2), R davul. Istege bagli "overlay" satirlari ayni hucreye ek buz (I/J) ya da zincir (Z) koyar.
// Koordinatlar tahta koordinati: x soldan, y alttan (0 = alt satir).
public class PuzzleLevel
{
    public const int ReplayReward = 5;
    public const int MinSide = 4, MaxSide = 9;
    public static readonly string[] ColorNames = { "red", "blue", "green", "yellow", "purple", "orange" };

    public int Number;
    public string Title = "";
    public int Moves = 20;
    public int Colors = 4;
    public List<PuzzleGoal> Goals = new List<PuzzleGoal>();
    public int[] StarScores = new int[3];
    public int Reward = 20;
    public string Intro = "";
    public int Width = 8;
    public int Height = 8;
    public bool[,] Playable;
    public int[,] Curtains;
    public int[,] Ice;
    public bool[,] Chain;
    public List<(BlockType type, int hp, List<GridPos> cells)> BlockDefs = new List<(BlockType, int, List<GridPos>)>();
    public List<GridPos> Walls = new List<GridPos>();
    public List<List<GridPos>> ConveyorDefs = new List<List<GridPos>>();
    public List<(GridPos a, GridPos b)> TeleportDefs = new List<(GridPos, GridPos)>();
    public List<(Special special, GridPos at)> Places = new List<(Special, GridPos)>();
    public SpecialUnlock Unlocks;

    public static readonly string[] PlaceNames = { "speakerrow", "speakercolumn", "amp", "pick", "superpick", "firework", "smoke" };
    private static readonly Special[] PlaceSpecials =
        { Special.SpeakerRow, Special.SpeakerColumn, Special.Amp, Special.Pick, Special.SuperPick, Special.Firework, Special.Smoke };

    public int IceCount
    {
        get
        {
            int n = 0;
            if (Ice != null) foreach (int c in Ice) if (c > 0) n++;
            return n;
        }
    }

    public int ChainCount
    {
        get
        {
            int n = 0;
            if (Chain != null) foreach (bool c in Chain) if (c) n++;
            return n;
        }
    }

    public int BoxCount => BlockDefs.FindAll(b => b.type != BlockType.Drum).Count;

    // Her onlugun son bolumu zor bolumdur (haritada kirmizi pena).
    // Her onlugun 10. bolumu zor; yeni bir seyi tanitan bolum zor sayilmaz.
    public bool IsHard => Number % 10 == 0 && string.IsNullOrEmpty(Intro);

    public int CurtainCount
    {
        get
        {
            int n = 0;
            if (Curtains != null) foreach (int c in Curtains) if (c > 0) n++;
            return n;
        }
    }

    public bool HasDoubleCurtain
    {
        get
        {
            if (Curtains != null) foreach (int c in Curtains) if (c > 1) return true;
            return false;
        }
    }

    public Match3Board CreateBoard(int seed)
    {
        var b = new Match3Board(Width, Height, Colors, Playable, Curtains, seed);
        b.Unlocks = Unlocks;
        foreach (var d in BlockDefs) b.AddBlock(d.type, d.hp, d.cells.ToArray());
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var p = new GridPos(x, y);
                if (Ice != null && Ice[x, y] > 0) b.SetIce(p, Ice[x, y]);
                if (Chain != null && Chain[x, y]) b.SetChain(p, true);
            }
        foreach (var w in Walls) b.SetWallRight(w, true);
        foreach (var c in ConveyorDefs) b.AddConveyor(c);
        foreach (var t in TeleportDefs) b.AddTeleport(t.a, t.b);
        foreach (var pl in Places) b.SetPiece(pl.at, new Piece(-1, pl.special));
        return b;
    }

    public string GoalText
    {
        get
        {
            var lines = new List<string>();
            foreach (var g in Goals)
            {
                switch (g.Type)
                {
                    case GoalType.Collect: lines.Add(Loc.F("COLLECT {0} {1}", g.Amount, Loc.T(ColorNames[g.Color].ToUpperInvariant()))); break;
                    case GoalType.Curtain: lines.Add(Loc.F("OPEN {0} CURTAINS", g.Amount)); break;
                    case GoalType.Ice: lines.Add(Loc.F("BREAK {0} ICE", g.Amount)); break;
                    case GoalType.Chain: lines.Add(Loc.F("BREAK {0} CHAINS", g.Amount)); break;
                    case GoalType.Box: lines.Add(Loc.F("BREAK {0} BOXES", g.Amount)); break;
                }
            }
            return string.Join("\n", lines);
        }
    }

    // Bolum kartindaki etiketler (Ingilizce anahtar; gosterirken Loc.T).
    public List<string> Tags
    {
        get
        {
            var tags = new List<string>();
            if (IsHard) tags.Add("HARD");
            if (HasDoubleCurtain) tags.Add("DOUBLE CURTAINS");
            else if (CurtainCount > 0) tags.Add("CURTAINS");
            if (IceCount > 0) tags.Add("ICE");
            if (ChainCount > 0) tags.Add("CHAINS");
            if (BoxCount > 0) tags.Add("BOXES");
            if (Colors >= 5) tags.Add(Colors + " COLORS");
            return tags;
        }
    }

    public static List<PuzzleLevel> Parse(string text, out List<string> errors)
    {
        var errs = new List<string>();
        errors = errs;
        var result = new List<PuzzleLevel>();
        PuzzleLevel cur = null;
        List<string> rows = null;
        List<string> overlay = null;
        bool inOverlay = false;
        bool hasStars = false;

        void Finish()
        {
            if (cur == null) return;
            string at = "level " + cur.Number + ": ";
            if (rows == null || rows.Count == 0) errs.Add(at + "no board");
            else
            {
                int h = rows.Count;
                int w = rows[0].Length;
                if (h < MinSide || h > MaxSide) errs.Add(at + "board height must be " + MinSide + "-" + MaxSide + " (is " + h + ")");
                if (w < MinSide || w > MaxSide) errs.Add(at + "board width must be " + MinSide + "-" + MaxSide + " (is " + w + ")");
                cur.Width = w;
                cur.Height = h;
                cur.Playable = new bool[w, h];
                cur.Curtains = new int[w, h];
                cur.Ice = new int[w, h];
                cur.Chain = new bool[w, h];
                for (int r = 0; r < h; r++)
                {
                    string row = rows[r];
                    if (row.Length != w) errs.Add(at + "board width must match the first row (row " + (r + 1) + " is " + row.Length + ")");
                    int y = h - 1 - r;
                    for (int x = 0; x < w; x++)
                    {
                        char c = x < row.Length ? row[x] : '#';
                        switch (c)
                        {
                            case '.': cur.Playable[x, y] = true; break;
                            case '#': cur.Playable[x, y] = false; break;
                            case 'C': cur.Playable[x, y] = true; cur.Curtains[x, y] = 1; break;
                            case 'D': cur.Playable[x, y] = true; cur.Curtains[x, y] = 2; break;
                            case 'I': cur.Playable[x, y] = true; cur.Ice[x, y] = 1; break;
                            case 'J': cur.Playable[x, y] = true; cur.Ice[x, y] = 2; break;
                            case 'Z': cur.Playable[x, y] = true; cur.Chain[x, y] = true; break;
                            case 'B': cur.Playable[x, y] = true; cur.BlockDefs.Add((BlockType.Box, 1, new List<GridPos> { new GridPos(x, y) })); break;
                            case 'K': cur.Playable[x, y] = true; cur.BlockDefs.Add((BlockType.Box, 2, new List<GridPos> { new GridPos(x, y) })); break;
                            case 'R': cur.Playable[x, y] = true; cur.BlockDefs.Add((BlockType.Drum, 4, new List<GridPos> { new GridPos(x, y) })); break;
                            case 'X': cur.Playable[x, y] = true; break;
                            default: errs.Add(at + "bad board char '" + c + "'"); cur.Playable[x, y] = true; break;
                        }
                    }
                }
            }
            if (cur.Playable != null)
            {
                int w = cur.Width, h = cur.Height;
                // Kasalar: soldan saga, ustten alta; her X kendi sag/alt komsulariyla 2x2 olmali.
                var crateCells = new bool[w, h];
                for (int r = 0; r < h && rows != null && r < rows.Count; r++)
                    for (int x = 0; x < w && x < rows[r].Length; x++) if (rows[r][x] == 'X') crateCells[x, h - 1 - r] = true;
                for (int y = h - 1; y >= 0; y--)
                    for (int x = 0; x < w; x++)
                    {
                        if (!crateCells[x, y]) continue;
                        bool ok = x + 1 < w && y - 1 >= 0 && crateCells[x + 1, y] && crateCells[x, y - 1] && crateCells[x + 1, y - 1];
                        if (!ok) { errs.Add(at + "crate must be a 2x2 block of X at " + new GridPos(x, y)); crateCells[x, y] = false; continue; }
                        var cellsOf = new List<GridPos> { new GridPos(x, y), new GridPos(x + 1, y), new GridPos(x, y - 1), new GridPos(x + 1, y - 1) };
                        foreach (var c in cellsOf) crateCells[c.X, c.Y] = false;
                        cur.BlockDefs.Add((BlockType.Crate, 3, cellsOf));
                    }
                if (overlay != null)
                {
                    if (overlay.Count != h) errs.Add(at + "overlay must have " + h + " rows");
                    for (int r = 0; r < overlay.Count && r < h; r++)
                        for (int x = 0; x < overlay[r].Length && x < w; x++)
                        {
                            int y = h - 1 - r;
                            switch (overlay[r][x])
                            {
                                case '.': break;
                                case 'I': cur.Ice[x, y] = 1; break;
                                case 'J': cur.Ice[x, y] = 2; break;
                                case 'Z': cur.Chain[x, y] = true; break;
                                default: errs.Add(at + "bad overlay char '" + overlay[r][x] + "'"); break;
                            }
                        }
                }
                bool Inside(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < w && p.Y < h && cur.Playable[p.X, p.Y];
                bool Blocked(GridPos p) => cur.BlockDefs.Exists(b => b.cells.Contains(p));
                foreach (var b in cur.BlockDefs)
                    foreach (var c in b.cells)
                        if (cur.Curtains[c.X, c.Y] > 0 || cur.Chain[c.X, c.Y]) errs.Add(at + "block cell has a curtain or chain at " + c);
                foreach (var wl in cur.Walls)
                    if (!Inside(wl) || wl.X + 1 >= w) errs.Add(at + "bad wall at " + wl);
                foreach (var loop in cur.ConveyorDefs)
                    foreach (var c in loop)
                        if (!Inside(c) || Blocked(c)) errs.Add(at + "bad conveyor cell " + c);
                foreach (var t in cur.TeleportDefs)
                    if (!Inside(t.a) || !Inside(t.b) || Blocked(t.a) || Blocked(t.b)) errs.Add(at + "bad teleport");
                foreach (var pl in cur.Places)
                    if (!Inside(pl.at) || Blocked(pl.at) || cur.Curtains[pl.at.X, pl.at.Y] > 0 || cur.Chain[pl.at.X, pl.at.Y])
                        errs.Add(at + "bad place cell " + pl.at);
                foreach (var g in cur.Goals)
                {
                    if (g.Type == GoalType.Ice && g.Amount > cur.IceCount) errs.Add(at + "ice goal " + g.Amount + " is more than the " + cur.IceCount + " ice cells");
                    if (g.Type == GoalType.Chain && g.Amount > cur.ChainCount) errs.Add(at + "chain goal " + g.Amount + " is more than the " + cur.ChainCount + " chains");
                    if (g.Type == GoalType.Box && g.Amount > cur.BoxCount) errs.Add(at + "box goal " + g.Amount + " is more than the " + cur.BoxCount + " boxes");
                }
            }
            if (cur.Goals.Count == 0) errs.Add(at + "no goal");
            int curtainCells = 0;
            if (cur.Curtains != null) foreach (int k in cur.Curtains) if (k > 0) curtainCells++;
            foreach (var g in cur.Goals)
                if (g.Type == GoalType.Curtain && g.Amount < curtainCells)
                    errs.Add(at + "curtain goal " + g.Amount + " is less than the " + curtainCells + " curtains on the board");
            if (!hasStars) errs.Add(at + "no stars");
            foreach (var g in cur.Goals)
                if (g.Type == GoalType.Collect && g.Color >= cur.Colors) errs.Add(at + "goal color not on board");
            result.Add(cur);
            cur = null;
            rows = null;
            overlay = null;
            inOverlay = false;
        }

        string[] lines = (text ?? "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r').Trim();
            if (rows != null)
            {
                if (line == "overlay")
                {
                    overlay = new List<string>();
                    inOverlay = true;
                    continue;
                }
                if (line.Length > 0 && !line.StartsWith("level ", StringComparison.Ordinal) && !line.StartsWith("//", StringComparison.Ordinal))
                {
                    (inOverlay ? overlay : rows).Add(line);
                    continue;
                }
                if (line.Length == 0) { continue; }
            }
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal) || (line.StartsWith("#", StringComparison.Ordinal) && rows == null)) continue;

            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string key = parts[0];
            string rest = line.Length > key.Length ? line.Substring(key.Length).Trim() : "";

            if (key == "level")
            {
                Finish();
                cur = new PuzzleLevel();
                hasStars = false;
                if (parts.Length < 2 || !TryInt(parts[1], out cur.Number)) errs.Add("line " + (i + 1) + ": bad level number");
                continue;
            }
            if (cur == null) { errs.Add("line " + (i + 1) + ": text before first level"); continue; }
            string where = "level " + cur.Number + " (line " + (i + 1) + "): ";

            switch (key)
            {
                case "title": cur.Title = rest; break;
                case "moves": if (!TryInt(rest, out cur.Moves) || cur.Moves <= 0) errs.Add(where + "bad moves"); break;
                case "colors":
                    if (!TryInt(rest, out cur.Colors) || cur.Colors < 3 || cur.Colors > 6) errs.Add(where + "colors must be 3-6");
                    break;
                case "reward": if (!TryInt(rest, out cur.Reward)) errs.Add(where + "bad reward"); break;
                case "intro": cur.Intro = rest; break;
                case "stars":
                    hasStars = true;
                    if (parts.Length != 4) { errs.Add(where + "stars needs 3 numbers"); break; }
                    for (int k = 0; k < 3; k++)
                        if (!TryInt(parts[k + 1], out cur.StarScores[k])) errs.Add(where + "bad star score");
                    break;
                case "goal":
                    if (parts.Length == 4 && parts[1] == "collect")
                    {
                        int color = Array.IndexOf(ColorNames, parts[2]);
                        if (color < 0 || !TryInt(parts[3], out int n) || n <= 0) errs.Add(where + "bad collect goal");
                        else cur.Goals.Add(new PuzzleGoal { Type = GoalType.Collect, Color = color, Amount = n });
                    }
                    else if (parts.Length == 3 && parts[1] == "curtain" && TryInt(parts[2], out int c) && c > 0)
                        cur.Goals.Add(new PuzzleGoal { Type = GoalType.Curtain, Amount = c });
                    else if (parts.Length == 3 && (parts[1] == "ice" || parts[1] == "chain" || parts[1] == "box") && TryInt(parts[2], out int k) && k > 0)
                        cur.Goals.Add(new PuzzleGoal { Type = parts[1] == "ice" ? GoalType.Ice : parts[1] == "chain" ? GoalType.Chain : GoalType.Box, Amount = k });
                    else errs.Add(where + "bad goal");
                    break;
                case "board": rows = new List<string>(); break;
                case "wall":
                    if (TryPoints(parts, 1, out var wp) && wp.Count == 1) cur.Walls.Add(wp[0]);
                    else errs.Add(where + "bad wall");
                    break;
                case "conveyor":
                    if (TryPoints(parts, 1, out var cp) && cp.Count >= 2) cur.ConveyorDefs.Add(cp);
                    else errs.Add(where + "bad conveyor");
                    break;
                case "teleport":
                    if (TryPoints(parts, 1, out var tp) && tp.Count == 2) cur.TeleportDefs.Add((tp[0], tp[1]));
                    else errs.Add(where + "bad teleport");
                    break;
                case "place":
                {
                    int idx = parts.Length == 4 ? Array.IndexOf(PlaceNames, parts[1]) : -1;
                    if (idx >= 0 && TryPoints(parts, 2, out var pp) && pp.Count == 1) cur.Places.Add((PlaceSpecials[idx], pp[0]));
                    else errs.Add(where + "bad place");
                    break;
                }
                case "unlock":
                    if (rest == "superpick") cur.Unlocks |= SpecialUnlock.SuperPick;
                    else if (rest == "firework") cur.Unlocks |= SpecialUnlock.Firework;
                    else if (rest == "smoke") cur.Unlocks |= SpecialUnlock.Smoke;
                    else errs.Add(where + "bad unlock");
                    break;
                default: errs.Add(where + "unknown key '" + key + "'"); break;
            }
        }
        Finish();
        return result;
    }

    private static bool TryPoints(string[] parts, int from, out List<GridPos> points)
    {
        points = new List<GridPos>();
        if ((parts.Length - from) % 2 != 0 || parts.Length - from < 2) return false;
        for (int i = from; i + 1 < parts.Length; i += 2)
        {
            if (!TryInt(parts[i], out int x) || !TryInt(parts[i + 1], out int y)) return false;
            points.Add(new GridPos(x, y));
        }
        return true;
    }

    private static bool TryInt(string s, out int value) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
}

// Bolumlerin gectigi mekanlar: her mekanin kendi arka plani ve adi var.
public static class PuzzleLocations
{
    public const int LevelsPerLocation = 25;
    private static readonly string[] Names = { "MUSIC SHOP", "MINI CONCERT HALL" };

    public static int Count => Names.Length;
    public static int Index(int levelNumber) => System.Math.Max(0, (levelNumber - 1) / LevelsPerLocation) % Names.Length;
    public static string NameKey(int levelNumber) => Names[Index(levelNumber)];
}
