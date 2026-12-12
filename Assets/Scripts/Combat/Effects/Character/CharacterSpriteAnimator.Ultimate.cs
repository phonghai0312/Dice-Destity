using System; // Cung cấp kiểu delegate Action cho các callback sự kiện va chạm
using System.Collections; // Cung cấp giao diện IEnumerator cho các Coroutine hoạt ảnh
using UnityEngine; // Cung cấp các kiểu Unity như Transform, Vector3, Vector2, Color, Quaternion, Mathf, Time, RectTransform, Sprite

/// <summary>
/// Phần mở rộng (partial class) của <see cref="CharacterSpriteAnimator"/> chuyên xử lý
/// hoạt ảnh Tuyệt Kỹ Tối Thượng "Nhất Thiểm Sấm Sét Rẹt Ngang" (Ultimate Thunder Dash).
/// </summary>
public partial class CharacterSpriteAnimator
{
    // =========================================================================
    // TUYỆT KỸ TỐI THƯỢNG: NHẤT THIỂM SẤM SÉT RẸT NGANG (ULTIMATE THUNDER DASH)
    // =========================================================================

    /// <summary>
    /// Diễn hoạt Tuyệt Kỹ Tối Thượng phong cách Anime (Golden Thunder Dash) với thời lượng âm thanh mặc định (0s):
    /// 1) Hạ thấp trọng tâm, hơi nghiêng nhẹ người về phía đối thủ &amp; tích tụ điện vàng sấm sét.
    /// 2) Hóa tia chớp lướt xẹt ngang cực nhanh xuyên qua model đối phương sang phía bên kia,
    ///    để lại hàng loạt vệt tia sét vàng gấp khúc rẹt ngang &amp; tàn ảnh tốc độ phía sau.
    /// 3) Dừng thế kiếm chớp nhoáng phía sau lưng địch khi sấm sét phát nổ (gọi onImpactCallback),
    ///    sau đó thu thân mượt mà về vị trí đứng ban đầu.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu (kẻ địch) để xác định hướng và điểm xuyên qua.</param>
    /// <param name="onImpactCallback">Hàm gọi lại được kích hoạt đúng khoảnh khắc sấm sét phát nổ gây sát thương.</param>
    public void PlayUltimateThunderDash(Transform targetTransform, Action onImpactCallback = null)
    {
        PlayUltimateThunderDash(targetTransform, 0f, onImpactCallback);
    }

    /// <summary>
    /// Diễn hoạt Tuyệt Kỹ Tối Thượng (Golden Thunder Dash) có đồng bộ theo độ dài đoạn âm thanh lồng tiếng/hiệu ứng.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu để tính hướng lao và tọa độ xuyên qua.</param>
    /// <param name="audioClipDuration">Độ dài file âm thanh đi kèm (giây); nếu &gt;= 1.2s sẽ kích hoạt màn dạo đầu mắt đỏ tối nền.</param>
    /// <param name="onImpactCallback">Hàm gọi lại kích hoạt khi đòn sét phát nổ phía sau mục tiêu.</param>
    public void PlayUltimateThunderDash(Transform targetTransform, float audioClipDuration, Action onImpactCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(UltimateThunderDashRoutine(targetTransform, audioClipDuration, onImpactCallback));
    }

