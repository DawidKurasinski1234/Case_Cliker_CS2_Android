using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > Case Clicker > Setup Scene
// Układa UI w SampleScene (landscape 1920x1080, styl CS2 Panorama), tworzy brakujące elementy
// i podpina wszystkie referencje UIManager / managerów. Można uruchamiać wielokrotnie — elementy
// szuka po nazwie, a brakujące tworzy. UWAGA: ponowne uruchomienie nadpisuje pozycje/kolory
// elementów, którymi zarządza (ręczne poprawki layoutu tych elementów zostaną zresetowane).
public static class SceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    // Paleta (ciemny grafit CS2 Panorama + jeden złoty akcent; zielony tylko dla głównych akcji)
    private static readonly Color BgColor = new Color(0.055f, 0.067f, 0.09f, 1f);       // #0E1117
    private static readonly Color SidebarColor = new Color(0.078f, 0.098f, 0.13f, 1f);  // #141922
    private static readonly Color HudColor = new Color(0.078f, 0.098f, 0.13f, 1f);
    private static readonly Color SurfaceColor = new Color(0.10f, 0.125f, 0.16f, 1f);   // #1A2029 — karty, koło
    private static readonly Color ButtonColor = new Color(0.145f, 0.176f, 0.22f, 1f);   // #252D38
    private static readonly Color ActiveColor = new Color(0.23f, 0.27f, 0.34f, 1f);     // zaznaczona zakładka
    private static readonly Color GreenColor = new Color(0.31f, 0.55f, 0.22f, 1f);      // #4F8C38 — OTWÓRZ / KRĘĆ
    private static readonly Color DangerColor = new Color(0.50f, 0.20f, 0.20f, 1f);     // sprzedaż
    private static readonly Color GoldColor = new Color(0.89f, 0.68f, 0.22f, 1f);       // #E4AE39 — kasa, akcenty
    private static readonly Color BorderColor = new Color(0.20f, 0.24f, 0.30f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.94f, 0.96f, 1f);
    private static readonly Color MutedText = new Color(0.68f, 0.72f, 0.79f, 1f);

    private const string GeneratedFolder = "Assets/UI/Generated";
    private static Sprite roundedSprite;
    private static Sprite circleSprite;

    [MenuItem("Tools/Case Clicker/Setup Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath);
        }

        // Własne sprite'y w wysokiej rozdzielczości — wbudowany Knob.psd (32px) rozciągnięty do 400px jest rozmazany
        roundedSprite = GenerateSprite("RoundedRect.png", 96, 96, 24, true);
        circleSprite = GenerateSprite("Circle.png", 512, 512, 256, false);

        ConfigurePlayerSettings();
        EnsureBrightFontMaterial();

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject canvasGo = roots.FirstOrDefault(g => g.name == "Canvas");
        GameObject managerGo = roots.FirstOrDefault(g => g.name == "GameManager");
        if (canvasGo == null || managerGo == null)
        {
            EditorUtility.DisplayDialog("Setup Scene", "Nie znaleziono obiektu 'Canvas' albo 'GameManager' w scenie.", "OK");
            return;
        }

        // ---------------- managery
        DatabaseManager database = Comp<DatabaseManager>(managerGo);
        EconomyManager economy = Comp<EconomyManager>(managerGo);
        CaseOpener caseOpener = Comp<CaseOpener>(managerGo);
        InventoryAndSaveManager inventory = Comp<InventoryAndSaveManager>(managerGo);
        SteamMarketManager market = Comp<SteamMarketManager>(managerGo);
        UpgraderManager upgrader = Comp<UpgraderManager>(managerGo);
        RankManager rank = Comp<RankManager>(managerGo);

        // Balans ekonomii żyje w kodzie (EconomyManager) — scena trzymała stare wartości z Inspektora, więc je resetujemy
        ResetToScriptDefaults(economy);

        caseOpener.databaseManager = database;
        caseOpener.economyManager = economy;
        caseOpener.inventoryManager = inventory;
        inventory.economyManager = economy;
        inventory.databaseManager = database;
        market.databaseManager = database;
        upgrader.economyManager = economy;
        rank.economyManager = economy;
        caseOpener.rankManager = rank;
        inventory.rankManager = rank;

        // ---------------- canvas
        Transform canvas = canvasGo.transform;
        Canvas canvasComp = Comp<Canvas>(canvasGo);
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = Comp<CanvasScaler>(canvasGo);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Comp<GraphicRaycaster>(canvasGo);

        Transform background = Child(canvas, "Background");
        Stretch(background);
        Img(background, BgColor).raycastTarget = false;
        background.SetSiblingIndex(0);

        UIManager ui = Comp<UIManager>(canvasGo);
        ui.economy = economy;
        ui.caseOpener = caseOpener;
        ui.inventory = inventory;
        ui.database = database;
        ui.market = market;
        ui.upgrader = upgrader;
        ui.rank = rank;
        ui.cardSprite = roundedSprite;
        ui.tabNormalColor = ButtonColor;
        ui.tabActiveColor = ActiveColor;
        ui.labelNormalColor = TextColor;
        ui.labelActiveColor = GoldColor;

        BuildSidebar(canvas, ui);
        BuildHud(canvas, ui);

        Transform content = Child(canvas, "ContentArea");
        SetRect(content, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(140, -55), new Vector2(-280, -110));
        Img(content, new Color(0, 0, 0, 0)).raycastTarget = false;

        Transform pClicker = Panel(content, "Panel_Clicker");
        Transform pUpgrades = Panel(content, "Panel_Upgrades");
        Transform pCases = Panel(content, "Panel_Cases");
        Transform pInventory = Panel(content, "Panel_Inventory");
        Transform pMinigames = Panel(content, "Panel_Minigames");
        Transform pShop = Panel(content, "Panel_Shop");
        // Kolejność = UIManager.TabClicker..TabShop
        ui.panels = new[] { pClicker.gameObject, pUpgrades.gameObject, pCases.gameObject, pInventory.gameObject, pMinigames.gameObject, pShop.gameObject };

        BuildClicker(pClicker, ui);
        BuildUpgrades(pUpgrades, ui);
        BuildCases(pCases, ui);
        BuildInventory(pInventory, ui);
        BuildMinigames(pMinigames, ui);
        BuildShop(pShop, ui);
        BuildRewardPopup(canvas, ui);
        BuildToast(canvas, ui);

        // Na starcie: tylko Panel_Clicker aktywny (UIManager i tak to wymusza w Start, pokazując jeden panel naraz)
        for (int i = 0; i < ui.panels.Length; i++) ui.panels[i].SetActive(i == 0);

        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(managerGo);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SceneSetup] Scena ułożona, referencje podpięte i zapisane.");
    }

    // =====================================================================================

    private static void ConfigurePlayerSettings()
    {
        // Wyłącznie poziomo (Landscape Left / Right)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.useAnimatedAutorotation = true;
    }

    // Kolor napisu TMP = kolor wierzchołków x _FaceColor materiału czcionki. Ciemny _FaceColor
    // we wspólnym materiale przyciemniał WSZYSTKIE napisy, dlatego wymuszamy biały.
    private static void EnsureBrightFontMaterial()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null || font.material == null) return;

        Material mat = font.material;
        if (mat.GetColor(ShaderUtilities.ID_FaceColor) != Color.white)
        {
            mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }
    }

    private static void BuildSidebar(Transform canvas, UIManager ui)
    {
        Transform sidebar = Child(canvas, "LeftSidebar");
        SetRect(sidebar, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(280, 0));
        Img(sidebar, SidebarColor);
        EdgeLine(sidebar, "RightEdge", new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(2, 0));

        VerticalLayoutGroup layout = Comp<VerticalLayoutGroup>(sidebar.gameObject);
        layout.padding = new RectOffset(20, 20, 24, 24);
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI logo = Text(sidebar, "Logo", "CASE\n<size=70%><color=#ECEFF3>CLICKER</color></size>", 46, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        logo.characterSpacing = 6;
        Transform edge = sidebar.Find("RightEdge");
        if (edge != null) Comp<LayoutElement>(edge.gameObject).ignoreLayout = true;
        ((RectTransform)logo.transform).sizeDelta = new Vector2(240, 130);
        logo.transform.SetSiblingIndex(0);

        string[] names = { "TabClickBtn", "TabUpgradesBtn", "TabCasesBtn", "TabInvButton", "TabMiniGamesBtn", "TabShopBtn" };
        string[] labels = { "ZARABIAJ", "ULEPSZENIA", "SKRZYNKI", "EKWIPUNEK", "MINIGRY", "SKLEP" };
        ui.tabButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Button b = Btn(sidebar, names[i], labels[i], ButtonColor, 28);
            ((RectTransform)b.transform).sizeDelta = new Vector2(240, 96); // 6 zakładek musi się zmieścić nad panelem rangi
            b.transform.SetSiblingIndex(i + 1);
            ui.tabButtons[i] = b;
        }

        // ---- ranga + pasek XP przyklejone do dołu paska bocznego (poza layoutem)
        Transform rankPanel = Child(sidebar, "RankPanel");
        Comp<LayoutElement>(rankPanel.gameObject).ignoreLayout = true;
        SetRect(rankPanel, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(-40, 160));

        TextMeshProUGUI rankTitle = Text(rankPanel, "RankTitle", "RANGA", 20, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(rankTitle.transform, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 28));
        rankTitle.characterSpacing = 4;

        ui.rankNameText = Text(rankPanel, "RankNameText", "Silver I", 26, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.rankNameText.transform, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(0, 66));

        ui.xpSlider = Bar(rankPanel, "XpSlider", new Color(0.89f, 0.68f, 0.22f), out _);
        SetRect(ui.xpSlider.transform, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(0, 14));

        ui.xpText = Text(rankPanel, "XpText", "0 / 20 XP", 20, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.xpText.transform, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(0, 32));
    }

    private static void BuildHud(Transform canvas, UIManager ui)
    {
        Transform hud = Child(canvas, "TopHUD");
        SetRect(hud, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(140, -55), new Vector2(-280, 110));
        Img(hud, HudColor);
        EdgeLine(hud, "BottomEdge", Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 2));

        ui.creditsText = Text(hud, "CreditsText", "$0.00", 48, TextAlignmentOptions.Left, GoldColor, FontStyles.Bold);
        SetRect(ui.creditsText.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 4), new Vector2(480, 70));

        // Klucze przeniesione do zakładki Skrzynki, pasek Rush B do zakładki Zarabiaj
        foreach (string old in new[] { "KeysText", "FeverLabel", "FeverSlider" })
        {
            Transform t = hud.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        // Combo na środku górnego paska, większe
        ui.comboText = Text(hud, "ComboText", "COMBO x1.00", 46, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.comboText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(480, 80));
        ui.comboText.characterSpacing = 2;
    }

    private static void BuildClicker(Transform panel, UIManager ui)
    {
        Img(panel, new Color(0, 0, 0, 0));

        // Złoty pierścień + ciemne koło w środku (pierścień jako osobny obraz pod przyciskiem)
        Transform ring = Child(panel, "ClickRing");
        SetRect(ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(420, 420));
        Img(ring, GoldColor, circleSprite).raycastTarget = false;
        ring.SetSiblingIndex(0);

        Button click = Btn(panel, "ClickAreaBtn", "KLIKAJ", SurfaceColor, 64, circleSprite);
        SetRect(click.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(396, 396));
        click.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        click.GetComponentInChildren<TextMeshProUGUI>().characterSpacing = 8;
        ui.clickAreaBtn = click;

        // Przyciski ulepszeń przeniesione do zakładki Ulepszenia (stare kopie: w panelu albo w ClickAreaBtn)
        foreach (Transform parent in new[] { panel, click.transform })
        {
            foreach (string old in new[] { "UpgradeClickBtn", "BuyBotBtn" })
            {
                Transform t = parent.Find(old);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
        }

        // ---- pasek Rush B na środku panelu, pod przyciskiem
        ui.feverLabel = Text(panel, "FeverLabel", "RUSH B   0/80", 28, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.feverLabel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(820, 44));
        ui.feverLabel.characterSpacing = 3;

        // FeverSlider: tylko podgląd postępu (bez uchwytu, nieklikalny)
        ui.feverSlider = Bar(panel, "FeverSlider", new Color(0.91f, 0.54f, 0.17f), out Image feverFill);
        SetRect(ui.feverSlider.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -246), new Vector2(820, 30));
        ui.feverFill = feverFill;

        ui.clickInfoText = Text(panel, "ClickInfoText", "", 30, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(ui.clickInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -320), new Vector2(1100, 50));
    }

    private static void BuildUpgrades(Transform panel, UIManager ui)
    {
        Header(panel, "ULEPSZENIA");

        UpgradeCard(panel, "ClickUpgrade", "KLIKNIĘCIE", new Vector2(-525, -10),
            out ui.clickUpgradeLevelText, out ui.clickUpgradeInfoText, out ui.upgradeClickBtn, "UpgradeClickBtn", "ULEPSZ KLIK");
        UpgradeCard(panel, "BotUpgrade", "BOTY", new Vector2(0, -10),
            out ui.botUpgradeLevelText, out ui.botUpgradeInfoText, out ui.buyBotBtn, "BuyBotBtn", "KUP BOTA");
        UpgradeCard(panel, "LuckUpgrade", "SZCZĘŚCIE", new Vector2(525, -10),
            out ui.luckUpgradeLevelText, out ui.luckUpgradeInfoText, out ui.luckUpgradeBtn, "LuckUpgradeBtn", "ULEPSZ");
    }

    // Karta ulepszenia: tytuł, poziom, opis (teraz / po ulepszeniu) i przycisk zakupu
    private static void UpgradeCard(Transform panel, string prefix, string title, Vector2 pos,
        out TMP_Text levelText, out TMP_Text infoText, out Button buyBtn, string btnName, string btnLabel)
    {
        Transform card = Child(panel, prefix + "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(500, 640));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;

        TextMeshProUGUI titleText = Text(card, "Title", title, 34, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(titleText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(460, 50));
        titleText.characterSpacing = 6;

        levelText = Text(card, "LevelText", "Lv 1", 96, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(levelText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(460, 120));

        infoText = Text(card, "InfoText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(infoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(460, 130));

        buyBtn = Btn(card, btnName, btnLabel, GreenColor, 30);
        SetRect(buyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(420, 130));
    }

    private static void BuildCases(Transform panel, UIManager ui)
    {
        // Stary układ (strzałki, osobny przycisk klucza) zastąpiony siatką skrzynek
        foreach (string old in new[] { "PrevCaseBtn", "NextCaseBtn", "OpenCaseKeyBtn" })
        {
            Transform t = panel.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        Header(panel, "SKRZYNKI");

        // ---- licznik kluczy na środku górnej belki sekcji (wąski, żeby nie wchodził na kartę podglądu po prawej, x >= 140)
        Transform keysBadge = Child(panel, "KeysBadge");
        SetRect(keysBadge, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-20, -30), new Vector2(240, 58));
        Img(keysBadge, SurfaceColor, roundedSprite, true).raycastTarget = false;
        ui.keysText = Text(keysBadge, "KeysText", "KLUCZE: 0", 28, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        Stretch(ui.keysText.transform);

        // ---- lewa strona: przewijana siatka wszystkich skrzynek
        Transform scroll = Child(panel, "CaseScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(40, 30);
        scrollRt.offsetMax = new Vector2(-720, -110);
        ui.caseGrid = ScrollGrid(scroll, new Vector2(200, 210), new Vector2(16, 16));

        // ---- prawa strona: szczegóły wybranej skrzynki
        const float cx = 460;
        Transform card = Child(panel, "CaseDetailCard");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -40), new Vector2(640, 860));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;
        card.SetSiblingIndex(0); // pod tytułem, obrazkiem i przyciskami

        ui.caseTitleText = Text(panel, "CaseTitleText", "Skrzynka", 36, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.caseTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 310), new Vector2(600, 100));

        Transform caseImg = Child(panel, "CaseImage");
        SetRect(caseImg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 90), new Vector2(460, 340));
        Image img = Img(caseImg, Color.white);
        img.preserveAspect = true;
        img.raycastTarget = false;
        ui.caseImage = img;

        ui.caseLockText = Text(panel, "CaseLockText", "", 28, TextAlignmentOptions.Center, new Color(0.94f, 0.42f, 0.40f), FontStyles.Bold);
        SetRect(ui.caseLockText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -110), new Vector2(600, 44));

        ui.casePriceText = Text(panel, "CasePriceText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.casePriceText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -185), new Vector2(600, 90));

        // SPRZEDAJ | KUP (albo ODBLOKUJ) | OTWÓRZ
        ui.sellCaseBtn = Btn(panel, "SellCaseBtn", "SPRZEDAJ", DangerColor, 26);
        SetRect(ui.sellCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 202, -340), new Vector2(190, 110));

        ui.buyCaseBtn = Btn(panel, "BuyCaseBtn", "KUP", ButtonColor, 26);
        ui.buyCaseBtn.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        SetRect(ui.buyCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -340), new Vector2(190, 110));

        ui.openCaseBtn = Btn(panel, "OpenCaseBtn", "OTWÓRZ", GreenColor, 26);
        SetRect(ui.openCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 202, -340), new Vector2(190, 110));
    }

    private static void BuildInventory(Transform panel, UIManager ui)
    {
        Header(panel, "EKWIPUNEK");

        ui.sellAllBtn = Btn(panel, "SellAllBtn", "SPRZEDAJ WSZYSTKO", DangerColor, 26);
        SetRect(ui.sellAllBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-40, -28), new Vector2(320, 76));

        ui.inventorySummaryText = Text(panel, "InventorySummaryText", "", 30, TextAlignmentOptions.Right, MutedText);
        SetRect(ui.inventorySummaryText.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-390, -36), new Vector2(700, 60));

        Transform scroll = Child(panel, "InventoryScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(40, 30);
        scrollRt.offsetMax = new Vector2(-40, -130);
        ui.inventoryGrid = ScrollGrid(scroll, new Vector2(260, 210), new Vector2(18, 18));
    }

    private static void BuildMinigames(Transform panel, UIManager ui)
    {
        Header(panel, "UPGRADER");

        // ---- koło szansy (lewa strona)
        Transform wheel = Child(panel, "Wheel");
        SetRect(wheel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360, -10), new Vector2(500, 500));

        Transform ring = Child(wheel, "WheelBg");
        Stretch(ring);
        Img(ring, ButtonColor, circleSprite).raycastTarget = false;

        Transform fillT = Child(wheel, "ChanceFill");
        Stretch(fillT);
        Image fill = Img(fillT, new Color(0.40f, 0.70f, 0.30f, 1f), circleSprite);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0.46f;
        fill.raycastTarget = false;
        ui.chanceFill = fill;

        Transform pointer = Child(wheel, "Pointer");
        SetRect(pointer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(10, 250));
        pointer.localEulerAngles = Vector3.zero;
        Img(pointer, GoldColor, roundedSprite, true).raycastTarget = false;
        ui.wheelPointer = (RectTransform)pointer;

        Transform center = Child(wheel, "WheelCenter");
        SetRect(center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 330));
        Img(center, BgColor, circleSprite).raycastTarget = false;

        ui.chanceText = Text(center, "ChanceText", "46.00%", 54, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        Stretch(ui.chanceText.transform);

        // ---- sterowanie (prawa strona)
        float cx = 400;
        Label(panel, "BetLabel", "STAWKA", new Vector2(cx, 330));
        ui.betText = Text(panel, "BetText", "$1.00", 56, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.betText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 270), new Vector2(640, 70));

        string[] betNames = { "BetMinBtn", "BetHalfBtn", "BetDoubleBtn", "BetMaxBtn" };
        string[] betLabels = { "MIN", "1/2", "x2", "MAX" };
        ui.betButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            Button b = Btn(panel, betNames[i], betLabels[i], ButtonColor, 30);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 240 + i * 160, 175), new Vector2(145, 80));
            ui.betButtons[i] = b;
        }

        Label(panel, "MultiplierLabel", "MNOŻNIK", new Vector2(cx, 85));
        ui.multiplierButtons = new Button[4];
        string[] multLabels = { "x1.5", "x2.0", "x5.0", "x10.0" };
        for (int i = 0; i < 4; i++)
        {
            Button b = Btn(panel, "MultBtn" + i, multLabels[i], ButtonColor, 30);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 240 + i * 160, 10), new Vector2(145, 80));
            ui.multiplierButtons[i] = b;
        }

        ui.upgraderInfoText = Text(panel, "UpgraderInfoText", "", 28, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.upgraderInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -85), new Vector2(700, 50));

        ui.spinBtn = Btn(panel, "SpinBtn", "KRĘĆ", GreenColor, 36);
        SetRect(ui.spinBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -200), new Vector2(480, 120));

        ui.upgraderResultText = Text(panel, "UpgraderResultText", "", 38, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.upgraderResultText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -315), new Vector2(700, 60));

        TextMeshProUGUI soon = Text(panel, "ComingSoonText", "Crash i Coinflip — wkrótce", 24, TextAlignmentOptions.Left, MutedText, FontStyles.Italic);
        SetRect(soon.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(40, 24), new Vector2(600, 40));
    }

    private static void BuildShop(Transform panel, UIManager ui)
    {
        Header(panel, "SKLEP");

        string[] names = { "AdKeyBtn", "AdCashBtn", "AdBoostBtn", "IapPacksBtn" };
        string[] labels =
        {
            "OBEJRZYJ REKLAMĘ\n<size=70%>+1 klucz premium</size>",
            "OBEJRZYJ REKLAMĘ\n<size=70%>+$50.00</size>",
            "BOOST 2x ZAROBKI\n<size=70%>15 minut (reklama)</size>",
            "PAKIETY PREMIUM\n<size=70%>klucze, kredyty, VIP bez reklam</size>",
        };
        Vector2[] positions = { new Vector2(-300, 140), new Vector2(300, 140), new Vector2(-300, -110), new Vector2(300, -110) };
        ui.shopButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Button b = Btn(panel, names[i], labels[i], ButtonColor, 32);
            if (i == 3) b.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), positions[i], new Vector2(540, 200));
            ui.shopButtons[i] = b;
        }

        ui.shopInfoText = Text(panel, "ShopInfoText", "", 26, TextAlignmentOptions.Center, MutedText, FontStyles.Italic);
        SetRect(ui.shopInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(1200, 50));
    }

    private static void BuildRewardPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "RewardPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0)).raycastTarget = true; // przezroczysty, blokuje kliknięcia pod spodem
        popup.SetAsLastSibling();

        Transform blur = Child(popup, "BlurBackground");
        Stretch(blur);
        if (!blur.TryGetComponent(out RawImage _)) blur.gameObject.AddComponent<RawImage>();
        Comp<UIBlurOverlay>(blur.gameObject);
        blur.SetSiblingIndex(0);
        ui.rewardPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -40), new Vector2(760, 720));
        Img(card, SurfaceColor, roundedSprite, true);
        ui.rewardOutline = Comp<Outline>(card.gameObject);
        ui.rewardOutline.effectDistance = new Vector2(2, -2);

        TextMeshProUGUI title = Text(card, "TitleText", "NOWY DROP!", 34, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(title.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(700, 50));
        ui.rewardTitleText = title;

        Transform image = Child(card, "RewardImage");
        SetRect(image, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(520, 300));
        Image rewardImg = Img(image, Color.white);
        rewardImg.preserveAspect = true;
        rewardImg.raycastTarget = false;
        ui.rewardImage = rewardImg;

        ui.rewardNameText = Text(card, "RewardNameText", "", 36, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.rewardNameText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(720, 56));

        ui.rewardDetailsText = Text(card, "RewardDetailsText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.rewardDetailsText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -112), new Vector2(720, 44));

        ui.rewardPriceText = Text(card, "RewardPriceText", "", 40, TextAlignmentOptions.Center, new Color(0.56f, 0.82f, 0.40f), FontStyles.Bold);
        SetRect(ui.rewardPriceText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -165), new Vector2(720, 56));

        ui.rewardSellBtn = Btn(card, "RewardSellBtn", "SPRZEDAJ", DangerColor, 28);
        SetRect(ui.rewardSellBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-175, -268), new Vector2(330, 96));
        ui.rewardKeepBtn = Btn(card, "RewardKeepBtn", "ZACHOWAJ", GreenColor, 28);
        SetRect(ui.rewardKeepBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(175, -268), new Vector2(330, 96));

        Transform bar = Child(card, "RarityBar");
        SetRect(bar, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 12));
        ui.rewardRarityBar = Img(bar, GoldColor);
        ui.rewardRarityBar.raycastTarget = false;

        popup.gameObject.SetActive(false);
    }

    private static void BuildToast(Transform canvas, UIManager ui)
    {
        ui.toastText = Text(canvas, "ToastText", "", 34, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        SetRect(ui.toastText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(140, -130), new Vector2(1000, 60));
        ui.toastText.transform.SetAsLastSibling();
        ui.toastText.gameObject.SetActive(false);
    }

    // =====================================================================================
    // Pomocnicze

    // Zakładki pokazują się pojedynczo na jednolitym tle — bez rozmytego zrzutu ekranu
    private static Transform Panel(Transform content, string name)
    {
        Transform panel = Child(content, name);
        Stretch(panel);
        Img(panel, BgColor);

        Transform oldBlur = panel.Find("BlurBackground");
        if (oldBlur != null) Object.DestroyImmediate(oldBlur.gameObject);
        if (panel.TryGetComponent(out CanvasGroup group)) Object.DestroyImmediate(group);
        return panel;
    }

    // Przewijana pionowo siatka (ScrollRect + RectMask2D + GridLayoutGroup + ContentSizeFitter). Zwraca kontener na kafelki.
    private static RectTransform ScrollGrid(Transform scroll, Vector2 cellSize, Vector2 spacing)
    {
        Img(scroll, new Color(0, 0, 0, 0.001f)); // niemal przezroczyste — łapie przeciąganie palcem
        Comp<RectMask2D>(scroll.gameObject);
        ScrollRect sr = Comp<ScrollRect>(scroll.gameObject);
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 40;
        sr.viewport = (RectTransform)scroll;

        Transform grid = Child(scroll, "Grid");
        SetRect(grid, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        GridLayoutGroup gl = Comp<GridLayoutGroup>(grid.gameObject);
        gl.cellSize = cellSize;
        gl.spacing = spacing;
        gl.padding = new RectOffset(4, 4, 4, 4);
        gl.childAlignment = TextAnchor.UpperLeft;
        gl.constraint = GridLayoutGroup.Constraint.Flexible;
        ContentSizeFitter fitter = Comp<ContentSizeFitter>(grid.gameObject);
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sr.content = (RectTransform)grid;
        return (RectTransform)grid;
    }

    // Pasek postępu (Slider bez uchwytu, nieklikalny) z zaokrąglonym tłem i wypełnieniem
    private static Slider Bar(Transform parent, string name, Color fillColor, out Image fillImage)
    {
        Transform sliderT = Child(parent, name);
        Slider slider = Comp<Slider>(sliderT.gameObject);

        Transform bg = Child(sliderT, "Background");
        Stretch(bg);
        Img(bg, ButtonColor, roundedSprite, true).pixelsPerUnitMultiplier = 4f;

        Transform fillArea = Child(sliderT, "Fill Area");
        Stretch(fillArea);
        Transform fill = Child(fillArea, "Fill");
        SetRect(fill, Vector2.zero, new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fillImage = Img(fill, fillColor, roundedSprite, true);
        fillImage.pixelsPerUnitMultiplier = 4f;

        slider.fillRect = (RectTransform)fill;
        slider.handleRect = null;
        slider.targetGraphic = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        return slider;
    }

    // Przywraca wartości pól komponentu do domyślnych z kodu (nadpisując to, co zapisało się w scenie)
    private static void ResetToScriptDefaults<T>(T target) where T : MonoBehaviour
    {
        GameObject temp = new GameObject("SceneSetupTemp") { hideFlags = HideFlags.HideAndDontSave };
        T defaults = temp.AddComponent<T>();
        EditorUtility.CopySerialized(defaults, target);
        Object.DestroyImmediate(temp);
    }

    private static void EdgeLine(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
    {
        Transform line = Child(parent, name);
        SetRect(line, anchorMin, anchorMax, pivot, Vector2.zero, size);
        Img(line, BorderColor).raycastTarget = false;
    }

    // Generuje antyaliasowany sprite (koło albo zaokrąglony prostokąt do 9-slice) i importuje go jako Sprite.
    private static Sprite GenerateSprite(string fileName, int width, int height, int radius, bool sliced)
    {
        string path = GeneratedFolder + "/" + fileName;
        if (!AssetDatabase.IsValidFolder("Assets/UI")) AssetDatabase.CreateFolder("Assets", "UI");
        if (!AssetDatabase.IsValidFolder(GeneratedFolder)) AssetDatabase.CreateFolder("Assets/UI", "Generated");

        if (!System.IO.File.Exists(path))
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            float halfW = width / 2f, halfH = height / 2f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Odległość ze znakiem od krawędzi zaokrąglonego prostokąta (dla koła: radius = połowa boku)
                    float px = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                    float py = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                    float outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                    byte a = (byte)(Mathf.Clamp01(0.5f - outside) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool dirty = importer.textureType != TextureImporterType.Sprite;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        Vector4 border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
        dirty |= importer.spriteBorder != border;
        importer.spriteBorder = border;
        if (dirty) importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Header(Transform panel, string title)
    {
        TextMeshProUGUI header = Text(panel, "HeaderText", title, 46, TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
        SetRect(header.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -26), new Vector2(700, 70));
    }

    private static void Label(Transform parent, string name, string text, Vector2 pos)
    {
        TextMeshProUGUI label = Text(parent, name, text, 26, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(label.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(640, 40));
    }

    private static Transform Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            t = go.transform;
            t.SetParent(parent, false);
        }
        return t;
    }

    private static T Comp<T>(GameObject go) where T : Component
    {
        if (!go.TryGetComponent(out T c)) c = go.AddComponent<T>();
        return c;
    }

    private static Image Img(Transform t, Color color, Sprite sprite = null, bool sliced = false)
    {
        Image img = Comp<Image>(t.gameObject);
        img.color = color;
        img.sprite = sprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, string text, float size,
        TextAlignmentOptions align, Color color, FontStyles style = FontStyles.Normal)
    {
        Transform t = Child(parent, name);
        TextMeshProUGUI tmp = Comp<TextMeshProUGUI>(t.gameObject);
        if (tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.fontSharedMaterial = tmp.font.material; // bez kopii materiału — kolor napisu ustawia tylko tmp.color
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button Btn(Transform parent, string name, string label, Color color, float fontSize, Sprite sprite = null)
    {
        Transform t = Child(parent, name);
        Image img = Img(t, color, sprite != null ? sprite : roundedSprite, sprite == null);
        img.pixelsPerUnitMultiplier = sprite == null ? 2f : 1f; // mniejsze zaokrąglenie rogów przycisków
        img.raycastTarget = true;
        Button b = Comp<Button>(t.gameObject);
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = ColorBlock.defaultColorBlock;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
        cb.disabledColor = new Color(0.60f, 0.60f, 0.60f, 0.55f);
        cb.colorMultiplier = 1f;
        b.colors = cb;

        TextMeshProUGUI text = Text(t, "Text (TMP)", label, fontSize, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        Stretch(text.transform);
        RectTransform textRt = (RectTransform)text.transform;
        textRt.offsetMin = new Vector2(8, 4);
        textRt.offsetMax = new Vector2(-8, -4);
        return b;
    }

    private static void Stretch(Transform t)
    {
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private static void SetRect(Transform t, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }
}
