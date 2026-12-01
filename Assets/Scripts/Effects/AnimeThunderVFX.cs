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
    private class BoltPolyline
    {
        public Vector2[] points;
        public float[] halfWidths;
        public float intensity = 1f;
    }

    /// <summary>
    /// Custom UI Graphic vẽ trực tiếp lưới đa giác tia sét sắc nét ở mọi độ phân giải,
    /// tự nội suy dải màu mềm từ lõi trắng -> vàng kim -> quầng sáng hổ phách.
    /// </summary>
    private class AnimeLightningGraphic : MaskableGraphic
    {
        public readonly List<BoltPolyline> Polylines = new List<BoltPolyline>();
        public float MasterAlpha = 1f;

        public Color CoreColor = new Color(1f, 0.99f, 0.90f, 1f);
        public Color MidGoldColor = new Color(1f, 0.84f, 0.08f, 1f);
        public Color OuterGlowColor = new Color(1f, 0.52f, 0.02f, 0.68f);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (MasterAlpha <= 0.005f || Polylines.Count == 0) return;

            // Lớp 1: Quầng hào quang vàng cam lan rộng (mép ngoài alpha = 0)
            for (int i = 0; i < Polylines.Count; i++)
            {
                BoltPolyline poly = Polylines[i];
                if (poly == null || poly.points == null || poly.points.Length < 2) continue;
                Color centerGlow = OuterGlowColor;
                centerGlow.a *= MasterAlpha * poly.intensity;
                Color edgeZero = new Color(OuterGlowColor.r, OuterGlowColor.g, OuterGlowColor.b, 0f);
                AddFeatheredRibbon(vh, poly.points, poly.halfWidths, 3.2f, centerGlow, edgeZero);
            }

            // Lớp 2: Thân tia sét Vàng Sấm Sét sắc cạnh
            for (int i = 0; i < Polylines.Count; i++)
            {
                BoltPolyline poly = Polylines[i];
                if (poly == null || poly.points == null || poly.points.Length < 2) continue;
                Color bodyCol = MidGoldColor;
                bodyCol.a *= MasterAlpha * Mathf.Clamp01(poly.intensity * 1.1f);
                Color bodyEdge = new Color(MidGoldColor.r, MidGoldColor.g, MidGoldColor.b, 0f);
                AddSolidCoreWithSoftEdge(vh, poly.points, poly.halfWidths, 1.0f, 1.38f, bodyCol, bodyEdge);
            }

            // Lớp 3: Lõi trắng ngà chói lòa ở tâm tia sét
            for (int i = 0; i < Polylines.Count; i++)
            {
                BoltPolyline poly = Polylines[i];
                if (poly == null || poly.points == null || poly.points.Length < 2) continue;
                Color coreCol = CoreColor;
                coreCol.a *= MasterAlpha * Mathf.Clamp01(poly.intensity * 1.15f);
                Color coreEdge = new Color(MidGoldColor.r, MidGoldColor.g, MidGoldColor.b, 0f);
                AddSolidCoreWithSoftEdge(vh, poly.points, poly.halfWidths, 0.42f, 0.70f, coreCol, coreEdge);
            }
        }

        private static void ComputeMiterNormals(Vector2[] pts, Vector2[] outNormals, float[] outScales)
        {
            int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 nPrev = Vector2.zero;
                Vector2 nNext = Vector2.zero;

                if (i > 0)
                {
                    Vector2 d = pts[i] - pts[i - 1];
                    if (d.sqrMagnitude > 0.0001f)
                    {
                        d.Normalize();
                        nPrev = new Vector2(-d.y, d.x);
                    }
                }

                if (i < n - 1)
                {
                    Vector2 d = pts[i + 1] - pts[i];
                    if (d.sqrMagnitude > 0.0001f)
                    {
                        d.Normalize();
                        nNext = new Vector2(-d.y, d.x);
                    }
                }

                if (i == 0)
                {
                    outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                    outScales[i] = 1f;
                }
                else if (i == n - 1)
                {
                    outNormals[i] = nPrev.sqrMagnitude > 0.001f ? nPrev : Vector2.up;
                    outScales[i] = 1f;
                }
                else
                {
                    Vector2 sum = nPrev + nNext;
                    if (sum.sqrMagnitude < 0.001f)
                    {
                        outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                        outScales[i] = 1f;
                    }
                    else
                    {
                        sum.Normalize();
                        outNormals[i] = sum;
                        float dot = Mathf.Max(0.38f, Vector2.Dot(sum, nNext));
                        outScales[i] = Mathf.Clamp(1f / dot, 1f, 1.85f);
                    }
                }
            }
        }

        private static void AddFeatheredRibbon(
            VertexHelper vh,
            Vector2[] pts,
            float[] halfWidths,
            float widthScale,
            Color centerColor,
            Color outerColor)
        {
            int n = pts.Length;
            Vector2[] normals = new Vector2[n];
            float[] scales = new float[n];
            ComputeMiterNormals(pts, normals, scales);

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float hw = halfWidths[i] * widthScale * scales[i];
                Vector2 offset = normals[i] * hw;

                vh.AddVert(pts[i] - offset, outerColor, Vector2.zero);
                vh.AddVert(pts[i], centerColor, Vector2.zero);
                vh.AddVert(pts[i] + offset, outerColor, Vector2.zero);
            }

            for (int i = 0; i < n - 1; i++)
            {
                int r0 = baseIdx + i * 3;
                int r1 = baseIdx + (i + 1) * 3;

                vh.AddTriangle(r0, r0 + 1, r1 + 1);
                vh.AddTriangle(r0, r1 + 1, r1);

                vh.AddTriangle(r0 + 1, r0 + 2, r1 + 2);
                vh.AddTriangle(r0 + 1, r1 + 2, r1 + 1);
            }
        }

        private static void AddSolidCoreWithSoftEdge(
            VertexHelper vh,
            Vector2[] pts,
            float[] halfWidths,
            float innerScale,
            float outerScale,
            Color innerColor,
            Color outerColor)
        {
            int n = pts.Length;
            Vector2[] normals = new Vector2[n];
            float[] scales = new float[n];
            ComputeMiterNormals(pts, normals, scales);

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                float s = scales[i];
                Vector2 nrm = normals[i];
                float hwInner = halfWidths[i] * innerScale * s;
                float hwOuter = halfWidths[i] * outerScale * s;

                vh.AddVert(pts[i] - nrm * hwOuter, outerColor, Vector2.zero);
                vh.AddVert(pts[i] - nrm * hwInner, innerColor, Vector2.zero);
                vh.AddVert(pts[i] + nrm * hwInner, innerColor, Vector2.zero);
                vh.AddVert(pts[i] + nrm * hwOuter, outerColor, Vector2.zero);
            }

            for (int i = 0; i < n - 1; i++)
            {
                int r0 = baseIdx + i * 4;
                int r1 = baseIdx + (i + 1) * 4;

                vh.AddTriangle(r0, r0 + 1, r1 + 1);
                vh.AddTriangle(r0, r1 + 1, r1);

                vh.AddTriangle(r0 + 1, r0 + 2, r1 + 2);
                vh.AddTriangle(r0 + 1, r1 + 2, r1 + 1);

                vh.AddTriangle(r0 + 2, r0 + 3, r1 + 3);
                vh.AddTriangle(r0 + 2, r1 + 3, r1 + 2);
            }
        }
    }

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

    private static void BuildChargeArcsAroundPoint(List<BoltPolyline> list, Vector2 center, float chargeProgress, int seed)
    {
        list.Clear();
        System.Random rng = new System.Random(seed);

        int arcCount = 5 + Mathf.RoundToInt(chargeProgress * 4f);
        for (int a = 0; a < arcCount; a++)
        {
            float startAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float radiusStart = Mathf.Lerp(25f, 95f, (float)rng.NextDouble());
            Vector2 p0 = center + new Vector2(Mathf.Cos(startAngle) * radiusStart, Mathf.Sin(startAngle) * radiusStart * 0.85f - 30f);

            float arcLen = Mathf.Lerp(75f, 155f, (float)rng.NextDouble());
            float dirAngle = startAngle + Mathf.Lerp(-1.1f, 1.1f, (float)rng.NextDouble());
            Vector2 pEnd = p0 + new Vector2(Mathf.Cos(dirAngle) * arcLen, Mathf.Sin(dirAngle) * arcLen);

            list.Add(GenerateJaggedBolt(p0, pEnd, 6, 18f, 4.2f, 0.95f, rng));
        }

        Vector2 groundL = center + new Vector2(-135f, -135f);
        Vector2 groundR = center + new Vector2(115f, -135f);
        list.Add(GenerateJaggedBolt(groundL, groundR, 8, 14f, 5.0f, 1.0f, rng));
    }

    private static void BuildHorizontalAnimeThunderScene(
        List<BoltPolyline> list,
        Vector2 startPt,
        Vector2 currentTip,
        Vector2 enemyPt,
        bool fullSpanReached,
        bool impactExploded,
        float widthMultiplier,
        int seed)
    {
        list.Clear();
        System.Random rng = new System.Random(seed);

        float spanLen = Vector2.Distance(startPt, currentTip);
        if (spanLen < 20f) return;

        // 1. Đường kiếm chớp ánh kim thẳng tắp cắt xuyên qua trung tâm
        list.Add(CreateStraightSwordCutBeam(startPt, currentTip, 5.6f * widthMultiplier, 1.15f));

        // 2. Tia sét rồng chính (Main Heavy Golden Thunder Bolt) rẹt ngang từ đầu tới cuối
        BoltPolyline mainBolt = GenerateAnimeMainHorizontalBolt(startPt, currentTip, 18, 42f, 11.8f * widthMultiplier, rng);
        list.Add(mainBolt);

        // 3. Hai tia sét phụ xoắn quấn quanh đường lướt
        Vector2 coilOffsetUp = new Vector2(0f, 28f);
        Vector2 coilOffsetDown = new Vector2(0f, -26f);
        list.Add(GenerateAnimeMainHorizontalBolt(startPt + coilOffsetUp * 0.3f, currentTip - coilOffsetUp * 0.2f, 15, 52f, 5.8f * widthMultiplier, rng, 0.88f));
        list.Add(GenerateAnimeMainHorizontalBolt(startPt + coilOffsetDown * 0.3f, currentTip - coilOffsetDown * 0.2f, 14, 48f, 5.2f * widthMultiplier, rng, 0.84f));

        // 4. Các nhánh sét con phân tách sắc nhọn phóng ra từ các đốt gấp khúc của tia chính
        if (mainBolt.points != null && mainBolt.points.Length > 4)
        {
            Vector2 mainDir = (currentTip - startPt).normalized;
            for (int i = 2; i < mainBolt.points.Length - 2; i += 2)
            {
                if (rng.NextDouble() > 0.72) continue;

                Vector2 branchOrigin = mainBolt.points[i];
                float side = (rng.Next(0, 2) == 0) ? 1f : -1f;
                float angleDeg = side * Mathf.Lerp(22f, 54f, (float)rng.NextDouble());
                Vector2 branchDir = RotateVec(mainDir, angleDeg);
                float branchLen = Mathf.Lerp(95f, 225f, (float)rng.NextDouble());
                Vector2 branchEnd = branchOrigin + branchDir * branchLen;

                BoltPolyline branch = GenerateJaggedBolt(branchOrigin, branchEnd, 6, 18f, 4.6f * widthMultiplier, 0.85f, rng, taperFromThickToZero: true);
                list.Add(branch);

                if (branch.points.Length > 3 && rng.NextDouble() < 0.55)
                {
                    Vector2 twigOrigin = branch.points[2];
                    Vector2 twigDir = RotateVec(branchDir, -side * Mathf.Lerp(24f, 42f, (float)rng.NextDouble()));
                    Vector2 twigEnd = twigOrigin + twigDir * Mathf.Lerp(45f, 95f, (float)rng.NextDouble());
                    list.Add(GenerateJaggedBolt(twigOrigin, twigEnd, 4, 10f, 2.6f * widthMultiplier, 0.75f, rng, taperFromThickToZero: true));
                }
            }
        }

        // 5. Các đường Speedlines lướt gió vàng kim song song
        const int speedLineCount = 7;
        for (int s = 0; s < speedLineCount; s++)
        {
            float yOff = Mathf.Lerp(-125f, 125f, (float)rng.NextDouble());
            if (Mathf.Abs(yOff) < 22f) yOff += (yOff >= 0f ? 28f : -28f);

            float t0 = Mathf.Lerp(0.0f, 0.55f, (float)rng.NextDouble());
            float lenFrac = Mathf.Lerp(0.18f, 0.42f, (float)rng.NextDouble());
            float t1 = Mathf.Min(1f, t0 + lenFrac);

            Vector2 slStart = Vector2.Lerp(startPt, currentTip, t0) + new Vector2(0f, yOff);
            Vector2 slEnd = Vector2.Lerp(startPt, currentTip, t1) + new Vector2(0f, yOff);
            list.Add(CreateStraightSwordCutBeam(slStart, slEnd, 2.2f * widthMultiplier, 0.65f));
        }

        // 6. Chùm sấm sét chữ X nổ tung ngay trên thân Quái Vật khi cắt ngang qua
        if (fullSpanReached)
        {
            float burstScale = impactExploded ? 1.38f : 0.95f;
            int burstSpokes = impactExploded ? 6 : 4;
            for (int b = 0; b < burstSpokes; b++)
            {
                float angle = (b * (360f / burstSpokes)) + Mathf.Lerp(-18f, 18f, (float)rng.NextDouble());
                float rad = angle * Mathf.Deg2Rad;
                float len = Mathf.Lerp(115f, 210f, (float)rng.NextDouble()) * burstScale;
                Vector2 spokeEnd = enemyPt + new Vector2(Mathf.Cos(rad) * len, Mathf.Sin(rad) * len * 0.85f);
                list.Add(GenerateJaggedBolt(enemyPt, spokeEnd, 6, 22f, 5.8f * widthMultiplier * burstScale, 1.0f, rng, taperFromThickToZero: true));
            }
        }
    }

    private static BoltPolyline CreateStraightSwordCutBeam(Vector2 a, Vector2 b, float peakHalfWidth, float intensity)
    {
        const int steps = 5;
        Vector2[] pts = new Vector2[steps];
        float[] widths = new float[steps];
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)(steps - 1);
            pts[i] = Vector2.Lerp(a, b, t);
            float profile = Mathf.Sin(t * Mathf.PI);
            widths[i] = peakHalfWidth * Mathf.Pow(profile, 0.65f);
        }

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    private static BoltPolyline GenerateAnimeMainHorizontalBolt(
        Vector2 a,
        Vector2 b,
        int segments,
        float maxAmplitude,
        float baseHalfWidth,
        System.Random rng,
        float intensity = 1f)
    {
        Vector2 diff = b - a;
        Vector2 dir = diff.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        Vector2[] pts = new Vector2[segments + 1];
        float[] widths = new float[segments + 1];
        pts[0] = a;
        pts[segments] = b;
        widths[0] = 0.6f;
        widths[segments] = 0.6f;

        float prevOffset = 0f;
        for (int i = 1; i < segments; i++)
        {
            float t = i / (float)segments;
            float envelope = Mathf.Sin(t * Mathf.PI);

            bool sharpSnap = (i % 3 == 0);
            float rawRand = (float)(rng.NextDouble() * 2.0 - 1.0);
            float offset = sharpSnap
                ? -Mathf.Sign(prevOffset == 0f ? rawRand : prevOffset) * Mathf.Lerp(0.55f, 1.0f, (float)rng.NextDouble()) * maxAmplitude * envelope
                : rawRand * maxAmplitude * 0.62f * envelope;

            prevOffset = offset;
            float forwardJitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 12f;
            pts[i] = Vector2.Lerp(a, b, t) + normal * offset + dir * forwardJitter;

            float kinkBoost = sharpSnap ? 1.38f : Mathf.Lerp(0.75f, 1.12f, (float)rng.NextDouble());
            widths[i] = baseHalfWidth * Mathf.Pow(envelope, 0.35f) * kinkBoost;
        }

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    private static BoltPolyline GenerateJaggedBolt(
        Vector2 a,
        Vector2 b,
        int segments,
        float maxJitter,
        float baseHalfWidth,
        float intensity,
        System.Random rng,
        bool taperFromThickToZero = false)
    {
        Vector2 diff = b - a;
        Vector2 dir = diff.sqrMagnitude > 0.001f ? diff.normalized : Vector2.right;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        Vector2[] pts = new Vector2[segments + 1];
        float[] widths = new float[segments + 1];

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            if (i == 0 || i == segments)
            {
                pts[i] = i == 0 ? a : b;
            }
            else
            {
                float env = taperFromThickToZero ? (1f - t * 0.65f) : Mathf.Sin(t * Mathf.PI);
                float off = (float)(rng.NextDouble() * 2.0 - 1.0) * maxJitter * env;
                pts[i] = Vector2.Lerp(a, b, t) + normal * off;
            }

            if (taperFromThickToZero)
            {
                widths[i] = baseHalfWidth * Mathf.Pow(1f - t, 0.75f);
            }
            else
            {
                widths[i] = baseHalfWidth * Mathf.Sin(t * Mathf.PI);
            }
        }

        widths[segments] = 0.2f;
        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    private static Vector2 RotateVec(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad);
        float s = Mathf.Sin(rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
