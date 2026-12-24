using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ogretici: ekran kararir, alttan dikdortgen konusma kutusu gelir; ROKO kutunun icinde (govdesi alt
// kenardan baslar, kafasi ustten tasar), konusurken yuz ifadesi degisir. Dokununca sonraki cumle. Her anahtar bir kez gosterilir (PlayerPrefs).
// Bulmaca sahnesinde MechanicIntro.Handler olarak kurulur.
public class MascotGuide : MonoBehaviour
{
    public const string BasicsKey = "basics";
    private const string SeenPrefix = "GuideSeen_";

    [SerializeField] private CanvasGroup root;
    [SerializeField] private RectTransform mascot;
    [SerializeField] private RectTransform bubble;
    [SerializeField] private TextMeshProUGUI bubbleText;
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private Button tapArea;
    [SerializeField] private Sprite[] faces;   // konusurken degisen ifadeler (goz acik, goz kirpan...)

    private string[] pages;
    private int page;
    private Action done;
    private string currentKey;
    private Vector2 mascotHome;
    private bool busy;
    private float shownAt;

    public static string[] Pages(string key)
    {
        switch (key)
        {
            case BasicsKey:
                return new[]
                {
                    "Hey boss! I'm ROKO. Swap two neighbouring notes to line up 3 of the same color and pop them!",
                    "Collect the goals at the top before your moves run out. Let's rock!",
                };
            case "speaker":
                return new[]
                {
                    "Line up 4 notes and you get a SPEAKER. The arrows show where it blasts: sideways arrows clear the whole row, up-down arrows clear the whole column.",
                    "Speakers have no color. Just TAP one to fire it, or swap it with any neighbour.",
                };
            case "amp":
                return new[]
                {
                    "Put 4 same notes in a square, or make an L or T shape, and you get an AMP.",
                    "TAP the amp (or swap it with a neighbour) and it clears the 3x3 area around it.",
                };
            case "pick":
                return new[]
                {
                    "Line up 5 notes and you get the GOLDEN PICK!",
                    "Swap the pick with a note and every note of that color is gone. Tap it and it clears a color from your goals.",
                };
            case "curtain":
                return new[]
                {
                    "Some boxes are behind CURTAINS. You can't move them.",
                    "Make a match right next to a curtain and it opens. Curtains with a rope cross need two hits.",
                };
            case "box":
                return new[]
                {
                    "SPEAKER BOXES block the stage. No note can sit on them.",
                    "Make a match right next to a box to hit it. Boxes with metal corners need two hits.",
                };
            case "ice":
                return new[]
                {
                    "Some notes are frozen on ICE. They still move and match like normal.",
                    "Pop the note sitting on the ice and the ice cracks. Thick ice needs two pops.",
                };
            case "chain":
                return new[]
                {
                    "CHAINS lock notes in place. A chained note can't be swapped and doesn't fall.",
                    "Use the chained note in a match, or blast it, and the chain snaps. The note stays put.",
                };
            case "superpick":
                return new[]
                {
                    "Meet the SUPER PICK! Line up 5 notes with 3 more crossing them to make one.",
                    "Tap it and it clears TWO colors at once. Swap it with a note to clear that color and the most common other one.",
                };
            case "firework":
                return new[]
                {
                    "Put 4 notes in a square and you now get a FIREWORK!",
                    "Tap it and it flies straight to a blocker or a goal note, then blasts it and its 4 neighbours.",
                };
            case "smoke":
                return new[]
                {
                    "Make a T shape and you get a SMOKE BOMB!",
                    "Tap it: it clears the 3x3 notes around it and hits every blocker in a big 5x5 cloud.",
                };
            case "crate":
                return new[]
                {
                    "A big ROAD CASE takes up four boxes!",
                    "Each move, any match touching it knocks off one layer. Three hits and it's gone.",
                };
            case "drum":
                return new[]
                {
                    "Watch out for the DRUM! Hit it four times with matches next to it.",
                    "On the fourth hit it explodes and clears the 3x3 area around it.",
                };
            case "cable":
                return new[]
                {
                    "CABLES run between some boxes. You can't swap notes across a cable.",
                    "Matches and falling notes still go right through, so plan around them.",
                };
            case "conveyor":
                return new[]
                {
                    "This stage has a CONVEYOR BELT!",
                    "After every move, the notes on the belt slide one step along the arrows.",
                };
            case "teleport":
                return new[]
                {
                    "Magic BACKSTAGE DOORS! Glowing rings come in pairs.",
                    "After every move, the notes on the two rings of a pair swap places.",
                };
            case TabHome:
                return new[]
                {
                    "Hey! I'm ROKO. Welcome to RIFF RUSH!",
                    "This is REGULAR mode: match notes and clear the levels one by one.",
                };
            case TourIntro:
                return new[]
                {
                    "Nice playing, boss! Now let me show you the whole game in one go.",
                };
            case TourEnd:
                return new[]
                {
                    "That's RIFF RUSH! Clear levels, run in ADVENTURE, unlock the STORY and grab new looks in the SHOP.",
                    "I put 100 notes in your wallet. Now keep playing. Have fun!",
                };
            case TabAdventure:
                return new[]
                {
                    "This is ADVENTURE: an endless run along the guitar strings.",
                    "Swipe left and right to change strings. Collect EVERY note: a missed note costs a heart!",
                    "Grab the SHIELD to block one hit, and the MAGNET to pull notes to you.",
                };
            case TabShop:
                return new[]
                {
                    "This is the SHOP. Spend your notes on new picks, guitars and lives.",
                    "Pick something you like and buy it!",
                };
            case TabLeaderboard:
                return new[]
                {
                    "This is the LEADERBOARD. Your best ADVENTURE score races players from all over the world.",
                    "Add friends with the button at the top and beat their scores!",
                };
            case TabStory:
                return new[]
                {
                    "This is the STORY. A new act unlocks as you clear levels.",
                    "Read the act, then play its STAGE SHOW: tap the piano keys in time with the falling notes!",
                };
            default: return null;
        }
    }

    public const string TabHome = "tab_home", TabAdventure = "tab_adventure", TabShop = "tab_shop",
        TabLeaderboard = "tab_leaderboard", TabStory = "tab_story", TourIntro = "tour_intro", TourEnd = "tour_end";

    public bool IsShowing => pages != null;

    // Ana menu turu icin: sayfali anlatimi oynatir (daha once gorulduyse hemen onDone).
    public void Play(string key, Action onDone) => Show(key, onDone);

    // Bu anahtar daha once gosterilmediyse (uygulamali ogretici de calisacak).
    public static bool IsNew(string key) =>
        !string.IsNullOrEmpty(key) && Pages(key) != null && PlayerPrefs.GetInt(SeenPrefix + key, 0) == 0;

    // Uygulamali adimin ipucu: ROKO ustte kucuk durur, karartma yok, dokunuslar tahtaya gider.
    public static string PracticeTip(string key)
    {
        switch (key)
        {
            case "speaker": return "Tap the glowing SPEAKER!";
            case "amp": return "Tap the glowing AMP!";
            case "pick": return "Tap the GOLDEN PICK!";
            case "curtain": return "Swap the glowing notes next to the curtain!";
            case "box": return "Match next to the box!";
            case "ice": return "Pop the note on the ice!";
            case "chain": return "Match with the chained note!";
            case "superpick": return "Tap the SUPER PICK!";
            case "firework": return "Tap the FIREWORK!";
            case "smoke": return "Tap the SMOKE BOMB!";
            case "crate": return "Match next to the road case!";
            case "drum": return "Match next to the drum!";
            default: return "Swap the two glowing notes!";
        }
    }

    private bool tipMode;
    private Vector2 bubbleHome;
    private RectTransform tipPanel;
    private TextMeshProUGUI tipText;
    private CanvasGroup tipGroup;
    private bool tipSticky;

    // Ipucu paneli: ekranin altinda dikdortgen kutu; ROKO solda, govdesi kutunun alt kenarindan baslar,
    // kafasi ustten tasar; yazi sagda. Karartma yok, dokunuslar tahtaya gider.
    private void BuildTipPanel()
    {
        var canvasRt = (RectTransform)root.transform;
        tipPanel = new GameObject("TipPanel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        tipPanel.SetParent(canvasRt, false);
        tipPanel.anchorMin = new Vector2(0f, 0f);
        tipPanel.anchorMax = new Vector2(1f, 0f);
        tipPanel.pivot = new Vector2(0.5f, 0f);
        tipPanel.offsetMin = new Vector2(28f, 26f);
        tipPanel.offsetMax = new Vector2(-28f, 26f + 236f);
        var bg = tipPanel.GetComponent<Image>();
        var bubbleImage = bubble.GetComponent<Image>();
        bg.sprite = bubbleImage != null ? bubbleImage.sprite : null;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = bubbleImage != null ? bubbleImage.pixelsPerUnitMultiplier : 1f;
        bg.color = bubbleImage != null ? bubbleImage.color : new Color(0.5f, 0.2f, 0.1f);
        // Ipucu kutusuna dokununca kutu kapanir (tahtanin geri kalani dokunusu almaya devam eder).
        // Kutu dokunusu kendisi tutar: altindaki tuslara (menu alt bari, guclendirmeler) gecmez.
        // Kalici ipucunda (menudeki "SEVIYE 1'e dokun") kutu kapanmaz, sadece hafifce sallanir.
        bg.raycastTarget = true;
        tipGroup = tipPanel.gameObject.AddComponent<CanvasGroup>();
        var dismiss = tipPanel.gameObject.AddComponent<Button>();
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(() =>
        {
            if (!tipMode) return;
            if (!tipSticky) { HideTip(null); return; }
            tipPanel.DOKill(true);
            tipPanel.DOPunchScale(new Vector3(0.03f, 0.03f, 0f), 0.25f, 6).SetLink(tipPanel.gameObject);
        });

        var face = new GameObject("TipRoko", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        face.SetParent(tipPanel, false);
        face.anchorMin = face.anchorMax = new Vector2(0f, 0f);
        face.pivot = new Vector2(0.5f, 0f);
        face.anchoredPosition = new Vector2(170f, 6f);
        face.sizeDelta = new Vector2(330f, 340f);
        var faceImage = face.GetComponent<Image>();
        faceImage.sprite = mascot.GetComponent<Image>().sprite;
        tipFace = face;
        tipFaceImage = faceImage;
        faceImage.preserveAspect = true;
        faceImage.raycastTarget = false;

        tipText = Instantiate(bubbleText, tipPanel);
        tipText.name = "TipText";
        var tr = tipText.rectTransform;
        tr.anchorMin = new Vector2(0f, 0f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 0.5f);
        tr.offsetMin = new Vector2(350f, 24f);
        tr.offsetMax = new Vector2(-36f, -24f);
        tipText.alignment = TextAlignmentOptions.Center;

        var tag = Instantiate(bubble.Find("NameTag"), tipPanel) as RectTransform;
        if (tag != null)
        {
            tag.anchorMin = tag.anchorMax = new Vector2(0f, 1f);
            tag.anchoredPosition = new Vector2(440f, 4f);
        }
        tipPanel.gameObject.SetActive(false);
    }

    private RectTransform tipFace;
    private Image tipFaceImage;
    private Tween faceLoop;
    private int faceIndex;

    // Kutu boyu: buyuk (sayfali anlatim) ya da kucuk (uygulamali ipucu).
    private void LayoutPanel(bool big)
    {
        float h = big ? 340f : 236f;
        tipPanel.offsetMin = new Vector2(28f, 26f);
        tipPanel.offsetMax = new Vector2(-28f, 26f + h);
        float faceH = big ? 470f : 340f;
        tipFace.sizeDelta = new Vector2(faceH * 0.97f, faceH);
        tipFace.anchoredPosition = new Vector2(big ? 230f : 170f, 6f);
        tipText.rectTransform.offsetMin = new Vector2(big ? 470f : 350f, 24f);
        tipText.fontSize = big ? 46f : 44f;
    }

    private void SetFace(int index)
    {
        if (faces == null || faces.Length == 0 || tipFaceImage == null) return;
        faceIndex = ((index % faces.Length) + faces.Length) % faces.Length;
        tipFaceImage.sprite = faces[faceIndex];
    }

    // Konusurken arada ifade degistirir (goz acar, kirpar) ve hafifce zipla.
    private void StartFaces()
    {
        faceLoop?.Kill();
        if (faces == null || faces.Length < 2) return;
        faceLoop = DOVirtual.DelayedCall(UnityEngine.Random.Range(1.1f, 2.2f), () =>
        {
            SetFace(faceIndex + 1);
            tipFace.DOKill(true);
            tipFace.DOPunchScale(new Vector3(0.04f, -0.04f, 0f), 0.25f, 5).SetLink(tipFace.gameObject);
            StartFaces();
        }).SetLink(gameObject);
    }

    private void StopFaces()
    {
        faceLoop?.Kill();
        faceLoop = null;
    }

    public void ShowTip(string text) => ShowTip(text, false);

    public void ShowTip(string text, bool sticky)
    {
        if (tipPanel == null) BuildTipPanel();
        tipSticky = sticky;
        tipGroup.ignoreParentGroups = true; // root dokunus almaz ama kutu alir
        LayoutPanel(false);
        SetFace(0);
        StartFaces();
        var dim = root.GetComponent<Image>();
        if (dim != null) dim.enabled = false;
        root.blocksRaycasts = false;
        if (hintText != null) hintText.gameObject.SetActive(false);
        mascot.gameObject.SetActive(false);
        bubble.gameObject.SetActive(false);
        tipMode = true;
        root.gameObject.SetActive(true);
        root.DOKill();
        root.alpha = 1f;
        tipPanel.gameObject.SetActive(true);
        tipText.text = Loc.T(text);
        tipPanel.DOKill();
        tipPanel.anchoredPosition = new Vector2(0f, -300f);
        tipPanel.DOAnchorPosY(26f, 0.35f).SetEase(Ease.OutBack).SetLink(tipPanel.gameObject);
    }

    public void HideTip(Action onHidden)
    {
        if (!tipMode) { onHidden?.Invoke(); return; }
        tipPanel.DOKill();
        StopFaces();
        tipPanel.DOAnchorPosY(-300f, 0.3f).SetEase(Ease.InBack).SetLink(tipPanel.gameObject).OnComplete(() =>
        {
            tipMode = false;
            tipSticky = false;
            tipGroup.ignoreParentGroups = false;
            tipPanel.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            var dim = root.GetComponent<Image>();
            if (dim != null) dim.enabled = true;
            root.blocksRaycasts = true;
            if (hintText != null) hintText.gameObject.SetActive(true);
            mascot.gameObject.SetActive(true);
            bubble.gameObject.SetActive(true);
            mascot.anchoredPosition = mascotHome;
            bubble.anchoredPosition = bubbleHome;
            onHidden?.Invoke();
        });
    }

    private void Awake()
    {
        if (mascot != null) mascotHome = mascot.anchoredPosition;
        if (bubble != null) bubbleHome = bubble.anchoredPosition;
        if (tapArea != null) tapArea.transition = Selectable.Transition.None; // tahtaya dokunusu engeller
        root.gameObject.SetActive(false);
        MechanicIntro.Handler = Show;
    }

    // Ekranin herhangi bir yerine dokunus (UI isini beklemeden): sonraki cumle.
    // Kutu daha kayarken dokunulursa animasyon atlanir ve yazi hemen gelir.
    private void Update()
    {
        if (tipMode || pages == null) return;
        var pointer = Pointer.current;
        bool pressed = pointer != null && pointer.press.wasPressedThisFrame;
        if (!pressed) return;
        if (busy)
        {
            if (introTween != null && introTween.IsActive() && introTween.IsPlaying()) introTween.Complete(true);
            return;
        }
        if (Time.unscaledTime < shownAt + 0.12f) return;
        Next();
    }

    private Tween introTween;

    private void OnDestroy()
    {
        if (MechanicIntro.Handler == (Action<string, Action>)Show) MechanicIntro.Handler = null;
    }

    private void Show(string key, Action onDone)
    {
        pages = Pages(key);
        if (pages == null || PlayerPrefs.GetInt(SeenPrefix + key, 0) == 1)
        {
            pages = null;
            onDone?.Invoke();
            return;
        }
        currentKey = key;
        done = onDone;
        page = 0;
        tipMode = false;
        var dimImage = root.GetComponent<Image>();
        if (dimImage != null) dimImage.enabled = true;
        root.blocksRaycasts = true;
        root.DOKill();
        root.gameObject.SetActive(true);
        if (dimImage != null) dimImage.color = new Color(0.04f, 0.02f, 0.01f, 0.9f); // lineer renk uzayinda 0.9 ancak hafif karartir
        root.alpha = 0f;
        root.DOFade(1f, 0.25f).SetLink(root.gameObject);

        if (tipPanel == null) BuildTipPanel();
        tipSticky = false;
        tipGroup.ignoreParentGroups = false;
        mascot.gameObject.SetActive(false);
        bubble.gameObject.SetActive(false);
        LayoutPanel(true);
        SetFace(0);
        tipText.text = "";
        tipPanel.gameObject.SetActive(true);
        tipPanel.DOKill();
        tipPanel.anchoredPosition = new Vector2(0f, -420f);
        busy = true;
        introTween = tipPanel.DOAnchorPosY(26f, 0.4f).SetEase(Ease.OutBack).SetLink(tipPanel.gameObject)
            .OnComplete(() => { busy = false; ShowPage(); StartFaces(); });
        if (hintText != null) hintText.text = Loc.T("TAP TO CONTINUE");
    }

    private void ShowPage()
    {
        shownAt = Time.unscaledTime;
        tipText.text = Loc.T(pages[page]);
        tipText.transform.DOKill(true);
        tipText.transform.DOPunchScale(Vector3.one * 0.05f, 0.25f, 5).SetLink(tipText.gameObject);
        SetFace(page);
        tipFace.DOKill(true);
        tipFace.DOPunchScale(new Vector3(0.06f, -0.06f, 0f), 0.35f, 5).SetLink(tipFace.gameObject);
    }

    private void Next()
    {
        if (busy || pages == null) return;
        page++;
        if (page < pages.Length)
        {
            ShowPage();
            return;
        }
        Finish();
    }

    // ROKO saga kosup cikar, karartma kalkar, oyun baslar.
    private void Finish()
    {
        busy = true;
        PlayerPrefs.SetInt(SeenPrefix + currentKey, 1);
        PlayerPrefs.Save();
        StopFaces();
        tipPanel.DOAnchorPosY(-420f, 0.35f).SetEase(Ease.InBack).SetLink(tipPanel.gameObject);
        root.DOFade(0f, 0.3f).SetDelay(0.25f).SetLink(root.gameObject).OnComplete(() =>
        {
            root.gameObject.SetActive(false);
            tipPanel.gameObject.SetActive(false);
            mascot.gameObject.SetActive(true);
            bubble.gameObject.SetActive(true);
            busy = false;
            pages = null;
            var callback = done;
            done = null;
            callback?.Invoke();
        });
    }
}
