using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public enum Sound
{
    Click,        // klik w ZARABIAJ
    UiTap,        // zwykły przycisk
    Tab,          // zmiana zakładki / kategorii / minigry
    CaseTick,     // kafelek ruletki skrzynki mija znacznik
    WheelTick,    // koło Upgradera / pasek Jackpota (inny niż skrzynki)
    Buy,          // zakup skrzynki, klucza, odblokowanie
    Sell,         // sprzedaż przedmiotów
    Upgrade,      // ulepszenie w panelu Ulepszeń
    Error,        // komunikat błędu (za mało środków itp.)
    CaseDrop,     // skrzynka wypadła z klikania
    Fever,        // start Rush B
    CoinWhoosh,   // rzut monetą
    CoinFlipTick, // pół-obrót monety
    CoinLand,     // moneta ląduje
    CrashBoom,    // crash
    CashOut,      // wypłata w Crashu
    Win,          // wygrana w minigrze
    Lose,         // przegrana w minigrze
    Achievement,  // ukończone osiągnięcie
    Claim,        // odebranie nagrody
    RankUp,       // awans
    Countdown,    // ostatnie sekundy odliczania (Jackpot)
    Deposit,      // ktoś wrzuca skiny do puli
    Contract,     // podpisanie kontraktu
    CaseOpen,     // otwarcie skrzynki: przekręcenie klucza i zatrzask, przed ruletką
}

