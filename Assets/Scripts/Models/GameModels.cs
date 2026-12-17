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
    public float unlockCost;
    public string imageUrl; // opcjonalne — ikona skrzynki z CDN Steama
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
    public bool isStatTrak;
    public string wear;
    public float floatValue;
    public float finalPrice;
}

[Serializable]
public class SaveData
{
    public double credits;
    public int premiumKeys;
    public int clickUpgradeLevel;
    public int botLevel;
    public List<DroppedItem> inventory = new List<DroppedItem>();
    public string lastSaveTime;
}