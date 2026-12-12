using static LightningGeometry; // Nhập trực tiếp các hàm dựng hình học tia sét (BuildChargeArcsAroundPoint, BuildHorizontalAnimeThunderScene, BuildCrimsonEyeGlint, ...)
using System.Collections; // Cung cấp giao diện IEnumerator cho các Coroutine điều khiển hiệu ứng theo thời gian
using System.Collections.Generic; // Cung cấp kiểu List<T> để quản lý danh sách tàn ảnh tốc độ (afterimages)
using UnityEngine; // Cung cấp MonoBehaviour, GameObject, Transform, Canvas, Vector2, Vector3, Color, Quaternion, Mathf, Random, Time, RectTransform, RectTransformUtility, Sprite
using UnityEngine.UI; // Cung cấp component Image và CanvasGroup để dựng nền tối và tàn ảnh trên Canvas

/// <summary>
/// AnimeThunderVFX — Hệ thống dựng hiệu ứng tia sét rẹt ngang phong cách Anime (Golden Thunder / Hekireki Issen)
/// bằng Vector Mesh trực tiếp trên UI Canvas:
/// - Tia sét chính gấp khúc sắc lẹm (lõi trắng chói, thân vàng sấm sét, hào quang cam hổ phách)
/// - Các tia sét xoắn phụ &amp; nhánh điện phân tách giật lách tách theo khung hình Anime
/// - Đường kiếm ánh kim cắt ngang (Speed Slash) + Speedlines + Tàn ảnh tốc độ tự hủy an toàn
/// </summary>
public class AnimeThunderVFX : MonoBehaviour
{
    /// <summary>
    /// Độ lệch chuẩn hóa theo trục X của khe mắt đỏ trên sprite mũ giáp Hiệp Sĩ (Knight_Hero_Facing_Right.png 1024x1024).
    /// </summary>
    private const float HeroVisorNormOffsetX = 0.020f;

    /// <summary>
    /// Độ lệch chuẩn hóa theo trục Y của khe mắt đỏ trên sprite mũ giáp Hiệp Sĩ.
    /// </summary>
    private const float HeroVisorNormOffsetY = 0.275f;

    /// <summary>
    /// Tham chiếu tới tấm màn tối nền sân đấu (tách riêng ngoài container để chèn ngay phía sau PlayerArea),
    /// được lưu lại để bảo đảm dọn dẹp triệt để trong <see cref="OnDestroy"/>.
    /// </summary>
    private GameObject backgroundVeilObject;

    /// <summary>
    /// Hủy tấm màn tối nền sân đấu (nếu còn tồn tại) khi đối tượng VFX này bị hủy giữa chừng.
    /// </summary>
    private void OnDestroy()
    {
        if (backgroundVeilObject != null)
        {
            Destroy(backgroundVeilObject);
            backgroundVeilObject = null;
        }
    }

    /// <summary>
    /// Mở màn trước khi phóng tia sét (xuyên suốt đoạn có tiếng người đọc trong ultimateskill.mp3):
    /// - Nền sàn đấu tối sẫm phía sau lưng Hiệp Sĩ (tự hủy an toàn tuyệt đối).
    /// - Khe mắt mũ giáp Hiệp Sĩ sáng rực ánh Đỏ Huyết kèm quầng sáng &amp; tia lóe chữ thập bám theo đầu khi cúi người.
    /// - Ngay khi vừa qua đoạn giọng đọc, tia điện vàng bắt đầu rẹt quanh chân chuẩn bị phóng sét.
    /// </summary>
    /// <param name="heroVisualMover">Transform hình ảnh Hiệp Sĩ để bám tọa độ khe mắt và góc nghiêng đầu.</param>
    /// <param name="heroRootArea">Transform khu vực cha của Hiệp Sĩ dùng để đặt màn tối ngay phía dưới thứ tự vẽ.</param>
    /// <param name="dirSign">Hướng nhìn của Hiệp Sĩ (+1 sang phải, -1 sang trái).</param>
    /// <param name="preludeDuration">Tổng thời lượng pha mở màn (giây).</param>
    public static void SpawnDarkRedEyePreludeOnCanvas(
        Transform heroVisualMover,
        Transform heroRootArea,
        float dirSign,
        float preludeDuration)
    {
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeRedEyePreludeVFX", preludeDuration + 0.45f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();
        vfx.StartCoroutine(vfx.DarkRedEyePreludeRoutine(rootCanvas, heroVisualMover, heroRootArea, dirSign, preludeDuration));
    }

