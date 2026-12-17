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

        caseOpener.databaseManager = database;
        caseOpener.economyManager = economy;
        caseOpener.inventoryManager = inventory;
        inventory.economyManager = economy;
        inventory.databaseManager = database;
        market.databaseManager = database;
        upgrader.economyManager = economy;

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
        Transform pCases = Panel(content, "Panel_Cases");
        Transform pInventory = Panel(content, "Panel_Inventory");
        Transform pMinigames = Panel(content, "Panel_Minigames");
        Transform pShop = Panel(content, "Panel_Shop");
        ui.panels = new[] { pClicker.gameObject, pCases.gameObject, pInventory.gameObject, pMinigames.gameObject, pShop.gameObject };

        BuildClicker(pClicker, ui);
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

        string[] names = { "TabClickBtn", "TabCasesBtn", "TabInvButton", "TabMiniGamesBtn", "TabShopBtn" };
        string[] labels = { "ZARABIAJ", "SKRZYNKI", "EKWIPUNEK", "MINIGRY", "SKLEP" };
        ui.tabButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Button b = Btn(sidebar, names[i], labels[i], ButtonColor, 30);
            ((RectTransform)b.transform).sizeDelta = new Vector2(240, 120);
            b.transform.SetSiblingIndex(i + 1);
            ui.tabButtons[i] = b;
        }
    }

    private static void BuildHud(Transform canvas, UIManager ui)
    {
        Transform hud = Child(canvas, "TopHUD");
        SetRect(hud, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(140, -55), new Vector2(-280, 110));
        Img(hud, HudColor);
        EdgeLine(hud, "BottomEdge", Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 2));

        ui.creditsText = Text(hud, "CreditsText", "$0.00", 48, TextAlignmentOptions.Left, GoldColor, FontStyles.Bold);
        SetRect(ui.creditsText.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 4), new Vector2(480, 70));

        ui.keysText = Text(hud, "KeysText", "KLUCZE: 0", 28, TextAlignmentOptions.Left, MutedText, FontStyles.Bold);
        SetRect(ui.keysText.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(530, 4), new Vector2(260, 60));

        ui.feverLabel = Text(hud, "FeverLabel", "RUSH B   0/50", 24, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.feverLabel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230, 22), new Vector2(560, 40));

        // FeverSlider: tylko podgląd postępu (bez uchwytu, nieklikalny)
        Transform sliderT = Child(hud, "FeverSlider");
        SetRect(sliderT, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230, -18), new Vector2(560, 22));
        Slider slider = Comp<Slider>(sliderT.gameObject);
        Transform sliderBg = Child(sliderT, "Background");
        Stretch(sliderBg);
        Img(sliderBg, ButtonColor, roundedSprite, true).pixelsPerUnitMultiplier = 4f;
        Transform fillArea = Child(sliderT, "Fill Area");
        Stretch(fillArea);
        Transform fill = Child(fillArea, "Fill");
        SetRect(fill, Vector2.zero, new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image fillImg = Img(fill, new Color(0.91f, 0.54f, 0.17f), roundedSprite, true);
        fillImg.pixelsPerUnitMultiplier = 4f;
        slider.fillRect = (RectTransform)fill;
        slider.handleRect = null;
        slider.targetGraphic = null;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        ui.feverSlider = slider;
        ui.feverFill = fillImg;

        ui.comboText = Text(hud, "ComboText", "COMBO x1.00", 34, TextAlignmentOptions.Right, TextColor, FontStyles.Bold);
        SetRect(ui.comboText.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 4), new Vector2(300, 60));
    }

    private static void BuildClicker(Transform panel, UIManager ui)
    {
        Img(panel, new Color(0, 0, 0, 0));

        // Złoty pierścień + ciemne koło w środku (pierścień jako osobny obraz pod przyciskiem)
        Transform ring = Child(panel, "ClickRing");
        SetRect(ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(420, 420));
        Img(ring, GoldColor, circleSprite).raycastTarget = false;
        ring.SetSiblingIndex(0);

        Button click = Btn(panel, "ClickAreaBtn", "KLIKAJ", SurfaceColor, 64, circleSprite);
        SetRect(click.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(396, 396));
        click.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        click.GetComponentInChildren<TextMeshProUGUI>().characterSpacing = 8;
        ui.clickAreaBtn = click;

        // Wcześniej przyciski ulepszeń były dziećmi ClickAreaBtn — przenosimy je do panelu
        Transform upgrade = click.transform.Find("UpgradeClickBtn");
        if (upgrade != null) upgrade.SetParent(panel, false);
        Transform bot = click.transform.Find("BuyBotBtn");
        if (bot != null) bot.SetParent(panel, false);

        ui.clickInfoText = Text(panel, "ClickInfoText", "", 30, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(ui.clickInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(1100, 50));

        ui.buyBotBtn = Btn(panel, "BuyBotBtn", "KUP BOTA", ButtonColor, 30);
        SetRect(ui.buyBotBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-270, 70), new Vector2(480, 130));

        ui.upgradeClickBtn = Btn(panel, "UpgradeClickBtn", "ULEPSZ KLIK", ButtonColor, 30);
        SetRect(ui.upgradeClickBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(270, 70), new Vector2(480, 130));
    }

    private static void BuildCases(Transform panel, UIManager ui)
    {
        ui.caseTitleText = Text(panel, "CaseTitleText", "Skrzynka", 52, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.caseTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 390), new Vector2(1200, 80));

        Transform caseImg = Child(panel, "CaseImage");
        SetRect(caseImg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(440, 440));
        Image img = Img(caseImg, Color.white);
        img.preserveAspect = true;
        img.raycastTarget = false;
        ui.caseImage = img;

        ui.prevCaseBtn = Btn(panel, "PrevCaseBtn", "<", ButtonColor, 60);
        SetRect(ui.prevCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400, 100), new Vector2(120, 120));
        ui.nextCaseBtn = Btn(panel, "NextCaseBtn", ">", ButtonColor, 60);
        SetRect(ui.nextCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 100), new Vector2(120, 120));

        ui.casePriceText = Text(panel, "CasePriceText", "", 32, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.casePriceText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -175), new Vector2(1000, 50));

        ui.openCaseBtn = Btn(panel, "OpenCaseBtn", "OTWÓRZ", GreenColor, 30);
        SetRect(ui.openCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230, -300), new Vector2(430, 120));
        ui.openCaseKeyBtn = Btn(panel, "OpenCaseKeyBtn", "OTWÓRZ KLUCZEM", ButtonColor, 30);
        ui.openCaseKeyBtn.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        SetRect(ui.openCaseKeyBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230, -300), new Vector2(430, 120));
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
        Img(scroll, new Color(0, 0, 0, 0.001f)); // niemal przezroczyste — łapie przeciąganie palcem
        Comp<RectMask2D>(scroll.gameObject);
        ScrollRect sr = Comp<ScrollRect>(scroll.gameObject);
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 40;
        sr.viewport = scrollRt;

        Transform grid = Child(scroll, "Grid");
        SetRect(grid, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        GridLayoutGroup gl = Comp<GridLayoutGroup>(grid.gameObject);
        gl.cellSize = new Vector2(260, 210);
        gl.spacing = new Vector2(18, 18);
        gl.padding = new RectOffset(4, 4, 4, 4);
        gl.childAlignment = TextAnchor.UpperLeft;
        gl.constraint = GridLayoutGroup.Constraint.Flexible;
        ContentSizeFitter fitter = Comp<ContentSizeFitter>(grid.gameObject);
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sr.content = (RectTransform)grid;
        ui.inventoryGrid = (RectTransform)grid;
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
