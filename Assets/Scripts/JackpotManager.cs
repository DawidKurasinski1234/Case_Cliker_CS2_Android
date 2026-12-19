using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class JackpotRoom
{
    public string name;
    public double minDeposit; // minimalna łączna wartość wkładu jednego gracza
    public double maxDeposit; // maksymalna łączna wartość wkładu jednego gracza
}

public class JackpotPlayer
{
    public string name;
    public bool isPlayer;
    public Color color;
    public readonly List<DroppedItem> items = new List<DroppedItem>();
    public double Value => items.Sum(i => (double)i.finalPrice);
}

public class JackpotResult
{
    public JackpotRoom room;
    public List<JackpotPlayer> players;
    public JackpotPlayer winner;
    public double pot;
    public double playerChance; // szansa gracza w chwili losowania (0..1)
    public bool won;
    public List<DroppedItem> items; // cała pula (trafia do gracza, jeśli wygrał)
}

// Jackpot (tylko skiny): gracz i 5 botów wrzuca skiny do puli, szansa na wygraną = udział w wartości puli.
// Odliczanie (countdownSeconds) startuje od pierwszego wkładu gracza; boty dorzucają w jego trakcie.
// Gracz wrzuca maks. maxPlayerItems skinów na grę, łącznie w granicach pokoju (min/max wkładu).
// Udział gracza nie może przekroczyć maxPlayerShare — przed losowaniem bot dobija pulę, jeśli trzeba.
// Zwycięzca bierze całą pulę w skinach (bez prowizji).
public class JackpotManager : MonoBehaviour
{
    public InventoryAndSaveManager inventoryManager;
    public UpgraderManager upgraderManager; // katalog wariantów przedmiotów (skiny botów)

    public JackpotRoom[] rooms =
    {
        new JackpotRoom { name = "BARDZO NISKI", minDeposit = 0.10, maxDeposit = 5 },
        new JackpotRoom { name = "NISKI", minDeposit = 5, maxDeposit = 50 },
        new JackpotRoom { name = "ŚREDNI", minDeposit = 50, maxDeposit = 500 },
        new JackpotRoom { name = "WYSOKI", minDeposit = 500, maxDeposit = 5000 },
    };
    public int botCount = 5;
    public float countdownSeconds = 20f;
    public int maxPlayerItems = 10;
    [Range(0.1f, 1f)] public float maxPlayerShare = 0.7f;
    public string[] botNames = { "fl0mBOT", "kennyBOT", "GuardianX", "olofmeister.ai", "f0restBOT", "JW_bot", "Snax3r", "pashaBiceps2", "TaZbot", "byaliBOT", "NEO.exe", "markeloff_ai" };
    public Color playerColor = new Color(0.92f, 0.29f, 0.29f);
    public Color[] botColors =
    {
        new Color(0.30f, 0.55f, 0.92f), new Color(0.40f, 0.78f, 0.42f), new Color(0.93f, 0.72f, 0.25f),
        new Color(0.68f, 0.45f, 0.90f), new Color(0.30f, 0.80f, 0.80f),
    };

    public bool IsActive { get; private set; }      // odliczanie trwa
    public float TimeLeft { get; private set; }
    public JackpotRoom Room { get; private set; }
    public readonly List<JackpotPlayer> players = new List<JackpotPlayer>();
    public JackpotPlayer Player => players.FirstOrDefault(p => p.isPlayer);
    public double Pot => players.Sum(p => p.Value);
    public double ChanceOf(JackpotPlayer p) { double pot = Pot; return pot > 0 ? p.Value / pot : 0; }

    public event Action OnPoolChanged;
    public event Action<JackpotResult> OnDrawn;

    private class BotDeposit { public JackpotPlayer bot; public float at; public double value; }
    private readonly List<BotDeposit> pending = new List<BotDeposit>();
    private UpgradeTarget[] catalog; // warianty posortowane po cenie (liczone na start rundy)

    public JackpotRoom SelectedRoom => Room ?? rooms[0];

    public void SelectRoom(int index)
    {
        if (IsActive || index < 0 || index >= rooms.Length) return;
        Room = rooms[index];
        players.Clear();
        OnPoolChanged?.Invoke();
    }

    public bool Deposit(List<DroppedItem> items, out string error)
    {
        error = null;
        JackpotRoom room = SelectedRoom;
        if (items == null || items.Count == 0) { error = "Wybierz skiny"; return false; }
        if (items.Any(i => !inventoryManager.playerInventory.Contains(i))) { error = "Część skinów nie jest już w ekwipunku"; return false; }

        JackpotPlayer me = IsActive ? Player : null;
        int already = me != null ? me.items.Count : 0;
        double alreadyValue = me != null ? me.Value : 0;
        if (already + items.Count > maxPlayerItems) { error = $"Maksymalnie {maxPlayerItems} skinów na grę"; return false; }

        double total = Math.Round(alreadyValue + items.Sum(i => (double)i.finalPrice), 2);
        if (total < room.minDeposit) { error = $"Minimalny wkład w tym pokoju: ${room.minDeposit:F2}"; return false; }
        if (total > room.maxDeposit) { error = $"Maksymalny wkład w tym pokoju: ${room.maxDeposit:F2}"; return false; }

        if (!IsActive) BeginRound(room);
        inventoryManager.RemoveItems(items);
        Player.items.AddRange(items);
        Debug.Log($"[JACKPOT] Gracz wrzuca {items.Count} skinów (${items.Sum(i => (double)i.finalPrice):F2}), pula ${Pot:F2}");
        OnPoolChanged?.Invoke();
        return true;
    }

