using System;
using UnityEngine;

// Waluty, klikanie (combo + Rush B), boty i koszty ulepszeń.
// Wartości balansu poniżej to domyślne wartości z kodu — Tools > Case Clicker > Setup Scene
// resetuje komponent w scenie do nich, więc balans zmieniaj tutaj, nie w Inspektorze.
public class EconomyManager : MonoBehaviour
{
    public RankManager rankManager; // limity poziomów ulepszeń zależą od rangi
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
    public double luckBaseCost = 15.0;
    public double luckCostGrowth = 1.15;
    [Tooltip("Każdy poziom mnoży szanse na wszystko lepsze niż Mil-Spec (1 + bonus * poziom). 34 poziomy x 1.2% => zwrot ze skrzynek ok. 96%")]
    public float luckBonusPerLevel = 0.012f;

    [Header("Dochód offline (ile czasu nieobecności liczą boty)")]
    public int offlineLevel = 0;
    public float offlineBaseMinutes = 10f;      // poziom 0
    public float offlineMinutesPerLevel = 5f;   // 10 poziomów => 60 min
    public double offlineBaseCost = 10.0;
    public double offlineCostGrowth = 1.55;
    [Tooltip("Maks. poziom = floor(naRangę * ranga): 0.6 => poziom 10 (60 min) dopiero na Global Elite")]
    public float offlineLevelsPerRank = 0.6f;
    public int offlineMaxLevel = 10;

    [Header("Limity poziomów na rangę (maks. poziom = baza + naRangę * ranga)")]
    public int clickLevelsBase = 5;
    public int clickLevelsPerRank = 3;
    public int botLevelsBase = 3;
    public int botLevelsPerRank = 3;
    public int luckLevelsBase = 0;
    public int luckLevelsPerRank = 2;

    [Header("Combo")]
    public float currentComboMultiplier = 1.0f;
    public float maxComboMultiplier = 2.0f;
    public float comboStep = 0.005f;        // 200 kliknięć z rzędu do pełnego x2
    [Tooltip("Po ilu sekundach bez klikania combo zaczyna spadać")]
    public float comboDecayDelay = 1.0f;
    [Tooltip("Ile mnożnika ubywa na sekundę przerwy (0.25 = z x2 do x1 w 4 s)")]
    public float comboDecayPerSecond = 0.25f;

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
        // Łagodny spadek Combo: po krótkiej przerwie mnożnik stopniowo maleje do x1 (zamiast natychmiastowego zerowania)
        if (timeSinceLastClick > comboDecayDelay && currentComboMultiplier > 1f)
        {
            currentComboMultiplier = Mathf.Max(1f, currentComboMultiplier - comboDecayPerSecond * Time.deltaTime);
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

    // ---- limity na rangę
    private int PlayerRank => rankManager != null ? rankManager.CurrentRank : RankManager.RankNames.Length - 1;

    public int MaxClickLevel => clickLevelsBase + clickLevelsPerRank * PlayerRank;
    public int MaxBotLevel => botLevelsBase + botLevelsPerRank * PlayerRank;
    public int MaxLuckLevel => luckLevelsBase + luckLevelsPerRank * PlayerRank;

    public bool IsClickCapped => clickUpgradeLevel >= MaxClickLevel;
    public bool IsBotCapped => botLevel >= MaxBotLevel;
    public bool IsLuckCapped => luckLevel >= MaxLuckLevel;

    // Najniższa ranga, na której dany poziom jest dostępny (może przekraczać ostatnią rangę = poziom nieosiągalny)
    public int RankForClickLevel(int level) => RankForLevel(level, clickLevelsBase, clickLevelsPerRank);
    public int RankForBotLevel(int level) => RankForLevel(level, botLevelsBase, botLevelsPerRank);
    public int RankForLuckLevel(int level) => RankForLevel(level, luckLevelsBase, luckLevelsPerRank);

    private static int RankForLevel(int level, int levelsBase, int levelsPerRank)
    {
        if (level <= levelsBase) return 0;
        if (levelsPerRank <= 0) return int.MaxValue;
        return Mathf.CeilToInt((level - levelsBase) / (float)levelsPerRank);
    }

    // ---- dochód offline
    public int MaxOfflineLevel => Mathf.Min(offlineMaxLevel, Mathf.FloorToInt(offlineLevelsPerRank * PlayerRank + 0.0001f));
    public bool IsOfflineCapped => offlineLevel >= MaxOfflineLevel;
    public int RankForOfflineLevel(int level) =>
        level > offlineMaxLevel || offlineLevelsPerRank <= 0 ? int.MaxValue : Mathf.CeilToInt(level / offlineLevelsPerRank - 0.0001f);
    public float GetOfflineMinutes(int level) => offlineBaseMinutes + offlineMinutesPerLevel * level;
    public double OfflineCapSeconds => GetOfflineMinutes(offlineLevel) * 60.0;

    public double GetOfflineUpgradeCost()
    {
        return Math.Round(offlineBaseCost * Math.Pow(offlineCostGrowth, offlineLevel), 2);
    }

    public bool BuyOfflineUpgrade()
    {
        if (IsOfflineCapped) return false;
        if (!SpendCredits(GetOfflineUpgradeCost())) return false;
        offlineLevel++;
        return true;
    }

    public double GetLuckUpgradeCost()
    {
        return Math.Round(luckBaseCost * Math.Pow(luckCostGrowth, luckLevel), 2);
    }

    public float GetLuckMultiplier(int level)
    {
        return 1f + luckBonusPerLevel * level;
    }

    public bool BuyLuckUpgrade()
    {
        if (IsLuckCapped) return false;
        if (!SpendCredits(GetLuckUpgradeCost())) return false;
        luckLevel++;
        return true;
    }

    // Zakup ulepszeń
    public bool BuyClickUpgrade()
    {
        if (IsClickCapped) return false;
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
        if (IsBotCapped) return false;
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

    // Zakup kluczy za saldo (sklep kluczy w zakładce Skrzynki)
    public bool BuyKeys(int count)
    {
        if (count <= 0 || !SpendCredits(Math.Round(keyPrice * count, 2))) return false;
        premiumKeys += count;
        return true;
    }

    public int GetMaxAffordableKeys()
    {
        int n = (int)Math.Min(9999, Math.Floor(credits / keyPrice + 1e-9));
        while (n > 0 && Math.Round(keyPrice * n, 2) > credits) n--;
        return n;
    }

    public void AddCredits(double amount)
    {
        credits = Math.Round(credits + amount, 4);
    }
}
