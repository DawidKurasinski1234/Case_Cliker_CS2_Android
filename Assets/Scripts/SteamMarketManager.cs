using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class SteamMarketManager : MonoBehaviour
{
    public DatabaseManager databaseManager;

    [Header("Ustawienia API i Cache")]
    // Publiczny, darmowy zrzut danych CS2 (zawiera nazwy, rzadkości i oficjalne linki CDN Steam)
    private const string itemsApiUrl = "https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/skins.json";

    // Przykładowe darmowe API z zagregowanymi cenami (CSGOBackpack / zrzut rynkowy)
    private const string pricesApiUrl = "https://csgobackpack.net/api/GetItemsList/v2/";

    private string iconCacheFolder;
    // Słownik trzymający załadowane już w tej sesji obrazki w pamięci RAM
    private Dictionary<string, Sprite> memorySpriteCache = new Dictionary<string, Sprite>();
    // Callbacki czekające na obrazek, który właśnie się pobiera (żeby nie pobierać tego samego kilka razy)
    private Dictionary<string, List<Action<Sprite>>> pendingDownloads = new Dictionary<string, List<Action<Sprite>>>();

    void Awake()
    {
        iconCacheFolder = Path.Combine(Application.persistentDataPath, "SkinIcons");
        if (!Directory.Exists(iconCacheFolder))
        {
            Directory.CreateDirectory(iconCacheFolder);
        }
    }

    void Start()
    {
        // Przy starcie gry próbujemy zaktualizować ceny w tle
        StartCoroutine(FetchLivePrices());
    }

    // 1. POBIERANIE AKTUALNYCH CEN ZE STEAM MARKETU
    public IEnumerator FetchLivePrices()
    {
        Debug.Log("Łączenie z rynkiem w celu pobrania aktualnych cen skinów...");

        using (UnityWebRequest request = UnityWebRequest.Get(pricesApiUrl))
        {
            request.timeout = 10; // Maksymalnie 10 sekund czekania, żeby nie zawiesić gry bez internetu
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string rawJson = request.downloadHandler.text;
                UpdateDatabasePrices(rawJson);
            }
            else
            {
                Debug.LogWarning($"Nie udało się pobrać cen online (tryb offline): {request.error}. Używam cen bazowych z pliku.");
            }
        }
    }

    // Parsowanie cen dla skinów obecnych w naszej bazie
    private void UpdateDatabasePrices(string rawJson)
    {
        if (databaseManager == null || databaseManager.loadedDatabase == null) return;

        int updatedCount = 0;

        foreach (WeaponCase weaponCase in databaseManager.loadedDatabase.cases)
        {
            foreach (WeaponSkin skin in weaponCase.skins)
            {
                // Szukamy ceny rynkowej dla wariantu Field-Tested jako punktu odniesienia
                string searchKey = $"\"{skin.name} (Field-Tested)\"";
                int keyIndex = rawJson.IndexOf(searchKey, StringComparison.Ordinal);

                if (keyIndex != -1)
                {
                    // Wyciągamy wartość średniej ceny z fragmentu JSONa (szybkie wyszukiwanie bez obciążania RAM-u parsowaniem 30MB JSONa na telefonie)
                    int priceIndex = rawJson.IndexOf("\"average\":", keyIndex, StringComparison.Ordinal);
                    if (priceIndex != -1 && priceIndex - keyIndex < 500)
                    {
                        int start = priceIndex + 10;
                        int end = rawJson.IndexOf(",", start, StringComparison.Ordinal);
                        string priceStr = rawJson.Substring(start, end - start).Replace("\"", "").Trim();

                        if (float.TryParse(priceStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out float livePrice))
                        {
                            if (livePrice > 0.03f)
                            {
                                skin.basePrice = livePrice;
                                updatedCount++;
                            }
                        }
                    }
                }
            }
        }

        Debug.LogWarning($"[STEAM MARKET] Zaktualizowano ceny na żywo dla {updatedCount} skinów!");
    }

    // 2. POBIERANIE I CACHOWANIE GRAFIK 2D SKINÓW
    public void GetSkinSprite(WeaponSkin skin, Action<Sprite> onSpriteReady)
    {
        if (skin == null)
        {
            onSpriteReady?.Invoke(null);
            return;
        }
        GetSprite(skin.id, skin.imageUrl, onSpriteReady);
    }

    // Ogólna wersja — działa też dla ikon skrzynek. cacheId musi być unikalne (nazwa pliku w cache).
    public void GetSprite(string cacheId, string imageUrl, Action<Sprite> onSpriteReady)
    {
        if (string.IsNullOrEmpty(cacheId) || string.IsNullOrEmpty(imageUrl))
        {
            onSpriteReady?.Invoke(null);
            return;
        }

        // Krok A: Sprawdzamy czy obrazek jest już w pamięci RAM
        if (memorySpriteCache.TryGetValue(cacheId, out Sprite cached))
        {
            onSpriteReady?.Invoke(cached);
            return;
        }

        // Krok B: Sprawdzamy czy obrazek był już wcześniej pobrany na dysk telefonu
        string localFilePath = Path.Combine(iconCacheFolder, $"{cacheId}.png");
        if (File.Exists(localFilePath))
        {
            byte[] fileData = File.ReadAllBytes(localFilePath);
            Texture2D tex = new Texture2D(2, 2);
            if (tex.LoadImage(fileData))
            {
                Sprite loadedSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                memorySpriteCache[cacheId] = loadedSprite;
                onSpriteReady?.Invoke(loadedSprite);
                return;
            }
        }

        // Krok C: Jeśli nie ma go lokalnie, pobieramy go z serwerów Steam CDN i zapisujemy
        if (pendingDownloads.TryGetValue(cacheId, out List<Action<Sprite>> waiting))
        {
            waiting.Add(onSpriteReady);
            return;
        }
        pendingDownloads[cacheId] = new List<Action<Sprite>> { onSpriteReady };
        StartCoroutine(DownloadAndCacheSprite(cacheId, imageUrl, localFilePath));
    }

    private IEnumerator DownloadAndCacheSprite(string cacheId, string imageUrl, string savePath)
    {
        Sprite result = null;

        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);

                // Zapisujemy plik PNG w pamięci telefonu na przyszłość
                byte[] pngBytes = texture.EncodeToPNG();
                File.WriteAllBytes(savePath, pngBytes);

                result = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                memorySpriteCache[cacheId] = result;
            }
            else
            {
                Debug.LogWarning($"Błąd pobierania obrazka {cacheId}: {request.error}");
            }
        }

        if (pendingDownloads.TryGetValue(cacheId, out List<Action<Sprite>> callbacks))
        {
            pendingDownloads.Remove(cacheId);
            foreach (Action<Sprite> cb in callbacks) cb?.Invoke(result);
        }
    }
}