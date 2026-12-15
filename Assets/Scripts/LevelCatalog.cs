using System;
using System.Collections.Generic;
using UnityEngine;

// REGULAR modun bolum turleri. Her bolum elle dizilmis bir "sarki"dir (Resources/LevelSongs.txt).
public enum LevelType
{
    Song,    // sarkiyi sonuna kadar cal (notalari topla, kopuk tellerden kac)
    Melody,  // bozuk notalar da var: onlara dokunmak can goturur
    Chase,   // arkadan bir golge kovalar: notalar onu geri iter, kacirilan notalar yaklastirir
    Puzzle,  // sinirli hamle: yolu planla
    Boss     // sarki doner; boss'u notalarla vur, cani bitince kazanirsin
}

// Tek bir bolum: tur + nota kagidi + kurallari degistiren ozellikler.
public class LevelData
{
    public int Number;
    public string Title;
    public LevelType Type;
    public string[] Rows;       // zaman sirasiyla satirlar; her karakter bir tel
    public int Lives = 3;
    public int StartLanes = 3;
    public float Speed = 1f;    // pist hizi carpani (REGULAR'da hiz sabittir)
    public float Gap = 300f;    // iki satir arasi mesafe (px)
    public bool Dark;           // ekranin ustu karanlik: engeller gec gorunur
    public bool Reverse;        // sola kaydirinca saga gider
    public float FlipEvery;     // >0: kontroller her N saniyede bir ters doner
    public bool Strict;         // kacirilan her nota bir can goturur
    public int MoveSlack = 2;   // PUZZLE: en kisa yola eklenen fazladan hamle
    public int BossHp;          // BOSS: yenmek icin gereken nota
    public bool Piano;          // final: piyanonun icinde gecer

    // Nota kagidindan hesaplanir (LevelCatalog.Solve): en iyi yolla toplanabilecek nota ve en az hamle.
    public int BestNotes;
    public int MinMoves;

    // Boss sarkisi bu satirdan itibaren doner (bastaki bos satirlar bir kez gelir).
    public const int LoopStart = LevelCatalog.LeadIn;

    public bool IsBoss => Type == LevelType.Boss;
    public int MoveBudget => MinMoves + MoveSlack;

    // Ilk tamamlamada verilen nota (para birimi). Tekrar oynayinca az bir miktar.
    public int Reward => (10 + Number * 2) * (IsBoss ? 3 : 1);
    public const int ReplayReward = 5;

    public string TypeWord => Type switch
    {
        LevelType.Melody => Loc.T("MELODY"),
        LevelType.Chase => Loc.T("CHASE"),
        LevelType.Puzzle => Loc.T("PUZZLE"),
        LevelType.Boss => Loc.T("BOSS"),
        _ => Loc.T("SONG")
    };

    public string GoalText => Type switch
    {
        LevelType.Melody => Loc.T("PLAY THE MELODY - DODGE THE SOUR NOTES"),
        LevelType.Chase => Loc.T("OUTRUN THE SHADOW TO THE FINAL CHORD"),
        LevelType.Puzzle => Loc.F("REACH THE END IN {0} MOVES", MoveBudget),
        LevelType.Boss => Loc.F("HIT THE BOSS WITH {0} NOTES", BossHp),
        _ => Loc.T("PLAY THE SONG TO THE FINAL CHORD")
    };

    // Bolum kartinda gorunen kucuk etiketler.
    public List<string> Tags
    {
        get
        {
            var tags = new List<string>();
            if (Type != LevelType.Song) tags.Add(TypeWord);
            if (Piano) tags.Add(Loc.T("PIANO"));
            if (Lives < 3) tags.Add(Lives == 1 ? Loc.T("1 HEART") : Loc.F("{0} HEARTS", Lives));
            if (StartLanes > 3) tags.Add(Loc.F("{0} STRINGS", StartLanes));
            if (Speed >= 1.25f) tags.Add(Loc.T("VERY FAST"));
            else if (Speed >= 1.1f) tags.Add(Loc.T("FAST"));
            if (Dark) tags.Add(Loc.T("DARK STAGE"));
            if (Reverse) tags.Add(Loc.T("REVERSED"));
            if (FlipEvery > 0f) tags.Add(Loc.T("FLIPPING"));
            if (Strict) tags.Add(Loc.T("NO MISSES"));
            return tags;
        }
    }
}

