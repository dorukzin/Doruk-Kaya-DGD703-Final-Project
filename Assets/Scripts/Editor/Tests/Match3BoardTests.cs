using NUnit.Framework;

public class Match3BoardTests
{
    private static Match3Board Board(params string[] rows)
    {
        var b = new Match3Board(8, 8, 4, null, null, 1);
        b.SetForTest(rows);
        return b;
    }

    [Test]
    public void NewBoard_HasNoMatches()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var b = new Match3Board(8, 8, 5, null, null, seed);
            Assert.AreEqual(0, b.FindMatches().Count, "seed " + seed);
        }
    }

    [Test]
    public void NewBoard_HasPossibleMove()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var b = new Match3Board(8, 8, 6, null, null, seed);
            Assert.IsTrue(b.HasPossibleMove(), "seed " + seed);
        }
    }

    [Test]
    public void NewBoard_FillsEveryPlayableCell()
    {
        var playable = new bool[8, 8];
        for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++) playable[x, y] = !(x == 3 && y == 3);
        var b = new Match3Board(8, 8, 4, playable, null, 7);
        for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
            {
                var p = new GridPos(x, y);
                if (x == 3 && y == 3) { Assert.IsFalse(b.IsPlayable(p)); Assert.IsTrue(b.Get(p).IsEmpty); }
                else Assert.IsFalse(b.Get(p).IsEmpty);
            }
    }

    [Test]
    public void FindMatches_ThreeInRow_NoSpecial()
    {
        var m = Board("000.", "1.2.").FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(3, m[0].Cells.Count);
        Assert.AreEqual(Special.None, m[0].Creates);
    }

    [Test]
    public void FindMatches_FourHorizontal_CreatesSpeakerColumn()
    {
        var m = Board("0000", "1.2.").FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(4, m[0].Cells.Count);
        Assert.AreEqual(Special.SpeakerColumn, m[0].Creates);
    }

    [Test]
    public void FindMatches_FourVertical_CreatesSpeakerRow()
    {
        var m = Board("1.", "1.", "1.", "1.").FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(Special.SpeakerRow, m[0].Creates);
    }

    [Test]
    public void FindMatches_FiveInRow_CreatesPick()
    {
        var m = Board("00000", "1.2.1").FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(Special.Pick, m[0].Creates);
    }

    [Test]
    public void FindMatches_LShape_CreatesAmp()
    {
        var m = Board("0..", "0..", "000").FindMatches();
        Assert.AreEqual(1, m.Count);
        Assert.AreEqual(5, m[0].Cells.Count);
        Assert.AreEqual(Special.Amp, m[0].Creates);
    }

    [Test]
    public void FindMatches_IgnoresHoles()
    {
        Assert.AreEqual(0, Board("0#00", "1.2.").FindMatches().Count);
    }

    [Test]
    public void FindMatches_SpecialsAreColorlessAndNeverMatch()
    {
        Assert.AreEqual(0, Board("h00", "...").FindMatches().Count);
        Assert.AreEqual(0, Board("aaa", "...").FindMatches().Count);
        Assert.AreEqual(0, Board("ppp", "...").FindMatches().Count);
    }

    [Test]
    public void SetForTest_RowsTopToBottom()
    {
        var b = Board("1..", "...", "2..");
        Assert.AreEqual(3, b.Height);
        Assert.AreEqual(2, b.Get(new GridPos(0, 0)).Color);
        Assert.AreEqual(1, b.Get(new GridPos(0, 2)).Color);
    }
}
