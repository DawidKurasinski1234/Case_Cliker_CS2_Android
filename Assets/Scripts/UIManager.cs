using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Łączy UI sceny z logiką gry. Referencje ustawia narzędzie Tools > Case Clicker > Setup Scene
// (Assets/Editor/SceneSetup.cs). Przyciski są podpinane w kodzie (Awake), nie w Inspektorze.
public partial class UIManager : MonoBehaviour
{
    [Header("Managery")]
    public EconomyManager economy;
    public CaseOpener caseOpener;
    public InventoryAndSaveManager inventory;
    public DatabaseManager database;
    public SteamMarketManager market;
    public UpgraderManager upgrader;
    public RankManager rank;
    public TradeUpManager tradeUp;
    public AchievementManager achievements;

    // Indeksy zakładek (kolejność w panels / tabButtons)
    public const int TabClicker = 0, TabUpgrades = 1, TabCases = 2, TabInventory = 3, TabMinigames = 4, TabShop = 5, TabAchievements = 6, TabSettings = 7;

    [Header("Zakładki (kolejność: Zarabiaj, Ulepszenia, Skrzynki, Ekwipunek, Minigry, Sklep)")]
    public GameObject[] panels;
    public Button[] tabButtons;
    public Color tabNormalColor = new Color(0.145f, 0.176f, 0.22f, 1f);
    public Color tabActiveColor = new Color(0.23f, 0.27f, 0.34f, 1f);
    public Color labelNormalColor = new Color(0.93f, 0.94f, 0.96f, 1f);
    public Color labelActiveColor = new Color(0.89f, 0.68f, 0.22f, 1f); // złoty akcent

    [Header("Górny HUD")]
    public TMP_Text creditsText;
    public TMP_Text comboText;
    [Tooltip("Nazwa otwartej zakładki na środku górnego paska (zamiast nagłówka w panelu)")]
    public TMP_Text tabTitleText;
    [Tooltip("Przełącznik minigier na górnym pasku (widoczny tylko w zakładce Minigry)")]
    public GameObject minigameSwitcher;
    public Button[] minigameButtons;   // UPGRADER, COINFLIP, CRASH, JACKPOT
    public GameObject upgraderView;
    public GameObject minigameSoonView;
    public TMP_Text minigameSoonText;
    public TMP_Text toastText;
    public CanvasGroup toastGroup;      // ramka powiadomienia (prawy górny róg, na wysokości paska)
    public TMP_Text downloadStatusText; // postęp jednorazowego pobierania grafik

    [Header("Ranga (pasek boczny)")]
    public TMP_Text rankNameText;
    public Slider xpSlider;
    public TMP_Text xpText;

    [Header("Panel: Zarabiaj")]
    public Button clickAreaBtn;
    public TMP_Text clickInfoText;
    public Slider feverSlider;
    public TMP_Text feverLabel;
    public Image feverFill;

    [Header("Panel: Ulepszenia")]
    public Button upgradeClickBtn;
    public Button buyBotBtn;
    public TMP_Text clickUpgradeLevelText;
    public TMP_Text clickUpgradeInfoText;
    public TMP_Text botUpgradeLevelText;
    public TMP_Text botUpgradeInfoText;
    public Button luckUpgradeBtn;
    public TMP_Text luckUpgradeLevelText;
    public TMP_Text luckUpgradeInfoText;
    public TMP_Text clickUpgradeRankText; // limit poziomu na randze / "ranga za niska"
    public TMP_Text botUpgradeRankText;
    public TMP_Text luckUpgradeRankText;
    public Button offlineUpgradeBtn;
    public TMP_Text offlineUpgradeLevelText;
    public TMP_Text offlineUpgradeInfoText;
    public TMP_Text offlineUpgradeRankText;

    [Header("Panel: Skrzynki (siatka po lewej, szczegóły po prawej)")]
    public RectTransform caseGrid;
    public TMP_Text caseTitleText;
    public TMP_Text casePriceText; // informacje: posiadane, cena skrzynki, klucz
    public TMP_Text caseLockText;
    public Image caseImage;
    public Button openCaseBtn;
    public Button buyCaseBtn;   // przy zablokowanej skrzynce: ODBLOKUJ za kredyty
    public Button sellCaseBtn;
    public Button buyManyBtn;
    public Button openManyBtn;
    public int maxOpenAtOnce = 5;

    [Header("Podsumowanie otwarcia wielu skrzynek")]
    public GameObject multiRewardPopup;
    public TMP_Text multiRewardTitleText;
    public RectTransform multiRewardRow;  // karty dropów (budowane w runtime)
    public TMP_Text multiRewardTotalText;
    public Button multiSellAllBtn;
    public Button multiKeepBtn;
    [Header("Łup z bitwy (pionowo przewijana siatka kart)")]
    public GameObject battleLootPopup;
    public TMP_Text battleLootTitleText;
    public RectTransform battleLootGrid;
    public TMP_Text battleLootTotalText;
    public Button battleLootSellAllBtn;
    public Button battleLootKeepBtn;

    [Header("Ruletka otwierania skrzynki (jak w CS2)")]
    public GameObject roulettePopup;
    public RectTransform rouletteLanesRoot; // paski ruletki (1 albo do 5 naraz) budowane w runtime
    public Sprite rareStarSprite;           // gwiazda na kafelku rzadkiego przedmiotu w ruletce
    public Sprite shadeSprite;              // biały gradient — kafelki w pełnym kolorze rzadkości
    public TMP_Text rouletteTitleText;
    public Button rouletteSkipBtn;        // cały ekran — dotknięcie pomija animację
    public float rouletteDuration = 6f;

    [Header("Okienko: kup wiele skrzynek")]
    public GameObject buyManyPopup;
    public TMP_Text buyManyTitleText;
    public TMP_Text buyManyQtyText;
    public TMP_Text buyManyTotalText;
    public Button[] buyManyQtyButtons; // MIN, +1, +5, +10, +50, +100, MAX
    public Button buyManyConfirmBtn;
    public Button buyManyCancelBtn;
    [Header("Skrzynki: kategorie i sklep kluczy")]
    public GameObject caseCategorySwitcher; // na górnym pasku, widoczny tylko w zakładce Skrzynki
    public Button[] caseCategoryButtons;  // SKRZYNKI, KOLEKCJE, KAPSUŁKI, PRZYPINKI, PAMIĄTKI, KLUCZE
    public GameObject[] caseBrowseObjects; // siatka i karta podglądu — chowane w widoku KLUCZE
    public GameObject keysView;
    public TMP_Text keysCountText;
    public TMP_Text keysInfoText;
    public Button[] keyBuyButtons;        // +1, +5, +10, MAX

    [Header("Okienko dropu")]
    public GameObject rewardPopup;
    public TMP_Text rewardTitleText;
    public Image rewardImage;
    public Image rewardRarityBar;
    public Outline rewardOutline;
    public TMP_Text rewardNameText;
    public TMP_Text rewardDetailsText;
    public TMP_Text rewardPriceText;
    public Button rewardSellBtn;
    public Button rewardKeepBtn;

    [Header("Panel: Ekwipunek")]
    public RectTransform inventoryGrid;
    public TMP_Text inventorySummaryText;

    [Header("Panel: Osiągnięcia")]
    public RectTransform achievementsGrid;   // karty budowane w runtime
    public TMP_Text achievementsSummaryText;

    [Header("Panel: Ustawienia")]
    public TMP_Text settingsPricesText;
    public Button sellAllBtn;
    public RectTransform inventoryScroll; // zmniejszany w trybie kontraktu (miejsce na pasek kontraktu)
    public Button inventorySortBtn;       // od najdroższych / od najnowszych (zapamiętywane w PlayerPrefs)
    public Button selectModeBtn;          // zaznaczanie wielu przedmiotów (SPRZEDAJ WYBRANE od 2 sztuk)

    [Header("Kontrakty (w panelu Ekwipunek)")]
    public Button contractBtn;            // włącza / wyłącza tryb kontraktu
    public GameObject contractBar;
    public RectTransform contractSlots;   // sloty wkładu (budowane w runtime)
    public TMP_Text contractInfoText;
    public Button signContractBtn;

    [Header("Kolekcje (w panelu Ekwipunek)")]
    public Button collectionsBtn;           // włącza / wyłącza widok kolekcji
    public GameObject collectionsView;
    public RectTransform collectionList;    // lista kolekcji (wiersze budowane w runtime)
    public RectTransform collectionGrid;    // przedmioty wybranej kolekcji
    public TMP_Text collectionTitleText;
    public TMP_Text collectionProgressText;
    public Button claimCollectionBtn;
    public Sprite cardSprite; // zaokrąglone tło (przyciski na kafelkach)
    public Sprite tileSprite; // gradient kafelka przedmiotu / skrzynki
    public TMP_FontAsset uiFont; // czcionka dla elementów tworzonych w runtime

    [Header("Panel: Minigry (Upgrader)")]
    public Button[] betButtons; // MIN, 1/2, x2, MAX
    public Button[] multiplierButtons;
    public TMP_Text betText;
    public Image chanceFill;
    public RectTransform wheelPointer;
    public TMP_Text chanceText;
    public TMP_Text upgraderInfoText;
    public TMP_Text upgraderResultText;
    public Button spinBtn;

    [Header("Upgrader: tryb skinów")]
    public Button creditModeBtn;
    public Button skinModeBtn;
    public GameObject creditBetGroup;  // STAWKA + przyciski stawki (tryb kredytów)
    public GameObject skinBetGroup;    // wybrane skiny + przycisk wyboru (tryb skinów)
    public TMP_Text skinBetText;
    public Button pickSkinsBtn;
    public GameObject targetCard;      // proponowany przedmiot do wygrania
    public Image targetImage;
    public Image targetRarityBar;
    public TMP_Text targetNameText;
    public TMP_Text targetPriceText;
    public Button targetPrevBtn;
    public Button targetNextBtn;
    [Tooltip("Koło w trybie kredytów: większe i bliżej sterowania (w trybie skinów zostaje pozycja ze sceny)")]
    public Vector2 creditWheelPosition = new Vector2(-260f, -10f);
    public float creditWheelScale = 1.25f;
    private Vector2 skinWheelPosition;
    private bool skinWheelPositionStored;

    [Header("Okienko wyboru skinów do Upgradera")]
    public GameObject skinPickerPopup;
    public RectTransform skinPickerGrid;
    public TMP_Text skinPickerInfoText;
    public Button skinPickerClearBtn;
    public Button skinPickerDoneBtn;

    [Header("Panel: Sklep")]
    public Button[] shopButtons;
    public TMP_Text shopInfoText;

    private int currentTab = -1;
    private int currentCaseIndex;
    private DroppedItem lastReward;
    private readonly List<CaseTile> caseTiles = new List<CaseTile>();

    private class InventoryCard
    {
        public DroppedItem item;
        public CanvasGroup group;
        public Outline outline;
        public GameObject selectedMark;
    }

    private bool contractMode;
    private readonly List<DroppedItem> contract = new List<DroppedItem>();
    private readonly List<InventoryCard> inventoryCards = new List<InventoryCard>();

    private class CaseTile
    {
        public WeaponCase data;
        public CanvasGroup group;
        public Outline outline;
        public TMP_Text countText;
        public TMP_Text lockText;
        public GameObject lockShade;
    }

    private double betAmount = 0.10;
    private int selectedMultiplier = 1;
    private bool isSpinning;
    private double pendingPayout; // wygrana Upgradera ukrywana w HUD do końca animacji koła

    private float hudTimer;
    private Coroutine toastRoutine;
    private Coroutine punchRoutine;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Color MoneyGreen = new Color(0.56f, 0.82f, 0.40f);
    private static readonly Color ErrorRed = new Color(0.94f, 0.42f, 0.40f);
    private static readonly Color FeverOrange = new Color(0.91f, 0.54f, 0.17f);
    private static readonly Color FeverRed = new Color(0.88f, 0.29f, 0.23f);
    private static readonly Color GoldColor = new Color(0.89f, 0.68f, 0.22f);
    private static readonly Color SelectBlue = new Color(0.42f, 0.66f, 0.85f);
    private static readonly Color TileBorder = new Color(1f, 1f, 1f, 0.10f);
    private static readonly Color SubText = new Color(0.72f, 0.75f, 0.79f);
    private static readonly Color TextColorDefault = new Color(0.92f, 0.93f, 0.94f);

    // ---------------------------------------------------------------- cykl życia

