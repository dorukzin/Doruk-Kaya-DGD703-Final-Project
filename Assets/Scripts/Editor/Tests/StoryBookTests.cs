using NUnit.Framework;

public class StoryBookTests
{
    [Test]
    public void TenActs_OneEveryFiveLevels()
    {
        Assert.AreEqual(10, StoryBook.ActCount);
        Assert.IsTrue(StoryBook.IsUnlocked(0, 0));
        Assert.IsFalse(StoryBook.IsUnlocked(1, 4));
        Assert.IsTrue(StoryBook.IsUnlocked(1, 5));
        Assert.AreEqual(31, StoryBook.LevelsToGo(9, 14));
        Assert.AreEqual(0, StoryBook.LevelsToGo(2, 30));
    }

    [Test]
    public void RewardsGrow_AndEveryActHasText()
    {
        Assert.AreEqual(50, StoryBook.Reward(0));
        Assert.Greater(StoryBook.Reward(9), StoryBook.Reward(8));
        for (int i = 0; i < StoryBook.ActCount; i++)
        {
            Assert.IsNotEmpty(StoryBook.Title(i));
            Assert.IsNotEmpty(StoryBook.Text(i));
        }
    }
}
