using System.Collections.Generic;
using UnityEngine;

// NORMAL mod bolumleri: Resources/PuzzleLevels.txt. Hatalar konsola yazilir.
public static class PuzzleCatalog
{
    private static List<PuzzleLevel> levels;
    private static List<string> errors;

    public static int Count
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
        if (levels.Count == 0) return new PuzzleLevel { Number = 1, Goals = { new PuzzleGoal { Type = GoalType.Collect, Color = 0, Amount = 10 } } };
        return levels[Mathf.Clamp(number, 1, levels.Count) - 1];
    }

    public static string StageName(int number)
    {
        string[] stages = { "WARM UP", "GROOVE", "SOLO", "ENCORE", "LEGEND" };
        return stages[Mathf.Clamp((number - 1) / 10, 0, stages.Length - 1)];
    }

    public static void Reload()
    {
        levels = null;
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
