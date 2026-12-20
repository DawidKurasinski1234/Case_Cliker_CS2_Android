using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Jackpot (skiny, gracz + 5 botów) — część UIManager
public partial class UIManager
{
    [Header("Minigra: Jackpot")]
    public JackpotManager jackpot;
    public GameObject jackpotView;
    public Button[] jackpotRoomButtons;      // BARDZO NISKI, NISKI, ŚREDNI, WYSOKI
    public TMP_Text jackpotPotText;
    public TMP_Text jackpotTimerText;
    public RectTransform jackpotLane;         // pasek losowania (kafelki graczy)
    public TMP_Text jackpotLaneHint;
    public RectTransform jackpotPlayersList;  // wiersze uczestników
    public TMP_Text jackpotMyText;
    public TMP_Text jackpotInfoText;
    public Button jackpotDepositBtn;
    public TMP_Text jackpotResultText;
    public Sprite circleSprite;              // "awatar" gracza na kafelku losowania

    private int jackpotRoomIndex;
    private bool jackpotAnimating;
    private bool jackpotPickerDuringRound;
    private int lastCountdownSecond = -1;
    private readonly List<DroppedItem> jackpotSelection = new List<DroppedItem>();

    private void InitJackpot()
    {
        if (jackpot == null) return;
        if (jackpotRoomButtons != null)
        {
            for (int i = 0; i < jackpotRoomButtons.Length; i++)
            {
                int index = i;
                Hook(jackpotRoomButtons[i], () => SelectJackpotRoom(index));
                if (i < jackpot.rooms.Length && jackpotRoomButtons[i] != null)
                {
                    JackpotRoom room = jackpot.rooms[i];
                    SetButtonLabel(jackpotRoomButtons[i], $"{room.name}\n<size=70%>{MoneyShort(room.minDeposit)} – {MoneyShort(room.maxDeposit)}</size>");
                }
            }
        }
        Hook(jackpotDepositBtn, OpenJackpotPicker);
        jackpot.OnPoolChanged += RefreshJackpotPlayers;
        jackpot.OnDrawn += HandleJackpotDrawn;
        SelectJackpotRoom(0);
    }

    private static string MoneyShort(double v) => v < 1 ? Money(v) : "$" + v.ToString("#,0.##", Inv);

    private void SelectJackpotRoom(int index)
    {
        if (jackpot == null || jackpot.IsActive || jackpotAnimating) return;
        jackpotRoomIndex = index;
        jackpot.SelectRoom(index);
        ClearChildren(jackpotLane);
        SetText(jackpotResultText, "");
        RefreshJackpot();
    }

    private void RefreshJackpot()
    {
        if (jackpot == null) return;
        bool active = jackpot.IsActive;
        bool locked = active || jackpotAnimating;
        JackpotRoom room = jackpot.SelectedRoom;

        if (jackpotRoomButtons != null)
            for (int i = 0; i < jackpotRoomButtons.Length; i++)
            {
                if (jackpotRoomButtons[i] == null) continue;
                SetSelected(jackpotRoomButtons[i], i == jackpotRoomIndex);
                jackpotRoomButtons[i].interactable = !locked || i == jackpotRoomIndex;
            }

        SetText(jackpotPotText, $"PULA  <color=#8FD166>{Money(jackpot.Pot)}</color>");
        // Odliczanie: piknięcie w każdej z ostatnich 5 sekund
        int second = active ? Mathf.CeilToInt(jackpot.TimeLeft) : -1;
        if (active && second <= 5 && second >= 1 && second != lastCountdownSecond) AudioManager.Sfx(Sound.Countdown);
        lastCountdownSecond = second;

        SetText(jackpotTimerText, active
            ? $"<color=#{(jackpot.TimeLeft <= 5f ? "EB4B4B" : "E3AD38")}>0:{Mathf.CeilToInt(Mathf.Max(0f, jackpot.TimeLeft)):00}</color>"
            : jackpotAnimating ? "LOSOWANIE" : "<color=#AEB8C9>czeka na wkład</color>");
        if (jackpotLaneHint != null) jackpotLaneHint.gameObject.SetActive(!jackpotAnimating && jackpotLane != null && jackpotLane.childCount == 0);

        JackpotPlayer me = active ? jackpot.Player : null;
        int myCount = me != null ? me.items.Count : 0;
        SetText(jackpotMyText, me == null
            ? "<b>TWÓJ WKŁAD</b>\n<color=#AEB8C9>Wrzuć skiny, żeby rozpocząć rundę</color>"
            : $"<b>TWÓJ WKŁAD</b>  {myCount}/{jackpot.maxPlayerItems}\n<color=#8FD166>{Money(me.Value)}</color>   szansa <color=#EB4B4B>{(jackpot.ChanceOf(me) * 100).ToString("0.0", Inv)}%</color>");
        SetText(jackpotInfoText,
            $"Pokój {room.name}: wkład {MoneyShort(room.minDeposit)} – {MoneyShort(room.maxDeposit)}, maks. {jackpot.maxPlayerItems} skinów.\n" +
            $"Odliczanie {jackpot.countdownSeconds:0} s od pierwszego wkładu. Twoja szansa maks. {jackpot.maxPlayerShare * 100:0}%.");

        if (jackpotDepositBtn != null)
        {
            bool can = !jackpotAnimating && myCount < jackpot.maxPlayerItems && (!active || jackpot.TimeLeft > 1f)
                       && (me == null || me.Value < room.maxDeposit);
            jackpotDepositBtn.interactable = can;
            SetButtonLabel(jackpotDepositBtn, active ? "DORZUĆ SKINY" : "WRZUĆ SKINY");
        }
    }

