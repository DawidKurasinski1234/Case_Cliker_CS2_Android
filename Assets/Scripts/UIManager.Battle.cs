using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bitwy na skrzynki 1v1 z botem — część UIManager
public partial class UIManager
{
    [Header("Minigra: Bitwy")]
    public BattleManager battle;
    public GameObject battleView;
    public TMP_Text battleRoundsLabel;
    public RectTransform battleRoundsRow;     // wybrane skrzynki (klik = usuń)
    public Button battleAddBtn;
    public Button battleClearBtn;
    public RectTransform battlePlayerLane;    // tu powstaje pasek ruletki gracza
    public RectTransform battleBotLane;
    public RectTransform battlePlayerLoot;    // przedmioty z kolejnych rund
    public RectTransform battleBotLoot;
    public TMP_Text battlePlayerText;         // nazwa + suma
    public TMP_Text battleBotText;
    public TMP_Text battleRoundText;
    public TMP_Text battleResultText;
    public Button battleStartBtn;             // WALCZ / POMIŃ w trakcie
    [Header("Bitwy: wybór skrzynek")]
    public GameObject battlePickerPopup;
    public RectTransform battlePickerGrid;
    public TMP_Text battlePickerInfoText;
    public Button battlePickerClearBtn;
    public Button battlePickerDoneBtn;

    private readonly List<WeaponCase> battleRounds = new List<WeaponCase>();
    private bool battleRunning;
    private bool skipBattle;
    private readonly List<(WeaponCase c, TMP_Text count, GameObject minus)> battlePickerTiles = new List<(WeaponCase, TMP_Text, GameObject)>();
    private readonly List<WeaponCase> lastBattleRounds = new List<WeaponCase>(); // skład ostatniej bitwy (ZAGRAJ PONOWNIE)

    private void InitBattle()
    {
        Hook(battleAddBtn, OpenBattlePicker);
        Hook(battleClearBtn, () => { if (!battleRunning) { battleRounds.Clear(); RefreshBattle(); } });
        Hook(battleStartBtn, OnBattleButton);
        Hook(battlePickerClearBtn, () => { battleRounds.Clear(); RefreshBattlePicker(); });
        Hook(battlePickerDoneBtn, CloseBattlePicker);
        if (battlePickerPopup != null) battlePickerPopup.SetActive(false);
        ResetBattleArena();
    }

    private void RefreshBattle()
    {
        if (battle == null) return;
        // Skrzynka mogła przestać być dostępna (nowa gra) — wyrzucamy ją z listy
        if (!battleRunning) battleRounds.RemoveAll(c => !caseOpener.IsUnlocked(c));

        double cost = battle.GetTotalCost(battleRounds);
        SetText(battleRoundsLabel, battleRounds.Count == 0
            ? "SKRZYNKI W BITWIE  <color=#AEB8C9>— dodaj od 1 do " + battle.maxRounds + " (każda to jedna runda)</color>"
            : $"SKRZYNKI W BITWIE  {battleRounds.Count}/{battle.maxRounds}   <color=#AEB8C9>koszt z kluczami:</color> <color=#8FD166>{Money(cost)}</color>" +
              "   <color=#AEB8C9><size=80%>(kliknij skrzynkę, żeby ją usunąć)</size></color>");

        if (battleStartBtn != null)
        {
            if (battleRunning)
            {
                battleStartBtn.interactable = true;
                battleStartBtn.targetGraphic.color = ButtonGray;
                SetButtonLabel(battleStartBtn, "POMIŃ");
            }
            else
            {
                battleStartBtn.targetGraphic.color = new Color(0.33f, 0.55f, 0.24f);
                battleStartBtn.interactable = battleRounds.Count > 0 && economy.credits >= cost;
                bool rematch = battleRounds.Count > 0 && lastBattleRounds.SequenceEqual(battleRounds);
                SetButtonLabel(battleStartBtn, battleRounds.Count == 0 ? "WALCZ"
                    : $"{(rematch ? "ZAGRAJ PONOWNIE" : "WALCZ")}\n<size=75%>{Money(cost)}</size>");
            }
        }
        if (battleAddBtn != null) battleAddBtn.interactable = !battleRunning && battleRounds.Count < battle.maxRounds;
        if (battleClearBtn != null) battleClearBtn.interactable = !battleRunning && battleRounds.Count > 0;

        if (battleRoundsRow != null && !shownRounds.SequenceEqual(battleRounds)) RebuildBattleRoundsRow();
    }

    private readonly List<WeaponCase> shownRounds = new List<WeaponCase>(); // co jest teraz narysowane w rzędzie

    private static readonly Color ButtonGray = new Color(0.25f, 0.29f, 0.36f);

