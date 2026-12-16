using System;
using System.Collections.Generic;

public struct ChestOdds
{
    public RewardKind Kind;
    public int Min, Max;
    public int Percent;

    public ChestOdds(RewardKind kind, int min, int max, int percent) { Kind = kind; Min = min; Max = max; Percent = percent; }
}

// Sandik icerigi: her cekiliste tablodan agirlikli bir odul. Olasiliklar sandik ekraninda yazili durur (Google Play kurali).
public static class ChestRules
{
    public static int Rolls(ChestType type) => type == ChestType.Small ? 2 : type == ChestType.Big ? 4 : 6;

    private static readonly ChestOdds[] SmallOdds =
    {
        new ChestOdds(RewardKind.Notes, 30, 80, 40),
        new ChestOdds(RewardKind.Lives, 1, 2, 20),
        new ChestOdds(RewardKind.Firework, 1, 1, 15),
        new ChestOdds(RewardKind.Smoke, 1, 1, 10),
        new ChestOdds(RewardKind.SuperPick, 1, 1, 5),
        new ChestOdds(RewardKind.Plates, 3, 8, 10),
    };

    private static readonly ChestOdds[] BigOdds =
    {
        new ChestOdds(RewardKind.Notes, 80, 200, 30),
        new ChestOdds(RewardKind.Plates, 10, 25, 15),
        new ChestOdds(RewardKind.Firework, 1, 2, 15),
        new ChestOdds(RewardKind.Smoke, 1, 2, 15),
        new ChestOdds(RewardKind.SuperPick, 1, 1, 10),
        new ChestOdds(RewardKind.Unlimited, 30, 60, 15),
    };

    private static readonly ChestOdds[] SuperOdds =
    {
        new ChestOdds(RewardKind.Plates, 20, 50, 25),
        new ChestOdds(RewardKind.SuperPick, 1, 2, 20),
        new ChestOdds(RewardKind.Firework, 2, 3, 15),
        new ChestOdds(RewardKind.Smoke, 2, 3, 15),
        new ChestOdds(RewardKind.Unlimited, 60, 180, 15),
        new ChestOdds(RewardKind.Notes, 200, 400, 10),
    };

    public static IReadOnlyList<ChestOdds> Odds(ChestType type) =>
        type == ChestType.Small ? SmallOdds : type == ChestType.Big ? BigOdds : SuperOdds;

    public static List<Reward> Open(ChestType type, int seed)
    {
        var rng = new Random(seed);
        var odds = Odds(type);
        var list = new List<Reward>();
        for (int r = 0; r < Rolls(type); r++)
        {
            int roll = rng.Next(100);
            foreach (var o in odds)
            {
                if (roll < o.Percent)
                {
                    list.Add(new Reward(o.Kind, rng.Next(o.Min, o.Max + 1)));
                    break;
                }
                roll -= o.Percent;
            }
        }
        return list;
    }
}
