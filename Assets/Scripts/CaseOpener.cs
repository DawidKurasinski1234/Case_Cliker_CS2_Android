using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Model jak w CS2: skrzynki to przedmioty (drop z klikania albo zakup), a otwarcie każdej wymaga klucza
// (klucz z puli EconomyManager.premiumKeys, a jeśli brak — automatyczny zakup za EconomyManager.keyPrice).
public class CaseOpener : MonoBehaviour
{
    public DatabaseManager databaseManager;
    public EconomyManager economyManager;
    public InventoryAndSaveManager inventoryManager;
    public RankManager rankManager;

    [Header("Dropy skrzynek z klikania")]
    [Tooltip("Szansa na drop skrzynki przy każdym kliknięciu (1/400 = średnio co 400 kliknięć)")]
    public float caseDropChancePerClick = 1f / 400f;

    [Header("Ceny")]
    [Tooltip("Jednorazowe odblokowanie skrzynki (po osiągnięciu wymaganej rangi) = tyle razy cena skrzynki")]
    public float unlockPriceMultiplier = 10f;
    [Tooltip("Sprzedaż skrzynki = taka część ceny zakupu")]
    public float caseSellRatio = 0.5f;

    [Header("Ceny pakietów kolekcji (liczone z cen skinów w środku)")]
    [Tooltip("Zwrot z pakietu kolekcji: cena = wartość oczekiwana dropu / ten współczynnik")]
    public float collectionRtp = 0.70f;
    [Tooltip("Minimalna cena pakietu = baza + naRangę x wymagana ranga (jak COLLECTION_MIN_* w Tools/gen_items_db.py)")]
    public float collectionMinBase = 1.00f;
    public float collectionMinPerRank = 0.25f;

    public event Action<WeaponCase> OnCaseDropped;
    public event Action<WeaponCase, DroppedItem> OnCaseOpened; // osiągnięcia

    void Start()
    {
        if (economyManager != null) economyManager.OnClicked += HandleClick;
    }

    void OnDestroy()
    {
        if (economyManager != null) economyManager.OnClicked -= HandleClick;
    }

#if UNITY_EDITOR
    // Skróty testowe — tylko w Edytorze: Spacja = otwórz pierwszą posiadaną skrzynkę, D = drop skrzynki
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.D)) DropRandomCase();
        if (Input.GetKeyDown(KeyCode.Space) && databaseManager != null && databaseManager.loadedDatabase != null)
        {
            WeaponCase owned = databaseManager.loadedDatabase.cases.FirstOrDefault(c => inventoryManager.GetCaseCount(c.id) > 0);
            if (owned != null) TryOpenCase(owned, out _);
        }
    }