// Dźwięki gry. Domyślnie wszystkie są syntetyzowane w kodzie przy starcie (bez plików i licencji);
// każdy można podmienić własnym plikiem w tablicy "overrides" (Inspektor: indeks = wartość enuma Sound).
// Zasady: dźwięki ruletki mają jedno własne źródło i limit częstotliwości, więc przy kilku paskach naraz
// nic się nie nakłada; pozostałe grają z puli źródeł, z minimalnym odstępem między tym samym dźwiękiem.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public EconomyManager economyManager;
    public CaseOpener caseOpener;
    public RankManager rankManager;
    public InventoryAndSaveManager inventoryManager;

    [Tooltip("Własne pliki dźwięków (indeks = wartość Sound). Puste = dźwięk generowany.")]
    public AudioClip[] overrides = new AudioClip[0];
    [Range(0f, 1f)] public float masterVolume = 0.7f;
    public bool muted;

    private const string VolumeKey = "audio_volume", MutedKey = "audio_muted";
    private const int SampleRate = 44100;

    private readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();
    private readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
    private readonly Dictionary<string, AudioClip> revealClips = new Dictionary<string, AudioClip>();
    private AudioSource[] pool;
    private int poolIndex;
    private AudioSource tickSource;   // ruletka / koło — jeden głos, nowy tik ucina poprzedni
    private AudioSource loopSource;   // Crash: narastający dźwięk lotu
    private float lastTickTime;
    private bool wasFever;

    // Minimalny odstęp między odtworzeniami tego samego dźwięku (s)
    private static float MinInterval(Sound s)
    {
        switch (s)
        {
            case Sound.Click: return 0.035f;
            case Sound.UiTap: case Sound.Tab: return 0.05f;
            case Sound.Error: return 0.25f;
            case Sound.Deposit: return 0.12f;
            case Sound.Sell: case Sound.Buy: return 0.08f;
            default: return 0.03f;
        }
    }

    private static float BaseVolume(Sound s)
    {
        switch (s)
        {
            case Sound.Click: return 0.45f;
            case Sound.UiTap: return 0.35f;
            case Sound.Tab: return 0.4f;
            case Sound.CaseTick: case Sound.WheelTick: return 0.5f;
            case Sound.CoinFlipTick: return 0.3f;
            case Sound.Countdown: return 0.5f;
            default: return 0.8f;
        }
    }

    void Awake()
    {
        Instance = this;
        masterVolume = PlayerPrefs.GetFloat(VolumeKey, masterVolume);
        muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;

        pool = new AudioSource[8];
        for (int i = 0; i < pool.Length; i++) pool[i] = NewSource();
        tickSource = NewSource();
        loopSource = NewSource();
        loopSource.loop = true;

        foreach (Sound s in Enum.GetValues(typeof(Sound)))
        {
            int i = (int)s;
            clips[s] = i < overrides.Length && overrides[i] != null ? overrides[i] : Generate(s);
        }
        loopSource.clip = CrashLoopClip();
    }

    void Start()
    {
        if (economyManager != null) economyManager.OnClicked += () => Play(Sound.Click, Random.Range(0.94f, 1.06f));
        if (caseOpener != null) caseOpener.OnCaseDropped += _ => Play(Sound.CaseDrop);
        if (rankManager != null) rankManager.OnRankUp += (_, __) => Play(Sound.RankUp);
        if (inventoryManager != null) inventoryManager.OnItemsSold += _ => Play(Sound.Sell);
    }

    void Update()
    {
        // Start Rush B (EconomyManager nie ma zdarzenia — sprawdzamy zmianę stanu)
        if (economyManager != null)
        {
            if (economyManager.isFeverActive && !wasFever) Play(Sound.Fever);
            wasFever = economyManager.isFeverActive;
        }
    }

    private AudioSource NewSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        return src;
    }

    // ---------------------------------------------------------------- odtwarzanie

    public static void Sfx(Sound s, float pitch = 1f) { if (Instance != null) Instance.Play(s, pitch); }

    public void Play(Sound s, float pitch = 1f, float volume = 1f)
    {
        if (muted || masterVolume <= 0f || !clips.TryGetValue(s, out AudioClip clip) || clip == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(s, out float last) && now - last < MinInterval(s)) return;
        lastPlayed[s] = now;

        AudioSource src = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        src.pitch = pitch;
        src.PlayOneShot(clip, BaseVolume(s) * volume * masterVolume);
    }

    // Tik ruletki / koła: jedno źródło, maks. ~28 tików na sekundę — przy 5 paskach naraz brzmi jak jeden
    public void Tick(Sound s = Sound.CaseTick, float pitch = 1f)
    {
        if (muted || masterVolume <= 0f) return;
        float now = Time.unscaledTime;
        if (now - lastTickTime < 0.035f) return;
        lastTickTime = now;
        tickSource.Stop();
        tickSource.clip = clips[s];
        tickSource.pitch = pitch;
        tickSource.volume = BaseVolume(s) * masterVolume;
        tickSource.Play();
    }

    // Odkrycie przedmiotu: im rzadszy, tym bogatszy akord
    public void Reveal(string rarity)
    {
        if (muted || masterVolume <= 0f) return;
        if (!revealClips.TryGetValue(rarity ?? "", out AudioClip clip))
        {
            clip = GenerateReveal(rarity);
            revealClips[rarity ?? ""] = clip;
        }
        AudioSource src = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        src.pitch = 1f;
        src.PlayOneShot(clip, 0.8f * masterVolume);
    }

    // Crash: narastający ton, wysokość rośnie z mnożnikiem
    public void CrashLoop(bool on, float multiplier = 1f)
    {
        if (!on || muted || masterVolume <= 0f)
        {
            if (loopSource.isPlaying) loopSource.Stop();
            return;
        }
        loopSource.volume = 0.25f * masterVolume;
        loopSource.pitch = Mathf.Min(2.6f, 1f + Mathf.Log(Mathf.Max(1f, multiplier)) * 0.45f);
        if (!loopSource.isPlaying) loopSource.Play();
    }

    // Dźwięk stuknięcia dla przycisków interfejsu (wołane raz po zbudowaniu UI)
    public void AddTapSounds(Transform root, params Button[] exclude)
    {
        HashSet<Button> skip = new HashSet<Button>(exclude);
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
            if (b != null && !skip.Contains(b)) b.onClick.AddListener(() => Play(Sound.UiTap));
    }

    public void SetVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(VolumeKey, masterVolume);
        if (loopSource.isPlaying) loopSource.volume = 0.25f * masterVolume;
    }

    public void SetMuted(bool value)
    {
        muted = value;
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        if (muted) { loopSource.Stop(); tickSource.Stop(); }
    }

    // ---------------------------------------------------------------- synteza

    private enum Wave { Sine, Triangle, Square, Saw, Noise }

    private static float Osc(Wave w, double phase)
    {
        double p = phase - Math.Floor(phase);
        switch (w)
        {
            case Wave.Sine: return (float)Math.Sin(p * 2 * Math.PI);
            case Wave.Triangle: return (float)(1 - 4 * Math.Abs(p - 0.5));
            case Wave.Square: return p < 0.5 ? 0.6f : -0.6f;
            case Wave.Saw: return (float)(2 * p - 1) * 0.6f;
            default: return Random.Range(-1f, 1f);
        }
    }

    // Dodaje do bufora ton: częstotliwość od f0 do f1, atak i wykładnicze wygaszanie
    private static void AddTone(float[] buf, float start, float dur, float f0, float f1, Wave w, float amp, float attack = 0.004f, float decay = 6f)
    {
        int s0 = (int)(start * SampleRate);
        int n = (int)(dur * SampleRate);
        double phase = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float k = i / (float)n;
            float f = Mathf.Lerp(f0, f1, k);
            phase += f / SampleRate;
            float env = (t < attack ? t / attack : 1f) * Mathf.Exp(-decay * t / dur * 1.5f) * (1f - k * k * 0.3f);
            buf[s0 + i] += Osc(w, phase) * amp * env;
        }
    }

    // Szum przefiltrowany dolnoprzepustowo (cutoff 0..1), z wygaszaniem
    private static void AddNoise(float[] buf, float start, float dur, float amp, float cutoff, float decay = 6f)
    {
        int s0 = (int)(start * SampleRate);
        int n = (int)(dur * SampleRate);
        float y = 0f;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            y += cutoff * (Random.Range(-1f, 1f) - y);
            buf[s0 + i] += y * amp * Mathf.Exp(-decay * t / dur * 1.5f);
        }
    }

    private static AudioClip Make(string name, float[] buf)
    {
        // Miękkie zakończenie i normalizacja, żeby nic nie trzeszczało
        float peak = 0.0001f;
        foreach (float v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
        float gain = Mathf.Min(1f, 0.9f / peak);
        int fade = Mathf.Min(buf.Length, SampleRate / 200);
        for (int i = 0; i < buf.Length; i++)
        {
            buf[i] *= gain;
            if (i >= buf.Length - fade) buf[i] *= (buf.Length - i) / (float)fade;
        }
        AudioClip clip = AudioClip.Create(name, buf.Length, 1, SampleRate, false);
        clip.SetData(buf, 0);
        return clip;
    }

    private static float[] Buf(float seconds) => new float[(int)(seconds * SampleRate)];

    private static AudioClip Generate(Sound s)
    {
        float[] b;
        switch (s)
        {
            case Sound.Click:
                b = Buf(0.05f);
                AddTone(b, 0, 0.05f, 1100, 650, Wave.Sine, 0.8f, 0.001f, 9f);
                AddNoise(b, 0, 0.015f, 0.3f, 0.5f, 8f);
                break;
            case Sound.UiTap:
                b = Buf(0.04f);
                AddTone(b, 0, 0.04f, 1600, 1300, Wave.Triangle, 0.6f, 0.001f, 8f);
                break;
            case Sound.Tab:
                b = Buf(0.08f);
                AddTone(b, 0, 0.04f, 900, 900, Wave.Triangle, 0.5f, 0.002f, 6f);
                AddTone(b, 0.035f, 0.045f, 1350, 1350, Wave.Triangle, 0.5f, 0.002f, 6f);
                break;
            case Sound.CaseTick:
                // Suchy plastikowy "tk": ostry transjent szumu + krótkie "ciało" w średnicy, bez wysokiego tonu
                b = Buf(0.028f);
                AddNoise(b, 0, 0.006f, 0.9f, 0.9f, 7f);
                AddNoise(b, 0, 0.018f, 0.45f, 0.35f, 9f);
                AddTone(b, 0, 0.016f, 1450, 900, Wave.Triangle, 0.55f, 0.0003f, 9f);
                AddTone(b, 0, 0.022f, 420, 300, Wave.Sine, 0.45f, 0.0003f, 8f);
                break;
            case Sound.WheelTick:
                b = Buf(0.045f);
                AddTone(b, 0, 0.045f, 640, 420, Wave.Sine, 0.9f, 0.0005f, 8f);
                AddNoise(b, 0, 0.02f, 0.35f, 0.25f, 8f);
                break;
            case Sound.Buy:
                b = Buf(0.35f);
                AddNoise(b, 0, 0.05f, 0.35f, 0.8f, 8f);
                AddTone(b, 0.02f, 0.12f, 1319, 1319, Wave.Sine, 0.6f, 0.002f, 5f);
                AddTone(b, 0.09f, 0.26f, 1760, 1760, Wave.Sine, 0.7f, 0.002f, 4f);
                AddTone(b, 0.09f, 0.26f, 3520, 3520, Wave.Sine, 0.15f, 0.002f, 6f);
                break;
            case Sound.Sell:
                b = Buf(0.3f);
                AddTone(b, 0, 0.12f, 1568, 1568, Wave.Sine, 0.6f, 0.002f, 5f);
                AddTone(b, 0.08f, 0.22f, 1175, 1175, Wave.Sine, 0.6f, 0.002f, 4f);
                AddNoise(b, 0, 0.04f, 0.25f, 0.8f, 8f);
                break;
            case Sound.Upgrade:
                b = Buf(0.45f);
                float[] up = { 523, 659, 784, 1047 };
                for (int i = 0; i < up.Length; i++) AddTone(b, i * 0.06f, 0.25f, up[i], up[i], Wave.Triangle, 0.5f, 0.003f, 4f);
                break;
            case Sound.Error:
                b = Buf(0.26f);
                AddTone(b, 0, 0.11f, 196, 190, Wave.Square, 0.4f, 0.003f, 2f);
                AddTone(b, 0.13f, 0.13f, 156, 150, Wave.Square, 0.4f, 0.003f, 2f);
                break;
            case Sound.CaseDrop:
                b = Buf(0.22f);
                AddTone(b, 0, 0.16f, 330, 660, Wave.Sine, 0.8f, 0.003f, 3f);
                AddTone(b, 0.08f, 0.14f, 990, 990, Wave.Triangle, 0.3f, 0.002f, 5f);
                break;
            case Sound.Fever:
                b = Buf(0.6f);
                AddTone(b, 0, 0.5f, 220, 880, Wave.Saw, 0.45f, 0.01f, 1.5f);
                AddTone(b, 0.35f, 0.25f, 1320, 1320, Wave.Triangle, 0.4f, 0.003f, 4f);
                break;
            case Sound.CoinWhoosh:
                b = Buf(0.35f);
                AddNoise(b, 0, 0.35f, 0.6f, 0.15f, 2.5f);
                AddTone(b, 0, 0.1f, 2637, 2637, Wave.Sine, 0.3f, 0.001f, 6f);
                break;
            case Sound.CoinFlipTick:
                b = Buf(0.04f);
                AddTone(b, 0, 0.04f, 3136, 3136, Wave.Sine, 0.5f, 0.0005f, 8f);
                break;
            case Sound.CoinLand:
                b = Buf(0.5f);
                AddNoise(b, 0, 0.03f, 0.5f, 0.6f, 8f);
                AddTone(b, 0.005f, 0.45f, 2637, 2600, Wave.Sine, 0.5f, 0.001f, 4f);
                AddTone(b, 0.005f, 0.45f, 3951, 3900, Wave.Sine, 0.25f, 0.001f, 5f);
                break;
            case Sound.CrashBoom:
                b = Buf(0.9f);
                AddNoise(b, 0, 0.9f, 0.9f, 0.08f, 3f);
                AddTone(b, 0, 0.6f, 110, 40, Wave.Sine, 0.8f, 0.002f, 3f);
                break;
            case Sound.CashOut:
                b = Buf(0.5f);
                AddNoise(b, 0, 0.05f, 0.3f, 0.8f, 8f);
                AddTone(b, 0.02f, 0.15f, 1047, 1047, Wave.Sine, 0.5f, 0.002f, 4f);
                AddTone(b, 0.1f, 0.15f, 1319, 1319, Wave.Sine, 0.5f, 0.002f, 4f);
                AddTone(b, 0.18f, 0.3f, 2093, 2093, Wave.Sine, 0.6f, 0.002f, 3f);
                break;
            case Sound.Win:
                b = Buf(0.8f);
                float[] win = { 523, 659, 784, 1047 };
                for (int i = 0; i < win.Length; i++) AddTone(b, i * 0.09f, i == 3 ? 0.5f : 0.2f, win[i], win[i], Wave.Triangle, 0.55f, 0.004f, i == 3 ? 2.5f : 4f);
                AddTone(b, 0.27f, 0.5f, 2093, 2093, Wave.Sine, 0.15f, 0.004f, 3f);
                break;
            case Sound.Lose:
                b = Buf(0.7f);
                float[] lose = { 392, 330, 262 };
                for (int i = 0; i < lose.Length; i++) AddTone(b, i * 0.15f, i == 2 ? 0.4f : 0.18f, lose[i], lose[i] * (i == 2 ? 0.97f : 1f), Wave.Triangle, 0.5f, 0.005f, 3f);
                break;
            case Sound.Achievement:
                b = Buf(0.9f);
                float[] ach = { 784, 988, 1175, 1568 };
                for (int i = 0; i < ach.Length; i++) AddTone(b, i * 0.07f, 0.55f, ach[i], ach[i], Wave.Sine, 0.45f, 0.003f, 3f);
                for (int i = 0; i < 6; i++) AddTone(b, 0.3f + i * 0.05f, 0.12f, 2637 + i * 220, 2637 + i * 220, Wave.Sine, 0.12f, 0.001f, 6f);
                break;
            case Sound.Claim:
                b = Buf(0.45f);
                AddNoise(b, 0, 0.05f, 0.3f, 0.8f, 8f);
                AddTone(b, 0.02f, 0.2f, 1568, 1568, Wave.Sine, 0.5f, 0.002f, 4f);
                AddTone(b, 0.1f, 0.3f, 2093, 2093, Wave.Sine, 0.55f, 0.002f, 3f);
                break;
            case Sound.RankUp:
                b = Buf(1.3f);
                float[] rank = { 523, 659, 784, 1047, 1319 };
                for (int i = 0; i < rank.Length; i++) AddTone(b, i * 0.1f, i == 4 ? 0.8f : 0.3f, rank[i], rank[i], Wave.Triangle, 0.5f, 0.004f, i == 4 ? 2f : 3.5f);
                AddTone(b, 0.4f, 0.8f, 659, 659, Wave.Sine, 0.25f, 0.01f, 2f);
                AddTone(b, 0.4f, 0.8f, 784, 784, Wave.Sine, 0.25f, 0.01f, 2f);
                break;
            case Sound.Countdown:
                b = Buf(0.09f);
                AddTone(b, 0, 0.09f, 880, 880, Wave.Square, 0.4f, 0.002f, 4f);
                break;
            case Sound.Deposit:
                b = Buf(0.15f);
                AddTone(b, 0, 0.1f, 600, 900, Wave.Triangle, 0.5f, 0.002f, 4f);
                AddNoise(b, 0, 0.03f, 0.2f, 0.5f, 8f);
                break;
            case Sound.CaseOpen:
                // Klucz w zamku (dwa kliknięcia), zatrzask i krótkie metaliczne "szurnięcie" otwieranej skrzynki
                b = Buf(0.55f);
                AddNoise(b, 0f, 0.012f, 0.8f, 0.85f, 6f);
                AddTone(b, 0f, 0.03f, 900, 600, Wave.Triangle, 0.5f, 0.0005f, 8f);
                AddNoise(b, 0.09f, 0.014f, 0.9f, 0.85f, 6f);
                AddTone(b, 0.09f, 0.04f, 700, 380, Wave.Triangle, 0.6f, 0.0005f, 7f);
                AddTone(b, 0.1f, 0.05f, 140, 90, Wave.Sine, 0.7f, 0.001f, 6f);
                AddNoise(b, 0.17f, 0.3f, 0.35f, 0.12f, 3f);
                AddTone(b, 0.17f, 0.32f, 1250, 1600, Wave.Sine, 0.12f, 0.02f, 3f);
                break;
            case Sound.Contract:
                b = Buf(0.6f);
                AddNoise(b, 0, 0.25f, 0.35f, 0.3f, 3f); // "podpis" — szelest
                AddTone(b, 0.2f, 0.35f, 784, 1047, Wave.Triangle, 0.5f, 0.004f, 3f);
                break;
            default:
                b = Buf(0.05f);
                AddTone(b, 0, 0.05f, 1000, 1000, Wave.Sine, 0.5f);
                break;
        }
        return Make(s.ToString(), b);
    }

    // Akord odkrycia: liczba nut i blask rosną z rzadkością
    private static AudioClip GenerateReveal(string rarity)
    {
        float[][] chords =
        {
            new float[] { 392, 523 },                    // Consumer / Industrial / Mil-Spec
            new float[] { 523, 659, 784 },               // Restricted
            new float[] { 587, 740, 880, 1175 },         // Classified
            new float[] { 659, 831, 988, 1319, 1661 },   // Covert
            new float[] { 784, 988, 1175, 1568, 1976, 2349 }, // Gold
        };
        int tier;
        switch (rarity)
        {
            case "Restricted": tier = 1; break;
            case "Classified": tier = 2; break;
            case "Covert": tier = 3; break;
            case "Gold": tier = 4; break;
            default: tier = 0; break;
        }
        float[] notes = chords[tier];
        float len = 0.55f + tier * 0.3f;
        float[] b = Buf(len);

        // Uderzenie na zatrzymanie paska: niski "thump" + szum, mocniejszy dla rzadszych
        AddTone(b, 0f, 0.12f, 160, 70, Wave.Sine, 0.6f + tier * 0.08f, 0.001f, 5f);
        AddNoise(b, 0f, 0.05f, 0.3f + tier * 0.06f, 0.6f, 6f);

        // Akord: nuty prawie razem (szybkie "rozbicie"), dla Classified+ z oktawą wyżej
        for (int i = 0; i < notes.Length; i++)
        {
            float start = 0.02f + i * 0.025f;
            AddTone(b, start, len - start, notes[i], notes[i], Wave.Sine, 0.32f, 0.006f, 2.2f);
            AddTone(b, start, len - start, notes[i] * 2f, notes[i] * 2f, Wave.Triangle, tier >= 2 ? 0.1f : 0.04f, 0.006f, 3f);
        }
        // "Shing": rosnący błysk szumu dla Covert / Gold, iskry dla Gold
        if (tier >= 3)
        {
            int s0 = (int)(0.03f * SampleRate), n = (int)(0.5f * SampleRate);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float k = i / (float)n;
                y += 0.75f * (Random.Range(-1f, 1f) - y);
                float hp = Random.Range(-1f, 1f) - y; // górne pasmo
                b[s0 + i] += hp * 0.22f * Mathf.Sin(k * Mathf.PI) * (1f - k);
            }
        }
        if (tier >= 4)
            for (int i = 0; i < 10; i++) AddTone(b, 0.15f + i * 0.055f, 0.18f, 2349 + i * 210, 2349 + i * 210, Wave.Sine, 0.09f, 0.001f, 6f);
        return Make("Reveal_" + rarity, b);
    }

    private static AudioClip CrashLoopClip()
    {
        // 1 s pętli: niski ton + lekki saw, bez trzasku na łączeniu (pełne okresy)
        float[] b = Buf(1f);
        for (int i = 0; i < b.Length; i++)
        {
            double t = i / (double)SampleRate;
            b[i] = 0.5f * (float)Math.Sin(2 * Math.PI * 220 * t) + 0.18f * Osc(Wave.Saw, 110 * t) + 0.12f * (float)Math.Sin(2 * Math.PI * 330 * t);
        }
        AudioClip clip = AudioClip.Create("CrashLoop", b.Length, 1, SampleRate, false);
        clip.SetData(b, 0);
        return clip;
    }
}
