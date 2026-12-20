using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Ceny i grafiki.
// CENY: zrzut cen z oficjalnego rynku Steam robi codziennie GitHub Actions (Tools/fetch_prices.py) i publikuje go
// jako prices.json na gałęzi `prices`. Gra pobiera go najwyżej raz na dobę (przy starcie), trzyma kopię na dysku
// i bez internetu używa ostatniej kopii, a bez żadnej — cen bazowych z items_db.json.
// GRAFIKI: przy pierwszym uruchomieniu wszystkie ikony (256 px) pobierają się w tle do persistentDataPath/SkinIcons
// i potem są czytane tylko z dysku. Duże obrazki (okienko dropu, podgląd skrzynki) dociągają się w pełnej
// rozdzielczości dopiero przy pierwszym wyświetleniu (SkinIcons/hd).
public class SteamMarketManager : MonoBehaviour
{
    public DatabaseManager databaseManager;
    public CaseOpener caseOpener; // ceny pakietów kolekcji liczone z cen skinów
    public InventoryAndSaveManager inventoryManager; // przeliczenie wartości ekwipunku po aktualizacji cen

    [Header("Ceny (zrzut z rynku Steam)")]
    public string pricesUrl = "https://raw.githubusercontent.com/DawidKurasinski1234/Case_Cliker_CS2_Android/prices/prices.json";
    public float priceRefreshHours = 24f;

    [Header("Grafiki")]
    [Tooltip("Rozmiar ikon pobieranych przy pierwszym uruchomieniu (Steam CDN: /256fx256f)")]
    public int iconSize = 256;
    public int parallelDownloads = 6;
    [Tooltip("Pobieraj pakiet grafik tylko przez Wi-Fi (na danych komórkowych ikony dociągają się na bieżąco)")]
    public bool prefetchOnlyOnWifi = false;

    // Postęp jednorazowego pobierania grafik — UIManager pokazuje go w HUD
    public bool IsPrefetching { get; private set; }
    public int PrefetchDone { get; private set; }
    public int PrefetchTotal { get; private set; }

    // Data zrzutu cen, który jest teraz używany (null = ceny bazowe z bazy)
    public DateTime? PricesUpdatedUtc { get; private set; }
    public event Action OnPricesUpdated;

    private const string PricesCacheFile = "steam_prices.json";
    private const string PricesFetchKey = "prices_last_fetch_unix";
    private const string PrefetchDoneKey = "icons_prefetch_v3"; // v3: + kolekcje map (dociąga brakujące)

    private string iconCacheFolder;
    private string hdCacheFolder;
    private readonly Dictionary<string, Sprite> memorySpriteCache = new Dictionary<string, Sprite>();
    // Callbacki czekające na obrazek, który właśnie się pobiera (żeby nie pobierać tego samego kilka razy)
    private readonly Dictionary<string, List<Action<Sprite>>> pendingDownloads = new Dictionary<string, List<Action<Sprite>>>();

    [Serializable] private class PriceEntry { public string n; public float p; public long t; }
    [Serializable] private class PriceSnapshot { public string updatedUtc; public string currency; public List<PriceEntry> items; }

    void Awake()
    {
        iconCacheFolder = Path.Combine(Application.persistentDataPath, "SkinIcons");
        hdCacheFolder = Path.Combine(iconCacheFolder, "hd");
        Directory.CreateDirectory(iconCacheFolder);
        Directory.CreateDirectory(hdCacheFolder);
    }

    void Start()
    {
        // Najpierw ostatnia zapisana kopia cen (działa offline), potem ewentualnie świeży zrzut
        LoadCachedPrices();
        if (ShouldFetchPrices()) StartCoroutine(FetchPrices());

        StartCoroutine(PrefetchAllIcons());
    }

    // ================================================================ CENY

    private string PricesCachePath => Path.Combine(Application.persistentDataPath, PricesCacheFile);

    private bool ShouldFetchPrices()
    {
        if (!File.Exists(PricesCachePath)) return true;
        long last = long.TryParse(PlayerPrefs.GetString(PricesFetchKey, "0"), out long v) ? v : 0;
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds() - last >= priceRefreshHours * 3600f;
    }

    private void LoadCachedPrices()
    {
        if (!File.Exists(PricesCachePath)) return;
        try
        {
            ApplyPrices(File.ReadAllText(PricesCachePath), "kopia lokalna");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[CENY] Uszkodzona kopia cen: {e.Message}");
        }
    }

