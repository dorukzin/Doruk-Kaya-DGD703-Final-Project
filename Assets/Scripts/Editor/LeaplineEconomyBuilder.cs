using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Kit = LeaplineUiKit;

// Ekonomi arayuzu: altin plak sayaci, SOHRET YOLU baloncugu + paneli, sandik ekrani, MAGAZA listesi, bolum oncesi guclendiriciler.
public static partial class LeaplineSceneBuilder
{
    private static readonly Color PlateDeny = Kit.Hex("#FF6E5E");
    private static readonly Color StarPurple = Kit.Hex("#B77CFF");

    private static void AddRewardIcons(GameObject manager)
    {
        var icons = manager.AddComponent<RewardIcons>();
        var so = new SerializedObject(icons);
        so.FindProperty("notes").objectReferenceValue = Kit.IconGem;
        so.FindProperty("plates").objectReferenceValue = Kit.IconPlate;
        so.FindProperty("lives").objectReferenceValue = Kit.IconHeart;
        so.FindProperty("unlimited").objectReferenceValue = Kit.IconInfinity;
        so.FindProperty("superPick").objectReferenceValue = Kit.PieceSuperPick;
        so.FindProperty("firework").objectReferenceValue = Kit.PieceFirework;
        so.FindProperty("smoke").objectReferenceValue = Kit.PieceSmoke;
        so.FindProperty("chestSmall").objectReferenceValue = Kit.ChestSmall;
        so.FindProperty("chestBig").objectReferenceValue = Kit.ChestBig;
        so.FindProperty("chestSuper").objectReferenceValue = Kit.ChestSuper;
        so.FindProperty("guitar").objectReferenceValue = Kit.IconGuitar;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Plak sayaci: koyu hap, solda altin plak, sagda sayi. Dokununca plak paketleri.
    private static Button CreateGoldPill(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var pill = CreateRect(name, parent);
        SetRect(pill, anchor, anchor, anchor, position, size);
        var bg = AddSliced(pill, Kit.Pill, Color.white);
        bg.raycastTarget = true;
        var button = pill.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        pill.gameObject.AddComponent<ButtonPunch>();
        var icon = CreateRect(name + "Icon", pill);
        SetRect(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(46f, 2f), new Vector2(78f, 78f));
        AddImage(icon, Kit.IconPlate, Color.white);
        var text = CreateText(name + "Text", "100", pill, 44f, FontStyles.Normal, Kit.Gold);
        text.fontSharedMaterial = Kit.FontOutline;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        AutoSize(text, 24f);
        Stretch(text.rectTransform, 0f);
        text.rectTransform.offsetMin = new Vector2(94f, 0f);
        text.rectTransform.offsetMax = new Vector2(-50f, 4f);
        // "+" rozeti: buradan plak alinir.
        var plus = CreateRect(name + "Plus", pill);
        SetRect(plus, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Center, new Vector2(-30f, 2f), new Vector2(46f, 46f));
        AddImage(plus, Kit.Round, Kit.Hex("#5FBF3B"));
        var plusText = CreateText(name + "PlusText", "+", plus, 40f, FontStyles.Normal, Kit.Cream);
        plusText.fontSharedMaterial = Kit.FontOutline;
        Stretch(plusText.rectTransform, 0f);
        plusText.rectTransform.offsetMin = new Vector2(0f, 4f);
        var gold = pill.gameObject.AddComponent<GoldPill>();
        var so = new SerializedObject(gold);
        so.FindProperty("text").objectReferenceValue = text;
        so.FindProperty("normal").colorValue = Kit.Gold;
        so.FindProperty("deny").colorValue = PlateDeny;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    // Ana ekranin sag ustu: SOHRET YOLU baloncugu (mor halka = basamak ilerlemesi, kirmizi rozet = alinacak odul).
    private static Button CreateFameBubble(RectTransform page)
    {
        var root = CreateRect("FameBubble", page);
        SetRect(root, TopRight, TopRight, TopRight, new Vector2(-22f, -340f), new Vector2(210f, 250f));
        var body = CreateRect("FameBubbleBody", root);
        SetRect(body, TopCenter, TopCenter, Center, new Vector2(0f, -94f), new Vector2(178f, 178f));
        var bg = AddImage(body, Kit.Round, Kit.Ink);
        bg.raycastTarget = true;
        var ring = CreateRect("FameBubbleRing", body);
        Stretch(ring, 6f);
        var ringImage = AddImage(ring, Kit.Round, StarPurple);
        ringImage.type = Image.Type.Filled;
        ringImage.fillMethod = Image.FillMethod.Radial360;
        ringImage.fillOrigin = (int)Image.Origin360.Top;
        ringImage.fillClockwise = true;
        ringImage.fillAmount = 0.3f;
        var inner = CreateRect("FameBubbleInner", body);
        Stretch(inner, 22f);
        AddImage(inner, Kit.Round, Kit.Hex("#3A2466"));
        var star = CreateRect("FameBubbleStar", body);
        SetRect(star, Center, Center, Center, new Vector2(0f, 2f), new Vector2(120f, 120f));
        AddImage(star, Kit.IconSp, Color.white);
        var tier = CreateText("FameBubbleTier", "0", star, 50f, FontStyles.Normal, Kit.Cream);
        tier.fontSharedMaterial = Kit.FontOutline;
        Stretch(tier.rectTransform, 0f);
        tier.rectTransform.offsetMin = new Vector2(0f, 4f);

        var label = CreateRect("FameBubbleLabel", root);
        SetRect(label, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 0f), new Vector2(210f, 62f));
        AddSliced(label, Kit.Pill, Color.white, 1.5f);
        var labelText = CreateText("FameBubbleLabelText", "FAME ROAD", label, 28f, FontStyles.Normal, Kit.Gold);
        AutoSize(labelText, 18f);
        Stretch(labelText.rectTransform, 0f);
        labelText.rectTransform.offsetMin = new Vector2(12f, 4f);
        labelText.rectTransform.offsetMax = new Vector2(-12f, 0f);

        var badge = CreateRect("FameBubbleBadge", body);
        SetRect(badge, TopRight, TopRight, Center, new Vector2(-14f, -14f), new Vector2(58f, 58f));
        AddImage(badge, Kit.Round, Kit.Hex("#E3463C"));
        var badgeText = CreateText("FameBubbleBadgeText", "1", badge, 32f, FontStyles.Normal, Kit.Cream);
        Stretch(badgeText.rectTransform, 0f);
        badge.gameObject.SetActive(false);

        var button = body.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        body.gameObject.AddComponent<ButtonPunch>();
        var fame = root.gameObject.AddComponent<FameBubble>();
        var so = new SerializedObject(fame);
        so.FindProperty("tierText").objectReferenceValue = tier;
        so.FindProperty("progressRing").objectReferenceValue = ringImage;
        so.FindProperty("badge").objectReferenceValue = badge.gameObject;
        so.FindProperty("badgeText").objectReferenceValue = badgeText;
        so.FindProperty("bubble").objectReferenceValue = body;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    private class FameButtons
    {
        public Button Close, Superstar, Bonus;
    }

    // SOHRET YOLU paneli: sezon + kalan sure, SP cubugu, BEDAVA | SUPERSTAR sutunlari, 50 satir (kodla kopyalanir).
    private static FameRoadPanel CreateFameRoadPanel(Transform canvas, GameObject manager, out FameButtons buttons)
    {
        buttons = new FameButtons();
        var panel = CreatePanel(canvas, "FameRoadPanel", new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.9f), out RectTransform window);
        AddRibbon(window, "FameRibbon", "FAME ROAD", new Vector2(0f, 34f), 640f, out _, out _);
        buttons.Close = AddCloseButton(window);

        var season = CreateText("FameSeasonText", "SEASON 1  •  60 DAYS LEFT", window, 36f, FontStyles.Normal, Kit.Muted);
        AutoSize(season, 22f);
        SetRect(season.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -112f), new Vector2(900f, 50f));
        var warning = CreateText("FameWarningText", "SEASON ENDS SOON! CLAIM YOUR REWARDS.", window, 32f, FontStyles.Normal, PlateDeny);
        AutoSize(warning, 20f);
        SetRect(warning.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -160f), new Vector2(900f, 44f));

