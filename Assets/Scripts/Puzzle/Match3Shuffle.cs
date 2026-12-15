using System.Collections.Generic;

// Karistirma: oynanacak hamle kalmayinca perdesiz taslar yeniden dagitilir.
public partial class Match3Board
{
    // Donus: her tasin nereden nereye gittigi (gorunum bunu canlandirir).
    public List<(GridPos from, GridPos to)> Shuffle()
    {
        var spots = new List<GridPos>();
        var pieces = new List<Piece>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsFree(x, y) && !cells[x, y].IsEmpty)
                {
                    spots.Add(new GridPos(x, y));
                    pieces.Add(cells[x, y]);
                }

        var order = new int[spots.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;

        for (int attempt = 0; attempt < 200; attempt++)
        {
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int t = order[i]; order[i] = order[j]; order[j] = t;
            }
            for (int i = 0; i < spots.Count; i++) cells[spots[i].X, spots[i].Y] = pieces[order[i]];
            if (FindMatches().Count == 0 && HasPossibleMove())
            {
                var moves = new List<(GridPos, GridPos)>();
                for (int i = 0; i < spots.Count; i++) moves.Add((spots[order[i]], spots[i]));
                return moves;
            }
        }

        // Yerlesim yetmiyorsa normal taslarin renkleri yeniden secilir (guclendirmeler kalir).
        for (int attempt = 0; attempt < 200; attempt++)
        {
            foreach (var s in spots)
            {
                if (cells[s.X, s.Y].IsSpecial) continue;
                int color, guard = 0;
                do { color = RandomColor(); } while (guard++ < 50 && MakesRunAt(s.X, s.Y, color));
                cells[s.X, s.Y] = new Piece(color, Special.None);
            }
            if (FindMatches().Count == 0 && HasPossibleMove()) break;
        }
        var same = new List<(GridPos, GridPos)>();
        foreach (var s in spots) same.Add((s, s));
        return same;
    }
}