    private IEnumerator FetchPrices()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(pricesUrl))
        {
            request.timeout = 20;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[CENY] Nie udało się pobrać cen ({request.error}) — zostają ceny z ostatniej kopii / bazowe.");
                yield break;
            }

            string json = request.downloadHandler.text;
            if (ApplyPrices(json, "rynek Steam"))
            {
                File.WriteAllText(PricesCachePath, json);
                PlayerPrefs.SetString(PricesFetchKey, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
                PlayerPrefs.Save();
            }
        }
    }

    // Nadpisuje WeaponSkin.basePrice (cena odniesienia Field-Tested) cenami z rynku. Zwraca false, gdy JSON jest pusty / zły.
    private bool ApplyPrices(string json, string source)
    {
        if (databaseManager == null || databaseManager.loadedDatabase == null) return false;

        PriceSnapshot snapshot = JsonUtility.FromJson<PriceSnapshot>(json);
        if (snapshot == null || snapshot.items == null || snapshot.items.Count == 0) return false;

        Dictionary<string, float> prices = new Dictionary<string, float>(snapshot.items.Count);
        foreach (PriceEntry e in snapshot.items)
        {
            if (!string.IsNullOrEmpty(e.n) && e.p > 0f) prices[e.n] = e.p;
        }

        int updated = 0;
        foreach (WeaponCase weaponCase in databaseManager.loadedDatabase.cases)
        {
            foreach (WeaponSkin skin in weaponCase.skins)
            {
                if (prices.TryGetValue(skin.name, out float p))
                {
                    skin.basePrice = p;
                    updated++;
                }
            }
        }

        if (DateTime.TryParse(snapshot.updatedUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime when))
        {
            PricesUpdatedUtc = when;
        }

        if (caseOpener != null) caseOpener.RepriceCollections();
        if (inventoryManager != null) inventoryManager.RepriceInventory();
        Debug.Log($"[CENY] {source}: zaktualizowano ceny {updated} skinów (zrzut z {snapshot.updatedUtc}).");
        OnPricesUpdated?.Invoke();
        return true;
    }

    // ================================================================ GRAFIKI

    public void GetSkinSprite(WeaponSkin skin, Action<Sprite> onSpriteReady, bool highRes = false)
    {
        if (skin == null)
        {
            onSpriteReady?.Invoke(null);
            return;
        }
        GetSprite(skin.id, skin.imageUrl, onSpriteReady, highRes);
    }

    // Ogólna wersja — działa też dla ikon skrzynek. cacheId musi być unikalne (nazwa pliku w cache).
    // highRes: pełna rozdzielczość (osobny cache), np. do okienka dropu.
    public void GetSprite(string cacheId, string imageUrl, Action<Sprite> onSpriteReady, bool highRes = false)
    {
        if (string.IsNullOrEmpty(cacheId) || string.IsNullOrEmpty(imageUrl))
        {
            onSpriteReady?.Invoke(null);
            return;
        }

        string key = highRes ? cacheId + "@hd" : cacheId;

        // A: pamięć RAM
        if (memorySpriteCache.TryGetValue(key, out Sprite cached))
        {
            onSpriteReady?.Invoke(cached);
            return;
        }

        // B: dysk telefonu
        string localFilePath = IconPath(cacheId, highRes);
        if (File.Exists(localFilePath))
        {
            Sprite fromDisk = SpriteFromBytes(File.ReadAllBytes(localFilePath));
            if (fromDisk != null)
            {
                memorySpriteCache[key] = fromDisk;
                onSpriteReady?.Invoke(fromDisk);
                return;
            }
            File.Delete(localFilePath); // uszkodzony plik — pobierzemy ponownie
        }

        // C: pobranie z CDN Steama i zapis na dysk
        if (pendingDownloads.TryGetValue(key, out List<Action<Sprite>> waiting))
        {
            waiting.Add(onSpriteReady);
            return;
        }
        pendingDownloads[key] = new List<Action<Sprite>> { onSpriteReady };
        StartCoroutine(DownloadAndCacheSprite(key, highRes ? imageUrl : SizedUrl(imageUrl), localFilePath));
    }

    private string IconPath(string cacheId, bool highRes)
    {
        return Path.Combine(highRes ? hdCacheFolder : iconCacheFolder, cacheId + ".png");
    }

    private string SizedUrl(string imageUrl)
    {
        // Sufiks rozmiaru rozumie tylko CDN Steama (economy/image); inne obrazki (np. z GitHuba) pobieramy bez zmian
        if (!imageUrl.Contains("/economy/image/")) return imageUrl;
        return imageUrl.TrimEnd('/') + $"/{iconSize}fx{iconSize}f";
    }

    private IEnumerator DownloadAndCacheSprite(string key, string url, string savePath)
    {
        Sprite result = null;

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 30;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                byte[] bytes = request.downloadHandler.data;
                result = SpriteFromBytes(bytes);
                if (result != null)
                {
                    // Zapisujemy oryginalny plik PNG ze Steama (bez ponownego kodowania)
                    File.WriteAllBytes(savePath, bytes);
                    memorySpriteCache[key] = result;
                }
            }
            else
            {
                Debug.LogWarning($"Błąd pobierania obrazka {key}: {request.error}");
            }
        }

        if (pendingDownloads.TryGetValue(key, out List<Action<Sprite>> callbacks))
        {
            pendingDownloads.Remove(key);
            foreach (Action<Sprite> cb in callbacks) cb?.Invoke(result);
        }
    }

    private static Sprite SpriteFromBytes(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0) return null;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!tex.LoadImage(bytes))
        {
            Destroy(tex);
            return null;
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    // Jednorazowe pobranie wszystkich ikon (skiny + skrzynki) na dysk. Przerwane — dokończy się przy następnym starcie.
    private IEnumerator PrefetchAllIcons()
    {
        if (PlayerPrefs.GetInt(PrefetchDoneKey, 0) == 1) yield break;
        if (databaseManager == null || databaseManager.loadedDatabase == null) yield break;

        while (prefetchOnlyOnWifi && Application.internetReachability != NetworkReachability.ReachableViaLocalAreaNetwork)
        {
            yield return new WaitForSecondsRealtime(30f);
        }

        // Unikalne (id -> url), tylko brakujące na dysku
        Dictionary<string, string> all = new Dictionary<string, string>();
        foreach (WeaponCase c in databaseManager.loadedDatabase.cases)
        {
            if (!string.IsNullOrEmpty(c.imageUrl)) all[c.id] = c.imageUrl;
            foreach (WeaponSkin s in c.skins)
            {
                if (!string.IsNullOrEmpty(s.imageUrl)) all[s.id] = s.imageUrl;
            }
        }

        Queue<KeyValuePair<string, string>> queue = new Queue<KeyValuePair<string, string>>();
        foreach (KeyValuePair<string, string> pair in all)
        {
            if (!File.Exists(IconPath(pair.Key, false))) queue.Enqueue(pair);
        }

        PrefetchTotal = all.Count;
        PrefetchDone = all.Count - queue.Count;
        if (queue.Count > 0)
        {
            IsPrefetching = true;
            Debug.Log($"[GRAFIKI] Jednorazowe pobieranie {queue.Count} ikon...");

            int failures = 0;
            int running = 0;
            while (queue.Count > 0 || running > 0)
            {
                while (running < parallelDownloads && queue.Count > 0)
                {
                    KeyValuePair<string, string> next = queue.Dequeue();
                    running++;
                    StartCoroutine(PrefetchOne(next.Key, next.Value, ok =>
                    {
                        running--;
                        PrefetchDone++;
                        if (!ok) failures++;
                    }));
                }
                yield return null;
            }

            IsPrefetching = false;
            if (failures > 0)
            {
                Debug.LogWarning($"[GRAFIKI] Nie pobrano {failures} ikon — spróbujemy przy następnym uruchomieniu.");
                yield break;
            }
        }

        PlayerPrefs.SetInt(PrefetchDoneKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[GRAFIKI] Wszystkie ikony są w pamięci telefonu.");
    }

    private IEnumerator PrefetchOne(string id, string url, Action<bool> done)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(SizedUrl(url)))
        {
            request.timeout = 30;
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success && IsPng(request.downloadHandler.data);
            if (ok)
            {
                // Tylko zapis surowych bajtów — bez dekodowania tekstur, żeby nie zapchać RAM-u
                File.WriteAllBytes(IconPath(id, false), request.downloadHandler.data);
            }
            done(ok);
        }
    }

    private static bool IsPng(byte[] b)
    {
        return b != null && b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
    }
}