// 50 bolum, Resources/LevelSongs.txt'den okunur. Her 10 bolum bir "sahne".
public static class LevelCatalog
{
    public const int LeadIn = 3;      // her sarkinin basina eklenen bos satir (nefes payi)
    public const string SongFile = "LevelSongs";

    private static LevelData[] levels;

    private static LevelData[] Levels => levels ??= Load();

    public static int Count => Levels.Length;

    public static LevelData Get(int number) => Levels[Mathf.Clamp(number, 1, Levels.Length) - 1];

    public static string StageName(int number)
    {
        string[] stages = { "WARM UP", "GROOVE", "SOLO", "ENCORE", "LEGEND" };
        return stages[Mathf.Clamp((number - 1) / 10, 0, stages.Length - 1)];
    }

    // Nota degeri: altin nota 5 sayar.
    public static int NoteValue(char cell) => cell == 'o' ? 1 : cell == '*' ? 5 : 0;

    public static bool IsHazard(char cell) => cell == '#' || cell == 'x';

    // ------------------------------------------------------------ DOSYA

    private static LevelData[] Load()
    {
        var asset = Resources.Load<TextAsset>(SongFile);
        if (asset == null)
        {
            Debug.LogError("LEAPLINE: Resources/" + SongFile + ".txt bulunamadi");
            return new[] { new LevelData { Number = 1, Title = "MISSING", Rows = new[] { "...", "...", "..." } } };
        }
        return Parse(asset.text);
    }

    public static LevelData[] Parse(string text)
    {
        var blocks = new Dictionary<string, List<string>>();
        var levelLines = new List<string>();
        string[] lines = text.Replace("\r", "").Split('\n');
        string blockName = null;
        List<string> blockRows = null;

        foreach (string rawLine in lines)
        {
            string line = rawLine.TrimEnd();
            if (blockName != null)
            {
                // Blok icinde '#' kopuk teldir, yorum degil.
                if (line == "end")
                {
                    blocks[blockName] = blockRows;
                    blockName = null;
                }
                else if (line.Length > 0) blockRows.Add(line);
                continue;
            }
            if (line.Length == 0 || line.StartsWith("#")) continue;
            if (line.StartsWith("block "))
            {
                blockName = line.Substring(6).Trim();
                blockRows = new List<string>();
            }
            else if (line.StartsWith("level ")) levelLines.Add(line.Substring(6));
            else if (line.StartsWith("+ ") && levelLines.Count > 0) levelLines[levelLines.Count - 1] += " " + line.Substring(2);
        }

        var result = new List<LevelData>();
        foreach (string levelLine in levelLines)
        {
            try
            {
                LevelData level = ParseLevel(levelLine, blocks);
                level.Number = result.Count + 1;
                result.Add(level);
            }
            catch (Exception exception)
            {
                Debug.LogError("LEAPLINE: bolum okunamadi: " + levelLine + "\n" + exception.Message);
            }
        }
        return result.ToArray();
    }

