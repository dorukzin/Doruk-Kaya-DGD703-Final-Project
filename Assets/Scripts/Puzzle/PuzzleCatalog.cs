using System;
using System.Collections.Generic;
using UnityEngine;

// NORMAL mod bolumleri: 1-50 Resources/PuzzleLevels.txt (elle), 51-10000 PuzzleGenerator. Hatalar konsola yazilir.
public static class PuzzleCatalog
{
    private const int CacheSize = 64;
    private static List<PuzzleLevel> levels;
    private static List<string> errors;
    private static readonly Dictionary<int, PuzzleLevel> cache = new Dictionary<int, PuzzleLevel>();
    private static readonly Queue<int> cacheOrder = new Queue<int>();

    public static int Count => PuzzleGenerator.MaxLevel;

    public static int HandMadeCount
    {
        get { Load(); return levels.Count; }
    }

    public static IReadOnlyList<string> Errors
    {
        get { Load(); return errors; }
    }

    public static PuzzleLevel Get(int number)
    {
        Load();
        number = Mathf.Clamp(number, 1, Count);
        if (number < PuzzleGenerator.FirstGenerated)
        {
            if (levels.Count == 0) return new PuzzleLevel { Number = 1, Goals = { new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 10 } } };
            return levels[Mathf.Min(number, levels.Count) - 1];
        }
        if (cache.TryGetValue(number, out var hit)) return hit;
        var level = PuzzleGenerator.Generate(number);
        cache[number] = level;
        cacheOrder.Enqueue(number);
        while (cacheOrder.Count > CacheSize) cache.Remove(cacheOrder.Dequeue());
        return level;
    }

    private static readonly string[] Stages = { "WARM UP", "GROOVE", "SOLO", "ENCORE", "LEGEND" };
    private static readonly string[] ExtraStages =
    {
        "CLUB NIGHT", "CITY TOUR", "FESTIVAL", "ARENA TOUR", "WORLD TOUR", "ROCK OPERA",
        "UNPLUGGED", "BATTLE OF BANDS", "PLATINUM", "HALL OF FAME", "STADIUM", "SUPERSTAR",
    };

    public static int ExtraStageCount => ExtraStages.Length;

    // Her 10 bolum bir etap; 50'den sonra ek ad listesi doner (etap numarasini harita ayrica yazar).
    public static string StageName(int number)
    {
        int stage = Math.Max(0, (number - 1) / 10);
        if (stage < Stages.Length) return Stages[stage];
        return ExtraStages[(stage - Stages.Length) % ExtraStages.Length];
    }

    public static void Reload()
    {
        levels = null;
        cache.Clear();
        cacheOrder.Clear();
        Load();
    }

    private static void Load()
    {
        if (levels != null) return;
        var asset = Resources.Load<TextAsset>("PuzzleLevels");
        levels = PuzzleLevel.Parse(asset != null ? asset.text : "", out errors);
        if (asset == null) errors.Add("Resources/PuzzleLevels.txt not found");
        // Bolum numaralari 1..N sirali olmali.
        for (int i = 0; i < levels.Count; i++)
            if (levels[i].Number != i + 1) errors.Add("level " + levels[i].Number + ": expected number " + (i + 1));
        foreach (string e in errors) Debug.LogError("PuzzleLevels: " + e);
    }
}
