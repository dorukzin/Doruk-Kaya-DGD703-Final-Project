using NUnit.Framework;

public class MascotGuideSmokeTests
{
    [Test]
    public void EveryIntroKeyHasRokoLines()
    {
        foreach (string key in new[] { MascotGuide.BasicsKey, "speaker", "amp", "pick", "curtain" })
        {
            var pages = MascotGuide.Pages(key);
            Assert.IsNotNull(pages, key);
            Assert.IsNotEmpty(pages, key);
        }
        Assert.IsNull(MascotGuide.Pages("nothing"));
    }
}