    private static LevelData ParseLevel(string line, Dictionary<string, List<string>> blocks)
    {
        string[] parts = line.Split('|');
        if (parts.Length < 4) throw new FormatException("4 bolum bekleniyordu (baslik | tur | ayarlar | bloklar)");

        var level = new LevelData { Title = parts[0].Trim() };
        level.Type = parts[1].Trim().ToLowerInvariant() switch
        {
            "melody" => LevelType.Melody,
            "chase" => LevelType.Chase,
            "puzzle" => LevelType.Puzzle,
            "boss" => LevelType.Boss,
            _ => LevelType.Song
        };

        foreach (string token in parts[2].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = token.Split('=');
            string key = pair[0].ToLowerInvariant();
            string value = pair.Length > 1 ? pair[1] : "";
            switch (key)
            {
                case "lanes": level.StartLanes = int.Parse(value); break;
                case "speed": level.Speed = ParseFloat(value); break;
                case "hearts": level.Lives = int.Parse(value); break;
                case "gap": level.Gap = ParseFloat(value); break;
                case "dark": level.Dark = true; break;
                case "reversed": level.Reverse = true; break;
                case "flip": level.FlipEvery = ParseFloat(value); break;
                case "strict": level.Strict = true; break;
                case "moves": level.MoveSlack = int.Parse(value); break;
                case "hp": level.BossHp = int.Parse(value); break;
                case "piano": level.Piano = true; break;
            }
        }

        int lanes = level.StartLanes;
        var rows = new List<string>();
        for (int i = 0; i < LeadIn; i++) rows.Add(new string('.', lanes));

        foreach (string token in parts[3].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            // ad, ad~ (aynala), ad@1 (kaydir), ad*3 (tekrar)
            string name = token;
            int repeat = 1;
            int offset = 0;
            int star = name.IndexOf('*');
            if (star >= 0)
            {
                repeat = int.Parse(name.Substring(star + 1));
                name = name.Substring(0, star);
            }
            int at = name.IndexOf('@');
            if (at >= 0)
            {
                offset = int.Parse(name.Substring(at + 1));
                name = name.Substring(0, at);
            }
            bool mirror = name.EndsWith("~");
            if (mirror) name = name.Substring(0, name.Length - 1);
            if (!blocks.TryGetValue(name, out List<string> block)) throw new FormatException("blok yok: " + name);

            for (int r = 0; r < repeat; r++)
            {
                foreach (string blockRow in block)
                {
                    string row = blockRow;
                    if (mirror)
                    {
                        char[] chars = row.ToCharArray();
                        Array.Reverse(chars);
                        row = new string(chars);
                    }
                    row = new string('.', offset) + row;
                    if (row.Length > lanes) throw new FormatException(name + " blogu " + lanes + " tele sigmiyor");
                    rows.Add(row.PadRight(lanes, '.'));
                }
            }
        }

        level.Rows = rows.ToArray();
        Solve(level.Rows, lanes, StartLane(lanes), int.MaxValue, out level.BestNotes, out level.MinMoves);
        return level;
    }

    private static float ParseFloat(string value) =>
        float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    public static int StartLane(int lanes) => (lanes - 1) / 2;

    // ------------------------------------------------------------ COZUCU

    // Dinamik programlama: her satirda en fazla 1 tel kayilir, kopuk tel ve bozuk notaya girilmez.
    // En cok notayi (esitlikte en az hamleyi) veren yolu bulur. Yol yoksa null doner.
    // path[i] = i. satirda topun bulunacagi tel. budget = izin verilen en fazla hamle.
    public static int[] Solve(string[] rows, int lanes, int startLane, int budget, out int bestNotes, out int minMoves)
    {
        bestNotes = 0;
        minMoves = 0;
        int count = rows.Length;
        int maxMoves = Mathf.Min(budget, count);
        int states = lanes * (maxMoves + 1);
        const int None = int.MinValue;

        var value = new int[count + 1, states];
        var from = new int[count + 1, states];
        for (int s = 0; s < states; s++) value[0, s] = None;
        value[0, startLane] = 0; // moves = 0

        for (int r = 0; r < count; r++)
        {
            for (int s = 0; s < states; s++) value[r + 1, s] = None;
            string row = rows[r];
            for (int s = 0; s < states; s++)
            {
                int current = value[r, s];
                if (current == None) continue;
                int lane = s % lanes;
                int moves = s / lanes;
                for (int d = -1; d <= 1; d++)
                {
                    int next = lane + d;
                    int nextMoves = moves + (d != 0 ? 1 : 0);
                    if (next < 0 || next >= lanes || nextMoves > maxMoves) continue;
                    char cell = next < row.Length ? row[next] : '.';
                    if (IsHazard(cell)) continue;
                    int total = current + NoteValue(cell);
                    int target = nextMoves * lanes + next;
                    if (total > value[r + 1, target])
                    {
                        value[r + 1, target] = total;
                        from[r + 1, target] = s;
                    }
                }
            }
        }

        // Ayri ayri: en az hamle (gecilebilirlik) ve en cok nota (esitlikte az hamle).
        int bestState = -1;
        minMoves = int.MaxValue;
        for (int s = 0; s < states; s++)
        {
            int total = value[count, s];
            if (total == None) continue;
            int moves = s / lanes;
            if (moves < minMoves) minMoves = moves;
            if (bestState < 0 || total > value[count, bestState]
                || (total == value[count, bestState] && moves < bestState / lanes))
                bestState = s;
        }
        if (bestState < 0)
        {
            minMoves = 0;
            return null;
        }

        bestNotes = value[count, bestState];
        var path = new int[count];
        int state = bestState;
        for (int r = count; r >= 1; r--)
        {
            path[r - 1] = state % lanes;
            state = from[r, state];
        }
        return path;
    }
}