    /// <summary>
    /// Coroutine thực thi 4 pha liên hoàn của Tuyệt Kỹ Tối Thượng:
    /// Pha 1 (Tụ lực / Dạo đầu mắt đỏ) -> Pha 2 (Lướt tia sét xuyên mục tiêu) -> Pha 3 (Giữ thế kiếm &amp; kích nổ) -> Pha 4 (Thu thân về vị trí cũ).
    /// </summary>
    /// <param name="target">Transform của mục tiêu bị tấn công.</param>
    /// <param name="audioClipDuration">Độ dài clip âm thanh để căn chỉnh thời lượng pha tụ lực.</param>
    /// <param name="onImpact">Callback gọi khi kích nổ sát thương.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator UltimateThunderDashRoutine(Transform target, float audioClipDuration, Action onImpact)
    {
        isExecutingAction = true;
        // Transform thực tế dùng để di chuyển/biến dạng (ưu tiên hình ảnh trực quan đã cache)
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        // Dấu hướng từ nhân vật tới mục tiêu (+1 sang phải, -1 sang trái)
        float dirSign = GetDirectionSignToTarget(mover, target);

        // Chuyển tọa độ mục tiêu sang không gian cục bộ của cha mover để tính điểm dừng sau lưng địch
        Vector3 targetLocalInParent = startLocalPos + new Vector3(dirSign * (isUIElement ? 900f : 6f), 0f, 0f);
        if (target != null)
        {
            targetLocalInParent = mover.parent != null
                ? mover.parent.InverseTransformPoint(target.position)
                : target.position;
        }

        // Khoảng cách lướt vượt qua phía sau lưng mục tiêu
        float passThroughDist = isUIElement ? 215f : 2.2f;
        Vector3 dashEndLocalPos = new Vector3(
            targetLocalInParent.x + dirSign * passThroughDist,
            startLocalPos.y,
            startLocalPos.z);

        // Đưa khu vực UI của nhân vật lên trên khu vực kẻ địch để khi lướt ngang không bị che khuất
        Transform rootArea = mover.parent != null ? mover.parent : mover;
        Transform targetArea = (target != null && target.parent != null) ? target.parent : target;
        if (isUIElement && rootArea != null && targetArea != null && rootArea.parent == targetArea.parent)
        {
            if (rootArea.GetSiblingIndex() < targetArea.GetSiblingIndex())
            {
                rootArea.SetSiblingIndex(targetArea.GetSiblingIndex() + 1);
            }
        }

        // ── PHA 1: Nền tối đi, Hiệp Sĩ cúi người & Mắt sáng lên suốt đoạn có tiếng người đọc ──
        // Xác định có màn dạo đầu lồng tiếng hay không dựa trên độ dài clip âm thanh
        bool hasVoicePrelude = audioClipDuration >= 1.2f;
        // Thời lượng pha chuẩn bị: khớp nhịp 5.36s cho clip dài (>=4.5s), hoặc 78% clip, hoặc 0.22s nếu không có lời thoại
        float preludeDuration = audioClipDuration >= 4.5f
            ? 5.36f
            : (hasVoicePrelude ? audioClipDuration * 0.78f : 0.22f);

        if (hasVoicePrelude)
        {
            // Bật màn tối + ánh mắt đỏ huyết bám theo mũ giáp
            AnimeThunderVFX.SpawnDarkRedEyePreludeOnCanvas(mover, rootArea, dirSign, preludeDuration);
        }
        else
        {
            // Bật tia điện vàng tụ quanh chân kèm âm thanh sấm sét ngắn
            AnimeThunderVFX.SpawnChargeSparksOnCanvas(mover.position, preludeDuration);
            AudioManager.ResolveInstance().PlayLightning();
        }

        // Hệ số quy đổi đơn vị dịch chuyển giữa UI (pixel) và World Space
        float stepUnit = isUIElement ? 1f : 0.015f;
        // Vị trí cúi thấp người, hơi chồm về phía trước để lấy đà rút kiếm
        Vector3 leanLocalPos = startLocalPos + new Vector3(dirSign * 26f * stepUnit, -18f * stepUnit, 0f);
        // Màu bóng giáp tối khi nền sập tối và màu ánh kim rực sáng khi sắp phóng sét
        Color darkArmorSilhouette = new Color(0.56f, 0.54f, 0.65f, 1f);
        Color goldenChargeTint = new Color(1f, 0.94f, 0.58f, 1f);

        float elapsed = 0f;
        while (elapsed < preludeDuration)
        {
            elapsed += Time.deltaTime;
            // Tiến độ chuẩn hóa [0..1] của toàn bộ pha 1
            float p = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, preludeDuration));

            // Tiến độ động tác cúi người (làm mượt theo đường cong Hermite smoothstep)
            float bowProgress = hasVoicePrelude ? Mathf.Clamp01((p - 0.14f) / 0.54f) : p;
            float smoothBow = bowProgress * bowProgress * (3f - 2f * bowProgress);

            // Rung nhẹ toàn thân khi điện năng dồn nén cao độ ở cuối pha tụ lực
            float tremorAmt = (!hasVoicePrelude || p >= 0.82f)
                ? Mathf.Lerp(1.0f, 3.2f, hasVoicePrelude ? (p - 0.82f) / 0.18f : p)
                : (p > 0.66f ? 0.9f : 0f);
            float microTremor = Mathf.Sin(elapsed * 80f) * (tremorAmt * stepUnit);

