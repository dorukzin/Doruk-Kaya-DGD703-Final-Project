using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Oyunun butun seslerini ve muzigini kodla uretir: gitar teli sentezi (Karplus-Strong).
// Bir tel cekilince kisa bir gurultu patlamasi bir gecikme hattinda doner ve her turda biraz yumusar;
// sonuc gercek bir telin titresimine cok benzer. Ustune kucuk bir oda yankisi eklenir.
// Hepsi La minor (A minor) tonunda: muzik, tel notalari (E A D G B e) ve kivilcim notalari birbirine uyar.
// Dis kaynak, lisans derdi yok. WAV olarak Assets/Audio altina yazar ve AudioLibrary.asset'i doldurur.
public static class LeaplineAudioBuilder
{
    private const int Rate = 32000;
    private const string SfxFolder = "Assets/Audio/SFX";
    private const string MusicFolder = "Assets/Audio/Music";
    private const string MusicPath = MusicFolder + "/MUS_Guitar_Loop.wav";
    private const string OldMusicPath = MusicFolder + "/MUS_Neon_Loop.wav";
    private const string ActionMusicPath = MusicFolder + "/MUS_Adventure_Rock.wav";
    private const string LibraryPath = "Assets/Resources/AudioLibrary.asset";

    // Nota frekanslari (Hz)
    private const float E2 = 82.41f, F2 = 87.31f, G2 = 98.00f, A2 = 110.00f, B2 = 123.47f;
    private const float C3 = 130.81f, D3 = 146.83f, E3 = 164.81f, F3 = 174.61f, G3 = 196.00f, Gs3 = 207.65f, A3 = 220.00f, B3 = 246.94f;
    private const float C4 = 261.63f, D4 = 293.66f, E4 = 329.63f, F4 = 349.23f, G4 = 392.00f, Gs4 = 415.30f, A4 = 440.00f, B4 = 493.88f;
    private const float C5 = 523.25f, D5 = 587.33f, E5 = 659.26f, F5 = 698.46f, G5 = 783.99f, A5 = 880.00f, B5 = 987.77f;
    private const float C6 = 1046.50f, E6 = 1318.51f;

