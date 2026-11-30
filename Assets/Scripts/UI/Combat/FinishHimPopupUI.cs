using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FinishHimPopupUI — Hiệu ứng pop-up biểu ngữ "FINISH HIM!" ở trung tâm sàn đấu
/// khi máu kẻ địch giảm xuống dưới 5 HP. Không chặn thao tác kéo-thả xúc xắc của người chơi.
/// </summary>
public class FinishHimPopupUI : MonoBehaviour
{
    private static FinishHimPopupUI activeInstance;
    private static Sprite cachedFinishSprite;
    private static Sprite cachedRadialGlowSprite;

    private RectTransform popupRect;
    private CanvasGroup canvasGroup;
    private Image bannerImage;
    private Image glowImage;
    private Image flashRingImage;
    private Coroutine animCoroutine;

    private static readonly Vector2 BaseAnchoredPos = new Vector2(0f, 145f);
    private static readonly Vector2 BannerSize = new Vector2(540f, 540f);

    public static void ShowOnActiveCanvas()
    {
        Canvas targetCanvas = FindRootCanvas();
        if (targetCanvas == null) return;

        if (activeInstance == null || activeInstance.transform.parent != targetCanvas.transform)
        {
            FinishHimPopupUI existing = targetCanvas.GetComponentInChildren<FinishHimPopupUI>(true);
            if (existing != null)
            {
                activeInstance = existing;
            }
            else
            {
                GameObject go = new GameObject("FinishHimPopupUI", typeof(RectTransform), typeof(CanvasGroup));
                go.transform.SetParent(targetCanvas.transform, false);
                activeInstance = go.AddComponent<FinishHimPopupUI>();
                activeInstance.BuildHierarchy();
            }
        }

        activeInstance.PlayPopup();
    }

    public static void HideIfActive()
    {
        if (activeInstance != null && activeInstance.gameObject != null && activeInstance.gameObject.activeSelf)
        {
            activeInstance.DismissQuickly();
        }
    }

