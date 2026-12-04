using static LightningGeometry;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// AnimeThunderVFX — Hệ thống dựng hiệu ứng tia sét rẹt ngang phong cách Anime (Golden Thunder / Hekireki Issen)
/// bằng Vector Mesh trực tiếp trên UI Canvas:
/// - Tia sét chính gấp khúc sắc lẹm (lõi trắng chói, thân vàng sấm sét, hào quang cam hổ phách)
/// - Các tia sét xoắn phụ & nhánh điện phân tách giật lách tách theo khung hình Anime
/// - Đường kiếm ánh kim cắt ngang (Speed Slash) + Speedlines + Tàn ảnh tốc độ tự hủy an toàn
/// </summary>
public class AnimeThunderVFX : MonoBehaviour
{
    // Tọa độ chuẩn hóa của khe mắt đỏ trên mũ giáp Hiệp Sĩ (Knight_Hero_Facing_Right.png 1024x1024)
    private const float HeroVisorNormOffsetX = 0.020f;
    private const float HeroVisorNormOffsetY = 0.275f;
    private static Sprite cachedSoftEyeGlowSprite;
    private GameObject backgroundVeilObject;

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
    /// - Khe mắt mũ giáp Hiệp Sĩ sáng rực ánh Đỏ Huyết kèm quầng sáng & tia lóe chữ thập bám theo đầu khi cúi người.
    /// - Ngay khi vừa qua đoạn giọng đọc, tia điện vàng bắt đầu rẹt quanh chân chuẩn bị phóng sét.
    /// </summary>
    public static void SpawnDarkRedEyePreludeOnCanvas(
        Transform heroVisualMover,
        Transform heroRootArea,
        float dirSign,
        float preludeDuration)
    {
        Canvas rootCanvas = FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeRedEyePreludeVFX", preludeDuration + 0.45f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();
        vfx.StartCoroutine(vfx.DarkRedEyePreludeRoutine(rootCanvas, heroVisualMover, heroRootArea, dirSign, preludeDuration));
    }

    /// <summary>
    /// Kích hoạt tia điện xẹt quanh chân và người nhân vật trong pha nghiêng mình tụ thế rút kiếm.
    /// </summary>
    public static void SpawnChargeSparksOnCanvas(Vector3 worldCenterPos, float duration = 0.22f)
    {
        Canvas rootCanvas = FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeThunderChargeVFX", duration + 0.35f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();
        Vector2 localCenter = WorldToCanvasLocal(rootCanvas, worldCenterPos);
        vfx.StartCoroutine(vfx.ChargeSparksRoutine(localCenter, duration));
    }

