using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minigra Coinflip (tylko saldo) — część UIManager
public partial class UIManager
{
    [Header("Minigra: Coinflip")]
    public CoinflipManager coinflip;
    public GameObject coinflipView;
    public RectTransform coinRect;       // moneta (obracana przez skalę X)
    public Image coinImage;
    public TMP_Text coinLabel;
    public TMP_Text coinflipBetText;
    public Button[] coinflipBetButtons;  // MIN, 1/2, x2, MAX
    public Button coinCTBtn;
    public Button coinTBtn;
    public Button coinFlipBtn;
    public TMP_Text coinflipInfoText;
    public TMP_Text coinflipResultText;
    public RectTransform coinHistoryRow;

    private static readonly Color CoinCT = new Color(0.33f, 0.52f, 0.82f);
    private static readonly Color CoinT = new Color(0.86f, 0.60f, 0.22f);

    private double coinBet = 1.0;
    private bool coinPickCT = true;
    private bool coinFlipping;
    private readonly List<bool> coinHistory = new List<bool>(); // true = CT, najnowszy pierwszy

    private void InitCoinflip()
    {
        if (coinflipBetButtons != null)
        {
            for (int i = 0; i < coinflipBetButtons.Length; i++)
            {
                int op = i;
                Hook(coinflipBetButtons[i], () => { coinBet = AdjustBet(coinBet, op, coinflip != null ? coinflip.minBet : 0.10); RefreshCoinflip(); });
            }
        }
        Hook(coinCTBtn, () => PickCoinSide(true));
        Hook(coinTBtn, () => PickCoinSide(false));
        Hook(coinFlipBtn, OnCoinFlip);
        ShowCoinFace(true);
    }

    // Wspólne przyciski stawki: 0 MIN, 1 połowa, 2 podwójna, 3 MAX (całe saldo)
    private double AdjustBet(double current, int op, double min)
    {
        switch (op)
        {
            case 0: current = min; break;
            case 1: current /= 2.0; break;
            case 2: current *= 2.0; break;
            case 3: current = Math.Floor(economy.credits * 100.0) / 100.0; break;
        }
        return Math.Max(min, Math.Round(current, 2));
    }

    private void PickCoinSide(bool ct)
    {
        if (coinFlipping) return;
        coinPickCT = ct;
        RefreshCoinflip();
    }

    private void RefreshCoinflip()
    {
        if (coinflip == null) return;
        SetText(coinflipBetText, Money(coinBet));
        SetSelected(coinCTBtn, coinPickCT);
        SetSelected(coinTBtn, !coinPickCT);
        if (coinCTBtn != null && coinPickCT) coinCTBtn.targetGraphic.color = CoinCT;
        if (coinTBtn != null && !coinPickCT) coinTBtn.targetGraphic.color = CoinT;
        SetText(coinflipInfoText,
            $"Szansa: 50%     Wygrana: <color=#8FD166>{Money(Math.Round(coinBet * coinflip.payoutMultiplier, 2))}</color>  (x{coinflip.payoutMultiplier.ToString("0.0#", Inv)})");
        if (coinFlipBtn != null) coinFlipBtn.interactable = !coinFlipping && economy.credits >= coinBet;
        if (coinflipBetButtons != null) foreach (Button b in coinflipBetButtons) if (b != null) b.interactable = !coinFlipping;
        if (coinCTBtn != null) coinCTBtn.interactable = !coinFlipping;
        if (coinTBtn != null) coinTBtn.interactable = !coinFlipping;
    }

    private void OnCoinFlip()
    {
        if (MinigameBusy || coinflip == null) return;
        CoinflipResult result = coinflip.Flip(coinBet, coinPickCT);
        if (result == null)
        {
            ShowToast("Za mało środków!", ErrorRed);
            return;
        }
        pendingPayout = result.payout; // wygrana w HUD dopiero po animacji
        StartCoroutine(CoinFlipRoutine(result));
    }

    // Moneta obraca się (skala X = cos kąta), strona zmienia się, gdy moneta jest "bokiem"; zwalnia pod koniec
    private IEnumerator CoinFlipRoutine(CoinflipResult result)
    {
        coinFlipping = true;
        SetText(coinflipResultText, "");
        RefreshCoinflip();

        const float duration = 2.2f;
        AudioManager.Sfx(Sound.CoinWhoosh);
        int lastTurns = 0;
        int halfTurns = 10 + (result.resultCT == coinShowsCT ? 0 : 1); // parzysta liczba półobrotów = ta sama strona
        bool startCT = coinShowsCT;
        for (float t = 0f; t < duration; t += AnimDelta)
        {
            float k = 1f - Mathf.Pow(1f - t / duration, 3f); // ease-out cubic
            float angle = k * halfTurns * Mathf.PI;
            int turns = Mathf.FloorToInt(angle / Mathf.PI + 0.5f);
            if (turns != lastTurns) { AudioManager.Sfx(Sound.CoinFlipTick, 1f + 0.03f * turns); lastTurns = turns; }
            ShowCoinFace(turns % 2 == 0 ? startCT : !startCT);
            if (coinRect != null)
            {
                coinRect.localScale = new Vector3(Mathf.Max(0.04f, Mathf.Abs(Mathf.Cos(angle))), 1f, 1f);
                coinRect.anchoredPosition = new Vector2(coinRect.anchoredPosition.x, coinBaseY + Mathf.Sin(k * Mathf.PI) * 80f);
            }
            yield return null;
        }
        if (coinRect != null)
        {
            coinRect.localScale = Vector3.one;
            coinRect.anchoredPosition = new Vector2(coinRect.anchoredPosition.x, coinBaseY);
        }
        ShowCoinFace(result.resultCT);
        AudioManager.Sfx(Sound.CoinLand);
        AudioManager.Sfx(result.won ? Sound.Win : Sound.Lose);

        pendingPayout = 0;
        coinFlipping = false;
        coinHistory.Insert(0, result.resultCT);
        if (coinHistory.Count > 10) coinHistory.RemoveAt(coinHistory.Count - 1);
        RefreshCoinHistory();

        if (coinflipResultText != null)
        {
            coinflipResultText.text = result.won ? $"WYGRANA! +{Money(result.payout)}" : $"PRZEGRANA  -{Money(result.bet)}";
            coinflipResultText.color = result.won ? MoneyGreen : ErrorRed;
        }
        RefreshHud();
        RefreshCoinflip();
    }

    private bool coinShowsCT = true;
    private float coinBaseY;
    private bool coinBaseStored;

    private void ShowCoinFace(bool ct)
    {
        coinShowsCT = ct;
        if (coinRect != null && !coinBaseStored)
        {
            coinBaseY = coinRect.anchoredPosition.y;
            coinBaseStored = true;
        }
        if (coinImage != null) coinImage.color = ct ? CoinCT : CoinT;
        SetText(coinLabel, ct ? "CT" : "T");
    }

    private void RefreshCoinHistory()
    {
        if (coinHistoryRow == null) return;
        for (int i = coinHistoryRow.childCount - 1; i >= 0; i--) Destroy(coinHistoryRow.GetChild(i).gameObject);
        foreach (bool ct in coinHistory)
        {
            GameObject dot = NewUIObject("Flip", coinHistoryRow);
            Image img = dot.AddComponent<Image>();
            img.sprite = cardSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 3f;
            img.color = ct ? CoinCT : CoinT;
            dot.AddComponent<LayoutElement>().preferredWidth = 56;
            TMP_Text label = CreateText("Label", dot.transform, 18, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);
            label.text = ct ? "CT" : "T";
            label.fontStyle = FontStyles.Bold;
        }
    }
}
