using System;
using System.Collections.Generic;
using System.Globalization;

// SAHNE SOVU (hikaye perdeleri): piyanoda yukaridan dusen notalara dogru anda basma.
// Saf mantik (Unity'siz, testli): parca cozumleme, zamanlama hakemi, kacirma limiti, yildizlar.

public enum StageJudgement { None, Perfect, Good, Miss }

public struct StageNote
{
    public float Time;     // saniye, sarkinin basindan
    public int Lane;       // 0..Lanes-1
    public int Midi;       // calinacak perde
}

public static class StageChart
{
    public const int Lanes = 5;
    private static readonly int[] Degree = { 0, 2, 4, 5, 7, 9, 11 }; // C D E F G A B

    // Belirtec: Perde[Oktav][:vurus], or. "E", "G:2", "C5:0.5", "-:2" (sus). Varsayilan oktav 4, vurus 1.
    // Serit = nota adinin sirasi (C D E F G A B) mod 5.
    public static List<StageNote> Parse(string notes, float bpm, float lead)
    {
        var list = new List<StageNote>();
        float beat = 60f / bpm, t = lead;
        foreach (string raw in notes.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string tok = raw, len = "1";
            int colon = raw.IndexOf(':');
            if (colon >= 0) { tok = raw.Substring(0, colon); len = raw.Substring(colon + 1); }
            float beats = float.Parse(len, CultureInfo.InvariantCulture);
            if (tok != "-")
            {
                int name = "CDEFGAB".IndexOf(char.ToUpperInvariant(tok[0]));
                if (name < 0) throw new FormatException("Bad note: " + raw);
                int octave = tok.Length > 1 ? tok[tok.Length - 1] - '0' : 4;
                int sharp = tok.Contains("#") ? 1 : 0;
                list.Add(new StageNote { Time = t, Lane = name % Lanes, Midi = 12 * (octave + 1) + Degree[name] + sharp });
            }
            t += beats * beat;
        }
        return list;
    }
}

public class StageJudge
{
    public const float PerfectWindow = 0.09f;
    public const float GoodWindow = 0.18f;

    private readonly List<StageNote> notes;
    private readonly StageJudgement[] results;
    private int next; // ilk degerlendirilmemis notanin alt siniri

    public int MissLimit { get; }
    public int Perfect { get; private set; }
    public int Good { get; private set; }
    public int Misses { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public IReadOnlyList<StageNote> Notes => notes;
    public int Total => notes.Count;
    public int Judged => Perfect + Good + Misses;
    public bool Failed => Misses >= MissLimit;
    public bool Finished => Failed || Judged == Total;

    public StageJudge(List<StageNote> notes, int missLimit)
    {
        this.notes = notes;
        results = new StageJudgement[notes.Count];
        MissLimit = missLimit;
    }

    public StageJudgement Result(int index) => results[index];

    // Seride dokunus: o seritte pencere icindeki en yakin notayi vurur. Yakinda nota yoksa None (ceza yok).
    public StageJudgement Tap(int lane, float time, out int index)
    {
        index = -1;
        float best = float.MaxValue;
        for (int i = next; i < notes.Count; i++)
        {
            if (notes[i].Time - time > GoodWindow) break;
            if (results[i] != StageJudgement.None || notes[i].Lane != lane) continue;
            float d = Math.Abs(notes[i].Time - time);
            if (d <= GoodWindow && d < best) { best = d; index = i; }
        }
        if (index < 0 || Failed) return StageJudgement.None;
        var j = best <= PerfectWindow ? StageJudgement.Perfect : StageJudgement.Good;
        Set(index, j);
        return j;
    }

    // Zamani gecen (vurulmamis) notalari kacirildi sayar; yeni kacanlarin indekslerini dondurur.
    public List<int> Advance(float time)
    {
        var missed = new List<int>();
        for (int i = next; i < notes.Count && notes[i].Time + GoodWindow < time; i++)
            if (results[i] == StageJudgement.None && !Failed) { Set(i, StageJudgement.Miss); missed.Add(i); }
        while (next < notes.Count && results[next] != StageJudgement.None) next++;
        return missed;
    }

    private void Set(int i, StageJudgement j)
    {
        results[i] = j;
        if (j == StageJudgement.Perfect) Perfect++;
        else if (j == StageJudgement.Good) Good++;
        else Misses++;
        Combo = j == StageJudgement.Miss ? 0 : Combo + 1;
        if (Combo > BestCombo) BestCombo = Combo;
    }

    public float Accuracy => Total == 0 ? 1f : (Perfect + 0.6f * Good) / Total;

    public int Stars => Failed ? 0 : Accuracy >= 0.9f ? 3 : Accuracy >= 0.7f ? 2 : 1;
}

// Her perdenin sarkisi (kamu malı ezgiler) ve hizi.
public static class StageSongs
{
    public struct Song
    {
        public string Title;
        public float Bpm;
        public string Notes;
    }

