using System;
using System.Collections.Generic;
using System.Text;

// 51-10000 arasi bolumleri tohumla (numara) uretir; ayni numara her zaman ayni bolumu verir.
// Cikti bolum metni bicimindedir ve PuzzleLevel.Parse ile okunur (dogrulama orada yapilir).
public static class PuzzleGenerator
{
    public const int MaxLevel = 10000;
    public const int FirstGenerated = 51;
    private const int MaxAttempts = 20;

    // Ayar katsayilari (bot testine gore).
    private const double BaseMoves = 6;
    private static double HardFactor(int colors) => colors <= 4 ? 0.7 : colors == 5 ? 0.6 : 0.76;

    // Testere disi (zorlas, zorlas, rahatla): 10'luk grupta zor bolumden (x0) sonraki bolum (x1) dinlenme,
    // sonra x9'a kadar hamle payi adim adim azalir; x0 yine tepe (HardFactor).
    private static readonly double[] Wave = { 1.0, 1.25, 1.12, 1.06, 1.02, 0.99, 0.97, 0.95, 0.93, 0.91 };

    public static double WaveFactor(int number)
    {
        int pos = number % 10;
        return Wave[pos];
    }

    // 1000'den sonra da yavas yavas zorlasir (10000'de +3 is yuku).
    private static double LateGrowth(int number) => Math.Max(0, Math.Min(1.0, (number - 1000) / 9000.0)) * 3.0;

    // Bir hamlede ortalama toplanan hedef renk tasi (renk arttikca azalir).
    private static double CollectPerMove(int colors) => colors <= 4 ? 3.6 : colors == 5 ? 3.0 : 2.0;
    private const double MinWork = 11;
    private const double MinWorkGrowth = 7;

    private enum Feature { Curtain, Box, Ice, Chain, Crate, Drum, Wall, Conveyor, Teleport }

    private static readonly (Feature f, int at)[] FeatureUnlocks =
    {
        (Feature.Curtain, 51), (Feature.Box, 60), (Feature.Ice, 80), (Feature.Chain, 100), (Feature.Crate, 160),
        (Feature.Drum, 200), (Feature.Wall, 250), (Feature.Conveyor, 300), (Feature.Teleport, 350),
    };

    private static readonly (int at, string key)[] Intros =
    {
        (60, "box"), (80, "ice"), (100, "chain"), (101, "superpick"), (120, "firework"), (140, "smoke"),
        (160, "crate"), (200, "drum"), (250, "cable"), (300, "conveyor"), (350, "teleport"),
    };

    private static readonly string[] Titles =
    {
        "OPENING ACT", "SOUND CHECK", "BACKBEAT", "POWER CHORD", "FEEDBACK", "BASS DROP", "HIGH NOTE", "RIFF STORM",
        "CROWD SURF", "SPOTLIGHT", "HEADLINER", "AFTER PARTY", "TOUR BUS", "GREEN ROOM", "STAGE LIGHTS", "MOSH PIT",
        "WILD SOLO", "DOUBLE TIME", "FADE OUT", "BIG FINISH", "NIGHT SHOW", "ROCK STEADY", "ON AIR", "SOLD OUT",
    };

    // Simetrik hazir tahta sekilleri (ustten alta; . hucre, # delik).
    private static readonly string[][] Shapes =
    {
        new[] { "........", "........", "........", "........", "........", "........", "........", "........" },
        new[] { ".......", ".......", ".......", ".......", ".......", ".......", ".......", "......." },
        new[] { "........", "........", "........", "........", "........", "........", "........", "........", "........" },
        new[] { "#......#", "........", "........", "........", "........", "........", "........", "#......#" },
        new[] { "##.....##", "#.......#", ".........", ".........", ".........", ".........", ".........", "#.......#", "##.....##" },
        new[] { "........", "........", "........", "...##...", "...##...", "........", "........", "........" },
        new[] { "........", "........", "#......#", "#......#", "#......#", "#......#", "........", "........" },
        new[] { ".........", ".........", "#.......#", "##.....##", "##.....##", "#.......#", ".........", "........." },
        new[] { "........", "........", ".#....#.", "........", "........", "........", ".#....#.", "........", "........" },
        new[] { ".......", ".......", ".......", ".......", ".......", ".......", ".......", ".......", "......." },
        new[] { "........", "........", "........", "........", "........", "#......#", "##....##", "###..###" },
        new[] { "###..###", "##....##", "#......#", "........", "........", "........", "........", "........" },
        new[] { "##.....##", "##.....##", ".........", ".........", ".........", ".........", ".........", "##.....##", "##.....##" },
        new[] { "........", ".#....#.", "........", "........", "........", "........", ".#....#.", "........" },
        new[] { ".........", ".........", ".........", ".........", ".........", ".........", "........." },
        new[] { "........", "........", "........", ".##..##.", "........", "........", "........", "........" },
    };