    public static void BuildAudio()
    {
        Directory.CreateDirectory(SfxFolder);
        Directory.CreateDirectory(MusicFolder);
        Directory.CreateDirectory("Assets/Resources");

        var names = Enum.GetNames(typeof(Sfx));
        var paths = new string[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            paths[i] = $"{SfxFolder}/SFX_{names[i]}.wav";
            WriteWav(paths[i], MakeEffect((Sfx)i));
        }
        WriteWav(MusicPath, MakeMusic());
        WriteWav(ActionMusicPath, MakeActionMusic());
        if (File.Exists(OldMusicPath)) AssetDatabase.DeleteAsset(OldMusicPath);
        AssetDatabase.Refresh();

        foreach (string path in paths) ConfigureClip(path, AudioClipLoadType.DecompressOnLoad);
        ConfigureClip(MusicPath, AudioClipLoadType.CompressedInMemory);
        ConfigureClip(ActionMusicPath, AudioClipLoadType.CompressedInMemory);

        var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
        library.adventureMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(ActionMusicPath);
        library.effects = new AudioClip[paths.Length];
        for (int i = 0; i < paths.Length; i++)
            library.effects[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureClip(string path, AudioClipLoadType loadType)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        importer.forceToMono = true;
        var settings = importer.defaultSampleSettings;
        settings.loadType = loadType;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------ EFEKTLER

    private static float[] MakeEffect(Sfx sfx)
    {
        float[] d;
        switch (sfx)
        {
            // Telin uzerine konma: Sol (G3) teli. Oyunda her serit kendi teline gore perdelenir (E A D G B e).
            case Sfx.Hop:
                d = Buffer(1.6f);
                Pluck(d, 0f, G3, 1f, 0.9f, 0.5f, 0.2f, 11);
                return Finish(d, 0.55f, 0.08f);

            // Kivilcim: cam gibi bir dogal flajole (A4). Kombo arttikca pentatonikte yukselir.
            case Sfx.Spark:
                d = Buffer(1.6f);
                Harmonic(d, 0f, A4, 1f, 0.9f);
                Pluck(d, 0f, A5, 0.18f, 0.3f, 0.8f, 0.1f, 12);
                return Finish(d, 0.5f, 0.12f);

            // Kopuk tele carpma: tiz bir "tink", kalin telin carpmasi, govdeye vurus.
            case Sfx.Hit:
                d = Buffer(1.3f);
                NoiseBurst(d, 0f, 0.035f, 0.7f, 90f, 0.1f, 17);
                Sweep(d, 0f, 0.2f, 1500f, 160f, 0.45f);
                Pluck(d, 0f, E2, 1f, 0.35f, 0.95f, 0.06f, 13);
                Thump(d, 0f, 120f, 45f, 0.3f, 0.8f);
                return Finish(d, 0.85f, 0.1f);

            // Buton: kisa, susturulmus tel tiki.
            case Sfx.Click:
                d = Buffer(0.4f);
                Pluck(d, 0f, A4, 1f, 0.09f, 0.55f, 0.3f, 14);
                return Finish(d, 0.35f, 0f);

            // Guclendirme: yukari dogru parlak arpej (Do majoru).
            case Sfx.PowerUp:
                d = Buffer(2.2f);
                Arpeggio(d, 0f, new[] { C4, E4, G4, C5, E5 }, 0.055f, 0.8f, 1.3f, 0.7f, 20);
                Harmonic(d, 0.28f, C6, 0.35f, 0.9f);
                return Finish(d, 0.6f, 0.18f);

            // Oyun sonu: Endulus kadansi, La minorden Mi majore inen dort akor.
            case Sfx.GameOver:
                d = Buffer(4.5f);
                Strum(d, 0.00f, new[] { A2, E3, A3, C4, E4 }, 0.022f, 0.8f, 1.2f, 0.45f, 30);
                Strum(d, 0.38f, new[] { G2, B2, D3, G3, B3 }, 0.022f, 0.75f, 1.2f, 0.45f, 31);
                Strum(d, 0.76f, new[] { F2, C3, F3, A3, C4 }, 0.022f, 0.75f, 1.2f, 0.45f, 32);
                Strum(d, 1.14f, new[] { E2, B2, E3, Gs3, B3, E4 }, 0.03f, 0.85f, 2.8f, 0.5f, 33);
                return Finish(d, 0.6f, 0.22f);

            // 3-2-1: yumusak flajole.
            case Sfx.Countdown:
                d = Buffer(1.4f);
                Harmonic(d, 0f, A5, 1f, 0.7f);
                Pluck(d, 0f, A4, 0.35f, 0.4f, 0.6f, 0.2f, 15);
                return Finish(d, 0.5f, 0.15f);

            // GO: La minor akoru, asagi dogru tam vurus.
            case Sfx.Go:
                d = Buffer(3f);
                Strum(d, 0f, new[] { A2, E3, A3, C4, E4, A4 }, 0.016f, 0.9f, 2.2f, 0.65f, 40);
                return Finish(d, 0.65f, 0.2f);

            // SPEED UP: hizli yukselen arpej + flajole.
            case Sfx.SpeedUp:
                d = Buffer(2.2f);
                Arpeggio(d, 0f, new[] { A3, C4, E4, A4, C5, E5 }, 0.045f, 0.8f, 1f, 0.7f, 50);
                Harmonic(d, 0.27f, A5, 0.5f, 0.9f);
                return Finish(d, 0.5f, 0.2f);

            // Kalkan kirilmasi: inen cam flajoleler.
            case Sfx.ShieldBreak:
                d = Buffer(1.6f);
                NoiseBurst(d, 0f, 0.05f, 0.3f, 60f, 0.2f, 18);
                Harmonic(d, 0.00f, E6, 0.8f, 0.5f);
                Harmonic(d, 0.06f, B5, 0.8f, 0.5f);
                Harmonic(d, 0.12f, G5, 0.8f, 0.6f);
                return Finish(d, 0.5f, 0.2f);

            // Yeni tel: hafif akor + yukselen flajoleler.
            case Sfx.NewLane:
                d = Buffer(3f);
                Strum(d, 0f, new[] { A2, E3, A3, C4, E4 }, 0.02f, 0.45f, 1.8f, 0.5f, 60);
                Harmonic(d, 0.05f, A4, 0.7f, 1.2f);
                Harmonic(d, 0.15f, E5, 0.7f, 1.2f);
                Harmonic(d, 0.25f, A5, 0.7f, 1.4f);
                return Finish(d, 0.6f, 0.22f);

            // Topun tele dusmesi: gitar govdesine yumusak vurus + Re (D) teli.
            case Sfx.Land:
                d = Buffer(1.6f);
                Thump(d, 0f, 150f, 55f, 0.2f, 1f);
                NoiseBurst(d, 0f, 0.02f, 0.25f, 120f, 0.6f, 19);
                Pluck(d, 0.01f, D3, 0.7f, 0.9f, 0.4f, 0.2f, 16);
                return Finish(d, 0.6f, 0.08f);

            // Satin alma: parlak major arpej + flajole.
            case Sfx.Buy:
                d = Buffer(2.2f);
                Arpeggio(d, 0f, new[] { C5, E5, G5, C6 }, 0.07f, 0.8f, 1.1f, 0.75f, 70);
                Harmonic(d, 0.21f, C6, 0.5f, 1f);
                return Finish(d, 0.55f, 0.2f);

            // Yetersiz kivilcim: iki susturulmus, tok nota.
            case Sfx.Deny:
                d = Buffer(0.8f);
                Pluck(d, 0f, E2, 1f, 0.13f, 0.25f, 0.2f, 21);
                Thump(d, 0f, 120f, 60f, 0.1f, 0.4f);
                Pluck(d, 0.13f, E2, 1f, 0.13f, 0.25f, 0.2f, 22);
                Thump(d, 0.13f, 120f, 60f, 0.1f, 0.4f);
                return Finish(d, 0.5f, 0.05f);

            // Final (piyano): nota toplayinca piyano tusu (La4). Oyunda telin perdesine gore calar.
            case Sfx.PianoNote:
                d = Buffer(2.4f);
                PianoTone(d, 0f, A4, 1f, 1.5f);
                NoiseBurst(d, 0f, 0.012f, 0.12f, 200f, 0.4f, 31);
                return Finish(d, 0.55f, 0.18f);

            // Tokmak tele carpar: kalin, uyumsuz bir "dong" + tahta vurusu.
            case Sfx.PianoHammer:
                d = Buffer(2.6f);
                PianoTone(d, 0f, E2, 1f, 1.8f);
                PianoTone(d, 0f, F2, 0.8f, 1.6f);
                PianoTone(d, 0.005f, B2, 0.6f, 1.4f);
                Thump(d, 0f, 140f, 50f, 0.22f, 0.7f);
                NoiseBurst(d, 0f, 0.03f, 0.35f, 90f, 0.2f, 32);
                return Finish(d, 0.9f, 0.2f);

            // Kapak acilir: asagidan yukari yayilan buyuk Do majoru akoru.
            case Sfx.PianoChord:
                d = Buffer(4.5f);
                float[] chord = { C3, G3, C4, E4, G4, C5, E5 };
                for (int i = 0; i < chord.Length; i++) PianoTone(d, i * 0.07f, chord[i], 0.8f, 2.6f);
                return Finish(d, 0.7f, 0.3f);
        }
        return new float[1];
    }

    // ------------------------------------------------------------ SENTEZ

    // Piyano tonu: hafif uyumsuz (inharmonik) ust sesler, iki asamali sonum (hizli vurus + uzun kuyruk),
    // biraz kayik ikinci tel (koro etkisi). Tiz ust sesler daha cabuk soner.
    private static void PianoTone(float[] data, float time, float freq, float volume, float sustain)
    {
        int start = Mathf.FloorToInt(time * Rate);
        const float inharmonic = 0.0004f;
        for (int n = 1; n <= 10; n++)
        {
            float f = n * freq * Mathf.Sqrt(1f + inharmonic * n * n);
            if (f > Rate * 0.45f) break;
            float amp = volume * (n == 1 ? 1f : 0.7f / Mathf.Pow(n, 1.2f));
            float decay = sustain / (1f + 0.45f * (n - 1));
            float w1 = 2f * Mathf.PI * f / Rate;
            float w2 = w1 * 1.0008f;
            for (int i = start; i < data.Length; i++)
            {
                float t = (i - start) / (float)Rate;
                float env = 0.6f * Mathf.Exp(-t / (decay * 0.22f)) + 0.4f * Mathf.Exp(-t / decay);
                if (env < 0.0005f) break;
                float attack = Mathf.Clamp01(t / 0.003f);
                data[i] += amp * env * attack * 0.5f * (Mathf.Sin(w1 * (i - start)) + Mathf.Sin(w2 * (i - start)));
            }
        }
    }

    private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

    // Karplus-Strong tel cekme. sustain = sesin 60 dB sonme suresi (s), brightness 0..1 (pena -> parmak),
    // position = telin neresinden cekildigi (0.5 = orta, kucuk = koprunun yani, daha "metalik").
    private static void Pluck(float[] data, float time, float freq, float volume, float sustain, float brightness, float position, int seed)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.CeilToInt((sustain * 1.1f + 0.05f) * Rate));
        if (length <= 8) return;

        var y = new float[length];
        float delay = Rate / freq - 0.5f; // ortalama filtresi yarim ornek geciktirir
        int excite = Mathf.Min(length, Mathf.CeilToInt(delay) + 1);
        var random = new System.Random(seed);

        // Uyarim: yumusatilmis gurultu (dusuk brightness = daha yumusak, parmakla cekilmis gibi).
        float smooth = Mathf.Lerp(0.85f, 0.1f, brightness);
        float last = 0f;
        for (int i = 0; i < excite; i++)
        {
            float noise = (float)random.NextDouble() * 2f - 1f;
            last = Mathf.Lerp(noise, last, smooth);
            y[i] = last;
        }
        // Cekme noktasi (tarak filtre): tini degistirir.
        int pick = Mathf.Max(1, Mathf.RoundToInt(position * delay));
        for (int i = excite - 1; i >= pick; i--) y[i] -= y[i - pick];

        // Geri besleme: kesirli gecikmeden okuma + iki ornegin ortalamasi + sonme.
        float loss = Mathf.Pow(0.001f, 1f / (freq * sustain));
        for (int n = excite; n < length; n++)
        {
            float pos = n - delay;
            int i0 = Mathf.FloorToInt(pos);
            float frac = pos - i0;
            float a = y[i0] + (y[i0 + 1] - y[i0]) * frac;
            float b = y[i0 - 1] + (y[i0] - y[i0 - 1]) * frac;
            y[n] = loss * 0.5f * (a + b);
        }

        // Tepe degerine gore olcekle, DC'yi sil, sonu yumusakca kapat.
        float peak = 0.0001f;
        for (int i = 0; i < Mathf.Min(length, excite * 3); i++) peak = Mathf.Max(peak, Mathf.Abs(y[i]));
        float gain = volume / peak;
        float dcIn = 0f, dcOut = 0f;
        int fade = Mathf.Min(length / 4, Mathf.RoundToInt(0.03f * Rate));
        for (int i = 0; i < length; i++)
        {
            float x = y[i];
            dcOut = x - dcIn + 0.995f * dcOut;
            dcIn = x;
            float envelope = Mathf.Min(1f, i / (Rate * 0.0015f)) * Mathf.Min(1f, (length - i) / (float)Mathf.Max(1, fade));
            data[start + i] += dcOut * gain * envelope;
        }
    }

