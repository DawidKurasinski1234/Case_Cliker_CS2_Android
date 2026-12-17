using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class UIBlurOverlay : MonoBehaviour
{
    [Range(1, 8)]
    public int downsampleFactor = 4; // Im większa wartość, tym mocniejsze rozmycie i mniejsze zużycie RAM
    public Color tintColor = new Color(0.08f, 0.10f, 0.14f, 0.78f); // Ciemny odcień Panoramy CS2

    private RawImage targetRawImage;
    private Texture2D capturedTexture;

    void Awake()
    {
        targetRawImage = GetComponent<RawImage>();
        targetRawImage.color = tintColor;
    }

    // Wywoływane automatycznie za każdym razem, gdy zakładka zostaje włączona
    void OnEnable()
    {
        StartCoroutine(CaptureAndBlurBackground());
    }

    private IEnumerator CaptureAndBlurBackground()
    {
        // Ukrywamy na jedną klatkę samą nakładkę, żeby sfotografować czysty ekran główny pod spodem
        targetRawImage.enabled = false;
        yield return new WaitForEndOfFrame();

        int width = Screen.width / downsampleFactor;
        int height = Screen.height / downsampleFactor;

        if (capturedTexture == null || capturedTexture.width != width || capturedTexture.height != height)
        {
            if (capturedTexture != null) Destroy(capturedTexture);
            capturedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
            capturedTexture.filterMode = FilterMode.Bilinear;
        }

        // Pobieramy aktualny widok ekranu
        RenderTexture rt = RenderTexture.GetTemporary(width, height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);

        RenderTexture.active = rt;
        capturedTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        capturedTexture.Apply();

        // Lekkie rozmycie pudełkowe (Box Blur) na niskiej rozdzielczości (< 1ms)
        ApplyFastBoxBlur(capturedTexture, 2);

        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        targetRawImage.texture = capturedTexture;
        targetRawImage.enabled = true;
    }

    private void ApplyFastBoxBlur(Texture2D tex, int iterations)
    {
        Color[] pixels = tex.GetPixels();
        Color[] blurred = new Color[pixels.Length];
        int w = tex.width;
        int h = tex.height;

        for (int iter = 0; iter < iterations; iter++)
        {
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    blurred[idx] = (
                        pixels[idx] +
                        pixels[idx - 1] + pixels[idx + 1] +
                        pixels[idx - w] + pixels[idx + w]
                    ) * 0.2f;
                }
            }
            System.Array.Copy(blurred, pixels, pixels.Length);
        }

        tex.SetPixels(pixels);
        tex.Apply();
    }
}