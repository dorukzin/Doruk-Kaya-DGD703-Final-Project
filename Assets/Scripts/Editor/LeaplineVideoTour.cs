using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

// Teslim videosunu kaydeder: Tools/LEAPLINE/Record Gameplay Video ya da Builds/Video/.request dosyasi.
// Splash sahnesiyle Play'e girer, VideoTour oyunu gezer, Unity Recorder Game gorunumunu sesiyle MP4'e yazar.
[InitializeOnLoad]
public static class LeaplineVideoTour
{
    private const string RequestFile = VideoTour.Folder + "/.request";
    private static RecorderController controller;

    static LeaplineVideoTour()
    {
        VideoTour.RecordStart += StartClip;
        VideoTour.RecordStop += StopClip;
        VideoTour.Finished += () => EditorApplication.delayCall += EditorApplication.ExitPlaymode;
        EditorApplication.playModeStateChanged += OnPlayMode;

        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(RequestFile)) return;
        EditorApplication.delayCall += RecordWhenReady;
    }

    // Once sahne kurulumu / onizleme istegi varsa onun bitmesi beklenir.
    private static void RecordWhenReady()
    {
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (File.Exists("Builds/Preview/.request") || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += RecordWhenReady;
            return;
        }
        File.Delete(RequestFile);
        Record();
    }

    [MenuItem("Tools/LEAPLINE/Record Gameplay Video")]
    public static void Record()
    {
        if (EditorApplication.isPlaying) return;
        Directory.CreateDirectory(VideoTour.Folder);
        File.WriteAllText(VideoTour.FlagFile, "tour");
        EditorSceneManager.OpenScene("Assets/Scenes/Splash.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.ExitingPlayMode) return;
        StopClip();
        // Bir sonraki normal Play'de tur calismasin.
        if (File.Exists(VideoTour.FlagFile)) File.Delete(VideoTour.FlagFile);
    }

    private static void StartClip(string file, int width, int height)
    {
        StopClip();
        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = file;
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
        };
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = height };
        movie.AudioInputSettings.PreserveAudio = true;
        movie.OutputFile = Path.GetFullPath(Path.Combine(VideoTour.Folder, file)).Replace('\\', '/');

        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 30f;

        controller = new RecorderController(settings);
        controller.PrepareRecording();
        controller.StartRecording();
        Debug.Log("[Video] kayit basladi: " + movie.OutputFile);
    }

    private static void StopClip()
    {
        if (controller == null) return;
        if (controller.IsRecording()) controller.StopRecording();
        controller = null;
        Debug.Log("[Video] kayit durdu");
    }
}