    private void OpenJackpotPicker()
    {
        if (jackpot == null || jackpotAnimating) return;
        int already = jackpot.IsActive ? jackpot.Player.items.Count : 0;
        jackpotSelection.Clear();
        jackpotPickerDuringRound = jackpot.IsActive;
        OpenSkinPicker(jackpotSelection, jackpot.maxPlayerItems - already, OnJackpotPickerClosed);
    }

    private void OnJackpotPickerClosed()
    {
        if (jackpotSelection.Count == 0 || jackpot == null) return;
        // Runda skończyła się, gdy okienko było otwarte — nie zaczynamy po cichu nowej
        if (jackpotAnimating || (jackpotPickerDuringRound && !jackpot.IsActive))
        {
            ShowToast("Runda już się zakończyła", ErrorRed);
            jackpotSelection.Clear();
            return;
        }
        if (!jackpot.Deposit(new List<DroppedItem>(jackpotSelection), out string error)) ShowToast(error, ErrorRed);
        else
        {
            ClearChildren(jackpotLane);
            SetText(jackpotResultText, "");
        }
        jackpotSelection.Clear();
        RefreshJackpot();
    }

    // Wiersze uczestników: kolor, nazwa, ikony skinów, wartość i szansa (gracz na górze, reszta wg wartości)
    private void RefreshJackpotPlayers()
    {
        if (jackpotPlayersList == null || jackpot == null) return;
        if (jackpot.IsActive) AudioManager.Sfx(Sound.Deposit); // ktoś dorzucił skiny
        ClearChildren(jackpotPlayersList);
        foreach (JackpotPlayer p in jackpot.players.OrderByDescending(p => p.isPlayer).ThenByDescending(p => p.Value))
            CreateJackpotRow(p);
        RefreshJackpot();
    }

