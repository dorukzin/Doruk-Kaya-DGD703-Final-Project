using System;
using System.Collections.Generic;

// Engel katmanlari: buz (tasin altinda), zincir (tasin ustunde, kilit), bloklar (hucrede tas yok).
public partial class Match3Board
{
    private int[,] ice;
    private bool[,] chain;
    private int[,] blockId;
    private readonly List<Block> blocks = new List<Block>();
    private int nextBlockId;

    private readonly HashSet<int> blockHitThisMove = new HashSet<int>();
    private readonly HashSet<GridPos> iceHitThisMove = new HashSet<GridPos>();

    public IReadOnlyList<Block> Blocks => blocks;

    public int IceAt(GridPos p) => InBounds(p) ? ice[p.X, p.Y] : 0;
    public bool ChainAt(GridPos p) => InBounds(p) && chain[p.X, p.Y];

    public Block BlockAt(GridPos p)
    {
        if (!InBounds(p) || blockId[p.X, p.Y] < 0) return null;
        int id = blockId[p.X, p.Y];
        foreach (var b in blocks) if (b.Id == id) return b;
        return null;
    }

    public void SetIce(GridPos p, int layers)
    {
        if (IsPlayable(p)) ice[p.X, p.Y] = Math.Max(0, Math.Min(2, layers));
    }

    public void SetChain(GridPos p, bool on)
    {
        if (IsPlayable(p)) chain[p.X, p.Y] = on;
    }

    // Blok koyar: hucrelerdeki taslar silinir. Hucreler oynanabilir ve bos (blok/perde yok) olmali.
    public Block AddBlock(BlockType type, int hp, params GridPos[] at)
    {
        var block = new Block { Id = nextBlockId++, Type = type, Hp = Math.Max(1, hp) };
        foreach (var p in at)
        {
            if (!IsPlayable(p) || blockId[p.X, p.Y] >= 0) throw new ArgumentException("block cell not free: " + p);
            blockId[p.X, p.Y] = block.Id;
            cells[p.X, p.Y] = Piece.Empty;
            chain[p.X, p.Y] = false;
            block.Cells.Add(p);
        }
        blocks.Add(block);
        return block;
    }

    private void InitLayers()
    {
        ice = new int[Width, Height];
        chain = new bool[Width, Height];
        blockId = new int[Width, Height];
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++) blockId[x, y] = -1;
        blocks.Clear();
        InitMovers();
    }

    private bool HasBlock(int x, int y) => blockId[x, y] >= 0;

    private void BeginMoveLayers()
    {
        blockHitThisMove.Clear();
        iceHitThisMove.Clear();
    }

    // Blok basina hamlede bir vurus. Can biterse hucreler bosalir; davul 3x3 patlar.
    private void HitBlock(ResolveStep step, Block block)
    {
        if (block == null || blockHitThisMove.Contains(block.Id)) return;
        blockHitThisMove.Add(block.Id);
        block.Hp--;
        step.BlockHits.Add((block.Id, block.Hp));
        if (block.Hp > 0) return;
        foreach (var c in block.Cells)
        {
            blockId[c.X, c.Y] = -1;
            cells[c.X, c.Y] = Piece.Empty;
        }
        blocks.Remove(block);
        step.BlockGone.Add(block);
        if (block.Type == BlockType.Drum)
        {
            GridPos c = block.Cells[0];
            HitRect(step, c.X - 1, c.Y - 1, c.X + 1, c.Y + 1, ClearReason.Amp);
        }
    }

    private void HitBlockAt(ResolveStep step, GridPos p)
    {
        if (InBounds(p)) HitBlock(step, BlockAt(p));
    }

    // Uzerindeki tas temizlenince buz bir kat kirilir (hucre basina hamlede bir kez).
    private void HitIce(ResolveStep step, GridPos p)
    {
        if (ice[p.X, p.Y] <= 0 || iceHitThisMove.Contains(p)) return;
        iceHitThisMove.Add(p);
        ice[p.X, p.Y]--;
        step.IceHits.Add((p, ice[p.X, p.Y]));
    }

    private bool BreakChain(ResolveStep step, GridPos p)
    {
        if (!chain[p.X, p.Y]) return false;
        chain[p.X, p.Y] = false;
        step.ChainBreaks.Add(p);
        return true;
    }
}
