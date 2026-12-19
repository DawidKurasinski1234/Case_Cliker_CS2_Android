using System;
using UnityEngine;

public class DatabaseManager : MonoBehaviour
{
    [NonSerialized] // Wymusza świeże wczytanie JSONa przy każdym starcie gry
    public CaseDatabase loadedDatabase;

    void Awake()
    {
        LoadDatabase();
    }

    private void LoadDatabase()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("items_db");
        if (jsonFile == null)
        {
            Debug.LogError("Nie znaleziono pliku items_db.json w folderze Resources!");
            return;
        }

        loadedDatabase = JsonUtility.FromJson<CaseDatabase>(jsonFile.text);

        if (loadedDatabase == null || loadedDatabase.cases == null || loadedDatabase.cases.Count == 0)
        {
            Debug.LogError("Błąd składni w pliku items_db.json!");
            return;
        }

        // Generator zapisuje ścieżki obrazków z CDN Steama bez wspólnego prefiksu (mniejszy plik)
        foreach (WeaponCase c in loadedDatabase.cases)
        {
            c.imageUrl = ExpandImageUrl(c.imageUrl);
            if (c.skins == null) continue;
            foreach (WeaponSkin s in c.skins) s.imageUrl = ExpandImageUrl(s.imageUrl);
        }

        // Dodatkowa weryfikacja, czy skiny wewnątrz skrzynki faktycznie się wczytały
        int skinsCount = loadedDatabase.cases[0].skins != null ? loadedDatabase.cases[0].skins.Count : 0;
        Debug.LogWarning($"BAZA GOTOWA! Skrzynek: {loadedDatabase.cases.Count} | Skinów w 1. skrzynce: {skinsCount}");
    }

    public const string ImagePrefix = "https://community.akamai.steamstatic.com/economy/image/";

    public static string ExpandImageUrl(string url)
    {
        if (string.IsNullOrEmpty(url) || url.StartsWith("http")) return url;
        return ImagePrefix + url;
    }
}