    private void CreateJackpotRow(JackpotPlayer p)
    {
        GameObject row = NewUIObject("JackpotRow", jackpotPlayersList);
        Image bg = row.AddComponent<Image>();
        bg.sprite = cardSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 3f;
        bg.color = p.isPlayer ? new Color(0.30f, 0.14f, 0.15f) : new Color(0.16f, 0.19f, 0.24f);
        bg.raycastTarget = false;
        row.AddComponent<LayoutElement>().preferredHeight = 70f;

        Image swatch = NewUIObject("Color", row.transform).AddComponent<Image>();
        Stretch(swatch.rectTransform, new Vector2(0f, 0.12f), new Vector2(0f, 0.88f), new Vector2(10f, 0f), new Vector2(20f, 0f));
        swatch.color = p.color;
        swatch.raycastTarget = false;

        TMP_Text name = CreateText("Name", row.transform, 24, TextAlignmentOptions.Left);
        Stretch(name.rectTransform, new Vector2(0f, 0f), new Vector2(0.27f, 1f), new Vector2(32f, 0f), Vector2.zero);
        name.text = p.isPlayer ? "<b>TY</b>" : $"<b>{p.name}</b>";
        name.overflowMode = TextOverflowModes.Ellipsis;

        // Ikony skinów (najdroższe pierwsze), maks. 8 + licznik reszty
        GameObject icons = NewUIObject("Items", row.transform);
        Stretch((RectTransform)icons.transform, new Vector2(0.27f, 0f), new Vector2(0.73f, 1f), new Vector2(0f, 8f), new Vector2(0f, -8f));
        HorizontalLayoutGroup hl = icons.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 4;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;
        List<DroppedItem> sorted = p.items.OrderByDescending(i => i.finalPrice).ToList();
        for (int i = 0; i < sorted.Count && i < 8; i++)
        {
            Image tile = NewUIObject("Item", icons.transform).AddComponent<Image>();
            tile.sprite = shadeSprite != null ? shadeSprite : tileSprite;
            tile.color = GetRarityColor(sorted[i].baseSkin.rarity);
            tile.raycastTarget = false;
            LayoutElement le = tile.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 50f;
            le.preferredHeight = 50f;
            Image icon = NewUIObject("Icon", tile.transform).AddComponent<Image>();
            Stretch(icon.rectTransform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            LoadSkinSprite(sorted[i].baseSkin, icon);
        }
        if (sorted.Count > 8)
        {
            TMP_Text more = CreateText("More", icons.transform, 20, TextAlignmentOptions.Left);
            more.text = "+" + (sorted.Count - 8);
            more.gameObject.AddComponent<LayoutElement>().preferredWidth = 40f;
        }
        if (sorted.Count == 0)
        {
            TMP_Text wait = CreateText("Waiting", icons.transform, 20, TextAlignmentOptions.Left);
            wait.text = "<color=#AEB8C9>czeka…</color>";
            wait.gameObject.AddComponent<LayoutElement>().preferredWidth = 200f;
        }

        TMP_Text value = CreateText("Value", row.transform, 24, TextAlignmentOptions.Right);
        Stretch(value.rectTransform, new Vector2(0.73f, 0f), Vector2.one, Vector2.zero, new Vector2(-14f, 0f));
        value.text = $"<color=#8FD166>{Money(p.Value)}</color>   <b>{(jackpot.ChanceOf(p) * 100).ToString("0.0", Inv)}%</b>";
    }

    // ---------------------------------------------------------------- losowanie

    private void HandleJackpotDrawn(JackpotResult result)
    {
        RefreshJackpotPlayers(); // zaległe wrzuty botów / dobicie puli
        StartCoroutine(JackpotDrawRoutine(result));
    }

    // Pasek jak przy otwieraniu skrzynki, tylko kafelki to gracze (kolor, nazwa, szansa).
    // Wypełniacze losowane wg szans, zwycięzca na pozycji RouletteWinnerIndex.
    private IEnumerator JackpotDrawRoutine(JackpotResult result)
    {
        jackpotAnimating = true;
        SetText(jackpotResultText, "");
        RefreshJackpot();

        if (jackpotLane != null)
        {
            ClearChildren(jackpotLane);
            const float tileWidth = 170f;
            float height = jackpotLane.rect.height;
            RouletteLane lane = CreateJackpotLane(result, height, tileWidth);
            float startX = -(tileWidth * 0.5f);
            float duration = rouletteDuration;
            int lastTile = int.MinValue;
            for (float t = 0f; t < duration; t += AnimDelta)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 4f);
                lane.strip.anchoredPosition = new Vector2(Mathf.Lerp(startX, lane.endX, k), 0f);
                TickOnTile(lane.strip, tileWidth, ref lastTile, Sound.WheelTick); // inny dźwięk niż skrzynki
                yield return null;
            }
            lane.strip.anchoredPosition = new Vector2(lane.endX, 0f);
            lane.winnerOutline.effectColor = Color.white;
            lane.winnerOutline.effectDistance = new Vector2(4f, -4f);
            yield return new WaitForSeconds(0.5f);
        }

