using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minigra Crash (saldo albo skiny) — część UIManager
public partial class UIManager
{
    [Header("Minigra: Crash")]
    public CrashManager crash;
    public GameObject crashView;
    public RawImage crashGraph;           // wykres rysowany do tekstury w runtime
    public TMP_Text crashMultiplierText;
    public Button crashCreditModeBtn;
    public Button crashSkinModeBtn;
    public GameObject crashCreditGroup;
    public GameObject crashSkinGroup;
    public TMP_Text crashBetText;
    public Button[] crashBetButtons;      // MIN, 1/2, x2, MAX
    public TMP_Text crashSkinBetText;
    public Button crashPickSkinsBtn;
    public Button[] crashAutoButtons;     // WYŁ, x1.5, x2, x5, x10 (CrashManager.autoCashoutOptions)
    public TMP_Text crashInfoText;
    public Button crashActionBtn;         // START / WYPŁAĆ
    public TMP_Text crashResultText;
    public TMP_Text crashHistoryText;

    private const int GraphW = 512, GraphH = 256;
    private static readonly Color32 GraphLine = new Color32(143, 209, 102, 255);
    private static readonly Color32 GraphFill = new Color32(143, 209, 102, 50);
    private static readonly Color32 GraphCrash = new Color32(235, 75, 75, 255);
    private static readonly Color32 GraphCrashFill = new Color32(235, 75, 75, 45);
    private static readonly Color32 GraphGrid = new Color32(255, 255, 255, 14);

    private bool crashSkinMode;
    private double crashBet = 1.0;
    private readonly List<DroppedItem> crashSkinBet = new List<DroppedItem>();
    private int crashAutoIndex;
    private Texture2D graphTex;
    private Color32[] graphPixels;

