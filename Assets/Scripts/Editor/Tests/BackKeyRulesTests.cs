using NUnit.Framework;

public class BackKeyRulesTests
{
    [TestCase("CloseButton", true)]
    [TestCase("AccountCloseButton", true)]
    [TestCase("BackButton", true)]
    [TestCase("ResumeButton", true)]
    [TestCase("BackupButton", false)]
    [TestCase("PauseMainMenuButton", false)]
    [TestCase("ChestCollectButton", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsCloseButton(string name, bool expected)
    {
        Assert.AreEqual(expected, BackKeyRules.IsCloseButton(name));
    }

    [Test]
    public void SecondPress_WithinWindow_Quits()
    {
        Assert.IsTrue(BackKeyRules.ShouldQuit(10f, 11.5f));
    }

    [Test]
    public void SecondPress_TooLate_DoesNotQuit()
    {
        Assert.IsFalse(BackKeyRules.ShouldQuit(10f, 12.5f));
    }

    [Test]
    public void FirstPress_DoesNotQuit()
    {
        Assert.IsFalse(BackKeyRules.ShouldQuit(BackKeyRules.NeverPressed, 3f));
    }
}
