using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Kit = LeaplineUiKit;

// SAHNE SOVU sahnesi (Assets/Scenes/StageShow.unity): konser salonu arka plani, ustte baslik + ilerleme,
// ortada 5 seritli nota alani, altta piyano tuslari, sonuc paneli. Tuslar/notalar kosarken olusur.
public static partial class LeaplineSceneBuilder
{
    private const string StageShowPath = "Assets/Scenes/StageShow.unity";
    private const float KeyboardHeight = 360f;

    private static void BuildStageShow()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Transform canvas = CreateCanvas("StageCanvas");
        CreateEventSystem();
        CreateBackground(canvas);
        var bg = canvas.Find("BackgroundImage").GetComponent<Image>();
        if (Kit.BgConcertHall != null) bg.sprite = Kit.BgConcertHall;
        var shade = CreateRect("BackgroundShade", canvas);
        Stretch(shade, 0f);
        AddImage(shade, null, new Color(0.05f, 0.02f, 0.04f, 0.45f)).raycastTarget = false;
        var manager = new GameObject("StageManager");

        // ---- Nota alani ve piyano
        var field = CreateRect("NoteField", canvas);
        Stretch(field, 0f);
        field.offsetMin = new Vector2(24f, KeyboardHeight + 20f);
        field.offsetMax = new Vector2(-24f, -330f);
        AddSafeArea(field, SafeAreaShift.Mode.Stretch);
        var keyboard = CreateRect("Keyboard", canvas);
        SetRect(keyboard, new Vector2(0f, 0f), new Vector2(1f, 0f), BottomCenter, Vector2.zero, new Vector2(-24f, KeyboardHeight));
        AddSafeArea(keyboard, SafeAreaShift.Mode.Bottom);
        var keyboardBack = AddImage(keyboard, null, new Color(0.16f, 0.07f, 0.04f, 0.95f));
        keyboardBack.raycastTarget = false;

        // ---- Ust bilgi
        var back = CreateButton("BackButton", "X", canvas, Kit.ButtonDark, 54f);
        SetRect((RectTransform)back.transform, TopLeft, TopLeft, TopLeft, new Vector2(30f, -60f), new Vector2(120f, 120f));
        AddSafeArea(back, SafeAreaShift.Mode.Top);
        var title = CreateText("TitleText", "ACT 1", canvas, 52f, FontStyles.Normal, Kit.Gold);
        title.fontSharedMaterial = Kit.FontOutline;
        AutoSize(title, 28f);
        SetRect(title.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(40f, -64f), new Vector2(760f, 90f));
        AddSafeArea(title, SafeAreaShift.Mode.Top);
        var miss = CreateText("MissText", "MISSES 0/5", canvas, 38f, FontStyles.Normal, Kit.Cream);
        miss.fontSharedMaterial = Kit.FontOutline;
        AutoSize(miss, 22f);
        SetRect(miss.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(40f, -160f), new Vector2(760f, 60f));
        AddSafeArea(miss, SafeAreaShift.Mode.Top);
        var progressBack = CreateRect("Progress", canvas);
        SetRect(progressBack, TopCenter, TopCenter, TopCenter, new Vector2(0f, -240f), new Vector2(940f, 26f));
        AddSafeArea(progressBack, SafeAreaShift.Mode.Top);
        AddImage(progressBack, barFillSprite, new Color(0f, 0f, 0f, 0.5f));
        var progressFillRt = CreateRect("ProgressFill", progressBack);
        Stretch(progressFillRt, 4f);
        var progressFill = AddImage(progressFillRt, barFillSprite, Kit.Gold);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillAmount = 0f;

        var combo = CreateText("ComboText", "", canvas, 60f, FontStyles.Normal, Kit.Cream);
        combo.fontSharedMaterial = Kit.FontOutline;
        SetRect(combo.rectTransform, Center, Center, Center, new Vector2(0f, 260f), new Vector2(800f, 90f));
        var judge = CreateText("JudgeText", "", canvas, 84f, FontStyles.Normal, Kit.Gold);
        judge.fontSharedMaterial = Kit.FontOutline;
        SetRect(judge.rectTransform, Center, Center, Center, new Vector2(0f, 140f), new Vector2(900f, 120f));
        var center = CreateText("CenterText", "", canvas, 96f, FontStyles.Normal, Kit.Cream);
        center.fontSharedMaterial = Kit.FontOutline;
        AutoSize(center, 40f);
        SetRect(center.rectTransform, Center, Center, Center, new Vector2(0f, 0f), new Vector2(900f, 300f));
        foreach (var t in new[] { combo, judge, center }) t.raycastTarget = false;

