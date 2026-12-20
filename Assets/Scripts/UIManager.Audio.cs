using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ustawienia dźwięku (zakładka Ustawienia) — część UIManager
public partial class UIManager
{
    [Header("Ustawienia: dźwięk")]
    public TMP_Text soundText;
    public Button soundToggleBtn;
    public Button volumeDownBtn;
    public Button volumeUpBtn;

    private void InitSoundSettings()
    {
        Hook(soundToggleBtn, () =>
        {
            AudioManager a = AudioManager.Instance;
            if (a == null) return;
            a.SetMuted(!a.muted);
            if (!a.muted) a.Play(Sound.UiTap);
            RefreshSoundSettings();
        });
        Hook(volumeDownBtn, () => ChangeVolume(-0.1f));
        Hook(volumeUpBtn, () => ChangeVolume(0.1f));
        RefreshSoundSettings();
    }

    private void ChangeVolume(float delta)
    {
        AudioManager a = AudioManager.Instance;
        if (a == null) return;
        a.SetVolume(Mathf.Round((a.masterVolume + delta) * 10f) / 10f);
        if (a.muted && a.masterVolume > 0f) a.SetMuted(false);
        a.Play(Sound.Click); // próbka głośności
        RefreshSoundSettings();
    }

    private void RefreshSoundSettings()
    {
        AudioManager a = AudioManager.Instance;
        if (a == null) { SetText(soundText, "<b>DŹWIĘK</b>\n<color=#AEB8C9>niedostępny</color>"); return; }
        bool on = !a.muted && a.masterVolume > 0f;
        SetText(soundText, $"<b>DŹWIĘK</b>\nGłośność: <color=#E4AE39>{Mathf.RoundToInt(a.masterVolume * 100)}%</color>" +
                           (on ? "" : "   <color=#EB4B4B>wyciszony</color>"));
        SetButtonLabel(soundToggleBtn, a.muted ? "WŁĄCZ DŹWIĘK" : "WYCISZ");
        if (volumeDownBtn != null) volumeDownBtn.interactable = a.masterVolume > 0.001f;
        if (volumeUpBtn != null) volumeUpBtn.interactable = a.masterVolume < 0.999f;
    }
}
