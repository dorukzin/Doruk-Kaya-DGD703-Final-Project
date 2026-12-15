using NUnit.Framework;
using UnityEngine;

public class BoardShapeArtTests
{
    // 3x2 tahta, (2,1) bos (L sekli).
    private static bool Active(int x, int y) => !(x == 2 && y == 1);

    [Test]
    public void PanelInsideCells_BorderAround_HoleIsEmpty()
    {
        const int c = 64;
        Color32[] px = BoardShapeArt.Draw(3, 2, Active, c, out int w, out int h);
        Assert.AreEqual(w * h, px.Length);
        int m = BoardShapeArt.MarginPixels(c);
        Color32 At(float cx, float cy) => px[(int)(m + cy * c) * w + (int)(m + cx * c)];

        Assert.AreEqual(BoardShapeArt.Panel.a, At(0.5f, 0.5f).a, "hucre ortasi yari saydam koyu zemin");
        Assert.AreEqual(BoardShapeArt.Panel.r, At(0.5f, 0.5f).r);
        Assert.AreEqual(0, At(2.7f, 1.7f).a, "bos hucrenin ici seffaf");
        Color32 edge = At(-0.08f, 0.5f);
        Assert.That(edge.r > 200 && edge.g > 140 && edge.b < 150 && edge.a == 255, "tahtanin hemen solunda altin kenar: " + edge);
        Assert.Less(At(-0.3f, 0.5f).a, 40, "kenarin disi neredeyse seffaf (golge)");
    }
}
