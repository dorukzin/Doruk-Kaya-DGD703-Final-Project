using System;

// Bolum ilerlemesi: hamle, puan, hedef sayaclari, yildiz, kazan/kaybet.
public class PuzzleProgress
{
    public const int PointsPerPiece = 60;
    public const int PointsPerSpecial = 200;

    private readonly PuzzleLevel level;
    private readonly int[] remaining;

    public int MovesLeft { get; private set; }
    public int Score { get; private set; }

    public PuzzleProgress(PuzzleLevel level)
    {
        this.level = level;
        MovesLeft = level.Moves;
        remaining = new int[level.Goals.Count];
        for (int i = 0; i < remaining.Length; i++) remaining[i] = level.Goals[i].Amount;
    }

    public int GoalCount => remaining.Length;
    public int Remaining(int goalIndex) => remaining[goalIndex];

    // Bolum ortasinda cikmak: en az bir hamle yapildiysa ve hedef henuz tamamlanmadiysa bir can gider.
    // Bitis gosterisinde patlayan her tas bir nota kazandirir.
    public int FinaleNotes { get; private set; }
    public void AddFinaleClears(ResolveStep step) => FinaleNotes += step.Cleared.Count;

    public bool LeavingCostsLife(bool moved) => moved && !IsWon;

    public void UseMove()
    {
        if (MovesLeft > 0) MovesLeft--;
    }

    public void AddScore(int points) => Score += Math.Max(0, points);

    public void Apply(ResolveStep step)
    {
        int combo = Math.Max(1, step.Combo);
        foreach (var c in step.Cleared)
        {
            Score += PointsPerPiece * combo;
            for (int i = 0; i < remaining.Length; i++)
            {
                var g = level.Goals[i];
                if (g.Type == GoalType.Collect && c.piece.Color == g.Color && remaining[i] > 0) remaining[i]--;
            }
        }
        foreach (var h in step.CurtainHits)
        {
            if (h.left > 0) continue;
            for (int i = 0; i < remaining.Length; i++)
                if (level.Goals[i].Type == GoalType.Curtain && remaining[i] > 0) remaining[i]--;
        }
        Score += PointsPerSpecial * step.Created.Count;
    }

    public bool IsWon
    {
        get
        {
            foreach (int r in remaining) if (r > 0) return false;
            return true;
        }
    }

    public bool IsLost => MovesLeft <= 0 && !IsWon;

    public int Stars
    {
        get
        {
            int s = 0;
            if (level.StarScores != null) foreach (int t in level.StarScores) if (Score >= t) s++;
            if (IsWon && s < 1) s = 1;
            return Math.Min(3, s);
        }
    }

    // Kazaninca kalan her hamle bir bonus patlamaya donusur (gorunum uygular).
    public int FinaleBonusMoves => MovesLeft;
}
