using System.Collections; // Thư viện cung cấp IEnumerator phục vụ chạy chuỗi hoạt ảnh Coroutine cho biểu ngữ pop-up
using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, RectTransform, CanvasGroup, Sprite, Texture2D, Mathf, Time, Resources, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Image)

/// <summary>
/// FinishHimPopupUI — Hiệu ứng pop-up biểu ngữ "FINISH HIM!" ở trung tâm sàn đấu
/// khi máu kẻ địch giảm xuống dưới 5 HP. Không chặn thao tác kéo-thả xúc xắc của người chơi.
/// </summary>
public class FinishHimPopupUI : MonoBehaviour
{
    /// <summary>Instance đang hoạt động (singleton theo Canvas hiện tại) của pop-up Finish Him.</summary>
    private static FinishHimPopupUI activeInstance;
    /// <summary>Bộ nhớ đệm (cache) cho Sprite biểu ngữ "FINISH HIM!" để tránh nạp lại nhiều lần.</summary>
    private static Sprite cachedFinishSprite;

    /// <summary>
    /// Đặt lại các biến tĩnh khi Unity khởi động lại subsystem (hỗ trợ Enter Play Mode không reload domain).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeInstance = null;
        cachedFinishSprite = null;
    }

    /// <summary>RectTransform gốc dùng để điều khiển vị trí, tỷ lệ phóng to/thu nhỏ và góc xoay khi chạy hiệu ứng.</summary>
    private RectTransform popupRect;
    /// <summary>CanvasGroup dùng để điều khiển độ mờ (alpha) tổng thể và tắt chặn raycast.</summary>
    private CanvasGroup canvasGroup;
    /// <summary>Ảnh chính hiển thị dòng chữ biểu ngữ "FINISH HIM!".</summary>
    private Image bannerImage;
    /// <summary>Ảnh hào quang đỏ huyết phía sau biểu ngữ.</summary>
    private Image glowImage;
    /// <summary>Ảnh vòng sáng bùng nổ tại thời điểm biểu ngữ đập mạnh xuống màn hình.</summary>
    private Image flashRingImage;
    /// <summary>Tham chiếu tới Coroutine hoạt ảnh đang chạy để có thể dừng và phát lại mượt mà.</summary>
    private Coroutine animCoroutine;

    /// <summary>Vị trí neo mặc định của biểu ngữ ở trung tâm phía trên sàn đấu.</summary>
    private static readonly Vector2 BaseAnchoredPos = new Vector2(0f, 145f);
    /// <summary>Kích thước chuẩn (540x540) của khung chứa biểu ngữ.</summary>
    private static readonly Vector2 BannerSize = new Vector2(540f, 540f);

    /// <summary>
    /// Tìm Canvas gốc đang hoạt động, tái sử dụng hoặc khởi tạo mới <see cref="FinishHimPopupUI"/>
    /// và phát chuỗi hiệu ứng pop-up "FINISH HIM!".
    /// </summary>
    public static void ShowOnActiveCanvas()
    {
        Canvas targetCanvas = UIBuilder.FindRootCanvas();
        if (targetCanvas == null) return;

        // Kiểm tra instance hiện tại có thuộc Canvas đích hay không; nếu chưa thì tìm hoặc tạo mới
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

        // Kích hoạt chuỗi hoạt ảnh pop-up
        activeInstance.PlayPopup();
    }

    /// <summary>
    /// Ẩn nhanh pop-up "FINISH HIM!" nếu đang hiển thị trên màn hình (ví dụ khi trận đấu kết thúc sớm).
    /// </summary>
    public static void HideIfActive()
    {
        if (activeInstance != null && activeInstance.gameObject != null && activeInstance.gameObject.activeSelf)
        {
            activeInstance.DismissQuickly();
        }
    }

    /// <summary>
    /// Giải phóng tham chiếu tĩnh <c>activeInstance</c> nếu đối tượng hiện tại bị hủy.
    /// </summary>
    private void OnDestroy()
    {
        if (activeInstance == this)
        {
            activeInstance = null;
        }
    }

    /// <summary>
    /// Dựng cấu trúc phân cấp các lớp hình ảnh của pop-up:
    /// hào quang đỏ phía sau, vòng sáng bùng nổ và ảnh biểu ngữ "FINISH HIM!" phía trước.
    /// Tất cả đều tắt <c>raycastTarget</c> và <c>blocksRaycasts</c> để không cản thao tác người chơi.
    /// </summary>
    private void BuildHierarchy()
    {
        popupRect = GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.anchoredPosition = BaseAnchoredPos;
        popupRect.sizeDelta = BannerSize;

        // Cấu hình CanvasGroup hoàn toàn xuyên thấu sự kiện chuột
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0f;

        Sprite radialGlow = ProceduralUISprites.GetSoftCircleSprite();

        // 1. Vòng hào quang đỏ huyết phía sau chữ FINISH HIM!
        GameObject glowGo = new GameObject("BloodAuraGlow", typeof(RectTransform), typeof(Image));
        glowGo.transform.SetParent(transform, false);
        RectTransform glowRt = glowGo.GetComponent<RectTransform>();
        glowRt.anchoredPosition = new Vector2(0f, 18f);
        glowRt.sizeDelta = new Vector2(680f, 340f);

        glowImage = glowGo.GetComponent<Image>();
        glowImage.sprite = radialGlow;
        glowImage.color = new Color(0.75f, 0.04f, 0.08f, 0.62f);
        glowImage.raycastTarget = false;

        // 2. Tia sáng bùng nổ lúc chữ đập xuống màn hình
        GameObject burstGo = new GameObject("ImpactBurstGlow", typeof(RectTransform), typeof(Image));
        burstGo.transform.SetParent(transform, false);
        RectTransform burstRt = burstGo.GetComponent<RectTransform>();
        burstRt.anchoredPosition = new Vector2(0f, 24f);
        burstRt.sizeDelta = new Vector2(760f, 260f);

        flashRingImage = burstGo.GetComponent<Image>();
        flashRingImage.sprite = radialGlow;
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

    /// <summary>
    /// Bật đối tượng pop-up, đưa lên lớp trên cùng của Canvas và bắt đầu phát chuỗi hoạt ảnh 4 pha.
    /// </summary>
    public void PlayPopup()
    {
        if (popupRect == null)
        {
            BuildHierarchy();
        }

        // Đảm bảo ảnh biểu ngữ đã được nạp trước khi hiển thị
        if (bannerImage != null && bannerImage.sprite == null)
        {
            bannerImage.sprite = ResolveFinishSprite();
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        // Dừng hoạt ảnh cũ nếu đang chạy để phát lại từ đầu
        if (animCoroutine != null)
        {
            StopCoroutine(animCoroutine);
        }
        animCoroutine = StartCoroutine(PopupSequenceCoroutine());
    }

    /// <summary>
    /// Hủy chuỗi hoạt ảnh hiện tại và làm mờ nhanh biểu ngữ trong 0.15 giây rồi tắt GameObject.
    /// </summary>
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

    /// <summary>
    /// Coroutine điều khiển toàn bộ chuỗi hoạt ảnh 4 pha của biểu ngữ "FINISH HIM!":
    /// Pha 1 đập mạnh phóng to + rung camera, Pha 2 nảy đàn hồi về 1.0x,
    /// Pha 3 giữ nhịp đập + rung nhẹ, Pha 4 bay lên mờ dần rồi tự ẩn.
    /// </summary>
    /// <returns>Bộ lặp <see cref="IEnumerator"/> phục vụ chạy Coroutine của Unity.</returns>
    private IEnumerator PopupSequenceCoroutine()
    {
        popupRect.anchoredPosition = BaseAnchoredPos;
        canvasGroup.alpha = 0f;

        // Kích hoạt rung màn hình để tăng cảm giác uy lực khi biểu ngữ xuất hiện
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
            // Đường cong Cubic Ease-Out cho chuyển động phóng nhanh rồi chậm dần ở đỉnh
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
            // Đường cong SmoothStep thu hồi êm về tỷ lệ 1.0x và góc xoay 0 độ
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

        // Tắt hẳn vòng sáng bùng nổ sau khi ổn định vị trí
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
            // Tạo nhịp đập scale và độ rung tần số cao giảm dần theo thời gian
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

        // Kết thúc hoàn toàn chuỗi hiệu ứng và ẩn GameObject
        canvasGroup.alpha = 0f;
        animCoroutine = null;
        gameObject.SetActive(false);
    }

    /// <summary>
    /// Coroutine giảm nhanh độ mờ (<c>canvasGroup.alpha</c>) về 0 trong 0.15 giây rồi tắt GameObject.
    /// </summary>
    /// <returns>Bộ lặp <see cref="IEnumerator"/> phục vụ chạy Coroutine của Unity.</returns>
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

    /// <summary>
    /// Tìm và nạp Sprite biểu ngữ "FINISH HIM!" theo nhiều tầng fallback (Cache -> Resources Sprite ->
    /// Resources Texture2D -> AssetDatabase trong Editor -> đọc tệp trực tiếp từ đĩa).
    /// </summary>
    /// <returns>Sprite biểu ngữ nếu tìm thấy, hoặc <c>null</c> nếu mọi nguồn đều thất bại.</returns>
    private static Sprite ResolveFinishSprite()
    {
        if (cachedFinishSprite != null) return cachedFinishSprite;

        // Tầng 1: Nạp trực tiếp dạng Sprite từ thư mục Resources
        cachedFinishSprite = Resources.Load<Sprite>("UI/Finish_Him");
        if (cachedFinishSprite != null) return cachedFinishSprite;

        // Tầng 2: Nạp dạng Texture2D từ Resources rồi chuyển đổi thành Sprite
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
        // Tầng 3 (chỉ trong Editor): Nạp qua AssetDatabase
        cachedFinishSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Finish_Him.png");
        if (cachedFinishSprite != null) return cachedFinishSprite;
#endif

        // Tầng 4: Đọc tệp trực tiếp từ ổ đĩa theo các đường dẫn dự phòng
        cachedFinishSprite = TryLoadSpriteFromDisk("Assets/Resources/UI/Finish_Him.png");
        if (cachedFinishSprite != null) return cachedFinishSprite;

        cachedFinishSprite = TryLoadSpriteFromDisk("backgr/finish.png");
        return cachedFinishSprite;
    }

    /// <summary>
    /// Đọc tệp ảnh từ ổ đĩa và chuyển thành <see cref="Sprite"/> runtime với định dạng RGBA32.
    /// </summary>
    /// <param name="path">Đường dẫn tệp ảnh trên ổ đĩa.</param>
    /// <returns>Sprite vừa tạo nếu đọc thành công, hoặc <c>null</c> nếu tệp không tồn tại hoặc lỗi.</returns>
    private static Sprite TryLoadSpriteFromDisk(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            // Đọc byte ảnh và nạp vào Texture2D tạm không lưu vào scene
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
            {
                tex.hideFlags = HideFlags.HideAndDontSave;
                Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                s.hideFlags = HideFlags.HideAndDontSave;
                return s;
            }
            Destroy(tex);
        }
        catch { }
        return null;
    }
}