    /// <summary>
    /// Kích hoạt đại cảnh tia sét vàng Anime rẹt ngang xuyên qua đối thủ (kèm speedlines, tàn ảnh và nhánh điện giật).
    /// </summary>
    public static void SpawnHorizontalThunderTrailOnCanvas(
        Vector3 startWorldPos,
        Vector3 enemyWorldPos,
        Vector3 endWorldPos,
        Sprite afterimageSprite,
        Vector2 heroVisualSize)
    {
        Canvas rootCanvas = FindRootCanvas();
        if (rootCanvas == null) return;

        GameObject hostGo = CreateOverlayContainer(rootCanvas.transform, "AnimeHorizontalThunderVFX", 1.15f);
        AnimeThunderVFX vfx = hostGo.AddComponent<AnimeThunderVFX>();

        Vector2 startPt = WorldToCanvasLocal(rootCanvas, startWorldPos);
        Vector2 enemyPt = WorldToCanvasLocal(rootCanvas, enemyWorldPos);
        Vector2 endPt = WorldToCanvasLocal(rootCanvas, endWorldPos);

        vfx.StartCoroutine(vfx.HorizontalThunderDashRoutine(startPt, enemyPt, endPt, afterimageSprite, heroVisualSize));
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

    private static Vector2 WorldToCanvasLocal(Canvas canvas, Vector3 worldPos)
    {
        RectTransform canvasRt = canvas.GetComponent<RectTransform>();
        if (canvasRt == null) return Vector2.zero;

        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(null, worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPt, null, out Vector2 localPt);
            return localPt;
        }

        Camera cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, cam, out Vector2 lp);
        return lp;
    }

    private static GameObject CreateOverlayContainer(Transform canvasTransform, string name, float safetyLifetime)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(canvasTransform, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        cg.interactable = false;
        cg.blocksRaycasts = false;

        // Chốt bảo hiểm tự hủy tuyệt đối để không bao giờ bị kẹt hình trên màn hình
        Destroy(go, safetyLifetime);
        return go;
    }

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

    private static Vector3 GetHeroEyeWorldPosition(Transform heroVisualMover, float dirSign)
    {
        if (heroVisualMover == null) return Vector3.zero;

        float drawnSide = 290f;
        if (heroVisualMover is RectTransform rt && rt.rect.width > 10f && rt.rect.height > 10f)
        {
            drawnSide = Mathf.Min(rt.rect.width, rt.rect.height);
        }

        Vector3 localEye = new Vector3(
            dirSign * HeroVisorNormOffsetX * drawnSide,
            HeroVisorNormOffsetY * drawnSide,
            0f);
        return heroVisualMover.TransformPoint(localEye);
    }

    private static void EnsureSoftEyeGlowSprite()
    {
        if (cachedSoftEyeGlowSprite != null) return;
        const int res = 64;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedSoftEyeGlowSprite = Sprite.Create(tex, new Rect(0f, 0f, res, res), new Vector2(0.5f, 0.5f));
    }

    private IEnumerator DarkRedEyePreludeRoutine(
        Canvas rootCanvas,
        Transform heroVisualMover,
        Transform heroRootArea,
        float dirSign,
        float duration)
    {
        EnsureSoftEyeGlowSprite();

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
        eyeHaloImg.sprite = cachedSoftEyeGlowSprite;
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
                Vector3 eyeWorld = GetHeroEyeWorldPosition(heroVisualMover, dirSign);
                Vector2 eyeCanvasPos = WorldToCanvasLocal(rootCanvas, eyeWorld);
                float headTiltZ = heroVisualMover.localEulerAngles.z;
                if (headTiltZ > 180f) headTiltZ -= 360f;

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

                float pulse = 1f + Mathf.Sin(elapsed * 13f) * 0.07f;
                float finalScale = flareBoost * pulse;

                if (eyeHaloRt != null && eyeHaloImg != null)
                {
                    eyeHaloRt.anchoredPosition = eyeCanvasPos;
                    eyeHaloRt.localRotation = Quaternion.Euler(0f, 0f, headTiltZ * 0.5f);
                    eyeHaloRt.sizeDelta = new Vector2(165f * finalScale, 78f * Mathf.Sqrt(finalScale));
                    eyeHaloImg.color = new Color(1f, 0.05f, 0.12f, 0.62f * eyeFadeIn);
                }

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

        if (backgroundVeilObject != null)
        {
            Destroy(backgroundVeilObject);
            backgroundVeilObject = null;
        }
        Destroy(gameObject);
    }

    private static void BuildCrimsonEyeGlint(
        List<BoltPolyline> list,
        Vector2 eyeCenter,
        float dirSign,
        float headTiltDeg,
        float flareScale,
        float timeSec)
    {
        list.Clear();

        float leftSpan = 110f * flareScale;
        float rightSpan = 142f * flareScale;
        Vector2 hDir = RotateVec(Vector2.right, headTiltDeg * 0.45f);
        Vector2 vDir = new Vector2(-hDir.y, hDir.x);

        // Tia lóe ngang sắc lẹm qua khe mắt
        Vector2 hStart = eyeCenter - hDir * (dirSign >= 0f ? leftSpan : rightSpan);
        Vector2 hEnd = eyeCenter + hDir * (dirSign >= 0f ? rightSpan : leftSpan);
        list.Add(CreateEyeFlareSpike(hStart, eyeCenter, hEnd, 6.0f * Mathf.Sqrt(flareScale), 1.2f));

        // Tia lóe dọc tâm chữ thập
        float vSpan = 32f * Mathf.Sqrt(flareScale);
        list.Add(CreateEyeFlareSpike(eyeCenter - vDir * vSpan, eyeCenter, eyeCenter + vDir * vSpan, 3.8f, 1.05f));

        // Hai tia chéo nhỏ chữ X tại con ngươi
        float diagSpan = 24f * flareScale;
        Vector2 d1 = RotateVec(hDir, 32f);
        Vector2 d2 = RotateVec(hDir, -32f);
        list.Add(CreateEyeFlareSpike(eyeCenter - d1 * diagSpan, eyeCenter, eyeCenter + d1 * diagSpan, 2.4f, 0.85f));
        list.Add(CreateEyeFlareSpike(eyeCenter - d2 * diagSpan, eyeCenter, eyeCenter + d2 * diagSpan, 2.4f, 0.85f));

        // Vệt tàn quang đỏ máu uốn nhẹ bay về phía sau mũ giáp
        const int wispSteps = 8;
        Vector2[] wispPts = new Vector2[wispSteps];
        float[] wispWidths = new float[wispSteps];
        float wispLen = 86f * flareScale;
        for (int i = 0; i < wispSteps; i++)
        {
            float t = i / (float)(wispSteps - 1);
            float wave = Mathf.Sin(timeSec * 9.0f - t * 4.5f) * (10f * t);
            wispPts[i] = eyeCenter + new Vector2(-dirSign * wispLen * t, (22f * t) + wave);
            wispWidths[i] = Mathf.Lerp(4.5f, 0.2f, Mathf.Pow(t, 0.7f));
        }

        list.Add(new BoltPolyline
        {
            points = wispPts,
            halfWidths = wispWidths,
            intensity = 0.90f
        });
    }

    private static BoltPolyline CreateEyeFlareSpike(Vector2 start, Vector2 center, Vector2 end, float centerHalfWidth, float intensity)
    {
        Vector2[] pts = new Vector2[5];
        pts[0] = start;
        pts[1] = Vector2.Lerp(start, center, 0.72f);
        pts[2] = center;
        pts[3] = Vector2.Lerp(center, end, 0.28f);
        pts[4] = end;

        float[] widths = new float[5];
        widths[0] = 0.1f;
        widths[1] = centerHalfWidth * 0.42f;
        widths[2] = centerHalfWidth;
        widths[3] = centerHalfWidth * 0.42f;
        widths[4] = 0.1f;

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    private IEnumerator ChargeSparksRoutine(Vector2 heroCenter, float duration)
    {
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

        float totalDuration = 0.62f;
        float dashRevealDuration = 0.085f;
        float impactBurstTime = 0.24f;
        float elapsed = 0f;
        float nextJitterTime = 0f;
        int boltSeed = Random.Range(1000, 99999);
        bool triggeredImpactBurst = false;

        Vector2 extendedStart = startPt - new Vector2(dirSign * 65f, 0f);
        Vector2 extendedEnd = endPt + new Vector2(dirSign * 55f, 0f);

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;
            float normT = Mathf.Clamp01(elapsed / totalDuration);

            if (elapsed >= impactBurstTime && !triggeredImpactBurst)
            {
                triggeredImpactBurst = true;
                boltSeed += 777;
                nextJitterTime = 0f;
            }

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

            float reachProgress = Mathf.Clamp01(elapsed / dashRevealDuration);
            Vector2 currentTip = Vector2.Lerp(extendedStart, extendedEnd, reachProgress);

            if (elapsed < dashRevealDuration || elapsed >= nextJitterTime)
            {
                nextJitterTime = elapsed + 0.042f;
                boltSeed += 53;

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
