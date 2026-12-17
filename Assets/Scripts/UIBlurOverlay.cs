using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Rozmyte tło pod nakładką (np. RewardPopup) w stylu CS2 Panorama.
// Jednorazowo przy włączeniu: zrzut ekranu w pełnej rozdzielczości -> kilka kroków pomniejszania na GPU
// (filtrowanie dwuliniowe) -> powiększenie z powrotem. Daje gładkie rozmycie bez pikseli i bez pracy CPU.
[RequireComponent(typeof(RawImage))]
public class UIBlurOverlay : MonoBehaviour
{
    [Range(2, 6)]
    public int blurSteps = 4; // każdy krok to pomniejszenie x2 — więcej = mocniejsze rozmycie
    public Color tintColor = new Color(0.05f, 0.06f, 0.08f, 0.82f); // Ciemny odcień Panoramy CS2
    [Tooltip("Na DirectX/Vulkan/Metal zrzut ekranu bywa odwrócony w pionie — zaznacz/odznacz, jeśli tło jest do góry nogami")]
    public bool flipVertically = true;

    private RawImage targetRawImage;
    private RenderTexture blurredTexture;
    private CanvasGroup parentGroup; // ukrywa zawartość nakładki na czas zrzutu, żeby nie trafiła do rozmytego tła

    void Awake()
    {
        targetRawImage = GetComponent<RawImage>();
        targetRawImage.color = tintColor;
        flipVertically = flipVertically && SystemInfo.graphicsUVStartsAtTop;

        if (transform.parent != null && !transform.parent.TryGetComponent(out parentGroup))
        {
            parentGroup = transform.parent.gameObject.AddComponent<CanvasGroup>();
        }
    }

    // Wywoływane automatycznie za każdym razem, gdy nakładka zostaje włączona
    void OnEnable()
    {
        StartCoroutine(CaptureAndBlurBackground());
    }

    void OnDisable()
    {
        // Jeśli nakładkę zamknięto w trakcie zrzutu — przywracamy widoczność
        if (parentGroup != null) parentGroup.alpha = 1f;
    }

    void OnDestroy()
    {
        if (blurredTexture != null) blurredTexture.Release();
    }

    private IEnumerator CaptureAndBlurBackground()
    {
        // Na jedną klatkę ukrywamy nakładkę, żeby sfotografować czysty ekran pod spodem
        targetRawImage.enabled = false;
        if (parentGroup != null) parentGroup.alpha = 0f;
        yield return new WaitForEndOfFrame();

        int width = Screen.width;
        int height = Screen.height;

        RenderTexture full = RenderTexture.GetTemporary(width, height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(full);

        // Pomniejszanie krok po kroku (każdy Blit uśrednia piksele dzięki filtrowaniu dwuliniowemu)
        RenderTexture current = full;
        int w = width, h = height;
        for (int i = 0; i < blurSteps; i++)
        {
            w = Mathf.Max(1, w / 2);
            h = Mathf.Max(1, h / 2);
            RenderTexture next = RenderTexture.GetTemporary(w, h, 0);
            next.filterMode = FilterMode.Bilinear;
            if (i == 0 && flipVertically)
                Graphics.Blit(current, next, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else
                Graphics.Blit(current, next);
            RenderTexture.ReleaseTemporary(current);
            current = next;
        }

        // Powiększenie o dwa kroki z powrotem — wygładza "kwadraty" przy rozciąganiu na cały ekran
        int finalW = Mathf.Max(1, width >> Mathf.Max(0, blurSteps - 2));
        int finalH = Mathf.Max(1, height >> Mathf.Max(0, blurSteps - 2));
        RenderTexture up = RenderTexture.GetTemporary(Mathf.Min(finalW, w * 2), Mathf.Min(finalH, h * 2), 0);
        up.filterMode = FilterMode.Bilinear;
        Graphics.Blit(current, up);
        RenderTexture.ReleaseTemporary(current);

        if (blurredTexture == null || blurredTexture.width != finalW || blurredTexture.height != finalH)
        {
            if (blurredTexture != null) blurredTexture.Release();
            blurredTexture = new RenderTexture(finalW, finalH, 0) { filterMode = FilterMode.Bilinear };
        }
        Graphics.Blit(up, blurredTexture);
        RenderTexture.ReleaseTemporary(up);

        targetRawImage.texture = blurredTexture;
        targetRawImage.enabled = true;
        if (parentGroup != null) parentGroup.alpha = 1f;
    }
}