#endif

    private List<WeaponCase> AllCases =>
        databaseManager != null && databaseManager.loadedDatabase != null ? databaseManager.loadedDatabase.cases : null;

    private void HandleClick()
    {
        if (Random.value < caseDropChancePerClick) DropRandomCase();
    }

    // Losowa skrzynka spośród odblokowanych na obecnej randze
    public WeaponCase DropRandomCase()
    {
        List<WeaponCase> cases = AllCases;
        if (cases == null) return null;

        // Z klikania wypadają tylko skrzynki z bronią (kapsułki, przypinki i pamiątki się kupuje)
        List<WeaponCase> unlocked = cases.Where(c => c.NeedsKey && IsUnlocked(c)).ToList();
        if (unlocked.Count == 0) return null;

        WeaponCase dropped = unlocked[Random.Range(0, unlocked.Count)];
        inventoryManager.AddCase(dropped.id, 1);
        Debug.Log($"[DROP] Skrzynka z klikania: {dropped.name}");
        OnCaseDropped?.Invoke(dropped);
        return dropped;
    }

    // Skrzynka dostępna = wymagana ranga ORAZ jednorazowy zakup. Skrzynki startowe (ranga 0) są darmowe.
    public bool IsUnlocked(WeaponCase targetCase)
    {
        if (!MeetsRank(targetCase)) return false;
        if (targetCase.requiredRank <= 0) return true;
        return inventoryManager != null && inventoryManager.IsCaseUnlockPurchased(targetCase.id);
    }

    public bool MeetsRank(WeaponCase targetCase)
    {
        return targetCase != null && (rankManager == null || rankManager.IsUnlocked(targetCase));
    }

    public double GetUnlockPrice(WeaponCase targetCase)
    {
        return Math.Round(targetCase.unlockCost * unlockPriceMultiplier, 2);
    }

    public double GetSellPrice(WeaponCase targetCase)
    {
        return Math.Round(targetCase.unlockCost * caseSellRatio, 2);
    }

    public bool TryUnlockCase(WeaponCase targetCase, out string error)
    {
        error = null;
        if (targetCase == null) { error = "Brak skrzynki"; return false; }
        if (IsUnlocked(targetCase)) return true;
        if (!MeetsRank(targetCase))
        {
            error = $"Najpierw zdobądź rangę: {RankManager.GetRankName(targetCase.requiredRank)}";
            return false;
        }
        if (!economyManager.SpendCredits(GetUnlockPrice(targetCase)))
        {
            error = "Za mało kredytów na odblokowanie!";
            return false;
        }

        inventoryManager.AddPurchasedUnlock(targetCase.id);
        Debug.Log($"[ODBLOKOWANIE] {targetCase.name} za ${GetUnlockPrice(targetCase):F2}");
        return true;
    }

    public bool TrySellCase(WeaponCase targetCase, out double earned, out string error)
    {
        error = null;
        earned = 0;
        if (targetCase == null || !inventoryManager.RemoveCase(targetCase.id, 1))
        {
            error = "Nie masz tej skrzynki";
            return false;
        }

        earned = GetSellPrice(targetCase);
        economyManager.AddCredits(earned);
        return true;
    }

    // Zakup wielu skrzynek naraz (KUP WIELE)
    public bool TryBuyCases(WeaponCase targetCase, int count, out string error)
    {
        error = null;
        if (targetCase == null || count <= 0) { error = "Brak skrzynki"; return false; }
        if (!IsUnlocked(targetCase))
        {
            error = MeetsRank(targetCase) ? "Najpierw odblokuj tę skrzynkę" : $"Wymagana ranga: {RankManager.GetRankName(targetCase.requiredRank)}";
            return false;
        }
        if (!economyManager.SpendCredits(GetBulkPrice(targetCase, count)))
        {
            error = "Za mało środków!";
            return false;
        }

        inventoryManager.AddCase(targetCase.id, count);
        return true;
    }

    public double GetBulkPrice(WeaponCase targetCase, int count)
    {
        return Math.Round((double)targetCase.unlockCost * count, 2);
    }

    // Ile skrzynek gracza stać (do przycisku MAX)
    public int GetMaxAffordable(WeaponCase targetCase)
    {
        if (targetCase == null || targetCase.unlockCost <= 0f) return 0;
        int n = (int)Math.Min(9999, Math.Floor(economyManager.credits / targetCase.unlockCost + 1e-9));
        while (n > 0 && GetBulkPrice(targetCase, n) > economyManager.credits) n--; // zaokrąglenie ceny w górę
        return n;
    }

    public bool TryBuyCase(WeaponCase targetCase, out string error)
    {
        error = null;
        if (targetCase == null) { error = "Brak skrzynki"; return false; }
        if (!IsUnlocked(targetCase))
        {
            error = MeetsRank(targetCase)
                ? "Najpierw odblokuj tę skrzynkę"
                : $"Wymagana ranga: {RankManager.GetRankName(targetCase.requiredRank)}";
            return false;
        }
        if (!economyManager.SpendCredits(targetCase.unlockCost))
        {
            error = "Za mało kredytów na skrzynkę!";
            return false;
        }

        inventoryManager.AddCase(targetCase.id, 1);
        return true;
    }

    // Zużywa skrzynkę i klucz (albo kupuje klucz za kredyty), losuje przedmiot, dodaje go do ekwipunku i daje XP.
    // Zwraca null i komunikat w error, jeśli się nie da.
    public DroppedItem TryOpenCase(WeaponCase targetCase, out string error)
    {
        error = null;
        if (targetCase == null || targetCase.skins == null || targetCase.skins.Count == 0)
        {
            error = "Ta skrzynka jest pusta";
            return null;
        }
        if (inventoryManager.GetCaseCount(targetCase.id) <= 0)
        {
            error = "Nie masz tej skrzynki — kup ją albo zdobądź z klikania!";
            return null;
        }
        if (targetCase.NeedsKey && !economyManager.SpendKey() && !economyManager.SpendCredits(economyManager.keyPrice))
        {
            error = $"Brak klucza i za mało kredytów (klucz: ${economyManager.keyPrice:F2})";
            return null;
        }

        inventoryManager.RemoveCase(targetCase.id, 1);
        DroppedItem reward = OpenCase(targetCase);
        inventoryManager.AddItemToInventory(reward);
        if (rankManager != null) rankManager.AddXp(rankManager.xpPerCaseOpened);
        OnCaseOpened?.Invoke(targetCase, reward);

        string stTag = reward.isStatTrak ? "[StatTrak™] " : "";
        Debug.Log($"OTWARTO {targetCase.name}: {stTag}{reward.baseSkin.name} ({reward.wear}) -> Wartość: ${reward.finalPrice:F2}");
        return reward;
    }

    // Cena pakietu kolekcji z aktualnych cen skinów (po pobraniu cen ze Steam stare kolekcje z drogimi skinami
    // drożeją, a ich zwrot zostaje ok. collectionRtp). Wołane po każdej aktualizacji cen.
    public void RepriceCollections()
    {
        if (databaseManager == null || databaseManager.loadedDatabase == null) return;
        int changed = 0;
        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            if (c.Category != ContainerCategory.Collection || c.skins == null || c.skins.Count == 0) continue;
            double ev = GetExpectedDropValue(c);
            double floor = collectionMinBase + collectionMinPerRank * c.requiredRank;
            float cost = (float)Math.Round(Math.Max(floor, ev / collectionRtp), 2);
            if (Math.Abs(cost - c.unlockCost) > 0.005f) { c.unlockCost = cost; changed++; }
        }
        if (changed > 0) Debug.Log($"[CENY] Przeliczono ceny {changed} pakietów kolekcji");
    }

    // Wartość oczekiwana dropu z pojemnika bez noży (szanse jak w RollTier, bez bonusu Szczęścia),
    // uśredniona po stanach zużycia (rozkład floatu 0..1) i StatTraku
    public double GetExpectedDropValue(WeaponCase c)
    {
        List<string> present = TierOrder.Where(t => c.skins.Any(s => s.rarity == t)).ToList();
        if (present.Count == 0) return 0;
        double total = 0;
        for (int i = 0; i < present.Count; i++) total += Math.Pow(5, -i);

        (string wear, float p)[] wears =
        {
            ("Factory New", 0.07f), ("Minimal Wear", 0.08f), ("Field-Tested", 0.23f), ("Well-Worn", 0.07f), ("Battle-Scarred", 0.55f)
        };
        double ev = 0;
        for (int i = 0; i < present.Count; i++)
        {
            List<WeaponSkin> group = c.skins.Where(s => s.rarity == present[i]).ToList();
            double tierAvg = 0;
            foreach (WeaponSkin s in group)
            {
                double v = 0;
                if (s.noWear) v = CalculatePrice(s, "", false);
                else foreach ((string wear, float p) in wears) v += p * CalculatePrice(s, wear, false);
                if (s.CanBeStatTrak) v *= 0.9 + 0.1 * StatTrakMultiplier; // 10% szans na StatTrak
                tierAvg += v / group.Count;
            }
            ev += Math.Pow(5, -i) / total * tierAvg;
        }
        return ev;
    }

    // Otwarcie poza TryOpenCase (np. w bitwie) — tylko powiadomienie dla osiągnięć
    public void NotifyOpened(WeaponCase targetCase, DroppedItem item)
    {
        OnCaseOpened?.Invoke(targetCase, item);
    }

    // Losowanie skina z danej skrzynki (rzadkość wg szans CS2 + Szczęście). Używane przy otwieraniu
    // i do wypełnienia paska ruletki (te same szanse co prawdziwy drop).
    public WeaponSkin RollSkin(WeaponCase targetCase)
    {
        string rolledRarity = targetCase.NeedsKey ? RollRarity() : RollTier(targetCase);
        List<WeaponSkin> matchingSkins = targetCase.skins.Where(s => s.rarity == rolledRarity).ToList();

        if (matchingSkins.Count == 0)
        {
            matchingSkins = targetCase.skins;
        }

        return matchingSkins[Random.Range(0, matchingSkins.Count)];
    }

    public DroppedItem OpenCase(WeaponCase targetCase)
    {
        WeaponSkin selectedSkin = RollSkin(targetCase);
        bool isStatTrak = selectedSkin.CanBeStatTrak && Random.value <= 0.10f;

        // Naklejki, naszywki i przypinki nie mają stanu ani floatu
        float floatVal = selectedSkin.noWear ? 0f : Random.Range(0.0001f, 0.9999f);
        string wearName = selectedSkin.noWear ? "" : GetWearName(floatVal);

        return new DroppedItem
        {
            uniqueId = Guid.NewGuid().ToString(),
            baseSkin = selectedSkin,
            caseId = targetCase.id,
            isStatTrak = isStatTrak,
            wear = wearName,
            floatValue = floatVal,
            finalPrice = CalculatePrice(selectedSkin, wearName, isStatTrak)
        };
    }

    // Cena przedmiotu: cena odniesienia skina (Field-Tested, z rynku Steam albo bazowa) x stan x StatTrak.
    // Używane przy dropie i przy przeliczaniu ekwipunku po aktualizacji cen.
    public static float CalculatePrice(WeaponSkin skin, string wear, bool isStatTrak)
    {
        if (skin.noWear) return (float)Math.Round(skin.basePrice, 2);
        float price = skin.basePrice * GetWearPriceMultiplier(wear);
        if (isStatTrak && skin.CanBeStatTrak) price *= StatTrakMultiplier;
        return (float)Math.Round(price, 2);
    }

    public const float StatTrakMultiplier = 2.5f;

    // Bazowe szanse CS2 (%) dla Restricted, Classified, Covert, Gold — reszta to Mil-Spec.
    // Ulepszenie Szczęścia mnoży szanse na wszystko lepsze niż Mil-Spec.
    private static readonly float[] BaseRareChances = { 15.98f, 3.20f, 0.64f, 0.26f };
    private static readonly string[] RareNames = { "Restricted", "Classified", "Covert", "Gold" };

    // Szansa (%) na drop lepszy niż Mil-Spec przy danym poziomie Szczęścia — do wyświetlania w UI
    public float GetBetterThanMilSpecChance(int luckLevel)
    {
        float sum = 0f;
        foreach (float c in BaseRareChances) sum += c;
        return sum * economyManager.GetLuckMultiplier(luckLevel);
    }

    private string RollRarity()
    {
        float mult = economyManager != null ? economyManager.GetLuckMultiplier(economyManager.luckLevel) : 1f;
        float roll = Random.Range(0f, 100f);

        // Od najrzadszej: Gold, Covert, Classified, Restricted
        float threshold = 0f;
        for (int i = BaseRareChances.Length - 1; i >= 0; i--)
        {
            threshold += BaseRareChances[i] * mult;
            if (roll < threshold) return RareNames[i];
        }
        return "Mil-Spec";
    }

    // Kapsułki, przypinki, pamiątki: najniższa rzadkość w pojemniku ma wagę 1, każda kolejna 5x mniejszą
    // (jak w CS2: 80% / 16% / 3.2% / 0.64% ...). Szczęście mnoży wagi wszystkiego powyżej najniższej rzadkości.
    private static readonly string[] TierOrder = { "Consumer", "Industrial", "Mil-Spec", "Restricted", "Classified", "Covert", "Gold" };

    private string RollTier(WeaponCase targetCase)
    {
        float mult = economyManager != null ? economyManager.GetLuckMultiplier(economyManager.luckLevel) : 1f;
        List<string> present = TierOrder.Where(t => targetCase.skins.Any(s => s.rarity == t)).ToList();
        if (present.Count == 0) return null;

        float[] weights = new float[present.Count];
        float total = 0f;
        for (int i = 0; i < present.Count; i++)
        {
            weights[i] = Mathf.Pow(5f, -i) * (i > 0 ? mult : 1f);
            total += weights[i];
        }

        float roll = Random.Range(0f, total);
        for (int i = present.Count - 1; i > 0; i--)
        {
            if (roll < weights[i]) return present[i];
            roll -= weights[i];
        }
        return present[0];
    }

    public static string GetWearName(float f)
    {
        if (f < 0.07f) return "Factory New";
        if (f < 0.15f) return "Minimal Wear";
        if (f < 0.38f) return "Field-Tested";
        if (f < 0.45f) return "Well-Worn";
        return "Battle-Scarred";
    }

    // Muszą zgadzać się z WEAR_MULT w Tools/fetch_prices.py (przeliczanie cen z rynku na Field-Tested)
    public static float GetWearPriceMultiplier(string wear)
    {
        switch (wear)
        {
            case "Factory New": return 2.2f;
            case "Minimal Wear": return 1.4f;
            case "Field-Tested": return 1.0f;
            case "Well-Worn": return 0.8f;
            case "Battle-Scarred": return 0.65f;
            default: return 1.0f;
        }
    }
}