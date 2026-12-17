using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class InventoryAndSaveManager : MonoBehaviour
{
    public EconomyManager economyManager;
    public List<DroppedItem> playerInventory = new List<DroppedItem>();

    private string saveFilePath;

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
        // TESTY W KONSOLI (klawisz S = sprzedaj najstarszego skina z ekwipunku)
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
    }

    public void AddItemToInventory(DroppedItem newItem)
    {
        playerInventory.Add(newItem);
        SaveGame();
        Debug.Log($"Dodano do ekwipunku: {newItem.baseSkin.name}. Łącznie przedmiotów: {playerInventory.Count}");
    }

    public void SellItem(DroppedItem itemToSell)
    {
        if (playerInventory.Contains(itemToSell))
        {
            playerInventory.Remove(itemToSell);
            economyManager.AddCredits(itemToSell.finalPrice);
            SaveGame();
            Debug.Log($"SPRZEDANO: {itemToSell.baseSkin.name} za +${itemToSell.finalPrice:F2} | Portfel: ${economyManager.credits:F2} | Zostało skinów: {playerInventory.Count}");
        }
    }

    public void SaveGame()
    {
        SaveData data = new SaveData
        {
            credits = economyManager.credits,
            premiumKeys = economyManager.premiumKeys,
            clickUpgradeLevel = economyManager.clickUpgradeLevel,
            botLevel = economyManager.botLevel,
            inventory = playerInventory,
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

            economyManager.credits = data.credits;
            economyManager.premiumKeys = data.premiumKeys;
            economyManager.clickUpgradeLevel = data.clickUpgradeLevel;
            economyManager.botLevel = data.botLevel;
            playerInventory = data.inventory ?? new List<DroppedItem>();

            // Obliczanie zarobków Offline z Botów
            if (!string.IsNullOrEmpty(data.lastSaveTime) && economyManager.botLevel > 0)
            {
                long temp = Convert.ToInt64(data.lastSaveTime);
                DateTime oldDate = DateTime.FromBinary(temp);
                TimeSpan difference = DateTime.UtcNow.Subtract(oldDate);

                // Ograniczamy zarobki offline np. do max 8 godzin (28800 sekund) dla zachowania balansu
                double secondsOffline = Math.Min(difference.TotalSeconds, 28800);
                if (secondsOffline > 10) // Naliczamy tylko jeśli gracza nie było min. 10 sekund
                {
                    double offlineEarnings = Math.Round(secondsOffline * economyManager.GetCurrentPassiveIncome(), 2);
                    economyManager.AddCredits(offlineEarnings);
                    Debug.LogWarning($"[OFFLINE IDLE] Nie było Cię przez {secondsOffline:F0}s. Twoje boty zarobiły: +${offlineEarnings:F2}!");
                }
            }

            Debug.Log($"Wczytano zapis gry! Portfel: ${economyManager.credits:F2}, Ekwipunek: {playerInventory.Count} szt.");
        }
        else
        {
            Debug.Log("Brak pliku zapisu — rozpoczęto nową grę.");
        }
    }

    // Automatyczny zapis przy wyjściu z gry lub zminimalizowaniu jej na Androidzie
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveGame();
    }

    void OnApplicationQuit()
    {
        SaveGame();
    }
}