using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Łączy UI sceny z logiką gry. Referencje ustawia narzędzie Tools > Case Clicker > Setup Scene
// (Assets/Editor/SceneSetup.cs). Przyciski są podpinane w kodzie (Awake), nie w Inspektorze.
public class UIManager : MonoBehaviour
{
    [Header("Managery")]
    public EconomyManager economy;
    public CaseOpener caseOpener;
    public InventoryAndSaveManager inventory;
    public DatabaseManager database;
    public SteamMarketManager market;
    public UpgraderManager upgrader;

    [Header("Zakładki (kolejność: Zarabiaj, Skrzynki, Ekwipunek, Minigry, Sklep)")]
    public GameObject[] panels;
    public Button[] tabButtons;
    public Color tabNormalColor = new Color(0.145f, 0.176f, 0.22f, 1f);
    public Color tabActiveColor = new Color(0.23f, 0.27f, 0.34f, 1f);
    public Color labelNormalColor = new Color(0.93f, 0.94f, 0.96f, 1f);
    public Color labelActiveColor = new Color(0.89f, 0.68f, 0.22f, 1f); // złoty akcent

    [Header("Górny HUD")]
    public TMP_Text creditsText;
    public TMP_Text keysText;
    public TMP_Text comboText;
    public Slider feverSlider;
    public TMP_Text feverLabel;
    public Image feverFill;
    public TMP_Text toastText;

    [Header("Panel: Zarabiaj")]
    public Button clickAreaBtn;
    public Button upgradeClickBtn;
    public Button buyBotBtn;
    public TMP_Text clickInfoText;

    [Header("Panel: Skrzynki")]
    public TMP_Text caseTitleText;
    public TMP_Text casePriceText;
    public Image caseImage;
    public Button openCaseBtn;
    public Button openCaseKeyBtn;
    public Button prevCaseBtn;
    public Button nextCaseBtn;

    [Header("Okienko dropu")]
    public GameObject rewardPopup;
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
    public Button sellAllBtn;
    public Sprite cardSprite; // zaokrąglone tło kafelka (UISprite)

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

    [Header("Panel: Sklep")]
    public Button[] shopButtons;
    public TMP_Text shopInfoText;

    private int currentTab = -1;
    private int currentCaseIndex;
    private DroppedItem lastReward;

    private double betAmount = 1.0;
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

    // ---------------------------------------------------------------- cykl życia

