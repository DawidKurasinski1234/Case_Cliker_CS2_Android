using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Tools > Case Clicker > Setup Scene
// Układa UI w SampleScene (landscape 1920x1080, styl CS2 Panorama), tworzy brakujące elementy
// i podpina wszystkie referencje UIManager / managerów. Można uruchamiać wielokrotnie — elementy
// szuka po nazwie, a brakujące tworzy. UWAGA: ponowne uruchomienie nadpisuje pozycje/kolory
// elementów, którymi zarządza (ręczne poprawki layoutu tych elementów zostaną zresetowane).
public static class SceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    // Paleta: stalowe szarości (tło z gradientem, szare kafelki), niebieski akcent zaznaczenia,
    // złoty tylko dla salda / rangi, zielony dla głównych akcji.
    private static readonly Color BgTop = new Color(0.20f, 0.22f, 0.245f, 1f);
    private static readonly Color BgBottom = new Color(0.085f, 0.095f, 0.11f, 1f);
    private static readonly Color BgColor = new Color(0.12f, 0.13f, 0.15f, 1f);
    private static readonly Color SidebarColor = new Color(0.06f, 0.067f, 0.078f, 0.94f);
    private static readonly Color HudColor = new Color(0.06f, 0.067f, 0.078f, 0.90f);
    private static readonly Color SurfaceColor = new Color(0.15f, 0.163f, 0.183f, 0.96f);  // karty, koło
    private static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.30f, 1f);
    private static readonly Color TabColor = new Color(1f, 1f, 1f, 0.04f);                 // zakładka nieaktywna: płaska
    private static readonly Color ActiveColor = new Color(0.29f, 0.47f, 0.60f, 1f);        // niebieskie podświetlenie
    private static readonly Color GreenColor = new Color(0.33f, 0.55f, 0.24f, 1f);         // OTWÓRZ / KRĘĆ / KUP
    private static readonly Color DangerColor = new Color(0.52f, 0.22f, 0.21f, 1f);        // sprzedaż
    private static readonly Color GoldColor = new Color(0.89f, 0.68f, 0.22f, 1f);          // saldo, ranga
    private static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color TextColor = new Color(0.92f, 0.93f, 0.94f, 1f);
    private static readonly Color MutedText = new Color(0.66f, 0.69f, 0.73f, 1f);
    private static readonly Color TileTop = new Color(0.37f, 0.39f, 0.42f, 1f);           // kafelek przedmiotu: gradient
    private static readonly Color TileBottom = new Color(0.23f, 0.245f, 0.265f, 1f);

    private const string FontFolder = "Assets/UI/Fonts";
    private static TMP_FontAsset uiFont;
    private static Sprite tileSprite;
    private static Sprite starSprite;
    private static Sprite bgSprite;
    private static Sprite shadeSprite;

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
        tileSprite = GenerateGradient("TileGradient.png", TileTop, TileBottom);
        bgSprite = GenerateGradient("BgGradient.png", BgTop, BgBottom);
        shadeSprite = GenerateGradient("ShadeGradient.png", Color.white, new Color(0.58f, 0.58f, 0.58f, 1f)); // do kafelków w kolorze rzadkości
        starSprite = GenerateStar("RareStar.png", 256); // ikona rzadkiego przedmiotu (nóż / rękawice) w ruletce

        ConfigurePlayerSettings();
        EnsureBrightFontMaterial();
        uiFont = EnsureUiFont();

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
        TradeUpManager tradeUp = Comp<TradeUpManager>(managerGo);
        AchievementManager achievements = Comp<AchievementManager>(managerGo);
        CoinflipManager coinflip = Comp<CoinflipManager>(managerGo);
        CrashManager crash = Comp<CrashManager>(managerGo);
        BattleManager battle = Comp<BattleManager>(managerGo);
        JackpotManager jackpot = Comp<JackpotManager>(managerGo);
        AudioManager audio = Comp<AudioManager>(managerGo);

        // Balans ekonomii żyje w kodzie (EconomyManager) — scena trzymała stare wartości z Inspektora, więc je resetujemy
        ResetToScriptDefaults(economy);

        caseOpener.databaseManager = database;
        caseOpener.economyManager = economy;
        caseOpener.inventoryManager = inventory;
        inventory.economyManager = economy;
        inventory.databaseManager = database;
        market.databaseManager = database;
        market.caseOpener = caseOpener;
        market.inventoryManager = inventory;
        upgrader.economyManager = economy;
        upgrader.databaseManager = database;
        upgrader.inventoryManager = inventory;
        rank.economyManager = economy;
        economy.rankManager = rank;
        tradeUp.databaseManager = database;
        tradeUp.inventoryManager = inventory;
        tradeUp.rankManager = rank;
        caseOpener.rankManager = rank;
        inventory.rankManager = rank;
        inventory.achievementManager = achievements;
        achievements.economyManager = economy;
        achievements.caseOpener = caseOpener;
        achievements.inventoryManager = inventory;
        achievements.rankManager = rank;
        achievements.tradeUpManager = tradeUp;
        achievements.upgraderManager = upgrader;
        achievements.databaseManager = database;
        achievements.coinflipManager = coinflip;
        achievements.crashManager = crash;
        coinflip.economyManager = economy;
        crash.economyManager = economy;
        crash.inventoryManager = inventory;
        crash.upgraderManager = upgrader;
        battle.economyManager = economy;
        battle.caseOpener = caseOpener;
        battle.inventoryManager = inventory;
        battle.rankManager = rank;
        achievements.battleManager = battle;
        achievements.jackpotManager = jackpot;
        jackpot.inventoryManager = inventory;
        audio.economyManager = economy;
        audio.caseOpener = caseOpener;
        audio.rankManager = rank;
        audio.inventoryManager = inventory;
        jackpot.upgraderManager = upgrader;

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
        Img(background, Color.white, bgSprite).raycastTarget = false;
        background.SetSiblingIndex(0);

        UIManager ui = Comp<UIManager>(canvasGo);
        ui.economy = economy;
        ui.caseOpener = caseOpener;
        ui.inventory = inventory;
        ui.database = database;
        ui.market = market;
        ui.upgrader = upgrader;
        ui.rank = rank;
        ui.tradeUp = tradeUp;
        ui.achievements = achievements;
        ui.coinflip = coinflip;
        ui.crash = crash;
        ui.battle = battle;
        ui.jackpot = jackpot;
        ui.cardSprite = roundedSprite;
        ui.tileSprite = tileSprite;
        ui.shadeSprite = shadeSprite;
        ui.circleSprite = circleSprite;
        ui.rareStarSprite = starSprite;
        ui.uiFont = uiFont;
        ui.tabNormalColor = TabColor;
        ui.tabActiveColor = ActiveColor;
        ui.labelNormalColor = new Color(0.80f, 0.82f, 0.85f, 1f);
        ui.labelActiveColor = Color.white;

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
        Transform pAchievements = Panel(content, "Panel_Achievements");
        Transform pSettings = Panel(content, "Panel_Settings");
        // Kolejność = UIManager.TabClicker..TabSettings
        ui.panels = new[] { pClicker.gameObject, pUpgrades.gameObject, pCases.gameObject, pInventory.gameObject, pMinigames.gameObject, pShop.gameObject, pAchievements.gameObject, pSettings.gameObject };

        BuildClicker(pClicker, ui);
        BuildUpgrades(pUpgrades, ui);
        BuildCases(pCases, ui);
        BuildInventory(pInventory, ui);
        BuildMinigames(pMinigames, ui);
        BuildShop(pShop, ui);
        BuildAchievements(pAchievements, ui);
        BuildSettings(pSettings, ui);
        BuildRewardPopup(canvas, ui);
        BuildBuyManyPopup(canvas, ui);
        BuildRoulette(canvas, ui);
        BuildMultiRewardPopup(canvas, ui);
        BuildBattleLootPopup(canvas, ui);
        BuildSkinPickerPopup(canvas, ui);
        BuildBattlePickerPopup(canvas, ui);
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
        layout.spacing = 8;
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

        string[] names = { "TabClickBtn", "TabUpgradesBtn", "TabCasesBtn", "TabInvButton", "TabMiniGamesBtn", "TabShopBtn", "TabAchievementsBtn", "TabSettingsBtn" };
        string[] labels = { "ZARABIAJ", "ULEPSZENIA", "SKRZYNKI", "EKWIPUNEK", "MINIGRY", "SKLEP", "OSIĄGNIĘCIA", "USTAWIENIA" };
        ui.tabButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            // 8 zakładek po 80 px — mieszczą się między logo a panelem rangi
            Button b = Btn(sidebar, names[i], labels[i], TabColor, 26);
            ((RectTransform)b.transform).sizeDelta = new Vector2(240, 80);
            Image tabImg = b.GetComponent<Image>();
            tabImg.sprite = null; // płaskie, kanciaste zakładki
            tabImg.type = Image.Type.Simple;
            b.GetComponentInChildren<TextMeshProUGUI>().characterSpacing = 2;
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

        ui.downloadStatusText = Text(hud, "DownloadStatusText", "", 22, TextAlignmentOptions.Right, MutedText, FontStyles.Bold);
        SetRect(ui.downloadStatusText.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-36, 4), new Vector2(420, 40));

        // Combo na środku górnego paska, większe
        ui.comboText = Text(hud, "ComboText", "COMBO x1.00", 46, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.comboText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(480, 80));
        ui.comboText.characterSpacing = 2;

        // Na pozostałych zakładkach w tym samym miejscu: nazwa zakładki
        ui.tabTitleText = Text(hud, "TabTitleText", "", 40, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.tabTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(600, 70));
        ui.tabTitleText.characterSpacing = 4;

        // ... a w Minigrach przełącznik gier
        Transform switcher = Child(hud, "MinigameSwitcher");
        SetRect(switcher, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(900, 70));
        ui.minigameSwitcher = switcher.gameObject;
        string[] games = { "UPGRADER", "COINFLIP", "CRASH", "JACKPOT", "BITWY" };
        ui.minigameButtons = new Button[games.Length];
        for (int i = 0; i < games.Length; i++)
        {
            Button b = Btn(switcher, "Game" + i + "Btn", games[i], ButtonColor, 24);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360 + i * 180, 0), new Vector2(170, 62));
            ui.minigameButtons[i] = b;
        }
        switcher.gameObject.SetActive(false);

        // ... a w Skrzynkach kategorie: co otwieramy (KLUCZE = sklep kluczy zamiast siatki i podglądu)
        Transform cats = Child(hud, "CaseCategorySwitcher");
        SetRect(cats, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(920, 70));
        ui.caseCategorySwitcher = cats.gameObject;
        string[] catLabels = { "SKRZYNKI", "KOLEKCJE", "KAPSUŁKI", "PRZYPINKI", "PAMIĄTKI", "KLUCZE" };
        ui.caseCategoryButtons = new Button[catLabels.Length];
        for (int i = 0; i < catLabels.Length; i++)
        {
            Button b = Btn(cats, "Cat" + i + "Btn", catLabels[i], ButtonColor, 22);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-387.5f + i * 155, 0), new Vector2(145, 62));
            ui.caseCategoryButtons[i] = b;
        }
        cats.gameObject.SetActive(false);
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

        // 4 karty po 380 px (panel ma ok. 1640 px szerokości)
        UpgradeCard(panel, "ClickUpgrade", "KLIKNIĘCIE", new Vector2(-600, -10),
            out ui.clickUpgradeLevelText, out ui.clickUpgradeInfoText, out ui.clickUpgradeRankText, out ui.upgradeClickBtn, "UpgradeClickBtn", "ULEPSZ KLIK");
        UpgradeCard(panel, "BotUpgrade", "BOTY", new Vector2(-200, -10),
            out ui.botUpgradeLevelText, out ui.botUpgradeInfoText, out ui.botUpgradeRankText, out ui.buyBotBtn, "BuyBotBtn", "KUP BOTA");
        UpgradeCard(panel, "LuckUpgrade", "SZCZĘŚCIE", new Vector2(200, -10),
            out ui.luckUpgradeLevelText, out ui.luckUpgradeInfoText, out ui.luckUpgradeRankText, out ui.luckUpgradeBtn, "LuckUpgradeBtn", "ULEPSZ");
        UpgradeCard(panel, "OfflineUpgrade", "DOCHÓD OFFLINE", new Vector2(600, -10),
            out ui.offlineUpgradeLevelText, out ui.offlineUpgradeInfoText, out ui.offlineUpgradeRankText, out ui.offlineUpgradeBtn, "OfflineUpgradeBtn", "ULEPSZ");
    }

    // Karta ulepszenia: tytuł, poziom, opis (teraz / po ulepszeniu) i przycisk zakupu
    private static void UpgradeCard(Transform panel, string prefix, string title, Vector2 pos,
        out TMP_Text levelText, out TMP_Text infoText, out TMP_Text rankText, out Button buyBtn, string btnName, string btnLabel)
    {
        Transform card = Child(panel, prefix + "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(380, 640));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;

        TextMeshProUGUI titleText = Text(card, "Title", title, 30, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(titleText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(350, 50));
        titleText.characterSpacing = 4;

        levelText = Text(card, "LevelText", "Lv 1", 96, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(levelText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(350, 120));

        infoText = Text(card, "InfoText", "", 23, TextAlignmentOptions.Center, MutedText);
        SetRect(infoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(350, 130));

        // Między opisem a przyciskiem: limit poziomu na obecnej randze / informacja, że ranga jest za niska
        rankText = Text(card, "RankLimitText", "", 20, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(rankText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -118), new Vector2(350, 56));

        buyBtn = Btn(card, btnName, btnLabel, GreenColor, 30);
        SetRect(buyBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(330, 130));
    }

    private static void BuildCases(Transform panel, UIManager ui)
    {
        // Stary układ (strzałki, osobny przycisk klucza) zastąpiony siatką skrzynek
        foreach (string old in new[] { "PrevCaseBtn", "NextCaseBtn", "OpenCaseKeyBtn", "KeysBadge",
                     "CatCasesBtn", "CatCapsulesBtn", "CatPinsBtn", "CatSouvenirsBtn", "CatKeysBtn" })
        {
            Transform t = panel.Find(old);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        Header(panel, "SKRZYNKI");


        // ---- lewa strona: przewijana siatka wszystkich skrzynek
        Transform scroll = Child(panel, "CaseScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(40, 30);
        scrollRt.offsetMax = new Vector2(-720, -30); // kategorie są na górnym pasku — siatka zaczyna się wyżej
        ui.caseGrid = ScrollGrid(scroll, new Vector2(196, 236), new Vector2(14, 16));

        // ---- prawa strona: szczegóły wybranej skrzynki
        const float cx = 460;
        Transform card = Child(panel, "CaseDetailCard");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -40), new Vector2(640, 860));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;
        card.SetSiblingIndex(0); // pod tytułem, obrazkiem i przyciskami

        ui.caseTitleText = Text(panel, "CaseTitleText", "Skrzynka", 36, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.caseTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 310), new Vector2(600, 100));

        Transform caseImgBg = Child(panel, "CaseImageBg");
        SetRect(caseImgBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 90), new Vector2(560, 360));
        Img(caseImgBg, Color.white, tileSprite).raycastTarget = false;
        caseImgBg.SetSiblingIndex(1); // nad kartą, pod obrazkiem

        Transform caseImg = Child(panel, "CaseImage");
        SetRect(caseImg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 90), new Vector2(460, 340));
        Image img = Img(caseImg, Color.white);
        img.preserveAspect = true;
        img.raycastTarget = false;
        ui.caseImage = img;

        ui.caseLockText = Text(panel, "CaseLockText", "", 28, TextAlignmentOptions.Center, new Color(0.94f, 0.42f, 0.40f), FontStyles.Bold);
        SetRect(ui.caseLockText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -110), new Vector2(600, 44));

        ui.casePriceText = Text(panel, "CasePriceText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.casePriceText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -165), new Vector2(600, 50));

        ui.buyManyBtn = Btn(panel, "BuyManyBtn", "KUP WIELE", ButtonColor, 24);
        ui.buyManyBtn.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        SetRect(ui.buyManyBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 151, -235), new Vector2(292, 62));

        ui.openManyBtn = Btn(panel, "OpenManyBtn", "OTWÓRZ WIELE", GreenColor, 24);
        SetRect(ui.openManyBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 151, -235), new Vector2(292, 62));

        // SPRZEDAJ | KUP (albo ODBLOKUJ) | OTWÓRZ
        ui.sellCaseBtn = Btn(panel, "SellCaseBtn", "SPRZEDAJ", DangerColor, 26);
        SetRect(ui.sellCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 202, -340), new Vector2(190, 110));

        ui.buyCaseBtn = Btn(panel, "BuyCaseBtn", "KUP", ButtonColor, 26);
        ui.buyCaseBtn.GetComponentInChildren<TextMeshProUGUI>().color = GoldColor;
        SetRect(ui.buyCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -340), new Vector2(190, 110));

        ui.openCaseBtn = Btn(panel, "OpenCaseBtn", "OTWÓRZ", GreenColor, 26);
        SetRect(ui.openCaseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 202, -340), new Vector2(190, 110));

        ui.caseBrowseObjects = new[]
        {
            scroll.gameObject, card.gameObject, ui.caseTitleText.gameObject, caseImgBg.gameObject, caseImg.gameObject,
            ui.caseLockText.gameObject, ui.casePriceText.gameObject, ui.buyManyBtn.gameObject, ui.openManyBtn.gameObject,
            ui.sellCaseBtn.gameObject, ui.buyCaseBtn.gameObject, ui.openCaseBtn.gameObject,
        };

        // ---- widok KLUCZE: liczba posiadanych kluczy i zakup za saldo
        Transform keys = Child(panel, "KeysView");
        Stretch(keys);
        ui.keysView = keys.gameObject;

        Transform keysCard = Child(keys, "KeysCard");
        SetRect(keysCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(980, 620));
        Img(keysCard, SurfaceColor, roundedSprite, true).raycastTarget = false;

        ui.keysCountText = Text(keysCard, "KeysCountText", "", 110, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.keysCountText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 200));

        ui.keysInfoText = Text(keysCard, "KeysInfoText",
            "Klucz otwiera jedną skrzynkę z bronią. Kolekcje, kapsułki, przypinki i pamiątki otwiera się bez klucza.\nBrak klucza przy otwieraniu skrzynki = automatyczny zakup za cenę klucza.",
            24, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.keysInfoText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(900, 90));

        string[] keyNames = { "BuyKey1Btn", "BuyKey5Btn", "BuyKey10Btn", "BuyKeyMaxBtn" };
        ui.keyBuyButtons = new Button[keyNames.Length];
        for (int i = 0; i < keyNames.Length; i++)
        {
            Button b = Btn(keysCard, keyNames[i], "", i == keyNames.Length - 1 ? GreenColor : ButtonColor, 30);
            SetRect(b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-345 + i * 230, 50), new Vector2(210, 120));
            ui.keyBuyButtons[i] = b;
        }
        keys.gameObject.SetActive(false);
    }

    private static void BuildInventory(Transform panel, UIManager ui)
    {
        Header(panel, "EKWIPUNEK");

        ui.sellAllBtn = Btn(panel, "SellAllBtn", "SPRZEDAJ WSZYSTKO", DangerColor, 26);
        SetRect(ui.sellAllBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-40, -28), new Vector2(300, 76));
        ui.sellAllBtn.GetComponentInChildren<TextMeshProUGUI>().fontSize = 24;

        // Rząd przycisków od prawej: SPRZEDAJ WSZYSTKO/WYBRANE | WYBIERZ | KONTRAKT | KOLEKCJE | SORTOWANIE
        ui.selectModeBtn = Btn(panel, "SelectModeBtn", "WYBIERZ", ButtonColor, 24);
        SetRect(ui.selectModeBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-356, -28), new Vector2(190, 76));

        ui.contractBtn = Btn(panel, "ContractBtn", "KONTRAKT", ActiveColor, 24);
        SetRect(ui.contractBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-562, -28), new Vector2(200, 76));

        ui.collectionsBtn = Btn(panel, "CollectionsBtn", "KOLEKCJE", ActiveColor, 24);
        SetRect(ui.collectionsBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-778, -28), new Vector2(200, 76));

        ui.inventorySortBtn = Btn(panel, "InventorySortBtn", "SORTUJ", ButtonColor, 20);
        SetRect(ui.inventorySortBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-994, -28), new Vector2(200, 76));

        // Podsumowanie na środku wolnej strefy po lewej od przycisków, na ich wysokości
        // (przyciski kończą się 1194 px od prawej krawędzi panelu)
        ui.inventorySummaryText = Text(panel, "InventorySummaryText", "", 24, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.inventorySummaryText.transform, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-1194 / 2f, -66), new Vector2(-1194 - 30, 60));
        ui.inventorySummaryText.enableAutoSizing = true;
        ui.inventorySummaryText.fontSizeMin = 16;
        ui.inventorySummaryText.fontSizeMax = 24;
        ui.inventorySummaryText.textWrappingMode = TextWrappingModes.NoWrap;

        Transform scroll = Child(panel, "InventoryScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(40, 30);
        scrollRt.offsetMax = new Vector2(-40, -130);
        ui.inventoryGrid = ScrollGrid(scroll, new Vector2(236, 250), new Vector2(18, 20));
        ui.inventoryScroll = scrollRt;

        // ---- pasek kontraktu (widoczny tylko w trybie kontraktu; siatka ekwipunku zjeżdża wtedy niżej)
        Transform bar = Child(panel, "ContractBar");
        SetRect(bar, new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(-80, 286));
        Img(bar, SurfaceColor, roundedSprite, true).raycastTarget = true;
        ui.contractBar = bar.gameObject;

        Transform slots = Child(bar, "ContractSlots");
        SetRect(slots, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -18), new Vector2(1180, 112));
        HorizontalLayoutGroup hl = Comp<HorizontalLayoutGroup>(slots.gameObject);
        hl.spacing = 8;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;
        ui.contractSlots = (RectTransform)slots; // sloty mają stałą szerokość (LayoutElement ustawiany w UIManager)

        ui.signContractBtn = Btn(bar, "SignContractBtn", "PODPISZ KONTRAKT", GreenColor, 28);
        SetRect(ui.signContractBtn.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-20, -18), new Vector2(300, 112));

        ui.contractInfoText = Text(bar, "ContractInfoText", "", 23, TextAlignmentOptions.TopLeft, TextColor);
        SetRect(ui.contractInfoText.transform, Vector2.zero, new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-40, 130));
        bar.gameObject.SetActive(false);

        // ---- widok kolekcji (zamiast siatki ekwipunku): lista kolekcji po lewej, przedmioty wybranej po prawej
        Transform view = Child(panel, "CollectionsView");
        Offsets(view, Vector2.zero, Vector2.one, new Vector2(40, 30), new Vector2(-40, -120));
        ui.collectionsView = view.gameObject;

        Transform listScroll = Child(view, "CollectionListScroll");
        Offsets(listScroll, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(460, 0));
        ui.collectionList = ScrollGrid(listScroll, new Vector2(444, 62), new Vector2(0, 8));

        ui.collectionTitleText = Text(view, "CollectionTitleText", "", 34, TextAlignmentOptions.Left, TextColor, FontStyles.Bold);
        Offsets(ui.collectionTitleText.transform, new Vector2(0, 1), Vector2.one, new Vector2(490, -50), new Vector2(-340, 0));
        ui.collectionTitleText.textWrappingMode = TextWrappingModes.NoWrap;
        ui.collectionTitleText.overflowMode = TextOverflowModes.Ellipsis;

        ui.collectionProgressText = Text(view, "CollectionProgressText", "", 22, TextAlignmentOptions.Left, MutedText);
        Offsets(ui.collectionProgressText.transform, new Vector2(0, 1), Vector2.one, new Vector2(490, -96), new Vector2(-340, -52));

        ui.claimCollectionBtn = Btn(view, "ClaimCollectionBtn", "ODBIERZ", GreenColor, 24);
        SetRect(ui.claimCollectionBtn.transform, Vector2.one, Vector2.one, Vector2.one, Vector2.zero, new Vector2(320, 90));

        Transform itemsScroll = Child(view, "CollectionItemsScroll");
        Offsets(itemsScroll, Vector2.zero, Vector2.one, new Vector2(490, 0), new Vector2(0, -110));
        ui.collectionGrid = ScrollGrid(itemsScroll, new Vector2(196, 236), new Vector2(14, 16));
        view.gameObject.SetActive(false);
    }

    private static void BuildMinigames(Transform minigamesPanel, UIManager ui)
    {
        // Każda minigra ma własny widok; stare elementy leżące bezpośrednio w panelu są usuwane
        for (int i = minigamesPanel.childCount - 1; i >= 0; i--)
        {
            Transform c = minigamesPanel.GetChild(i);
            if (c.name != "UpgraderView" && c.name != "MinigameSoonView" && c.name != "CoinflipView" && c.name != "CrashView" && c.name != "BattleView" && c.name != "JackpotView")
                Object.DestroyImmediate(c.gameObject);
        }

        Transform soon = Child(minigamesPanel, "MinigameSoonView");
        Stretch(soon);
        ui.minigameSoonView = soon.gameObject;
        ui.minigameSoonText = Text(soon, "SoonText", "", 44, TextAlignmentOptions.Center, TextColor);
        Stretch(ui.minigameSoonText.transform);
        soon.gameObject.SetActive(false);

        BuildCoinflip(minigamesPanel, ui);
        BuildCrash(minigamesPanel, ui);
        BuildBattle(minigamesPanel, ui);
        BuildJackpot(minigamesPanel, ui);

        Transform panel = Child(minigamesPanel, "UpgraderView");
        Stretch(panel);
        ui.upgraderView = panel.gameObject;

        // Stare elementy stawki leżały bezpośrednio w panelu — teraz są w grupie CreditBetGroup
        foreach (string old in new[] { "BetLabel", "BetText", "BetMinBtn", "BetHalfBtn", "BetDoubleBtn", "BetMaxBtn" })
        {
            Transform o = panel.Find(old);
            if (o != null) Object.DestroyImmediate(o.gameObject);
        }

        // ---- koło szansy (lewa strona)
        Transform wheel = Child(panel, "Wheel");
        SetRect(wheel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-510, -10), new Vector2(460, 460));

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
        SetRect(pointer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(10, 230));
        pointer.localEulerAngles = Vector3.zero;
        Img(pointer, GoldColor, roundedSprite, true).raycastTarget = false;
        ui.wheelPointer = (RectTransform)pointer;

        Transform center = Child(wheel, "WheelCenter");
        SetRect(center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 300));
        Img(center, BgColor, circleSprite).raycastTarget = false;

        ui.chanceText = Text(center, "ChanceText", "46.00%", 50, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        Stretch(ui.chanceText.transform);

        // ---- proponowany przedmiot do wygrania (tylko tryb skinów), między kołem a sterowaniem
        Transform target = Child(panel, "TargetCard");
        SetRect(target, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-55, 10), new Vector2(300, 440));
        Img(target, Color.white, tileSprite).raycastTarget = false;
        ui.targetCard = target.gameObject;

        TextMeshProUGUI targetLabel = Text(target, "TargetLabel", "DO WYGRANIA", 22, TextAlignmentOptions.Center, MutedText, FontStyles.Bold);
        SetRect(targetLabel.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(280, 34));

        Transform tImg = Child(target, "TargetImage");
        SetRect(tImg, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(250, 170));
        ui.targetImage = Img(tImg, Color.white);
        ui.targetImage.preserveAspect = true;
        ui.targetImage.raycastTarget = false;

        Transform tBar = Child(target, "RarityBar");
        SetRect(tBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(-20, 6));
        ui.targetRarityBar = Img(tBar, Color.white);
        ui.targetRarityBar.raycastTarget = false;

        ui.targetNameText = Text(target, "TargetNameText", "", 22, TextAlignmentOptions.Top, TextColor);
        SetRect(ui.targetNameText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -234), new Vector2(280, 120));

        ui.targetPriceText = Text(target, "TargetPriceText", "", 30, TextAlignmentOptions.Center, new Color(0.56f, 0.82f, 0.40f, 1f), FontStyles.Bold);
        SetRect(ui.targetPriceText.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 76), new Vector2(280, 40));

        ui.targetPrevBtn = Btn(target, "PrevBtn", "<", ButtonColor, 30);
        SetRect(ui.targetPrevBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-72, 12), new Vector2(130, 56));
        ui.targetNextBtn = Btn(target, "NextBtn", ">", ButtonColor, 30);
        SetRect(ui.targetNextBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(72, 12), new Vector2(130, 56));

        // ---- sterowanie (prawa strona)
        float cx = 450;

        ui.creditModeBtn = Btn(panel, "CreditModeBtn", "KREDYTY", ButtonColor, 26);
        SetRect(ui.creditModeBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 125, 400), new Vector2(240, 66));
        ui.skinModeBtn = Btn(panel, "SkinModeBtn", "SKINY", ButtonColor, 26);
        SetRect(ui.skinModeBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 125, 400), new Vector2(240, 66));

        // grupa stawki w kredytach
        Transform creditGroup = Child(panel, "CreditBetGroup");
        SetRect(creditGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 250), new Vector2(700, 200));
        ui.creditBetGroup = creditGroup.gameObject;

        Label(creditGroup, "BetLabel", "STAWKA", new Vector2(0, 75));
        ui.betText = Text(creditGroup, "BetText", "$1.00", 56, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.betText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(640, 70));

        string[] betNames = { "BetMinBtn", "BetHalfBtn", "BetDoubleBtn", "BetMaxBtn" };
        string[] betLabels = { "MIN", "1/2", "x2", "MAX" };
        ui.betButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            Button b = Btn(creditGroup, betNames[i], betLabels[i], ButtonColor, 30);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240 + i * 160, -65), new Vector2(145, 76));
            ui.betButtons[i] = b;
        }

        // grupa wkładu ze skinów
        Transform skinGroup = Child(panel, "SkinBetGroup");
        SetRect(skinGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 250), new Vector2(700, 200));
        ui.skinBetGroup = skinGroup.gameObject;

        Label(skinGroup, "SkinBetLabel", "TWOJE SKINY", new Vector2(0, 75));
        ui.skinBetText = Text(skinGroup, "SkinBetText", "", 40, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.skinBetText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(680, 60));

        ui.pickSkinsBtn = Btn(skinGroup, "PickSkinsBtn", "WYBIERZ SKINY", ActiveColor, 28);
        SetRect(ui.pickSkinsBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -65), new Vector2(625, 76));

        Label(panel, "MultiplierLabel", "MNOŻNIK", new Vector2(cx, 105));
        ui.multiplierButtons = new Button[4];
        string[] multLabels = { "x1.5", "x2.0", "x5.0", "x10.0" };
        for (int i = 0; i < 4; i++)
        {
            Button b = Btn(panel, "MultBtn" + i, multLabels[i], ButtonColor, 30);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 240 + i * 160, 35), new Vector2(145, 76));
            ui.multiplierButtons[i] = b;
        }

        ui.upgraderInfoText = Text(panel, "UpgraderInfoText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.upgraderInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -65), new Vector2(720, 70));

        ui.spinBtn = Btn(panel, "SpinBtn", "KRĘĆ", GreenColor, 36);
        SetRect(ui.spinBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -185), new Vector2(480, 120));

        ui.upgraderResultText = Text(panel, "UpgraderResultText", "", 34, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.upgraderResultText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -300), new Vector2(720, 60));

    }

    // Coinflip: moneta po lewej (obracana w runtime), stawka / strona / rzut po prawej
    private static void BuildCoinflip(Transform minigamesPanel, UIManager ui)
    {
        Transform view = Child(minigamesPanel, "CoinflipView");
        Stretch(view);
        ui.coinflipView = view.gameObject;

        Transform coin = Child(view, "Coin");
        SetRect(coin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330, 60), new Vector2(380, 380));
        ui.coinRect = (RectTransform)coin;
        Transform rim = Child(coin, "Rim");
        Stretch(rim);
        Img(rim, new Color(0.08f, 0.09f, 0.11f, 1f), circleSprite).raycastTarget = false;
        Transform face = Child(coin, "Face");
        SetRect(face, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -24));
        ui.coinImage = Img(face, new Color(0.33f, 0.52f, 0.82f), circleSprite);
        ui.coinImage.raycastTarget = false;
        ui.coinLabel = Text(face, "Label", "CT", 130, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(ui.coinLabel.transform);

        Transform history = Child(view, "CoinHistory");
        SetRect(history, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-330, -260), new Vector2(700, 50));
        HorizontalLayoutGroup hl = Comp<HorizontalLayoutGroup>(history.gameObject);
        hl.spacing = 8;
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;
        ui.coinHistoryRow = (RectTransform)history;

        float cx = 450;
        Label(view, "BetLabel", "STAWKA", new Vector2(cx, 370));
        ui.coinflipBetText = Text(view, "BetText", "$1.00", 56, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.coinflipBetText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 312), new Vector2(640, 70));
        ui.coinflipBetButtons = BetButtons(view, cx, 222);

        Label(view, "SideLabel", "STRONA", new Vector2(cx, 128));
        ui.coinCTBtn = Btn(view, "CTBtn", "CT", ButtonColor, 34);
        SetRect(ui.coinCTBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 125, 60), new Vector2(240, 90));
        ui.coinTBtn = Btn(view, "TBtn", "T", ButtonColor, 34);
        SetRect(ui.coinTBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 125, 60), new Vector2(240, 90));

        ui.coinflipInfoText = Text(view, "InfoText", "", 26, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.coinflipInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -40), new Vector2(720, 50));

        ui.coinFlipBtn = Btn(view, "FlipBtn", "RZUĆ MONETĄ", GreenColor, 34);
        SetRect(ui.coinFlipBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -160), new Vector2(480, 120));

        ui.coinflipResultText = Text(view, "ResultText", "", 34, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.coinflipResultText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -280), new Vector2(720, 60));
        view.gameObject.SetActive(false);
    }

    // Crash: wykres z mnożnikiem po lewej, tryb (kredyty / skiny), auto-wypłata i START / WYPŁAĆ po prawej
    private static void BuildCrash(Transform minigamesPanel, UIManager ui)
    {
        Transform view = Child(minigamesPanel, "CrashView");
        Stretch(view);
        ui.crashView = view.gameObject;

        Transform card = Child(view, "GraphCard");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340, 70), new Vector2(860, 580));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;
        Transform graph = Child(card, "Graph");
        SetRect(graph, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40, -40));
        ui.crashGraph = Comp<RawImage>(graph.gameObject);
        ui.crashGraph.raycastTarget = false;
        ui.crashMultiplierText = Text(card, "MultiplierText", "x1.00", 96, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(ui.crashMultiplierText.transform);

        ui.crashHistoryText = Text(view, "HistoryText", "", 24, TextAlignmentOptions.Left, MutedText, FontStyles.Bold);
        SetRect(ui.crashHistoryText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340, -255), new Vector2(860, 40));
        ui.crashHistoryText.textWrappingMode = TextWrappingModes.NoWrap;

        float cx = 450; // prawa kolumna jak w Coinflipie — przyciski stawki i auto-wypłaty mieszczą się w panelu
        ui.crashCreditModeBtn = Btn(view, "CreditModeBtn", "KREDYTY", ButtonColor, 26);
        SetRect(ui.crashCreditModeBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 125, 400), new Vector2(240, 66));
        ui.crashSkinModeBtn = Btn(view, "SkinModeBtn", "SKINY", ButtonColor, 26);
        SetRect(ui.crashSkinModeBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx + 125, 400), new Vector2(240, 66));

        Transform creditGroup = Child(view, "CreditBetGroup");
        SetRect(creditGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 255), new Vector2(700, 200));
        ui.crashCreditGroup = creditGroup.gameObject;
        Label(creditGroup, "BetLabel", "STAWKA", new Vector2(0, 75));
        ui.crashBetText = Text(creditGroup, "BetText", "$1.00", 56, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.crashBetText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(640, 70));
        ui.crashBetButtons = BetButtons(creditGroup, 0, -65);

        Transform skinGroup = Child(view, "SkinBetGroup");
        SetRect(skinGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, 255), new Vector2(700, 200));
        ui.crashSkinGroup = skinGroup.gameObject;
        Label(skinGroup, "SkinBetLabel", "TWOJE SKINY", new Vector2(0, 75));
        ui.crashSkinBetText = Text(skinGroup, "SkinBetText", "", 40, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.crashSkinBetText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(680, 60));
        ui.crashPickSkinsBtn = Btn(skinGroup, "PickSkinsBtn", "WYBIERZ SKINY", ActiveColor, 28);
        SetRect(ui.crashPickSkinsBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -65), new Vector2(625, 76));

        Label(view, "AutoLabel", "AUTOMATYCZNA WYPŁATA", new Vector2(cx, 125));
        ui.crashAutoButtons = new Button[5];
        for (int i = 0; i < 5; i++)
        {
            Button b = Btn(view, "Auto" + i + "Btn", "", ButtonColor, 26);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 250 + i * 125, 58), new Vector2(115, 72));
            ui.crashAutoButtons[i] = b;
        }

        ui.crashInfoText = Text(view, "InfoText", "", 24, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.crashInfoText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -40), new Vector2(720, 60));

        ui.crashActionBtn = Btn(view, "ActionBtn", "START", GreenColor, 34);
        SetRect(ui.crashActionBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -160), new Vector2(480, 120));

        ui.crashResultText = Text(view, "ResultText", "", 28, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.crashResultText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, -285), new Vector2(720, 80));
        view.gameObject.SetActive(false);
    }

    // Bitwa 1v1: u góry wybrane skrzynki, w środku dwa paski ruletki (gracz / bot) z łupem pod spodem, na dole WALCZ
    private static void BuildBattle(Transform minigamesPanel, UIManager ui)
    {
        Transform view = Child(minigamesPanel, "BattleView");
        Stretch(view);
        ui.battleView = view.gameObject;
        Vector2 c = new Vector2(0.5f, 0.5f);

        ui.battleRoundsLabel = Text(view, "RoundsLabel", "", 26, TextAlignmentOptions.Left, TextColor, FontStyles.Bold);
        SetRect(ui.battleRoundsLabel.transform, c, c, c, new Vector2(-170, 415), new Vector2(1250, 44));
        Transform row = Child(view, "RoundsRow");
        SetRect(row, c, c, c, new Vector2(-170, 335), new Vector2(1250, 96));
        HorizontalLayoutGroup hl = Comp<HorizontalLayoutGroup>(row.gameObject);
        hl.spacing = 10;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        ui.battleRoundsRow = (RectTransform)row;
        Img(row, new Color(0, 0, 0, 0.18f), roundedSprite, true).raycastTarget = false;
        hl.padding = new RectOffset(8, 8, 3, 3);

        ui.battleAddBtn = Btn(view, "AddBtn", "DODAJ SKRZYNKI", ActiveColor, 26);
        SetRect(ui.battleAddBtn.transform, c, c, c, new Vector2(630, 375), new Vector2(330, 70));
        ui.battleClearBtn = Btn(view, "ClearBtn", "WYCZYŚĆ", ButtonColor, 26);
        SetRect(ui.battleClearBtn.transform, c, c, c, new Vector2(630, 295), new Vector2(330, 70));

        BattleSide(view, "Player", 175, out ui.battlePlayerText, out ui.battlePlayerLane, out ui.battlePlayerLoot);
        BattleSide(view, "Bot", -115, out ui.battleBotText, out ui.battleBotLane, out ui.battleBotLoot);

        ui.battleRoundText = Text(view, "RoundText", "VS", 32, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.battleRoundText.transform, c, c, c, new Vector2(-630, 30), new Vector2(360, 90));

        ui.battleResultText = Text(view, "ResultText", "", 28, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.battleResultText.transform, c, c, c, new Vector2(0, -305), new Vector2(1500, 50));

        ui.battleStartBtn = Btn(view, "StartBtn", "WALCZ", GreenColor, 34);
        SetRect(ui.battleStartBtn.transform, c, c, c, new Vector2(0, -400), new Vector2(480, 110));
        view.gameObject.SetActive(false);
    }

    // Jedna strona bitwy: karta z nazwą i sumą po lewej, pasek ruletki i rząd łupu po prawej
    private static void BattleSide(Transform view, string who, float y, out TMP_Text label, out RectTransform lane, out RectTransform loot)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        Transform card = Child(view, who + "Card");
        SetRect(card, c, c, c, new Vector2(-630, y - 20), new Vector2(360, 200));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;
        TextMeshProUGUI t = Text(card, "Text", "", 34, TextAlignmentOptions.Center, TextColor);
        Stretch(t.transform);
        label = t;

        Transform laneT = Child(view, who + "Lane");
        SetRect(laneT, c, c, c, new Vector2(190, y), new Vector2(1240, 160));
        lane = (RectTransform)laneT;

        Transform lootT = Child(view, who + "Loot");
        SetRect(lootT, c, c, c, new Vector2(190, y - 118), new Vector2(1240, 66));
        HorizontalLayoutGroup hl = Comp<HorizontalLayoutGroup>(lootT.gameObject);
        hl.spacing = 6;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        loot = (RectTransform)lootT;
    }

    // Jackpot: pokoje u góry, pula i odliczanie, pasek losowania, lista uczestników po lewej, wkład gracza po prawej
    private static void BuildJackpot(Transform minigamesPanel, UIManager ui)
    {
        Transform view = Child(minigamesPanel, "JackpotView");
        Stretch(view);
        ui.jackpotView = view.gameObject;
        Vector2 c = new Vector2(0.5f, 0.5f);

        ui.jackpotRoomButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            Button b = Btn(view, "Room" + i + "Btn", "", ButtonColor, 24);
            SetRect(b.transform, c, c, c, new Vector2(-495 + i * 330, 405), new Vector2(310, 80));
            ui.jackpotRoomButtons[i] = b;
        }

        ui.jackpotPotText = Text(view, "PotText", "PULA $0.00", 48, TextAlignmentOptions.Left, TextColor, FontStyles.Bold);
        SetRect(ui.jackpotPotText.transform, c, c, c, new Vector2(-380, 310), new Vector2(800, 70));
        ui.jackpotTimerText = Text(view, "TimerText", "", 48, TextAlignmentOptions.Right, GoldColor, FontStyles.Bold);
        SetRect(ui.jackpotTimerText.transform, c, c, c, new Vector2(380, 310), new Vector2(800, 70));

        Transform lane = Child(view, "Lane");
        SetRect(lane, c, c, c, new Vector2(0, 180), new Vector2(1580, 180));
        ui.jackpotLane = (RectTransform)lane;
        ui.jackpotLaneHint = Text(view, "LaneHint", "Losowanie zwycięzcy po odliczaniu — wrzuć skiny, żeby rozpocząć rundę",
            26, TextAlignmentOptions.Center, MutedText, FontStyles.Italic);
        SetRect(ui.jackpotLaneHint.transform, c, c, c, new Vector2(0, 180), new Vector2(1580, 180));

        Transform list = Child(view, "PlayersList");
        SetRect(list, c, c, c, new Vector2(-330, -205), new Vector2(920, 510));
        VerticalLayoutGroup vl = Comp<VerticalLayoutGroup>(list.gameObject);
        vl.spacing = 8;
        vl.childAlignment = TextAnchor.UpperCenter;
        vl.childControlWidth = true;
        vl.childControlHeight = true;
        vl.childForceExpandWidth = true;
        vl.childForceExpandHeight = false;
        ui.jackpotPlayersList = (RectTransform)list;

        float cx = 520;
        ui.jackpotMyText = Text(view, "MyText", "", 30, TextAlignmentOptions.Center, TextColor);
        SetRect(ui.jackpotMyText.transform, c, c, c, new Vector2(cx, 25), new Vector2(560, 100));
        ui.jackpotDepositBtn = Btn(view, "DepositBtn", "WRZUĆ SKINY", GreenColor, 34);
        SetRect(ui.jackpotDepositBtn.transform, c, c, c, new Vector2(cx, -95), new Vector2(480, 110));
        ui.jackpotResultText = Text(view, "ResultText", "", 30, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.jackpotResultText.transform, c, c, c, new Vector2(cx, -225), new Vector2(580, 110));
        ui.jackpotInfoText = Text(view, "InfoText", "", 20, TextAlignmentOptions.Center, MutedText);
        SetRect(ui.jackpotInfoText.transform, c, c, c, new Vector2(cx, -375), new Vector2(580, 90));
        view.gameObject.SetActive(false);
    }

    // Okienko wyboru skrzynek do bitwy (klik = dodaj rundę)
    private static void BuildBattlePickerPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "BattlePickerPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0.7f)).raycastTarget = true;
        popup.SetAsLastSibling();
        ui.battlePickerPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -40), new Vector2(1560, 940));
        Img(card, SurfaceColor, roundedSprite, true);

        TextMeshProUGUI title = Text(card, "TitleText", "WYBIERZ SKRZYNKI DO BITWY", 32, TextAlignmentOptions.Left, GoldColor, FontStyles.Bold);
        SetRect(title.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -22), new Vector2(760, 50));

        ui.battlePickerInfoText = Text(card, "InfoText", "", 26, TextAlignmentOptions.Right, TextColor, FontStyles.Bold);
        SetRect(ui.battlePickerInfoText.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(720, 44));

        Transform scroll = Child(card, "Scroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(30, 140);
        scrollRt.offsetMax = new Vector2(-30, -90);
        ui.battlePickerGrid = ScrollGrid(scroll, new Vector2(236, 270), new Vector2(18, 20));

        ui.battlePickerClearBtn = Btn(card, "ClearBtn", "WYCZYŚĆ", ButtonColor, 26);
        SetRect(ui.battlePickerClearBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 26), new Vector2(360, 92));

        ui.battlePickerDoneBtn = Btn(card, "DoneBtn", "GOTOWE", GreenColor, 26);
        SetRect(ui.battlePickerDoneBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 26), new Vector2(360, 92));

        popup.gameObject.SetActive(false);
    }

    // Rząd MIN / 1/2 / x2 / MAX
    private static Button[] BetButtons(Transform parent, float cx, float y)
    {
        string[] labels = { "MIN", "1/2", "x2", "MAX" };
        Button[] buttons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            buttons[i] = Btn(parent, "Bet" + i + "Btn", labels[i], ButtonColor, 30);
            SetRect(buttons[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx - 240 + i * 160, y), new Vector2(145, 76));
        }
        return buttons;
    }

    // Okienko wyboru skinów do Upgradera: siatka kafelków ekwipunku (klik = zaznacz), licznik i wartość wkładu
    private static void BuildSkinPickerPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "SkinPickerPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0.7f)).raycastTarget = true;
        popup.SetAsLastSibling();
        ui.skinPickerPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -40), new Vector2(1560, 940));
        Img(card, SurfaceColor, roundedSprite, true);

        TextMeshProUGUI title = Text(card, "TitleText", "WYBIERZ SKINY NA WKŁAD", 32, TextAlignmentOptions.Left, GoldColor, FontStyles.Bold);
        SetRect(title.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -22), new Vector2(760, 50));

        ui.skinPickerInfoText = Text(card, "InfoText", "", 26, TextAlignmentOptions.Right, TextColor, FontStyles.Bold);
        SetRect(ui.skinPickerInfoText.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(720, 44));

        Transform scroll = Child(card, "Scroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(30, 140);
        scrollRt.offsetMax = new Vector2(-30, -90);
        ui.skinPickerGrid = ScrollGrid(scroll, new Vector2(236, 250), new Vector2(18, 20));

        ui.skinPickerClearBtn = Btn(card, "ClearBtn", "WYCZYŚĆ", ButtonColor, 26);
        SetRect(ui.skinPickerClearBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 26), new Vector2(360, 92));

        ui.skinPickerDoneBtn = Btn(card, "DoneBtn", "GOTOWE", GreenColor, 26);
        SetRect(ui.skinPickerDoneBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 26), new Vector2(360, 92));

        popup.gameObject.SetActive(false);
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

    private static void BuildAchievements(Transform panel, UIManager ui)
    {
        ui.achievementsSummaryText = Text(panel, "AchievementsSummaryText", "", 28, TextAlignmentOptions.Left, TextColor, FontStyles.Bold);
        SetRect(ui.achievementsSummaryText.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -24), new Vector2(1200, 50));

        Transform scroll = Child(panel, "AchievementsScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(40, 30);
        scrollRt.offsetMax = new Vector2(-40, -90);
        ui.achievementsGrid = ScrollGrid(scroll, new Vector2(760, 140), new Vector2(20, 14));
    }

    private static void BuildSettings(Transform panel, UIManager ui)
    {
        Transform card = Child(panel, "PricesCard");
        SetRect(card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(900, 200));
        Img(card, SurfaceColor, roundedSprite, true).raycastTarget = false;

        ui.settingsPricesText = Text(card, "PricesText", "", 28, TextAlignmentOptions.TopLeft, TextColor);
        SetRect(ui.settingsPricesText.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-60, -50));

        // Dźwięk: głośność - / +, wyciszenie
        Transform sound = Child(panel, "SoundCard");
        SetRect(sound, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -250), new Vector2(900, 200));
        Img(sound, SurfaceColor, roundedSprite, true).raycastTarget = false;
        ui.soundText = Text(sound, "SoundText", "", 28, TextAlignmentOptions.TopLeft, TextColor);
        SetRect(ui.soundText.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(360, -50));
        ui.volumeDownBtn = Btn(sound, "VolumeDownBtn", "-", ButtonColor, 40);
        SetRect(ui.volumeDownBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-400, 0), new Vector2(90, 90));
        ui.volumeUpBtn = Btn(sound, "VolumeUpBtn", "+", ButtonColor, 40);
        SetRect(ui.volumeUpBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-300, 0), new Vector2(90, 90));
        ui.soundToggleBtn = Btn(sound, "SoundToggleBtn", "WYCISZ", ActiveColor, 24);
        SetRect(ui.soundToggleBtn.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(250, 90));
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

        Transform imageBg = Child(card, "RewardImageBg");
        SetRect(imageBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 130), new Vector2(620, 330));
        Img(imageBg, Color.white, tileSprite).raycastTarget = false;
        imageBg.SetSiblingIndex(0);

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

    // Okienko "KUP WIELE": ilość (MIN, +1, +5, +10, +50, +100, MAX), suma, komunikat o braku środków
    private static void BuildBuyManyPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "BuyManyPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0.6f)).raycastTarget = true; // przyciemnienie, blokuje kliknięcia pod spodem
        popup.SetAsLastSibling();
        ui.buyManyPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -40), new Vector2(820, 520));
        Img(card, SurfaceColor, roundedSprite, true);

        ui.buyManyTitleText = Text(card, "TitleText", "KUP WIELE", 30, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.buyManyTitleText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(760, 50));

        ui.buyManyQtyText = Text(card, "QtyText", "× 1", 72, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.buyManyQtyText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(760, 90));

        string[] names = { "QtyMinBtn", "QtyPlus1Btn", "QtyPlus5Btn", "QtyPlus10Btn", "QtyPlus50Btn", "QtyPlus100Btn", "QtyMaxBtn" };
        string[] labels = { "MIN", "+1", "+5", "+10", "+50", "+100", "MAX" };
        ui.buyManyQtyButtons = new Button[names.Length];
        const float w = 100, gap = 10;
        float startX = -(names.Length * w + (names.Length - 1) * gap) / 2f + w / 2f;
        for (int i = 0; i < names.Length; i++)
        {
            Button b = Btn(card, names[i], labels[i], ButtonColor, 26);
            SetRect(b.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(startX + i * (w + gap), 20), new Vector2(w, 76));
            ui.buyManyQtyButtons[i] = b;
        }

        ui.buyManyTotalText = Text(card, "TotalText", "", 26, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.buyManyTotalText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -75), new Vector2(760, 80));

        ui.buyManyCancelBtn = Btn(card, "CancelBtn", "ANULUJ", ButtonColor, 26);
        SetRect(ui.buyManyCancelBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 30), new Vector2(340, 96));

        ui.buyManyConfirmBtn = Btn(card, "ConfirmBtn", "KUP", GreenColor, 26);
        SetRect(ui.buyManyConfirmBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 30), new Vector2(340, 96));

        popup.gameObject.SetActive(false);
    }

    // Ruletka otwierania skrzynki: przyciemniony ekran, okno z paskiem kafelków (maska) i złoty znacznik na środku
    private static void BuildRoulette(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "RoulettePopup");
        Stretch(popup);
        Image overlay = Img(popup, new Color(0, 0, 0, 0.75f));
        overlay.raycastTarget = true;
        Button skip = Comp<Button>(popup.gameObject); // dotknięcie gdziekolwiek pomija animację
        skip.transition = Selectable.Transition.None;
        skip.targetGraphic = overlay;
        ui.rouletteSkipBtn = skip;
        popup.SetAsLastSibling();
        ui.roulettePopup = popup.gameObject;

        ui.rouletteTitleText = Text(popup, "TitleText", "", 36, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.rouletteTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, 210), new Vector2(1400, 60));

        // Stary pojedynczy pasek zastąpiony kontenerem na 1-5 pasków budowanych w runtime
        Transform oldFrame = popup.Find("Frame");
        if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);

        SetRect(ui.rouletteTitleText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, 455), new Vector2(1400, 60));

        Transform lanes = Child(popup, "Lanes");
        SetRect(lanes, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -5), new Vector2(1560, 820));
        ui.rouletteLanesRoot = (RectTransform)lanes;

        TextMeshProUGUI hint = Text(popup, "HintText", "Dotknij, aby pominąć", 22, TextAlignmentOptions.Center, MutedText, FontStyles.Italic);
        SetRect(hint.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -475), new Vector2(800, 40));

        popup.gameObject.SetActive(false);
    }

    // Podsumowanie otwarcia wielu skrzynek: do 5 kart dropów (każda z przyciskiem sprzedaży) + SPRZEDAJ WSZYSTKIE / ZACHOWAJ
    private static void BuildMultiRewardPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "MultiRewardPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0.7f)).raycastTarget = true;
        popup.SetAsLastSibling();
        ui.multiRewardPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -20), new Vector2(1500, 760));
        Img(card, SurfaceColor, roundedSprite, true);

        ui.multiRewardTitleText = Text(card, "TitleText", "", 34, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.multiRewardTitleText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(1400, 54));

        // Do 5 kart w jednym rzędzie (łup z bitwy ma własne okienko z przewijaną siatką)
        Transform scrollVersion = card.Find("ItemsScroll");
        if (scrollVersion != null) Object.DestroyImmediate(scrollVersion.gameObject);
        Transform row = Child(card, "Items");
        SetRect(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 480));
        HorizontalLayoutGroup hl = Comp<HorizontalLayoutGroup>(row.gameObject);
        hl.spacing = 20;
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;
        ui.multiRewardRow = (RectTransform)row;

        ui.multiRewardTotalText = Text(card, "TotalText", "", 26, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.multiRewardTotalText.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(1400, 40));

        ui.multiSellAllBtn = Btn(card, "SellAllBtn", "SPRZEDAJ WSZYSTKIE", DangerColor, 26);
        SetRect(ui.multiSellAllBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 30), new Vector2(380, 96));

        ui.multiKeepBtn = Btn(card, "KeepBtn", "ZACHOWAJ", GreenColor, 26);
        SetRect(ui.multiKeepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 30), new Vector2(380, 96));

        popup.gameObject.SetActive(false);
    }

    private static void BuildBattleLootPopup(Transform canvas, UIManager ui)
    {
        Transform popup = Child(canvas, "BattleLootPopup");
        Stretch(popup);
        Img(popup, new Color(0, 0, 0, 0.7f)).raycastTarget = true;
        popup.SetAsLastSibling();
        ui.battleLootPopup = popup.gameObject;

        Transform card = Child(popup, "Card");
        SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140, -20), new Vector2(1500, 900));
        Img(card, SurfaceColor, roundedSprite, true);

        ui.battleLootTitleText = Text(card, "TitleText", "", 34, TextAlignmentOptions.Center, GoldColor, FontStyles.Bold);
        SetRect(ui.battleLootTitleText.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(1400, 54));

        // Karty w siatce po 5 w rzędzie, przewijane pionowo (łup z bitwy to do 20 przedmiotów)
        Transform scroll = Child(card, "ItemsScroll");
        SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform scrollRt = (RectTransform)scroll;
        scrollRt.offsetMin = new Vector2(30, 190);
        scrollRt.offsetMax = new Vector2(-30, -90);
        RectTransform grid = ScrollGrid(scroll, new Vector2(260, 360), new Vector2(20, 20));
        GridLayoutGroup gl = grid.GetComponent<GridLayoutGroup>();
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 5;
        gl.childAlignment = TextAnchor.UpperCenter;
        ui.battleLootGrid = grid;

        ui.battleLootTotalText = Text(card, "TotalText", "", 26, TextAlignmentOptions.Center, TextColor, FontStyles.Bold);
        SetRect(ui.battleLootTotalText.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(1400, 40));

        ui.battleLootSellAllBtn = Btn(card, "SellAllBtn", "SPRZEDAJ WSZYSTKIE", DangerColor, 26);
        SetRect(ui.battleLootSellAllBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 30), new Vector2(380, 96));

        ui.battleLootKeepBtn = Btn(card, "KeepBtn", "ZACHOWAJ", GreenColor, 26);
        SetRect(ui.battleLootKeepBtn.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 30), new Vector2(380, 96));

        popup.gameObject.SetActive(false);
    }

    private static void BuildToast(Transform canvas, UIManager ui)
    {
        // Powiadomienia w prawym górnym rogu, na wysokości górnego paska (obok przełączników) — nie zasłaniają
        // napisów w panelach. Dziecko Canvasu (nie paska), żeby było widać je także nad okienkami.
        Transform oldToast = canvas.Find("ToastText");
        if (oldToast != null) Object.DestroyImmediate(oldToast.gameObject);

        Transform box = Child(canvas, "ToastBox");
        SetRect(box, Vector2.one, Vector2.one, new Vector2(1, 0.5f), new Vector2(-12, -55), new Vector2(338, 96)); // przełącznik kategorii kończy się 360 px od prawej
        Img(box, new Color(0.07f, 0.08f, 0.10f, 0.94f), roundedSprite, true).raycastTarget = false;
        ui.toastGroup = Comp<CanvasGroup>(box.gameObject);
        ui.toastGroup.blocksRaycasts = false;
        ui.toastGroup.interactable = false;

        ui.toastText = Text(box, "ToastText", "", 24, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        SetRect(ui.toastText.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -12));
        ui.toastText.enableAutoSizing = true;
        ui.toastText.fontSizeMin = 14;
        ui.toastText.fontSizeMax = 24;
        ui.toastText.textWrappingMode = TextWrappingModes.Normal;
        ui.toastText.raycastTarget = false;
        box.SetAsLastSibling();
        box.gameObject.SetActive(false);
    }

    // =====================================================================================
    // Pomocnicze

    // Zakładki pokazują się pojedynczo na jednolitym tle — bez rozmytego zrzutu ekranu
    private static Transform Panel(Transform content, string name)
    {
        Transform panel = Child(content, name);
        Stretch(panel);
        Img(panel, new Color(0, 0, 0, 0)); // przezroczysty — widać gradient tła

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

    // Biała pięcioramienna gwiazda (wygładzona supersamplingiem 4x4) — kolorowana w runtime
    private static Sprite GenerateStar(string fileName, int size)
    {
        string path = GeneratedFolder + "/" + fileName;
        if (!System.IO.File.Exists(path))
        {
            Vector2[] poly = new Vector2[10];
            float outer = size * 0.47f, inner = outer * 0.40f;
            Vector2 c = new Vector2(size / 2f, size / 2f - size * 0.02f);
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI / 2f + i * Mathf.PI / 5f; // pierwszy wierzchołek u góry
                float r = i % 2 == 0 ? outer : inner;
                poly[i] = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            const int ss = 4;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (InsidePolygon(poly, new Vector2(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss))) hits++;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(hits * 255 / (ss * ss)));
                }
            }
            tex.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static bool InsidePolygon(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    // Pionowy gradient (góra -> dół) jako Sprite — tło ekranu i kafelków przedmiotów
    private static Sprite GenerateGradient(string fileName, Color top, Color bottom)
    {
        const int w = 8, h = 256;
        string path = GeneratedFolder + "/" + fileName;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            Color c = Color.Lerp(bottom, top, y / (h - 1f));
            for (int x = 0; x < w; x++) pixels[y * w + x] = c;
        }
        tex.SetPixels32(pixels);
        byte[] png = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        if (!System.IO.File.Exists(path) || !System.IO.File.ReadAllBytes(path).SequenceEqual(png))
        {
            System.IO.File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Czcionka UI: Barlow Semi Condensed (licencja OFL, Assets/UI/Fonts/OFL.txt) — wąska, kanciasta.
    // Tworzy dynamiczne fonty TMP z plików .ttf (Medium = zwykły, Bold = pogrubiony przez fontWeightTable),
    // z LiberationSans jako fallbackiem dla brakujących znaków.
    private static TMP_FontAsset EnsureUiFont()
    {
        TMP_FontAsset regular = LoadOrCreateFontAsset("BarlowSemiCondensed-Medium");
        TMP_FontAsset bold = LoadOrCreateFontAsset("BarlowSemiCondensed-Bold");
        if (regular == null) return TMP_Settings.defaultFontAsset;

        TMP_FontWeightPair[] weights = regular.fontWeightTable;
        if (bold != null && weights != null && weights.Length > 7 && weights[7].regularTypeface != bold)
        {
            weights[7].regularTypeface = bold; // FontStyles.Bold = waga 700
            EditorUtility.SetDirty(regular);
        }

        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        foreach (TMP_FontAsset fa in new[] { regular, bold })
        {
            if (fa == null || fallback == null || fa == fallback) continue;
            if (fa.fallbackFontAssetTable == null) fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!fa.fallbackFontAssetTable.Contains(fallback))
            {
                fa.fallbackFontAssetTable.Add(fallback);
                EditorUtility.SetDirty(fa);
            }
        }

        AssetDatabase.SaveAssets();
        return regular;
    }

    private static TMP_FontAsset LoadOrCreateFontAsset(string fileName)
    {
        string assetPath = $"{FontFolder}/{fileName} SDF.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{fileName}.ttf");
        if (source == null)
        {
            Debug.LogWarning($"[SceneSetup] Brak czcionki {FontFolder}/{fileName}.ttf — zostaje domyślna.");
            return null;
        }

        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = fileName + " SDF";
        AssetDatabase.CreateAsset(fa, assetPath);
        fa.material.name = fileName + " SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.atlasTextures[0].name = fileName + " SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);

        // Od razu wypełniamy atlas znakami używanymi w grze (reszta doda się dynamicznie)
        fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
                            "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ™★→–—…", out _);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    // Nazwa zakładki jest teraz na górnym pasku (UIManager.tabTitleText) — usuwamy stary nagłówek z panelu
    private static void Header(Transform panel, string title)
    {
        Transform old = panel.Find("HeaderText");
        if (old != null) Object.DestroyImmediate(old.gameObject);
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
        tmp.font = uiFont != null ? uiFont : TMP_Settings.defaultFontAsset;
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

    // Zakotwiczenie + marginesy (offsetMin = lewy dolny, offsetMax = prawy górny)
    private static void Offsets(Transform t, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        rt.localScale = Vector3.one;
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
