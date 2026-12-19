using System;
using System.Collections.Generic;
using System.Linq;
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

// Proponowany przedmiot do wygrania w trybie skinów (konkretny skin + stan + StatTrak, z ceną)
public class UpgradeTarget
{
    public WeaponSkin skin;
    public string caseId;
    public string wear;
    public bool statTrak;
    public float price;
}

// Wynik ulepszenia skinów: wkład przepada, a przy wygranej do ekwipunku trafia proponowany przedmiot
public class SkinUpgradeResult
{
    public double betValue;
    public float effectiveMultiplier; // cena celu / wartość wkładu
    public float winChance;
    public float roll;
    public bool won;
    public DroppedItem reward;        // null przy przegranej
}

// Minigra Upgrader: gracz stawia kredyty albo skiny, wybiera mnożnik i kręci kołem szansy.
// Szansa = RTP / mnożnik, więc oczekiwany zwrot zawsze wynosi RTP (domyślnie 92%).
// W trybie skinów mnożnik wyznacza docelową wartość (wkład x mnożnik), a gra proponuje przedmioty o cenie
// najbliższej tej wartości; szansa liczona jest z RZECZYWISTEGO mnożnika (cena celu / wartość wkładu).
public class UpgraderManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public DatabaseManager databaseManager;
    public InventoryAndSaveManager inventoryManager;

    [Header("Tryb skinów")]
    public int maxBetItems = 10;
    [Tooltip("Cel musi być wart co najmniej tyle razy więcej niż wkład")]
    public float minSkinMultiplier = 1.2f;
    [Tooltip("Maksymalna szansa na wygraną (dla bardzo niskich mnożników)")]
    public float maxWinChance = 0.80f;

    // Typowy float dla każdego stanu (do wyceny propozycji) i zakresy floatu (do wylosowania nagrody)
    private static readonly string[] Wears = { "Factory New", "Minimal Wear", "Field-Tested", "Well-Worn", "Battle-Scarred" };
    private static readonly float[] WearMin = { 0.0001f, 0.07f, 0.15f, 0.38f, 0.45f };
    private static readonly float[] WearMax = { 0.0699f, 0.1499f, 0.3799f, 0.4499f, 0.9999f };
    private static readonly string[] NoWear = { "" };

    [Range(0.5f, 1f)]
    public float rtp = 0.92f;
    public float[] multipliers = { 1.5f, 2.0f, 5.0f, 10.0f };
    public double minBet = 0.10;

    public float GetWinChance(float multiplier)
    {
        return multiplier <= 0f ? 0f : Mathf.Clamp01(rtp / multiplier);
    }

    public float GetSkinWinChance(double betValue, float targetPrice)
    {
        if (betValue <= 0 || targetPrice <= 0f) return 0f;
        return Mathf.Clamp(rtp * (float)(betValue / targetPrice), 0f, maxWinChance);
    }

    // Propozycje celu: przedmioty (każdy skin w każdym stanie, zwykły i StatTrak) o cenie najbliższej
    // wkład x mnożnik, nie tańsze niż wkład x minSkinMultiplier. Posortowane od najbliższej ceny.
    public List<UpgradeTarget> GetTargetSuggestions(double betValue, float multiplier, int count = 12)
    {
        List<UpgradeTarget> result = new List<UpgradeTarget>();
        if (betValue <= 0 || databaseManager == null || databaseManager.loadedDatabase == null) return result;

        double wanted = betValue * multiplier;
        double minimum = betValue * minSkinMultiplier;
        HashSet<string> seen = new HashSet<string>();
        List<UpgradeTarget> all = new List<UpgradeTarget>();

        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            foreach (WeaponSkin skin in c.skins)
            {
                if (!seen.Add(skin.name)) continue; // noże / naklejki powtarzają się w wielu pojemnikach
                string[] wears = skin.noWear ? NoWear : Wears;
                int stVariants = skin.CanBeStatTrak ? 2 : 1;
                foreach (string wear in wears)
                {
                    for (int st = 0; st < stVariants; st++)
                    {
                        float price = CaseOpener.CalculatePrice(skin, wear, st == 1);
                        if (price < minimum) continue;
                        all.Add(new UpgradeTarget { skin = skin, caseId = c.id, wear = wear, statTrak = st == 1, price = price });
                    }
                }
            }
        }

        // Najbliższe docelowej wartości; przy remisie zwykły przed StatTrakiem
        result.AddRange(all
            .OrderBy(t => Math.Abs(t.price - wanted))
            .ThenBy(t => t.statTrak)
            .Take(count)
            .OrderBy(t => t.price));
        return result;
    }

    // Zabiera wkład (skiny) i od razu rozlicza wynik — przy wygranej nagroda trafia do ekwipunku natychmiast
    // (żeby nie przepadła, jeśli gracz zamknie grę w trakcie animacji koła).
    public SkinUpgradeResult PlaySkins(List<DroppedItem> bet, UpgradeTarget target, out string error)
    {
        error = null;
        if (bet == null || bet.Count == 0) { error = "Wybierz skiny do ulepszenia"; return null; }
        if (bet.Count > maxBetItems) { error = $"Maksymalnie {maxBetItems} skinów naraz"; return null; }
        if (target == null) { error = "Wybierz przedmiot do wygrania"; return null; }
        if (bet.Any(i => !inventoryManager.playerInventory.Contains(i))) { error = "Część skinów nie jest już w ekwipunku"; return null; }

        double betValue = Math.Round(bet.Sum(i => (double)i.finalPrice), 2);
        if (target.price < betValue * minSkinMultiplier) { error = "Cel jest za tani względem wkładu"; return null; }

        float chance = GetSkinWinChance(betValue, target.price);
        float roll = Random.value;
        bool won = roll < chance;

        DroppedItem reward = null;
        if (won)
        {
            int w = Array.IndexOf(Wears, target.wear);
            float floatValue = target.skin.noWear ? 0f
                : w >= 0 ? Random.Range(WearMin[w], WearMax[w]) : Random.Range(0.0001f, 0.9999f);
            reward = new DroppedItem
            {
                uniqueId = Guid.NewGuid().ToString(),
                baseSkin = target.skin,
                caseId = target.caseId,
                isStatTrak = target.statTrak,
                wear = target.wear,
                floatValue = floatValue,
                finalPrice = target.price
            };
        }

        inventoryManager.RemoveItems(bet);
        if (reward != null) inventoryManager.AddItemToInventory(reward);

        Debug.Log($"[UPGRADER SKINY] {bet.Count} szt. (${betValue:F2}) -> {target.skin.name} ({target.wear}) ${target.price:F2}, szansa {chance:P2}, rzut {roll:F4} -> {(won ? "WYGRANA" : "PRZEGRANA")}");

        return new SkinUpgradeResult
        {
            betValue = betValue,
            effectiveMultiplier = (float)(target.price / betValue),
            winChance = chance,
            roll = roll,
            won = won,
            reward = reward
        };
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
