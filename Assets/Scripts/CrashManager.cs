using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class CrashCashout
{
    public double betValue;
    public float multiplier;
    public double payout;          // łączna wartość wypłaty (kredyty + skin)
    public DroppedItem rewardItem; // tryb skinów: przedmiot o wartości <= wypłaty
    public double rewardCredits;   // reszta w kredytach
}

// Minigra Crash: mnożnik rośnie od x1.00 (m = e^(growthRate * t)) aż do losowego punktu "crash".
// Gracz wypłaca przed crashem (ręcznie albo automatycznie) i dostaje wkład x mnożnik.
// Punkt crash: P(crash >= x) = rtp / x, więc oczekiwany zwrot = rtp niezależnie od strategii.
// Tryb skinów: wkład to skiny z ekwipunku (zabierane na starcie), wypłata to najdroższy przedmiot
// nie droższy niż wkład x mnożnik + reszta w kredytach.
public class CrashManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public InventoryAndSaveManager inventoryManager;
    public UpgraderManager upgraderManager; // katalog wariantów przedmiotów (wypłata w skinie)

    [Range(0.5f, 1f)] public float rtp = 0.95f;
    [Tooltip("Tempo wzrostu mnożnika: 0.12 = x2 po ~5.8 s, x10 po ~19 s")]
    public float growthRate = 0.12f;
    public float maxMultiplier = 1000f;
    public double minBet = 0.10;
    public int maxBetItems = 10;
    public float[] autoCashoutOptions = { 0f, 1.5f, 2f, 5f, 10f }; // 0 = wyłączone

    public bool IsRunning { get; private set; }
    public bool SkinMode { get; private set; }
    public float CurrentMultiplier { get; private set; } = 1f;
    public float Elapsed { get; private set; }
    public double BetValue { get; private set; }
    public float AutoCashout { get; private set; }
    public readonly List<float> history = new List<float>(); // ostatnie punkty crash (najnowszy pierwszy)

    private float crashPoint;

    public event Action<float> OnCrashed;            // punkt crash (gracz przegrał)
    public event Action<CrashCashout> OnCashedOut;

    public float MultiplierAt(float t) => Mathf.Exp(growthRate * t);

    public bool StartCredits(double bet, float autoCashout, out string error)
    {
        error = null;
        bet = Math.Round(bet, 2);
        if (IsRunning) { error = "Runda już trwa"; return false; }
        if (bet < minBet) { error = $"Minimalna stawka: ${minBet:F2}"; return false; }
        if (!economyManager.SpendCredits(bet)) { error = "Za mało środków!"; return false; }
        Begin(bet, false, autoCashout);
        return true;
    }

    public bool StartSkins(List<DroppedItem> items, float autoCashout, out string error)
    {
        error = null;
        if (IsRunning) { error = "Runda już trwa"; return false; }
        if (items == null || items.Count == 0) { error = "Wybierz skiny"; return false; }
        if (items.Count > maxBetItems) { error = $"Maksymalnie {maxBetItems} skinów naraz"; return false; }
        if (items.Any(i => !inventoryManager.playerInventory.Contains(i))) { error = "Część skinów nie jest już w ekwipunku"; return false; }

        double value = Math.Round(items.Sum(i => (double)i.finalPrice), 2);
        inventoryManager.RemoveItems(items);
        Begin(value, true, autoCashout);
        return true;
    }

    private void Begin(double betValue, bool skins, float autoCashout)
    {
        BetValue = betValue;
        SkinMode = skins;
        AutoCashout = autoCashout;
        Elapsed = 0f;
        CurrentMultiplier = 1f;
        float u = Random.value;
        crashPoint = Mathf.Clamp(rtp / Mathf.Max(1e-6f, 1f - u), 1f, maxMultiplier);
        crashPoint = Mathf.Floor(crashPoint * 100f) / 100f;
        IsRunning = true;
        Debug.Log($"[CRASH] Start: wkład ${betValue:F2} ({(skins ? "skiny" : "kredyty")}), auto {autoCashout:0.00}");

        if (crashPoint <= 1f) Crash(); // natychmiastowy crash na x1.00 (przewaga kasyna)
    }

    void Update()
    {
        if (!IsRunning) return;
        Elapsed += Time.deltaTime;
        float m = MultiplierAt(Elapsed);

        if (AutoCashout > 1f && m >= AutoCashout && crashPoint >= AutoCashout)
        {
            CurrentMultiplier = AutoCashout;
            CashOut();
            return;
        }
        if (m >= crashPoint)
        {
            CurrentMultiplier = crashPoint;
            Crash();
            return;
        }
        CurrentMultiplier = m;
    }

    public CrashCashout CashOut()
    {
        if (!IsRunning) return null;
        IsRunning = false;
        float m = Mathf.Floor(CurrentMultiplier * 100f) / 100f;
        double payout = Math.Round(BetValue * m, 2);
        CrashCashout result = new CrashCashout { betValue = BetValue, multiplier = m, payout = payout, rewardCredits = payout };

        if (SkinMode && upgraderManager != null)
        {
            UpgradeTarget best = upgraderManager.GetBestVariantAtMost(payout);
            if (best != null)
            {
                result.rewardItem = UpgraderManager.CreateItem(best);
                result.rewardCredits = Math.Round(payout - best.price, 2);
                inventoryManager.AddItemToInventory(result.rewardItem);
            }
        }
        if (result.rewardCredits > 0) economyManager.AddCredits(result.rewardCredits);

        AddHistory(crashPoint);
        Debug.Log($"[CRASH] Wypłata x{m:0.00}: ${payout:F2} (crash byłby na x{crashPoint:0.00})");
        OnCashedOut?.Invoke(result);
        return result;
    }

    private void Crash()
    {
        IsRunning = false;
        CurrentMultiplier = crashPoint;
        AddHistory(crashPoint);
        Debug.Log($"[CRASH] Crash na x{crashPoint:0.00} — wkład ${BetValue:F2} przepada");
        OnCrashed?.Invoke(crashPoint);
    }

    private void AddHistory(float point)
    {
        history.Insert(0, point);
        if (history.Count > 12) history.RemoveAt(history.Count - 1);
    }
}