        var bar = CreateRect("FameBar", window);
        SetRect(bar, TopCenter, TopCenter, TopCenter, new Vector2(0f, -212f), new Vector2(880f, 76f));
        AddSliced(bar, Kit.Inset, Color.white);
        var fillRect = CreateRect("FameBarFill", bar);
        Stretch(fillRect, 10f);
        var fill = AddImage(fillRect, barFillSprite, StarPurple);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0.3f;
        var tierText = CreateText("FameTierText", "TIER 0", bar, 38f, FontStyles.Normal, Kit.Cream);
        tierText.fontSharedMaterial = Kit.FontOutline;
        tierText.alignment = TextAlignmentOptions.MidlineLeft;
        Stretch(tierText.rectTransform, 0f);
        tierText.rectTransform.offsetMin = new Vector2(30f, 4f);
        var spText = CreateText("FameSpText", "0 / 360 SP", bar, 34f, FontStyles.Normal, Kit.Cream);
        spText.fontSharedMaterial = Kit.FontOutline;
        spText.alignment = TextAlignmentOptions.MidlineRight;
        Stretch(spText.rectTransform, 0f);
        spText.rectTransform.offsetMax = new Vector2(-30f, 4f);

        var freeHead = CreateText("FameFreeHeader", "FREE", window, 40f, FontStyles.Normal, Kit.Cream);
        freeHead.fontSharedMaterial = Kit.FontOutline;
        SetRect(freeHead.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(-250f, -304f), new Vector2(360f, 56f));
        var starHead = CreateText("FameStarHeader", "SUPERSTAR", window, 40f, FontStyles.Normal, StarPurple);
        starHead.fontSharedMaterial = Kit.FontOutline;
        SetRect(starHead.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(250f, -304f), new Vector2(360f, 56f));