        var fxLayer = CreateRect("FxLayer", canvas);
        Stretch(fxLayer, 0f);

        // ---- Sonuc paneli
        var resultPanel = CreatePanel(canvas, "ResultPanel", new Vector2(0.07f, 0.26f), new Vector2(0.93f, 0.72f), out RectTransform window);
        var starRow = CreateRect("ResultStarRow", window);
        SetRect(starRow, TopCenter, TopCenter, Center, new Vector2(0f, 186f), new Vector2(560f, 210f));
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            bool middle = i == 1;
            var star = CreateRect($"ResultStar{i + 1}", starRow);
            SetRect(star, Center, Center, Center, new Vector2((i - 1) * 172f, middle ? 18f : -14f), middle ? new Vector2(196f, 196f) : new Vector2(152f, 152f));
            star.localEulerAngles = new Vector3(0f, 0f, (1 - i) * 14f);
            stars[i] = AddImage(star, Kit.IconStarEmpty, Color.white);
        }
        AddRibbon(window, "ResultRibbon", "SHOW COMPLETE!", new Vector2(0f, 34f), 820f, out TextMeshProUGUI resultTitle, out _);
        var resultInfo = CreateText("ResultInfoText", "", window, 44f, FontStyles.Normal, Kit.Cream);
        AutoSize(resultInfo, 24f);
        SetRect(resultInfo.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -130f), new Vector2(820f, 160f));
        var resultReward = CreateText("ResultRewardText", "", window, 80f, FontStyles.Normal, Kit.Gold);
        resultReward.fontSharedMaterial = Kit.FontOutline;
        SetRect(resultReward.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -300f), new Vector2(600f, 110f));
        var retry = CreateButton("RetryButton", "RETRY", window, Kit.ButtonGreen, 50f);
        SetRect((RectTransform)retry.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(-220f, 56f), new Vector2(400f, 140f));
        var menu = CreateButton("MenuButton", "MAIN MENU", window, Kit.ButtonDark, 46f);
        SetRect((RectTransform)menu.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(220f, 56f), new Vector2(400f, 140f));

        // ---- Kontrolcu
        var controller = manager.AddComponent<StageShowController>();
        var so = new SerializedObject(controller);
        so.FindProperty("field").objectReferenceValue = field;
        so.FindProperty("keyboard").objectReferenceValue = keyboard;
        so.FindProperty("fxLayer").objectReferenceValue = fxLayer;
        SetObjects(so.FindProperty("noteSprites"), new[] { Kit.PieceColors[0], Kit.PieceColors[1], Kit.PieceColors[3], Kit.PieceColors[4], Kit.PieceColors[5] });
        so.FindProperty("keySprite").objectReferenceValue = null; // duz beyaz piyano tusu
        so.FindProperty("ringSprite").objectReferenceValue = ringSprite;
        so.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("comboText").objectReferenceValue = combo;
        so.FindProperty("missText").objectReferenceValue = miss;
        so.FindProperty("judgeText").objectReferenceValue = judge;
        so.FindProperty("centerText").objectReferenceValue = center;
        so.FindProperty("progressFill").objectReferenceValue = progressFill;
        so.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        so.FindProperty("resultTitle").objectReferenceValue = resultTitle;
        so.FindProperty("resultInfo").objectReferenceValue = resultInfo;
        so.FindProperty("resultReward").objectReferenceValue = resultReward;
        SetObjects(so.FindProperty("resultStars"), stars);
        so.FindProperty("starFull").objectReferenceValue = Kit.IconStar;
        so.FindProperty("starEmpty").objectReferenceValue = Kit.IconStarEmpty;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(back.onClick, new UnityAction(controller.GoToMainMenu));
        UnityEventTools.AddPersistentListener(retry.onClick, new UnityAction(controller.Retry));
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(controller.GoToMainMenu));

        resultPanel.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(scene, StageShowPath);
    }
}