        if (jackpotResultText != null)
        {
            double winnerChance = result.pot > 0 ? result.winner.Value / result.pot : 0;
            jackpotResultText.text = result.won
                ? $"WYGRAŁEŚ PULĘ {Money(result.pot)}!\n<size=75%>{result.items.Count} skinów trafia do ekwipunku (szansa {(result.playerChance * 100).ToString("0.0", Inv)}%)</size>"
                : $"Wygrywa {result.winner.name} ({(winnerChance * 100).ToString("0.0", Inv)}%)\n<size=75%>Pula {Money(result.pot)} — Twoja szansa była {(result.playerChance * 100).ToString("0.0", Inv)}%</size>";
            jackpotResultText.color = result.won ? MoneyGreen : ErrorRed;
        }
        AudioManager.Sfx(result.won ? Sound.Win : Sound.Lose);
        jackpotAnimating = false;
        RefreshJackpot();
        RefreshHud();
    }

    private RouletteLane CreateJackpotLane(JackpotResult result, float height, float tileWidth)
    {
        GameObject frame = NewUIObject("Lane", jackpotLane);
        RectTransform frameRt = (RectTransform)frame.transform;
        Stretch(frameRt, Vector2.zero, Vector2.one);
        Image frameImg = frame.AddComponent<Image>();
        frameImg.sprite = cardSprite;
        frameImg.type = Image.Type.Sliced;
        frameImg.color = new Color(0.05f, 0.055f, 0.065f, 1f);
        frameImg.raycastTarget = false;

        GameObject viewport = NewUIObject("Viewport", frame.transform);
        Stretch((RectTransform)viewport.transform, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        viewport.AddComponent<RectMask2D>();

        RectTransform strip = (RectTransform)NewUIObject("Strip", viewport.transform).transform;
        strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f);
        strip.pivot = new Vector2(0f, 0.5f);
        strip.sizeDelta = new Vector2(10f, height - 20f);
        strip.anchoredPosition = new Vector2(-(tileWidth * 0.5f), 0f);

        Outline winnerOutline = null;
        for (int i = 0; i < RouletteTileCount; i++)
        {
            JackpotPlayer p = i == RouletteWinnerIndex ? result.winner : WeightedPlayer(result);
            Outline o = CreateJackpotTile(strip, p, result.pot > 0 ? p.Value / result.pot : 0, i, tileWidth, height - 20f);
            if (i == RouletteWinnerIndex) winnerOutline = o;
        }

        Image marker = NewUIObject("Marker", frame.transform).AddComponent<Image>();
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        marker.rectTransform.sizeDelta = new Vector2(4f, height - 6f);
        marker.color = GoldColor;
        marker.raycastTarget = false;

        float step = tileWidth + RouletteGap;
        float landing = UnityEngine.Random.Range(-0.42f, 0.42f) * tileWidth;
        return new RouletteLane { strip = strip, winnerOutline = winnerOutline, endX = -(RouletteWinnerIndex * step + tileWidth * 0.5f + landing), duration = rouletteDuration };
    }

    private static JackpotPlayer WeightedPlayer(JackpotResult result)
    {
        double roll = UnityEngine.Random.value * result.pot;
        foreach (JackpotPlayer p in result.players)
        {
            if (roll < p.Value) return p;
            roll -= p.Value;
        }
        return result.players[result.players.Count - 1];
    }

    private Outline CreateJackpotTile(RectTransform strip, JackpotPlayer p, double chance, int index, float width, float height)
    {
        GameObject tileGo = NewUIObject("JackpotTile", strip);
        RectTransform rt = (RectTransform)tileGo.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(index * (width + RouletteGap), 0f);

        Image bg = tileGo.AddComponent<Image>();
        bg.sprite = shadeSprite != null ? shadeSprite : tileSprite;
        bg.color = p.color;
        bg.raycastTarget = false;
        Outline outline = tileGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
        outline.effectDistance = new Vector2(1f, -1f);

        // "Awatar": kółko z inicjałem
        Image avatar = NewUIObject("Avatar", tileGo.transform).AddComponent<Image>();
        Stretch(avatar.rectTransform, new Vector2(0.27f, 0.42f), new Vector2(0.73f, 0.92f));
        avatar.sprite = circleSprite;
        avatar.preserveAspect = true;
        avatar.color = new Color(0f, 0f, 0f, 0.35f);
        avatar.raycastTarget = false;
        TMP_Text initial = CreateText("Initial", avatar.transform, 40, TextAlignmentOptions.Center);
        Stretch(initial.rectTransform, Vector2.zero, Vector2.one);
        initial.text = p.isPlayer ? "TY" : p.name.Substring(0, 1).ToUpperInvariant();
        initial.fontStyle = FontStyles.Bold;
        initial.color = Color.white;

        TMP_Text label = CreateText("Label", tileGo.transform, 20, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, new Vector2(0f, 0.04f), new Vector2(1f, 0.40f), new Vector2(6f, 0f), new Vector2(-6f, 0f));
        label.text = $"<b>{(p.isPlayer ? "TY" : p.name)}</b>\n{(chance * 100).ToString("0.0", Inv)}%";
        label.color = Color.white;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return outline;
    }
}