    private void BeginRound(JackpotRoom room)
    {
        Room = room;
        players.Clear();
        pending.Clear();
        catalog = upgraderManager.GetAllVariants().Where(v => v.price > 0f).OrderBy(v => v.price).ToArray();

        players.Add(new JackpotPlayer { name = "TY", isPlayer = true, color = playerColor });
        List<string> names = botNames.OrderBy(_ => Random.value).ToList();
        for (int b = 0; b < botCount; b++)
        {
            JackpotPlayer bot = new JackpotPlayer
            {
                name = b < names.Count ? names[b] : "BOT " + (b + 1),
                color = botColors[b % botColors.Length]
            };
            players.Add(bot);

            // Łączny wkład bota: log-równomiernie w zakresie pokoju, rozbity na 1-2 wrzuty w trakcie odliczania
            double total = Math.Exp(Random.Range((float)Math.Log(room.minDeposit), (float)Math.Log(room.maxDeposit)));
            int deposits = Random.value < 0.4f ? 2 : 1;
            for (int d = 0; d < deposits; d++)
                pending.Add(new BotDeposit { bot = bot, at = Random.Range(1f, countdownSeconds - 1.5f), value = total / deposits });
        }
        TimeLeft = countdownSeconds;
        IsActive = true;
        Debug.Log($"[JACKPOT] Start rundy w pokoju {room.name}");
    }

    void Update()
    {
        if (!IsActive) return;
        TimeLeft -= Time.deltaTime;
        float elapsed = countdownSeconds - TimeLeft;

        bool changed = false;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (pending[i].at > elapsed) continue;
            ApplyBotDeposit(pending[i]);
            pending.RemoveAt(i);
            changed = true;
        }
        if (changed) OnPoolChanged?.Invoke();
        if (TimeLeft <= 0f) Draw();
    }

    // Gra zamykana / wysyłana w tło w trakcie odliczania: rozstrzygamy od razu, żeby wkład gracza nie przepadł
    void OnApplicationPause(bool paused) { if (paused && IsActive) Draw(); }
    void OnApplicationQuit() { if (IsActive) Draw(); }

    private void ApplyBotDeposit(BotDeposit d)
    {
        int count = Random.Range(1, 4);
        for (int i = 0; i < count; i++)
        {
            DroppedItem item = PickItemNear(d.value / count);
            if (item != null) d.bot.items.Add(item);
        }
    }

    // Losowy przedmiot o cenie w okolicy wartości (±35%); gdy brak — najbliższy cenowo
    private DroppedItem PickItemNear(double value)
    {
        if (catalog == null || catalog.Length == 0) return null;
        int lo = LowerBound(value * 0.65), hi = LowerBound(value * 1.35);
        int index;
        if (hi > lo) index = Random.Range(lo, hi);
        else index = Mathf.Clamp(lo, 0, catalog.Length - 1);
        return UpgraderManager.CreateItem(catalog[index]);
    }

    private int LowerBound(double price)
    {
        int lo = 0, hi = catalog.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (catalog[mid].price < price) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    private void Draw()
    {
        IsActive = false;
        foreach (BotDeposit d in pending) ApplyBotDeposit(d); // zaległe wrzuty botów
        pending.Clear();

        // Limit udziału gracza: losowy bot dobija pulę, aż szansa gracza <= maxPlayerShare
        JackpotPlayer me = Player;
        double others = Pot - me.Value;
        double needed = me.Value * (1 - maxPlayerShare) / maxPlayerShare;
        if (others < needed)
        {
            JackpotPlayer bot = players[Random.Range(1, players.Count)];
            for (int guard = 0; others < needed && guard < 30; guard++)
            {
                double deficit = needed - others;
                int i = Math.Min(LowerBound(deficit), catalog.Length - 1);
                DroppedItem item = UpgraderManager.CreateItem(catalog[i]);
                bot.items.Add(item);
                others += item.finalPrice;
            }
            Debug.Log($"[JACKPOT] {bot.name} dobija pulę (limit {maxPlayerShare:P0} dla gracza)");
        }

        double pot = Pot;
        double roll = Random.value * pot;
        JackpotPlayer winner = players[players.Count - 1];
        foreach (JackpotPlayer p in players)
        {
            if (roll < p.Value) { winner = p; break; }
            roll -= p.Value;
        }

        List<DroppedItem> all = players.SelectMany(p => p.items).ToList();
        JackpotResult result = new JackpotResult
        {
            room = Room,
            players = new List<JackpotPlayer>(players),
            winner = winner,
            pot = Math.Round(pot, 2),
            playerChance = pot > 0 ? me.Value / pot : 0,
            won = winner.isPlayer,
            items = all
        };
        if (result.won) inventoryManager.AddItemsToInventory(all);

        Debug.Log($"[JACKPOT] Pula ${pot:F2}, wygrywa {winner.name} ({ChanceOf(winner):P1}); szansa gracza {result.playerChance:P1}");
        OnDrawn?.Invoke(result);
    }
}
