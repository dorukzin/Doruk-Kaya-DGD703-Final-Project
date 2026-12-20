using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Editorde Splash acikken Play'e basilinca oyun telefondaki gibi once ZINGAMES intro ile baslasin.
// Baska bir sahne (Puzzle, MainMenu...) aciksa dogrudan o sahneden baslar, test akisi bozulmaz.
[InitializeOnLoad]
public static class IntroPlayStart
{
    private const string IntroPath = "Assets/Scenes/Intro.unity";

    static IntroPlayStart()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode) return;
        EditorSceneManager.playModeStartScene = null;
        if (SceneManager.GetActiveScene().name != "Splash") return;
        var intro = AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroPath);
        if (intro != null) EditorSceneManager.playModeStartScene = intro;
    }
}