    private void InitCrash()
    {
        if (crashBetButtons != null)
        {
            for (int i = 0; i < crashBetButtons.Length; i++)
            {
                int op = i;
                Hook(crashBetButtons[i], () => { crashBet = AdjustBet(crashBet, op, crash != null ? crash.minBet : 0.10); RefreshCrash(); });
            }
        }
        if (crashAutoButtons != null)
        {
            for (int i = 0; i < crashAutoButtons.Length; i++)
            {
                int index = i;
                Hook(crashAutoButtons[i], () => { if (crash == null || !crash.IsRunning) { crashAutoIndex = index; RefreshCrash(); } });
            }
        }
        Hook(crashCreditModeBtn, () => SetCrashMode(false));
        Hook(crashSkinModeBtn, () => SetCrashMode(true));
        Hook(crashPickSkinsBtn, () => OpenSkinPicker(crashSkinBet, crash != null ? crash.maxBetItems : 10, RefreshCrash));
        Hook(crashActionBtn, OnCrashAction);

        if (crash != null)
        {
            crash.OnCrashed += HandleCrashed;
            crash.OnCashedOut += HandleCashedOut;
        }

        if (crashGraph != null)
        {
            graphTex = new Texture2D(GraphW, GraphH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            graphPixels = new Color32[GraphW * GraphH];
            crashGraph.texture = graphTex;
            DrawCrashGraph(0f, false);
        }
        SetCrashMode(false);
    }

    private void SetCrashMode(bool skins)
    {
        if (crash != null && crash.IsRunning) return;
        crashSkinMode = skins;
        SetSelected(crashCreditModeBtn, !skins);
        SetSelected(crashSkinModeBtn, skins);
        if (crashCreditGroup != null) crashCreditGroup.SetActive(!skins);
        if (crashSkinGroup != null) crashSkinGroup.SetActive(skins);
        RefreshCrash();
    }

    private float SelectedAutoCashout =>
        crash != null && crashAutoIndex < crash.autoCashoutOptions.Length ? crash.autoCashoutOptions[crashAutoIndex] : 0f;

    private void RefreshCrash()
    {
        if (crash == null) return;
        bool running = crash.IsRunning;
        crashSkinBet.RemoveAll(i => !inventory.playerInventory.Contains(i));
        double skinValue = SumValue(crashSkinBet);
        double betValue = running ? crash.BetValue : crashSkinMode ? skinValue : crashBet;

        SetText(crashBetText, Money(crashBet));
        SetText(crashSkinBetText, crashSkinBet.Count == 0
            ? "<color=#AEB8C9>nie wybrano skinów</color>"
            : $"{crashSkinBet.Count} szt.  —  {Money(skinValue)}");

        if (crashAutoButtons != null)
        {
            for (int i = 0; i < crashAutoButtons.Length; i++)
            {
                if (crashAutoButtons[i] == null) continue;
                float v = i < crash.autoCashoutOptions.Length ? crash.autoCashoutOptions[i] : 0f;
                SetButtonLabel(crashAutoButtons[i], v <= 1f ? "WYŁ." : $"x{v.ToString("0.0#", Inv)}");
                SetSelected(crashAutoButtons[i], i == crashAutoIndex);
                crashAutoButtons[i].interactable = !running;
            }
        }

        float auto = SelectedAutoCashout;
        SetText(crashInfoText, running
            ? $"Wkład {Money(crash.BetValue)}   →   teraz {Money(Math.Round(crash.BetValue * Math.Floor(crash.CurrentMultiplier * 100) / 100, 2))}"
            : auto > 1f
                ? $"Automatyczna wypłata przy x{auto.ToString("0.0#", Inv)}  =  {Money(Math.Round(betValue * auto, 2))}"
                : "Wypłać przed crashem — im dłużej czekasz, tym wyższy mnożnik");

        if (crashActionBtn != null)
        {
            if (running)
            {
                crashActionBtn.interactable = true;
                crashActionBtn.targetGraphic.color = new Color(0.89f, 0.68f, 0.22f);
                SetButtonLabel(crashActionBtn,
                    $"WYPŁAĆ\n<size=75%>{Money(Math.Round(crash.BetValue * Math.Floor(crash.CurrentMultiplier * 100) / 100, 2))}</size>");
            }
            else
            {
                crashActionBtn.targetGraphic.color = new Color(0.33f, 0.55f, 0.24f);
                bool canStart = crashSkinMode ? crashSkinBet.Count > 0 : economy.credits >= crashBet;
                crashActionBtn.interactable = canStart;
                SetButtonLabel(crashActionBtn, "START");
            }
        }

        bool idle = !running;
        if (crashBetButtons != null) foreach (Button b in crashBetButtons) if (b != null) b.interactable = idle;
        if (crashPickSkinsBtn != null) crashPickSkinsBtn.interactable = idle;
        if (crashCreditModeBtn != null) crashCreditModeBtn.interactable = idle;
        if (crashSkinModeBtn != null) crashSkinModeBtn.interactable = idle;

        if (crashHistoryText != null)
        {
            crashHistoryText.text = crash.history.Count == 0 ? "" : "Ostatnie:  " + string.Join("   ", crash.history.Select(h =>
                $"<color=#{(h >= 2f ? "8FD166" : "EB4B4B")}>x{h.ToString("0.00", Inv)}</color>"));
        }
    }

    private void OnCrashAction()
    {
        if (crash == null) return;
        if (crash.IsRunning)
        {
            crash.CashOut(); // wynik obsługuje HandleCashedOut
            return;
        }
        if (MinigameBusy) return;

        SetText(crashResultText, "");
        string error;
        bool ok = crashSkinMode
            ? crash.StartSkins(new List<DroppedItem>(crashSkinBet), SelectedAutoCashout, out error)
            : crash.StartCredits(crashBet, SelectedAutoCashout, out error);
        if (!ok)
        {
            ShowToast(error, ErrorRed);
            return;
        }
        if (crashSkinMode) crashSkinBet.Clear();
        RefreshCrash();
        RefreshHud();
    }

    private void HandleCrashed(float point)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.CrashLoop(false);
        AudioManager.Sfx(Sound.CrashBoom);
        DrawCrashGraph(crash.Elapsed, true); // czerwony wykres zostaje do kolejnej rundy
        SetText(crashMultiplierText, $"<color=#EB4B4B>CRASH\nx{point.ToString("0.00", Inv)}</color>");
        if (crashResultText != null)
        {
            crashResultText.text = $"PRZEGRANA  -{Money(crash.BetValue)}";
            crashResultText.color = ErrorRed;
        }
        RefreshCrash();
        RefreshHud();
    }

    private void HandleCashedOut(CrashCashout result)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.CrashLoop(false);
        AudioManager.Sfx(Sound.CashOut);
        DrawCrashGraph(crash.Elapsed, false);
        SetText(crashMultiplierText, $"<color=#8FD166>x{result.multiplier.ToString("0.00", Inv)}</color>");
        if (crashResultText != null)
        {
            crashResultText.text = result.rewardItem != null
                ? $"WYPŁATA x{result.multiplier.ToString("0.00", Inv)}: {result.rewardItem.baseSkin.name}" +
                  (result.rewardCredits > 0 ? $" + {Money(result.rewardCredits)}" : "")
                : $"WYPŁATA x{result.multiplier.ToString("0.00", Inv)}: +{Money(result.payout)}";
            crashResultText.color = MoneyGreen;
        }
        if (result.rewardItem != null) ShowReward(result.rewardItem, false, $"CRASH x{result.multiplier.ToString("0.00", Inv)}!");
        RefreshCrash();
        RefreshHud();
    }

