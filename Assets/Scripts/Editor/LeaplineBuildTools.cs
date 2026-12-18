using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Test icin telefona kurulacak APK. Unity'nin debug imzasiyla imzalanir (magaza keystore'u gerekmez).
// Cikti: Builds/RiffRush-playtest.apk (git'e girmez).
public static class LeaplineBuildTools
{
    private const string OutputPath = "Builds/RiffRush-playtest.apk";

    [MenuItem("Tools/LEAPLINE/Build Playtest APK")]
    public static void BuildPlaytestApk()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("LEAPLINE: build listesinde sahne yok.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
        EditorUserBuildSettings.buildAppBundle = false;

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"LEAPLINE: APK hazir -> {Path.GetFullPath(OutputPath)} ({new FileInfo(OutputPath).Length / (1024 * 1024)} MB,{summary.totalTime.TotalMinutes:0.0} dk)");
            EditorUtility.RevealInFinder(OutputPath);
        }
        else
        {
            Debug.LogError($"LEAPLINE: APK build basarisiz ({summary.result}), {summary.totalErrors} hata. Console'a bak.");
        }
    }

    // Okul bilgisayarinda acmak icin Windows surumu: dikey pencere (540x960), boyutu degistirilebilir.
    // Cikti: Builds/Windows/RiffRush.exe (klasorun tamami birlikte tasinmali).
    private const string WindowsPath = "Builds/Windows/RiffRush.exe";

    [MenuItem("Tools/LEAPLINE/Build Windows Playtest")]
    public static void BuildWindowsPlaytest()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            Debug.LogError("LEAPLINE: build listesinde sahne yok.");
            return;
        }

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 960;
        PlayerSettings.resizableWindow = true;
        Directory.CreateDirectory(Path.GetDirectoryName(WindowsPath));

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = WindowsPath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
        if (summary.result == BuildResult.Succeeded)
            Debug.Log($"LEAPLINE: Windows surumu hazir -> {Path.GetFullPath(WindowsPath)}");
        else
            Debug.LogError($"LEAPLINE: Windows build basarisiz ({summary.result}), {summary.totalErrors} hata.");
    }
}
