using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

// Kontrakty wymiany (trade-up) jak w CS2:
//  - 10 przedmiotów tej samej rzadkości -> 1 przedmiot o stopień rzadszy (Mil-Spec -> Restricted -> Classified -> Covert),
//  - 5 x Covert -> nóż / rękawice (Gold),
//  - każdy włożony przedmiot to równa część szansy na swoją skrzynkę, dzielona po równo między jej przedmioty wyższej rzadkości,
//  - StatTrak tylko ze StatTrakami (wynik też StatTrak),
//  - float wyniku = średni float wkładu (u nas skiny mają pełny zakres 0..1).
public class TradeUpManager : MonoBehaviour
{
    public DatabaseManager databaseManager;
    public InventoryAndSaveManager inventoryManager;
    public RankManager rankManager;

    [Header("XP za kontrakt (wg rzadkości wkładu: Mil-Spec, Restricted, Classified, Covert)")]
    public int[] xpByInputTier = { 5, 7, 10, 10 };
    [Tooltip("XP za kontrakt z przedmiotów Consumer / Industrial (kolekcje map)")]
    public int xpLowTier = 3;

    public event Action<DroppedItem> OnContractSigned; // osiągnięcia

    public static readonly string[] TradeableRarities = { "Mil-Spec", "Restricted", "Classified", "Covert" };

    public struct Outcome
    {
        public WeaponSkin skin;
        public string caseId;
        public float chance; // 0..1
    }

    private Dictionary<string, WeaponCase> caseById;
    private Dictionary<string, WeaponCase> caseBySkinName;

    // ---------------------------------------------------------------- zasady

    public static string NextRarity(string rarity)
    {
        switch (rarity)
        {
            case "Consumer": return "Industrial";
            case "Industrial": return "Mil-Spec";
            case "Mil-Spec": return "Restricted";
            case "Restricted": return "Classified";
            case "Classified": return "Covert";
            case "Covert": return "Gold";
            default: return null;
        }
    }

    public static int RequiredCount(string rarity)
    {
        return rarity == "Covert" ? 5 : 10;
    }

    // Czy przedmiot w ogóle może trafić do kontraktu (rzadkość + jego skrzynka ma wyższą rzadkość)
    public bool IsTradeable(DroppedItem item)
    {
        if (item == null || item.baseSkin == null) return false;
        if (item.baseSkin.noWear || item.baseSkin.souvenir) return false; // naklejki, przypinki, pamiątki — jak w CS2
        string next = NextRarity(item.baseSkin.rarity);
        if (next == null) return false;
        WeaponCase source = CaseOf(item);
        // Kontrakty jak w CS2: skiny ze skrzynek i z kolekcji map / operacji
        bool tradeableSource = source != null && (source.NeedsKey || source.Category == ContainerCategory.Collection);
        return tradeableSource && source.skins.Any(s => s.rarity == next);
    }

    // Czy można dodać przedmiot do obecnego wkładu (pusty powód = tak)
    public string WhyCannotAdd(List<DroppedItem> contract, DroppedItem item)
    {
        if (contract.Contains(item)) return "Już w kontrakcie";
        if (!IsTradeable(item)) return "Tego przedmiotu nie można użyć w kontrakcie";
        if (contract.Count == 0) return "";

        DroppedItem first = contract[0];
        if (item.baseSkin.rarity != first.baseSkin.rarity) return $"Kontrakt wymaga przedmiotów {first.baseSkin.rarity}";
        if (item.isStatTrak != first.isStatTrak) return "Nie można mieszać StatTrak™ ze zwykłymi";
        if (contract.Count >= RequiredCount(first.baseSkin.rarity)) return "Kontrakt jest pełny";
        return "";
    }

    public bool IsComplete(List<DroppedItem> contract)
    {
        return contract.Count > 0 && contract.Count == RequiredCount(contract[0].baseSkin.rarity);
    }

    public int GetXpReward(List<DroppedItem> contract)
    {
        if (contract.Count == 0) return 0;
        string rarity = contract[0].baseSkin.rarity;
        if (rarity == "Consumer" || rarity == "Industrial") return xpLowTier;
        int tier = Array.IndexOf(TradeableRarities, rarity);
        return tier >= 0 && tier < xpByInputTier.Length ? xpByInputTier[tier] : 0;
    }

    public float GetAverageFloat(List<DroppedItem> contract)
    {
        return contract.Count == 0 ? 0f : contract.Average(i => i.floatValue);
    }

