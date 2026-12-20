using System.Collections.Generic;

// Tahta alti karakter guclendirmeleri (hamle harcamaz):
// DJ remiks (butun duz taslar yenilenir), cadi tek kare, saksafon iki satir, korgi iki sutun.
// Vurulan her hucre tek darbe alir: iki katli perde / blok sadece bir kat kaybeder.
public partial class Match3Board
{
    // Verilen hucrelere birer darbe, sonra normal zincir cozumu.
    public SwapResult BoosterHit(IEnumerable<GridPos> cells, ClearReason reason)
    {
        var res = new SwapResult();
        curtainHitThisMove.Clear();
        BeginMoveLayers();
        clearSet = new HashSet<GridPos>();
        activations.Clear();
        var first = new ResolveStep();
        foreach (GridPos p in cells) Hit(first, p, reason);
        Resolve(res, first);
        res.Valid = res.Steps.Count > 0;
        return res;
    }

    // Iki komsu satir (y ve ustu; en ust satirda y ve alti).
    public SwapResult BoosterRows(int y) => BoosterHit(Band(y, Height, true), ClearReason.Speaker);

    // Iki komsu sutun (x ve sagi; en sag sutunda x ve solu).
    public SwapResult BoosterColumns(int x) => BoosterHit(Band(x, Width, false), ClearReason.Speaker);

    public SwapResult BoosterCell(GridPos p) => BoosterHit(new[] { p }, ClearReason.Amp);

    private IEnumerable<GridPos> Band(int start, int size, bool rows)
    {
        int a = start + 1 < size ? start : start - 1;
        for (int line = a; line <= a + 1; line++)
        {
            if (line < 0 || line >= size) continue;
            int length = rows ? Width : Height;
            for (int i = 0; i < length; i++) yield return rows ? new GridPos(i, line) : new GridPos(line, i);
        }
    }

    // DJ remiksi: perdesiz/zincirsiz butun duz taslar yepyeni renklerle degisir
    // (hazir eslesme olmadan ve en az bir hamle kalacak sekilde). Guclendirmeler yerinde kalir.
    public List<GridPos> Remix()
    {
        var spots = new List<GridPos>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsFree(x, y) && !cells[x, y].IsEmpty && !cells[x, y].IsSpecial) spots.Add(new GridPos(x, y));

        for (int attempt = 0; attempt < 200; attempt++)
        {
            foreach (var s in spots)
            {
                int old = cells[s.X, s.Y].Color, color, guard = 0;
                do { color = RandomColor(); }
                while (guard++ < 50 && (MakesRunAt(s.X, s.Y, color) || (color == old && Colors > 1 && guard < 8)));
                cells[s.X, s.Y] = new Piece(color, Special.None);
            }
            if (FindMatches().Count == 0 && HasPossibleMove()) break;
        }
        return spots;
    }

    // Sisin yeni renkleri ayri zarla secilir: tahtanin normal dusus sirasi bozulmasin.
    private readonly System.Random smokeRng = new System.Random(7919);


    // Bu renk (x,y)'ye konunca her yonde 3'lu ya da 2x2 kare olusur mu.
    private bool FormsRunAt(int x, int y, int color)
    {
        bool Same(int cx, int cy) => cx >= 0 && cy >= 0 && cx < Width && cy < Height && playable[cx, cy]
            && cells[cx, cy].Special == Special.None && cells[cx, cy].Color == color;
        int h = 1, v = 1;
        for (int i = x - 1; Same(i, y); i--) h++;
        for (int i = x + 1; Same(i, y); i++) h++;
        for (int j = y - 1; Same(x, j); j--) v++;
        for (int j = y + 1; Same(x, j); j++) v++;
        if (h >= 3 || v >= 3) return true;
        for (int dx = -1; dx <= 0; dx++)
            for (int dy = -1; dy <= 0; dy++)
            {
                int ok = 0;
                for (int a = 0; a <= 1; a++)
                    for (int b = 0; b <= 1; b++)
                    {
                        int cx = x + dx + a, cy = y + dy + b;
                        if ((cx == x && cy == y) || Same(cx, cy)) ok++;
                    }
                if (ok == 4) return true;
            }
        return false;
    }

    private bool HasSmoke()
    {
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (cells[x, y].Special == Special.Smoke) return true;
        return false;
    }
}
