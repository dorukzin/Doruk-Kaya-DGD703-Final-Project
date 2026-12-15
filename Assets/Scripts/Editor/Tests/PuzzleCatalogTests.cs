using NUnit.Framework;

// Resources uzerinden yuklenen katalog (yalniz Unity icinde calisir).
public class PuzzleCatalogTests
{
    [Test]
    public void AllLevels_LoadWithoutErrors()
    {
        PuzzleCatalog.Reload();
        Assert.IsEmpty(PuzzleCatalog.Errors, string.Join("\n", PuzzleCatalog.Errors));
        Assert.AreEqual(50, PuzzleCatalog.Count);
    }
}