    // Możliwe wyniki z szansami. Szanse liczone dla obecnego wkładu (także niepełnego — jako podgląd).
    public List<Outcome> GetOutcomes(List<DroppedItem> contract)
    {
        List<Outcome> result = new List<Outcome>();
        if (contract.Count == 0) return result;

        string next = NextRarity(contract[0].baseSkin.rarity);
        Dictionary<string, Outcome> byName = new Dictionary<string, Outcome>();
        float share = 1f / contract.Count;

        foreach (DroppedItem item in contract)
        {
            WeaponCase source = CaseOf(item);
            if (source == null) continue;
            List<WeaponSkin> pool = source.skins.Where(s => s.rarity == next).ToList();
            if (pool.Count == 0) continue;

            foreach (WeaponSkin skin in pool)
            {
                float chance = share / pool.Count;
                if (byName.TryGetValue(skin.name, out Outcome existing))
                {
                    existing.chance += chance;
                    byName[skin.name] = existing;
                }
                else
                {
                    byName[skin.name] = new Outcome { skin = skin, caseId = source.id, chance = chance };
                }
            }
        }

        result.AddRange(byName.Values);
        result.Sort((a, b) => b.chance.CompareTo(a.chance));
        return result;
    }

    // Szansa na każdą skrzynkę (do podglądu): nazwa skrzynki -> szansa
    public List<KeyValuePair<string, float>> GetCaseChances(List<DroppedItem> contract)
    {
        Dictionary<string, float> chances = new Dictionary<string, float>();
        foreach (Outcome o in GetOutcomes(contract))
        {
            string name = caseById != null && caseById.TryGetValue(o.caseId, out WeaponCase c) ? c.name : o.caseId;
            chances.TryGetValue(name, out float v);
            chances[name] = v + o.chance;
        }
        return chances.OrderByDescending(p => p.Value).ToList();
    }

    // Cena wyniku przy obecnym wkładzie (stan wynika ze średniego floatu)
    public float GetOutcomePrice(List<DroppedItem> contract, Outcome outcome)
    {
        string wear = CaseOpener.GetWearName(GetAverageFloat(contract));
        bool st = contract.Count > 0 && contract[0].isStatTrak;
        return CaseOpener.CalculatePrice(outcome.skin, wear, st);
    }

    // ---------------------------------------------------------------- podpisanie

    // Zabiera wkład, losuje wynik, dodaje go do ekwipunku i daje XP. Zwraca null i komunikat w error, jeśli się nie da.
    public DroppedItem SignContract(List<DroppedItem> contract, out string error)
    {
        error = null;
        if (!IsComplete(contract))
        {
            error = contract.Count == 0
                ? "Dodaj przedmioty do kontraktu"
                : $"Potrzeba {RequiredCount(contract[0].baseSkin.rarity)} przedmiotów";
            return null;
        }
        if (contract.Any(i => !inventoryManager.playerInventory.Contains(i)))
        {
            error = "Część przedmiotów nie jest już w ekwipunku";
            return null;
        }

        List<Outcome> outcomes = GetOutcomes(contract);
        if (outcomes.Count == 0)
        {
            error = "Brak możliwych wyników";
            return null;
        }

        // Losowanie ważone szansą
        float roll = Random.value;
        Outcome picked = outcomes[outcomes.Count - 1];
        foreach (Outcome o in outcomes)
        {
            roll -= o.chance;
            if (roll <= 0f) { picked = o; break; }
        }

        float floatValue = Mathf.Clamp(GetAverageFloat(contract), 0.0001f, 0.9999f);
        string wear = CaseOpener.GetWearName(floatValue);
        bool statTrak = contract[0].isStatTrak;
        int xp = GetXpReward(contract);

        DroppedItem result = new DroppedItem
        {
            uniqueId = Guid.NewGuid().ToString(),
            baseSkin = picked.skin,
            caseId = picked.caseId,
            isStatTrak = statTrak,
            wear = wear,
            floatValue = floatValue,
            finalPrice = CaseOpener.CalculatePrice(picked.skin, wear, statTrak)
        };

        inventoryManager.RemoveItems(contract);
        inventoryManager.AddItemToInventory(result);
        if (rankManager != null) rankManager.AddXp(xp);
        OnContractSigned?.Invoke(result);

        Debug.Log($"[KONTRAKT] {contract.Count} x {contract[0].baseSkin.rarity} -> {result.baseSkin.name} ({wear}), ${result.finalPrice:F2}, +{xp} XP");
        return result;
    }

    // ---------------------------------------------------------------- skrzynka (kolekcja) przedmiotu

    public WeaponCase CaseOf(DroppedItem item)
    {
        BuildLookups();
        if (caseById == null) return null;
        if (!string.IsNullOrEmpty(item.caseId) && caseById.TryGetValue(item.caseId, out WeaponCase byId)) return byId;
        // Stare przedmioty (sprzed zapisywania caseId): szukamy skrzynki po nazwie skina
        return item.baseSkin != null && caseBySkinName.TryGetValue(item.baseSkin.name, out WeaponCase byName) ? byName : null;
    }

    private void BuildLookups()
    {
        if (caseById != null || databaseManager == null || databaseManager.loadedDatabase == null) return;
        caseById = new Dictionary<string, WeaponCase>();
        caseBySkinName = new Dictionary<string, WeaponCase>();
        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            caseById[c.id] = c;
            foreach (WeaponSkin s in c.skins)
            {
                if (!caseBySkinName.ContainsKey(s.name)) caseBySkinName[s.name] = c;
            }
        }
    }
}
