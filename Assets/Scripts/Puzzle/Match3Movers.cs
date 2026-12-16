using System.Collections.Generic;

// Kablo: iki yan yana hucre arasinda duvar (kaydirma gecmez, eslesme ve dusme etkilenmez).
// Bant: her gecerli hamleden sonra dongudeki taslar bir adim ilerler (sonuncu basa gelir).
// Teleport: her gecerli hamleden sonra iki kapidaki taslar yer degistirir.
public partial class Match3Board
{
    private bool[,] wallRight;
    private readonly List<List<GridPos>> conveyors = new List<List<GridPos>>();
    private readonly List<(GridPos a, GridPos b)> teleports = new List<(GridPos, GridPos)>();

    public IReadOnlyList<List<GridPos>> Conveyors => conveyors;
    public IReadOnlyList<(GridPos a, GridPos b)> Teleports => teleports;

    public bool WallRight(GridPos p) => InBounds(p) && wallRight != null && wallRight[p.X, p.Y];

    public void SetWallRight(GridPos p, bool on)
    {
        if (InBounds(p)) wallRight[p.X, p.Y] = on;
    }

    public void AddConveyor(List<GridPos> loop)
    {
        foreach (var p in loop)
            if (!IsPlayable(p) || HasBlock(p.X, p.Y)) throw new System.ArgumentException("conveyor cell not free: " + p);
        conveyors.Add(new List<GridPos>(loop));
    }

    public void AddTeleport(GridPos a, GridPos b)
    {
        if (!IsPlayable(a) || !IsPlayable(b) || HasBlock(a.X, a.Y) || HasBlock(b.X, b.Y))
            throw new System.ArgumentException("teleport cell not free");
        teleports.Add((a, b));
    }

    private void InitMovers()
    {
        wallRight = new bool[Width, Height];
        conveyors.Clear();
        teleports.Clear();
    }

    // Iki komsu arasinda kablo var mi (kaydirma yasak).
    private bool WallBetween(GridPos a, GridPos b)
    {
        if (a.Y != b.Y) return false;
        GridPos left = a.X < b.X ? a : b;
        return WallRight(left);
    }

    // Hamle cozuldukten sonra bantlar ve kapilar calisir; yeni eslesmeler cozulur.
    private void RunMovers(SwapResult res)
    {
        if (conveyors.Count == 0 && teleports.Count == 0) return;
        var step = new ResolveStep();
        foreach (var loop in conveyors)
        {
            bool ok = true;
            foreach (var p in loop) if (!IsFree(p.X, p.Y)) { ok = false; break; }
            if (!ok || loop.Count < 2) continue;
            var moved = new Piece[loop.Count];
            for (int i = 0; i < loop.Count; i++) moved[(i + 1) % loop.Count] = cells[loop[i].X, loop[i].Y];
            for (int i = 0; i < loop.Count; i++)
            {
                cells[loop[i].X, loop[i].Y] = moved[i];
                step.Moves.Add((loop[i], loop[(i + 1) % loop.Count]));
            }
        }
        foreach (var t in teleports)
        {
            if (!IsFree(t.a.X, t.a.Y) || !IsFree(t.b.X, t.b.Y)) continue;
            Piece pa = cells[t.a.X, t.a.Y];
            cells[t.a.X, t.a.Y] = cells[t.b.X, t.b.Y];
            cells[t.b.X, t.b.Y] = pa;
            step.Moves.Add((t.a, t.b));
            step.Moves.Add((t.b, t.a));
        }
        if (step.Moves.Count == 0) return;
        res.Steps.Add(step);
        if (FindMatches().Count > 0) Resolve(res, new ResolveStep());
    }
}
