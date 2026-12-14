using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Oyunun butun seslerini ve muzigini kodla (sentez) uretir: dis kaynak, lisans derdi yok.
// WAV olarak Assets/Audio altina yazar ve Assets/Resources/AudioLibrary.asset'i doldurur.
public static class LeaplineAudioBuilder
{
    private const int Rate = 22050;
    private const string SfxFolder = "Assets/Audio/SFX";
    private const string MusicFolder = "Assets/Audio/Music";
    private const string LibraryPath = "Assets/Resources/AudioLibrary.asset";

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
        string musicPath = MusicFolder + "/MUS_Neon_Loop.wav";
        WriteWav(musicPath, MakeMusic());
        AssetDatabase.Refresh();

        foreach (string path in paths) ConfigureClip(path, AudioClipLoadType.DecompressOnLoad);
        ConfigureClip(musicPath, AudioClipLoadType.CompressedInMemory);

        var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        library.music = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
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
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------ EFEKTLER

    private static float[] MakeEffect(Sfx sfx)
    {
        switch (sfx)
        {
            case Sfx.Hop: return Sweep(0.09f, 420f, 880f, 0.5f, Wave.Triangle);
            case Sfx.Spark: return Notes(new[] { 1318.5f, 1975.5f }, 0.07f, 0.22f, 0.45f, Wave.Sine);
            case Sfx.Hit: return Mix(Noise(0.22f, 0.6f, 18f), Sweep(0.3f, 180f, 50f, 0.9f, Wave.Sine));
            case Sfx.Click: return Sweep(0.035f, 1400f, 900f, 0.35f, Wave.Square);
            case Sfx.PowerUp: return Notes(new[] { 659.3f, 880f, 1108.7f, 1318.5f, 1760f }, 0.06f, 0.18f, 0.4f, Wave.Square);
            case Sfx.GameOver: return Notes(new[] { 523.3f, 440f, 349.2f, 261.6f }, 0.18f, 0.45f, 0.5f, Wave.Triangle);
            case Sfx.Countdown: return Notes(new[] { 880f }, 0.12f, 0.14f, 0.45f, Wave.Square);
            case Sfx.Go: return Notes(new[] { 1318.5f }, 0.3f, 0.35f, 0.5f, Wave.Square);
            case Sfx.SpeedUp: return Sweep(0.45f, 300f, 1400f, 0.4f, Wave.Square);
            case Sfx.ShieldBreak: return Mix(Noise(0.15f, 0.4f, 25f), Notes(new[] { 1760f, 1318.5f, 987.8f }, 0.05f, 0.15f, 0.35f, Wave.Triangle));
            case Sfx.NewLane: return Mix(Sweep(0.4f, 200f, 1200f, 0.3f, Wave.Triangle), Notes(new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.07f, 0.25f, 0.3f, Wave.Square));
            case Sfx.Land: return Mix(Sweep(0.16f, 240f, 60f, 0.9f, Wave.Sine), Noise(0.08f, 0.25f, 40f));
            case Sfx.Buy: return Notes(new[] { 987.8f, 1318.5f, 1975.5f }, 0.07f, 0.3f, 0.45f, Wave.Triangle);
            case Sfx.Deny: return Notes(new[] { 233.1f, 196f }, 0.1f, 0.14f, 0.45f, Wave.Square);
        }
        return new float[1];
    }

    private enum Wave { Sine, Triangle, Square }

    private static float Osc(Wave wave, float phase)
    {
        float p = phase - Mathf.Floor(phase);
        switch (wave)
        {
            case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
            case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
            default: return Mathf.Sin(p * Mathf.PI * 2f);
        }
    }

