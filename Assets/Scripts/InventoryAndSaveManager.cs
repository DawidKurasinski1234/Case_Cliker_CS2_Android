using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class InventoryAndSaveManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public DatabaseManager databaseManager; // do odświeżania danych skinów (np. linków do obrazków) w starych zapisach
    public RankManager rankManager;
    public List<DroppedItem> playerInventory = new List<DroppedItem>();
    public List<CaseStack> ownedCases = new List<CaseStack>();
    public List<string> purchasedCaseUnlocks = new List<string>(); // jednorazowe odblokowania skrzynek za kredyty

    [Header("Kolekcje")]
    [Tooltip("Nagroda za skompletowanie kolekcji: tyle skrzynek z tej kolekcji (bez kluczy)")]
    public int collectionRewardCases = 50;
    public List<string> claimedCollections = new List<string>();
    private HashSet<string> collectedSkins = new HashSet<string>(); // skiny kiedykolwiek zdobyte (nie znikają po sprzedaży)
    public event Action OnCollectionsChanged;

    // Zmiana wersji = zapis ze starą ekonomią zostaje zignorowany (nowa gra). 2: skrzynka + klucz, rangi, nowy balans.
    public const int CurrentSaveVersion = 2;

    [Tooltip("Co ile sekund zapisywać grę automatycznie (kredyty z klikania nie wywołują zapisu same z siebie)")]
    public float autoSaveInterval = 30f;

    // UI nasłuchuje tego zdarzenia, żeby przebudować siatkę ekwipunku
    public event Action OnInventoryChanged;
    public event Action OnCasesChanged;
    public event Action<int> OnItemsSold; // ile przedmiotów sprzedano (osiągnięcia)
    public AchievementManager achievementManager;

    private string saveFilePath;
    private float autoSaveTimer;

    void Awake()
    {
        // Ścieżka bezpieczna na Androidzie i PC
        saveFilePath = Path.Combine(Application.persistentDataPath, "cs2_clicker_save.json");
    }

    void Start()
    {
        LoadGame();
    }

    void Update()
    {
        autoSaveTimer += Time.unscaledDeltaTime;
        if (autoSaveTimer >= autoSaveInterval)
        {
            autoSaveTimer = 0f;
            SaveGame();
        }

#if UNITY_EDITOR
        // Skrót testowy — tylko w Edytorze (klawisz S = sprzedaj najstarszego skina z ekwipunku)
        if (Input.GetKeyDown(KeyCode.S))
        {
            if (playerInventory.Count > 0)
            {
                SellItem(playerInventory[0]);
            }
            else
            {
                Debug.Log("Ekwipunek jest pusty! Najpierw wylosuj skina Spacją.");
            }
        }
#endif
    }

    // Kilka przedmiotów naraz (np. łup z bitwy) — jeden zapis i jedno odświeżenie UI
    public void AddItemsToInventory(List<DroppedItem> items)
    {
        if (items == null || items.Count == 0) return;
        bool newCollected = false;
        foreach (DroppedItem item in items)
        {
            playerInventory.Add(item);
            if (item.baseSkin != null && collectedSkins.Add(item.baseSkin.name)) newCollected = true;
        }
        if (newCollected) OnCollectionsChanged?.Invoke();
        SaveGame();
        OnInventoryChanged?.Invoke();
    }

    public void AddItemToInventory(DroppedItem newItem)
    {
        playerInventory.Add(newItem);
        if (newItem.baseSkin != null && collectedSkins.Add(newItem.baseSkin.name)) OnCollectionsChanged?.Invoke();
        SaveGame();
        OnInventoryChanged?.Invoke();
        Debug.Log($"Dodano do ekwipunku: {newItem.baseSkin.name}. Łącznie przedmiotów: {playerInventory.Count}");
    }

    public void SellItem(DroppedItem itemToSell)
    {
        if (playerInventory.Contains(itemToSell))
        {
            playerInventory.Remove(itemToSell);
            economyManager.AddCredits(itemToSell.finalPrice);
            OnItemsSold?.Invoke(1);
            SaveGame();
            OnInventoryChanged?.Invoke();
            Debug.Log($"SPRZEDANO: {itemToSell.baseSkin.name} za +${itemToSell.finalPrice:F2} | Portfel: ${economyManager.credits:F2} | Zostało skinów: {playerInventory.Count}");
        }
    }

    // Usunięcie kilku przedmiotów naraz (np. wkład kontraktu) — jeden zapis zamiast wielu
    public void RemoveItems(List<DroppedItem> items)
    {
        int removed = 0;
        foreach (DroppedItem item in items)
        {
            if (playerInventory.Remove(item)) removed++;
        }
        if (removed == 0) return;
        SaveGame();
        OnInventoryChanged?.Invoke();
    }

    // Sprzedaż wybranych przedmiotów naraz — zwraca łączną kwotę
    public double SellItems(List<DroppedItem> items)
    {
        double total = 0;
        int sold = 0;
        foreach (DroppedItem item in items)
        {
            if (playerInventory.Remove(item)) { total += item.finalPrice; sold++; }
        }
        if (sold == 0) return 0;
        total = Math.Round(total, 2);
        economyManager.AddCredits(total);
        OnItemsSold?.Invoke(sold);
        SaveGame();
        OnInventoryChanged?.Invoke();
        Debug.Log($"SPRZEDANO {items.Count} przedmiotów za +${total:F2}");
        return total;
    }

    public void SellAll()
    {
        if (playerInventory.Count == 0) return;

        double total = GetTotalValue();
        int sold = playerInventory.Count;
        playerInventory.Clear();
        economyManager.AddCredits(total);
        OnItemsSold?.Invoke(sold);
        SaveGame();
        OnInventoryChanged?.Invoke();
        Debug.Log($"SPRZEDANO WSZYSTKO za +${total:F2} | Portfel: ${economyManager.credits:F2}");
    }

    public int GetCaseCount(string caseId)
    {
        CaseStack stack = ownedCases.Find(c => c.caseId == caseId);
        return stack != null ? stack.count : 0;
    }

    public void AddCase(string caseId, int amount)
    {
        CaseStack stack = ownedCases.Find(c => c.caseId == caseId);
        if (stack == null)
        {
            stack = new CaseStack { caseId = caseId, count = 0 };
            ownedCases.Add(stack);
        }
        stack.count += amount;
        OnCasesChanged?.Invoke();
    }

    public bool RemoveCase(string caseId, int amount)
    {
        CaseStack stack = ownedCases.Find(c => c.caseId == caseId);
        if (stack == null || stack.count < amount) return false;
        stack.count -= amount;
        if (stack.count == 0) ownedCases.Remove(stack);
        OnCasesChanged?.Invoke();
        return true;
    }

    public bool IsCaseUnlockPurchased(string caseId)
    {
        return purchasedCaseUnlocks.Contains(caseId);
    }

    public void AddPurchasedUnlock(string caseId)
    {
        if (!purchasedCaseUnlocks.Contains(caseId)) purchasedCaseUnlocks.Add(caseId);
        SaveGame();
        OnCasesChanged?.Invoke();
    }

    // ---------------------------------------------------------------- kolekcje
    // Kolekcja = skrzynka. Do kompletu liczą się jej zwykłe skiny (bez noży / rękawic — Gold).

    public static List<WeaponSkin> GetCollectionSkins(WeaponCase c)
    {
        return c.skins.FindAll(s => s.rarity != "Gold");
    }

    public bool IsSkinCollected(string skinName)
    {
        return collectedSkins.Contains(skinName);
    }

    public int GetCollectedCount(WeaponCase c)
    {
        int count = 0;
        foreach (WeaponSkin s in GetCollectionSkins(c)) if (collectedSkins.Contains(s.name)) count++;
        return count;
    }

    public bool IsCollectionComplete(WeaponCase c)
    {
        List<WeaponSkin> skins = GetCollectionSkins(c);
        return skins.Count > 0 && GetCollectedCount(c) == skins.Count;
    }

    public bool IsCollectionClaimed(WeaponCase c)
    {
        return claimedCollections.Contains(c.id);
    }

    public bool TryClaimCollection(WeaponCase c)
    {
        if (c == null || !IsCollectionComplete(c) || IsCollectionClaimed(c)) return false;
        claimedCollections.Add(c.id);
        AddCase(c.id, collectionRewardCases);
        SaveGame();
        OnCollectionsChanged?.Invoke();
        return true;
    }

    public int GetTotalCaseCount()
    {
        int total = 0;
        foreach (CaseStack stack in ownedCases) total += stack.count;
        return total;
    }

    public double GetTotalValue()
    {
        double total = 0;
        foreach (DroppedItem item in playerInventory) total += item.finalPrice;
        return Math.Round(total, 2);
    }

    public void SaveGame()
    {
        SaveData data = new SaveData
        {
            saveVersion = CurrentSaveVersion,
            credits = economyManager.credits,
            premiumKeys = economyManager.premiumKeys,
            clickUpgradeLevel = economyManager.clickUpgradeLevel,
            botLevel = economyManager.botLevel,
            luckLevel = economyManager.luckLevel,
            offlineLevel = economyManager.offlineLevel,
            inventory = playerInventory,
            ownedCases = ownedCases,
            unlockedCases = purchasedCaseUnlocks,
            collectedSkins = new List<string>(collectedSkins),
            claimedCollections = claimedCollections,
            xp = rankManager != null ? rankManager.xp : 0,
            clicksTowardXp = rankManager != null ? rankManager.clicksTowardXp : 0,
            achievementStats = achievementManager != null ? achievementManager.stats : null,
            claimedAchievements = achievementManager != null ? achievementManager.GetClaimedList() : new List<string>(),
            lastSaveTime = DateTime.UtcNow.ToBinary().ToString()
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(saveFilePath, json);
    }

    public void LoadGame()
    {
        if (File.Exists(saveFilePath))
        {
            string json = File.ReadAllText(saveFilePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            if (data == null || data.saveVersion < CurrentSaveVersion)
            {
                Debug.LogWarning($"[ZAPIS] Zapis w starej wersji ({data?.saveVersion ?? 0} < {CurrentSaveVersion}) — nowa ekonomia, zaczynamy od nowa.");
                StartNewGame();
                return;
            }

            economyManager.credits = data.credits;
            economyManager.premiumKeys = data.premiumKeys;
            economyManager.clickUpgradeLevel = data.clickUpgradeLevel;
            economyManager.botLevel = data.botLevel;
            economyManager.luckLevel = data.luckLevel;
            economyManager.offlineLevel = data.offlineLevel;
            playerInventory = data.inventory ?? new List<DroppedItem>();
            ownedCases = data.ownedCases ?? new List<CaseStack>();
            purchasedCaseUnlocks = data.unlockedCases ?? new List<string>();
            collectedSkins = new HashSet<string>(data.collectedSkins ?? new List<string>());
            claimedCollections = data.claimedCollections ?? new List<string>();
            // Zapisy sprzed kolekcji: przedmioty w ekwipunku liczą się jako zdobyte
            foreach (DroppedItem item in playerInventory)
            {
                if (item.baseSkin != null) collectedSkins.Add(item.baseSkin.name);
            }
            if (rankManager != null) rankManager.SetState(data.xp, data.clicksTowardXp);
            RelinkSkinsWithDatabase();
            if (achievementManager != null) achievementManager.SetState(data.achievementStats, data.claimedAchievements);

            // Zarobki offline z botów (od ostatniego zapisu, z limitem czasu z ulepszenia)
            if (!string.IsNullOrEmpty(data.lastSaveTime))
                GrantOfflineEarnings(DateTime.FromBinary(Convert.ToInt64(data.lastSaveTime)));

            Debug.Log($"Wczytano zapis gry! Portfel: ${economyManager.credits:F2}, Ekwipunek: {playerInventory.Count} szt.");
            OnInventoryChanged?.Invoke();
            OnCasesChanged?.Invoke();
            OnCollectionsChanged?.Invoke();
        }
        else
        {
            StartNewGame();
        }
    }

    // Nowa gra: wartości startowe z EconomyManager + jedna darmowa skrzynka na zachętę
    private void StartNewGame()
    {
        playerInventory = new List<DroppedItem>();
        ownedCases = new List<CaseStack>();
        purchasedCaseUnlocks = new List<string>();
        collectedSkins = new HashSet<string>();
        claimedCollections = new List<string>();
        if (rankManager != null) rankManager.SetState(0, 0);
        if (achievementManager != null) achievementManager.SetState(null, null);

        if (databaseManager != null && databaseManager.loadedDatabase != null && databaseManager.loadedDatabase.cases.Count > 0)
        {
            AddCase(databaseManager.loadedDatabase.cases[0].id, 1);
        }

        Debug.Log("Rozpoczęto nową grę.");
        SaveGame();
        OnInventoryChanged?.Invoke();
        OnCasesChanged?.Invoke();
    }

    // Zapis trzyma kopię WeaponSkin, więc po zmianie items_db.json (np. poprawionych linkach do obrazków)
    // stare przedmioty miałyby nieaktualne dane — podmieniamy je na wersję z bazy, szukając po nazwie.
    private void RelinkSkinsWithDatabase()
    {
        if (databaseManager == null || databaseManager.loadedDatabase == null) return;

        Dictionary<string, WeaponSkin> byName = new Dictionary<string, WeaponSkin>();
        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            foreach (WeaponSkin s in c.skins)
            {
                if (!byName.ContainsKey(s.name)) byName[s.name] = s;
            }
        }

        foreach (DroppedItem item in playerInventory)
        {
            if (item.baseSkin != null && byName.TryGetValue(item.baseSkin.name, out WeaponSkin fresh))
            {
                item.baseSkin.id = fresh.id;
                item.baseSkin.imageUrl = fresh.imageUrl;
                item.baseSkin.rarity = fresh.rarity;
                item.baseSkin.noWear = fresh.noWear;
                item.baseSkin.souvenir = fresh.souvenir;
                item.baseSkin.noStatTrak = fresh.noStatTrak;
            }
        }
        RepriceInventory();
    }

    // Wartość przedmiotów w ekwipunku podąża za cenami z rynku (jak w CS2) — wołane po aktualizacji cen
    public void RepriceInventory()
    {
        if (databaseManager == null || databaseManager.loadedDatabase == null || playerInventory.Count == 0) return;

        Dictionary<string, float> basePrices = new Dictionary<string, float>();
        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            foreach (WeaponSkin s in c.skins)
            {
                if (!basePrices.ContainsKey(s.name)) basePrices[s.name] = s.basePrice;
            }
        }

        foreach (DroppedItem item in playerInventory)
        {
            if (item.baseSkin == null || !basePrices.TryGetValue(item.baseSkin.name, out float basePrice)) continue;
            item.baseSkin.basePrice = basePrice;
            item.finalPrice = CaseOpener.CalculatePrice(item.baseSkin, item.wear, item.isStatTrak);
        }
        OnInventoryChanged?.Invoke();
    }

    // Ostatnie naliczenie offline — UIManager pokazuje je jako komunikat i zeruje
    [NonSerialized] public double pendingOfflineEarnings;
    [NonSerialized] public double pendingOfflineSeconds;  // zaliczony czas (po limicie)
    [NonSerialized] public double pendingAwaySeconds;     // faktyczny czas nieobecności
    private DateTime? pausedAtUtc;

    // Boty zarabiają za czas nieobecności, ale najwyżej EconomyManager.OfflineCapSeconds (ulepszenie "Dochód offline")
    private void GrantOfflineEarnings(DateTime sinceUtc)
    {
        double away = DateTime.UtcNow.Subtract(sinceUtc).TotalSeconds;
        if (away <= 10 || economyManager.botLevel <= 0) return; // krótkie przełączenie aplikacji się nie liczy
        double seconds = Math.Min(away, economyManager.OfflineCapSeconds);
        double earned = Math.Round(seconds * economyManager.GetCurrentPassiveIncome(), 2);
        if (earned <= 0) return;
        economyManager.AddCredits(earned);
        pendingOfflineEarnings += earned;
        pendingOfflineSeconds = seconds;
        pendingAwaySeconds = away;
        Debug.Log($"[OFFLINE] Nie było Cię {away:F0}s (zaliczone {seconds:F0}s). Boty zarobiły: +${earned:F2}");
    }

    // Automatyczny zapis przy wyjściu z gry lub zminimalizowaniu jej na Androidzie;
    // po powrocie z tła naliczamy dochód offline (LoadGame działa tylko przy zimnym starcie)
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveGame();
            pausedAtUtc = DateTime.UtcNow;
        }
        else if (pausedAtUtc.HasValue)
        {
            GrantOfflineEarnings(pausedAtUtc.Value);
            pausedAtUtc = null;
            SaveGame();
        }
    }

    void OnApplicationQuit()
    {
        SaveGame();
    }
}