    private static Canvas FindRootCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>();
        Canvas fallback = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.isRootCanvas) return c;
            if (fallback == null) fallback = c;
        }
        return fallback;
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    private void BuildHierarchy()
    {
        popupRect = GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.anchoredPosition = BaseAnchoredPos;
        popupRect.sizeDelta = BannerSize;

        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0f;

        EnsureRadialGlowSprite();

        // 1. Vòng hào quang đỏ huyết phía sau chữ FINISH HIM!
        GameObject glowGo = new GameObject("BloodAuraGlow", typeof(RectTransform), typeof(Image));
        glowGo.transform.SetParent(transform, false);
        RectTransform glowRt = glowGo.GetComponent<RectTransform>();
        glowRt.anchoredPosition = new Vector2(0f, 18f);
        glowRt.sizeDelta = new Vector2(680f, 340f);

        glowImage = glowGo.GetComponent<Image>();
        glowImage.sprite = cachedRadialGlowSprite;
        glowImage.color = new Color(0.75f, 0.04f, 0.08f, 0.62f);
        glowImage.raycastTarget = false;

        // 2. Tia sáng bùng nổ lúc chữ đập xuống màn hình
        GameObject burstGo = new GameObject("ImpactBurstGlow", typeof(RectTransform), typeof(Image));
        burstGo.transform.SetParent(transform, false);
        RectTransform burstRt = burstGo.GetComponent<RectTransform>();
        burstRt.anchoredPosition = new Vector2(0f, 24f);
        burstRt.sizeDelta = new Vector2(760f, 260f);

        flashRingImage = burstGo.GetComponent<Image>();
        flashRingImage.sprite = cachedRadialGlowSprite;
        flashRingImage.color = new Color(1f, 0.32f, 0.18f, 0f);
        flashRingImage.raycastTarget = false;

        // 3. Hình chữ FINISH HIM! từ file finish.png
        GameObject bannerGo = new GameObject("FinishHimBanner", typeof(RectTransform), typeof(Image));
        bannerGo.transform.SetParent(transform, false);
        RectTransform bannerRt = bannerGo.GetComponent<RectTransform>();
        bannerRt.anchoredPosition = Vector2.zero;
        bannerRt.sizeDelta = BannerSize;

        bannerImage = bannerGo.GetComponent<Image>();
        bannerImage.sprite = ResolveFinishSprite();
        bannerImage.preserveAspect = true;
        bannerImage.color = Color.white;
        bannerImage.raycastTarget = false;

        gameObject.SetActive(false);
    }

    public void PlayPopup()
    {
        if (popupRect == null)
        {
            BuildHierarchy();
        }

        if (bannerImage != null && bannerImage.sprite == null)
        {
            bannerImage.sprite = ResolveFinishSprite();
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        if (animCoroutine != null)
        {
            StopCoroutine(animCoroutine);
        }
        animCoroutine = StartCoroutine(PopupSequenceCoroutine());
    }

    public void DismissQuickly()
    {
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(false);
            return;
        }

        if (animCoroutine != null)
        {
            StopCoroutine(animCoroutine);
        }
        animCoroutine = StartCoroutine(QuickFadeOutCoroutine());
    }

    private IEnumerator PopupSequenceCoroutine()
    {
        popupRect.anchoredPosition = BaseAnchoredPos;
        canvasGroup.alpha = 0f;

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.26f, 12f);
        }

        // Pha 1: Slam / Pop-up nảy mạnh ra màn hình (0.00s -> 0.16s phóng vượt ngưỡng 1.25x)
        float popOutTime = 0.16f;
        float elapsed = 0f;
        while (elapsed < popOutTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popOutTime);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            canvasGroup.alpha = Mathf.Clamp01(t * 1.8f);
            float scale = Mathf.Lerp(0.22f, 1.26f, easeOut);
            popupRect.localScale = new Vector3(scale, scale, 1f);
            popupRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, 2.5f, easeOut));

            if (flashRingImage != null)
            {
                flashRingImage.color = new Color(1f, 0.35f, 0.2f, Mathf.Sin(t * Mathf.PI) * 0.75f);
                flashRingImage.transform.localScale = Vector3.Lerp(new Vector3(0.5f, 0.5f, 1f), new Vector3(1.35f, 1.2f, 1f), easeOut);
            }

            yield return null;
        }

        // Pha 2: Thu hồi nảy đàn hồi về kích thước chuẩn 1.0x (0.16s -> 0.28s)
        float settleTime = 0.12f;
        elapsed = 0f;
        while (elapsed < settleTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / settleTime);
            float smooth = t * t * (3f - 2f * t);

            canvasGroup.alpha = 1f;
            float scale = Mathf.Lerp(1.26f, 1.0f, smooth);
            popupRect.localScale = new Vector3(scale, scale, 1f);
            popupRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(2.5f, 0f, smooth));

            if (flashRingImage != null)
            {
                flashRingImage.color = new Color(1f, 0.25f, 0.15f, Mathf.Lerp(0.35f, 0f, t));
            }

            yield return null;
        }

        if (flashRingImage != null)
        {
            flashRingImage.color = new Color(1f, 0.25f, 0.15f, 0f);
        }

        // Pha 3: Giữ nhịp đập rực lửa và rung nhẹ tại trung tâm (0.28s -> 1.65s)
        float holdTime = 1.37f;
        elapsed = 0f;
        while (elapsed < holdTime)
        {
            elapsed += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(elapsed * 9.5f) * 0.042f;
            float tremorX = Mathf.Sin(elapsed * 38f) * Mathf.Lerp(2.5f, 0.4f, elapsed / holdTime);
            float tremorY = Mathf.Cos(elapsed * 31f) * Mathf.Lerp(1.8f, 0.3f, elapsed / holdTime);

            popupRect.localScale = new Vector3(pulse, pulse, 1f);
            popupRect.anchoredPosition = BaseAnchoredPos + new Vector2(tremorX, tremorY);

            if (glowImage != null)
            {
                float glowAlpha = 0.52f + Mathf.Sin(elapsed * 8f) * 0.16f;
                glowImage.color = new Color(0.82f, 0.05f, 0.09f, glowAlpha);
            }

            yield return null;
        }

        // Pha 4: Bay nhẹ lên và mờ dần (1.65s -> 2.10s)
        float fadeTime = 0.45f;
        elapsed = 0f;
        Vector2 startFadePos = popupRect.anchoredPosition;
        Vector2 endFadePos = BaseAnchoredPos + new Vector2(0f, 28f);

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeTime);
            float easeIn = t * t;

            canvasGroup.alpha = 1f - easeIn;
            float scale = Mathf.Lerp(1.0f, 1.10f, t);
            popupRect.localScale = new Vector3(scale, scale, 1f);
            popupRect.anchoredPosition = Vector2.Lerp(startFadePos, endFadePos, t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        animCoroutine = null;
        gameObject.SetActive(false);
    }

    private IEnumerator QuickFadeOutCoroutine()
    {
        float startAlpha = canvasGroup != null ? canvasGroup.alpha : 0f;
        float duration = 0.15f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration));
            }
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        animCoroutine = null;
        gameObject.SetActive(false);
    }

    private static Sprite ResolveFinishSprite()
    {
        if (cachedFinishSprite != null) return cachedFinishSprite;

        cachedFinishSprite = Resources.Load<Sprite>("UI/Finish_Him");
        if (cachedFinishSprite != null) return cachedFinishSprite;

        Texture2D resTex = Resources.Load<Texture2D>("UI/Finish_Him");
        if (resTex != null)
        {
            cachedFinishSprite = Sprite.Create(
                resTex,
                new Rect(0f, 0f, resTex.width, resTex.height),
                new Vector2(0.5f, 0.5f));
            return cachedFinishSprite;
        }

#if UNITY_EDITOR
        cachedFinishSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Finish_Him.png");
        if (cachedFinishSprite != null) return cachedFinishSprite;
#endif

        cachedFinishSprite = TryLoadSpriteFromDisk("Assets/Resources/UI/Finish_Him.png");
        if (cachedFinishSprite != null) return cachedFinishSprite;

        cachedFinishSprite = TryLoadSpriteFromDisk("backgr/finish.png");
        return cachedFinishSprite;
    }

    private static Sprite TryLoadSpriteFromDisk(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }
        catch { }
        return null;
    }

    private static void EnsureRadialGlowSprite()
    {
        if (cachedRadialGlowSprite != null) return;

        const int w = 64;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f;
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha * (3f - 2f * alpha);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedRadialGlowSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f));
    }
}