    private static readonly string[] ColorNames = { "red", "blue", "green", "yellow", "purple", "orange" };

    public static string IntroKeyAt(int number)
    {
        foreach (var i in Intros) if (i.at == number) return i.key;
        return "";
    }

    public static SpecialUnlock UnlocksAt(int number)
    {
        var u = SpecialUnlock.None;
        if (number >= 101) u |= SpecialUnlock.SuperPick;
        if (number >= 120) u |= SpecialUnlock.Firework;
        if (number >= 140) u |= SpecialUnlock.Smoke;
        return u;
    }

    public static PuzzleLevel Generate(int number)
    {
        number = Math.Max(FirstGenerated, Math.Min(MaxLevel, number));
        var levels = PuzzleLevel.Parse(Text(number), out List<string> errors);
        if (errors.Count == 0 && levels.Count == 1) return levels[0];
        return PuzzleLevel.Parse(Plain(number, new Random(number)), out _)[0];
    }

    // Bolumun metni (once dogrulanmis; olmazsa sade bir toplama bolumu).
    public static string Text(int number)
    {
        number = Math.Max(FirstGenerated, Math.Min(MaxLevel, number));
        if (PuzzleIntroLevels.Templates.TryGetValue(number, out string template)) return FromTemplate(number, template);
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            string t = Build(number, new Random(number * 7919 + attempt * 104729));
            if (Valid(t)) return t;
        }
        return Plain(number, new Random(number));
    }

    private static bool Valid(string text)
    {
        var levels = PuzzleLevel.Parse(text, out List<string> errors);
        if (errors.Count > 0 || levels.Count != 1) return false;
        var l = levels[0];
        if (l.Goals.Count == 0 || l.Goals.Count > 3) return false;
        var b = l.CreateBoard(1);
        if (b.HasPossibleMove()) return true;
        b.Shuffle();
        return b.HasPossibleMove();
    }

    private static string FromTemplate(int number, string template)
    {
        int moves = 22;
        foreach (string line in template.Split('\n'))
            if (line.StartsWith("moves ", StringComparison.Ordinal)) int.TryParse(line.Substring(6), out moves);
        var sb = new StringBuilder();
        sb.Append("level ").Append(number).Append('\n');
        AppendCommon(sb, number, moves);
        sb.Append(template);
        return sb.ToString();
    }

    private static void AppendCommon(StringBuilder sb, int number, int moves)
    {
        sb.Append("stars ").Append(Round100(moves * 110)).Append(' ').Append(Round100(moves * 210)).Append(' ')
          .Append(Round100(moves * 310)).Append('\n');
        bool hard = number % 10 == 0 && !PuzzleIntroLevels.Templates.ContainsKey(number);
        sb.Append("reward ").Append(hard ? 30 : 20).Append('\n');
        var u = UnlocksAt(number);
        if ((u & SpecialUnlock.SuperPick) != 0) sb.Append("unlock superpick\n");
        if ((u & SpecialUnlock.Firework) != 0) sb.Append("unlock firework\n");
        if ((u & SpecialUnlock.Smoke) != 0) sb.Append("unlock smoke\n");
    }

    private static int Round100(double v) => (int)Math.Round(v / 100.0) * 100;

    private static int ColorsAt(int number) => number < 100 ? 4 : number < 500 ? 5 : 6;

    private static double Density(int number) => Math.Min(1.0, (number - 50) / 950.0);

    private static string Plain(int number, Random rng)
    {
        int colors = ColorsAt(number);
        int amount = 18;
        int c = rng.Next(colors);
        var sb = new StringBuilder();
        sb.Append("level ").Append(number).Append('\n');
        sb.Append("title ").Append(Titles[number % Titles.Length]).Append('\n');
        int moves = 24;
        sb.Append("moves ").Append(moves).Append('\n');
        sb.Append("colors ").Append(colors).Append('\n');
        sb.Append("goal collect ").Append(ColorNames[c]).Append(' ').Append(amount).Append('\n');
        AppendCommon(sb, number, moves);
        sb.Append("board\n");
        foreach (string row in Shapes[0]) sb.Append(row).Append('\n');
        return sb.ToString();
    }

    // ------------------------------------------------------------ URETIM

    private sealed class Grid
    {
        public readonly int W, H;
        public readonly char[,] C; // [satir (ustten), sutun]
        public readonly bool[,] Reserved;

        public Grid(string[] shape)
        {
            H = shape.Length;
            W = shape[0].Length;
            C = new char[H, W];
            Reserved = new bool[H, W];
            for (int r = 0; r < H; r++)
                for (int x = 0; x < W; x++) C[r, x] = shape[r][x];
        }

        public bool In(int r, int x) => r >= 0 && x >= 0 && r < H && x < W;
        public bool Free(int r, int x) => In(r, x) && C[r, x] == '.' && !Reserved[r, x];
        public int Mirror(int x) => W - 1 - x;
        public int Y(int r) => H - 1 - r;
        public int Count(char ch)
        {
            int n = 0;
            foreach (char c in C) if (c == ch) n++;
            return n;
        }
    }

    private static string Build(int number, Random rng)
    {
        double d = Density(number);
        int colors = ColorsAt(number);
        var g = new Grid(Shapes[rng.Next(Shapes.Length)]);
        var features = PickFeatures(number, rng);
        var lines = new List<string>();
        bool hard = number % 10 == 0;

        // Hareket ettiriciler once (hucreleri ayrilir), sonra bloklar, sonra ortu/zemin.
        if (features.Contains(Feature.Conveyor)) PlaceConveyor(g, rng, lines);
        if (features.Contains(Feature.Teleport)) PlaceTeleport(g, rng, lines);
        if (features.Contains(Feature.Wall)) PlaceWalls(g, rng, lines);
        if (features.Contains(Feature.Crate)) PlaceCrates(g, rng, d);
        if (features.Contains(Feature.Drum)) PlaceDrums(g, rng);
        if (features.Contains(Feature.Box)) PlaceBoxes(g, rng, d);
        if (features.Contains(Feature.Curtain)) PlacePatches(g, rng, 'C', 'D', 8 + (int)(10 * d), 0.15 + 0.35 * d, 3, 2);
        if (features.Contains(Feature.Chain)) PlaceVines(g, rng, d);
        if (features.Contains(Feature.Ice)) PlacePatches(g, rng, 'I', 'J', 8 + (int)(10 * d), 0.15 + 0.35 * d, 3, 3);

        // Hedefler ve is yuku.
        var goals = new List<string>();
        double work = 0;
        int curtain = g.Count('C') + g.Count('D');
        if (curtain > 0) { goals.Add("goal curtain " + curtain); work += 0.45 * g.Count('C') + 0.8 * g.Count('D'); }
        int ice = g.Count('I') + g.Count('J');
        if (ice > 0) { goals.Add("goal ice " + ice); work += 0.4 * g.Count('I') + 0.75 * g.Count('J'); }
        int chain = g.Count('Z');
        if (chain > 0) { goals.Add("goal chain " + chain); work += 0.5 * chain; }
        int crates = g.Count('X') / 4;
        int boxes = g.Count('B') + g.Count('K') + crates;
        if (boxes > 0) { goals.Add("goal box " + boxes); work += 0.8 * g.Count('B') + 1.4 * g.Count('K') + 2.0 * crates; }
        if (features.Contains(Feature.Wall) || features.Contains(Feature.Conveyor) || features.Contains(Feature.Teleport)) work += 1;
        double colorFactor = colors == 4 ? 1.0 : colors == 5 ? 1.15 : 1.45;
        work *= colorFactor;

        // Is yuku en az minWork olsun: eksik kalan toplama hedefiyle tamamlanir.
        double minWork = MinWork + MinWorkGrowth * d + LateGrowth(number);
        int collectGoals = goals.Count == 0 ? (rng.NextDouble() < 0.5 ? 1 : 2)
            : goals.Count < 3 && (work < minWork || rng.NextDouble() < 0.35) ? 1 : 0;
        double collectWork = Math.Max(minWork - work, goals.Count > 0 ? 3.0 : minWork);
        var used = new List<int>();
        for (int i = 0; i < collectGoals; i++)
        {
            int c;
            do c = rng.Next(colors); while (used.Contains(c));
            used.Add(c);
            int amount = Math.Max(8, (int)Math.Round(collectWork / collectGoals * CollectPerMove(colors)));
            goals.Add("goal collect " + ColorNames[c] + " " + amount);
            work += amount / CollectPerMove(colors);
        }

        // Ara sira hazir bir guc.
        var unlocks = UnlocksAt(number);
        if (unlocks != SpecialUnlock.None && rng.NextDouble() < 0.12)
        {
            var options = new List<string>();
            if ((unlocks & SpecialUnlock.SuperPick) != 0) options.Add("superpick");
            if ((unlocks & SpecialUnlock.Firework) != 0) options.Add("firework");
            if ((unlocks & SpecialUnlock.Smoke) != 0) options.Add("smoke");
            for (int tries = 0; tries < 30; tries++)
            {
                int r = rng.Next(g.H), x = rng.Next(g.W);
                if (!g.Free(r, x)) continue;
                g.Reserved[r, x] = true;
                lines.Add("place " + options[rng.Next(options.Count)] + " " + x + " " + g.Y(r));
                break;
            }
        }

        double movesD = BaseMoves + work;
        if (hard) movesD *= HardFactor(colors);
        else movesD *= WaveFactor(number);
        int moves = Math.Max(12, Math.Min(40, (int)Math.Round(movesD)));

        var sb = new StringBuilder();
        sb.Append("level ").Append(number).Append('\n');
        sb.Append("title ").Append(Titles[(number * 7) % Titles.Length]).Append('\n');
        sb.Append("moves ").Append(moves).Append('\n');
        sb.Append("colors ").Append(colors).Append('\n');
        foreach (string goal in goals) sb.Append(goal).Append('\n');
        AppendCommon(sb, number, moves);
        foreach (string line in lines) sb.Append(line).Append('\n');
        sb.Append("board\n");
        for (int r = 0; r < g.H; r++)
        {
            for (int x = 0; x < g.W; x++) sb.Append(g.C[r, x]);
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private static List<Feature> PickFeatures(int number, Random rng)
    {
        var open = new List<Feature>();
        Feature? newest = null;
        foreach (var u in FeatureUnlocks)
            if (number >= u.at)
            {
                open.Add(u.f);
                if (number - u.at < 30 && u.at > FirstGenerated) newest = u.f;
            }
        var chosen = new List<Feature>();
        if (newest.HasValue && rng.NextDouble() < 0.6) chosen.Add(newest.Value);
        double roll = rng.NextDouble();
        int want = roll < 0.15 ? 0 : roll < 0.6 ? 1 : 2;
        if (Density(number) > 0.6 && rng.NextDouble() < 0.1) want = 3;
        while (chosen.Count < want && chosen.Count < open.Count)
        {
            var f = open[rng.Next(open.Count)];
            if (!chosen.Contains(f)) chosen.Add(f);
        }
        return chosen;
    }

    private static void Set(Grid g, int r, int x, char ch, bool mirror)
    {
        g.C[r, x] = ch;
        if (mirror) g.C[r, g.Mirror(x)] = ch;
    }

    private static bool FreePair(Grid g, int r, int x) => g.Free(r, x) && g.Free(r, g.Mirror(x));

    private static void PlaceConveyor(Grid g, Random rng, List<string> lines)
    {
        for (int tries = 0; tries < 20; tries++)
        {
            int r = 2 + rng.Next(Math.Max(1, g.H - 4));
            int start = -1, best = -1, bestLen = 0;
            for (int x = 0; x <= g.W; x++)
            {
                bool ok = x < g.W && g.Free(r, x);
                if (ok && start < 0) start = x;
                if (!ok && start >= 0)
                {
                    if (x - start > bestLen) { bestLen = x - start; best = start; }
                    start = -1;
                }
            }
            if (bestLen < 5) continue;
            var sb = new StringBuilder("conveyor");
            for (int x = best; x < best + bestLen; x++)
            {
                g.Reserved[r, x] = true;
                sb.Append(' ').Append(x).Append(' ').Append(g.Y(r));
            }
            lines.Add(sb.ToString());
            return;
        }
    }

    private static void PlaceTeleport(Grid g, Random rng, List<string> lines)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            int x = rng.Next(g.W / 2);
            int r1 = rng.Next(g.H), r2 = rng.Next(g.H);
            int x2 = g.Mirror(x);
            if (Math.Abs(r1 - r2) < 2 || !g.Free(r1, x) || !g.Free(r2, x2)) continue;
            g.Reserved[r1, x] = true;
            g.Reserved[r2, x2] = true;
            lines.Add("teleport " + x + " " + g.Y(r1) + " " + x2 + " " + g.Y(r2));
            return;
        }
    }

    private static void PlaceWalls(Grid g, Random rng, List<string> lines)
    {
        int want = 2 + rng.Next(3);
        var done = new HashSet<(int, int)>();
        for (int tries = 0; tries < 40 && done.Count < want; tries++)
        {
            int x = rng.Next(g.W / 2);
            int r = rng.Next(g.H);
            int xm = g.W - 2 - x;
            if (!g.In(r, x + 1) || g.C[r, x] == '#' || g.C[r, x + 1] == '#') continue;
            if (g.C[r, xm] == '#' || g.C[r, xm + 1] == '#') continue;
            if (done.Contains((x, r))) continue;
            done.Add((x, r));
            lines.Add("wall " + x + " " + g.Y(r));
            if (xm != x && done.Add((xm, r))) lines.Add("wall " + xm + " " + g.Y(r));
        }
    }

    private static void PlaceCrates(Grid g, Random rng, double d)
    {
        bool two = d > 0.5 && rng.NextDouble() < 0.5;
        for (int tries = 0; tries < 30; tries++)
        {
            int r = rng.Next(g.H - 1);
            int x = two ? rng.Next(Math.Max(1, g.W / 2 - 1)) : (g.W % 2 == 0 ? g.W / 2 - 1 : rng.Next(g.W / 2 - 1));
            bool ok = g.Free(r, x) && g.Free(r, x + 1) && g.Free(r + 1, x) && g.Free(r + 1, x + 1);
            if (two || g.W % 2 == 1)
                ok = ok && x + 1 < g.Mirror(x + 1) && g.Free(r, g.Mirror(x)) && g.Free(r, g.Mirror(x + 1))
                     && g.Free(r + 1, g.Mirror(x)) && g.Free(r + 1, g.Mirror(x + 1));
            if (!ok) continue;
            bool mirror = two || g.W % 2 == 1;
            Set(g, r, x, 'X', mirror);
            Set(g, r, x + 1, 'X', mirror);
            Set(g, r + 1, x, 'X', mirror);
            Set(g, r + 1, x + 1, 'X', mirror);
            return;
        }
    }

    private static void PlaceDrums(Grid g, Random rng)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            int r = 1 + rng.Next(Math.Max(1, g.H - 2));
            int x = 1 + rng.Next(Math.Max(1, g.W / 2 - 1));
            if (!FreePair(g, r, x)) continue;
            Set(g, r, x, 'R', rng.NextDouble() < 0.6);
            return;
        }
    }

    private static void PlaceBoxes(Grid g, Random rng, double d)
    {
        int pairs = 2 + (int)Math.Round(2 * d);
        double twoLayer = 0.2 + 0.4 * d;
        for (int tries = 0; tries < 60 && pairs > 0; tries++)
        {
            int r = rng.Next(g.H);
            int x = rng.Next((g.W + 1) / 2);
            if (!FreePair(g, r, x)) continue;
            Set(g, r, x, rng.NextDouble() < twoLayer ? 'K' : 'B', true);
            pairs--;
        }
    }

    // Dikdortgen yamalar (perde ya da buz), aynali.
    private static void PlacePatches(Grid g, Random rng, char one, char two, int target, double twoChance, int maxW, int maxH)
    {
        int placed = 0;
        for (int tries = 0; tries < 40 && placed < target; tries++)
        {
            int pw = 1 + rng.Next(maxW), ph = 2 + rng.Next(Math.Max(1, maxH - 1));
            int r0 = rng.Next(Math.Max(1, g.H - ph + 1));
            int x0 = rng.Next(Math.Max(1, (g.W + 1) / 2 - pw + 1));
            char ch = rng.NextDouble() < twoChance ? two : one;
            for (int r = r0; r < r0 + ph; r++)
                for (int x = x0; x < x0 + pw; x++)
                {
                    if (!FreePair(g, r, x)) continue;
                    Set(g, r, x, ch, true);
                    placed += x == g.Mirror(x) ? 1 : 2;
                }
        }
    }

    // Sarmasik: bitisik 4-5 hucrelik zincir kumeleri, aynali.
    private static void PlaceVines(Grid g, Random rng, double d)
    {
        int vines = 1 + (d > 0.4 ? 1 : 0);
        int[] dr = { 1, -1, 0, 0 }, dx = { 0, 0, 1, -1 };
        for (int v = 0; v < vines; v++)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                int r = rng.Next(g.H), x = rng.Next((g.W + 1) / 2);
                if (!FreePair(g, r, x)) continue;
                int len = 4 + rng.Next(2);
                var cells = new List<(int r, int x)> { (r, x) };
                for (int step = 0; step < 30 && cells.Count < len; step++)
                {
                    var from = cells[rng.Next(cells.Count)];
                    int k = rng.Next(4);
                    int nr = from.r + dr[k], nx = from.x + dx[k];
                    if (nx > g.Mirror(nx) || !FreePair(g, nr, nx) || cells.Contains((nr, nx))) continue;
                    cells.Add((nr, nx));
                }
                if (cells.Count < 4) continue;
                foreach (var c in cells) Set(g, c.r, c.x, 'Z', true);
                break;
            }
        }
    }
}
