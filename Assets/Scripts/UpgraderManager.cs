using System;
using UnityEngine;
using Random = UnityEngine.Random;

// Wynik jednej rundy Upgradera
public class UpgradeResult
{
    public double bet;
    public float multiplier;
    public float winChance; // 0..1
    public float roll;      // 0..1 — pozycja wskazówki na kole (od góry, zgodnie z ruchem wskazówek zegara)
    public bool won;
    public double payout;
}

// Minigra Upgrader: gracz stawia kredyty, wybiera mnożnik i kręci kołem szansy.
// Szansa = RTP / mnożnik, więc oczekiwany zwrot zawsze wynosi RTP (domyślnie 92%).
public class UpgraderManager : MonoBehaviour
{
    public EconomyManager economyManager;

    [Range(0.5f, 1f)]
    public float rtp = 0.92f;
    public float[] multipliers = { 1.5f, 2.0f, 5.0f, 10.0f };
    public double minBet = 0.10;

    public float GetWinChance(float multiplier)
    {
        return multiplier <= 0f ? 0f : Mathf.Clamp01(rtp / multiplier);
    }

    // Pobiera stawkę i od razu rozlicza wynik (wygrana trafia do portfela natychmiast,
    // żeby nie przepadła, jeśli gracz zamknie grę w trakcie animacji koła).
    // Zwraca null, jeśli stawka jest niepoprawna albo gracza nie stać.
    public UpgradeResult Play(double bet, float multiplier)
    {
        bet = Math.Round(bet, 2);
        if (bet < minBet || multiplier <= 1f) return null;
        if (!economyManager.SpendCredits(bet)) return null;

        float chance = GetWinChance(multiplier);
        float roll = Random.value;
        bool won = roll < chance;
        double payout = won ? Math.Round(bet * multiplier, 2) : 0.0;

        if (won) economyManager.AddCredits(payout);

        Debug.Log($"[UPGRADER] Stawka ${bet:F2} x{multiplier} (szansa {chance:P2}) -> rzut {roll:F4} -> {(won ? $"WYGRANA +${payout:F2}" : "PRZEGRANA")}");

        return new UpgradeResult
        {
            bet = bet,
            multiplier = multiplier,
            winChance = chance,
            roll = roll,
            won = won,
            payout = payout
        };
    }
}
