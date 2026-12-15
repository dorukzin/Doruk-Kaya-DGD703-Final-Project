using System;
using System.Collections.Generic;
using System.Globalization;

public enum GoalType { Collect, Curtain }

public class PuzzleGoal
{
    public GoalType Type;
    public int Color;
    public int Amount;
}

// Bir eslestirme bolumu (Resources/PuzzleLevels.txt'den okunur).
// Bicim: "level N" ile baslar; title, moves, colors, goal collect <renk> n | goal curtain n,
// stars a b c, reward n, intro <mekanik>, board + satirlar (ustten alta, . normal, # delik, C perde, D cift perde).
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

    // Her onlugun son bolumu zor bolumdur (haritada kirmizi pena).
    public bool IsHard => Number % 10 == 0;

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

    public Match3Board CreateBoard(int seed) => new Match3Board(Width, Height, Colors, Playable, Curtains, seed);

    public string GoalText
    {
        get
        {
            var lines = new List<string>();
            foreach (var g in Goals)
                lines.Add(g.Type == GoalType.Collect
                    ? Loc.F("COLLECT {0} {1}", g.Amount, Loc.T(ColorNames[g.Color].ToUpperInvariant()))
                    : Loc.F("OPEN {0} CURTAINS", g.Amount));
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
                            default: errs.Add(at + "bad board char '" + c + "'"); cur.Playable[x, y] = true; break;
                        }
                    }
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
        }

        string[] lines = (text ?? "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r').Trim();
            if (rows != null)
            {
                if (line.Length > 0 && !line.StartsWith("level ", StringComparison.Ordinal) && !line.StartsWith("//", StringComparison.Ordinal))
                {
                    rows.Add(line);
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
                    else errs.Add(where + "bad goal");
                    break;
                case "board": rows = new List<string>(); break;
                default: errs.Add(where + "unknown key '" + key + "'"); break;
            }
        }
        Finish();
        return result;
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
    public static int Index(int levelNumber) => System.Math.Min(Names.Length - 1, System.Math.Max(0, (levelNumber - 1) / LevelsPerLocation));
    public static string NameKey(int levelNumber) => Names[Index(levelNumber)];
}
