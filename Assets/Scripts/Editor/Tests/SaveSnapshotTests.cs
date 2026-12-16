using System.Collections.Generic;
using NUnit.Framework;

public class SaveSnapshotTests
{
    // PlayerPrefs yerine bellekte duran sahte kayit.
    private class FakeStore : IPrefStore
    {
        public readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        public bool HasKey(string key) => Values.ContainsKey(key);
        public int GetInt(string key) => Values.TryGetValue(key, out object v) && v is int i ? i : 0;
        public string GetString(string key) => Values.TryGetValue(key, out object v) && v is string s ? s : "";
        public void SetInt(string key, int value) => Values[key] = value;
        public void SetString(string key, string value) => Values[key] = value;
        public void DeleteKey(string key) => Values.Remove(key);
    }

    private const int MaxLevel = 10000;

    private static FakeStore Played()
    {
        var s = new FakeStore();
        s.SetInt("GoldPlates", 420);
        s.SetInt("GoldPlatesGranted", 1);
        s.SetInt("PuzzleUnlocked", 4);
        s.SetInt("PuzzleStars_1", 3);
        s.SetInt("PuzzleStars_2", 1);
        s.SetInt("PuzzleStars_3", 2);
        s.SetInt("GuitarOwned_3", 1);
        s.SetInt("GuitarSelected", 3);
        s.SetInt("Booster_Firework", 2);
        s.SetInt("Fame_Superstar", 7);
        s.SetString("Fame_Free", "1048575");
        s.SetString("LivesUnlimitedUntil", "638700000000000000");
        s.SetInt("GuideSeen_basics", 1);
        s.SetInt("MadeSeen_Firework", 1);
        s.SetInt("StoryRead_2", 1);
        s.SetInt("StageStars_1", 3);
        return s;
    }

    private static SaveSnapshot RoundTrip(FakeStore store) =>
        SaveSnapshot.Parse(SaveSnapshot.Capture(store, MaxLevel).Serialize());

    [Test]
    public void CaptureAndApply_CopiesAllProgressToEmptyPhone()
    {
        FakeStore source = Played();
        var target = new FakeStore();

        RoundTrip(source).ApplyTo(target, MaxLevel);

        CollectionAssert.AreEquivalent(source.Values, target.Values);
    }

    [Test]
    public void Apply_RemovesProgressThatTheCloudSaveDoesNotHave()
    {
        SaveSnapshot cloud = RoundTrip(Played());
        FakeStore phone = Played();
        phone.SetInt("Booster_Smoke", 5);
        phone.SetInt("PuzzleUnlocked", 9);
        phone.SetInt("PuzzleStars_8", 3);
        phone.SetInt("SkinOwned_2", 1);

        cloud.ApplyTo(phone, MaxLevel);

        Assert.IsFalse(phone.HasKey("Booster_Smoke"));
        Assert.IsFalse(phone.HasKey("PuzzleStars_8"));
        Assert.IsFalse(phone.HasKey("SkinOwned_2"));
        Assert.AreEqual(4, phone.GetInt("PuzzleUnlocked"));
    }

    [Test]
    public void DeviceSettings_StayOnThePhone()
    {
        FakeStore source = Played();
        source.SetInt("Language", 1);
        source.SetInt("QualityLevel", 2);
        var target = new FakeStore();
        target.SetInt("Language", 0);
        target.SetInt("QualityLevel", 5);

        RoundTrip(source).ApplyTo(target, MaxLevel);

        Assert.AreEqual(0, target.GetInt("Language"));
        Assert.AreEqual(5, target.GetInt("QualityLevel"));
    }

    [Test]
    public void Summary_ReadsLevelAndPlates()
    {
        SaveSnapshot snap = RoundTrip(Played());
        Assert.AreEqual(4, snap.UnlockedLevel);
        Assert.AreEqual(420, snap.Plates);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("hello world")]
    [TestCase("RIFFSAVE9\ni\tGoldPlates\t5")]
    public void Parse_RejectsBrokenText(string text)
    {
        Assert.IsNull(SaveSnapshot.Parse(text));
    }

    [Test]
    public void Parse_IgnoresUnknownKeys()
    {
        SaveSnapshot snap = SaveSnapshot.Parse("RIFFSAVE1\ni\tGoldPlates\t5\ni\tHackedKey\t99\np\t");
        var target = new FakeStore();
        snap.ApplyTo(target, MaxLevel);
        Assert.AreEqual(5, target.GetInt("GoldPlates"));
        Assert.IsFalse(target.HasKey("HackedKey"));
    }
}
