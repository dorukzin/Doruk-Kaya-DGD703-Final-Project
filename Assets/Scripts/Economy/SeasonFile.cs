using System;
using System.Collections.Generic;
using System.Globalization;

public struct FameTier
{
    public int Tier;
    public Reward Free;
    public Reward Star;
}

// Sezon basamak listesi: "basamak bedava superstar" satirlari (tur:miktar). Resources/Seasons.txt'ten okunur;
// ileride Remote Config'e tasinabilir. Dosya yoksa ya da bozuksa Default kullanilir.
public static class SeasonFile
{
    public static FameTier[] Parse(string text)
    {
        var list = new List<FameTier>();
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            string[] p = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length != 3 || !int.TryParse(p[0], out int tier) || tier != list.Count + 1)
                throw new FormatException("bad season line: " + line);
            list.Add(new FameTier { Tier = tier, Free = ParseReward(p[1]), Star = ParseReward(p[2]) });
        }
        if (list.Count != FameRoad.Tiers) throw new FormatException("season needs " + FameRoad.Tiers + " tiers, got " + list.Count);
        return list.ToArray();
    }

    private static Reward ParseReward(string token)
    {
        string[] kv = token.Split(':');
        if (kv.Length != 2 || !int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n < 0)
            throw new FormatException("bad reward: " + token);
        switch (kv[0])
        {
            case "notes": return new Reward(RewardKind.Notes, n);
            case "plates": return new Reward(RewardKind.Plates, n);
            case "lives": return new Reward(RewardKind.Lives, n);
            case "unlimited": return new Reward(RewardKind.Unlimited, n);
            case "superpick": return new Reward(RewardKind.SuperPick, n);
            case "firework": return new Reward(RewardKind.Firework, n);
            case "smoke": return new Reward(RewardKind.Smoke, n);
            case "chest_small": return new Reward(RewardKind.Chest, (int)ChestType.Small);
            case "chest_big": return new Reward(RewardKind.Chest, (int)ChestType.Big);
            case "chest_super": return new Reward(RewardKind.Chest, (int)ChestType.Super);
            case "guitar": return new Reward(RewardKind.Guitar, n);
            default: throw new FormatException("bad reward: " + token);
        }
    }

    public const string Default = @"# SOHRET YOLU sezon basamaklari: basamak  bedava  superstar   (tur:miktar)
# turler: notes plates lives unlimited(dakika) superpick firework smoke chest_small chest_big chest_super guitar(no)
1 notes:45 plates:10
2 firework:1 plates:10
3 lives:2 smoke:2
4 plates:5 plates:10
5 chest_small:1 chest_super:1
6 notes:70 superpick:2
7 smoke:1 plates:10
8 unlimited:30 plates:10
9 plates:5 firework:2
10 chest_small:1 chest_super:1
11 notes:95 plates:15
12 superpick:1 smoke:2
13 lives:2 plates:15
14 plates:5 plates:15
15 chest_small:1 chest_super:1
16 notes:120 plates:15
17 firework:1 plates:15
18 unlimited:30 firework:2
19 plates:5 plates:15
20 chest_small:1 chest_super:1
21 notes:145 smoke:2
22 smoke:1 plates:20
23 lives:2 plates:20
24 plates:5 superpick:2
25 chest_big:1 chest_super:1
26 notes:170 plates:20
27 superpick:1 firework:2
28 unlimited:30 plates:20
29 plates:10 plates:20
30 chest_small:1 chest_super:1
31 notes:195 plates:25
32 firework:1 plates:25
33 lives:2 superpick:2
34 plates:10 plates:25
35 chest_small:1 chest_super:1
36 notes:220 firework:2
37 smoke:1 plates:25
38 unlimited:30 plates:25
39 plates:10 smoke:2
40 chest_small:1 chest_super:1
41 notes:245 plates:30
42 superpick:1 superpick:2
43 lives:2 plates:30
44 plates:10 plates:30
45 chest_small:1 chest_super:1
46 notes:270 plates:30
47 firework:1 plates:30
48 unlimited:30 smoke:2
49 plates:10 plates:30
50 chest_big:1 guitar:6
";
}