        var listFrame = CreateRect("FameListFrame", window);
        listFrame.anchorMin = new Vector2(0f, 0f);
        listFrame.anchorMax = new Vector2(1f, 1f);
        listFrame.offsetMin = new Vector2(24f, 226f);
        listFrame.offsetMax = new Vector2(-24f, -368f);
        AddSliced(listFrame, Kit.Inset, Color.white);
        var viewport = CreateScrollList("FameList", listFrame, 10f, 10f, false, out RectTransform content);
        var row = CreateFameRowTemplate(content);

        buttons.Superstar = CreateButton("FameSuperstarButton", "GET SUPERSTAR", window, Kit.ButtonBlue, 44f);
        SetRect((RectTransform)buttons.Superstar.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(-232f, 40f), new Vector2(440f, 160f));
        buttons.Bonus = CreateButton("FameBonusButton", "BONUS CHEST", window, Kit.ButtonGold, 40f);
        SetRect((RectTransform)buttons.Bonus.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(232f, 40f), new Vector2(440f, 160f));
        foreach (var b in new[] { buttons.Superstar, buttons.Bonus })
        {
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSharedMaterial = Kit.FontOutline;
            label.lineSpacing = -12f;
            AutoSize(label, 24f);
        }

        var fame = manager.AddComponent<FameRoadPanel>();
        var so = new SerializedObject(fame);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("seasonText").objectReferenceValue = season;
        so.FindProperty("warningText").objectReferenceValue = warning;
        so.FindProperty("tierText").objectReferenceValue = tierText;
        so.FindProperty("spText").objectReferenceValue = spText;
        so.FindProperty("progressFill").objectReferenceValue = fill;
        so.FindProperty("scroll").objectReferenceValue = viewport.GetComponent<ScrollRect>();
        so.FindProperty("listContent").objectReferenceValue = content;
        so.FindProperty("rowTemplate").objectReferenceValue = row;
        so.FindProperty("superstarButton").objectReferenceValue = buttons.Superstar;
        so.FindProperty("superstarLabel").objectReferenceValue = buttons.Superstar.GetComponentInChildren<TextMeshProUGUI>();
        so.FindProperty("bonusButton").objectReferenceValue = buttons.Bonus;
        so.FindProperty("bonusLabel").objectReferenceValue = buttons.Bonus.GetComponentInChildren<TextMeshProUGUI>();
        so.FindProperty("cellReady").objectReferenceValue = Kit.ButtonGold;
        so.FindProperty("cellIdle").objectReferenceValue = Kit.Tile;
        so.FindProperty("badgeReached").objectReferenceValue = Kit.PickGold;
        so.FindProperty("badgeLocked").objectReferenceValue = Kit.PickDark;
        so.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);
        return fame;
    }

    private static FameRow CreateFameRowTemplate(RectTransform content)
    {
        var rt = CreateRect("FameRowTemplate", content);
        var layout = rt.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 170f;
        layout.minHeight = 170f;
        var row = rt.gameObject.AddComponent<FameRow>();

        var badge = CreateRect("TierBadge", rt);
        SetRect(badge, Center, Center, Center, Vector2.zero, new Vector2(118f, 132f));
        row.tierBadge = AddImage(badge, Kit.PickDark, Color.white);
        row.tierText = CreateText("TierText", "1", badge, 46f, FontStyles.Normal, Kit.Cream);
        row.tierText.fontSharedMaterial = Kit.FontOutline;
        Stretch(row.tierText.rectTransform, 0f);
        row.tierText.rectTransform.offsetMin = new Vector2(0f, 14f);

        row.free = CreateFameCell(rt, "Free", -250f, false);
        row.star = CreateFameCell(rt, "Star", 250f, true);
        rt.gameObject.SetActive(false);
        return row;
    }

    private static FameRow.Cell CreateFameCell(RectTransform row, string name, float x, bool star)
    {
        var cell = new FameRow.Cell();
        var rt = CreateRect(name + "Cell", row);
        SetRect(rt, Center, Center, Center, new Vector2(x, 0f), new Vector2(370f, 150f));
        cell.background = rt.gameObject.AddComponent<Image>();
        cell.background.sprite = Kit.Tile;
        cell.background.type = Image.Type.Sliced;
        cell.background.color = star ? Kit.Hex("#E7D6FF") : Color.white;
        cell.button = rt.gameObject.AddComponent<Button>();
        rt.gameObject.AddComponent<ButtonPunch>();
        var icon = CreateRect(name + "Icon", rt);
        SetRect(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(86f, 4f), new Vector2(104f, 104f));
        cell.icon = AddImage(icon, Kit.IconGem, Color.white);
        cell.icon.preserveAspect = true;
        cell.amount = CreateText(name + "Amount", "+50", rt, 42f, FontStyles.Normal, Kit.Cream);
        cell.amount.fontSharedMaterial = Kit.FontOutline;
        AutoSize(cell.amount, 22f);
        Stretch(cell.amount.rectTransform, 0f);
        cell.amount.rectTransform.offsetMin = new Vector2(150f, 10f);
        cell.amount.rectTransform.offsetMax = new Vector2(-20f, 0f);
        var check = CreateRect(name + "Check", rt);
        SetRect(check, TopRight, TopRight, Center, new Vector2(-18f, -18f), new Vector2(60f, 60f));
        AddImage(check, Kit.IconCheck, Color.white);
        cell.check = check.gameObject;
        var lockIcon = CreateRect(name + "Lock", rt);
        SetRect(lockIcon, TopRight, TopRight, Center, new Vector2(-18f, -18f), new Vector2(56f, 56f));
        AddImage(lockIcon, Kit.IconLock, Color.white);
        cell.lockIcon = lockIcon.gameObject;
        return cell;
    }

    // Sandik ekrani: sandik, cikan oduller, olasiliklar ve TOPLA.
    private static ChestPanel CreateChestPanel(Transform canvas, GameObject manager, out Button collect)
    {
        var panel = CreatePanel(canvas, "ChestPanel", new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.8f), out RectTransform window);
        AddRibbon(window, "ChestRibbon", "CHEST", new Vector2(0f, 34f), 620f, out TextMeshProUGUI title, out _);
        var chest = CreateRect("ChestImage", window);
        SetRect(chest, TopCenter, TopCenter, Center, new Vector2(0f, -300f), new Vector2(380f, 380f));
        var chestImage = AddImage(chest, Kit.ChestSmall, Color.white);
        chestImage.preserveAspect = true;

        var rewardRow = CreateRect("ChestRewardRow", window);
        SetRect(rewardRow, TopCenter, TopCenter, TopCenter, new Vector2(0f, -520f), new Vector2(940f, 190f));
        var layout = rewardRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 10f;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var chip = CreateRect("ChestChipTemplate", rewardRow);
        chip.sizeDelta = new Vector2(140f, 180f);
        AddSliced(chip, Kit.Tile, Color.white, 1.4f);
        var chipIcon = CreateRect("ChipIcon", chip);
        SetRect(chipIcon, TopCenter, TopCenter, Center, new Vector2(0f, -64f), new Vector2(96f, 96f));
        AddImage(chipIcon, Kit.IconGem, Color.white).preserveAspect = true;
        var chipText = CreateText("ChipText", "+50", chip, 34f, FontStyles.Normal, Kit.Cream);
        chipText.fontSharedMaterial = Kit.FontOutline;
        AutoSize(chipText, 18f);
        SetRect(chipText.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 14f), new Vector2(130f, 50f));
        chip.gameObject.SetActive(false);

        var odds = CreateText("ChestOddsText", "", window, 26f, FontStyles.Normal, Kit.Muted);
        AutoSize(odds, 16f);
        SetRect(odds.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 220f), new Vector2(900f, 110f));

        collect = CreateButton("ChestCollectButton", "COLLECT", window, Kit.ButtonGreen, 60f);
        SetRect((RectTransform)collect.transform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, 56f), new Vector2(480f, 150f));

        var chestPanel = manager.AddComponent<ChestPanel>();
        var so = new SerializedObject(chestPanel);
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("chestImage").objectReferenceValue = chestImage;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("rewardRow").objectReferenceValue = rewardRow;
        so.FindProperty("chipTemplate").objectReferenceValue = chip;
        so.FindProperty("oddsText").objectReferenceValue = odds;
        so.FindProperty("collectButton").objectReferenceValue = collect;
        so.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(collect.onClick, new UnityAction(chestPanel.Collect));
        panel.gameObject.SetActive(false);
        return chestPanel;
    }

    // MAGAZA sekmesi: kayan liste (PLAK | CANLAR | GUCLENDIRICILER | SANDIKLAR).
    private static StoreItems CreateStoreList(RectTransform page, out RectTransform root, out ScrollRect scroll)
    {
        root = CreateRect("StoreList", page);
        root.anchorMin = new Vector2(0f, 0f);
        root.anchorMax = new Vector2(1f, 1f);
        root.offsetMin = new Vector2(40f, NavBarHeight + 150f);
        root.offsetMax = new Vector2(-40f, -470f);
        var viewport = CreateScrollList("StoreScroll", root, 0f, 14f, true, out RectTransform content);
        scroll = viewport.GetComponent<ScrollRect>();

        var buttons = new Button[StoreItems.Count];
        var labels = new TextMeshProUGUI[StoreItems.Count];
        var infos = new TextMeshProUGUI[StoreItems.Count];

        void Row(int id, Sprite icon, string badge, string title, string info, Sprite buttonSprite, bool plates)
        {
            buttons[id] = CreateStoreRow(content, "StoreItem" + id, icon, badge, title, info, buttonSprite, plates, out labels[id], out infos[id]);
        }

        StoreHeader(content, "GOLD RECORDS");
        string[] packInfo = { "A HANDFUL OF RECORDS", "POPULAR", "GREAT VALUE", "BEST VALUE" };
        for (int i = 0; i < GoldRules.PlatePacks.Length; i++)
            Row(StoreItems.PackFirst + i, Kit.IconPlate, GoldRules.PlatePacks[i].Plates.ToString(), "GOLD RECORDS", packInfo[i], Kit.ButtonGreen, false);
        Row(StoreItems.Superstar, Kit.IconCrown, "", "SUPERSTAR ROAD", "THIS SEASON: SUPERSTAR REWARDS AND AN EXCLUSIVE GUITAR", Kit.ButtonBlue, false);

        StoreHeader(content, "LIVES");
        Row(StoreItems.Refill, Kit.IconHeart, "10", "REFILL LIVES", "ALL 10 LIVES, RIGHT NOW", Kit.ButtonGold, true);
        Row(StoreItems.Unlimited1, Kit.IconHeart, "1H", "UNLIMITED LIVES 1 HOUR", "PLAY AS MUCH AS YOU WANT", Kit.ButtonGold, true);
        Row(StoreItems.Unlimited3, Kit.IconHeart, "3H", "UNLIMITED LIVES 3 HOURS", "PLAY AS MUCH AS YOU WANT", Kit.ButtonGold, true);
        Row(StoreItems.Unlimited24, Kit.IconHeart, "24H", "UNLIMITED LIVES 24 HOURS", "A WHOLE DAY OF ROCK", Kit.ButtonGold, true);
        Row(StoreItems.AdLives, Kit.IconHeart, "+2", "WATCH AN AD", "+2 LIVES  •  5 TIMES A DAY", Kit.ButtonBlue, false);

        StoreHeader(content, "BOOSTERS");
        Sprite[] boosterIcons = { Kit.PieceSuperPick, Kit.PieceFirework, Kit.PieceSmoke };
        string[] boosterNames = { "SUPER PICK", "FIREWORK", "SMOKE BOMB" };
        for (int b = 0; b < 3; b++)
        {
            Row(StoreItems.BoosterFirst + b * 2, boosterIcons[b], "x1", boosterNames[b], "YOU HAVE 0", Kit.ButtonGold, true);
            Row(StoreItems.BoosterFirst + b * 2 + 1, boosterIcons[b], "x5", boosterNames[b] + " x5", "YOU HAVE 0", Kit.ButtonGold, true);
        }

        StoreHeader(content, "CHESTS");
        Row(StoreItems.ChestFirst, Kit.ChestSmall, "", "CHEST", "", Kit.ButtonGold, true);
        Row(StoreItems.ChestFirst + 1, Kit.ChestBig, "", "BIG CHEST", "", Kit.ButtonGold, true);
        Row(StoreItems.ChestFirst + 2, Kit.ChestSuper, "", "SUPER CHEST", "", Kit.ButtonGold, true);

        var items = root.gameObject.AddComponent<StoreItems>();
        var so = new SerializedObject(items);
        SetObjects(so.FindProperty("buttons"), buttons);
        SetObjects(so.FindProperty("labels"), labels);
        SetObjects(so.FindProperty("infos"), infos);
        so.FindProperty("scroll").objectReferenceValue = scroll;
        so.FindProperty("burstSprite").objectReferenceValue = barFillSprite;
        so.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < buttons.Length; i++)
            UnityEventTools.AddIntPersistentListener(buttons[i].onClick, new UnityAction<int>(items.Buy), i);
        return items;
    }

    private static void StoreHeader(RectTransform content, string title)
    {
        var text = CreateText("StoreHeader_" + title.Replace(" ", ""), title, content, 46f, FontStyles.Normal, Kit.Gold);
        text.fontSharedMaterial = Kit.FontOutline;
        var le = text.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 80f;
        le.minHeight = 80f;
    }

    private static Button CreateStoreRow(RectTransform content, string name, Sprite icon, string badge, string title, string info,
        Sprite buttonSprite, bool plates, out TextMeshProUGUI price, out TextMeshProUGUI infoText)
    {
        var row = CreateRect(name, content);
        var le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 210f;
        le.minHeight = 210f;
        AddSliced(row, Kit.Tile, Color.white, 1.2f);
        var iconRect = CreateRect(name + "Icon", row);
        SetRect(iconRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(110f, 4f), new Vector2(150f, 150f));
        AddImage(iconRect, icon, Color.white).preserveAspect = true;
        if (!string.IsNullOrEmpty(badge))
        {
            var badgeText = CreateText(name + "Badge", badge, iconRect, 50f, FontStyles.Normal, Kit.Cream);
            badgeText.fontSharedMaterial = Kit.FontOutline;
            AutoSize(badgeText, 24f);
            SetRect(badgeText.rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(0f, -6f), new Vector2(160f, 64f));
        }
        var titleText = CreateText(name + "Title", title, row, 44f, FontStyles.Normal, Kit.Cream);
        titleText.fontSharedMaterial = Kit.FontOutline;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        AutoSize(titleText, 24f);
        SetRect(titleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, 40f), new Vector2(420f, 80f));
        infoText = CreateText(name + "Info", info, row, 28f, FontStyles.Normal, Kit.Muted);
        infoText.alignment = TextAlignmentOptions.TopLeft;
        AutoSize(infoText, 16f);
        SetRect(infoText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, -42f), new Vector2(420f, 80f));

        var buy = CreateButton(name + "BuyButton", "0", row, buttonSprite, 44f);
        SetRect((RectTransform)buy.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(270f, 130f));
        price = buy.GetComponentInChildren<TextMeshProUGUI>();
        if (plates)
        {
            price.rectTransform.offsetMin += new Vector2(64f, 0f);
            var plate = CreateRect(name + "Plate", buy.transform);
            SetRect(plate, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Center, new Vector2(58f, 6f), new Vector2(64f, 64f));
            AddImage(plate, Kit.IconPlate, Color.white);
        }
        return buy;
    }

    // Bolum kartindaki guclendirici satiri.
    private static BoosterPicker CreateBoosterPicker(RectTransform window, GameObject manager, out Button[] slots)
    {
        var row = CreateRect("BoosterRow", window);
        SetRect(row, TopCenter, TopCenter, TopCenter, new Vector2(0f, -662f), new Vector2(640f, 150f));
        var label = CreateText("BoosterRowLabel", "BOOSTERS", window, 28f, FontStyles.Normal, Kit.Gold);
        SetRect(label.rectTransform, TopCenter, TopCenter, TopCenter, new Vector2(0f, -624f), new Vector2(400f, 40f));
        slots = new Button[3];
        var icons = new Image[3];
        var labels = new TextMeshProUGUI[3];
        var marks = new GameObject[3];
        var plateIcons = new GameObject[3];
        Sprite[] sprites = { Kit.PieceSuperPick, Kit.PieceFirework, Kit.PieceSmoke };
        for (int i = 0; i < 3; i++)
        {
            var slot = CreateRect("BoosterSlot" + i, row);
            SetRect(slot, Center, Center, Center, new Vector2((i - 1) * 210f, -4f), new Vector2(180f, 150f));
            var bg = AddSliced(slot, Kit.Inset, Color.white);
            bg.raycastTarget = true;
            var mark = CreateRect("BoosterMark" + i, slot);
            Stretch(mark, -6f);
            AddSliced(mark, Kit.ButtonGreen, new Color(1f, 1f, 1f, 0.9f), 1.4f);
            mark.SetAsFirstSibling();
            marks[i] = mark.gameObject;
            var icon = CreateRect("BoosterIcon" + i, slot);
            SetRect(icon, TopCenter, TopCenter, Center, new Vector2(0f, -56f), new Vector2(96f, 96f));
            icons[i] = AddImage(icon, sprites[i], Color.white);
            icons[i].preserveAspect = true;
            labels[i] = CreateText("BoosterLabel" + i, "x0", slot, 32f, FontStyles.Normal, Kit.Cream);
            labels[i].fontSharedMaterial = Kit.FontOutline;
            AutoSize(labels[i], 18f);
            SetRect(labels[i].rectTransform, BottomCenter, BottomCenter, BottomCenter, new Vector2(14f, 4f), new Vector2(130f, 44f));
            var plate = CreateRect("BoosterPlate" + i, slot);
            SetRect(plate, BottomCenter, BottomCenter, Center, new Vector2(-46f, 26f), new Vector2(40f, 40f));
            AddImage(plate, Kit.IconPlate, Color.white);
            plateIcons[i] = plate.gameObject;
            slots[i] = slot.gameObject.AddComponent<Button>();
            slots[i].transition = Selectable.Transition.None;
            slot.gameObject.AddComponent<ButtonPunch>();
        }
        var picker = manager.AddComponent<BoosterPicker>();
        var so = new SerializedObject(picker);
        SetObjects(so.FindProperty("slots"), slots);
        SetObjects(so.FindProperty("icons"), icons);
        SetObjects(so.FindProperty("labels"), labels);
        SetObjects(so.FindProperty("marks"), marks);
        SetObjects(so.FindProperty("plateIcons"), plateIcons);
        so.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < 3; i++)
            UnityEventTools.AddIntPersistentListener(slots[i].onClick, new UnityAction<int>(picker.Tap), i);
        return picker;
    }
}