            // Cập nhật vị trí, độ nén thân (squash) và góc nghiêng về phía mục tiêu
            mover.localPosition = Vector3.Lerp(startLocalPos, leanLocalPos, smoothBow) + new Vector3(microTremor, 0f, 0f);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1f, 1.11f, smoothBow),
                originalLocalScale.y * Mathf.Lerp(1f, 0.86f, smoothBow),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * Mathf.Lerp(0f, 16.5f, smoothBow));

            // Chuyển sắc màu giáp: tối dần theo nền -> giữ bóng tối -> bừng sáng vàng kim trước lúc phóng
            if (hasVoicePrelude)
            {
                if (p < 0.14f)
                    SetVisualColor(Color.Lerp(baseVisualColor, darkArmorSilhouette, p / 0.14f));
                else if (p < 0.85f)
                    SetVisualColor(darkArmorSilhouette);
                else
                    SetVisualColor(Color.Lerp(darkArmorSilhouette, goldenChargeTint, (p - 0.85f) / 0.15f));
            }
            else
            {
                SetVisualColor(Color.Lerp(baseVisualColor, goldenChargeTint, smoothBow));
            }

            yield return null;
        }

        // ── PHA 2: Thi triển tia sét Vàng Sấm Sét rẹt ngang (0.085s) ──
        // Quy đổi các mốc đầu, vị trí kẻ địch và điểm cuối sang tọa độ thế giới để truyền cho VFX Canvas
        Vector3 startWorldPos = mover.position;
        Vector3 endWorldPos = mover.parent != null
            ? mover.parent.TransformPoint(dashEndLocalPos)
            : dashEndLocalPos;
        Vector3 enemyWorldPos = target != null
            ? target.position
            : Vector3.Lerp(startWorldPos, endWorldPos, 0.72f);

        // Lấy Sprite và kích thước hiện tại của nhân vật để tạo tàn ảnh tốc độ (afterimages)
        Sprite heroSprite = uiImage != null ? uiImage.sprite : (spriteRenderer != null ? spriteRenderer.sprite : null);
        Vector2 heroVisualSize = new Vector2(240f, 280f);
        if (mover is RectTransform moverRt && moverRt.rect.width > 10f)
        {
            heroVisualSize = moverRt.rect.size;
        }

        // Gọi hệ thống VFX dựng đại cảnh tia sét rẹt ngang + speedlines + tàn ảnh
        AnimeThunderVFX.SpawnHorizontalThunderTrailOnCanvas(
            startWorldPos,
            enemyWorldPos,
            endWorldPos,
            heroSprite,
            heroVisualSize);

        // Phát âm thanh chém sấm sét riêng nếu không dùng bản âm thanh có sẵn tiếng lồng
        if (!hasVoicePrelude)
        {
            AudioManager.ResolveInstance().PlayThunderSlash();
        }
        // Rung màn hình mạnh tại khoảnh khắc lướt sét
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.20f, 12f);
        }

        // Thực hiện lướt cực nhanh (0.085s) từ vị trí cúi người sang phía sau lưng mục tiêu
        float dashDuration = 0.085f;
        elapsed = 0f;
        SetVisualColor(new Color(1f, 0.97f, 0.75f, 1f));

        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);
            // Đường cong ease-out bậc 3 cho cảm giác bứt tốc cực nhanh rồi hãm đột ngột
            float blitzT = 1f - Mathf.Pow(1f - t, 3f);

            mover.localPosition = Vector3.Lerp(leanLocalPos, dashEndLocalPos, blitzT);
            mover.localScale = new Vector3(
                originalLocalScale.x * 1.24f,
                originalLocalScale.y * 0.85f,
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * 18f);
            yield return null;
        }

        mover.localPosition = dashEndLocalPos;

        // ── PHA 3: Dừng thế kiếm phía bên kia đối phương & kích nổ sấm sét ──
        float poseHoldDuration = hasVoicePrelude ? 0.42f : 0.24f;
        // Thời điểm kích nổ gây sát thương (trễ 0.15s kiểu Anime sau khi đã lướt qua)
        float impactTriggerTime = 0.15f;
        bool impactFired = false;
        elapsed = 0f;

        while (elapsed < poseHoldDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / poseHoldDuration);

            // Từ từ giãn lại tỷ lệ và góc nghiêng trong lúc giữ dáng đứng sau lưng địch
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1.14f, 1.02f, t),
                originalLocalScale.y * Mathf.Lerp(0.90f, 0.98f, t),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * Mathf.Lerp(12f, 5f, t));
            SetVisualColor(Color.Lerp(goldenChargeTint, baseVisualColor, t * 0.75f));

            // Kích hoạt callback gây sát thương đúng một lần khi chạm mốc thời gian nổ sét
            if (!impactFired && elapsed >= impactTriggerTime)
            {
                impactFired = true;
                onImpact?.Invoke();
            }

            yield return null;
        }

        // Bảo đảm callback va chạm luôn được gọi kể cả khi poseHoldDuration ngắn bất thường
        if (!impactFired)
        {
            onImpact?.Invoke();
        }

        // ── PHA 4: Thu thân chớp nhoáng trở về vị trí đứng ban đầu (0.18s) ──
        float returnDuration = 0.18f;
        elapsed = 0f;
        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / returnDuration);
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            mover.localPosition = Vector3.Lerp(dashEndLocalPos, startLocalPos, easeT);
            mover.localScale = Vector3.Lerp(mover.localScale, originalLocalScale, t);
            mover.localRotation = Quaternion.Lerp(mover.localRotation, originalLocalRot, t);
            yield return null;
        }

        // Khôi phục hoàn toàn màu sắc, vị trí, tỷ lệ và góc xoay về trạng thái ban đầu
        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }
}
