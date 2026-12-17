using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    [Header("Waluty Gracza")]
    public double credits = 0.0; // Używamy double zamiast float, aby w late-game nie brakło precyzji przy milionach
    public int premiumKeys = 5;

    [Header("Ulepszenia Klikania")]
    public int clickUpgradeLevel = 1;
    public double baseClickValue = 0.10;
    public double baseClickUpgradeCost = 5.0;

    [Header("Ulepszenia Pasywne (Boty)")]
    public int botLevel = 0;
    public double baseBotIncomePerSec = 0.25;
    public double baseBotUpgradeCost = 15.0;

    [Header("Combo i Fever Time (Rush B)")]
    public float currentComboMultiplier = 1.0f;
    public float maxComboMultiplier = 2.5f;
    public float comboDecayTimer = 0f;
    public float comboDecayDuration = 1.5f; // Po 1.5s bez klikania combo spada

    public int feverProgress = 0;
    public int clicksToTriggerFever = 50; // Ile kliknięć odpala Fever Time
    public bool isFeverActive = false;
    public float feverTimer = 0f;
    public float feverDuration = 10.0f; // Czas trwania Fever Time w sekundach

    private float passiveIncomeTimer = 0f;

    void Update()
    {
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
        // 1. Podbijanie Combo
        comboDecayTimer = comboDecayDuration;
        if (currentComboMultiplier < maxComboMultiplier)
        {
            currentComboMultiplier = Mathf.Min(maxComboMultiplier, currentComboMultiplier + 0.05f);
        }

        // 2. Ładowanie paska Fever Time (jeśli nie jest już aktywny)
        if (!isFeverActive)
        {
            feverProgress++;
            if (feverProgress >= clicksToTriggerFever)
            {
                ActivateFeverTime();
            }
        }

        // 3. Obliczanie zarobku za klik
        double clickPower = baseClickValue * clickUpgradeLevel;
        double feverMultiplier = isFeverActive ? 5.0 : 1.0; // x5 kasy podczas Rush B!
        double earned = Math.Round(clickPower * currentComboMultiplier * feverMultiplier, 2);

        credits += earned;

        string feverTag = isFeverActive ? "[RUSH B x5!] " : "";
#if UNITY_EDITOR
        Debug.Log($"{feverTag}Klik! +${earned:F2} (Combo: x{currentComboMultiplier:F2}) | Portfel: ${credits:F2} | Fever: {feverProgress}/{clicksToTriggerFever}");
#endif
        return earned;
    }

    public double GetClickValue()
    {
        return Math.Round(baseClickValue * clickUpgradeLevel, 2);
    }

    private void ActivateFeverTime()
    {
        isFeverActive = true;
        feverTimer = feverDuration;
        feverProgress = 0;
        Debug.LogWarning(">>> RUSH B AKTYWOWANY! Przez 10 sekund zarabiasz 5x więcej za klik! <<<");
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

        // Odliczanie czasu trwania Fever Time
        if (isFeverActive)
        {
            feverTimer -= Time.deltaTime;
            if (feverTimer <= 0)
            {
                isFeverActive = false;
                Debug.Log("Koniec Rush B. Powrót do normalnych stawek.");
            }
        }
    }

    private void HandlePassiveIncome()
    {
        if (botLevel <= 0) return;

        passiveIncomeTimer += Time.deltaTime;
        if (passiveIncomeTimer >= 1.0f) // Naliczanie raz na sekundę
        {
            passiveIncomeTimer = 0f;
            double income = GetCurrentPassiveIncome();
            credits += income;
            //Debug.Log($"[BOTY] Pasywny dochód: +${income:F2}/s | Portfel: ${credits:F2}");
        }
    }

    // Wzory na wykładniczy wzrost kosztów (balans ekonomii)
    public double GetClickUpgradeCost()
    {
        return Math.Round(baseClickUpgradeCost * Math.Pow(1.18, clickUpgradeLevel - 1), 2);
    }

    public double GetBotUpgradeCost()
    {
        return Math.Round(baseBotUpgradeCost * Math.Pow(1.22, botLevel), 2);
    }

    public double GetCurrentPassiveIncome()
    {
        return Math.Round(baseBotIncomePerSec * botLevel, 2);
    }

    // Zakup ulepszeń
    public bool BuyClickUpgrade()
    {
        double cost = GetClickUpgradeCost();
        if (credits >= cost)
        {
            credits -= cost;
            clickUpgradeLevel++;
            Debug.Log($"ULEPSZONO KLIK! Poziom: {clickUpgradeLevel} | Następny koszt: ${GetClickUpgradeCost():F2}");
            return true;
        }
        Debug.Log($"Za mało środków na ulepszenie kliku! Potrzeba: ${cost:F2}");
        return false;
    }

    public bool BuyBotUpgrade()
    {
        double cost = GetBotUpgradeCost();
        if (credits >= cost)
        {
            credits -= cost;
            botLevel++;
            Debug.Log($"WYNAJĘTO BOTA! Poziom: {botLevel} (${GetCurrentPassiveIncome():F2}/s) | Następny koszt: ${GetBotUpgradeCost():F2}");
            return true;
        }
        Debug.Log($"Za mało środków na bota! Potrzeba: ${cost:F2}");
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
        credits = Math.Round(credits + amount, 2);
    }
}