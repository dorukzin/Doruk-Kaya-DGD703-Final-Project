using System.Linq;
using NUnit.Framework;

// Tahta alti karakter guclendirmeleri: remiks, tek kare, iki satir, iki sutun.
public class Match3BoosterTests
{
    private static GridPos P(int x, int y) => new GridPos(x, y);

    private static readonly string[] Five = { "01201", "12012", "20120", "01201", "12012" };

    private static Match3Board Board()
    {
        var b = new Match3Board(5, 5, 3, null, null, 7);
        b.SetForTest(Five);
        return b;
    }

    [Test]
    public void Cell_ClearsOnlyThatPiece()
    {
        var b = Board();
        var r = b.BoosterCell(P(2, 2));
        Assert.IsTrue(r.Valid);
        Assert.AreEqual(1, r.Steps[0].Cleared.Count);
        Assert.AreEqual(P(2, 2), r.Steps[0].Cleared[0].pos);
    }

    [Test]
    public void Rows_ClearTwoFullRows()
    {
        var b = Board();
        var cleared = b.BoosterRows(1).Steps[0].Cleared.Select(c => c.pos).ToList();
        Assert.AreEqual(10, cleared.Count);
        Assert.IsTrue(cleared.All(p => p.Y == 1 || p.Y == 2));
    }

    [Test]
    public void Rows_OnTopRow_UsesRowBelow()
    {
        var b = Board();
        var cleared = b.BoosterRows(4).Steps[0].Cleared.Select(c => c.pos).ToList();
        Assert.IsTrue(cleared.All(p => p.Y == 3 || p.Y == 4));
        Assert.AreEqual(10, cleared.Count);
    }

    [Test]
    public void Columns_ClearTwoFullColumns()
    {
        var b = Board();
        var cleared = b.BoosterColumns(0).Steps[0].Cleared.Select(c => c.pos).ToList();
        Assert.AreEqual(10, cleared.Count);
        Assert.IsTrue(cleared.All(p => p.X == 0 || p.X == 1));
    }

    [Test]
    public void Columns_HitTwoLayerCurtainOnlyOnce()
    {
        var b = Board();
        b.SetCurtainForTest(P(0, 2), 2);
        b.BoosterColumns(0);
        Assert.AreEqual(1, b.CurtainAt(P(0, 2)));
    }

    [Test]
    public void Rows_HitBigBlockOnlyOnce()
    {
        var b = Board();
        Block box = b.AddBlock(BlockType.Box, 3, P(1, 1), P(2, 1), P(1, 2), P(2, 2));
        b.BoosterRows(1);
        Assert.AreEqual(2, box.Hp);
    }

    [Test]
    public void Remix_ChangesPieces_LeavesNoMatchAndAMove()
    {
        var b = Board();
        var before = Enumerable.Range(0, 25).Select(i => b.Get(P(i % 5, i / 5)).Color).ToArray();
        var spots = b.Remix();
        var after = Enumerable.Range(0, 25).Select(i => b.Get(P(i % 5, i / 5)).Color).ToArray();
        Assert.AreEqual(25, spots.Count);
        Assert.Greater(before.Zip(after, (x, y) => x != y ? 1 : 0).Sum(), 10);
        Assert.AreEqual(0, b.FindMatches().Count);
        Assert.IsTrue(b.HasPossibleMove());
    }

    [Test]
    public void Remix_KeepsSpecials()
    {
        var b = Board();
        b.SetPiece(P(0, 0), new Piece(-1, Special.Amp));
        b.Remix();
        Assert.AreEqual(Special.Amp, b.Get(P(0, 0)).Special);
    }
}