    private const string HotCrossBuns = "E D C:2 E D C:2 C:0.5 C:0.5 C:0.5 C:0.5 D:0.5 D:0.5 D:0.5 D:0.5 E D C:2";
    private const string Mary = "E D C D E E E:2 D D D:2 E G G:2 E D C D E E E E D D E D C:2";
    private const string Twinkle = "C C G G A A G:2 F F E E D D C:2 G G F F E E D:2 G G F F E E D:2 C C G G A A G:2 F F E E D D C:2";
    private const string Ode = "E E F G G F E D C C D E E:1.5 D:0.5 D:2 E E F G G F E D C C D E D:1.5 C:0.5 C:2";
    private const string Jacques = "C D E C C D E C E F G:2 E F G:2 G:0.5 A:0.5 G:0.5 F:0.5 E C G:0.5 A:0.5 G:0.5 F:0.5 E C C G3 C:2 C G3 C:2";
    private const string London = "G:1.5 A:0.5 G F E F G:2 D E F:2 E F G:2 G:1.5 A:0.5 G F E F G:2 D:2 G E C:2";
    private const string RowBoat = "C:1.5 C:1.5 C D:0.5 E:1.5 E D:0.5 E F:0.5 G:3 C5:0.5 C5:0.5 C5:0.5 G:0.5 G:0.5 G:0.5 E:0.5 E:0.5 E:0.5 C:0.5 C:0.5 C:0.5 G F:0.5 E D:0.5 C:3";
    private const string Jingle = "E E E:2 E E E:2 E G C:1.5 D:0.5 E:2 - F F F:1.5 F:0.5 F E E E:0.5 E:0.5 E D D E D:2 G:2";

    private static readonly Song[] Songs =
    {
        new Song { Title = "HOT CROSS BUNS", Bpm = 84f, Notes = HotCrossBuns },
        new Song { Title = "MARY HAD A LITTLE LAMB", Bpm = 92f, Notes = Mary },
        new Song { Title = "TWINKLE TWINKLE", Bpm = 96f, Notes = Twinkle },
        new Song { Title = "ODE TO JOY", Bpm = 100f, Notes = Ode },
        new Song { Title = "FRERE JACQUES", Bpm = 104f, Notes = Jacques },
        new Song { Title = "LONDON BRIDGE", Bpm = 108f, Notes = London },
        new Song { Title = "ROW YOUR BOAT", Bpm = 112f, Notes = RowBoat },
        new Song { Title = "JINGLE BELLS", Bpm = 120f, Notes = Jingle },
        new Song { Title = "ODE TO JOY (FAST)", Bpm = 132f, Notes = Ode + " " + Ode },
        new Song { Title = "TWINKLE ENCORE", Bpm = 140f, Notes = Twinkle + " " + Jingle },
    };

    public static int Count => Songs.Length;
    public static Song Get(int act) => Songs[Math.Max(0, Math.Min(Songs.Length - 1, act))];
    public static int MissLimit(int act) => act < 3 ? 6 : 5;
    public static float FallTime(int act) => 2.0f - 0.08f * Math.Min(act, 9); // ekranda dusus suresi
}
