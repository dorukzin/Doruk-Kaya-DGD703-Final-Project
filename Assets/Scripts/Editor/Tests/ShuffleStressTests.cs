using NUnit.Framework;

// Karistirma dar tahtalarda da tahtayi kilitli birakmamali (spec: "asla kilitlenmez").
public class ShuffleStressTests
{
    [Test]
    public void Shuffle_TightSixColorBoard_AlwaysLeavesAMoveAndNoMatch()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var board = new Match3Board(8, 2, 6, null, null, seed);
            board.SetForTest(new[] { "01234501", "23450123" });
            Assert.That(board.HasPossibleMove(), Is.False, "precondition: stuck board");
            board.Shuffle();
            Assert.IsEmpty(board.FindMatches(), "seed " + seed);
            Assert.IsTrue(board.HasPossibleMove(), "seed " + seed);
        }
    }
}