    void Awake()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => ShowTab(index));
        }

        Hook(clickAreaBtn, OnClickArea);
        Hook(upgradeClickBtn, () =>
        {
            if (economy.BuyClickUpgrade()) { AudioManager.Sfx(Sound.Upgrade); return; }
            ShowToast(economy.IsClickCapped ? "Ranga za niska na kolejny poziom!" : "Za mało środków na ulepszenie!", ErrorRed);
        });
        Hook(buyBotBtn, () =>
        {
            if (economy.BuyBotUpgrade()) { AudioManager.Sfx(Sound.Upgrade); return; }
            ShowToast(economy.IsBotCapped ? "Ranga za niska na kolejnego bota!" : "Za mało środków na bota!", ErrorRed);
        });
        Hook(luckUpgradeBtn, () =>
        {
            if (economy.BuyLuckUpgrade()) { AudioManager.Sfx(Sound.Upgrade); return; }
            ShowToast(economy.IsLuckCapped ? "Ranga za niska na kolejny poziom!" : "Za mało środków na ulepszenie!", ErrorRed);
        });
        Hook(offlineUpgradeBtn, () =>
        {
            if (economy.BuyOfflineUpgrade()) { inventory.SaveGame(); AudioManager.Sfx(Sound.Upgrade); return; }
            ShowToast(economy.IsOfflineCapped ? "Ranga za niska na kolejny poziom!" : "Za mało środków na ulepszenie!", ErrorRed);
        });

        Hook(openCaseBtn, OnOpenCase);
        Hook(buyCaseBtn, OnBuyCase);
        Hook(sellCaseBtn, OnSellCase);
        Hook(buyManyBtn, OpenBuyMany);
        Hook(buyManyConfirmBtn, OnBuyManyConfirm);
        Hook(buyManyCancelBtn, CloseBuyMany);
        for (int i = 0; i < buyManyQtyButtons.Length; i++)
        {
            int op = i;
            Hook(buyManyQtyButtons[i], () => OnBuyManyQty(op));
        }
        Hook(selectModeBtn, ToggleSelectMode);
        sortByValue = PlayerPrefs.GetInt(SortPrefKey, 1) == 1;
        Hook(inventorySortBtn, () =>
        {
            sortByValue = !sortByValue;
            PlayerPrefs.SetInt(SortPrefKey, sortByValue ? 1 : 0);
            RefreshInventory();
        });
        Hook(rouletteSkipBtn, () => skipRoulette = true);
        Hook(openManyBtn, OnOpenMany);
        Hook(multiSellAllBtn, OnMultiSellAll);
        Hook(multiKeepBtn, CloseMultiReward);
        Hook(battleLootSellAllBtn, OnMultiSellAll);
        Hook(battleLootKeepBtn, CloseMultiReward);

        Hook(rewardSellBtn, OnRewardSell);
        Hook(rewardKeepBtn, HideReward);

        Hook(sellAllBtn, OnSellAll);
        Hook(contractBtn, ToggleContractMode);
        Hook(signContractBtn, OnSignContract);
        Hook(collectionsBtn, ToggleCollections);
        Hook(claimCollectionBtn, OnClaimCollection);

        for (int i = 0; i < betButtons.Length; i++)
        {
            int op = i;
            Hook(betButtons[i], () => OnBetButton(op));
        }
        for (int i = 0; i < multiplierButtons.Length; i++)
        {
            int index = i;
            Hook(multiplierButtons[i], () => SelectMultiplier(index));
        }
        Hook(spinBtn, OnSpin);
        InitCoinflip();
        InitCrash();
        InitBattle();
        InitJackpot();
        if (caseCategoryButtons != null)
            for (int i = 0; i < caseCategoryButtons.Length; i++) { int index = i; Hook(caseCategoryButtons[i], () => SelectCaseCategory(index)); }
        if (keyBuyButtons != null)
            for (int i = 0; i < keyBuyButtons.Length; i++) { int index = i; Hook(keyBuyButtons[i], () => OnBuyKeys(index)); }
        if (minigameButtons != null)
        {
            for (int i = 0; i < minigameButtons.Length; i++)
            {
                int index = i;
                Hook(minigameButtons[i], () => SelectMinigame(index));
            }
        }
        Hook(creditModeBtn, () => SetUpgraderMode(false));
        Hook(skinModeBtn, () => SetUpgraderMode(true));
        Hook(pickSkinsBtn, () => OpenSkinPicker(upgradeBet, upgrader.maxBetItems, RecomputeTargets));
        Hook(skinPickerDoneBtn, CloseSkinPicker);
        Hook(skinPickerClearBtn, () => { pickerSelection.Clear(); RefreshSkinPicker(); });
        Hook(targetPrevBtn, () => CycleTarget(-1));
        Hook(targetNextBtn, () => CycleTarget(1));

        foreach (Button b in shopButtons)
        {
            if (b != null) b.interactable = false; // do czasu integracji AdMob / Unity IAP
        }
    }

    void Start()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged += MarkInventoryDirty;
            inventory.OnCasesChanged += HandleCasesChanged;
            inventory.OnCollectionsChanged += HandleCollectionsChanged;
        }
        if (rank != null)
        {
            rank.OnXpChanged += RefreshRank;
            rank.OnRankUp += HandleRankUp;
        }
        if (caseOpener != null) caseOpener.OnCaseDropped += HandleCaseDropped;
        if (achievements != null)
        {
            achievements.OnAchievementCompleted += HandleAchievementCompleted;
            achievements.OnAchievementsChanged += HandleAchievementsChanged;
        }

        if (rewardPopup != null) rewardPopup.SetActive(false);
        if (toastGroup != null) toastGroup.gameObject.SetActive(false);
        else if (toastText != null) toastText.gameObject.SetActive(false);
        if (contractBar != null) contractBar.SetActive(false);
        if (collectionsView != null) collectionsView.SetActive(false);
        if (buyManyPopup != null) buyManyPopup.SetActive(false);
        if (roulettePopup != null) roulettePopup.SetActive(false);
        if (multiRewardPopup != null) multiRewardPopup.SetActive(false);
        if (battleLootPopup != null) battleLootPopup.SetActive(false);
        if (skinPickerPopup != null) skinPickerPopup.SetActive(false);
        if (shopInfoText != null)
            shopInfoText.text = "Reklamy z nagrodą (AdMob) i pakiety (Unity IAP) zostaną podpięte w kolejnym etapie.";

        ShowTab(0);
        SelectCaseCategory(0);
        RefreshCase();
        RefreshRank();
        RefreshInventory();
        SelectMultiplier(selectedMultiplier);
        SetUpgraderMode(false);
        SelectMinigame(0);
        RefreshAchievementsTab();
        RefreshHud();

        // Stuknięcie dla zwykłych przycisków (zakładki, kategorie i minigry mają własny dźwięk, klikanie też)
        if (AudioManager.Instance != null)
        {
            List<Button> exclude = new List<Button> { clickAreaBtn };
            if (tabButtons != null) exclude.AddRange(tabButtons);
            if (minigameButtons != null) exclude.AddRange(minigameButtons);
            if (caseCategoryButtons != null) exclude.AddRange(caseCategoryButtons);
            AudioManager.Instance.AddTapSounds(transform, exclude.ToArray());
        }
        InitSoundSettings();
        uiReady = true;
    }

    private bool uiReady; // po Start — zmiany zakładek z inicjalizacji nie grają dźwięku

    void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= RefreshInventory;
            inventory.OnCasesChanged -= HandleCasesChanged;
            inventory.OnCollectionsChanged -= HandleCollectionsChanged;
        }
        if (rank != null)
        {
            rank.OnXpChanged -= RefreshRank;
            rank.OnRankUp -= HandleRankUp;
        }
        if (caseOpener != null) caseOpener.OnCaseDropped -= HandleCaseDropped;
        if (achievements != null)
        {
            achievements.OnAchievementCompleted -= HandleAchievementCompleted;
            achievements.OnAchievementsChanged -= HandleAchievementsChanged;
        }
    }

    void Update()
    {
        // Siatka ekwipunku przebudowywana najwyżej raz na klatkę i tylko gdy panel jest widoczny
        if (inventoryDirty && panels != null && TabInventory < panels.Length && panels[TabInventory] != null && panels[TabInventory].activeInHierarchy)
            RefreshInventory();

        UpdateCrashFrame(); // wykres Crasha — co klatkę, tylko gdy runda trwa i widok jest otwarty

        // Odświeżanie tekstów 10x na sekundę zamiast co klatkę — mniej śmieci dla GC na telefonie
        hudTimer -= Time.unscaledDeltaTime;
        if (hudTimer > 0f) return;
        hudTimer = 0.1f;

        RefreshHud();
        if (currentTab == TabClicker) RefreshClickInfo();
        if (currentTab == TabUpgrades) RefreshUpgrades();
        if (currentTab == TabCases) RefreshCaseButtons();
        if (buyManyPopup != null && buyManyPopup.activeSelf) RefreshBuyMany();
        if (currentTab == TabMinigames) RefreshCurrentMinigame();
    }

    // ---------------------------------------------------------------- zakładki

    public void ShowTab(int index)
    {
        if (MinigameBusy && index != TabMinigames) return; // nie zamykamy minigry w trakcie rundy
        if (uiReady && index != currentTab) AudioManager.Sfx(Sound.Tab);
        if (contractMode && index != TabInventory) ToggleContractMode(); // wyjście z zakładki zamyka kontrakt
        if (collectionsMode && index != TabInventory) ToggleCollections(); // ... i kolekcje
        if (selectMode && index != TabInventory) ToggleSelectMode();      // ... i zaznaczanie
        if (index != TabCases) CloseBuyMany();
        currentTab = index;

        // Widoczny jest tylko panel wybranej zakładki (logika zarabiania działa w EconomyManager niezależnie od UI)
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] == null) continue;
            bool active = i == index;
            if (panels[i].activeSelf != active) panels[i].SetActive(active);
        }

        for (int i = 0; i < tabButtons.Length; i++)
        {
            SetSelected(tabButtons[i], i == index);
        }

        // Środek górnego paska: combo (Zarabiaj), przełącznik minigier (Minigry) albo nazwa zakładki
        if (comboText != null && comboText.gameObject.activeSelf != (index == TabClicker))
            comboText.gameObject.SetActive(index == TabClicker);
        if (minigameSwitcher != null) minigameSwitcher.SetActive(index == TabMinigames);
        if (caseCategorySwitcher != null) caseCategorySwitcher.SetActive(index == TabCases);
        if (tabTitleText != null)
        {
            bool showTitle = index != TabClicker && index != TabMinigames && index != TabCases;
            tabTitleText.gameObject.SetActive(showTitle);
            if (showTitle) tabTitleText.text = index >= 0 && index < TabTitles.Length ? TabTitles[index] : "";
        }

        if (index == TabClicker) RefreshClickInfo();
        if (index == TabUpgrades) RefreshUpgrades();
        if (index == TabCases) RefreshCase();
        if (index == TabMinigames) RefreshCurrentMinigame();
        if (index == TabInventory && inventoryDirty) RefreshInventory(); // zaległa przebudowa siatki, bez mignięcia starej
        if (index == TabSettings) RefreshSettings();
        if (index == TabAchievements) RefreshAchievements();
    }

    // ---------------------------------------------------------------- panel Osiągnięcia

    private readonly Queue<AchievementDef> achievementToasts = new Queue<AchievementDef>();
    private float nextAchievementToastTime;

    // Osiągnięcie bywa ukończone w chwili losowania (przed animacją) — toast czeka, aż ruletka / koło się zatrzyma
    private void HandleAchievementCompleted(AchievementDef a) => achievementToasts.Enqueue(a);

    private void FlushAchievementToasts()
    {
        if (achievementToasts.Count == 0 || isRolling || MinigameBusy || Time.unscaledTime < nextAchievementToastTime) return;
        AchievementDef a = achievementToasts.Dequeue();
        AudioManager.Sfx(Sound.Achievement);
        ShowToast($"OSIĄGNIĘCIE: {a.title}!\n<size=80%><color=#D8DDE5>Odbierz nagrodę w Osiągnięciach</color></size>", GoldColor, 3f);
        nextAchievementToastTime = Time.unscaledTime + 3.2f;
    }

    private void HandleAchievementsChanged()
    {
        RefreshAchievementsTab();
        if (currentTab == TabAchievements) RefreshAchievements();
    }

    // Licznik nagród do odebrania na kafelku zakładki
    private void RefreshAchievementsTab()
    {
        if (achievements == null || tabButtons == null || tabButtons.Length <= TabAchievements) return;
        int claimable = achievements.ClaimableCount;
        SetButtonLabel(tabButtons[TabAchievements], claimable > 0 ? $"OSIĄGNIĘCIA <color=#E4AE39>({claimable})</color>" : "OSIĄGNIĘCIA");
    }

    private void RefreshAchievements()
    {
        if (achievements == null || achievementsGrid == null) return;
        SetText(achievementsSummaryText,
            $"Ukończone: <color=#E4AE39>{achievements.CompletedCount}/{AchievementManager.All.Length}</color>" +
            (achievements.ClaimableCount > 0 ? $"      Do odebrania: <color=#8FD166>{achievements.ClaimableCount}</color>" : ""));

        for (int i = achievementsGrid.childCount - 1; i >= 0; i--) Destroy(achievementsGrid.GetChild(i).gameObject);

        // Najpierw do odebrania, potem w toku (wg postępu), na końcu odebrane
        IEnumerable<AchievementDef> ordered = AchievementManager.All
            .OrderBy(a => achievements.IsClaimed(a) ? 2 : achievements.IsComplete(a) ? 0 : 1)
            .ThenByDescending(a => achievements.IsClaimed(a) ? 0 : Math.Min(1.0, achievements.GetProgress(a) / a.target));
        foreach (AchievementDef a in ordered) CreateAchievementCard(a);
    }

    private void CreateAchievementCard(AchievementDef a)
    {
        bool complete = achievements.IsComplete(a);
        bool claimed = achievements.IsClaimed(a);
        double progress = achievements.GetProgress(a);
        float fraction = (float)Math.Min(1.0, progress / a.target);

        GameObject card = NewUIObject("AchievementCard", achievementsGrid);
        Image bg = card.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 3f;
        bg.color = complete && !claimed ? new Color(0.89f, 0.68f, 0.22f, 0.16f) : new Color(1f, 1f, 1f, claimed ? 0.04f : 0.07f);

        // pasek z lewej: złoty = ukończone
        Image accent = NewUIObject("Accent", card.transform).AddComponent<Image>();
        Stretch(accent.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 8f), new Vector2(6f, -8f));
        accent.color = complete ? GoldColor : new Color(1f, 1f, 1f, 0.15f);

        TMP_Text title = CreateText("Title", card.transform, 26, TextAlignmentOptions.TopLeft);
        Stretch(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.72f, 1f), new Vector2(24f, 0f), new Vector2(0f, -12f));
        title.text = a.title;
        title.fontStyle = FontStyles.Bold;
        title.color = claimed ? SubText : Color.white;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text desc = CreateText("Description", card.transform, 20, TextAlignmentOptions.TopLeft);
        Stretch(desc.rectTransform, new Vector2(0f, 0.30f), new Vector2(0.72f, 0.62f), new Vector2(24f, 0f), Vector2.zero);
        string reward = $"{Money(a.rewardCredits)}" + (a.rewardKeys > 0 ? $"  ·  {a.rewardKeys} {(a.rewardKeys == 1 ? "klucz" : a.rewardKeys < 5 ? "klucze" : "kluczy")}" : "") +
                        (a.rewardXp > 0 ? $"  ·  {a.rewardXp} XP" : "");
        desc.text = $"{a.description}     <color=#E4AE39>{reward}</color>";
        desc.color = SubText;
        desc.textWrappingMode = TextWrappingModes.NoWrap;
        desc.overflowMode = TextOverflowModes.Ellipsis;

        // pasek postępu
        Image barBg = NewUIObject("ProgressBg", card.transform).AddComponent<Image>();
        Stretch(barBg.rectTransform, new Vector2(0f, 0.12f), new Vector2(0.72f, 0.24f), new Vector2(24f, 0f), Vector2.zero);
        barBg.color = new Color(0f, 0f, 0f, 0.35f);
        Image barFill = NewUIObject("ProgressFill", barBg.transform).AddComponent<Image>();
        Stretch(barFill.rectTransform, Vector2.zero, new Vector2(fraction, 1f));
        barFill.color = complete ? GoldColor : new Color(0.42f, 0.66f, 0.85f);

        Button claim = NewUIObject("ClaimBtn", card.transform).AddComponent<Button>();
        Image claimBg = claim.gameObject.AddComponent<Image>();
        claimBg.sprite = cardSprite;
        claimBg.type = Image.Type.Sliced;
        claimBg.pixelsPerUnitMultiplier = 3f;
        claim.targetGraphic = claimBg;
        Stretch((RectTransform)claim.transform, new Vector2(0.75f, 0.2f), new Vector2(1f, 0.8f), Vector2.zero, new Vector2(-18f, 0f));
        TMP_Text claimText = CreateText("Label", claim.transform, 22, TextAlignmentOptions.Center);
        Stretch(claimText.rectTransform, Vector2.zero, Vector2.one);
        claimText.fontStyle = FontStyles.Bold;

        string progressLabel = a.stat == AchievementStat.BestDrop || a.stat == AchievementStat.JackpotPot ? $"{Money(Math.Min(progress, a.target))} / {Money(a.target)}"
            : a.stat == AchievementStat.CrashCashout ? $"x{progress.ToString("0.00", Inv)} / x{a.target.ToString("0", Inv)}"
            : a.stat == AchievementStat.Rank ? (complete ? "ZDOBYTA" : $"{RankManager.GetRankName((int)progress)}")
            : $"{Math.Min(progress, a.target):N0} / {a.target:N0}";
        if (claimed)
        {
            claimBg.color = new Color(1f, 1f, 1f, 0.06f);
            claimText.text = "ODEBRANO";
            claimText.color = MoneyGreen;
            claim.interactable = false;
        }
        else if (complete)
        {
            claimBg.color = new Color(0.33f, 0.55f, 0.24f, 1f);
            claimText.text = "ODBIERZ";
            claimText.color = Color.white;
            claim.onClick.AddListener(() => OnClaimAchievement(a));
        }
        else
        {
            claimBg.color = new Color(1f, 1f, 1f, 0.06f);
            claimText.text = progressLabel;
            claimText.color = SubText;
            claim.interactable = false;
        }
    }

    private void OnClaimAchievement(AchievementDef a)
    {
        if (!achievements.TryClaim(a)) return;
        AudioManager.Sfx(Sound.Claim);
        ShowToast($"Nagroda odebrana: {a.title}", MoneyGreen);
        RefreshHud();
    }

    // ---------------------------------------------------------------- panel Ustawienia

    private void RefreshSettings()
    {
        if (settingsPricesText == null) return;
        string date = market != null && market.PricesUpdatedUtc.HasValue
            ? market.PricesUpdatedUtc.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Inv)
            : "jeszcze nie pobrano";
        float hours = market != null ? market.priceRefreshHours : 24f;
        SetText(settingsPricesText,
            $"<b>CENY PRZEDMIOTÓW</b>\n" +
            $"<color=#AEB8C9>Źródło: rynek Steam (Community Market)</color>\n" +
            $"Ostatnia aktualizacja: <color=#E4AE39>{date}</color>\n" +
            $"<size=85%><color=#AEB8C9>Ceny odświeżają się automatycznie co {hours.ToString("0", Inv)} h po uruchomieniu gry</color></size>");
    }

    private static readonly string[] TabTitles = { "ZARABIAJ", "ULEPSZENIA", "SKRZYNKI", "EKWIPUNEK", "MINIGRY", "SKLEP", "OSIĄGNIĘCIA", "USTAWIENIA" };
    private static readonly string[] MinigameNames = { "UPGRADER", "COINFLIP", "CRASH", "JACKPOT", "BITWY" };

    // Minigry: Upgrader działa, pozostałe na razie pokazują planszę „wkrótce”
    // Minigry: 0 Upgrader, 1 Coinflip, 2 Crash, 3 Jackpot (na razie plansza „wkrótce”)
    private const int GameUpgrader = 0, GameCoinflip = 1, GameCrash = 2, GameJackpot = 3, GameBattle = 4;
    private int currentMinigame;

    private bool MinigameBusy => isSpinning || coinFlipping || battleRunning || jackpotAnimating
        || (crash != null && crash.IsRunning) || (jackpot != null && jackpot.IsActive);

    private void SelectMinigame(int index)
    {
        if (MinigameBusy) return;
        if (uiReady && index != currentMinigame) AudioManager.Sfx(Sound.Tab);
        currentMinigame = index;
        if (minigameButtons != null)
            for (int i = 0; i < minigameButtons.Length; i++) SetSelected(minigameButtons[i], i == index);
        if (upgraderView != null) upgraderView.SetActive(index == GameUpgrader);
        if (coinflipView != null) coinflipView.SetActive(index == GameCoinflip);
        if (crashView != null) crashView.SetActive(index == GameCrash);
        if (battleView != null) battleView.SetActive(index == GameBattle);
        if (jackpotView != null) jackpotView.SetActive(index == GameJackpot);
        bool soon = false;
        if (minigameSoonView != null) minigameSoonView.SetActive(soon);
        if (soon && index < MinigameNames.Length)
            SetText(minigameSoonText, $"<size=140%><b>{MinigameNames[index]}</b></size>\n<color=#AEB8C9>Ta minigra pojawi się wkrótce</color>");
        RefreshCurrentMinigame();
    }

    private void RefreshCurrentMinigame()
    {
        if (currentMinigame == GameUpgrader) RefreshUpgraderInfo();
        else if (currentMinigame == GameCoinflip) RefreshCoinflip();
        else if (currentMinigame == GameCrash) RefreshCrash();
        else if (currentMinigame == GameBattle) RefreshBattle();
        else if (currentMinigame == GameJackpot) RefreshJackpot();
    }

    // ---------------------------------------------------------------- HUD

    private void RefreshHud()
    {
        if (economy == null) return;
        FlushAchievementToasts();
        ShowOfflineEarnings();

        SetText(creditsText, MoneyBalance(economy.credits - pendingPayout));
        if (keysView != null && keysView.activeInHierarchy) RefreshKeysView();

        if (downloadStatusText != null && market != null)
        {
            SetText(downloadStatusText, market.IsPrefetching
                ? $"Pobieranie grafik: {market.PrefetchDone}/{market.PrefetchTotal}"
                : "");
        }

        if (comboText != null)
        {
            SetText(comboText, $"COMBO x{economy.currentComboMultiplier.ToString("F2", Inv)}");
            float t = Mathf.InverseLerp(1f, economy.maxComboMultiplier, economy.currentComboMultiplier);
            comboText.color = Color.Lerp(Color.white, FeverOrange, t);
        }

        if (feverSlider != null)
        {
            if (economy.isFeverActive)
            {
                feverSlider.value = economy.feverTimer / economy.feverDuration;
                SetText(feverLabel, $"RUSH B! x{economy.feverMultiplier.ToString("0.#", Inv)}   {economy.feverTimer.ToString("F1", Inv)}s");
                if (feverFill != null) feverFill.color = FeverRed;
            }
            else
            {
                feverSlider.value = economy.feverProgress / economy.clicksToTriggerFever;
                SetText(feverLabel, $"RUSH B   {Mathf.FloorToInt(economy.feverProgress)}/{economy.clicksToTriggerFever}");
                if (feverFill != null) feverFill.color = FeverOrange;
            }
        }
    }

    // ---------------------------------------------------------------- panel Zarabiaj

    private void OnClickArea()
    {
        economy.RegisterClick();
        RefreshHud();

        if (clickAreaBtn != null)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(Punch(clickAreaBtn.transform));
        }
    }

    private void RefreshClickInfo()
    {
        string bots = $"Boty: {Fine(economy.GetCurrentPassiveIncome())} / s";
        if (economy.isFeverActive)
        {
            // W trakcie Rush B pokazujemy wartość kliku z mnożnikiem — większą i w kolorze paska
            double feverClick = economy.GetClickValue() * economy.feverMultiplier;
            SetText(clickInfoText,
                $"<size=140%><color=#E04A3B>{Fine(feverClick)} / klik</color></size>  " +
                $"<color=#E89A2C>RUSH B x{economy.feverMultiplier.ToString("0.#", Inv)}</color>     |     {bots}");
        }
        else
        {
            SetText(clickInfoText, $"{Fine(economy.GetClickValue())} / klik     |     {bots}");
        }
    }

    // ---------------------------------------------------------------- panel Ulepszenia

    private void RefreshUpgrades()
    {
        double clickCost = economy.GetClickUpgradeCost();
        double botCost = economy.GetBotUpgradeCost();
        double clickNow = economy.GetClickValue();
        double clickNext = economy.baseClickValue * (economy.clickUpgradeLevel + 1);
        double botNow = economy.GetCurrentPassiveIncome();
        double botNext = economy.baseBotIncomePerSec * (economy.botLevel + 1);

        SetText(clickUpgradeLevelText, $"Lv {economy.clickUpgradeLevel}");
        SetText(clickUpgradeInfoText,
            $"Zarobek za klik: <color=#EDF0F4>{Fine(clickNow)}</color>\n" +
            $"Po ulepszeniu: <color=#8FD166>{Fine(clickNext)}</color>  (+{Fine(clickNext - clickNow)})");
        SetText(botUpgradeLevelText, $"Lv {economy.botLevel}");
        SetText(botUpgradeInfoText,
            $"Boty zarabiają: <color=#EDF0F4>{Fine(botNow)} / s</color>\n" +
            $"Po zakupie: <color=#8FD166>{Fine(botNext)} / s</color>  (+{Fine(botNext - botNow)})");

        RefreshLuckUpgrade();
        RefreshOfflineUpgrade();

        RefreshUpgradeButton(upgradeClickBtn, clickUpgradeRankText, "ULEPSZ KLIK", clickCost,
            economy.clickUpgradeLevel, economy.MaxClickLevel, economy.RankForClickLevel(economy.clickUpgradeLevel + 1));
        RefreshUpgradeButton(buyBotBtn, botUpgradeRankText, "KUP BOTA", botCost,
            economy.botLevel, economy.MaxBotLevel, economy.RankForBotLevel(economy.botLevel + 1));
    }

    // Przycisk ulepszenia + linijka nad nim: limit na obecnej randze albo "ranga za niska — kolejny poziom od: X"
    private void RefreshUpgradeButton(Button button, TMP_Text rankLine, string label, double cost, int level, int maxLevel, int rankForNext)
    {
        bool capped = level >= maxLevel;
        bool unreachable = rankForNext > RankManager.RankNames.Length - 1;

        if (rankLine != null)
        {
            if (!capped)
            {
                rankLine.color = SubText;
                SetText(rankLine, $"Limit na tej randze: Lv {maxLevel}");
            }
            else if (unreachable)
            {
                rankLine.color = GoldColor;
                SetText(rankLine, "Osiągnięto maksymalny poziom");
            }
            else
            {
                rankLine.color = ErrorRed;
                SetText(rankLine, $"Ranga za niska — kolejny poziom od: {RankManager.GetRankName(rankForNext)}");
            }
        }

        if (capped) SetButtonLabel(button, unreachable ? "MAKSYMALNY POZIOM" : $"ZA NISKA RANGA\n<size=80%>{Money(cost)}</size>");
        else SetButtonLabel(button, $"{label}\n<size=80%>{Money(cost)}</size>");
        if (button != null) button.interactable = !capped && economy.credits >= cost;
    }

    private void RefreshLuckUpgrade()
    {
        if (caseOpener == null) return;

        int level = economy.luckLevel;
        SetText(luckUpgradeLevelText, $"Lv {level}");
        SetText(luckUpgradeInfoText,
            $"Szansa na drop lepszy niż Mil-Spec:\n<color=#EDF0F4>{caseOpener.GetBetterThanMilSpecChance(level).ToString("F2", Inv)}%</color>  →  " +
            $"<color=#8FD166>{caseOpener.GetBetterThanMilSpecChance(level + 1).ToString("F2", Inv)}%</color>");

        RefreshUpgradeButton(luckUpgradeBtn, luckUpgradeRankText, "ULEPSZ", economy.GetLuckUpgradeCost(),
            level, economy.MaxLuckLevel, economy.RankForLuckLevel(level + 1));
    }

    private void RefreshOfflineUpgrade()
    {
        int level = economy.offlineLevel;
        bool atMax = level >= economy.offlineMaxLevel;
        SetText(offlineUpgradeLevelText, $"Lv {level}");
        SetText(offlineUpgradeInfoText,
            $"Boty zarabiają poza grą przez:\n<color=#EDF0F4>{economy.GetOfflineMinutes(level):0} min</color>" +
            (atMax ? "" : $"  →  <color=#8FD166>{economy.GetOfflineMinutes(level + 1):0} min</color>"));
        RefreshUpgradeButton(offlineUpgradeBtn, offlineUpgradeRankText, "ULEPSZ", economy.GetOfflineUpgradeCost(),
            level, economy.MaxOfflineLevel, economy.RankForOfflineLevel(level + 1));
    }

    // Komunikat o zarobkach z czasu nieobecności (przy starcie gry i po powrocie z tła)
    private void ShowOfflineEarnings()
    {
        if (inventory == null || inventory.pendingOfflineEarnings <= 0) return;
        double earned = inventory.pendingOfflineEarnings;
        bool capped = inventory.pendingAwaySeconds > inventory.pendingOfflineSeconds + 1;
        inventory.pendingOfflineEarnings = 0;
        ShowToast($"Boty zarobiły +{Money(earned)} przez {DurationLabel(inventory.pendingOfflineSeconds)}" +
                  (capped ? $"\n<size=75%><color=#D8DDE5>Nie było Cię {DurationLabel(inventory.pendingAwaySeconds)} — ulepsz Dochód offline</color></size>" : ""),
            MoneyGreen, 4.5f);
    }

    private static string DurationLabel(double seconds)
    {
        if (seconds < 60) return $"{seconds:0} s";
        if (seconds < 3600) return $"{Math.Floor(seconds / 60):0} min";
        if (seconds < 86400) return $"{Math.Floor(seconds / 3600):0} h {Math.Floor(seconds % 3600 / 60):0} min";
        return $"{Math.Floor(seconds / 86400):0} d {Math.Floor(seconds % 86400 / 3600):0} h";
    }

    // ---------------------------------------------------------------- ranga

    private void RefreshRank()
    {
        if (rank == null) return;

        int r = rank.CurrentRank;
        SetText(rankNameText, rank.CurrentRankName);
        if (xpSlider != null) xpSlider.value = rank.GetRankProgress();

        if (r >= rank.MaxRank)
        {
            SetText(xpText, $"{rank.xp} XP  (MAX)");
        }
        else
        {
            int from = rank.GetXpForRank(r);
            int to = rank.GetXpForRank(r + 1);
            SetText(xpText, $"{rank.xp - from} / {to - from} XP");
        }
    }

    private void HandleRankUp(int newRank, double reward)
    {
        int available = 0;
        if (Cases != null) foreach (WeaponCase c in Cases) if (c.requiredRank == newRank) available++;

        string extra = available > 0 ? $"   |   Nowe pojemniki do odblokowania: {available}" : "";
        ShowToast($"AWANS: {RankManager.GetRankName(newRank)}!   +{Money(reward)}{extra}", GoldColor, 3.5f);
        RefreshRank();
        RefreshCaseTiles();
        if (currentTab == TabCases) RefreshCase();
    }

    // ---------------------------------------------------------------- panel Skrzynki

    private List<WeaponCase> Cases =>
        database != null && database.loadedDatabase != null ? database.loadedDatabase.cases : null;

    // Kategorie zakładki Skrzynki (kolejność = caseCategoryButtons); null = sklep kluczy
    private static readonly string[] CaseCategories =
        { ContainerCategory.Case, ContainerCategory.Collection, ContainerCategory.Capsule, ContainerCategory.Pin, ContainerCategory.Souvenir, null };
    private static readonly int[] KeyBuyAmounts = { 1, 5, 10, 0 }; // 0 = MAX
    private int caseCategory;
    private readonly int[] categorySelection = new int[6]; // zapamiętany wybór w każdej kategorii
    private List<WeaponCase> categoryCases = new List<WeaponCase>();
    private bool KeysCategory => CaseCategories[caseCategory] == null;

    private void SelectCaseCategory(int index)
    {
        if (isRolling) return;
        if (uiReady && index != caseCategory) AudioManager.Sfx(Sound.Tab);
        categorySelection[caseCategory] = currentCaseIndex;
        caseCategory = Mathf.Clamp(index, 0, CaseCategories.Length - 1);
        currentCaseIndex = categorySelection[caseCategory];
        CloseBuyMany();

        if (caseCategoryButtons != null)
            for (int i = 0; i < caseCategoryButtons.Length; i++) SetSelected(caseCategoryButtons[i], i == caseCategory);

        bool keys = KeysCategory;
        if (caseBrowseObjects != null) foreach (GameObject go in caseBrowseObjects) if (go != null) go.SetActive(!keys);
        if (keysView != null) keysView.SetActive(keys);

        string category = CaseCategories[caseCategory];
        categoryCases = keys || Cases == null ? new List<WeaponCase>() : Cases.Where(c => c.Category == category).ToList();
        if (keys)
        {
            RefreshKeysView();
            return;
        }
        BuildCaseGrid();
        RefreshCase();
    }

    private void RefreshKeysView()
    {
        if (economy == null) return;
        SetText(keysCountText, $"<size=55%><color=#AEB8C9>POSIADANE KLUCZE</color></size>\n<color=#E4AE39>{economy.premiumKeys}</color>");
        int max = economy.GetMaxAffordableKeys();
        if (keyBuyButtons == null) return;
        for (int i = 0; i < keyBuyButtons.Length && i < KeyBuyAmounts.Length; i++)
        {
            int amount = KeyBuyAmounts[i] > 0 ? KeyBuyAmounts[i] : max;
            if (keyBuyButtons[i] == null) continue;
            keyBuyButtons[i].interactable = amount > 0 && amount <= max;
            string label = KeyBuyAmounts[i] > 0 ? $"+{amount}" : $"MAX ({amount})";
            SetButtonLabel(keyBuyButtons[i], $"{label}\n<size=75%>{Money(Math.Round(economy.keyPrice * amount, 2))}</size>");
        }
    }

    private void OnBuyKeys(int buttonIndex)
    {
        int amount = KeyBuyAmounts[buttonIndex] > 0 ? KeyBuyAmounts[buttonIndex] : economy.GetMaxAffordableKeys();
        if (amount > 0 && economy.BuyKeys(amount))
        {
            AudioManager.Sfx(Sound.Buy);
            ShowToast($"Kupiono klucze: +{amount}", MoneyGreen);
            RefreshHud();
            RefreshKeysView();
        }
        else ShowToast("Za mało środków!", ErrorRed);
    }

    private WeaponCase CurrentCase
    {
        get
        {
            List<WeaponCase> cases = categoryCases;
            if (cases == null || cases.Count == 0) return null;
            currentCaseIndex = Mathf.Clamp(currentCaseIndex, 0, cases.Count - 1);
            return cases[currentCaseIndex];
        }
    }

    private bool IsUnlocked(WeaponCase c) => caseOpener == null || caseOpener.IsUnlocked(c);

    private void SelectCase(int index)
    {
        currentCaseIndex = index;
        RefreshCase();
        RefreshCaseTiles();
    }

    private void HandleCasesChanged()
    {
        RefreshCaseTiles();
        if (currentTab == TabCases) RefreshCase();
    }

    private void HandleCaseDropped(WeaponCase c)
    {
        ShowToast($"DROP!  +1 {c.name}", GoldColor);
    }

    // Kafelki pojemników wybranej kategorii (budowane przy zmianie kategorii; potem odświeżane tylko liczniki i blokady)
    private void BuildCaseGrid()
    {
        if (caseGrid == null) return;

        for (int i = caseGrid.childCount - 1; i >= 0; i--) Destroy(caseGrid.GetChild(i).gameObject);
        caseTiles.Clear();

        for (int i = 0; i < categoryCases.Count; i++) caseTiles.Add(CreateCaseTile(categoryCases[i], i));
        caseGrid.anchoredPosition = Vector2.zero; // nowa kategoria od góry listy
        RefreshCaseTiles();
    }

    // Kafelek skrzynki: szary gradient z ikoną, licznik w rogu, podpis pod spodem
    private CaseTile CreateCaseTile(WeaponCase c, int index)
    {
        GameObject tileGo = NewUIObject("CaseTile", caseGrid);
        Image hit = tileGo.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f); // przezroczysty — łapie kliknięcia w cały kafelek
        CanvasGroup group = tileGo.AddComponent<CanvasGroup>();

        Image tile = CreateTileArea(tileGo.transform, 0.22f, out Outline outline);
        outline.effectDistance = new Vector2(2f, -2f);
        Button button = tileGo.AddComponent<Button>();
        button.targetGraphic = tile;
        button.onClick.AddListener(() => SelectCase(index));

        Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        if (market != null)
        {
            market.GetSprite(c.id, c.imageUrl, sprite =>
            {
                if (icon == null || sprite == null) return;
                icon.sprite = sprite;
                icon.enabled = true;
            });
        }

        TMP_Text countText = CreateText("Count", tile.transform, 22, TextAlignmentOptions.TopRight);
        Stretch(countText.rectTransform, new Vector2(0.5f, 0.70f), Vector2.one, Vector2.zero, new Vector2(-8f, -4f));
        countText.color = Color.white;
        countText.fontStyle = FontStyles.Bold;

        Image shade = NewUIObject("LockShade", tile.transform).AddComponent<Image>();
        Stretch(shade.rectTransform, Vector2.zero, Vector2.one);
        shade.color = new Color(0f, 0f, 0f, 0.55f);
        shade.raycastTarget = false;

        TMP_Text lockText = CreateText("Lock", tile.transform, 17, TextAlignmentOptions.Center);
        Stretch(lockText.rectTransform, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(6f, 0f), new Vector2(-6f, 0f));
        lockText.fontStyle = FontStyles.Bold;

        TMP_Text nameText = CreateText("Name", tileGo.transform, 17, TextAlignmentOptions.TopLeft);
        Stretch(nameText.rectTransform, Vector2.zero, new Vector2(1f, 0.21f), new Vector2(2f, 0f), new Vector2(-2f, 0f));
        nameText.text = c.name;
        nameText.fontStyle = FontStyles.Bold;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        return new CaseTile { data = c, group = group, outline = outline, countText = countText, lockText = lockText, lockShade = shade.gameObject };
    }

    // Górna część kafelka (od textFraction do 1): gradient + cienka jasna ramka; pod spodem zostaje miejsce na podpis
    private Image CreateTileArea(Transform parent, float textFraction, out Outline outline)
    {
        Image tile = NewUIObject("Tile", parent).AddComponent<Image>();
        Stretch(tile.rectTransform, new Vector2(0f, textFraction), Vector2.one);
        tile.sprite = tileSprite;
        tile.color = Color.white;
        outline = tile.gameObject.AddComponent<Outline>();
        outline.effectColor = TileBorder;
        outline.effectDistance = new Vector2(1f, -1f);
        return tile;
    }

    private void RefreshCaseTiles()
    {
        for (int i = 0; i < caseTiles.Count; i++)
        {
            CaseTile tile = caseTiles[i];
            bool unlocked = IsUnlocked(tile.data);
            int owned = inventory != null ? inventory.GetCaseCount(tile.data.id) : 0;

            tile.group.alpha = unlocked ? 1f : 0.75f;
            tile.lockShade.SetActive(!unlocked);
            if (unlocked) tile.lockText.text = "";
            else if (!caseOpener.MeetsRank(tile.data))
                tile.lockText.text = $"ZABLOKOWANE\n<size=85%>{RankManager.GetRankName(tile.data.requiredRank)}</size>";
            else
                tile.lockText.text = $"<color=#E4AE39>ODBLOKUJ</color>\n<size=85%>{Money(caseOpener.GetUnlockPrice(tile.data))}</size>";
            tile.countText.text = owned > 0 ? $"x{owned}" : "";
            tile.outline.effectColor = i == currentCaseIndex ? SelectBlue : TileBorder;
        }
    }

    private void RefreshCase()
    {
        WeaponCase c = CurrentCase;
        if (KeysCategory) return;
        if (c == null)
        {
            SetText(caseTitleText, "Brak skrzynek w bazie");
            SetText(casePriceText, "");
            return;
        }

        SetText(caseTitleText, c.name);

        if (caseImage != null) caseImage.enabled = false;
        if (caseImage != null && market != null && !string.IsNullOrEmpty(c.imageUrl))
        {
            string caseId = c.id;
            bool gotHd = false;
            void Show(Sprite sprite, bool hd)
            {
                if (caseImage == null || sprite == null || CurrentCase == null || CurrentCase.id != caseId) return;
                if (gotHd && !hd) return; // nie zastępujemy pełnej rozdzielczości ikoną
                gotHd |= hd;
                caseImage.sprite = sprite;
                caseImage.enabled = true;
                caseImage.color = IsUnlocked(CurrentCase) ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
            market.GetSprite(caseId, c.imageUrl, s => Show(s, false));
            market.GetSprite(caseId, c.imageUrl, s => Show(s, true), true);
        }

        RefreshCaseButtons();
    }

    private void RefreshCaseButtons()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        bool unlocked = IsUnlocked(c);
        int owned = inventory.GetCaseCount(c.id);
        bool hasKey = economy.premiumKeys > 0;
        bool needsKey = c.NeedsKey;
        double unlockPrice = caseOpener.GetUnlockPrice(c);
        double sellPrice = caseOpener.GetSellPrice(c);

        bool rankOk = caseOpener.MeetsRank(c);
        if (unlocked) SetText(caseLockText, "");
        else if (!rankOk) SetText(caseLockText, $"Wymagana ranga: {RankManager.GetRankName(c.requiredRank)}, potem odblokowanie za {Money(unlockPrice)}");
        else SetText(caseLockText, $"Ranga zdobyta — odblokuj za {Money(unlockPrice)}");
        SetText(casePriceText,
            $"Posiadasz: <color=#E4AE39>{owned}</color>     Cena: {Money(c.unlockCost)}     Odkup: {Money(sellPrice)}");

        double buyPrice = unlocked ? c.unlockCost : unlockPrice;
        if (buyCaseBtn != null) buyCaseBtn.interactable = rankOk && economy.credits >= buyPrice;
        if (sellCaseBtn != null) sellCaseBtn.interactable = owned > 0;
        if (buyManyBtn != null) buyManyBtn.interactable = unlocked;
        int openMany = GetOpenManyCount(c);
        if (openManyBtn != null) openManyBtn.interactable = openMany >= 2 && !isRolling;
        SetButtonLabel(openManyBtn, openMany >= 2 ? $"OTWÓRZ WIELE  ×{openMany}" : "OTWÓRZ WIELE");
        if (openCaseBtn != null) openCaseBtn.interactable = owned > 0 && (!needsKey || hasKey || economy.credits >= economy.keyPrice);

        if (unlocked) SetButtonLabel(buyCaseBtn, $"KUP\n<size=80%>{Money(c.unlockCost)}</size>");
        else if (rankOk) SetButtonLabel(buyCaseBtn, $"ODBLOKUJ\n<size=80%>{Money(unlockPrice)}</size>");
        else SetButtonLabel(buyCaseBtn, "ZABLOKOWANE\n<size=80%>ranga</size>");
        SetButtonLabel(sellCaseBtn, $"SPRZEDAJ\n<size=80%>{Money(sellPrice)}</size>");
        SetButtonLabel(openCaseBtn, !needsKey
            ? "OTWÓRZ\n<size=80%>bez klucza</size>"
            : hasKey
                ? $"OTWÓRZ\n<size=80%>klucz ({economy.premiumKeys})</size>"
                : $"OTWÓRZ\n<size=80%>+ klucz {Money(economy.keyPrice)}</size>");
    }

    private void OnBuyCase()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        if (!IsUnlocked(c))
        {
            if (caseOpener.TryUnlockCase(c, out string unlockError))
            {
                AudioManager.Sfx(Sound.Buy);
                ShowToast($"Odblokowano: {c.name}!", GoldColor, 2.5f);
            }
            else
                ShowToast(unlockError, ErrorRed);
            return;
        }

        if (!caseOpener.TryBuyCase(c, out string error)) ShowToast(error, ErrorRed);
        else AudioManager.Sfx(Sound.Buy);
    }

    private void OnSellCase()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        if (caseOpener.TrySellCase(c, out double earned, out string error))
        {
            AudioManager.Sfx(Sound.Sell);
            ShowToast($"Sprzedano skrzynkę za {Money(earned)}", MoneyGreen);
        }
        else
            ShowToast(error, ErrorRed);
    }

    private void OnOpenCase()
    {
        WeaponCase c = CurrentCase;
        if (c == null || isRolling) return;

        DroppedItem reward = caseOpener.TryOpenCase(c, out string error);
        if (reward == null)
        {
            ShowToast(error, ErrorRed);
            return;
        }

        if (roulettePopup != null && rouletteLanesRoot != null) StartCoroutine(RouletteRoutine(c, new List<DroppedItem> { reward }));
        else ShowReward(reward, false);
    }

    // ---------------------------------------------------------------- otwieranie wielu skrzynek

    // Otwiera do maxOpenAtOnce skrzynek naraz (ile masz skrzynek i na ile kluczy / kredytów Cię stać)
    private void OnOpenMany()
    {
        WeaponCase c = CurrentCase;
        if (c == null || isRolling) return;

        int target = Mathf.Min(maxOpenAtOnce, inventory.GetCaseCount(c.id));
        List<DroppedItem> rewards = new List<DroppedItem>();
        string error = null;
        for (int i = 0; i < target; i++)
        {
            DroppedItem reward = caseOpener.TryOpenCase(c, out error);
            if (reward == null) break;
            rewards.Add(reward);
        }

        if (rewards.Count == 0)
        {
            ShowToast(error ?? "Nie masz tej skrzynki", ErrorRed);
            return;
        }
        if (rewards.Count < target) ShowToast($"Otwarto tylko {rewards.Count} — {error}", ErrorRed, 2.5f);

        StartCoroutine(RouletteRoutine(c, rewards));
    }

    private int GetOpenManyCount(WeaponCase c)
    {
        int owned = inventory.GetCaseCount(c.id);
        if (!c.NeedsKey) return Mathf.Min(maxOpenAtOnce, owned);
        int affordable = economy.premiumKeys + (int)Math.Floor(economy.credits / economy.keyPrice + 1e-9);
        return Mathf.Min(maxOpenAtOnce, Mathf.Min(owned, affordable));
    }

    // ---------------------------------------------------------------- ruletka

    private const float RouletteGap = 8f;
    private const int RouletteTileCount = 60;
    private const int RouletteWinnerIndex = 50;
    private bool isRolling;
    private bool skipRoulette;

    private class RouletteLane
    {
        public RectTransform strip;
        public Outline winnerOutline;
        public float endX;
        public float duration;
    }

    // Wyniki są już wylosowane (jak w CS2) — paski tylko je "odkrywają": wygrany kafelek stoi na pozycji
    // RouletteWinnerIndex, reszta to losowe przedmioty z tej skrzynki o tych samych szansach co prawdziwy drop.
    // 1 skrzynka = jeden duży pasek; kilka = kilka mniejszych pasków jeden pod drugim, zatrzymujących się po kolei.
    private IEnumerator RouletteRoutine(WeaponCase c, List<DroppedItem> rewards)
    {
        isRolling = true;
        skipRoulette = false;

        for (int i = rouletteLanesRoot.childCount - 1; i >= 0; i--) Destroy(rouletteLanesRoot.GetChild(i).gameObject);

        int n = rewards.Count;
        bool multi = n > 1;
        float laneHeight = multi ? 150f : 270f;
        float tileWidth = multi ? 150f : 200f;
        const float laneSpacing = 12f;
        float totalHeight = n * laneHeight + (n - 1) * laneSpacing;

        List<RouletteLane> lanes = new List<RouletteLane>();
        for (int l = 0; l < n; l++)
        {
            float y = totalHeight / 2f - laneHeight / 2f - l * (laneHeight + laneSpacing);
            lanes.Add(CreateRouletteLane(c, rewards[l], y, laneHeight, tileWidth, rouletteDuration + l * 0.4f));
        }

        SetText(rouletteTitleText, multi ? $"{c.name}  ×{n}" : c.name);
        if (rouletteTitleText != null) // tytuł tuż nad paskami (przy jednym pasku nie wisi pod sufitem)
            rouletteTitleText.rectTransform.anchoredPosition = rouletteLanesRoot.anchoredPosition + new Vector2(0f, totalHeight / 2f + 50f);
        roulettePopup.SetActive(true);
        roulettePopup.transform.SetAsLastSibling();
        AudioManager.Sfx(Sound.CaseOpen);

        float longest = lanes[lanes.Count - 1].duration;
        float startX = -(tileWidth * 0.5f);
        // Tiki tylko z najdłużej kręcącego się paska (jeden głos) — kilka skrzynek naraz nie nakłada dźwięków
        RouletteLane tickLane = lanes[lanes.Count - 1];
        int lastTile = int.MinValue;
        for (float t = 0f; t < longest && !skipRoulette; t += AnimDelta)
        {
            foreach (RouletteLane lane in lanes)
            {
                float p = Mathf.Clamp01(t / lane.duration);
                float k = 1f - Mathf.Pow(1f - p, 4f); // ease-out: szybki start, długie hamowanie
                lane.strip.anchoredPosition = new Vector2(Mathf.Lerp(startX, lane.endX, k), 0f);
            }
            // Napięcie pod koniec: przy hamowaniu tiki odrobinę wyżej
            float tension = Mathf.Clamp01((t / tickLane.duration - 0.75f) / 0.25f);
            TickOnTile(tickLane.strip, tileWidth, ref lastTile, Sound.CaseTick, 1f + 0.07f * tension);
            yield return null;
        }
        if (AudioManager.Instance != null) AudioManager.Instance.Reveal(BestRarity(rewards));

        // Podświetlenie wygranych kafelków i krótka pauza przed podsumowaniem
        foreach (RouletteLane lane in lanes)
        {
            lane.strip.anchoredPosition = new Vector2(lane.endX, 0f);
            lane.winnerOutline.effectColor = Color.white;
            lane.winnerOutline.effectDistance = new Vector2(4f, -4f);
        }
        yield return new WaitForSecondsRealtime(skipRoulette ? 0.15f : 0.8f);

        roulettePopup.SetActive(false);
        isRolling = false;
        if (multi) ShowMultiReward($"OTWARTO {rewards.Count} × {c.name}", rewards);
        else ShowReward(rewards[0], false);
    }

    // Tik, gdy pod znacznikiem pojawia się kolejny kafelek paska
    private static void TickOnTile(RectTransform strip, float tileWidth, ref int lastTile, Sound sound, float pitch = 1f)
    {
        int tile = Mathf.FloorToInt(-strip.anchoredPosition.x / (tileWidth + RouletteGap));
        if (tile == lastTile) return;
        if (lastTile != int.MinValue && AudioManager.Instance != null) AudioManager.Instance.Tick(sound, pitch * UnityEngine.Random.Range(0.98f, 1.02f));
        lastTile = tile;
    }

    private static string BestRarity(IEnumerable<DroppedItem> items) =>
        items.Where(i => i != null && i.baseSkin != null)
             .Select(i => i.baseSkin.rarity)
             .OrderByDescending(r => Array.IndexOf(RarityOrder, r))
             .FirstOrDefault() ?? "Mil-Spec";

    // Jeden pasek: ciemna ramka, maska, pasek kafelków i złoty znacznik na środku
    private RouletteLane CreateRouletteLane(WeaponCase c, DroppedItem reward, float y, float height, float tileWidth, float duration,
        RectTransform parent = null)
    {
        GameObject frame = NewUIObject("Lane", parent != null ? parent : rouletteLanesRoot);
        RectTransform frameRt = (RectTransform)frame.transform;
        frameRt.anchorMin = new Vector2(0f, 0.5f);
        frameRt.anchorMax = new Vector2(1f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.sizeDelta = new Vector2(0f, height);
        frameRt.anchoredPosition = new Vector2(0f, y);
        Image frameImg = frame.AddComponent<Image>();
        frameImg.sprite = cardSprite;
        frameImg.type = Image.Type.Sliced;
        frameImg.color = new Color(0.05f, 0.055f, 0.065f, 1f);
        frameImg.raycastTarget = false;

        GameObject viewport = NewUIObject("Viewport", frame.transform);
        Stretch((RectTransform)viewport.transform, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        viewport.AddComponent<RectMask2D>();

        GameObject stripGo = NewUIObject("Strip", viewport.transform);
        RectTransform strip = (RectTransform)stripGo.transform;
        strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f);
        strip.pivot = new Vector2(0f, 0.5f);
        strip.sizeDelta = new Vector2(10f, height - 20f);
        strip.anchoredPosition = new Vector2(-(tileWidth * 0.5f), 0f);

        Outline winnerOutline = null;
        for (int i = 0; i < RouletteTileCount; i++)
        {
            WeaponSkin skin = i == RouletteWinnerIndex ? reward.baseSkin : caseOpener.RollSkin(c);
            Outline o = CreateRouletteTile(strip, skin, i, tileWidth, height - 20f);
            if (i == RouletteWinnerIndex) winnerOutline = o;
        }

        Image marker = NewUIObject("Marker", frame.transform).AddComponent<Image>();
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        marker.rectTransform.sizeDelta = new Vector2(4f, height - 6f);
        marker.color = GoldColor;
        marker.raycastTarget = false;

        // Zatrzymanie w losowym miejscu wygranego kafelka
        float step = tileWidth + RouletteGap;
        float landingOffset = UnityEngine.Random.Range(-0.42f, 0.42f) * tileWidth;
        return new RouletteLane
        {
            strip = strip,
            winnerOutline = winnerOutline,
            endX = -(RouletteWinnerIndex * step + tileWidth * 0.5f + landingOffset),
            duration = duration
        };
    }

    // Kafelek ruletki: cały w kolorze rzadkości (z cieniowaniem od góry do dołu) + ikona.
    // Noże / rękawice (Gold) ukryte pod złotym kafelkiem "rzadki przedmiot" — jak w CS2.
    private Outline CreateRouletteTile(RectTransform strip, WeaponSkin skin, int index, float width, float height)
    {
        Color rarity = GetRarityColor(skin.rarity);
        bool rareSpecial = skin.rarity == "Gold";

        GameObject tileGo = NewUIObject("RouletteTile", strip);
        RectTransform rt = (RectTransform)tileGo.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(index * (width + RouletteGap), 0f);

        Image bg = tileGo.AddComponent<Image>();
        bg.sprite = shadeSprite != null ? shadeSprite : tileSprite;
        bg.color = rarity;
        bg.raycastTarget = false;
        Outline outline = tileGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
        outline.effectDistance = new Vector2(1f, -1f);

        if (rareSpecial && rareStarSprite != null)
        {
            // Rzadki przedmiot (nóż / rękawice) zakryty do końca losowania: jasna gwiazda z cieniem na złotym tle
            Image star = NewUIObject("RareStar", tileGo.transform).AddComponent<Image>();
            Stretch(star.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            star.sprite = rareStarSprite;
            star.preserveAspect = true;
            star.color = new Color(1f, 0.93f, 0.62f);
            star.raycastTarget = false;
            Shadow glow = star.gameObject.AddComponent<Shadow>();
            glow.effectColor = new Color(0.30f, 0.18f, 0f, 0.65f);
            glow.effectDistance = new Vector2(2f, -3f);
        }
        else if (rareSpecial)
        {
            TMP_Text label = CreateText("RareLabel", tileGo.transform, height > 200f ? 24 : 18, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));
            label.text = "RZADKI\nPRZEDMIOT";
            label.color = new Color(0.22f, 0.15f, 0.02f);
            label.fontStyle = FontStyles.Bold;
        }
        else
        {
            Image icon = NewUIObject("Icon", tileGo.transform).AddComponent<Image>();
            Stretch(icon.rectTransform, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            LoadSkinSprite(skin, icon);
        }
        return outline;
    }

    // ---------------------------------------------------------------- podsumowanie otwarcia wielu skrzynek

    private readonly List<DroppedItem> multiRewards = new List<DroppedItem>();
    private readonly Dictionary<DroppedItem, Button> multiSellButtons = new Dictionary<DroppedItem, Button>();

    // Podsumowanie wielu przedmiotów (otwieranie wielu skrzynek, łup z bitwy): sprzedaż pojedynczo lub wszystkich
    private bool lootMode;
    private GameObject MPopup => lootMode ? battleLootPopup : multiRewardPopup;
    private RectTransform MRow => lootMode ? battleLootGrid : multiRewardRow;
    private TMP_Text MTitle => lootMode ? battleLootTitleText : multiRewardTitleText;
    private TMP_Text MTotal => lootMode ? battleLootTotalText : multiRewardTotalText;
    private Button MSellAll => lootMode ? battleLootSellAllBtn : multiSellAllBtn;

    // lootList: łup z bitwy w osobnym okienku z pionowo przewijaną siatką; otwieranie skrzynek — karty w jednym rzędzie
    private void ShowMultiReward(string title, List<DroppedItem> rewards, string totalLabel = "Łączna wartość dropów", bool lootList = false)
    {
        lootMode = lootList && battleLootPopup != null;
        multiTotalLabel = totalLabel;
        multiRewards.Clear();
        multiRewards.AddRange(rewards);
        multiSellButtons.Clear();

        for (int i = MRow.childCount - 1; i >= 0; i--) Destroy(MRow.GetChild(i).gameObject);
        foreach (DroppedItem item in rewards) CreateMultiRewardCard(item);

        SetText(MTitle, title);
        RefreshMultiReward();
        ScrollRect sr = MRow.GetComponentInParent<ScrollRect>();
        if (sr != null) sr.verticalNormalizedPosition = 1f; // od góry (najdroższe karty)
        if (lootMode && multiRewardPopup != null) multiRewardPopup.SetActive(false);
        if (!lootMode && battleLootPopup != null) battleLootPopup.SetActive(false);
        MPopup.SetActive(true);
        MPopup.transform.SetAsLastSibling();
    }

    private bool IsUnsold(DroppedItem item) => inventory.playerInventory.Contains(item);
    private string multiTotalLabel = "Łączna wartość dropów";

    private void RefreshMultiReward()
    {
        List<DroppedItem> unsold = multiRewards.Where(IsUnsold).ToList();
        double value = unsold.Sum(i => (double)i.finalPrice);
        double all = multiRewards.Sum(i => (double)i.finalPrice);

        SetText(MTotal, $"{multiTotalLabel}: <color=#8FD166>{Money(all)}</color>" +
            (unsold.Count < multiRewards.Count ? $"   <color=#AEB8C9>(zostało {unsold.Count} za {Money(value)})</color>" : ""));
        if (MSellAll != null) MSellAll.interactable = unsold.Count > 0;
        SetButtonLabel(MSellAll, unsold.Count > 0
            ? $"SPRZEDAJ WSZYSTKIE ({unsold.Count})\n<size=80%>{Money(value)}</size>"
            : "WSZYSTKO SPRZEDANE");

        // Sprzedane karty zjeżdżają na koniec listy (kolejność pozostałych bez zmian)
        int sibling = 0;
        foreach (DroppedItem item in multiRewards.Where(IsUnsold).Concat(multiRewards.Where(i => !IsUnsold(i))))
            if (multiSellButtons.TryGetValue(item, out Button b) && b != null) b.transform.parent.SetSiblingIndex(sibling++);

        foreach (KeyValuePair<DroppedItem, Button> pair in multiSellButtons)
        {
            bool sold = !IsUnsold(pair.Key);
            pair.Value.interactable = !sold;
            SetButtonLabel(pair.Value, sold ? "SPRZEDANO" : $"SPRZEDAJ  {Money(pair.Key.finalPrice)}");
            CanvasGroup g = pair.Value.transform.parent.GetComponent<CanvasGroup>();
            if (g != null) g.alpha = sold ? 0.45f : 1f;
        }
    }

    private void OnMultiSellAll()
    {
        List<DroppedItem> unsold = multiRewards.Where(IsUnsold).ToList();
        if (unsold.Count == 0) return;
        double earned = inventory.SellItems(unsold);
        ShowToast($"Sprzedano {unsold.Count} przedmiotów za {Money(earned)}", MoneyGreen);
        CloseMultiReward();
    }

    private void CloseMultiReward()
    {
        multiRewards.Clear();
        multiSellButtons.Clear();
        if (multiRewardPopup != null) multiRewardPopup.SetActive(false);
        if (battleLootPopup != null) battleLootPopup.SetActive(false);
    }

    // Karta dropu w podsumowaniu: kafelek w kolorze rzadkości z ikoną, nazwa, stan, cena, przycisk sprzedaży
    private void CreateMultiRewardCard(DroppedItem item)
    {
        Color rarity = GetRarityColor(item.baseSkin.rarity);

        GameObject card = NewUIObject("RewardCard", MRow);
        card.AddComponent<LayoutElement>().preferredWidth = 260f;
        card.AddComponent<CanvasGroup>();

        Image tile = NewUIObject("Tile", card.transform).AddComponent<Image>();
        Stretch(tile.rectTransform, new Vector2(0f, 0.42f), Vector2.one);
        tile.sprite = shadeSprite != null ? shadeSprite : tileSprite;
        tile.color = rarity;
        tile.raycastTarget = false;

        Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        LoadSkinSprite(item.baseSkin, icon);

        SplitSkinName(item.baseSkin.name, out string weapon, out string skin);
        TMP_Text nameText = CreateText("Name", card.transform, 19, TextAlignmentOptions.TopLeft);
        Stretch(nameText.rectTransform, new Vector2(0f, 0.28f), new Vector2(1f, 0.41f), new Vector2(4f, 0f), new Vector2(-4f, 0f));
        nameText.text = (item.isStatTrak ? "<color=#CF6A32>ST™</color> " : "") + $"<b>{weapon}</b>\n<color=#B8BFC9>{skin}</color>";
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text info = CreateText("Info", card.transform, 18, TextAlignmentOptions.Left);
        Stretch(info.rectTransform, new Vector2(0f, 0.19f), new Vector2(1f, 0.27f), new Vector2(4f, 0f), new Vector2(-4f, 0f));
        info.text = $"{ShortWear(item.wear)}   <color=#8FD166><b>{Money(item.finalPrice)}</b></color>";

        GameObject sellGo = NewUIObject("SellBtn", card.transform);
        Image sellBg = sellGo.AddComponent<Image>();
        sellBg.sprite = cardSprite;
        sellBg.type = Image.Type.Sliced;
        sellBg.pixelsPerUnitMultiplier = 3f;
        sellBg.color = new Color(0.52f, 0.22f, 0.21f, 1f);
        Stretch(sellBg.rectTransform, Vector2.zero, new Vector2(1f, 0.17f));
        Button sellBtn = sellGo.AddComponent<Button>();
        sellBtn.targetGraphic = sellBg;
        TMP_Text sellLabel = CreateText("Text (TMP)", sellGo.transform, 18, TextAlignmentOptions.Center);
        Stretch(sellLabel.rectTransform, Vector2.zero, Vector2.one);
        sellLabel.fontStyle = FontStyles.Bold;
        sellBtn.onClick.AddListener(() =>
        {
            if (!IsUnsold(item)) return;
            inventory.SellItem(item);
            ShowToast($"Sprzedano za {Money(item.finalPrice)}", MoneyGreen);
            RefreshMultiReward();
        });
        multiSellButtons[item] = sellBtn;
    }

    // ---------------------------------------------------------------- okienko dropu / podgląd przedmiotu

    // fromInventory: podgląd przedmiotu klikniętego w ekwipunku (inny tytuł, "ZAMKNIJ" zamiast "ZACHOWAJ")
    private void ShowReward(DroppedItem item, bool fromInventory, string title = null)
    {
        lastReward = item;
        Color rarity = GetRarityColor(item.baseSkin.rarity);

        SetText(rewardTitleText, title ?? (fromInventory ? "PRZEDMIOT" : "NOWY DROP!"));
        SetButtonLabel(rewardKeepBtn, fromInventory ? "ZAMKNIJ" : "ZACHOWAJ");

        SetText(rewardNameText, (item.isStatTrak ? "<color=#CF6A32>StatTrak™</color> " : "") + item.baseSkin.name);
        string rarityLabel = $"<color=#{ColorUtility.ToHtmlStringRGB(rarity)}>{RarityLabel(item.baseSkin)}</color>";
        SetText(rewardDetailsText, item.baseSkin.noWear
            ? rarityLabel
            : $"{item.wear}   |   Float: {item.floatValue.ToString("F4", Inv)}   |   {rarityLabel}");
        SetText(rewardPriceText, Money(item.finalPrice));
        SetButtonLabel(rewardSellBtn, $"SPRZEDAJ  {Money(item.finalPrice)}");

        if (rewardRarityBar != null) rewardRarityBar.color = rarity;
        if (rewardOutline != null) rewardOutline.effectColor = new Color(rarity.r, rarity.g, rarity.b, 0.8f);

        if (rewardImage != null)
        {
            rewardImage.enabled = false;
            LoadSkinSprite(item.baseSkin, rewardImage, true);
        }

        if (rewardPopup != null)
        {
            rewardPopup.SetActive(true);
            rewardPopup.transform.SetAsLastSibling();
        }
    }

    private void OnRewardSell()
    {
        if (lastReward != null)
        {
            inventory.SellItem(lastReward);
            ShowToast($"Sprzedano za {Money(lastReward.finalPrice)}", MoneyGreen);
        }
        HideReward();
    }

    private void HideReward()
    {
        lastReward = null;
        if (rewardPopup != null) rewardPopup.SetActive(false);
    }

    // ---------------------------------------------------------------- panel Ekwipunek

    // Zmiana ekwipunku (drop, sprzedaż, bitwa...). Pełna przebudowa siatki (setki kart z ikonami) jest droga,
    // więc tylko oznaczamy ją do zrobienia — Update przebuduje ją raz, gdy panel będzie widoczny.
    // Wcześniej każda zmiana przebudowywała siatkę od razu: otwarcie 5 skrzynek = 5 przebudów w jednej klatce,
    // przez co ruletka gubiła początek animacji.
    private bool inventoryDirty;

    private void MarkInventoryDirty()
    {
        inventoryDirty = true;
        contract.RemoveAll(i => !inventory.playerInventory.Contains(i));
        selection.RemoveAll(i => !inventory.playerInventory.Contains(i));
        if (!isSpinning && upgradeBet.RemoveAll(i => !inventory.playerInventory.Contains(i)) > 0) RecomputeTargets();
    }

    // Krok czasu animacji z limitem: jedna długa klatka (np. budowa pasków) nie przeskakuje części animacji
    private static float AnimDelta => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

    private void RefreshInventory()
    {
        if (inventory == null) return;
        inventoryDirty = false;

        int count = inventory.playerInventory.Count;
        SetText(inventorySummaryText, $"{count} szt.   |   Wartość: <color=#8FD166>{Money(inventory.GetTotalValue())}</color>");
        RefreshSettings();
        RefreshSellButton();

        // Z kontraktu wypadają przedmioty, których już nie ma (sprzedane / zużyte)
        contract.RemoveAll(i => !inventory.playerInventory.Contains(i));
        selection.RemoveAll(i => !inventory.playerInventory.Contains(i));
        if (!isSpinning && upgradeBet.RemoveAll(i => !inventory.playerInventory.Contains(i)) > 0) RecomputeTargets();

        if (inventoryGrid == null) return;
        for (int i = inventoryGrid.childCount - 1; i >= 0; i--)
        {
            Destroy(inventoryGrid.GetChild(i).gameObject);
        }
        inventoryCards.Clear();

        SetButtonLabel(inventorySortBtn, sortByValue ? "SORTUJ\n<size=80%>OD NAJDROŻSZYCH</size>" : "SORTUJ\n<size=80%>OD NAJNOWSZYCH</size>");
        foreach (DroppedItem item in SortedInventory())
            inventoryCards.Add(CreateSkinCard(item, inventoryGrid, OnInventoryCardClicked));
        RefreshContract();
    }

    // Sortowanie ekwipunku (siatka, kontrakt, zaznaczanie): od najdroższych albo od najnowszych dropów
    private const string SortPrefKey = "inventory_sort_value";
    private bool sortByValue = true;

    private IEnumerable<DroppedItem> SortedInventory()
    {
        List<DroppedItem> items = inventory.playerInventory;
        if (!sortByValue) return Enumerable.Range(0, items.Count).Select(i => items[items.Count - 1 - i]);
        // Przy równej cenie nowsze pierwsze (stabilnie po indeksie)
        return Enumerable.Range(0, items.Count)
            .OrderByDescending(i => items[i].finalPrice)
            .ThenByDescending(i => i)
            .Select(i => items[i]);
    }

    private void OnInventoryCardClicked(DroppedItem item)
    {
        if (selectMode)
        {
            if (!selection.Remove(item)) selection.Add(item);
            RefreshContract();
            return;
        }

        if (!contractMode)
        {
            ShowReward(item, true);
            return;
        }

        if (contract.Contains(item))
        {
            contract.Remove(item);
        }
        else
        {
            string reason = tradeUp.WhyCannotAdd(contract, item);
            if (!string.IsNullOrEmpty(reason))
            {
                ShowToast(reason, ErrorRed);
                return;
            }
            contract.Add(item);
        }
        RefreshContract();
    }

    // ---------------------------------------------------------------- zaznaczanie wielu przedmiotów

    private bool selectMode;
    private readonly List<DroppedItem> selection = new List<DroppedItem>();

    private void ToggleSelectMode()
    {
        if (contractMode) ToggleContractMode();
        if (collectionsMode) ToggleCollections();
        selectMode = !selectMode;
        selection.Clear();
        SetButtonLabel(selectModeBtn, selectMode ? "ANULUJ" : "WYBIERZ");
        RefreshContract(); // odświeża zaznaczenie kafelków i przycisk sprzedaży
    }

    // Przycisk w prawym górnym rogu: SPRZEDAJ WSZYSTKO, a w trybie zaznaczania SPRZEDAJ WYBRANE (od 2 sztuk)
    private void RefreshSellButton()
    {
        if (sellAllBtn == null || inventory == null) return;

        if (selectMode)
        {
            double value = selection.Sum(i => (double)i.finalPrice);
            sellAllBtn.interactable = selection.Count >= 2;
            SetButtonLabel(sellAllBtn, selection.Count >= 2
                ? $"SPRZEDAJ WYBRANE ({selection.Count})\n<size=80%>{Money(value)}</size>"
                : "SPRZEDAJ WYBRANE\n<size=75%>zaznacz min. 2</size>");
            return;
        }

        SetButtonLabel(sellAllBtn, "SPRZEDAJ WSZYSTKO");
        sellAllBtn.interactable = !contractMode && !collectionsMode && inventory.playerInventory.Count > 0;
    }

    // ---------------------------------------------------------------- kup wiele skrzynek

    private int buyManyQty = 1;
    private static readonly int[] BuyManySteps = { 0, 1, 5, 10, 50, 100, 0 }; // indeks 0 = MIN, 6 = MAX

    private void OpenBuyMany()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;
        if (!IsUnlocked(c))
        {
            ShowToast("Najpierw odblokuj tę skrzynkę", ErrorRed);
            return;
        }
        buyManyQty = 1;
        if (buyManyPopup != null)
        {
            buyManyPopup.SetActive(true);
            buyManyPopup.transform.SetAsLastSibling();
        }
        RefreshBuyMany();
    }

    private void CloseBuyMany()
    {
        if (buyManyPopup != null && buyManyPopup.activeSelf) buyManyPopup.SetActive(false);
    }

    private void OnBuyManyQty(int op)
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        if (op == 0) buyManyQty = 1;                                                 // MIN
        else if (op == BuyManySteps.Length - 1) buyManyQty = Mathf.Max(1, caseOpener.GetMaxAffordable(c)); // MAX wg salda
        else buyManyQty = Mathf.Min(9999, buyManyQty + BuyManySteps[op]);
        RefreshBuyMany();
    }

    private void RefreshBuyMany()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        double total = caseOpener.GetBulkPrice(c, buyManyQty);
        bool affordable = economy.credits >= total;
        int max = caseOpener.GetMaxAffordable(c);

        SetText(buyManyTitleText, $"KUP WIELE: {c.name}");
        SetText(buyManyQtyText, $"× {buyManyQty}");
        if (buyManyTotalText != null)
        {
            buyManyTotalText.color = affordable ? TextColorDefault : ErrorRed;
            SetText(buyManyTotalText, affordable
                ? $"Razem: <color=#8FD166>{Money(total)}</color>      ({Money(c.unlockCost)} / szt.)"
                : $"Razem: {Money(total)}  —  ZA MAŁO ŚRODKÓW!\n<size=80%>Saldo: {MoneyBalance(economy.credits)}, stać Cię na {max} szt.</size>");
        }
        if (buyManyQtyButtons.Length > 0 && buyManyQtyButtons[buyManyQtyButtons.Length - 1] != null)
            SetButtonLabel(buyManyQtyButtons[buyManyQtyButtons.Length - 1], $"MAX\n<size=75%>{Mathf.Max(max, 1)}</size>");
        if (buyManyConfirmBtn != null) buyManyConfirmBtn.interactable = affordable;
        SetButtonLabel(buyManyConfirmBtn, $"KUP {buyManyQty} SZT.\n<size=80%>{Money(total)}</size>");
    }

    private void OnBuyManyConfirm()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;
        int count = buyManyQty;
        if (caseOpener.TryBuyCases(c, count, out string error))
        {
            AudioManager.Sfx(Sound.Buy);
            ShowToast($"Kupiono {count} × {c.name}", MoneyGreen);
            CloseBuyMany();
        }
        else
        {
            ShowToast(error, ErrorRed);
        }
    }

    // ---------------------------------------------------------------- kolekcje

    private class CollectionRow
    {
        public WeaponCase data;
        public Image bg;
        public TMP_Text progress;
    }

    private bool collectionsMode;
    private int selectedCollection;
    private readonly List<CollectionRow> collectionRows = new List<CollectionRow>();

    private void ToggleCollections()
    {
        if (contractMode) ToggleContractMode();
        if (selectMode) ToggleSelectMode();
        collectionsMode = !collectionsMode;

        if (collectionsView != null) collectionsView.SetActive(collectionsMode);
        if (inventoryScroll != null) inventoryScroll.gameObject.SetActive(!collectionsMode);
        SetButtonLabel(collectionsBtn, collectionsMode ? "ZAMKNIJ KOLEKCJE" : "KOLEKCJE");
        if (contractBtn != null) contractBtn.interactable = !collectionsMode;
        RefreshSellButton();

        if (!collectionsMode) return;
        if (collectionHeaders.Count == 0) BuildCollectionList();
        SelectCollection(selectedCollection);
    }

    private void HandleCollectionsChanged()
    {
        if (collectionsMode) SelectCollection(selectedCollection);
    }

    // Lista kolekcji pogrupowana w zwijane kategorie (SKRZYNKI / KAPSUŁKI / PRZYPINKI / PAMIĄTKI) — domyślnie zwinięte
    private static readonly string[] CollectionCategories =
        { ContainerCategory.Case, ContainerCategory.Collection, ContainerCategory.Capsule, ContainerCategory.Pin, ContainerCategory.Souvenir };
    private static readonly string[] CollectionCategoryNames = { "SKRZYNKI", "KOLEKCJE MAP", "KAPSUŁKI", "PRZYPINKI", "PAMIĄTKI" };
    private readonly HashSet<string> expandedCollectionCategories = new HashSet<string>();

    // Nagłówek na liście kolekcji: kategoria albo grupa podobnych pojemników (np. jeden turniej)
    private class CollectionHeader
    {
        public List<WeaponCase> members;
        public TMP_Text summary;
        public bool compact; // grupa: krótsze podsumowanie
    }
    private readonly List<CollectionHeader> collectionHeaders = new List<CollectionHeader>();
    private readonly HashSet<string> expandedCollectionGroups = new HashSet<string>();

    private class CollectionGroup
    {
        public string key;
        public readonly List<int> indices = new List<int>(); // indeksy w Cases
    }

    private void ToggleCollectionCategory(string category)
    {
        if (!expandedCollectionCategories.Remove(category)) expandedCollectionCategories.Add(category);
        BuildCollectionList();
        SelectCollection(selectedCollection);
    }

    private void ToggleCollectionGroup(string groupId)
    {
        if (!expandedCollectionGroups.Remove(groupId)) expandedCollectionGroups.Add(groupId);
        BuildCollectionList();
        SelectCollection(selectedCollection);
    }

    // Klucz grupy: "<miasto> <rok>" dla turniejów (Cologne 2016, MLG Columbus 2016 -> Columbus 2016),
    // w pozostałych przypadkach dwa pierwsze słowa (Warhammer 40,000 ...) — grupa tylko, gdy pasuje kilka nazw
    private static string CollectionGroupKey(string name, out bool tournament)
    {
        string[] t = name.Replace("|", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 1; i < t.Length; i++)
        {
            if (t[i].Length == 4 && t[i].StartsWith("20") && t[i].All(char.IsDigit) && !t[i - 1].All(char.IsDigit))
            {
                tournament = true;
                return t[i - 1] + " " + t[i];
            }
        }
        tournament = false;
        return t.Length >= 2 ? t[0] + " " + t[1] : name;
    }

    // Nazwa w grupie bez powtórzonego klucza: "Cologne 2016 Nuke Souvenir Package" -> "Nuke Souvenir Package",
    // "Autograph Capsule | Fnatic | Cologne 2016" -> "Autograph Capsule | Fnatic"
    private static string ShortCollectionName(string name, string key)
    {
        int idx = name.IndexOf(key, StringComparison.Ordinal);
        if (idx < 0) return name;
        string after = name.Substring(idx + key.Length).Trim(' ', '|');
        string before = name.Substring(0, idx).Trim(' ', '|');
        if (after.Length >= 3) return after;
        if (before.Length >= 3) return before;
        return name;
    }

    private List<CollectionGroup> GetCollectionGroups(string category)
    {
        List<CollectionGroup> groups = new List<CollectionGroup>();
        Dictionary<string, CollectionGroup> byKey = new Dictionary<string, CollectionGroup>();
        Dictionary<string, int> prefixCount = new Dictionary<string, int>();
        for (int i = 0; i < Cases.Count; i++)
        {
            if (Cases[i].Category != category) continue;
            string k = CollectionGroupKey(Cases[i].name, out bool tournament);
            if (!tournament) prefixCount[k] = prefixCount.TryGetValue(k, out int n) ? n + 1 : 1;
        }

        for (int i = 0; i < Cases.Count; i++)
        {
            if (Cases[i].Category != category) continue;
            string k = CollectionGroupKey(Cases[i].name, out bool tournament);
            if (!tournament && prefixCount[k] < 2) k = Cases[i].name; // pojedyncza — bez grupy
            if (category == ContainerCategory.Collection) k = Cases[i].name; // "The ..." — nazwy się nie grupują sensownie
            if (!byKey.TryGetValue(k, out CollectionGroup g))
            {
                g = new CollectionGroup { key = k };
                byKey[k] = g;
                groups.Add(g); // kolejność jak w bazie (od najnowszych)
            }
            g.indices.Add(i);
        }
        return groups;
    }

    private Image CreateCollectionListRow(string name, Color color, UnityEngine.Events.UnityAction onClick)
    {
        GameObject row = NewUIObject(name, collectionList);
        Image bg = row.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 3f;
        bg.color = color;
        Button b = row.AddComponent<Button>();
        b.targetGraphic = bg;
        b.onClick.AddListener(onClick);
        return bg;
    }

    private TMP_Text CreateCollectionHeaderTexts(Image bg, bool expanded, string title, float indent, float size)
    {
        TMP_Text arrow = CreateText("Arrow", bg.transform, size + 8, TextAlignmentOptions.Center);
        Stretch(arrow.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(indent + 6f, 0f), new Vector2(indent + 40f, 0f));
        arrow.text = expanded ? "–" : "+";
        arrow.fontStyle = FontStyles.Bold;
        arrow.color = GoldColor;

        TMP_Text titleText = CreateText("Title", bg.transform, size, TextAlignmentOptions.Left);
        Stretch(titleText.rectTransform, Vector2.zero, new Vector2(0.62f, 1f), new Vector2(indent + 46f, 0f), Vector2.zero);
        titleText.text = title;
        titleText.fontStyle = FontStyles.Bold;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text summary = CreateText("Summary", bg.transform, 18, TextAlignmentOptions.Right);
        Stretch(summary.rectTransform, new Vector2(0.62f, 0f), Vector2.one, Vector2.zero, new Vector2(-16f, 0f));
        summary.fontStyle = FontStyles.Bold;
        summary.textWrappingMode = TextWrappingModes.NoWrap;
        return summary;
    }

    private void CreateCollectionRow(int index, string label, float indent)
    {
        Image bg = CreateCollectionListRow("CollectionRow", new Color(1f, 1f, 1f, 0.06f), () => SelectCollection(index));

        TMP_Text nameText = CreateText("Name", bg.transform, 20, TextAlignmentOptions.Left);
        Stretch(nameText.rectTransform, Vector2.zero, new Vector2(0.74f, 1f), new Vector2(indent, 0f), Vector2.zero);
        nameText.text = label;
        nameText.fontStyle = FontStyles.Bold;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text progress = CreateText("Progress", bg.transform, 20, TextAlignmentOptions.Right);
        Stretch(progress.rectTransform, new Vector2(0.74f, 0f), Vector2.one, Vector2.zero, new Vector2(-16f, 0f));
        progress.fontStyle = FontStyles.Bold;

        collectionRows.Add(new CollectionRow { data = Cases[index], bg = bg, progress = progress });
    }

    private void BuildCollectionList()
    {
        if (collectionList == null || Cases == null) return;
        for (int i = collectionList.childCount - 1; i >= 0; i--) Destroy(collectionList.GetChild(i).gameObject);
        collectionRows.Clear();
        collectionHeaders.Clear();

        for (int k = 0; k < CollectionCategories.Length; k++)
        {
            string category = CollectionCategories[k];
            List<WeaponCase> members = Cases.Where(c => c.Category == category).ToList();
            if (members.Count == 0) continue;
            bool expanded = expandedCollectionCategories.Contains(category);

            // ---- nagłówek kategorii (klik = rozwiń / zwiń)
            Image hbg = CreateCollectionListRow("CollectionCategory",
                expanded ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.11f), () => ToggleCollectionCategory(category));
            TMP_Text summary = CreateCollectionHeaderTexts(hbg, expanded,
                $"{CollectionCategoryNames[k]}  <color=#AEB8C9><size=80%>({members.Count})</size></color>", 0f, 22);
            collectionHeaders.Add(new CollectionHeader { members = members, summary = summary });
            if (!expanded) continue;

            // ---- grupy podobnych pojemników (turnieje itp.) i pojedyncze kolekcje
            foreach (CollectionGroup g in GetCollectionGroups(category))
            {
                if (g.indices.Count == 1)
                {
                    CreateCollectionRow(g.indices[0], Cases[g.indices[0]].name, 30f);
                    continue;
                }

                string groupId = category + "/" + g.key;
                bool groupExpanded = expandedCollectionGroups.Contains(groupId);
                Image gbg = CreateCollectionListRow("CollectionGroup",
                    groupExpanded ? new Color(1f, 1f, 1f, 0.12f) : new Color(1f, 1f, 1f, 0.08f), () => ToggleCollectionGroup(groupId));
                TMP_Text gsummary = CreateCollectionHeaderTexts(gbg, groupExpanded,
                    $"{g.key}  <color=#AEB8C9><size=85%>({g.indices.Count})</size></color>", 24f, 20);
                collectionHeaders.Add(new CollectionHeader { members = g.indices.Select(i => Cases[i]).ToList(), summary = gsummary, compact = true });
                if (!groupExpanded) continue;

                foreach (int index in g.indices) CreateCollectionRow(index, ShortCollectionName(Cases[index].name, g.key), 70f);
            }
        }
    }

    private void SelectCollection(int index)
    {
        if (Cases == null || Cases.Count == 0) return;
        selectedCollection = Mathf.Clamp(index, 0, Cases.Count - 1);
        WeaponCase c = Cases[selectedCollection];

        // Lista: postęp każdej kolekcji, zaznaczenie wybranej
        foreach (CollectionRow row in collectionRows)
        {
            int have = inventory.GetCollectedCount(row.data);
            int total = InventoryAndSaveManager.GetCollectionSkins(row.data).Count;
            bool claimed = inventory.IsCollectionClaimed(row.data);
            bool complete = have == total && total > 0;

            row.bg.color = row.data == c ? tabActiveColor : new Color(1f, 1f, 1f, 0.06f);
            row.progress.text = claimed ? "ODEBRANO" : complete ? "ODBIERZ!" : $"{have}/{total}";
            row.progress.color = claimed ? MoneyGreen : complete ? GoldColor : SubText;
        }

        // Nagłówki kategorii: ile kolekcji ukończonych i ile nagród czeka na odebranie
        foreach (CollectionHeader header in collectionHeaders)
        {
            int done = 0, claimable = 0, total = 0;
            foreach (WeaponCase cc in header.members)
            {
                total++;
                if (!inventory.IsCollectionComplete(cc)) continue;
                done++;
                if (!inventory.IsCollectionClaimed(cc)) claimable++;
            }
            header.summary.text = header.compact
                ? (claimable > 0 ? $"<color=#E4AE39>ODBIERZ: {claimable}</color>   " : "") + $"<color=#AEB8C9>{done}/{total}</color>"
                : (claimable > 0 ? $"<color=#E4AE39>DO ODEBRANIA: {claimable}</color>   " : "") + $"<color=#AEB8C9>ukończone {done}/{total}</color>";
        }

        // Nagłówek i przycisk nagrody
        int got = inventory.GetCollectedCount(c);
        List<WeaponSkin> skins = InventoryAndSaveManager.GetCollectionSkins(c);
        bool isClaimed = inventory.IsCollectionClaimed(c);
        bool isComplete = inventory.IsCollectionComplete(c);

        SetText(collectionTitleText, c.name);
        SetText(collectionProgressText,
            $"Zebrane: <color=#E4AE39>{got}/{skins.Count}</color>      Nagroda: {inventory.collectionRewardCases} × {c.name} (bez kluczy)");
        if (claimCollectionBtn != null) claimCollectionBtn.interactable = isComplete && !isClaimed;
        SetButtonLabel(claimCollectionBtn, isClaimed
            ? "NAGRODA ODEBRANA"
            : isComplete ? $"ODBIERZ {inventory.collectionRewardCases} SKRZYNEK" : $"ZBIERZ WSZYSTKIE\n<size=75%>{got}/{skins.Count}</size>");

        // Przedmioty kolekcji: od najrzadszych; zdobyte — pełne kolory i ramka w kolorze rzadkości, reszta przygaszona
        if (collectionGrid == null) return;
        for (int i = collectionGrid.childCount - 1; i >= 0; i--) Destroy(collectionGrid.GetChild(i).gameObject);

        skins.Sort((a, b) => Array.IndexOf(RarityOrder, b.rarity).CompareTo(Array.IndexOf(RarityOrder, a.rarity)));
        foreach (WeaponSkin skin in skins) CreateCollectionTile(skin, inventory.IsSkinCollected(skin.name));
    }

    private void CreateCollectionTile(WeaponSkin skin, bool collected)
    {
        Color rarity = GetRarityColor(skin.rarity);
        const float textFraction = 0.24f;

        GameObject card = NewUIObject("CollectionTile", collectionGrid);
        CanvasGroup group = card.AddComponent<CanvasGroup>();
        group.alpha = collected ? 1f : 0.45f;

        Image tile = CreateTileArea(card.transform, textFraction, out Outline outline);
        tile.raycastTarget = false;
        if (collected)
        {
            outline.effectColor = new Color(rarity.r, rarity.g, rarity.b, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            Image glow = NewUIObject("Glow", tile.transform).AddComponent<Image>();
            Stretch(glow.rectTransform, Vector2.zero, Vector2.one);
            glow.color = new Color(rarity.r, rarity.g, rarity.b, 0.14f);
            glow.raycastTarget = false;
        }

        Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.92f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        icon.color = collected ? Color.white : new Color(0.25f, 0.25f, 0.25f, 1f); // niezdobyte: ciemna sylwetka
        LoadSkinSprite(skin, icon);

        if (collected)
        {
            TMP_Text tag = CreateText("Collected", tile.transform, 14, TextAlignmentOptions.TopLeft);
            Stretch(tag.rectTransform, new Vector2(0f, 0.8f), Vector2.one, new Vector2(7f, 0f), new Vector2(0f, -5f));
            tag.text = "ZDOBYTY";
            tag.color = MoneyGreen;
            tag.fontStyle = FontStyles.Bold;
        }

        Image bar = NewUIObject("RarityBar", tile.transform).AddComponent<Image>();
        bar.rectTransform.anchorMin = Vector2.zero;
        bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.anchoredPosition = Vector2.zero;
        bar.rectTransform.sizeDelta = new Vector2(0f, 5f);
        bar.color = rarity;
        bar.raycastTarget = false;

        SplitSkinName(skin.name, out string weapon, out string skinName);
        TMP_Text weaponText = CreateText("Weapon", card.transform, 16, TextAlignmentOptions.TopLeft);
        Stretch(weaponText.rectTransform, new Vector2(0f, textFraction * 0.5f), new Vector2(1f, textFraction), new Vector2(2f, 0f), new Vector2(-2f, -3f));
        weaponText.text = weapon;
        weaponText.fontStyle = FontStyles.Bold;
        weaponText.textWrappingMode = TextWrappingModes.NoWrap;
        weaponText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text skinText = CreateText("Skin", card.transform, 15, TextAlignmentOptions.TopLeft);
        Stretch(skinText.rectTransform, Vector2.zero, new Vector2(1f, textFraction * 0.5f), new Vector2(2f, 0f), new Vector2(-2f, 0f));
        skinText.text = skinName;
        skinText.color = SubText;
        skinText.textWrappingMode = TextWrappingModes.NoWrap;
        skinText.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void OnClaimCollection()
    {
        if (Cases == null) return;
        WeaponCase c = Cases[selectedCollection];
        if (inventory.TryClaimCollection(c))
        {
            AudioManager.Sfx(Sound.Claim);
            ShowToast($"Kolekcja ukończona!  +{inventory.collectionRewardCases} × {c.name}", GoldColor, 3f);
        }
        else
            ShowToast("Najpierw zbierz wszystkie przedmioty z kolekcji", ErrorRed);
    }

    // ---------------------------------------------------------------- kontrakty

    private void ToggleContractMode()
    {
        if (tradeUp == null) return;
        if (collectionsMode) ToggleCollections();
        if (selectMode) ToggleSelectMode();
        contractMode = !contractMode;
        contract.Clear();

        if (contractBar != null) contractBar.SetActive(contractMode);
        if (inventoryScroll != null) inventoryScroll.offsetMax = new Vector2(-40f, contractMode ? -420f : -130f);
        SetButtonLabel(contractBtn, contractMode ? "ZAMKNIJ KONTRAKT" : "KONTRAKT");
        RefreshContract();
    }

    private void RefreshContract()
    {
        RefreshSellButton();

        // Kafelki w trybie kontraktu: widać tylko zaznaczone (niebieska ramka) i te, które da się jeszcze dodać —
        // niepasujące (inna rzadkość, StatTrak / zwykłe, noże) są ukryte. GridLayoutGroup pomija ukryte kafelki.
        foreach (InventoryCard card in inventoryCards)
        {
            bool selected = (contractMode && contract.Contains(card.item)) || (selectMode && selection.Contains(card.item));
            bool usable = !contractMode || selected || string.IsNullOrEmpty(tradeUp.WhyCannotAdd(contract, card.item));
            if (card.group.gameObject.activeSelf != usable) card.group.gameObject.SetActive(usable);
            card.outline.effectColor = selected ? SelectBlue : TileBorder;
            card.outline.effectDistance = selected ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
            card.selectedMark.SetActive(selected);
        }

        if (!contractMode || tradeUp == null) return;

        RebuildContractSlots();

        if (contract.Count == 0)
        {
            SetText(contractInfoText,
                "Wybierz z ekwipunku <b>10 przedmiotów tej samej rzadkości</b> — dostaniesz 1 przedmiot o stopień rzadszy.\n" +
                "<b>5 × Covert</b> = nóż lub rękawice.  StatTrak™ tylko ze StatTrak™.  Stan wyniku = średni float wkładu.");
        }
        else
        {
            string rarity = contract[0].baseSkin.rarity;
            string next = TradeUpManager.NextRarity(rarity);
            int required = TradeUpManager.RequiredCount(rarity);
            float avgFloat = tradeUp.GetAverageFloat(contract);
            double inputValue = contract.Sum(i => (double)i.finalPrice);

            List<TradeUpManager.Outcome> outcomes = tradeUp.GetOutcomes(contract);
            float min = float.MaxValue, max = 0f, ev = 0f;
            foreach (TradeUpManager.Outcome o in outcomes)
            {
                float price = tradeUp.GetOutcomePrice(contract, o);
                min = Mathf.Min(min, price);
                max = Mathf.Max(max, price);
                ev += price * o.chance;
            }
            if (outcomes.Count == 0) min = 0f;

            List<string> caseParts = tradeUp.GetCaseChances(contract)
                .Take(3)
                .Select(p => $"{p.Key} {(p.Value * 100f).ToString("0", Inv)}%")
                .ToList();
            string cases = string.Join("  ·  ", caseParts);
            int caseCount = tradeUp.GetCaseChances(contract).Count;
            if (caseCount > 3) cases += $"  ·  +{caseCount - 3}";

            string nextLabel = next == "Gold" ? "nóż / rękawice" : next;
            Color nextColor = GetRarityColor(next);
            SetText(contractInfoText,
                $"{contract.Count}/{required} × <color=#{ColorUtility.ToHtmlStringRGB(GetRarityColor(rarity))}>{rarity}</color>" +
                $"{(contract[0].isStatTrak ? " StatTrak™" : "")}  →  <color=#{ColorUtility.ToHtmlStringRGB(nextColor)}>{nextLabel}</color>" +
                $"      Wkład: {Money(inputValue)}      Stan wyniku: {CaseOpener.GetWearName(avgFloat)} ({avgFloat.ToString("F3", Inv)})" +
                $"      <color=#E4AE39>+{tradeUp.GetXpReward(contract)} XP</color>\n" +
                $"Szanse: {cases}\n" +
                $"Wynik: {Money(min)} – {Money(max)}   (średnio <color=#8FD166>{Money(ev)}</color>)");
        }

        bool complete = tradeUp.IsComplete(contract);
        if (signContractBtn != null) signContractBtn.interactable = complete;
        SetButtonLabel(signContractBtn, complete
            ? "PODPISZ KONTRAKT"
            : $"PODPISZ KONTRAKT\n<size=75%>{contract.Count}/{(contract.Count > 0 ? TradeUpManager.RequiredCount(contract[0].baseSkin.rarity) : 10)}</size>");
    }

    // Sloty wkładu: wypełnione (ikona + pasek rzadkości, kliknięcie usuwa) i puste
    private void RebuildContractSlots()
    {
        if (contractSlots == null) return;
        for (int i = contractSlots.childCount - 1; i >= 0; i--) Destroy(contractSlots.GetChild(i).gameObject);

        int required = contract.Count > 0 ? TradeUpManager.RequiredCount(contract[0].baseSkin.rarity) : 10;
        contract.Sort((a, b) => b.finalPrice.CompareTo(a.finalPrice)); // sloty kontraktu od najdroższego
        for (int i = 0; i < required; i++)
        {
            GameObject slot = NewUIObject("Slot", contractSlots);
            slot.AddComponent<LayoutElement>().preferredWidth = 110f;
            Image bg = slot.AddComponent<Image>();

            if (i >= contract.Count)
            {
                bg.color = new Color(1f, 1f, 1f, 0.05f);
                TMP_Text plus = CreateText("Plus", slot.transform, 40, TextAlignmentOptions.Center);
                Stretch(plus.rectTransform, Vector2.zero, Vector2.one);
                plus.text = "+";
                plus.color = new Color(1f, 1f, 1f, 0.25f);
                continue;
            }

            DroppedItem item = contract[i];
            bg.sprite = tileSprite;
            bg.color = Color.white;
            Button b = slot.AddComponent<Button>();
            b.targetGraphic = bg;
            b.onClick.AddListener(() =>
            {
                contract.Remove(item);
                RefreshContract();
            });

            Image icon = NewUIObject("Icon", slot.transform).AddComponent<Image>();
            Stretch(icon.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.94f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            LoadSkinSprite(item.baseSkin, icon);

            Image bar = NewUIObject("RarityBar", slot.transform).AddComponent<Image>();
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(1f, 0f);
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, 4f);
            bar.color = GetRarityColor(item.baseSkin.rarity);
            bar.raycastTarget = false;
        }
    }

    private void OnSignContract()
    {
        DroppedItem result = tradeUp.SignContract(new List<DroppedItem>(contract), out string error);
        if (result == null)
        {
            ShowToast(error, ErrorRed);
            return;
        }
        contract.Clear();
        RefreshContract();
        AudioManager.Sfx(Sound.Contract);
        if (AudioManager.Instance != null) AudioManager.Instance.Reveal(result.baseSkin.rarity);
        ShowReward(result, false, "KONTRAKT");
    }

    private void OnSellAll()
    {
        if (selectMode)
        {
            if (selection.Count < 2) return;
            int sold = selection.Count;
            double earned = inventory.SellItems(new List<DroppedItem>(selection));
            ShowToast($"Sprzedano {sold} przedmiotów za {Money(earned)}", MoneyGreen);
            ToggleSelectMode(); // po sprzedaży wychodzimy z zaznaczania
            return;
        }

        double total = inventory.GetTotalValue();
        inventory.SellAll();
        ShowToast($"Sprzedano wszystko za {Money(total)}", MoneyGreen);
    }

    // Kafelek przedmiotu: szary gradient z obrazkiem, pasek rzadkości pod obrazkiem, a pod nim
    // nazwa broni (pogrubiona) i nazwa skina. Cena i stan w rogach obrazka. Kliknięcie = podgląd z opcją sprzedaży.
    private InventoryCard CreateSkinCard(DroppedItem item, RectTransform parent, Action<DroppedItem> onClick)
    {
        Color rarity = GetRarityColor(item.baseSkin.rarity);
        const float textFraction = 0.26f;

        GameObject card = NewUIObject("SkinCard", parent);
        Image hit = card.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        CanvasGroup group = card.AddComponent<CanvasGroup>();

        Image tile = CreateTileArea(card.transform, textFraction, out Outline outline);
        Button cardBtn = card.AddComponent<Button>();
        cardBtn.targetGraphic = tile;
        cardBtn.onClick.AddListener(() => onClick(item));

        Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.92f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        LoadSkinSprite(item.baseSkin, icon);

        TMP_Text wearText = CreateText("Wear", tile.transform, 15, TextAlignmentOptions.TopLeft);
        Stretch(wearText.rectTransform, new Vector2(0f, 0.75f), new Vector2(0.6f, 1f), new Vector2(7f, 0f), new Vector2(0f, -5f));
        wearText.text = (item.isStatTrak ? "<color=#CF6A32>ST™</color>  " : "") + ShortWear(item.wear);
        wearText.color = SubText;
        wearText.fontStyle = FontStyles.Bold;

        TMP_Text priceText = CreateText("Price", tile.transform, 17, TextAlignmentOptions.BottomRight);
        Stretch(priceText.rectTransform, new Vector2(0.4f, 0f), new Vector2(1f, 0.25f), Vector2.zero, new Vector2(-7f, 0f));
        priceText.rectTransform.offsetMin = new Vector2(0f, 9f);
        priceText.text = Money(item.finalPrice);
        priceText.color = MoneyGreen;
        priceText.fontStyle = FontStyles.Bold;

        // Pasek rzadkości na dole obrazka
        Image bar = NewUIObject("RarityBar", tile.transform).AddComponent<Image>();
        bar.rectTransform.anchorMin = new Vector2(0f, 0f);
        bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.anchoredPosition = Vector2.zero;
        bar.rectTransform.sizeDelta = new Vector2(0f, 5f);
        bar.color = rarity;
        bar.raycastTarget = false;

        SplitSkinName(item.baseSkin.name, out string weapon, out string skin);

        TMP_Text weaponText = CreateText("Weapon", card.transform, 17, TextAlignmentOptions.TopLeft);
        Stretch(weaponText.rectTransform, new Vector2(0f, textFraction * 0.5f), new Vector2(1f, textFraction), new Vector2(2f, 0f), new Vector2(-2f, -3f));
        weaponText.text = weapon;
        weaponText.fontStyle = FontStyles.Bold;
        weaponText.textWrappingMode = TextWrappingModes.NoWrap;
        weaponText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text skinText = CreateText("Skin", card.transform, 16, TextAlignmentOptions.TopLeft);
        Stretch(skinText.rectTransform, Vector2.zero, new Vector2(1f, textFraction * 0.5f), new Vector2(2f, 0f), new Vector2(-2f, 0f));
        skinText.text = skin;
        skinText.color = SubText;
        skinText.textWrappingMode = TextWrappingModes.NoWrap;
        skinText.overflowMode = TextOverflowModes.Ellipsis;

        // Znacznik "w kontrakcie"
        Image mark = NewUIObject("ContractMark", tile.transform).AddComponent<Image>();
        mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(1f, 1f);
        mark.rectTransform.pivot = new Vector2(1f, 1f);
        mark.rectTransform.anchoredPosition = new Vector2(-6f, -6f);
        mark.rectTransform.sizeDelta = new Vector2(22f, 22f); // niebieska kropka (bez znaku ✓ — może go brakować w czcionce)
        mark.sprite = cardSprite;
        mark.type = Image.Type.Sliced;
        mark.pixelsPerUnitMultiplier = 6f;
        mark.color = SelectBlue;
        mark.raycastTarget = false;
        mark.gameObject.SetActive(false);

        return new InventoryCard { item = item, group = group, outline = outline, selectedMark = mark.gameObject };
    }

    // "AK-47 | Redline" -> "AK-47" + "Redline"
    private static void SplitSkinName(string fullName, out string weapon, out string skin)
    {
        int bar = fullName.IndexOf('|');
        if (bar < 0) { weapon = fullName; skin = ""; return; }
        weapon = fullName.Substring(0, bar).Trim();
        skin = fullName.Substring(bar + 1).Trim();
    }

    private static string ShortWear(string wear)
    {
        switch (wear)
        {
            case "Factory New": return "FN";
            case "Minimal Wear": return "MW";
            case "Field-Tested": return "FT";
            case "Well-Worn": return "WW";
            case "Battle-Scarred": return "BS";
            default: return "";
        }
    }

    // ---------------------------------------------------------------- panel Minigry (Upgrader)

    private float SelectedMultiplierValue =>
        upgrader != null && upgrader.multipliers.Length > 0
            ? upgrader.multipliers[Mathf.Clamp(selectedMultiplier, 0, upgrader.multipliers.Length - 1)]
            : 2f;

    private void OnBetButton(int op)
    {
        double min = upgrader != null ? upgrader.minBet : 0.10;
        switch (op)
        {
            case 0: betAmount = min; break;
            case 1: betAmount = betAmount / 2.0; break;
            case 2: betAmount = betAmount * 2.0; break;
            case 3: betAmount = Math.Floor(economy.credits * 100.0) / 100.0; break;
        }
        betAmount = Math.Max(min, Math.Round(betAmount, 2));
        RefreshUpgraderInfo();
    }

    private void SelectMultiplier(int index)
    {
        if (isSpinning || upgrader == null) return;
        selectedMultiplier = Mathf.Clamp(index, 0, upgrader.multipliers.Length - 1);

        for (int i = 0; i < multiplierButtons.Length; i++)
        {
            if (multiplierButtons[i] == null) continue;
            if (i < upgrader.multipliers.Length)
                SetButtonLabel(multiplierButtons[i], $"x{upgrader.multipliers[i].ToString("0.0#", Inv)}");
            SetSelected(multiplierButtons[i], i == selectedMultiplier);
        }

        if (wheelPointer != null) wheelPointer.localEulerAngles = Vector3.zero;
        if (skinMode) RecomputeTargets();
        RefreshUpgraderInfo();
    }

    private void RefreshUpgraderInfo()
    {
        if (upgrader == null) return;
        // W trakcie kręcenia szansa i cel zostają takie, jak przy starcie (wkład jest już zabrany z ekwipunku)
        if (isSpinning) return;

        if (skinMode)
        {
            RefreshSkinUpgraderInfo();
            return;
        }

        float chance = upgrader.GetWinChance(SelectedMultiplierValue);
        if (chanceFill != null && !isSpinning) chanceFill.fillAmount = chance;
        SetText(betText, Money(betAmount));
        SetText(chanceText, $"{(chance * 100f).ToString("F2", Inv)}%");
        SetText(upgraderInfoText,
            $"Szansa: {(chance * 100f).ToString("F2", Inv)}%     Wygrana: {Money(betAmount * SelectedMultiplierValue)}");
        if (spinBtn != null) spinBtn.interactable = !isSpinning && economy.credits >= betAmount;
    }

    private void OnSpin()
    {
        if (isSpinning) return;
        if (skinMode)
        {
            OnSpinSkins();
            return;
        }

        UpgradeResult result = upgrader.Play(betAmount, SelectedMultiplierValue);
        if (result == null)
        {
            ShowToast("Za mało kredytów na taką stawkę!", ErrorRed);
            return;
        }

        pendingPayout = result.payout;
        StartCoroutine(SpinRoutine(result.roll, result.winChance, () =>
        {
            pendingPayout = 0;
            SetUpgraderResult(result.won ? $"WYGRANA! +{Money(result.payout)}" : $"PRZEGRANA  -{Money(result.bet)}", result.won);
        }));
    }

    private void SetUpgraderResult(string text, bool won)
    {
        AudioManager.Sfx(won ? Sound.Win : Sound.Lose);
        if (upgraderResultText == null) return;
        upgraderResultText.text = text;
        upgraderResultText.color = won ? MoneyGreen : ErrorRed;
    }

    // Wspólna animacja koła: wskazówka obraca się zgodnie z ruchem wskazówek zegara i ląduje na pozycji rzutu
    private IEnumerator SpinRoutine(float roll, float winChance, Action onFinished)
    {
        isSpinning = true;
        SetUpgraderControlsInteractable(false);
        SetText(upgraderResultText, "");
        if (chanceFill != null) chanceFill.fillAmount = winChance;

        float startAngle = wheelPointer != null ? -Mathf.Repeat(-wheelPointer.localEulerAngles.z, 360f) : 0f;
        float endAngle = -(360f * 5f + roll * 360f);
        const float duration = 2.8f;

        int lastSegment = int.MinValue;
        for (float t = 0f; t < duration; t += AnimDelta)
        {
            float k = 1f - Mathf.Pow(1f - t / duration, 3f); // ease-out cubic
            float angle = Mathf.Lerp(startAngle, endAngle, k);
            if (wheelPointer != null) wheelPointer.localEulerAngles = new Vector3(0f, 0f, angle);
            int segment = Mathf.FloorToInt(angle / 15f); // tik co 15° — zwalnia razem z kołem
            if (segment != lastSegment)
            {
                if (lastSegment != int.MinValue && AudioManager.Instance != null) AudioManager.Instance.Tick(Sound.WheelTick);
                lastSegment = segment;
            }
            yield return null;
        }
        if (wheelPointer != null) wheelPointer.localEulerAngles = new Vector3(0f, 0f, endAngle);

        isSpinning = false;
        SetUpgraderControlsInteractable(true);
        onFinished?.Invoke();
        RefreshHud();
        RefreshUpgraderInfo();
    }

    private void SetUpgraderControlsInteractable(bool value)
    {
        foreach (Button b in betButtons) if (b != null) b.interactable = value;
        foreach (Button b in multiplierButtons) if (b != null) b.interactable = value;
        if (spinBtn != null) spinBtn.interactable = value;
        if (creditModeBtn != null) creditModeBtn.interactable = value;
        if (skinModeBtn != null) skinModeBtn.interactable = value;
        if (pickSkinsBtn != null) pickSkinsBtn.interactable = value;
        if (targetPrevBtn != null) targetPrevBtn.interactable = value;
        if (targetNextBtn != null) targetNextBtn.interactable = value;
    }

    // ---------------------------------------------------------------- Upgrader: tryb skinów

    private bool skinMode;
    private readonly List<DroppedItem> upgradeBet = new List<DroppedItem>();
    private List<UpgradeTarget> upgradeTargets = new List<UpgradeTarget>();
    private int targetIndex;
    private readonly List<InventoryCard> pickerCards = new List<InventoryCard>();

    private double UpgradeBetValue => Math.Round(upgradeBet.Sum(i => (double)i.finalPrice), 2);
    private UpgradeTarget CurrentTarget =>
        upgradeTargets.Count > 0 ? upgradeTargets[Mathf.Clamp(targetIndex, 0, upgradeTargets.Count - 1)] : null;

    private void SetUpgraderMode(bool skins)
    {
        if (isSpinning) return;
        skinMode = skins;
        SetSelected(creditModeBtn, !skins);
        SetSelected(skinModeBtn, skins);
        if (creditBetGroup != null) creditBetGroup.SetActive(!skins);
        if (skinBetGroup != null) skinBetGroup.SetActive(skins);
        if (targetCard != null) targetCard.SetActive(skins);
        LayoutWheel(skins);
        SetText(upgraderResultText, "");
        if (skins) RecomputeTargets();
        RefreshUpgraderInfo();
    }

    private void LayoutWheel(bool skins)
    {
        RectTransform wheel = wheelPointer != null ? wheelPointer.parent as RectTransform : null;
        if (wheel == null) return;
        if (!skinWheelPositionStored)
        {
            skinWheelPosition = wheel.anchoredPosition; // pozycja z SceneSetup = układ dla trybu skinów
            skinWheelPositionStored = true;
        }
        wheel.anchoredPosition = skins ? skinWheelPosition : creditWheelPosition;
        wheel.localScale = Vector3.one * (skins ? 1f : creditWheelScale);
    }

    // Propozycje celu przeliczane tylko przy zmianie wkładu / mnożnika (nie co klatkę)
    private void RecomputeTargets()
    {
        upgradeTargets = upgradeBet.Count > 0 && upgrader != null
            ? upgrader.GetTargetSuggestions(UpgradeBetValue, SelectedMultiplierValue)
            : new List<UpgradeTarget>();

        // Domyślnie przedmiot najbliższy wartości wkład x mnożnik
        double wanted = UpgradeBetValue * SelectedMultiplierValue;
        targetIndex = 0;
        for (int i = 1; i < upgradeTargets.Count; i++)
        {
            if (Math.Abs(upgradeTargets[i].price - wanted) < Math.Abs(upgradeTargets[targetIndex].price - wanted)) targetIndex = i;
        }
        RefreshTargetCard();
        RefreshUpgraderInfo();
    }

    private void CycleTarget(int delta)
    {
        if (upgradeTargets.Count == 0) return;
        targetIndex = (targetIndex + delta + upgradeTargets.Count) % upgradeTargets.Count;
        RefreshTargetCard();
        RefreshUpgraderInfo();
    }

    private void RefreshTargetCard()
    {
        UpgradeTarget t = CurrentTarget;
        if (targetImage != null) targetImage.enabled = false;
        bool many = upgradeTargets.Count > 1;
        if (targetPrevBtn != null) targetPrevBtn.gameObject.SetActive(many);
        if (targetNextBtn != null) targetNextBtn.gameObject.SetActive(many);

        if (t == null)
        {
            SetText(targetNameText, upgradeBet.Count == 0
                ? "<color=#AEB8C9>Wybierz skiny,\na gra zaproponuje\nprzedmiot do wygrania</color>"
                : "<color=#AEB8C9>Brak przedmiotu\nw tej cenie</color>");
            SetText(targetPriceText, "");
            if (targetRarityBar != null) targetRarityBar.color = new Color(1f, 1f, 1f, 0.1f);
            return;
        }

        SplitSkinName(t.skin.name, out string weapon, out string skin);
        SetText(targetNameText,
            (t.statTrak ? "<color=#CF6A32>StatTrak™</color>\n" : "") +
            $"<b>{weapon}</b>\n<color=#B8BFC9>{skin}</color>\n<size=80%><color=#AEB8C9>{t.wear}</color></size>");
        SetText(targetPriceText, $"{Money(t.price)}   <size=70%><color=#AEB8C9>{targetIndex + 1}/{upgradeTargets.Count}</color></size>");
        if (targetRarityBar != null) targetRarityBar.color = GetRarityColor(t.skin.rarity);
        if (targetImage != null && market != null)
        {
            market.GetSkinSprite(t.skin, sprite =>
            {
                // Gracz mógł w międzyczasie przełączyć cel — pokazujemy tylko obrazek aktualnego
                if (targetImage == null || sprite == null || CurrentTarget != t) return;
                targetImage.sprite = sprite;
                targetImage.enabled = true;
            });
        }
    }

    private void RefreshSkinUpgraderInfo()
    {
        double betValue = UpgradeBetValue;
        UpgradeTarget t = CurrentTarget;
        float chance = t != null ? upgrader.GetSkinWinChance(betValue, t.price) : 0f;

        if (chanceFill != null && !isSpinning) chanceFill.fillAmount = chance;
        SetText(chanceText, $"{(chance * 100f).ToString("F2", Inv)}%");
        SetText(skinBetText, upgradeBet.Count == 0
            ? "<color=#AEB8C9>nie wybrano skinów</color>"
            : $"{upgradeBet.Count} szt.  —  {Money(betValue)}");
        SetText(upgraderInfoText, t == null
            ? $"Cel ≈ wartość skinów × x{SelectedMultiplierValue.ToString("0.0#", Inv)}"
            : $"Wkład {Money(betValue)}  →  cel {Money(t.price)}  (x{(t.price / betValue).ToString("0.00", Inv)})     Szansa: {(chance * 100f).ToString("F2", Inv)}%");
        if (spinBtn != null) spinBtn.interactable = !isSpinning && t != null && upgradeBet.Count > 0;
    }

    private void OnSpinSkins()
    {
        UpgradeTarget target = CurrentTarget;
        isSpinning = true; // cel ma zostać na ekranie, gdy ekwipunek odświeży się po zabraniu wkładu
        SkinUpgradeResult result = upgrader.PlaySkins(new List<DroppedItem>(upgradeBet), target, out string error);
        isSpinning = false;
        if (result == null)
        {
            ShowToast(error, ErrorRed);
            return;
        }

        upgradeBet.Clear();
        StartCoroutine(SpinRoutine(result.roll, result.winChance, () =>
        {
            SetUpgraderResult(result.won ? $"WYGRANA! {target.skin.name}" : $"PRZEGRANA  -{Money(result.betValue)}", result.won);
            RecomputeTargets();
            if (result.won) ShowReward(result.reward, false, "UPGRADE UDANY!");
        }));
    }

    // ---- okienko wyboru skinów (kafelki jak w ekwipunku, klik = zaznacz / odznacz)

    // Okienko wyboru skinów — wspólne dla Upgradera i Crasha: zaznaczenie trafia do podanej listy,
    // po zamknięciu wołane jest onClosed
    private List<DroppedItem> pickerSelection = new List<DroppedItem>();
    private int pickerMax = 10;
    private Action pickerClosed;

    private void OpenSkinPicker(List<DroppedItem> selection, int maxItems, Action onClosed)
    {
        // W trakcie odliczania Jackpota można dorzucać skiny — tam blokuje tylko samo losowanie
        bool jackpotCountdown = jackpot != null && jackpot.IsActive && !jackpotAnimating;
        if ((MinigameBusy && !jackpotCountdown) || skinPickerPopup == null || skinPickerGrid == null) return;
        pickerSelection = selection;
        pickerMax = maxItems;
        pickerClosed = onClosed;
        if (inventory.playerInventory.Count == 0)
        {
            ShowToast("Ekwipunek jest pusty", ErrorRed);
            return;
        }

        ClearSkinPickerGrid();
        foreach (DroppedItem item in inventory.playerInventory.OrderByDescending(i => i.finalPrice))
        {
            pickerCards.Add(CreateSkinCard(item, skinPickerGrid, TogglePickerItem));
        }

        skinPickerPopup.SetActive(true);
        skinPickerPopup.transform.SetAsLastSibling();
        RefreshSkinPicker();
    }

    private void TogglePickerItem(DroppedItem item)
    {
        if (!pickerSelection.Remove(item))
        {
            if (pickerSelection.Count >= pickerMax)
            {
                ShowToast($"Maksymalnie {pickerMax} skinów naraz", ErrorRed);
                return;
            }
            pickerSelection.Add(item);
        }
        RefreshSkinPicker();
    }

    private void RefreshSkinPicker()
    {
        foreach (InventoryCard card in pickerCards)
        {
            bool selected = pickerSelection.Contains(card.item);
            card.outline.effectColor = selected ? SelectBlue : TileBorder;
            card.outline.effectDistance = selected ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
            if (card.selectedMark != null) card.selectedMark.SetActive(selected);
        }
        SetText(skinPickerInfoText,
            $"Wybrano {pickerSelection.Count}/{pickerMax}   —   wartość wkładu: <color=#8FD166>{Money(SumValue(pickerSelection))}</color>");
    }

    private void CloseSkinPicker()
    {
        if (skinPickerPopup != null) skinPickerPopup.SetActive(false);
        ClearSkinPickerGrid();
        pickerClosed?.Invoke();
    }

    private static double SumValue(List<DroppedItem> items) => Math.Round(items.Sum(i => (double)i.finalPrice), 2);

    private void ClearSkinPickerGrid()
    {
        pickerCards.Clear();
        if (skinPickerGrid == null) return;
        for (int i = skinPickerGrid.childCount - 1; i >= 0; i--) Destroy(skinPickerGrid.GetChild(i).gameObject);
    }

    // ---------------------------------------------------------------- pomocnicze

    public void ShowToast(string message, Color color, float duration = 1.8f)
    {
        if (toastText == null || string.IsNullOrEmpty(message)) return;
        if (color == ErrorRed) AudioManager.Sfx(Sound.Error);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message, color, duration));
    }

    private IEnumerator ToastRoutine(string message, Color color, float duration)
    {
        // Ramka nad wszystkim (także nad okienkami); bez ramki — sam tekst jak dawniej
        GameObject root = toastGroup != null ? toastGroup.gameObject : toastText.gameObject;
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        toastText.text = message;
        toastText.color = color;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float alpha = t < duration - 0.5f ? 1f : 1f - (t - (duration - 0.5f)) / 0.5f;
            if (toastGroup != null) toastGroup.alpha = alpha;
            else toastText.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }
        root.SetActive(false);
    }

    private IEnumerator Punch(Transform target)
    {
        const float duration = 0.12f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float s = 1f - 0.06f * Mathf.Sin(t / duration * Mathf.PI);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    // highRes: najpierw pokazujemy ikonę 256 px z dysku, a potem podmieniamy ją na pełną rozdzielczość
    private void LoadSkinSprite(WeaponSkin skin, Image target, bool highRes = false)
    {
        if (market == null || skin == null) return;
        Sprite hd = null;
        market.GetSkinSprite(skin, sprite =>
        {
            // Kafelek mógł zostać zniszczony zanim obrazek się pobrał
            if (target == null || sprite == null || hd != null) return;
            target.sprite = sprite;
            target.enabled = true;
        });
        if (!highRes) return;
        market.GetSkinSprite(skin, sprite =>
        {
            if (target == null || sprite == null || lastReward == null || lastReward.baseSkin != skin) return;
            hd = sprite;
            target.sprite = sprite;
            target.enabled = true;
        }, true);
    }

    public static string Money(double value)
    {
        return "$" + value.ToString("N2", Inv);
    }

    // Saldo: 2 miejsca po przecinku, zaokrąglone W DÓŁ — żeby nie pokazywać $3.00, gdy gracz ma $2.996
    // i nie stać go na coś za $3.00. Faktyczna wartość (double) się nie zmienia, to tylko wyświetlanie.
    public static string MoneyBalance(double value)
    {
        return "$" + (Math.Floor(value * 100.0 + 1e-6) / 100.0).ToString("N2", Inv);
    }

    // Małe kwoty (zarobek za klik / bota na sekundę) — 3-4 miejsca po przecinku
    public static string Fine(double value)
    {
        return "$" + value.ToString("0.000#", Inv);
    }

    // Oficjalna paleta rzadkości CS2
    private static readonly string[] RarityOrder = { "Consumer", "Industrial", "Mil-Spec", "Restricted", "Classified", "Covert", "Gold" };

    // Naklejki / naszywki / przypinki mają własne nazwy rzadkości (te same progi i kolory co broń)
    public static string RarityLabel(WeaponSkin skin)
    {
        if (skin == null) return "";
        if (!skin.noWear) return skin.rarity == "Gold" ? "Rzadki przedmiot" : skin.rarity;
        switch (skin.rarity)
        {
            case "Mil-Spec": return "High Grade";
            case "Restricted": return "Remarkable";
            case "Classified": return "Exotic";
            case "Covert": return "Extraordinary";
            default: return skin.rarity;
        }
    }

    public static Color GetRarityColor(string rarity)
    {
        switch (rarity)
        {
            case "Consumer": return Hex("B0C3D9");
            case "Industrial": return Hex("5E98D9");
            case "Mil-Spec": return Hex("4B69FF");
            case "Restricted": return Hex("8847FF");
            case "Classified": return Hex("D32CE6");
            case "Covert": return Hex("EB4B4B");
            case "Gold": return Hex("E4AE39");
            default: return Color.gray;
        }
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    // Zaznaczony przycisk (zakładka / mnożnik): jaśniejsze tło + złoty napis
    private void SetSelected(Button button, bool selected)
    {
        if (button == null) return;
        if (button.targetGraphic != null) button.targetGraphic.color = selected ? tabActiveColor : tabNormalColor;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.color = selected ? labelActiveColor : labelNormalColor;
    }

    private static void Hook(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void SetText(TMP_Text target, string value)
    {
        if (target != null && target.text != value) target.text = value;
    }

    private static void SetButtonLabel(Button button, string value)
    {
        if (button == null) return;
        SetText(button.GetComponentInChildren<TMP_Text>(true), value);
    }

    private static GameObject NewUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    private TMP_Text CreateText(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI text = NewUIObject(name, parent).AddComponent<TextMeshProUGUI>();
        if (uiFont != null) text.font = uiFont;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
    {
        Stretch(rt, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
    }

    private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }
}