    /// <summary>
    /// Kích hoạt tia điện xẹt quanh chân và người nhân vật trong pha nghiêng mình tụ thế rút kiếm.
    /// </summary>
    /// <param name="worldCenterPos">Tọa độ thế giới tại tâm nhân vật.</param>
    /// <param name="duration">Thời lượng tụ điện (giây).</param>
    public static void SpawnChargeSparksOnCanvas(Vector3 worldCenterPos, float duration = 0.22f)
    {
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeThunderChargeVFX", duration + 0.35f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();
        Vector2 localCenter = WorldToCanvasLocal(rootCanvas, worldCenterPos);
        vfx.StartCoroutine(vfx.ChargeSparksRoutine(localCenter, duration));
    }

    /// <summary>
    /// Kích hoạt đại cảnh tia sét vàng Anime rẹt ngang xuyên qua đối thủ (kèm speedlines, tàn ảnh và nhánh điện giật).
    /// </summary>
    /// <param name="startWorldPos">Tọa độ thế giới điểm xuất phát của Hiệp Sĩ.</param>
    /// <param name="enemyWorldPos">Tọa độ thế giới trung tâm kẻ địch (nơi kích nổ chùm sét chữ X).</param>
    /// <param name="endWorldPos">Tọa độ thế giới điểm dừng sau lưng kẻ địch.</param>
    /// <param name="afterimageSprite">Sprite nhân vật dùng để vẽ các tàn ảnh tốc độ mờ dần.</param>
    /// <param name="heroVisualSize">Kích thước hiển thị của nhân vật để căn kích thước tàn ảnh khớp chuẩn.</param>
    public static void SpawnHorizontalThunderTrailOnCanvas(
        Vector3 startWorldPos,
        Vector3 enemyWorldPos,
        Vector3 endWorldPos,
        Sprite afterimageSprite,
        Vector2 heroVisualSize)
    {
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeHorizontalThunderVFX", 1.15f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();

        // Quy đổi các mốc tọa độ thế giới sang không gian cục bộ của Canvas gốc
        Vector2 startPt = WorldToCanvasLocal(rootCanvas, startWorldPos);
        Vector2 enemyPt = WorldToCanvasLocal(rootCanvas, enemyWorldPos);
        Vector2 endPt = WorldToCanvasLocal(rootCanvas, endWorldPos);

        vfx.StartCoroutine(vfx.HorizontalThunderDashRoutine(startPt, enemyPt, endPt, afterimageSprite, heroVisualSize));
    }