    // Co klatkę w trakcie rundy: mnożnik i wykres (tylko gdy widok Crasha jest widoczny)
    private void UpdateCrashFrame()
    {
        if (crash == null || !crash.IsRunning || crashView == null || !crashView.activeInHierarchy) return;
        float m = crash.CurrentMultiplier;
        if (AudioManager.Instance != null) AudioManager.Instance.CrashLoop(true, m); // ton rośnie z mnożnikiem
        SetText(crashMultiplierText, $"x{m.ToString("0.00", Inv)}");
        DrawCrashGraph(crash.Elapsed, false);
    }

    // Krzywa m(t) od 0 do elapsed; skala osi rośnie razem z rundą (min. 8 s i x2)
    private void DrawCrashGraph(float elapsed, bool crashed)
    {
        if (graphTex == null) return;
        float tMax = Mathf.Max(8f, elapsed * 1.15f);
        float mMax = Mathf.Max(2f, crash != null ? crash.MultiplierAt(elapsed) * 1.2f : 2f);
        Color32 line = crashed ? GraphCrash : GraphLine;
        Color32 fill = crashed ? GraphCrashFill : GraphFill;
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int i = 0; i < graphPixels.Length; i++) graphPixels[i] = clear;
        // poziome linie co x1
        for (int g = 1; g < (int)mMax; g++)
        {
            int gy = Mathf.RoundToInt((g - 1f) / (mMax - 1f) * (GraphH - 1));
            if (gy <= 0 || gy >= GraphH) continue;
            for (int x = 0; x < GraphW; x++) graphPixels[gy * GraphW + x] = GraphGrid;
        }

        int lastX = Mathf.Min(GraphW - 1, Mathf.FloorToInt(elapsed / tMax * (GraphW - 1)));
        int prevY = 0;
        for (int x = 0; x <= lastX; x++)
        {
            float t = x / (float)(GraphW - 1) * tMax;
            float m = crash != null ? crash.MultiplierAt(t) : 1f;
            int y = Mathf.Clamp(Mathf.RoundToInt((m - 1f) / (mMax - 1f) * (GraphH - 1)), 0, GraphH - 1);
            for (int yy = 0; yy < y; yy++) graphPixels[yy * GraphW + x] = fill;
            // linia 4 px grubości, łącząca z poprzednią kolumną (stroma końcówka)
            int from = Mathf.Min(prevY, y) - 2, to = Mathf.Max(prevY, y) + 2;
            for (int yy = Mathf.Max(0, from); yy <= Mathf.Min(GraphH - 1, to); yy++) graphPixels[yy * GraphW + x] = line;
            prevY = y;
        }
        graphTex.SetPixels32(graphPixels);
        graphTex.Apply(false);
    }
}
