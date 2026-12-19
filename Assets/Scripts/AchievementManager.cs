using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Co liczy osiągnięcie
public enum AchievementStat
{
    Clicks, CasesOpened, CovertDrops, GoldDrops, BestDrop, Contracts, UpgradesWon, ItemsSold, Rank, Collections, Unlocks,
    CoinflipWins, CrashCashout, BattlesWon, JackpotsPlayed, JackpotWins, JackpotPot, JackpotUnderdog
}

// Definicja osiągnięcia (stała, w kodzie) — postęp liczony z AchievementStats / stanu gry
public class AchievementDef
{
    public string id;
    public string title;
    public string description;
    public AchievementStat stat;
    public double target;
    public double rewardCredits;
    public int rewardKeys;
    public int rewardXp;
}

// Osiągnięcia: liczniki zdarzeń z gry + jednorazowe nagrody (kredyty, klucze, XP) do odebrania w zakładce Osiągnięcia.
// Liczniki i odebrane nagrody są zapisywane przez InventoryAndSaveManager (SaveData.achievementStats / claimedAchievements).
public class AchievementManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public CaseOpener caseOpener;
    public InventoryAndSaveManager inventoryManager;
    public RankManager rankManager;
    public TradeUpManager tradeUpManager;
    public UpgraderManager upgraderManager;
    public DatabaseManager databaseManager;
    public CoinflipManager coinflipManager;
    public CrashManager crashManager;
    public BattleManager battleManager;
    public JackpotManager jackpotManager;

    [NonSerialized] public AchievementStats stats = new AchievementStats();
    private HashSet<string> claimed = new HashSet<string>();
    private HashSet<string> completed = new HashSet<string>(); // do wykrycia "właśnie ukończone" (toast)
    private int completedCollections;
    private bool ready;

    public event Action<AchievementDef> OnAchievementCompleted;
    public event Action OnAchievementsChanged;

    // XP: cała droga do Global Elite to ~7700 XP, więc nagrody XP są małe (łącznie ~10%)
    public static readonly AchievementDef[] All =
    {
        Def("clicks_100", "Rozgrzewka", "Kliknij 100 razy", AchievementStat.Clicks, 100, 0.50, 0, 2),
        Def("clicks_1k", "Klikacz", "Kliknij 1 000 razy", AchievementStat.Clicks, 1000, 2, 1, 5),
        Def("clicks_10k", "Maszyna", "Kliknij 10 000 razy", AchievementStat.Clicks, 10000, 10, 2, 20),
        Def("clicks_100k", "Bez litości dla myszki", "Kliknij 100 000 razy", AchievementStat.Clicks, 100000, 50, 5, 60),

        Def("open_1", "Pierwsza skrzynka", "Otwórz pierwszy pojemnik", AchievementStat.CasesOpened, 1, 0.50, 1, 2),
        Def("open_10", "Kolekcjoner", "Otwórz 10 pojemników", AchievementStat.CasesOpened, 10, 2, 1, 5),
        Def("open_100", "Hazardzista", "Otwórz 100 pojemników", AchievementStat.CasesOpened, 100, 10, 3, 20),
        Def("open_500", "Uzależniony", "Otwórz 500 pojemników", AchievementStat.CasesOpened, 500, 40, 5, 40),
        Def("open_1000", "Weteran ruletki", "Otwórz 1 000 pojemników", AchievementStat.CasesOpened, 1000, 100, 10, 80),

        Def("covert_1", "Czerwony pasek", "Wylosuj przedmiot Covert", AchievementStat.CovertDrops, 1, 5, 2, 10),
        Def("covert_10", "Seria czerwonych", "Wylosuj 10 przedmiotów Covert", AchievementStat.CovertDrops, 10, 30, 5, 40),
        Def("gold_1", "Złota gwiazda", "Wylosuj nóż albo rękawice", AchievementStat.GoldDrops, 1, 25, 5, 30),
        Def("gold_5", "Kolekcja noży", "Wylosuj 5 noży albo rękawic", AchievementStat.GoldDrops, 5, 100, 10, 80),

        Def("best_10", "Coś wartościowego", "Zdobądź przedmiot wart co najmniej $10", AchievementStat.BestDrop, 10, 2, 1, 5),
        Def("best_100", "Gruba ryba", "Zdobądź przedmiot wart co najmniej $100", AchievementStat.BestDrop, 100, 15, 3, 20),
        Def("best_1000", "Jackpot życia", "Zdobądź przedmiot wart co najmniej $1 000", AchievementStat.BestDrop, 1000, 100, 10, 60),

        Def("contract_1", "Podpisano", "Podpisz pierwszy kontrakt", AchievementStat.Contracts, 1, 1, 1, 3),
        Def("contract_10", "Handlarz", "Podpisz 10 kontraktów", AchievementStat.Contracts, 10, 8, 2, 15),
        Def("contract_50", "Mistrz kontraktów", "Podpisz 50 kontraktów", AchievementStat.Contracts, 50, 30, 5, 40),

        Def("upgrade_1", "Udany upgrade", "Wygraj w Upgraderze", AchievementStat.UpgradesWon, 1, 1, 0, 3),
        Def("upgrade_10", "Szczęściarz", "Wygraj 10 razy w Upgraderze", AchievementStat.UpgradesWon, 10, 8, 2, 15),
        Def("upgrade_50", "Ryzykant", "Wygraj 50 razy w Upgraderze", AchievementStat.UpgradesWon, 50, 30, 5, 40),

        Def("coin_10", "Orzeł czy reszka", "Wygraj 10 razy w Coinflipie", AchievementStat.CoinflipWins, 10, 5, 1, 10),
        Def("coin_50", "Szczęśliwa moneta", "Wygraj 50 razy w Coinflipie", AchievementStat.CoinflipWins, 50, 25, 3, 30),
        Def("crash_5", "Rakieta", "Wypłać w Crashu przy mnożniku x5 lub wyższym", AchievementStat.CrashCashout, 5, 5, 1, 10),
        Def("crash_20", "Na Księżyc", "Wypłać w Crashu przy mnożniku x20 lub wyższym", AchievementStat.CrashCashout, 20, 40, 5, 40),

        Def("battle_1", "Pierwsza krew", "Wygraj bitwę na skrzynki", AchievementStat.BattlesWon, 1, 3, 1, 10),
        Def("battle_10", "Gladiator", "Wygraj 10 bitew na skrzynki", AchievementStat.BattlesWon, 10, 30, 4, 30),

        Def("jackpot_play_1", "Do puli!", "Zagraj w Jackpota", AchievementStat.JackpotsPlayed, 1, 1, 1, 5),
        Def("jackpot_play_25", "Stały bywalec", "Zagraj 25 razy w Jackpota", AchievementStat.JackpotsPlayed, 25, 15, 2, 20),
        Def("jackpot_win_1", "Rozbity bank", "Wygraj Jackpota", AchievementStat.JackpotWins, 1, 3, 1, 10),
        Def("jackpot_win_10", "Król puli", "Wygraj 10 razy w Jackpota", AchievementStat.JackpotWins, 10, 30, 4, 30),
        Def("jackpot_pot_100", "Gruba pula", "Wygraj pulę Jackpota wartą $100", AchievementStat.JackpotPot, 100, 10, 2, 15),
        Def("jackpot_pot_2500", "Wieloryb", "Wygraj pulę Jackpota wartą $2,500", AchievementStat.JackpotPot, 2500, 150, 10, 50),
        Def("jackpot_underdog", "Czarny koń", "Wygraj Jackpota z szansą poniżej 10%", AchievementStat.JackpotUnderdog, 1, 10, 3, 20),

        Def("sold_10", "Pierwszy zarobek", "Sprzedaj 10 przedmiotów", AchievementStat.ItemsSold, 10, 1, 0, 2),
        Def("sold_100", "Kupiec", "Sprzedaj 100 przedmiotów", AchievementStat.ItemsSold, 100, 8, 1, 10),
        Def("sold_1000", "Rynek to ja", "Sprzedaj 1 000 przedmiotów", AchievementStat.ItemsSold, 1000, 40, 5, 40),

        Def("rank_3", "Awans", $"Zdobądź rangę {RankManager.GetRankName(3)}", AchievementStat.Rank, 3, 3, 1, 0),
        Def("rank_9", "Złoty środek", $"Zdobądź rangę {RankManager.GetRankName(9)}", AchievementStat.Rank, 9, 25, 3, 0),
        Def("rank_17", "Elita", $"Zdobądź rangę {RankManager.GetRankName(17)}", AchievementStat.Rank, 17, 150, 15, 0),

        Def("coll_1", "Komplet", "Ukończ kolekcję", AchievementStat.Collections, 1, 5, 2, 10),
        Def("coll_5", "Zbieracz", "Ukończ 5 kolekcji", AchievementStat.Collections, 5, 25, 5, 30),
        Def("coll_20", "Muzeum", "Ukończ 20 kolekcji", AchievementStat.Collections, 20, 100, 10, 80),

        Def("unlock_5", "Nowe horyzonty", "Odblokuj 5 pojemników", AchievementStat.Unlocks, 5, 3, 1, 5),
        Def("unlock_25", "Kolekcja pojemników", "Odblokuj 25 pojemników", AchievementStat.Unlocks, 25, 20, 3, 20),
        Def("unlock_100", "Wszystko na półce", "Odblokuj 100 pojemników", AchievementStat.Unlocks, 100, 80, 8, 60),
    };

    private static AchievementDef Def(string id, string title, string description, AchievementStat stat, double target,
        double credits, int keys, int xp)
    {
        return new AchievementDef
        {
            id = id, title = title, description = description, stat = stat, target = target,
            rewardCredits = credits, rewardKeys = keys, rewardXp = xp
        };
    }

    void Start()
    {
        if (economyManager != null) economyManager.OnClicked += HandleClick;
        if (caseOpener != null) caseOpener.OnCaseOpened += HandleCaseOpened;
        if (tradeUpManager != null) tradeUpManager.OnContractSigned += HandleContract;
        if (upgraderManager != null) upgraderManager.OnUpgradeWon += HandleUpgradeWon;
        if (inventoryManager != null)
        {
            inventoryManager.OnItemsSold += HandleItemsSold;
            inventoryManager.OnCollectionsChanged += HandleCollectionsChanged;
            inventoryManager.OnCasesChanged += Recheck;
        }
        if (rankManager != null) rankManager.OnRankUp += HandleRankUp;
        if (coinflipManager != null) coinflipManager.OnFlipped += HandleFlip;
        if (crashManager != null) crashManager.OnCashedOut += HandleCrashCashout;
        if (battleManager != null) battleManager.OnBattleFinished += HandleBattle;
        if (jackpotManager != null) jackpotManager.OnDrawn += HandleJackpot;
        HandleCollectionsChanged();
    }

    void OnDestroy()
    {
        if (economyManager != null) economyManager.OnClicked -= HandleClick;
        if (caseOpener != null) caseOpener.OnCaseOpened -= HandleCaseOpened;
        if (tradeUpManager != null) tradeUpManager.OnContractSigned -= HandleContract;
        if (upgraderManager != null) upgraderManager.OnUpgradeWon -= HandleUpgradeWon;
        if (inventoryManager != null)
        {
            inventoryManager.OnItemsSold -= HandleItemsSold;
            inventoryManager.OnCollectionsChanged -= HandleCollectionsChanged;
            inventoryManager.OnCasesChanged -= Recheck;
        }
        if (rankManager != null) rankManager.OnRankUp -= HandleRankUp;
        if (coinflipManager != null) coinflipManager.OnFlipped -= HandleFlip;
        if (crashManager != null) crashManager.OnCashedOut -= HandleCrashCashout;
        if (battleManager != null) battleManager.OnBattleFinished -= HandleBattle;
        if (jackpotManager != null) jackpotManager.OnDrawn -= HandleJackpot;
    }

    private void HandleJackpot(JackpotResult r)
    {
        stats.jackpotsPlayed++;
        if (r.won)
        {
            stats.jackpotWins++;
            if (r.pot > stats.bestJackpotPot) stats.bestJackpotPot = (float)r.pot;
            if (r.playerChance < 0.10) stats.jackpotUnderdogWins++;
        }
        Recheck();
    }

    private void HandleBattle(BattleResult r)
    {
        if (!r.won) return;
        stats.battlesWon++;
        Recheck();
    }

    private void HandleFlip(CoinflipResult r)
    {
        if (!r.won) return;
        stats.coinflipWins++;
        Recheck();
    }

    private void HandleCrashCashout(CrashCashout r)
    {
        if (r.multiplier > stats.bestCrashCashout) stats.bestCrashCashout = r.multiplier;
        TrackItemValue(r.rewardItem);
        Recheck();
    }

    // Wołane przez InventoryAndSaveManager po wczytaniu zapisu / nowej grze. Ukończone wcześniej nie dają toastu.
    public void SetState(AchievementStats savedStats, List<string> savedClaimed)
    {
        stats = savedStats ?? new AchievementStats();
        claimed = new HashSet<string>(savedClaimed ?? new List<string>());
        HandleCollectionsChanged(false);
        completed = new HashSet<string>(All.Where(IsComplete).Select(a => a.id));
        ready = true;
        OnAchievementsChanged?.Invoke();
    }

    public List<string> GetClaimedList() => claimed.ToList();

    // ---------------------------------------------------------------- postęp

    public double GetProgress(AchievementDef a)
    {
        switch (a.stat)
        {
            case AchievementStat.Clicks: return stats.clicks;
            case AchievementStat.CasesOpened: return stats.casesOpened;
            case AchievementStat.CovertDrops: return stats.covertDrops;
            case AchievementStat.GoldDrops: return stats.goldDrops;
            case AchievementStat.BestDrop: return stats.bestDrop;
            case AchievementStat.Contracts: return stats.contracts;
            case AchievementStat.UpgradesWon: return stats.upgradesWon;
            case AchievementStat.ItemsSold: return stats.itemsSold;
            case AchievementStat.CoinflipWins: return stats.coinflipWins;
            case AchievementStat.CrashCashout: return stats.bestCrashCashout;
            case AchievementStat.BattlesWon: return stats.battlesWon;
            case AchievementStat.JackpotsPlayed: return stats.jackpotsPlayed;
            case AchievementStat.JackpotWins: return stats.jackpotWins;
            case AchievementStat.JackpotPot: return stats.bestJackpotPot;
            case AchievementStat.JackpotUnderdog: return stats.jackpotUnderdogWins;
            case AchievementStat.Rank: return rankManager != null ? rankManager.CurrentRank : 0;
            case AchievementStat.Collections: return completedCollections;
            case AchievementStat.Unlocks: return inventoryManager != null ? inventoryManager.purchasedCaseUnlocks.Count : 0;
            default: return 0;
        }
    }

    public bool IsComplete(AchievementDef a) => GetProgress(a) >= a.target;
    public bool IsClaimed(AchievementDef a) => claimed.Contains(a.id);
    public int ClaimableCount => All.Count(a => IsComplete(a) && !IsClaimed(a));
    public int CompletedCount => All.Count(IsComplete);

    public bool TryClaim(AchievementDef a)
    {
        if (a == null || IsClaimed(a) || !IsComplete(a)) return false;
        claimed.Add(a.id);
        if (a.rewardCredits > 0) economyManager.AddCredits(a.rewardCredits);
        if (a.rewardKeys > 0) economyManager.premiumKeys += a.rewardKeys;
        if (a.rewardXp > 0 && rankManager != null) rankManager.AddXp(a.rewardXp);
        inventoryManager.SaveGame();
        Debug.Log($"[OSIĄGNIĘCIE] Odebrano: {a.title} (+${a.rewardCredits:F2}, +{a.rewardKeys} kluczy, +{a.rewardXp} XP)");
        OnAchievementsChanged?.Invoke();
        return true;
    }

    // ---------------------------------------------------------------- zdarzenia z gry

    private void HandleClick()
    {
        stats.clicks++;
        // Kliknięcia są częste — sprawdzamy tylko, gdy licznik trafia w próg
        if (All.Any(a => a.stat == AchievementStat.Clicks && Math.Abs(a.target - stats.clicks) < 0.5)) Recheck();
    }

    private void HandleCaseOpened(WeaponCase c, DroppedItem item)
    {
        stats.casesOpened++;
        if (item != null && item.baseSkin != null)
        {
            if (item.baseSkin.rarity == "Gold") stats.goldDrops++;
            else if (item.baseSkin.rarity == "Covert") stats.covertDrops++;
        }
        TrackItemValue(item);
        Recheck();
    }

    private void HandleContract(DroppedItem result)
    {
        stats.contracts++;
        TrackItemValue(result);
        Recheck();
    }

    private void HandleUpgradeWon(DroppedItem reward)
    {
        stats.upgradesWon++;
        TrackItemValue(reward);
        Recheck();
    }

    private void HandleItemsSold(int count)
    {
        stats.itemsSold += count;
        Recheck();
    }

    private void HandleRankUp(int rank, double reward) => Recheck();

    private void HandleCollectionsChanged() => HandleCollectionsChanged(true);

    private void HandleCollectionsChanged(bool recheck)
    {
        if (inventoryManager == null || databaseManager == null || databaseManager.loadedDatabase == null) return;
        completedCollections = databaseManager.loadedDatabase.cases.Count(inventoryManager.IsCollectionComplete);
        if (recheck) Recheck();
    }

    private void TrackItemValue(DroppedItem item)
    {
        if (item != null && item.finalPrice > stats.bestDrop) stats.bestDrop = item.finalPrice;
    }

    // Nowo ukończone osiągnięcia -> toast w UI
    private void Recheck()
    {
        if (!ready) return;
        bool changed = false;
        foreach (AchievementDef a in All)
        {
            if (completed.Contains(a.id) || !IsComplete(a)) continue;
            completed.Add(a.id);
            changed = true;
            OnAchievementCompleted?.Invoke(a);
        }
        if (changed) OnAchievementsChanged?.Invoke();
    }
}