    // Frekansi start'tan end'e kayan, sonunda sonen tek ses.
    private static float[] Sweep(float duration, float start, float end, float volume, Wave wave)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            phase += Mathf.Lerp(start, end, t) / Rate;
            float envelope = Mathf.Min(1f, i / (Rate * 0.004f)) * (1f - t) * (1f - t);
            data[i] = Osc(wave, phase) * envelope * volume;
        }
        return data;
    }

    // Arka arkaya calinan notalar; her nota kendi suresince soner (arpej).
    private static float[] Notes(float[] freqs, float step, float noteLength, float volume, Wave wave)
    {
        int count = Mathf.CeilToInt((step * (freqs.Length - 1) + noteLength) * Rate);
        var data = new float[count];
        for (int n = 0; n < freqs.Length; n++)
            AddNote(data, n * step, noteLength, freqs[n], volume, wave, 6f);
        return data;
    }

    private static float[] Noise(float duration, float volume, float decay)
    {
        int count = Mathf.CeilToInt(duration * Rate);
        var data = new float[count];
        var random = new System.Random(7);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            data[i] = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-t * decay) * volume;
        }
        return data;
    }

    private static float[] Mix(float[] a, float[] b)
    {
        var data = new float[Mathf.Max(a.Length, b.Length)];
        for (int i = 0; i < data.Length; i++)
            data[i] = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
        return data;
    }

    private static void AddNote(float[] data, float startTime, float length, float freq, float volume, Wave wave, float decay)
    {
        int start = Mathf.RoundToInt(startTime * Rate);
        int count = Mathf.RoundToInt(length * Rate);
        for (int i = 0; i < count && start + i < data.Length; i++)
        {
            float t = i / (float)Rate;
            float attack = Mathf.Min(1f, i / (Rate * 0.005f));
            float release = Mathf.Min(1f, (count - i) / (Rate * 0.01f));
            data[start + i] += Osc(wave, freq * t) * Mathf.Exp(-t * decay) * attack * release * volume;
        }
    }

    // ------------------------------------------------------------ MUZIK

    // 112 BPM, 8 olcu, Am - F - C - G. Bas sekizlik, arpej onaltilik, hafif davul. Sorunsuz doner (loop).
    private static float[] MakeMusic()
    {
        const float bpm = 112f;
        float beat = 60f / bpm;
        int beats = 32;
        var data = new float[Mathf.RoundToInt(beats * beat * Rate)];

        float[] bass = { 110f, 87.31f, 130.81f, 98f };
        float[][] chords =
        {
            new[] { 440f, 523.25f, 659.26f },
            new[] { 349.23f, 440f, 523.25f },
            new[] { 523.25f, 659.26f, 783.99f },
            new[] { 392f, 493.88f, 587.33f }
        };

        for (int b = 0; b < beats; b++)
        {
            int chord = (b / 8) % 4;
            float time = b * beat;

            // Bas: sekizlik notalar
            AddNote(data, time, beat * 0.45f, bass[chord], 0.32f, Wave.Triangle, 3f);
            AddNote(data, time + beat * 0.5f, beat * 0.45f, bass[chord], 0.22f, Wave.Triangle, 3f);

            // Arpej: onaltilik, akor notalari sirayla
            for (int s = 0; s < 4; s++)
            {
                float[] tones = chords[chord];
                float freq = tones[(b * 4 + s) % tones.Length] * ((s == 3) ? 2f : 1f);
                AddNote(data, time + s * beat * 0.25f, beat * 0.22f, freq, 0.07f, Wave.Square, 9f);
            }

            // Davul: her vurusta kick, araya hi-hat
            AddKick(data, time);
            AddHat(data, time + beat * 0.5f, b);
        }

        float peak = 0f;
        foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
        if (peak > 0f)
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.8f;
        return data;
    }

    private static void AddKick(float[] data, float time)
    {
        int start = Mathf.RoundToInt(time * Rate);
        int count = Mathf.RoundToInt(0.18f * Rate);
        float phase = 0f;
        for (int i = 0; i < count && start + i < data.Length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.Lerp(140f, 45f, Mathf.Min(1f, t / 0.12f)) / Rate;
            data[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 18f) * 0.5f;
        }
    }

    private static void AddHat(float[] data, float time, int seed)
    {
        var random = new System.Random(seed + 11);
        int start = Mathf.RoundToInt(time * Rate);
        int count = Mathf.RoundToInt(0.05f * Rate);
        float last = 0f;
        for (int i = 0; i < count && start + i < data.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)random.NextDouble() * 2f - 1f;
            float high = noise - last; // basit yuksek geciren filtre
            last = noise;
            data[start + i] += high * Mathf.Exp(-t * 60f) * 0.06f;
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