    private void RebuildBattleRoundsRow()
    {
        for (int i = battleRoundsRow.childCount - 1; i >= 0; i--) Destroy(battleRoundsRow.GetChild(i).gameObject);
        shownRounds.Clear();
        shownRounds.AddRange(battleRounds);
        for (int i = 0; i < battleRounds.Count; i++)
        {
            int index = i;
            WeaponCase c = battleRounds[i];
            Image bg = CreateCaseIconTile(c, battleRoundsRow, 90f);
            CreateRemoveBadge(bg.transform, 30f, false);
            Button b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.onClick.AddListener(() =>
            {
                if (battleRunning || index >= battleRounds.Count) return;
                battleRounds.RemoveAt(index);
                RefreshBattle();
            });
        }
    }

    // Kwadratowy kafelek z ikoną pojemnika
    private Image CreateCaseIconTile(WeaponCase c, Transform parent, float size)
    {
        GameObject go = NewUIObject("CaseIcon", parent);
        Image bg = go.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 3f;
        bg.color = new Color(0.20f, 0.23f, 0.29f);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;
        ((RectTransform)go.transform).sizeDelta = new Vector2(size, size);

        Image icon = NewUIObject("Icon", go.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        if (market != null)
        {
            market.GetSprite(c.id, c.imageUrl, sprite =>
            {
                if (icon == null || sprite == null) return;
                icon.sprite = sprite;
                icon.enabled = true;
            });
        }
        return bg;
    }

    // ---------------------------------------------------------------- wybór skrzynek

    private void OpenBattlePicker()
    {
        if (battleRunning || battlePickerPopup == null || battlePickerGrid == null || database == null || database.loadedDatabase == null) return;

        for (int i = battlePickerGrid.childCount - 1; i >= 0; i--) Destroy(battlePickerGrid.GetChild(i).gameObject);
        battlePickerTiles.Clear();

        // Dostępne pojemniki: najpierw skrzynki, potem pozostałe kategorie; w kategorii od najtańszego
        string[] order = { ContainerCategory.Case, ContainerCategory.Collection, ContainerCategory.Capsule, ContainerCategory.Pin, ContainerCategory.Souvenir };
        IEnumerable<WeaponCase> available = database.loadedDatabase.cases
            .Where(c => c.skins != null && c.skins.Count > 0 && caseOpener.IsUnlocked(c))
            .OrderBy(c => Array.IndexOf(order, c.Category))
            .ThenBy(c => battle.GetRoundCost(c));

        foreach (WeaponCase c in available)
        {
            (TMP_Text count, GameObject minus) = CreateBattlePickerTile(c);
            battlePickerTiles.Add((c, count, minus));
        }

        if (battlePickerTiles.Count == 0)
        {
            ShowToast("Nie masz jeszcze odblokowanych skrzynek", ErrorRed);
            return;
        }
        RefreshBattlePicker();
        battlePickerPopup.SetActive(true);
        battlePickerPopup.transform.SetAsLastSibling();
    }

    private (TMP_Text, GameObject) CreateBattlePickerTile(WeaponCase c)
    {
        GameObject go = NewUIObject("BattleCase", battlePickerGrid);
        Image hit = go.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        Image tile = CreateTileArea(go.transform, 0.30f, out Outline outline);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = tile;
        button.onClick.AddListener(() =>
        {
            if (battleRounds.Count >= battle.maxRounds)
            {
                ShowToast($"Maksymalnie {battle.maxRounds} rund", ErrorRed);
                return;
            }
            battleRounds.Add(c);
            RefreshBattlePicker();
        });

        Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        if (market != null)
        {
            market.GetSprite(c.id, c.imageUrl, sprite =>
            {
                if (icon == null || sprite == null) return;
                icon.sprite = sprite;
                icon.enabled = true;
            });
        }

        TMP_Text count = CreateText("Count", tile.transform, 26, TextAlignmentOptions.TopRight);
        Stretch(count.rectTransform, new Vector2(0.4f, 0.7f), Vector2.one, Vector2.zero, new Vector2(-8f, -4f));
        count.color = GoldColor;
        count.fontStyle = FontStyles.Bold;

        TMP_Text name = CreateText("Name", go.transform, 17, TextAlignmentOptions.TopLeft);
        Stretch(name.rectTransform, Vector2.zero, new Vector2(1f, 0.29f), new Vector2(2f, 0f), new Vector2(-2f, 0f));
        name.text = $"<b>{c.name}</b>\n<color=#8FD166>{Money(battle.GetRoundCost(c))}</color>" + (c.NeedsKey ? " <color=#AEB8C9><size=85%>z kluczem</size></color>" : "");
        name.overflowMode = TextOverflowModes.Ellipsis;

        // "-" w lewym górnym rogu: zabiera jedną sztukę tej skrzynki (widoczny, gdy jest wybrana)
        Button minus = CreateRemoveBadge(tile.transform, 54f, true);
        minus.onClick.AddListener(() =>
        {
            int last = battleRounds.LastIndexOf(c);
            if (last < 0) return;
            battleRounds.RemoveAt(last);
            RefreshBattlePicker();
        });
        return (count, minus.gameObject);
    }

    // Czerwone kółko w lewym górnym rogu: "-" (przycisk w okienku wyboru) albo "×" (znacznik w rzędzie rund)
    private Button CreateRemoveBadge(Transform parent, float size, bool interactive)
    {
        GameObject go = NewUIObject("Remove", parent);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(4f, -4f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.AddComponent<Image>();
        img.sprite = circleSprite;
        img.color = new Color(0.80f, 0.22f, 0.22f, 0.95f);
        img.raycastTarget = interactive;
        TMP_Text label = CreateText("Label", go.transform, size * 0.7f, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, Vector2.zero, Vector2.one);
        label.text = interactive ? "-" : "×";
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.raycastTarget = false;
        if (!interactive) return null;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        return b;
    }

    private void RefreshBattlePicker()
    {
        foreach ((WeaponCase c, TMP_Text count, GameObject minus) in battlePickerTiles)
        {
            int n = battleRounds.Count(r => r == c);
            if (count != null) count.text = n > 0 ? "×" + n : "";
            if (minus != null) minus.SetActive(n > 0);
        }
        double cost = battle.GetTotalCost(battleRounds);
        SetText(battlePickerInfoText,
            $"Rundy {battleRounds.Count}/{battle.maxRounds}   —   koszt: <color=#{(economy.credits >= cost ? "8FD166" : "EB4B4B")}>{Money(cost)}</color>");
    }

    private void CloseBattlePicker()
    {
        if (battlePickerPopup != null) battlePickerPopup.SetActive(false);
        if (battlePickerGrid != null)
            for (int i = battlePickerGrid.childCount - 1; i >= 0; i--) Destroy(battlePickerGrid.GetChild(i).gameObject);
        battlePickerTiles.Clear();
        RefreshBattle();
    }

    // ---------------------------------------------------------------- przebieg bitwy

    private void OnBattleButton()
    {
        if (battle == null) return;
        if (battleRunning)
        {
            skipBattle = true;
            return;
        }
        if (MinigameBusy) return;

        BattleResult result = battle.StartBattle(new List<WeaponCase>(battleRounds), out string error);
        if (result != null)
        {
            lastBattleRounds.Clear();
            lastBattleRounds.AddRange(battleRounds);
        }
        if (result == null)
        {
            ShowToast(error, ErrorRed);
            return;
        }
        StartCoroutine(BattleRoutine(result));
    }

    private void ResetBattleArena()
    {
        ClearChildren(battlePlayerLane);
        ClearChildren(battleBotLane);
        ClearChildren(battlePlayerLoot);
        ClearChildren(battleBotLoot);
        SetText(battlePlayerText, "<b>TY</b>\n<color=#8FD166>$0.00</color>");
        SetText(battleBotText, "<b>BOT</b>\n<color=#8FD166>$0.00</color>");
        SetText(battleRoundText, "VS");
        SetText(battleResultText, "Wyższa łączna wartość dropów wygrywa i zabiera przedmioty obu graczy");
        if (battleResultText != null) battleResultText.color = MutedTextColor;
    }

    private static readonly Color MutedTextColor = new Color(0.68f, 0.72f, 0.79f);

    private static void ClearChildren(RectTransform root)
    {
        if (root == null) return;
        for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
    }

    // Wynik jest już rozliczony — rundy są tylko odkrywane (oba paski kręcą się równocześnie)
    private IEnumerator BattleRoutine(BattleResult result)
    {
        battleRunning = true;
        skipBattle = false;
        ResetBattleArena();
        SetText(battleResultText, "");
        RefreshBattle();

        double playerSum = 0, botSum = 0;
        string botLabel = $"<b>{result.botName}</b> <size=75%><color=#AEB8C9>BOT</color></size>";
        SetText(battleBotText, $"{botLabel}\n<color=#8FD166>$0.00</color>");

        for (int r = 0; r < result.rounds.Count; r++)
        {
            BattleRound round = result.rounds[r];
            SetText(battleRoundText, $"RUNDA {r + 1}/{result.rounds.Count}\n<size=70%><color=#AEB8C9>{round.container.name}</color></size>");

            if (!skipBattle && battlePlayerLane != null && battleBotLane != null)
            {
                ClearChildren(battlePlayerLane);
                ClearChildren(battleBotLane);
                const float tileWidth = 150f;
                float height = battlePlayerLane.rect.height;
                float duration = 3.2f;
                RouletteLane a = CreateRouletteLane(round.container, round.playerItem, 0f, height, tileWidth, duration, battlePlayerLane);
                RouletteLane b = CreateRouletteLane(round.container, round.botItem, 0f, height, tileWidth, duration + 0.25f, battleBotLane);
                AudioManager.Sfx(Sound.CaseOpen);
                float startX = -(tileWidth * 0.5f);
                int lastTile = int.MinValue;
                for (float t = 0f; t < b.duration && !skipBattle; t += AnimDelta)
                {
                    foreach (RouletteLane lane in new[] { a, b })
                    {
                        float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / lane.duration), 4f);
                        lane.strip.anchoredPosition = new Vector2(Mathf.Lerp(startX, lane.endX, k), 0f);
                    }
                    float tension = Mathf.Clamp01((t / b.duration - 0.75f) / 0.25f);
                    TickOnTile(b.strip, tileWidth, ref lastTile, Sound.CaseTick, 1f + 0.07f * tension); // tiki z jednego paska (bota — kręci się dłużej)
                    yield return null;
                }
                if (!skipBattle && AudioManager.Instance != null)
                    AudioManager.Instance.Reveal(BestRarity(new[] { round.playerItem, round.botItem }));
                foreach (RouletteLane lane in new[] { a, b })
                {
                    lane.strip.anchoredPosition = new Vector2(lane.endX, 0f);
                    lane.winnerOutline.effectColor = Color.white;
                    lane.winnerOutline.effectDistance = new Vector2(4f, -4f);
                }
            }

            playerSum += round.playerItem.finalPrice;
            botSum += round.botItem.finalPrice;
            AddBattleLoot(battlePlayerLoot, round.playerItem);
            AddBattleLoot(battleBotLoot, round.botItem);
            string pc = playerSum >= botSum ? "8FD166" : "EB4B4B";
            string bc = botSum > playerSum ? "8FD166" : "EB4B4B";
            SetText(battlePlayerText, $"<b>TY</b>\n<color=#{pc}>{Money(playerSum)}</color>");
            SetText(battleBotText, $"{botLabel}\n<color=#{bc}>{Money(botSum)}</color>");

            if (!skipBattle) yield return new WaitForSeconds(0.6f);
        }

        SetText(battleRoundText, result.won ? "<color=#8FD166>WYGRANA</color>" : "<color=#EB4B4B>PRZEGRANA</color>");
        AudioManager.Sfx(result.won ? Sound.Win : Sound.Lose);
        if (battleResultText != null)
        {
            double lootValue = result.loot.Sum(i => (double)i.finalPrice);
            battleResultText.text = result.won
                ? $"Zgarniasz {result.loot.Count} przedmiotów o wartości {Money(lootValue)} (koszt {Money(result.cost)}) — są w ekwipunku"
                : $"{result.botName} zabiera wszystko. Koszt bitwy: {Money(result.cost)}";
            battleResultText.color = result.won ? MoneyGreen : ErrorRed;
        }
        battleRunning = false;
        RefreshBattle();
        RefreshHud();

        // Wygrana: lista całego łupu (od najdroższego) — sprzedaj część albo wszystko i graj dalej
        if (result.won && result.loot.Count > 0)
        {
            List<DroppedItem> loot = result.loot.OrderByDescending(i => i.finalPrice).ToList();
            ShowMultiReward($"WYGRANA BITWA — ŁUP: {loot.Count} PRZEDMIOTÓW", loot, "Wartość łupu", true);
        }
    }

    // Mały kafelek przedmiotu w kolorze rzadkości (łup z rundy)
    private void AddBattleLoot(RectTransform row, DroppedItem item)
    {
        if (row == null || item == null) return;
        float size = row.rect.height;
        GameObject go = NewUIObject("Loot", row);
        Image bg = go.AddComponent<Image>();
        bg.sprite = shadeSprite != null ? shadeSprite : tileSprite;
        bg.color = GetRarityColor(item.baseSkin.rarity);
        bg.raycastTarget = false;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;

        Image icon = NewUIObject("Icon", go.transform).AddComponent<Image>();
        Stretch(icon.rectTransform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.96f));
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        LoadSkinSprite(item.baseSkin, icon);

        TMP_Text price = CreateText("Price", go.transform, 13, TextAlignmentOptions.Bottom);
        Stretch(price.rectTransform, Vector2.zero, new Vector2(1f, 0.3f));
        price.text = Money(item.finalPrice);
        price.fontStyle = FontStyles.Bold;
        price.color = Color.white;
    }
}
