using System;
using UnityEngine;

// Waluty, klikanie (combo + Rush B), boty i koszty ulepszeń.
// Wartości balansu poniżej to domyślne wartości z kodu — Tools > Case Clicker > Setup Scene
// resetuje komponent w scenie do nich, więc balans zmieniaj tutaj, nie w Inspektorze.
public class EconomyManager : MonoBehaviour
{
    [Header("Waluty Gracza")]
    public double credits = 0.0; // Używamy double zamiast float, aby w late-game nie brakło precyzji przy milionach
    public int premiumKeys = 3;  // klucze do skrzynek (bez klucza otwarcie kosztuje keyPrice)
    public double keyPrice = 2.49; // stała cena klucza, jak w CS2

    [Header("Ulepszenia Klikania")]
    public int clickUpgradeLevel = 1;
    public double baseClickValue = 0.002;     // zarobek za klik na poziom
    public double baseClickUpgradeCost = 0.50;
    public double clickCostGrowth = 1.40;     // koszt kolejnego poziomu rośnie wykładniczo, zarobek liniowo

    [Header("Ulepszenia Pasywne (Boty)")]
    public int botLevel = 0;
    public double baseBotIncomePerSec = 0.005;
    public double baseBotUpgradeCost = 1.50;
    public double botCostGrowth = 1.35;

    [Header("Ulepszenie Szczęścia (lepsze dropy ze skrzynek)")]
    public int luckLevel = 0;
    public double[] luckUpgradeCosts = { 15.0, 60.0 }; // długość tablicy = liczba poziomów
    public int luckRequiredRank = 1;                    // Silver II
    [Tooltip("Każdy poziom mnoży szanse na wszystko lepsze niż Mil-Spec (1 + bonus * poziom)")]
    public float luckBonusPerLevel = 0.10f;

    [Header("Combo")]
    public float currentComboMultiplier = 1.0f;
    public float maxComboMultiplier = 2.0f;
    public float comboStep = 0.01f;         // 100 kliknięć z rzędu do pełnego x2
    public float comboDecayTimer = 0f;
    public float comboDecayDuration = 1.5f; // Po 1.5s bez klikania combo spada

    [Header("Fever Time (Rush B)")]
    public float feverProgress = 0f;          // naładowanie paska (w kliknięciach)
    public int clicksToTriggerFever = 80;     // Ile kliknięć odpala Rush B
    public float feverMultiplier = 3.0f;
    public bool isFeverActive = false;
    public float feverTimer = 0f;
    public float feverDuration = 10.0f;       // Czas trwania Rush B w sekundach
    [Tooltip("Po ilu sekundach bez klikania pasek zaczyna się kurczyć")]
    public float feverDecayDelay = 0.5f;
    [Tooltip("Ile 'kliknięć' na sekundę ubywa z paska, gdy gracz nie klika")]
    public float feverDecayPerSecond = 16f;
    [Tooltip("W trakcie Rush B bez klikania czas ucieka tyle razy szybciej")]
    public float feverIdleDrainMultiplier = 3f;

    // Wywoływane przy każdym kliknięciu — nasłuchują RankManager (XP) i CaseOpener (dropy skrzynek)
    public event Action OnClicked;

    private float passiveIncomeTimer = 0f;
    private float timeSinceLastClick = 999f;

    void Update()
    {
        timeSinceLastClick += Time.deltaTime;
        HandlePassiveIncome();
        HandleComboAndFever();

#if UNITY_EDITOR
        // Skróty testowe — tylko w Edytorze (w buildzie gra działa przez UI)
        if (Input.GetKeyDown(KeyCode.C)) RegisterClick(); // Klawisz C = Kliknięcie
        if (Input.GetKeyDown(KeyCode.U)) BuyClickUpgrade(); // Klawisz U = Ulepszenie kliku
        if (Input.GetKeyDown(KeyCode.B)) BuyBotUpgrade(); // Klawisz B = Zakup bota
#endif
    }

    // Wywoływane przy każdym kliknięciu w ekran/przycisk
    public double RegisterClick()
    {
        timeSinceLastClick = 0f;

        // 1. Podbijanie Combo
        comboDecayTimer = comboDecayDuration;
        currentComboMultiplier = Mathf.Min(maxComboMultiplier, currentComboMultiplier + comboStep);

        // 2. Ładowanie paska Fever Time (jeśli nie jest już aktywny)
        if (!isFeverActive)
        {
            feverProgress += 1f;
            if (feverProgress >= clicksToTriggerFever)
            {
                ActivateFeverTime();
            }
        }

        // 3. Obliczanie zarobku za klik
        double feverMult = isFeverActive ? feverMultiplier : 1.0;
        double earned = Math.Round(GetClickValue() * currentComboMultiplier * feverMult, 4);
        credits += earned;

        OnClicked?.Invoke();
        return earned;
    }