    // Akor vurusu: notalar pesten tize, gap kadar arayla (asagi vurus).
    private static void Strum(float[] data, float time, float[] notes, float gap, float volume, float sustain, float brightness, int seed)
    {
        for (int i = 0; i < notes.Length; i++)
        {
            float accent = 1f - 0.08f * i;
            Pluck(data, time + i * gap, notes[i], volume * accent * 0.55f, sustain, brightness, 0.18f + 0.02f * i, seed * 10 + i);
        }
    }

    private static void Arpeggio(float[] data, float time, float[] notes, float step, float volume, float sustain, float brightness, int seed)
    {
        for (int i = 0; i < notes.Length; i++)
            Pluck(data, time + i * step, notes[i], volume, sustain, brightness, 0.2f, seed * 10 + i);
    }

    // Dogal flajole: neredeyse saf, cam gibi bir ton (temel + biraz 2. ve 3. harmonik).
    private static void Harmonic(float[] data, float time, float freq, float volume, float sustain)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.CeilToInt(sustain * 1.2f * Rate));
        float decay = 6.9f / sustain;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)Rate;
            float envelope = (1f - Mathf.Exp(-t / 0.004f)) * Mathf.Exp(-t * decay);
            float w = 2f * Mathf.PI * freq * t;
            float sample = Mathf.Sin(w) + 0.22f * Mathf.Sin(2f * w) * Mathf.Exp(-t * 4f) + 0.07f * Mathf.Sin(3f * w) * Mathf.Exp(-t * 8f);
            data[start + i] += sample * envelope * volume * 0.75f;
        }
    }

    // Govdeye vurus / kick: perdesi hizla dusen sinus.
    private static void Thump(float[] data, float time, float from, float to, float duration, float volume)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.CeilToInt(duration * 1.5f * Rate));
        float phase = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.Lerp(from, to, Mathf.Min(1f, t / duration)) / Rate;
            float envelope = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t * 5f / duration);
            data[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * envelope * volume;
        }
    }

    // Kisa gurultu patlamasi. smooth 0..1: buyudukce daha boguk (alcak geciren).
    private static void NoiseBurst(float[] data, float time, float duration, float volume, float decay, float smooth, int seed)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.CeilToInt(duration * 3f * Rate));
        var random = new System.Random(seed);
        float low = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            low = Mathf.Lerp(noise, low, smooth);
            data[start + i] += low * Mathf.Exp(-t * decay) * volume;
        }
    }

    private static void Sweep(float[] data, float time, float duration, float from, float to, float volume)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.CeilToInt(duration * Rate));
        float phase = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)length;
            phase += Mathf.Lerp(from, to, t * (2f - t)) / Rate;
            float envelope = Mathf.Min(1f, i / (Rate * 0.002f)) * (1f - t) * (1f - t);
            data[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * envelope * volume;
        }
    }

    // Yanki ekler, sondaki sessizligi keser, tepe degerine normalize eder.
    private static float[] Finish(float[] data, float peak, float reverbWet)
    {
        if (reverbWet > 0f) data = Reverb(data, reverbWet, 0.8f, 0.3f);

        float max = 0f;
        foreach (float sample in data) max = Mathf.Max(max, Mathf.Abs(sample));
        if (max <= 0f) return data;

        int end = data.Length;
        float silence = max * 0.0015f;
        while (end > Rate / 20 && Mathf.Abs(data[end - 1]) < silence) end--;
        int fade = Mathf.Min(end / 4, Rate / 50);
        var result = new float[end];
        for (int i = 0; i < end; i++)
        {
            float envelope = Mathf.Min(1f, (end - i) / (float)Mathf.Max(1, fade));
            result[i] = data[i] / max * peak * envelope;
        }
        return result;
    }

    // Kucuk oda yankisi (Freeverb'in sade hali): 4 paralel tarak + 2 tum-geciren filtre.
    private static float[] Reverb(float[] dry, float wet, float room, float damp)
    {
        int[] combs = { 810, 862, 927, 984 };
        int[] allpasses = { 403, 320 };
        var tail = new float[dry.Length];

        foreach (int length in combs)
        {
            var buffer = new float[length];
            int index = 0;
            float store = 0f;
            for (int n = 0; n < dry.Length; n++)
            {
                float output = buffer[index];
                store = output * (1f - damp) + store * damp;
                buffer[index] = dry[n] * 0.12f + store * room;
                index = (index + 1) % length;
                tail[n] += output;
            }
        }

        foreach (int length in allpasses)
        {
            var buffer = new float[length];
            int index = 0;
            for (int n = 0; n < tail.Length; n++)
            {
                float buffered = buffer[index];
                float output = -tail[n] + buffered;
                buffer[index] = tail[n] + buffered * 0.5f;
                index = (index + 1) % length;
                tail[n] = output;
            }
        }

        var mixed = new float[dry.Length];
        for (int n = 0; n < dry.Length; n++) mixed[n] = dry[n] + tail[n] * wet * 4f;
        return mixed;
    }

    // ------------------------------------------------------------ MUZIK

    private struct Chord
    {
        public float Root;
        public float Fifth;
        public float[] Tones; // pesten tize uc nota
        public float[] Melody; // ikinci yarida 1. ve 3. vurusta calan flajoleler
    }

    // Parmakla calinan akustik gitar, 92 BPM, 16 olcu: Am - F - C - G - Am - F - C - E (iki kez).
    // Bas kok ve besli arasinda gider, ust teller Travis tarzi sekizliklerle doner.
    // Ikinci yarida ustte flajole melodi girer. Hafif bir kahon (kick, slap, shaker) ritmi tutar.
    // Yanki kuyrugu basa katlanir: dongu dikis yeri duyulmadan doner.
    private static float[] MakeMusic()
    {
        const float bpm = 92f;
        const int bars = 16;
        float eighth = 60f / bpm / 2f;
        float length = bars * 8 * eighth;

        Chord am = new Chord { Root = A2, Fifth = E3, Tones = new[] { A3, C4, E4 }, Melody = new[] { E5, C5 } };
        Chord f = new Chord { Root = F2, Fifth = C3, Tones = new[] { F3, A3, C4 }, Melody = new[] { C5, A4 } };
        Chord c = new Chord { Root = C3, Fifth = G2, Tones = new[] { G3, C4, E4 }, Melody = new[] { E5, G5 } };
        Chord g = new Chord { Root = G2, Fifth = D3, Tones = new[] { G3, B3, D4 }, Melody = new[] { D5, B4 } };
        Chord e = new Chord { Root = E2, Fifth = B2, Tones = new[] { Gs3, B3, E4 }, Melody = new[] { B4, Gs4 } };
        Chord[] progression = { am, f, c, g, am, f, c, e };

        var data = new float[Mathf.CeilToInt((length + 3f) * Rate)];
        var random = new System.Random(2024);
        // Travis deseni: sekizlik basina hangi ust tel calar (-1 = sadece bas).
        int[] pattern = { 2, 1, -1, 2, 0, 1, -1, 2 };

        for (int bar = 0; bar < bars; bar++)
        {
            Chord chord = progression[bar % progression.Length];
            for (int k = 0; k < 8; k++)
            {
                float t = Mathf.Max(0f, (bar * 8 + k) * eighth + (float)(random.NextDouble() - 0.5) * 0.008f);
                int seed = bar * 100 + k * 7;

                if (k % 2 == 0)
                {
                    float bass = k % 4 == 0 ? chord.Root : chord.Fifth;
                    Pluck(data, t, bass, 0.55f, 1.6f, 0.3f, 0.16f, seed);
                }
                if (pattern[k] >= 0)
                    Pluck(data, t + 0.004f, chord.Tones[pattern[k]], k == 0 ? 0.3f : 0.24f, 1.8f, 0.45f, 0.22f, seed + 1);

                if (bar >= 8 && (k == 0 || k == 4))
                    Harmonic(data, t, chord.Melody[k / 4], 0.17f, 1.5f);

                // Kahon: 1 ve 3'te tok vurus, 2 ve 4'te slap, araya shaker.
                if (k == 0 || k == 4) Thump(data, t, 95f, 50f, 0.16f, 0.34f);
                if (k == 2 || k == 6)
                {
                    NoiseBurst(data, t, 0.06f, 0.11f, 45f, 0.35f, seed + 3);
                    Thump(data, t, 210f, 170f, 0.05f, 0.1f);
                }
                if (k % 2 == 1) Shaker(data, t, 0.025f, seed + 5);
            }
        }

        data = Reverb(data, 0.18f, 0.84f, 0.35f);

        int loopLength = Mathf.RoundToInt(length * Rate);
        var loop = new float[loopLength];
        for (int i = 0; i < data.Length; i++) loop[i % loopLength] += data[i];

        float peak = 0f;
        foreach (float sample in loop) peak = Mathf.Max(peak, Mathf.Abs(sample));
        if (peak > 0f)
            for (int i = 0; i < loop.Length; i++) loop[i] = loop[i] / peak * 0.8f;
        return loop;
    }

    // ADVENTURE muzigi: 150 BPM hizli rock, 16 olcu: Am - F - C - G - Am - F - G - E.
    // Distorsiyonlu "palm mute" power chord'lar sekizlik sekizlik vurur, bas kokte gider,
    // davul (kick, trampet, hi-hat) itici bir ritim tutar; ikinci yarida ustte distorsiyonlu bir solo riff girer.
    // Ayni La minor tonunda: tel notalari ve kivilcim sesleri muzigin ustune oturur.
    private static float[] MakeActionMusic()
    {
        const float bpm = 150f;
        const int bars = 16;
        float eighth = 60f / bpm / 2f;
        float length = bars * 8 * eighth;
        int total = Mathf.CeilToInt((length + 2f) * Rate);
        var guitar = new float[total];
        var rest = new float[total];

        float[] roots = { A2, F2, C3, G2, A2, F2, G2, E2 };
        float[][] lead =
        {
            new[] { E5, D5, C5, A4 }, new[] { C5, A4, C5, D5 }, new[] { E5, G5, E5, D5 }, new[] { D5, B4, D5, G5 },
            new[] { E5, D5, C5, E5 }, new[] { A5, G5, E5, C5 }, new[] { D5, G5, B4, D5 }, new[] { B4, Gs4, B4, E5 }
        };
        // Sekizlik basina: true = acik vurus (cinlar), false = susturulmus "chug".
        bool[] open = { true, false, false, true, false, false, true, false };

        for (int bar = 0; bar < bars; bar++)
        {
            float root = roots[bar % roots.Length];
            for (int k = 0; k < 8; k++)
            {
                float t = (bar * 8 + k) * eighth;
                int seed = 5000 + bar * 50 + k * 5;
                float sustain = open[k] ? 0.45f : 0.1f;
                float vol = open[k] ? 0.5f : 0.38f;
                // Power chord: kok + besli + oktav
                Pluck(guitar, t, root, vol, sustain, 0.7f, 0.12f, seed);
                Pluck(guitar, t + 0.003f, root * 1.4983f, vol * 0.8f, sustain, 0.7f, 0.12f, seed + 1);
                Pluck(guitar, t + 0.006f, root * 2f, vol * 0.6f, sustain, 0.7f, 0.12f, seed + 2);

                // Bas gitar: kokun bir oktav alti, her sekizlik.
                Pluck(rest, t, root * 0.5f, 0.5f, 0.22f, 0.35f, 0.2f, seed + 3);

                // Davul: kick 1, 2'nin "ve"si, 3; trampet 2 ve 4; hi-hat her sekizlik.
                if (k == 0 || k == 3 || k == 4) Thump(rest, t, 150f, 48f, 0.12f, 0.95f);
                if (k == 2 || k == 6)
                {
                    NoiseBurst(rest, t, 0.12f, 0.55f, 22f, 0.25f, seed + 4);
                    Thump(rest, t, 240f, 180f, 0.06f, 0.35f);
                }
                Shaker(rest, t, k % 2 == 0 ? 0.09f : 0.06f, seed + 6);
                // Son olcude trampet dolgusu
                if (bar % 8 == 7 && k >= 4)
                    NoiseBurst(rest, t + eighth * 0.5f, 0.08f, 0.35f, 28f, 0.25f, seed + 7);

                // Ikinci yarida solo riff (dortlukler).
                if (bar >= 8 && k % 2 == 0)
                    Pluck(guitar, t, lead[bar % lead.Length][k / 2], 0.42f, 0.32f, 0.85f, 0.15f, seed + 8);
            }
            // Her 8 olcunun basinda zil.
            if (bar % 8 == 0) NoiseBurst(rest, bar * 8 * eighth, 0.9f, 0.3f, 3.5f, 0.05f, 9000 + bar);
        }

        // Distorsiyon + kabin filtresi (alcak geciren): telleri "elektrik gitar" yapar.
        float cab = 0f;
        for (int i = 0; i < guitar.Length; i++)
        {
            float driven = (float)System.Math.Tanh(guitar[i] * 5f);
            cab += (driven - cab) * 0.32f;
            guitar[i] = cab * 0.55f;
        }

        var mix = new float[total];
        for (int i = 0; i < total; i++) mix[i] = guitar[i] + rest[i];
        mix = Reverb(mix, 0.1f, 0.7f, 0.4f);

        int loopLength = Mathf.RoundToInt(length * Rate);
        var loop = new float[loopLength];
        for (int i = 0; i < mix.Length; i++) loop[i % loopLength] += mix[i];
        float peak = 0f;
        foreach (float sample in loop) peak = Mathf.Max(peak, Mathf.Abs(sample));
        if (peak > 0f)
            for (int i = 0; i < loop.Length; i++) loop[i] = loop[i] / peak * 0.85f;
        return loop;
    }

    // Shaker: yuksek geciren, cok kisa gurultu.
    private static void Shaker(float[] data, float time, float volume, int seed)
    {
        var random = new System.Random(seed);
        int start = Mathf.RoundToInt(time * Rate);
        int length = Mathf.Min(data.Length - start, Mathf.RoundToInt(0.045f * Rate));
        float last = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            float high = noise - last;
            last = noise;
            float envelope = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * 70f);
            data[start + i] += high * envelope * volume;
        }
    }

    // ------------------------------------------------------------ WAV

    private static void WriteWav(string path, float[] samples)
    {
        using (var stream = new FileStream(path, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            int dataSize = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataSize);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);      // PCM
            writer.Write((short)1);      // mono
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(dataSize);
            foreach (float sample in samples)
                writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue));
        }
    }
}
