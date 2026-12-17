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
        Debug.Log("SUROWY JSON Z PLIKU:\n" + jsonFile.text);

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

        // Dodatkowa weryfikacja, czy skiny wewnątrz skrzynki faktycznie się wczytały
        int skinsCount = loadedDatabase.cases[0].skins != null ? loadedDatabase.cases[0].skins.Count : 0;
        Debug.LogWarning($"BAZA GOTOWA! Skrzynek: {loadedDatabase.cases.Count} | Skinów w 1. skrzynce: {skinsCount}");
    }
}