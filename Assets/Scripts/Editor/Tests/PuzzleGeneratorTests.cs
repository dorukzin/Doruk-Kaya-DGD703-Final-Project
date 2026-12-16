using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 51-10000 arasi bolum uretici: ayni numara ayni bolum, gecerli tahta, kilidi acilmadan engel yok.
public class PuzzleGeneratorTests
{
    private static List<string> Problems(PuzzleLevel l)
    {
        var list = new List<string>();
        if (l.Number < 51) list.Add("bad number");
        var b = l.CreateBoard(1);
        if (!b.HasPossibleMove())
        {
            b.Shuffle();
            if (!b.HasPossibleMove()) list.Add("no move");
        }
        if (l.Goals.Count == 0 || l.Goals.Count > 3) list.Add("goal count " + l.Goals.Count);
        if (l.Moves < 12 || l.Moves > 45) list.Add("moves " + l.Moves);
        return list;
    }

    [Test]
    public void Generate_IsDeterministic()
    {
        foreach (int n in new[] { 51, 77, 160, 999, 4321, 10000 })
            Assert.AreEqual(PuzzleGenerator.Text(n), PuzzleGenerator.Text(n), "level " + n);
    }

    [Test]
    public void Generate_AllLevelsValid_51to2000()
    {
        var bad = new List<string>();
        for (int n = 51; n <= 2000; n++)
        {
            var l = PuzzleGenerator.Generate(n);
            foreach (var p in Problems(l)) bad.Add(n + ": " + p);
            Assert.AreEqual(n, l.Number);
        }
        Assert.IsEmpty(bad, string.Join("\n", bad.Take(30)));
    }

    [Test]
    public void Generate_Sample_To10000_Valid()
    {
        var bad = new List<string>();
        for (int n = 2001; n <= PuzzleGenerator.MaxLevel; n += 37)
            foreach (var p in Problems(PuzzleGenerator.Generate(n))) bad.Add(n + ": " + p);
        foreach (var p in Problems(PuzzleGenerator.Generate(PuzzleGenerator.MaxLevel))) bad.Add("10000: " + p);
        Assert.IsEmpty(bad, string.Join("\n", bad.Take(30)));
    }

    [Test]
    public void Generate_RawTextParsesWithoutErrors()
    {
        var bad = new List<string>();
        for (int n = 51; n <= 1200; n++)
        {
            PuzzleLevel.Parse(PuzzleGenerator.Text(n), out List<string> errors);
            foreach (var e in errors) bad.Add(e);
        }
        Assert.IsEmpty(bad, string.Join("\n", bad.Take(30)));
    }

    [Test]
    public void Generate_IntroLevelsHaveIntroKey()
    {
        var expected = new Dictionary<int, string>
        {
            { 60, "box" }, { 80, "ice" }, { 100, "chain" }, { 101, "superpick" }, { 120, "firework" },
            { 140, "smoke" }, { 160, "crate" }, { 200, "drum" }, { 250, "cable" }, { 300, "conveyor" }, { 350, "teleport" },
        };
        foreach (var kv in expected)
        {
            Assert.AreEqual(kv.Value, PuzzleGenerator.IntroKeyAt(kv.Key));
            Assert.AreEqual(kv.Value, PuzzleGenerator.Generate(kv.Key).Intro, "level " + kv.Key);
        }
        Assert.AreEqual("", PuzzleGenerator.IntroKeyAt(61));
        Assert.AreEqual("", PuzzleGenerator.Generate(61).Intro);
    }

    [Test]
    public void Generate_IntroLevelsShowTheirThing()
    {
        Assert.Greater(PuzzleGenerator.Generate(60).BoxCount, 0);
        Assert.Greater(PuzzleGenerator.Generate(80).IceCount, 0);
        Assert.Greater(PuzzleGenerator.Generate(100).ChainCount, 0);
        Assert.IsTrue(PuzzleGenerator.Generate(101).Places.Any(p => p.special == Special.SuperPick));
        Assert.IsTrue(PuzzleGenerator.Generate(120).Places.Any(p => p.special == Special.Firework));
        Assert.IsTrue(PuzzleGenerator.Generate(140).Places.Any(p => p.special == Special.Smoke));
        Assert.IsTrue(PuzzleGenerator.Generate(160).BlockDefs.Any(b => b.type == BlockType.Crate));
        Assert.IsTrue(PuzzleGenerator.Generate(200).BlockDefs.Any(b => b.type == BlockType.Drum));
        Assert.Greater(PuzzleGenerator.Generate(250).Walls.Count, 0);
        Assert.Greater(PuzzleGenerator.Generate(300).ConveyorDefs.Count, 0);
        Assert.Greater(PuzzleGenerator.Generate(350).TeleportDefs.Count, 0);
    }

    [Test]
    public void Generate_NoObstacleBeforeUnlock()
    {
        for (int n = 51; n <= 400; n++)
        {
            var l = PuzzleGenerator.Generate(n);
            string at = "level " + n;
            if (n < 60) Assert.AreEqual(0, l.BlockDefs.Count(b => b.type == BlockType.Box), at);
            if (n < 80) Assert.AreEqual(0, l.IceCount, at);
            if (n < 100) Assert.AreEqual(0, l.ChainCount, at);
            if (n < 160) Assert.AreEqual(0, l.BlockDefs.Count(b => b.type == BlockType.Crate), at);
            if (n < 200) Assert.AreEqual(0, l.BlockDefs.Count(b => b.type == BlockType.Drum), at);
            if (n < 250) Assert.AreEqual(0, l.Walls.Count, at);
            if (n < 300) Assert.AreEqual(0, l.ConveyorDefs.Count, at);
            if (n < 350) Assert.AreEqual(0, l.TeleportDefs.Count, at);
            Assert.AreEqual(PuzzleGenerator.UnlocksAt(n), l.Unlocks, at);
        }
    }

    [Test]
    public void UnlocksAt_FollowsTable()
    {
        Assert.AreEqual(SpecialUnlock.None, PuzzleGenerator.UnlocksAt(100));
        Assert.AreEqual(SpecialUnlock.SuperPick, PuzzleGenerator.UnlocksAt(101));
        Assert.AreEqual(SpecialUnlock.SuperPick | SpecialUnlock.Firework, PuzzleGenerator.UnlocksAt(120));
        Assert.AreEqual(SpecialUnlock.SuperPick | SpecialUnlock.Firework | SpecialUnlock.Smoke, PuzzleGenerator.UnlocksAt(140));
    }

    [Test]
    public void HardLevels_HaveExtraReward()
    {
        Assert.AreEqual(30, PuzzleGenerator.Generate(70).Reward);
        Assert.AreEqual(20, PuzzleGenerator.Generate(71).Reward);
    }

    [Test]
    public void Locations_CycleAfter50()
    {
        Assert.AreEqual(0, PuzzleLocations.Index(1));
        Assert.AreEqual(1, PuzzleLocations.Index(26));
        Assert.AreEqual(0, PuzzleLocations.Index(51));
        Assert.AreEqual(1, PuzzleLocations.Index(76));
    }

    [Test]
    public void StageName_After50_NotEmptyAndCycles()
    {
        Assert.AreEqual("WARM UP", PuzzleCatalog.StageName(1));
        Assert.AreEqual("LEGEND", PuzzleCatalog.StageName(50));
        string s51 = PuzzleCatalog.StageName(51);
        Assert.IsNotEmpty(s51);
        Assert.AreNotEqual("LEGEND", s51);
        Assert.AreEqual(s51, PuzzleCatalog.StageName(51 + 10 * PuzzleCatalog.ExtraStageCount));
    }
}
