using NUnit.Framework;

public class ScreenFitTests
{
    [Test]
    public void TallPhone_MatchesWidth()
    {
        Assert.AreEqual(0f, ScreenFit.Match(1080, 2400));
    }

    [Test]
    public void ExactNineBySixteen_MatchesWidth()
    {
        Assert.AreEqual(0f, ScreenFit.Match(1080, 1920));
    }

    [Test]
    public void Ipad_MatchesHeight()
    {
        Assert.AreEqual(1f, ScreenFit.Match(1536, 2048));
    }

    [Test]
    public void Ipad_DesignHeightAlwaysFits()
    {
        // iPad'de mantiksal yukseklik 1920 kalir, genislik buyur: tasarim hic sikismaz.
        float scale = ScreenFit.Scale(1536, 2048);
        Assert.AreEqual(1920f, 2048 / scale, 0.5f);
        Assert.AreEqual(1440f, 1536 / scale, 0.5f);
    }

    [Test]
    public void TallPhone_DesignWidthAlwaysFits()
    {
        float scale = ScreenFit.Scale(1080, 2400);
        Assert.AreEqual(1080f, 1080 / scale, 0.5f);
        Assert.AreEqual(2400f, 2400 / scale, 0.5f);
    }

    [Test]
    public void ZeroSize_IsSafe()
    {
        Assert.AreEqual(0f, ScreenFit.Match(0, 0));
        Assert.AreEqual(1f, ScreenFit.Scale(0, 0));
    }
}
