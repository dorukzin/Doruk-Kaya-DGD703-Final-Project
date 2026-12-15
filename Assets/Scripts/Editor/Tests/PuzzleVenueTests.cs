using NUnit.Framework;

public class PuzzleVenueTests
{
    [Test]
    public void Levels1To25_AreMusicShop_26To50_ConcertHall()
    {
        Assert.AreEqual(0, PuzzleLocations.Index(1));
        Assert.AreEqual(0, PuzzleLocations.Index(25));
        Assert.AreEqual(1, PuzzleLocations.Index(26));
        Assert.AreEqual(1, PuzzleLocations.Index(50));
        Assert.AreEqual("MUSIC SHOP", PuzzleLocations.NameKey(3));
        Assert.AreEqual("MINI CONCERT HALL", PuzzleLocations.NameKey(40));
    }
}