    /// <summary>
    /// Chuyển đổi một tọa độ trong không gian thế giới sang tọa độ cục bộ 2D trên <paramref name="canvas"/>.
    /// Hỗ trợ cả chế độ ScreenSpaceOverlay lẫn ScreenSpaceCamera / WorldSpace.
    /// </summary>
    /// <param name="canvas">Canvas đích cần quy đổi tọa độ.</param>
    /// <param name="worldPos">Tọa độ thế giới đầu vào.</param>
    /// <returns>Tọa độ cục bộ 2D trên RectTransform của Canvas.</returns>
    private static Vector2 WorldToCanvasLocal(Canvas canvas, Vector3 worldPos)
    {
        RectTransform canvasRt = canvas.GetComponent<RectTransform>();
        if (canvasRt == null) return Vector2.zero;

        // Với ScreenSpaceOverlay không cần truyền Camera
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPt, null, out Vector2 localPt);
            return localPt;
        }

        // Với các chế độ khác, ưu tiên worldCamera của Canvas rồi mới rơi về Camera.main
        Camera cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, cam, out Vector2 lp);
        return lp;
    }

    /// <summary>
    /// Tạo một container UI phủ toàn màn hình trên Canvas (không chặn thao tác chuột)
    /// kèm hẹn giờ tự hủy an toàn để chứa toàn bộ các lớp VFX con.
    /// </summary>
    /// <param name="canvasTransform">Transform của Canvas gốc.</param>
    /// <param name="name">Tên GameObject container.</param>
    /// <param name="safetyLifetime">Thời gian tối đa (giây) trước khi container tự động bị hủy.</param>
    /// <returns>GameObject container vừa khởi tạo.</returns>
    private static GameObject CreateOverlayContainer(Transform canvasTransform, string name, float safetyLifetime)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvasTransform, false);
        go.transform.SetAsLastSibling();

        // Kéo giãn container phủ kín 100% khung Canvas
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Vô hiệu hóa tương tác & raycast để không cản trở UI chiến đấu bên dưới
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        cg.interactable = false;
        cg.blocksRaycasts = false;

        // Chốt bảo hiểm tự hủy tuyệt đối để không bao giờ bị kẹt hình trên màn hình
        Destroy(go, safetyLifetime);
        return go;
    }

    /// <summary>
    /// Tạo một lớp vẽ lưới tia sét (<see cref="AnimeLightningGraphic"/>) làm con của container VFX hiện tại.
    /// </summary>
    /// <param name="name">Tên GameObject của lớp tia sét.</param>
    /// <returns>Component <see cref="AnimeLightningGraphic"/> đã được cấu hình sẵn.</returns>
    private AnimeLightningGraphic CreateLightningLayer(string name)
    {
        GameObject layerGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        layerGo.transform.SetParent(transform, false);

        RectTransform rt = layerGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1920f, 1080f);

        AnimeLightningGraphic graphic = layerGo.AddComponent<AnimeLightningGraphic>();
        graphic.raycastTarget = false;
        return graphic;
    }

    /// <summary>
    /// Tính tọa độ thế giới chính xác của khe mắt trên mũ giáp Hiệp Sĩ dựa theo kích thước vẽ thực tế
    /// và hướng nhìn hiện tại (tự động bám theo khi nhân vật cúi người hoặc nghiêng đầu).
    /// </summary>
    /// <param name="heroVisualMover">Transform hiển thị của Hiệp Sĩ.</param>
    /// <param name="dirSign">Hướng nhìn (+1 sang phải, -1 sang trái).</param>
    /// <returns>Tọa độ thế giới của khe mắt mũ giáp.</returns>
    private static Vector3 GetHeroEyeWorldPosition(Transform heroVisualMover, float dirSign)
    {
        if (heroVisualMover == null) return Vector3.zero;

        // Lấy cạnh vuông nhỏ nhất của RectTransform (vì sprite vuông giữ tỷ lệ khung hình)
        float drawnSide = 290f;
        if (heroVisualMover is RectTransform rt && rt.rect.width > 10f && rt.rect.height > 10f)
        {
            drawnSide = Mathf.Min(rt.rect.width, rt.rect.height);
        }

        // Tính điểm khe mắt trong không gian cục bộ rồi biến đổi sang không gian thế giới
        Vector3 localEye = new Vector3(
            dirSign * HeroVisorNormOffsetX * drawnSide,
            HeroVisorNormOffsetY * drawnSide,
            0f);
        return heroVisualMover.TransformPoint(localEye);
    }

    /// <summary>
    /// Coroutine diễn hoạt pha mở màn tối nền và lóe mắt đỏ huyết bám theo mũ giáp Hiệp Sĩ,
    /// đồng thời bật tia điện vàng tụ quanh chân ở 15% thời lượng cuối trước khi phóng sét.
    /// </summary>
    /// <param name="rootCanvas">Canvas gốc dùng để gắn màn tối và quy đổi tọa độ.</param>
    /// <param name="heroVisualMover">Transform hình ảnh Hiệp Sĩ để theo dõi vị trí mắt và góc nghiêng.</param>
    /// <param name="heroRootArea">Transform vùng chứa Hiệp Sĩ để chèn màn tối ngay phía sau.</param>
    /// <param name="dirSign">Hướng nhìn của Hiệp Sĩ.</param>
    /// <param name="duration">Tổng thời lượng pha mở màn (giây).</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator DarkRedEyePreludeRoutine(
        Canvas rootCanvas,
        Transform heroVisualMover,
        Transform heroRootArea,
        float dirSign,
        float duration)
    {
        // 1. Màn tối đặt ngay phía dưới PlayerArea để nền sàn đấu & kẻ địch tối sẫm đi, Hiệp Sĩ nổi bật phía trước
        backgroundVeilObject = new GameObject("UltimateDarkStageVeil", typeof(RectTransform), typeof(Image));
        backgroundVeilObject.transform.SetParent(rootCanvas.transform, false);
        if (heroRootArea != null && heroRootArea.parent == rootCanvas.transform)
        {
            backgroundVeilObject.transform.SetSiblingIndex(heroRootArea.GetSiblingIndex());
        }
        else
        {
            backgroundVeilObject.transform.SetAsFirstSibling();
        }
        Destroy(backgroundVeilObject, duration + 0.35f);

        RectTransform veilRt = backgroundVeilObject.GetComponent<RectTransform>();
        veilRt.anchorMin = Vector2.zero;
        veilRt.anchorMax = Vector2.one;
        veilRt.offsetMin = Vector2.zero;
        veilRt.offsetMax = Vector2.zero;

        Image veilImg = backgroundVeilObject.GetComponent<Image>();
        veilImg.color = new Color(0.02f, 0.01f, 0.05f, 0f);
        veilImg.raycastTarget = false;

        // 2. Quầng sáng đỏ mềm bao quanh khe mắt mũ giáp Hiệp Sĩ
        GameObject eyeHaloGo = new GameObject("HeroEyeRedHalo", typeof(RectTransform), typeof(Image));
        eyeHaloGo.transform.SetParent(transform, false);
        RectTransform eyeHaloRt = eyeHaloGo.GetComponent<RectTransform>();
        eyeHaloRt.anchorMin = new Vector2(0.5f, 0.5f);
        eyeHaloRt.anchorMax = new Vector2(0.5f, 0.5f);
        eyeHaloRt.pivot = new Vector2(0.5f, 0.5f);
        eyeHaloRt.sizeDelta = new Vector2(150f, 75f);

        Image eyeHaloImg = eyeHaloGo.GetComponent<Image>();
        eyeHaloImg.sprite = ProceduralUISprites.GetSoftCircleSprite();
        eyeHaloImg.color = new Color(1f, 0.06f, 0.14f, 0f);
        eyeHaloImg.raycastTarget = false;

        // 3. Tia điện vàng dưới chân khi vừa dứt giọng người đọc (~85% cuối của pha lấy đà)
        AnimeLightningGraphic lateChargeThunder = CreateLightningLayer("LateGoldenChargeSparks");

        // 4. Tia lóe mắt đỏ sắc lẹm (Crimson Eye Glint) bám chính xác khe mắt Hiệp Sĩ
        AnimeLightningGraphic crimsonEyeGraphic = CreateLightningLayer("CrimsonRedEyeFlare");
        crimsonEyeGraphic.CoreColor = new Color(1f, 0.94f, 0.95f, 1f);
        crimsonEyeGraphic.MidGoldColor = new Color(1f, 0.07f, 0.16f, 1f);
        crimsonEyeGraphic.OuterGlowColor = new Color(0.88f, 0.0f, 0.08f, 0.82f);

        float elapsed = 0f;
        float nextSparkTime = 0f;
        int seed = Random.Range(200, 9999);
        const float speechEndFraction = 0.85f; // ~4.55s / 5.36s: vừa dứt câu nói chuyển sang tụ điện phóng sét

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

            // Nền tối dần xuống 88% bóng đêm
            float darkAlpha = p < 0.12f
                ? Mathf.Lerp(0f, 0.86f, p / 0.12f)
                : Mathf.Lerp(0.86f, 0.90f, (p - 0.12f) / 0.88f);
            if (veilImg != null)
            {
                veilImg.color = new Color(0.02f, 0.01f, 0.05f, darkAlpha);
            }

            if (heroVisualMover != null)
            {
                // Cập nhật tọa độ khe mắt và góc nghiêng đầu (quy đổi về [-180, 180])
                Vector3 eyeWorld = GetHeroEyeWorldPosition(heroVisualMover, dirSign);
                Vector2 eyeCanvasPos = WorldToCanvasLocal(rootCanvas, eyeWorld);
                float headTiltZ = heroVisualMover.localEulerAngles.z;
                if (headTiltZ > 180f) headTiltZ -= 360f;

                // Làm rõ dần ánh mắt sau 0.18s đầu khi nền vừa kịp tối
                float eyeFadeIn = Mathf.Clamp01((elapsed - 0.18f) / 0.18f);

                // Nhịp bừng sáng mắt đỏ khớp theo giọng đọc: mở màn -> cúi người -> bùng cực đại ở "Thunderclap and Flash!"
                float flareBoost = 1.0f;
                if (p >= 0.05f && p < 0.16f)
                {
                    flareBoost = 1f + Mathf.Sin(((p - 0.05f) / 0.11f) * Mathf.PI) * 0.50f;
                }
                else if (p >= 0.30f && p < 0.46f)
                {
                    flareBoost = 1f + Mathf.Sin(((p - 0.30f) / 0.16f) * Mathf.PI) * 0.40f;
                }
                else if (p >= 0.68f && p < 0.86f)
                {
                    flareBoost = 1f + Mathf.Sin(((p - 0.68f) / 0.18f) * Mathf.PI) * 0.90f;
                }
                else if (p >= 0.86f)
                {
                    flareBoost = Mathf.Lerp(1.35f, 1.80f, (p - 0.86f) / 0.14f);
                }

                // Kết hợp xung dao động nhẹ liên tục để ánh mắt trông sống động
                float pulse = 1f + Mathf.Sin(elapsed * 13f) * 0.07f;
                float finalScale = flareBoost * pulse;

                if (eyeHaloRt != null && eyeHaloImg != null)
                {
                    eyeHaloRt.anchoredPosition = eyeCanvasPos;
                    eyeHaloRt.localRotation = Quaternion.Euler(0f, 0f, headTiltZ * 0.5f);
                    eyeHaloRt.sizeDelta = new Vector2(165f * finalScale, 78f * Mathf.Sqrt(finalScale));
                    eyeHaloImg.color = new Color(1f, 0.05f, 0.12f, 0.62f * eyeFadeIn);
                }

                // Vẽ lại lưới tia lóe mắt đỏ theo vị trí và độ phóng đại mới
                BuildCrimsonEyeGlint(
                    crimsonEyeGraphic.Polylines,
                    eyeCanvasPos,
                    dirSign,
                    headTiltZ,
                    finalScale,
                    elapsed);
                crimsonEyeGraphic.MasterAlpha = eyeFadeIn;
                crimsonEyeGraphic.SetVerticesDirty();

                // Ngay khi đi qua đoạn tiếng người đọc -> tia điện vàng rẹt quanh chân báo hiệu phóng sét
                if (p >= speechEndFraction && elapsed >= nextSparkTime)
                {
                    nextSparkTime = elapsed + 0.042f;
                    seed += 41;
                    float chargeT = Mathf.Clamp01((p - speechEndFraction) / (1f - speechEndFraction));
                    Vector2 heroCanvasCenter = WorldToCanvasLocal(rootCanvas, heroVisualMover.position);
                    BuildChargeArcsAroundPoint(lateChargeThunder.Polylines, heroCanvasCenter, chargeT, seed);
                    lateChargeThunder.MasterAlpha = Mathf.Lerp(0.40f, 1f, chargeT);
                    lateChargeThunder.SetVerticesDirty();
                }
            }

            yield return null;
        }

        // Dọn dẹp màn tối và tự hủy container sau khi hoàn tất pha mở màn
        if (backgroundVeilObject != null)
        {
            Destroy(backgroundVeilObject);
            backgroundVeilObject = null;
        }
        Destroy(gameObject);
    }

    /// <summary>
    /// Coroutine diễn hoạt màn tối nhẹ và các tia hồ quang điện vàng xẹt quanh người nhân vật
    /// trong pha tụ lực ngắn (khi không có màn dạo đầu lồng tiếng).
    /// </summary>
    /// <param name="heroCenter">Tọa độ cục bộ của nhân vật trên Canvas.</param>
    /// <param name="duration">Thời lượng tụ điện (giây).</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator ChargeSparksRoutine(Vector2 heroCenter, float duration)
    {
        // Tạo lớp phủ tối nhẹ làm nổi bật các tia điện vàng
        GameObject dimGo = new GameObject("AnimeChargeDim", typeof(RectTransform), typeof(Image));
        dimGo.transform.SetParent(transform, false);
        dimGo.transform.SetAsFirstSibling();
        RectTransform dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        Image dimImg = dimGo.GetComponent<Image>();
        dimImg.color = new Color(0.02f, 0.02f, 0.07f, 0f);
        dimImg.raycastTarget = false;

        AnimeLightningGraphic sparkGraphic = CreateLightningLayer("ChargeArcsGraphic");

        float elapsed = 0f;
        float nextSparkRebuild = 0f;
        int seed = Random.Range(100, 9999);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            dimImg.color = new Color(0.02f, 0.02f, 0.07f, Mathf.Lerp(0f, 0.36f, t));

            // Cập nhật lại hình dạng tia hồ quang mỗi 0.04s (~25 FPS) tạo cảm giác giật điện sắc nét kiểu Anime
            if (elapsed >= nextSparkRebuild)
            {
                nextSparkRebuild = elapsed + 0.04f;
                seed += 37;
                BuildChargeArcsAroundPoint(sparkGraphic.Polylines, heroCenter, t, seed);
                sparkGraphic.MasterAlpha = Mathf.Lerp(0.45f, 1f, t);
                sparkGraphic.SetVerticesDirty();
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Coroutine diễn hoạt đại cảnh tia sét rẹt ngang (kéo dài 0.62s) gồm nền tương phản tối xanh đêm,
    /// 3 tàn ảnh tốc độ vàng kim mờ dần và lưới tia sét giật liên tục có cao trào bùng nổ tại mốc 0.24s.
    /// </summary>
    /// <param name="startPt">Tọa độ điểm xuất phát trên Canvas.</param>
    /// <param name="enemyPt">Tọa độ trung tâm kẻ địch trên Canvas.</param>
    /// <param name="endPt">Tọa độ điểm dừng sau lưng kẻ địch trên Canvas.</param>
    /// <param name="afterimageSprite">Sprite nhân vật dùng làm tàn ảnh tốc độ.</param>
    /// <param name="heroSize">Kích thước hiển thị của nhân vật để áp cho tàn ảnh.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator HorizontalThunderDashRoutine(
        Vector2 startPt,
        Vector2 enemyPt,
        Vector2 endPt,
        Sprite afterimageSprite,
        Vector2 heroSize)
    {
        float dirSign = (endPt.x >= startPt.x) ? 1f : -1f;

        // 1. Nền tối xanh đêm tương phản nhẹ giúp tia sét vàng rực sáng sắc nét (không phủ màu vàng đục lên UI)
        GameObject backdropGo = new GameObject("AnimeContrastBackdrop", typeof(RectTransform), typeof(Image));
        backdropGo.transform.SetParent(transform, false);
        RectTransform bdRt = backdropGo.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;
        Image backdropImg = backdropGo.GetComponent<Image>();
        backdropImg.color = new Color(0.02f, 0.02f, 0.08f, 0.42f);
        backdropImg.raycastTarget = false;

        // 2. Tàn ảnh tốc độ cao (Golden Speed Afterimages) mờ dần nhanh chóng
        List<Image> afterimages = new List<Image>();
        if (afterimageSprite != null)
        {
            // Đặt 3 bóng mờ tại 22%, 48% và 74% quãng đường lướt
            float[] ghostFractions = { 0.22f, 0.48f, 0.74f };
            for (int i = 0; i < ghostFractions.Length; i++)
            {
                GameObject ghostGo = new GameObject($"ThunderAfterimage_{i}", typeof(RectTransform), typeof(Image));
                ghostGo.transform.SetParent(transform, false);
                RectTransform gRt = ghostGo.GetComponent<RectTransform>();
                gRt.anchorMin = new Vector2(0.5f, 0.5f);
                gRt.anchorMax = new Vector2(0.5f, 0.5f);
                gRt.pivot = new Vector2(0.5f, 0.5f);
                gRt.anchoredPosition = Vector2.Lerp(startPt, endPt, ghostFractions[i]);
                gRt.sizeDelta = heroSize.sqrMagnitude > 100f ? heroSize : new Vector2(230f, 270f);
                gRt.localScale = new Vector3(1.16f, 0.88f, 1f);
                gRt.localRotation = Quaternion.Euler(0f, 0f, -dirSign * 15f);

                Image gImg = ghostGo.GetComponent<Image>();
                gImg.sprite = afterimageSprite;
                gImg.preserveAspect = true;
                float alpha = Mathf.Lerp(0.18f, 0.42f, (float)(i + 1) / ghostFractions.Length);
                gImg.color = new Color(1f, 0.90f, 0.35f, alpha);
                gImg.raycastTarget = false;
                afterimages.Add(gImg);
            }
        }

        // 3. Lớp lưới tia sét Vàng Sấm Sét rẹt ngang (Main Bolt + Coiling Bolts + Branching Arcs + Speedlines)
        AnimeLightningGraphic lightningGraphic = CreateLightningLayer("HorizontalThunderBolts");

        // Các mốc thời gian điều phối nhịp hiệu ứng: tổng 0.62s, vút ngang 0.085s, kích nổ 0.24s
        float totalDuration = 0.62f;
        float dashRevealDuration = 0.085f;
        float impactBurstTime = 0.24f;
        float elapsed = 0f;
        float nextJitterTime = 0f;
        int boltSeed = Random.Range(1000, 99999);
        bool triggeredImpactBurst = false;

        // Kéo dư hai đầu vệt sét thêm một đoạn để đường kiếm chớp vượt ra ngoài thân nhân vật đẹp mắt hơn
        Vector2 extendedStart = startPt - new Vector2(dirSign * 65f, 0f);
        Vector2 extendedEnd = endPt + new Vector2(dirSign * 55f, 0f);

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;
            float normT = Mathf.Clamp01(elapsed / totalDuration);

            // Đổi seed mạnh và ép vẽ lại ngay tại khoảnh khắc kích nổ sấm sét
            if (elapsed >= impactBurstTime && !triggeredImpactBurst)
            {
                triggeredImpactBurst = true;
                boltSeed += 777;
                nextJitterTime = 0f;
            }

            // Giữ nền tối tương phản trong 58% thời gian đầu rồi làm trong suốt dần
            float targetDim = normT < 0.58f ? 0.40f : Mathf.Lerp(0.40f, 0f, (normT - 0.58f) / 0.42f);
            backdropImg.color = new Color(0.02f, 0.02f, 0.08f, targetDim);

            // Làm mờ dứt điểm tàn ảnh trong 0.24s đầu
            float ghostFade = Mathf.Clamp01(1f - (elapsed / 0.24f));
            for (int i = 0; i < afterimages.Count; i++)
            {
                if (afterimages[i] == null) continue;
                float baseA = Mathf.Lerp(0.18f, 0.42f, (float)(i + 1) / afterimages.Count);
                afterimages[i].color = new Color(1f, 0.90f, 0.35f, baseA * ghostFade * ghostFade);
            }

            // Đầu mũi tia sét lao từ extendedStart sang extendedEnd trong 0.085s đầu
            float reachProgress = Mathf.Clamp01(elapsed / dashRevealDuration);
            Vector2 currentTip = Vector2.Lerp(extendedStart, extendedEnd, reachProgress);

            // Vẽ lại mỗi khung hình trong lúc đang lao vút, sau đó giật mới mỗi 0.042s
            if (elapsed < dashRevealDuration || elapsed >= nextJitterTime)
            {
                nextJitterTime = elapsed + 0.042f;
                boltSeed += 53;

                // Phình bề rộng tia sét lên 1.35x lúc kích nổ, sau 70% thời lượng thì thu mảnh dần
                float widthScale = normT < 0.70f
                    ? (elapsed >= impactBurstTime && elapsed < impactBurstTime + 0.12f ? 1.35f : 1.0f)
                    : Mathf.Lerp(1.0f, 0.15f, (normT - 0.70f) / 0.30f);

                BuildHorizontalAnimeThunderScene(
                    lightningGraphic.Polylines,
                    extendedStart,
                    currentTip,
                    enemyPt,
                    reachProgress >= 0.99f,
                    elapsed >= impactBurstTime,
                    widthScale,
                    boltSeed);

                // Tạo hiệu ứng chớp nhẹ ngẫu nhiên và mờ dần ở 28% thời lượng cuối
                float flicker = (normT > 0.15f && normT < 0.78f && (boltSeed % 5 == 0)) ? 0.82f : 1.0f;
                float fadeOut = normT < 0.72f ? 1f : Mathf.Clamp01(1f - (normT - 0.72f) / 0.28f);
                lightningGraphic.MasterAlpha = fadeOut * flicker;
                lightningGraphic.SetVerticesDirty();
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    // =========================================================================
    // THUẬT TOÁN SINH HÌNH HỌC TIA SÉT ANIME GẤP KHÚC & PHÂN NHÁNH
    // =========================================================================

}
