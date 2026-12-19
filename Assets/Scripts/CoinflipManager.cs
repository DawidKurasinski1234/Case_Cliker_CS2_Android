using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class CoinflipResult
{
    public double bet;
    public bool pickedCT;   // strona wybrana przez gracza
    public bool resultCT;   // wylosowana strona
    public bool won;
    public double payout;
}

// Minigra Coinflip (tylko saldo): 50/50 na CT albo T, wygrana = stawka x payoutMultiplier (1.9 = RTP 95%).
public class CoinflipManager : MonoBehaviour
{
    public EconomyManager economyManager;

    [Tooltip("Wypłata przy trafieniu (x stawka). 1.9 przy szansie 50% = zwrot 95%")]
    public float payoutMultiplier = 1.9f;
    public double minBet = 0.10;

    public event Action<CoinflipResult> OnFlipped; // osiągnięcia

    // Pobiera stawkę i od razu rozlicza wynik (UI ukrywa wygraną do końca animacji monety).
    public CoinflipResult Flip(double bet, bool pickCT)
    {
        bet = Math.Round(bet, 2);
        if (bet < minBet || !economyManager.SpendCredits(bet)) return null;

        bool resultCT = Random.value < 0.5f;
        bool won = resultCT == pickCT;
        double payout = won ? Math.Round(bet * payoutMultiplier, 2) : 0.0;
        if (won) economyManager.AddCredits(payout);

        CoinflipResult result = new CoinflipResult { bet = bet, pickedCT = pickCT, resultCT = resultCT, won = won, payout = payout };
        Debug.Log($"[COINFLIP] ${bet:F2} na {(pickCT ? "CT" : "T")} -> {(resultCT ? "CT" : "T")} {(won ? $"WYGRANA +${payout:F2}" : "PRZEGRANA")}");
        OnFlipped?.Invoke(result);
        return result;
    }
}