    public double GetClickValue()
    {
        return baseClickValue * clickUpgradeLevel;
    }

    private void ActivateFeverTime()
    {
        isFeverActive = true;
        feverTimer = feverDuration;
        feverProgress = 0f;
        Debug.Log($">>> RUSH B AKTYWOWANY! Przez {feverDuration:F0}s zarabiasz x{feverMultiplier} za klik! <<<");
    }

    private void HandleComboAndFever()
    {
        // Spadek Combo po przerwie w klikaniu
        if (comboDecayTimer > 0)
        {
            comboDecayTimer -= Time.deltaTime;
            if (comboDecayTimer <= 0)
            {
                currentComboMultiplier = 1.0f;
            }
        }

        bool idle = timeSinceLastClick > feverDecayDelay;

        if (isFeverActive)
        {
            // Rush B trwa krócej, jeśli gracz przestanie klikać
            feverTimer -= Time.deltaTime * (idle ? feverIdleDrainMultiplier : 1f);
            if (feverTimer <= 0)
            {
                isFeverActive = false;
                feverTimer = 0f;
            }
        }
        else if (idle && feverProgress > 0f)
        {
            // Pasek kurczy się, gdy gracz przestaje klikać — zachęta do klikania non-stop
            feverProgress = Mathf.Max(0f, feverProgress - feverDecayPerSecond * Time.deltaTime);
        }
    }

    private void HandlePassiveIncome()
    {
        if (botLevel <= 0) return;

        passiveIncomeTimer += Time.deltaTime;
        if (passiveIncomeTimer >= 1.0f) // Naliczanie raz na sekundę
        {
            passiveIncomeTimer -= 1.0f;
            credits += GetCurrentPassiveIncome();
        }
    }

    // Wzory na wykładniczy wzrost kosztów (balans ekonomii)
    public double GetClickUpgradeCost()
    {
        return Math.Round(baseClickUpgradeCost * Math.Pow(clickCostGrowth, clickUpgradeLevel - 1), 2);
    }

    public double GetBotUpgradeCost()
    {
        return Math.Round(baseBotUpgradeCost * Math.Pow(botCostGrowth, botLevel), 2);
    }

    public double GetCurrentPassiveIncome()
    {
        return baseBotIncomePerSec * botLevel;
    }

    public int MaxLuckLevel => luckUpgradeCosts.Length;

    public double GetLuckUpgradeCost()
    {
        return luckLevel < luckUpgradeCosts.Length ? luckUpgradeCosts[luckLevel] : 0;
    }

    public float GetLuckMultiplier(int level)
    {
        return 1f + luckBonusPerLevel * level;
    }

    public bool TryBuyLuckUpgrade(int playerRank, out string error)
    {
        error = null;
        if (luckLevel >= MaxLuckLevel) { error = "Szczęście jest już na maksymalnym poziomie"; return false; }
        if (playerRank < luckRequiredRank) { error = $"Wymagana ranga: {RankManager.GetRankName(luckRequiredRank)}"; return false; }
        if (!SpendCredits(GetLuckUpgradeCost())) { error = "Za mało środków na ulepszenie!"; return false; }
        luckLevel++;
        return true;
    }

    // Zakup ulepszeń
    public bool BuyClickUpgrade()
    {
        double cost = GetClickUpgradeCost();
        if (credits >= cost)
        {
            credits -= cost;
            clickUpgradeLevel++;
            return true;
        }
        return false;
    }

    public bool BuyBotUpgrade()
    {
        double cost = GetBotUpgradeCost();
        if (credits >= cost)
        {
            credits -= cost;
            botLevel++;
            return true;
        }
        return false;
    }

    // Pomocnicza metoda do otwierania skrzynek / sprzedaży skinów
    public bool SpendCredits(double amount)
    {
        if (credits >= amount)
        {
            credits -= amount;
            return true;
        }
        return false;
    }

    public bool SpendKey()
    {
        if (premiumKeys > 0)
        {
            premiumKeys--;
            return true;
        }
        return false;
    }

    public void AddCredits(double amount)
    {
        credits = Math.Round(credits + amount, 4);
    }
}
