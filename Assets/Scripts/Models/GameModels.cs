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
    public bool noWear;    // naklejka / naszywka / przypinka: bez stanu, floatu i StatTraka
    public bool souvenir;  // skin z pakietu pamiątkowego: bez StatTraka, nie trafia do kontraktów
    public bool noStatTrak; // skin z kolekcji mapy / operacji: bez StatTraka (do kontraktów może trafić)

    public bool CanBeStatTrak => !noWear && !souvenir && !noStatTrak;
}

// Kategorie pojemników (WeaponCase.category); pusta wartość = skrzynka z bronią
public static class ContainerCategory
{
    public const string Case = "case";
    public const string Collection = "collection"; // kolekcje map i operacji (Gods and Monsters, Dust 2...)
    public const string Capsule = "capsule";
    public const string Pin = "pin";
    public const string Souvenir = "souvenir";
}

[Serializable]
public class WeaponCase
{
    public string id;
    public string name;
    public float unlockCost;   // cena zakupu samej skrzynki (klucz kupuje się osobno — EconomyManager.keyPrice)
    public int requiredRank;   // indeks rangi (RankManager.RankNames), od której skrzynka jest dostępna
    public string imageUrl;    // ikona skrzynki z CDN Steama
    public string category;    // ContainerCategory; puste = skrzynka z bronią
    public List<WeaponSkin> skins;

    public string Category => string.IsNullOrEmpty(category) ? ContainerCategory.Case : category;
    public bool NeedsKey => Category == ContainerCategory.Case; // jak w CS2: klucz tylko do skrzynek z bronią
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

// Liczniki do osiągnięć (AchievementManager)
[Serializable]
public class AchievementStats
{
    public long clicks;
    public int casesOpened;
    public int covertDrops;
    public int goldDrops;
    public float bestDrop;     // najdroższy zdobyty przedmiot
    public int contracts;
    public int upgradesWon;
    public int itemsSold;
    public int coinflipWins;
    public float bestCrashCashout; // najwyższy mnożnik wypłaty w Crashu
    public int battlesWon;
    public int jackpotsPlayed;
    public int jackpotWins;
    public float bestJackpotPot;     // najwyższa wygrana pula
    public int jackpotUnderdogWins;  // wygrane z szansą poniżej 10%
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
    public int offlineLevel;
    public List<DroppedItem> inventory = new List<DroppedItem>();
    public List<CaseStack> ownedCases = new List<CaseStack>();
    public int xp;
    public int clicksTowardXp;
    public List<string> unlockedCases = new List<string>(); // skrzynki odblokowane za kredyty (niezależnie od rangi)
    public List<string> collectedSkins = new List<string>();      // nazwy skinów kiedykolwiek zdobytych (kolekcje)
    public List<string> claimedCollections = new List<string>();  // id skrzynek, za których kolekcję odebrano nagrodę
    public AchievementStats achievementStats = new AchievementStats();
    public List<string> claimedAchievements = new List<string>();
    public string lastSaveTime;
}