    void Awake()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            int index = i;
            if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => ShowTab(index));
        }

        Hook(clickAreaBtn, OnClickArea);
        Hook(upgradeClickBtn, () => { if (!economy.BuyClickUpgrade()) ShowToast("Za mało środków na ulepszenie!", ErrorRed); });
        Hook(buyBotBtn, () => { if (!economy.BuyBotUpgrade()) ShowToast("Za mało środków na bota!", ErrorRed); });

        Hook(openCaseBtn, () => OnOpenCase(false));
        Hook(openCaseKeyBtn, () => OnOpenCase(true));
        Hook(prevCaseBtn, () => ChangeCase(-1));
        Hook(nextCaseBtn, () => ChangeCase(1));

        Hook(rewardSellBtn, OnRewardSell);
        Hook(rewardKeepBtn, HideReward);

        Hook(sellAllBtn, OnSellAll);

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

        foreach (Button b in shopButtons)
        {
            if (b != null) b.interactable = false; // do czasu integracji AdMob / Unity IAP
        }
    }

    void Start()
    {
        if (inventory != null) inventory.OnInventoryChanged += RefreshInventory;

        if (rewardPopup != null) rewardPopup.SetActive(false);
        if (toastText != null) toastText.gameObject.SetActive(false);
        if (shopInfoText != null)
            shopInfoText.text = "Reklamy z nagrodą (AdMob) i pakiety (Unity IAP) zostaną podpięte w kolejnym etapie.";

        ShowTab(0);
        RefreshCase();
        RefreshInventory();
        SelectMultiplier(selectedMultiplier);
        RefreshHud();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnInventoryChanged -= RefreshInventory;
    }

    void Update()
    {
        // Odświeżanie tekstów 10x na sekundę zamiast co klatkę — mniej śmieci dla GC na telefonie
        hudTimer -= Time.unscaledDeltaTime;
        if (hudTimer > 0f) return;
        hudTimer = 0.1f;

        RefreshHud();
        RefreshClickerButtons();
        if (currentTab == 1) RefreshCaseButtons();
        if (currentTab == 3) RefreshUpgraderInfo();
    }

    // ---------------------------------------------------------------- zakładki

    public void ShowTab(int index)
    {
        if (isSpinning && index != 3) return; // nie zamykamy Upgradera w trakcie kręcenia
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

        if (index == 1) RefreshCase();
        if (index == 3) RefreshUpgraderInfo();
    }

    // ---------------------------------------------------------------- HUD

    private void RefreshHud()
    {
        if (economy == null) return;

        SetText(creditsText, Money(economy.credits - pendingPayout));
        SetText(keysText, $"KLUCZE: {economy.premiumKeys}");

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
                SetText(feverLabel, $"RUSH B! x5   {economy.feverTimer.ToString("F1", Inv)}s");
                if (feverFill != null) feverFill.color = FeverRed;
            }
            else
            {
                feverSlider.value = (float)economy.feverProgress / economy.clicksToTriggerFever;
                SetText(feverLabel, $"RUSH B   {economy.feverProgress}/{economy.clicksToTriggerFever}");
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

    private void RefreshClickerButtons()
    {
        double clickCost = economy.GetClickUpgradeCost();
        double botCost = economy.GetBotUpgradeCost();

        SetButtonLabel(upgradeClickBtn, $"ULEPSZ KLIK  (Lv {economy.clickUpgradeLevel})\n<size=80%>{Money(clickCost)}</size>");
        SetButtonLabel(buyBotBtn, $"KUP BOTA  (Lv {economy.botLevel})\n<size=80%>{Money(botCost)}</size>");
        if (upgradeClickBtn != null) upgradeClickBtn.interactable = economy.credits >= clickCost;
        if (buyBotBtn != null) buyBotBtn.interactable = economy.credits >= botCost;

        SetText(clickInfoText,
            $"{Money(economy.GetClickValue())} / klik     |     Boty: {Money(economy.GetCurrentPassiveIncome())} / s");
    }

    // ---------------------------------------------------------------- panel Skrzynki

    private List<WeaponCase> Cases =>
        database != null && database.loadedDatabase != null ? database.loadedDatabase.cases : null;

    private WeaponCase CurrentCase
    {
        get
        {
            List<WeaponCase> cases = Cases;
            if (cases == null || cases.Count == 0) return null;
            currentCaseIndex = Mathf.Clamp(currentCaseIndex, 0, cases.Count - 1);
            return cases[currentCaseIndex];
        }
    }

    private void ChangeCase(int delta)
    {
        List<WeaponCase> cases = Cases;
        if (cases == null || cases.Count == 0) return;
        currentCaseIndex = (currentCaseIndex + delta + cases.Count) % cases.Count;
        RefreshCase();
    }

    private void RefreshCase()
    {
        WeaponCase c = CurrentCase;
        if (c == null)
        {
            SetText(caseTitleText, "Brak skrzynek w bazie");
            SetText(casePriceText, "");
            return;
        }

        SetText(caseTitleText, c.name);
        SetText(casePriceText, $"Cena: {Money(c.unlockCost)}   lub   1 klucz premium");

        bool multipleCases = Cases.Count > 1;
        if (prevCaseBtn != null) prevCaseBtn.gameObject.SetActive(multipleCases);
        if (nextCaseBtn != null) nextCaseBtn.gameObject.SetActive(multipleCases);

        // Bez obrazka (brak imageUrl w items_db.json) ukrywamy pusty biały prostokąt
        if (caseImage != null) caseImage.enabled = false;
        if (caseImage != null && market != null && !string.IsNullOrEmpty(c.imageUrl))
        {
            string caseId = c.id;
            market.GetSprite(caseId, c.imageUrl, sprite =>
            {
                if (caseImage != null && sprite != null && CurrentCase != null && CurrentCase.id == caseId)
                {
                    caseImage.sprite = sprite;
                    caseImage.enabled = true;
                }
            });
        }

        RefreshCaseButtons();
    }

    private void RefreshCaseButtons()
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;
        if (openCaseBtn != null) openCaseBtn.interactable = economy.credits >= c.unlockCost;
        if (openCaseKeyBtn != null) openCaseKeyBtn.interactable = economy.premiumKeys > 0;
        SetButtonLabel(openCaseBtn, $"OTWÓRZ  {Money(c.unlockCost)}");
        SetButtonLabel(openCaseKeyBtn, $"OTWÓRZ KLUCZEM  ({economy.premiumKeys})");
    }

    private void OnOpenCase(bool useKey)
    {
        WeaponCase c = CurrentCase;
        if (c == null) return;

        DroppedItem reward = caseOpener.TryOpenCase(c, useKey);
        if (reward == null)
        {
            ShowToast(useKey ? "Brak kluczy premium!" : "Za mało kredytów na tę skrzynkę!", ErrorRed);
            return;
        }
        ShowReward(reward);
    }

    // ---------------------------------------------------------------- okienko dropu

    private void ShowReward(DroppedItem item)
    {
        lastReward = item;
        Color rarity = GetRarityColor(item.baseSkin.rarity);

        SetText(rewardNameText, (item.isStatTrak ? "<color=#CF6A32>StatTrak™</color> " : "") + item.baseSkin.name);
        SetText(rewardDetailsText,
            $"{item.wear}   |   Float: {item.floatValue.ToString("F4", Inv)}   |   <color=#{ColorUtility.ToHtmlStringRGB(rarity)}>{item.baseSkin.rarity}</color>");
        SetText(rewardPriceText, Money(item.finalPrice));
        SetButtonLabel(rewardSellBtn, $"SPRZEDAJ  {Money(item.finalPrice)}");

        if (rewardRarityBar != null) rewardRarityBar.color = rarity;
        if (rewardOutline != null) rewardOutline.effectColor = new Color(rarity.r, rarity.g, rarity.b, 0.8f);

        if (rewardImage != null)
        {
            rewardImage.enabled = false;
            LoadSkinSprite(item.baseSkin, rewardImage);
        }

        if (rewardPopup != null)
        {
            rewardPopup.SetActive(true);
            rewardPopup.transform.SetAsLastSibling();
        }
    }

    private void OnRewardSell()
    {
        if (lastReward != null) inventory.SellItem(lastReward);
        HideReward();
    }

    private void HideReward()
    {
        lastReward = null;
        if (rewardPopup != null) rewardPopup.SetActive(false);
    }

    // ---------------------------------------------------------------- panel Ekwipunek

    private void RefreshInventory()
    {
        if (inventory == null) return;

        int count = inventory.playerInventory.Count;
        SetText(inventorySummaryText, $"{count} szt.   |   Wartość: {Money(inventory.GetTotalValue())}");
        if (sellAllBtn != null) sellAllBtn.interactable = count > 0;

        if (inventoryGrid == null) return;
        for (int i = inventoryGrid.childCount - 1; i >= 0; i--)
        {
            Destroy(inventoryGrid.GetChild(i).gameObject);
        }

        // Najnowsze dropy na początku
        for (int i = count - 1; i >= 0; i--)
        {
            CreateSkinCard(inventory.playerInventory[i]);
        }
    }

    private void OnSellAll()
    {
        double total = inventory.GetTotalValue();
        inventory.SellAll();
        ShowToast($"Sprzedano wszystko za {Money(total)}", MoneyGreen);
    }

    // Kafelek 260x210 (rozmiar wymusza GridLayoutGroup): ciemne półprzezroczyste tło, cienka ramka
    // i poświata w kolorze rzadkości, ikona ze Steama, nazwa, cena, przycisk sprzedaży i dolny pasek rzadkości.
    private void CreateSkinCard(DroppedItem item)
    {
        Color rarity = GetRarityColor(item.baseSkin.rarity);

        GameObject card = NewUIObject("SkinCard", inventoryGrid);
        Image bg = card.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.10f, 0.125f, 0.16f, 1f);
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(rarity.r, rarity.g, rarity.b, 0.55f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Image glow = NewUIObject("Glow", card.transform).AddComponent<Image>();
        Stretch(glow.rectTransform, new Vector2(0f, 0.25f), new Vector2(1f, 1f));
        glow.color = new Color(rarity.r, rarity.g, rarity.b, 0.08f);
        glow.raycastTarget = false;

        Image icon = NewUIObject("Icon", card.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.97f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        LoadSkinSprite(item.baseSkin, icon);

        TMP_Text nameText = CreateText("Name", card.transform, 17, TextAlignmentOptions.Left);
        Stretch(nameText.rectTransform, new Vector2(0f, 0.20f), new Vector2(1f, 0.36f), new Vector2(10f, 0f), new Vector2(-10f, 0f));
        nameText.text = (item.isStatTrak ? "<color=#CF6A32>ST™</color> " : "") + item.baseSkin.name;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        TMP_Text priceText = CreateText("Price", card.transform, 20, TextAlignmentOptions.Left);
        Stretch(priceText.rectTransform, new Vector2(0f, 0.03f), new Vector2(0.55f, 0.20f), new Vector2(10f, 0f), Vector2.zero);
        priceText.text = Money(item.finalPrice);
        priceText.color = MoneyGreen;
        priceText.fontStyle = FontStyles.Bold;

        GameObject sellGo = NewUIObject("SellBtn", card.transform);
        Image sellBg = sellGo.AddComponent<Image>();
        sellBg.sprite = cardSprite;
        sellBg.type = Image.Type.Sliced;
        sellBg.pixelsPerUnitMultiplier = 3f;
        sellBg.color = new Color(0.145f, 0.176f, 0.22f, 1f);
        Button sellBtn = sellGo.AddComponent<Button>();
        Stretch(sellBg.rectTransform, new Vector2(0.56f, 0.04f), new Vector2(0.96f, 0.19f));
        TMP_Text sellLabel = CreateText("Text (TMP)", sellGo.transform, 15, TextAlignmentOptions.Center);
        Stretch(sellLabel.rectTransform, Vector2.zero, Vector2.one);
        sellLabel.text = "SPRZEDAJ";
        sellBtn.onClick.AddListener(() =>
        {
            inventory.SellItem(item);
            ShowToast($"Sprzedano za {Money(item.finalPrice)}", MoneyGreen);
        });

        Image bar = NewUIObject("RarityBar", card.transform).AddComponent<Image>();
        bar.rectTransform.anchorMin = new Vector2(0f, 0f);
        bar.rectTransform.anchorMax = new Vector2(1f, 0f);
        bar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bar.rectTransform.anchoredPosition = Vector2.zero;
        bar.rectTransform.sizeDelta = new Vector2(0f, 5f);
        bar.color = rarity;
        bar.raycastTarget = false;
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
        RefreshUpgraderInfo();
    }

    private void RefreshUpgraderInfo()
    {
        if (upgrader == null) return;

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

        UpgradeResult result = upgrader.Play(betAmount, SelectedMultiplierValue);
        if (result == null)
        {
            ShowToast("Za mało kredytów na taką stawkę!", ErrorRed);
            return;
        }

        pendingPayout = result.payout;
        StartCoroutine(SpinRoutine(result));
    }

    private IEnumerator SpinRoutine(UpgradeResult result)
    {
        isSpinning = true;
        SetUpgraderControlsInteractable(false);
        SetText(upgraderResultText, "");
        if (chanceFill != null) chanceFill.fillAmount = result.winChance;

        // Wskazówka obraca się zgodnie z ruchem wskazówek zegara (ujemny kąt Z) i ląduje na pozycji rzutu
        float startAngle = wheelPointer != null ? -Mathf.Repeat(-wheelPointer.localEulerAngles.z, 360f) : 0f;
        float endAngle = -(360f * 5f + result.roll * 360f);
        const float duration = 2.8f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / duration, 3f); // ease-out cubic
            if (wheelPointer != null) wheelPointer.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(startAngle, endAngle, k));
            yield return null;
        }
        if (wheelPointer != null) wheelPointer.localEulerAngles = new Vector3(0f, 0f, endAngle);

        pendingPayout = 0;
        if (upgraderResultText != null)
        {
            upgraderResultText.text = result.won ? $"WYGRANA! +{Money(result.payout)}" : $"PRZEGRANA  -{Money(result.bet)}";
            upgraderResultText.color = result.won ? MoneyGreen : ErrorRed;
        }

        isSpinning = false;
        SetUpgraderControlsInteractable(true);
        RefreshHud();
        RefreshUpgraderInfo();
    }

    private void SetUpgraderControlsInteractable(bool value)
    {
        foreach (Button b in betButtons) if (b != null) b.interactable = value;
        foreach (Button b in multiplierButtons) if (b != null) b.interactable = value;
        if (spinBtn != null) spinBtn.interactable = value;
    }

    // ---------------------------------------------------------------- pomocnicze

    public void ShowToast(string message, Color color)
    {
        if (toastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message, color));
    }

    private IEnumerator ToastRoutine(string message, Color color)
    {
        toastText.gameObject.SetActive(true);
        toastText.transform.SetAsLastSibling();
        toastText.text = message;
        for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
        {
            float alpha = t < 1.3f ? 1f : 1f - (t - 1.3f) / 0.5f;
            toastText.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }
        toastText.gameObject.SetActive(false);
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

    private void LoadSkinSprite(WeaponSkin skin, Image target)
    {
        if (market == null || skin == null) return;
        market.GetSkinSprite(skin, sprite =>
        {
            // Kafelek mógł zostać zniszczony zanim obrazek się pobrał
            if (target == null || sprite == null) return;
            target.sprite = sprite;
            target.enabled = true;
        });
    }

    public static string Money(double value)
    {
        return "$" + value.ToString("N2", Inv);
    }

    // Oficjalna paleta rzadkości CS2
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

    private static TMP_Text CreateText(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI text = NewUIObject(name, parent).AddComponent<TextMeshProUGUI>();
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
