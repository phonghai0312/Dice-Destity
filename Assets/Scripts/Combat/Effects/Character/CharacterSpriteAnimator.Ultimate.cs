using static CharacterEffectSprites;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class CharacterSpriteAnimator
{
    // =========================================================================
    // 6B. TUYỆT KỸ TỐI THƯỢNG: NHẤT THIỂM SẤM SÉT RẸT NGANG (ULTIMATE THUNDER DASH)
    // =========================================================================

    /// <summary>
    /// Diễn hoạt Tuyệt Kỹ Tối Thượng phong cách Anime (Golden Thunder Dash):
    /// 1) Hạ thấp trọng tâm, hơi nghiêng nhẹ người về phía đối thủ & tích tụ điện vàng sấm sét.
    /// 2) Hóa tia chớp lướt xẹt ngang cực nhanh xuyên qua model đối phương sang phía bên kia,
    ///    để lại hàng loạt vệt tia sét vàng gấp khúc rẹt ngang & tàn ảnh tốc độ phía sau.
    /// 3) Dừng thế kiếm chớp nhoáng phía sau lưng địch khi sấm sét phát nổ (gọi onImpactCallback),
    ///    sau đó thu thân mượt mà về vị trí đứng ban đầu.
    /// </summary>
    public void PlayUltimateThunderDash(Transform targetTransform, Action onImpactCallback = null)
    {
        PlayUltimateThunderDash(targetTransform, 0f, onImpactCallback);
    }

    public void PlayUltimateThunderDash(Transform targetTransform, float audioClipDuration, Action onImpactCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(UltimateThunderDashRoutine(targetTransform, audioClipDuration, onImpactCallback));
    }

    private IEnumerator UltimateThunderDashRoutine(Transform target, float audioClipDuration, Action onImpact)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float dirSign = GetDirectionSignToTarget(mover, target);

        // Tính tọa độ đích phía bên kia đối phương trong không gian local của parent
        Vector3 targetLocalInParent = startLocalPos + new Vector3(dirSign * (isUIElement ? 900f : 6f), 0f, 0f);
        if (target != null)
        {
            targetLocalInParent = mover.parent != null
                ? mover.parent.InverseTransformPoint(target.position)
                : target.position;
        }

        float passThroughDist = isUIElement ? 215f : 2.2f;
        Vector3 dashEndLocalPos = new Vector3(
            targetLocalInParent.x + dirSign * passThroughDist,
            startLocalPos.y,
            startLocalPos.z);

        // Đảm bảo Hiệp Sĩ hiển thị nổi trên lớp của đối phương và màn đêm hậu cảnh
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
        bool hasVoicePrelude = audioClipDuration >= 1.2f;
        float preludeDuration = audioClipDuration >= 4.5f
            ? 5.36f
            : (hasVoicePrelude ? audioClipDuration * 0.78f : 0.22f);

        if (hasVoicePrelude)
        {
            AnimeThunderVFX.SpawnDarkRedEyePreludeOnCanvas(mover, rootArea, dirSign, preludeDuration);
        }
        else
        {
            AnimeThunderVFX.SpawnChargeSparksOnCanvas(mover.position, preludeDuration);
            AudioManager.ResolveInstance().PlayLightning();
        }

        float stepUnit = isUIElement ? 1f : 0.015f;
        Vector3 leanLocalPos = startLocalPos + new Vector3(dirSign * 26f * stepUnit, -18f * stepUnit, 0f);
        Color darkArmorSilhouette = new Color(0.56f, 0.54f, 0.65f, 1f);
        Color goldenChargeTint = new Color(1f, 0.94f, 0.58f, 1f);

        float elapsed = 0f;
        while (elapsed < preludeDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, preludeDuration));

            // Hiệp Sĩ từ từ khuỵu gối cúi rạp người về phía đối thủ khi giọng đọc vang lên
            float bowProgress = hasVoicePrelude ? Mathf.Clamp01((p - 0.14f) / 0.54f) : p;
            float smoothBow = bowProgress * bowProgress * (3f - 2f * bowProgress);

            float tremorAmt = (!hasVoicePrelude || p >= 0.82f)
                ? Mathf.Lerp(1.0f, 3.2f, hasVoicePrelude ? (p - 0.82f) / 0.18f : p)
                : (p > 0.66f ? 0.9f : 0f);
            float microTremor = Mathf.Sin(elapsed * 80f) * (tremorAmt * stepUnit);

            mover.localPosition = Vector3.Lerp(startLocalPos, leanLocalPos, smoothBow) + new Vector3(microTremor, 0f, 0f);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1f, 1.11f, smoothBow),
                originalLocalScale.y * Mathf.Lerp(1f, 0.86f, smoothBow),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * Mathf.Lerp(0f, 16.5f, smoothBow));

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

        // ── PHA 2: Ngay sau khi qua đoạn tiếng người đọc -> Thi triển tia sét Vàng Sấm Sét rẹt ngang (0.085s) ──
        Vector3 startWorldPos = mover.position;
        Vector3 endWorldPos = mover.parent != null
            ? mover.parent.TransformPoint(dashEndLocalPos)
            : dashEndLocalPos;
        Vector3 enemyWorldPos = target != null
            ? target.position
            : Vector3.Lerp(startWorldPos, endWorldPos, 0.72f);

        Sprite heroSprite = uiImage != null ? uiImage.sprite : (spriteRenderer != null ? spriteRenderer.sprite : null);
        Vector2 heroVisualSize = new Vector2(240f, 280f);
        if (mover is RectTransform moverRt && moverRt.rect.width > 10f)
        {
            heroVisualSize = moverRt.rect.size;
        }

        AnimeThunderVFX.SpawnHorizontalThunderTrailOnCanvas(
            startWorldPos,
            enemyWorldPos,
            endWorldPos,
            heroSprite,
            heroVisualSize);

        if (!hasVoicePrelude)
        {
            AudioManager.ResolveInstance().PlayThunderSlash();
        }
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.20f, 12f);
        }

        float dashDuration = 0.085f;
        elapsed = 0f;
        SetVisualColor(new Color(1f, 0.97f, 0.75f, 1f));

        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dashDuration);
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

        // ── PHA 3: Dừng thế kiếm phía bên kia đối phương & kích nổ sấm sét (0.36s) ──
        float poseHoldDuration = hasVoicePrelude ? 0.42f : 0.24f;
        float impactTriggerTime = 0.15f;
        bool impactFired = false;
        elapsed = 0f;

        while (elapsed < poseHoldDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / poseHoldDuration);

            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1.14f, 1.02f, t),
                originalLocalScale.y * Mathf.Lerp(0.90f, 0.98f, t),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * Mathf.Lerp(12f, 5f, t));
            SetVisualColor(Color.Lerp(goldenChargeTint, baseVisualColor, t * 0.75f));

            if (!impactFired && elapsed >= impactTriggerTime)
            {
                impactFired = true;
                onImpact?.Invoke();
            }

            yield return null;
        }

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

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }
}
