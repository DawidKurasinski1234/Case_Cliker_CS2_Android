using System;
using System.Collections.Generic;

[Serializable]
public class WeaponSkin
{
    public string id;
    public string name;
    public string rarity;
    public float basePrice;
    public string imageUrl;
}

[Serializable]
public class WeaponCase
{
    public string id;
    public string name;
    public float unlockCost;   // cena zakupu samej skrzynki (klucz kupuje się osobno — EconomyManager.keyPrice)
    public int requiredRank;   // indeks rangi (RankManager.RankNames), od której skrzynka jest dostępna
    public string imageUrl;    // ikona skrzynki z CDN Steama
    public List<WeaponSkin> skins;
}

[Serializable]
public class CaseDatabase
{
    public List<WeaponCase> cases;
}

[Serializable]
public class DroppedItem
{
    public string uniqueId;
    public WeaponSkin baseSkin;
    public string caseId;      // skrzynka (kolekcja) pochodzenia — potrzebna w kontraktach
    public bool isStatTrak;
    public string wear;
    public float floatValue;
    public float finalPrice;
}

// Posiadane (jeszcze nieotwarte) skrzynki danego typu
[Serializable]
public class CaseStack
{
    public string caseId;
    public int count;
}

[Serializable]
public class SaveData
{
    public int saveVersion;
    public double credits;
    public int premiumKeys;
    public int clickUpgradeLevel;
    public int botLevel;
    public int luckLevel;
    public List<DroppedItem> inventory = new List<DroppedItem>();
    public List<CaseStack> ownedCases = new List<CaseStack>();
    public int xp;
    public int clicksTowardXp;
    public List<string> unlockedCases = new List<string>(); // skrzynki odblokowane za kredyty (niezależnie od rangi)
    public List<string> collectedSkins = new List<string>();      // nazwy skinów kiedykolwiek zdobytych (kolekcje)
    public List<string> claimedCollections = new List<string>();  // id skrzynek, za których kolekcję odebrano nagrodę
    public string lastSaveTime;
}