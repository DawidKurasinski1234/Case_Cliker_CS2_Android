using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class BattleRound
{
    public WeaponCase container;
    public DroppedItem playerItem;
    public DroppedItem botItem;
}

public class BattleResult
{
    public string botName;
    public List<BattleRound> rounds = new List<BattleRound>();
    public double cost;
    public double playerTotal;
    public double botTotal;
    public bool won;
    public List<DroppedItem> loot = new List<DroppedItem>(); // przedmioty obu graczy, gdy wygrał gracz
}

// Bitwa na skrzynki 1v1 z botem: gracz wybiera do maxRounds pojemników (kolejne rundy), płaci za nie
// (skrzynka + klucz, jeśli potrzebny). W każdej rundzie obaj otwierają ten sam pojemnik — tymi samymi
// szansami co zwykłe otwieranie. Wygrywa wyższa łączna wartość i zabiera WSZYSTKIE przedmioty
// (remis: gracz). Oczekiwany zwrot = zwrot ze zwykłego otwierania, tylko z większą wariancją.
// Wynik jest losowany od razu w StartBattle; UI tylko go odkrywa runda po rundzie.
public class BattleManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public CaseOpener caseOpener;
    public InventoryAndSaveManager inventoryManager;
    public RankManager rankManager;

    public int maxRounds = 10;
    public string[] botNames = { "s1mpie", "ZywOne", "m0NEYbot", "NiKoLajt", "dev1ceBot", "Twistzz.exe", "ropzBOT", "b1tCoin" };

    public event Action<BattleResult> OnBattleFinished; // osiągnięcia

    public double GetRoundCost(WeaponCase c) =>
        c == null ? 0 : Math.Round(c.unlockCost + (c.NeedsKey ? economyManager.keyPrice : 0), 2);

    public double GetTotalCost(List<WeaponCase> rounds) => Math.Round(rounds.Sum(GetRoundCost), 2);

    public BattleResult StartBattle(List<WeaponCase> rounds, out string error)
    {
        error = null;
        if (rounds == null || rounds.Count == 0) { error = "Dodaj przynajmniej jedną skrzynkę"; return null; }
        if (rounds.Count > maxRounds) { error = $"Maksymalnie {maxRounds} rund"; return null; }
        if (rounds.Any(c => c == null || c.skins == null || c.skins.Count == 0 || !caseOpener.IsUnlocked(c)))
        {
            error = "Część skrzynek jest zablokowana";
            return null;
        }
        double cost = GetTotalCost(rounds);
        if (!economyManager.SpendCredits(cost)) { error = "Za mało środków!"; return null; }

        BattleResult result = new BattleResult
        {
            botName = botNames.Length > 0 ? botNames[Random.Range(0, botNames.Length)] : "BOT",
            cost = cost
        };
        foreach (WeaponCase c in rounds)
        {
            BattleRound round = new BattleRound { container = c, playerItem = caseOpener.OpenCase(c), botItem = caseOpener.OpenCase(c) };
            result.rounds.Add(round);
            result.playerTotal += round.playerItem.finalPrice;
            result.botTotal += round.botItem.finalPrice;
        }
        result.playerTotal = Math.Round(result.playerTotal, 2);
        result.botTotal = Math.Round(result.botTotal, 2);
        result.won = result.playerTotal >= result.botTotal;

        if (result.won)
        {
            foreach (BattleRound r in result.rounds)
            {
                result.loot.Add(r.playerItem);
                result.loot.Add(r.botItem);
            }
            inventoryManager.AddItemsToInventory(result.loot);
        }
        // XP jak za otwieranie (za skrzynki gracza)
        if (rankManager != null) rankManager.AddXp(rankManager.xpPerCaseOpened * rounds.Count);
        foreach (BattleRound r in result.rounds) caseOpener.NotifyOpened(r.container, r.playerItem);

        Debug.Log($"[BITWA] {rounds.Count} rund za ${cost:F2}: gracz ${result.playerTotal:F2} vs {result.botName} ${result.botTotal:F2} -> " +
                  (result.won ? $"WYGRANA ({result.loot.Count} przedmiotów)" : "PRZEGRANA"));
        OnBattleFinished?.Invoke(result);
        return result;
    }
}
