using System;
using UnityEngine;

// System rang z XP (18 rang jak w CS). XP: +1 za każdą otwartą skrzynkę, +1 za każde 100 kliknięć.
// Awans: nagroda w kredytach + odblokowanie skrzynek z WeaponCase.requiredRank <= nowa ranga.
public class RankManager : MonoBehaviour
{
    public EconomyManager economyManager;

    public static readonly string[] RankNames =
    {
        "Silver I", "Silver II", "Silver III", "Silver IV", "Silver Elite", "Silver Elite Master",
        "Gold Nova I", "Gold Nova II", "Gold Nova III", "Gold Nova Master",
        "Master Guardian I", "Master Guardian II", "Master Guardian Elite", "Distinguished Master Guardian",
        "Legendary Eagle", "Legendary Eagle Master", "Supreme Master First Class", "The Global Elite"
    };

    [Header("Postęp gracza")]
    public int xp;
    public int clicksTowardXp;

    [Header("Balans")]
    public int clicksPerXp = 100;
    public int xpPerCaseOpened = 1;
    [Tooltip("XP potrzebne do rangi r: xpCurveBase * r^xpCurveExponent (łącznie, od zera)")]
    public float xpCurveBase = 20f;
    public float xpCurveExponent = 2.1f;
    [Tooltip("Nagroda za awans na rangę r: rankRewardBase * (r+1)^2")]
    public double rankRewardBase = 2.5;

    public event Action OnXpChanged;
    public event Action<int, double> OnRankUp; // (nowa ranga, nagroda w kredytach)

    public int MaxRank => RankNames.Length - 1;

    public int CurrentRank
    {
        get
        {
            int rank = 0;
            while (rank < MaxRank && xp >= GetXpForRank(rank + 1)) rank++;
            return rank;
        }
    }

    public string CurrentRankName => RankNames[CurrentRank];

    void Start()
    {
        if (economyManager != null) economyManager.OnClicked += HandleClick;
    }

    void OnDestroy()
    {
        if (economyManager != null) economyManager.OnClicked -= HandleClick;
    }

    // Łączne XP wymagane do osiągnięcia danej rangi
    public int GetXpForRank(int rank)
    {
        if (rank <= 0) return 0;
        return Mathf.RoundToInt(xpCurveBase * Mathf.Pow(rank, xpCurveExponent));
    }

    public double GetRankUpReward(int rank)
    {
        return Math.Round(rankRewardBase * (rank + 1) * (rank + 1), 2);
    }

    // Postęp w obrębie obecnej rangi (0..1) — do paska XP
    public float GetRankProgress()
    {
        int rank = CurrentRank;
        if (rank >= MaxRank) return 1f;
        int from = GetXpForRank(rank);
        int to = GetXpForRank(rank + 1);
        return Mathf.Clamp01((float)(xp - from) / (to - from));
    }

    public bool IsUnlocked(WeaponCase weaponCase)
    {
        return weaponCase != null && weaponCase.requiredRank <= CurrentRank;
    }

    public static string GetRankName(int rank)
    {
        return RankNames[Mathf.Clamp(rank, 0, RankNames.Length - 1)];
    }

    private void HandleClick()
    {
        clicksTowardXp++;
        if (clicksTowardXp >= clicksPerXp)
        {
            clicksTowardXp -= clicksPerXp;
            AddXp(1);
        }
    }

    public void AddXp(int amount)
    {
        if (amount <= 0) return;

        int before = CurrentRank;
        xp += amount;
        int after = CurrentRank;

        // Przy dużym zastrzyku XP można przeskoczyć kilka rang — nagroda za każdą
        for (int rank = before + 1; rank <= after; rank++)
        {
            double reward = GetRankUpReward(rank);
            economyManager.AddCredits(reward);
            Debug.Log($"[RANGA] Awans na {RankNames[rank]}! Nagroda: +${reward:F2}");
            OnRankUp?.Invoke(rank, reward);
        }

        OnXpChanged?.Invoke();
    }

    // Wczytanie stanu z zapisu (bez nagród za awans)
    public void SetState(int savedXp, int savedClicksTowardXp)
    {
        xp = Mathf.Max(0, savedXp);
        clicksTowardXp = Mathf.Max(0, savedClicksTowardXp);
        OnXpChanged?.Invoke();
    }
}
