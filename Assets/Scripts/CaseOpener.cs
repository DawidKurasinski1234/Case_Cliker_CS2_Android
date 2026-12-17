using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class CaseOpener : MonoBehaviour
{
    public DatabaseManager databaseManager;
    public EconomyManager economyManager;
    public InventoryAndSaveManager inventoryManager;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (databaseManager != null && databaseManager.loadedDatabase.cases.Count > 0)
            {
                WeaponCase targetCase = databaseManager.loadedDatabase.cases[0];

                if (economyManager.SpendCredits(targetCase.unlockCost))
                {
                    DroppedItem reward = OpenCase(targetCase);
                    inventoryManager.AddItemToInventory(reward);
                    string stTag = reward.isStatTrak ? "[StatTrak™] " : "";
                    Debug.Log($"OTWARTO! WYLOSOWANO: {stTag}{reward.baseSkin.name} ({reward.wear}) -> Wartość: ${reward.finalPrice:F2}");
                }
                else
                {
                    Debug.LogWarning($"Za mało kredytów! Koszt: ${targetCase.unlockCost:F2}, Masz: ${economyManager.credits:F2}");
                }
            }
        }
    }

    public DroppedItem OpenCase(WeaponCase targetCase)
    {
        string rolledRarity = RollRarity();
        List<WeaponSkin> matchingSkins = targetCase.skins.Where(s => s.rarity == rolledRarity).ToList();

        if (matchingSkins.Count == 0)
        {
            matchingSkins = targetCase.skins;
        }

        WeaponSkin selectedSkin = matchingSkins[Random.Range(0, matchingSkins.Count)];
        bool isStatTrak = Random.value <= 0.10f;

        float floatVal = Random.Range(0.0001f, 0.9999f);
        string wearName = GetWearName(floatVal);
        float wearMultiplier = GetWearPriceMultiplier(wearName);

        float calculatedPrice = selectedSkin.basePrice * wearMultiplier;
        if (isStatTrak) 
        {
            calculatedPrice *= 2.5f;
        }

        return new DroppedItem
        {
            uniqueId = Guid.NewGuid().ToString(),
            baseSkin = selectedSkin,
            isStatTrak = isStatTrak,
            wear = wearName,
            floatValue = floatVal,
            finalPrice = (float)Math.Round(calculatedPrice, 2)
        };
    }

    private string RollRarity()
    {
        float roll = Random.Range(0f, 100f);

        if (roll <= 79.92f) return "Mil-Spec";
        if (roll <= 95.90f) return "Restricted";
        if (roll <= 99.10f) return "Classified";
        if (roll <= 99.74f) return "Covert";
        return "Gold";
    }

    private string GetWearName(float f)
    {
        if (f < 0.07f) return "Factory New";
        if (f < 0.15f) return "Minimal Wear";
        if (f < 0.38f) return "Field-Tested";
        if (f < 0.45f) return "Well-Worn";
        return "Battle-Scarred";
    }

    private float GetWearPriceMultiplier(string wear)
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