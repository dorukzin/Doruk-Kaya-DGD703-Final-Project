using NUnit.Framework;

// Resources uzerinden yuklenen katalog (yalniz Unity icinde calisir).
public class PuzzleCatalogTests
{
    [Test]
    public void AllLevels_LoadWithoutErrors()
    {
        PuzzleCatalog.Reload();
        Assert.IsEmpty(PuzzleCatalog.Errors, string.Join("\n", PuzzleCatalog.Errors));
        Assert.AreEqual(50, PuzzleCatalog.HandMadeCount);
        Assert.AreEqual(10000, PuzzleCatalog.Count);
    }

    [Test]
    public void Get_After50_UsesGeneratorAndCaches()
    {
        var a = PuzzleCatalog.Get(777);
        Assert.AreEqual(777, a.Number);
        Assert.AreSame(a, PuzzleCatalog.Get(777));
        Assert.AreEqual(10000, PuzzleCatalog.Get(20000).Number);
    }
}
