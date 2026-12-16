using static CharacterEffectSprites;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class CharacterSpriteAnimator
{
    // =========================================================================
    // 3. HÀNH ĐỘNG GỒNG HỒI MÁU / THANH TẨY (REGENERATE & PURIFY POWER-UP)
    // =========================================================================

    public void PlayHealPowerUp(bool isPurify = false, Action onPeakCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(HealPowerUpRoutine(isPurify, onPeakCallback));
    }

    private IEnumerator HealPowerUpRoutine(bool isPurify, Action onPeak)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        Color auraColor = isPurify
            ? new Color(0.45f, 0.95f, 1f, 0.9f)   // Xanh Lam Ánh Bạch Kim (Thanh tẩy)
            : new Color(0.25f, 0.95f, 0.52f, 0.9f); // Xanh Ngọc Lục Bảo (Hồi máu)

        Color tintColor = isPurify
            ? new Color(0.72f, 0.98f, 1f, 1f)
            : new Color(0.68f, 1f, 0.75f, 1f);

        // Pha 1: Hạ trọng tâm gồng tụ nội lực (Charge Crouch + Vibrate)
        float chargeTime = 0.18f;
        float elapsed = 0f;
        while (elapsed < chargeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / chargeTime;
            float vib = Mathf.Sin(elapsed * 70f) * 3.5f * stepMultiplier;
            mover.localPosition = startLocalPos + new Vector3(vib, -10f * t * stepMultiplier, 0f);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1f, 1.14f, t),
                originalLocalScale.y * Mathf.Lerp(1f, 0.86f, t),
                originalLocalScale.z);
            SetVisualColor(Color.Lerp(baseVisualColor, tintColor, t));
            yield return null;
        }

        // Pha 2: Bùng nổ năng lượng vươn người lên cao (Release Ascend + Aura Rings)
        StartTrackedVFX(SpawnHealOrBuffAuraVFX(mover, auraColor));
        onPeak?.Invoke();

        float riseTime = 0.24f;
        elapsed = 0f;
        Vector3 peakPos = startLocalPos + new Vector3(0f, 24f * stepMultiplier, 0f);
        while (elapsed < riseTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / riseTime);
            mover.localPosition = Vector3.Lerp(startLocalPos, peakPos, Mathf.Sin(t * Mathf.PI));
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(0.92f, 1.06f, t),
                originalLocalScale.y * Mathf.Lerp(1.16f, 1.02f, t),
                originalLocalScale.z);
            yield return null;
        }

        // Pha 3: Hạ xuống vững chãi
        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 4. HÀNH ĐỘNG DỰNG KHIÊN / THẾ THỦ (BLOCK & IRON WALL BRACE)
    // =========================================================================

    public void PlayGuardBrace(bool isIronWall = false, Action onBraceCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(GuardBraceRoutine(isIronWall, onBraceCallback));
    }

    private IEnumerator GuardBraceRoutine(bool isIronWall, Action onBrace)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        // Xác định hướng nhìn vào giữa sân đấu
        float facingSign = (mover.position.x <= 0f) ? 1f : -1f;
        if (isUIElement && mover is RectTransform rt && rt.parent != null)
        {
            RectTransform parentRt = rt.parent as RectTransform;
            if (parentRt != null)
            {
                facingSign = (parentRt.anchoredPosition.x <= 0f) ? 1f : -1f;
            }
        }

        Color shieldColor = isIronWall
            ? new Color(1f, 0.84f, 0.32f, 0.92f)   // Vàng Kim Bất Khuất (Iron Wall)
            : new Color(0.32f, 0.82f, 1f, 0.92f);  // Xanh Băng Hộ Vệ (Block)

        Color bodyTint = isIronWall
            ? new Color(1f, 0.92f, 0.65f, 1f)
            : new Color(0.68f, 0.9f, 1f, 1f);

        // Pha 1: Bước dậm chân trụ vững & giương khiên chắn phía trước
        StartTrackedVFX(SpawnShieldBarrierVFX(mover, shieldColor, facingSign, isIronWall));
        onBrace?.Invoke();

        float braceTime = 0.16f;
        float elapsed = 0f;
        Vector3 bracePos = startLocalPos + new Vector3(facingSign * 18f * stepMultiplier, -6f * stepMultiplier, 0f);
        while (elapsed < braceTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / braceTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, bracePos, t);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1f, isIronWall ? 1.18f : 1.12f, t),
                originalLocalScale.y * Mathf.Lerp(1f, 0.91f, t),
                originalLocalScale.z);
            SetVisualColor(Color.Lerp(baseVisualColor, bodyTint, t));
            yield return null;
        }

        // Giữ thế thủ vững vàng một nhịp
        yield return new WaitForSeconds(0.18f);

        // Pha 2: Trở về tư thế chiến đấu
        float returnTime = 0.16f;
        elapsed = 0f;
        while (elapsed < returnTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / returnTime;
            mover.localPosition = Vector3.Lerp(bracePos, startLocalPos, t);
            mover.localScale = Vector3.Lerp(mover.localScale, originalLocalScale, t);
            SetVisualColor(Color.Lerp(bodyTint, baseVisualColor, t));
            yield return null;
        }

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 7. HÀNH ĐỘNG GỒNG CUỒNG NỘ / TÍCH TỤ SỨC MẠNH (ENRAGE / BUFF CHARGE)
    // =========================================================================

    public void PlayEnrageCharge(Action onPeakCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(EnrageChargeRoutine(onPeakCallback));
    }

    private IEnumerator EnrageChargeRoutine(Action onPeak)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        Color furyColor = new Color(1f, 0.38f, 0.15f, 0.92f);
        StartTrackedVFX(SpawnHealOrBuffAuraVFX(mover, furyColor));

        float duration = 0.42f;
        float elapsed = 0f;
        bool triggeredPeak = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            if (!triggeredPeak && t >= 0.45f)
            {
                triggeredPeak = true;
                onPeak?.Invoke();
            }

            float shakeX = Mathf.Sin(elapsed * 85f) * 6f * stepMultiplier;
            float liftY = Mathf.Sin(t * Mathf.PI) * 16f * stepMultiplier;
            mover.localPosition = startLocalPos + new Vector3(shakeX, liftY, 0f);

            float swell = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
            mover.localScale = new Vector3(
                originalLocalScale.x * swell,
                originalLocalScale.y * swell,
                originalLocalScale.z);

            SetVisualColor(Color.Lerp(baseVisualColor, new Color(1f, 0.45f, 0.25f, 1f), Mathf.Sin(t * Mathf.PI)));
            yield return null;
        }

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 8. HÀNH ĐỘNG TRƯỢT / HỤT ĐÒN (BLANK / MISS FUMBLE)
    // =========================================================================

    public void PlayMissFumble()
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(MissFumbleRoutine());
    }

    private IEnumerator MissFumbleRoutine()
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        SetVisualColor(new Color(0.65f, 0.65f, 0.7f, 0.8f));

        float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float sway = Mathf.Sin(t * Mathf.PI * 3f) * 14f * stepMultiplier;
            mover.localPosition = startLocalPos + new Vector3(sway, -6f * stepMultiplier, 0f);
            mover.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 3f) * 8f);
            yield return null;
        }

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 9. HÀNH ĐỘNG NHẬN SÁT THƯƠNG (TAKE DAMAGE KNOCKBACK & FLASH)
    // =========================================================================

    public void PlayTakeDamage()
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(TakeDamageRoutine());
    }

    private IEnumerator TakeDamageRoutine()
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;

        float recoilDir = (mover.position.x <= 0f) ? -1f : 1f;
        if (isUIElement && mover is RectTransform rt && rt.parent != null)
        {
            RectTransform parentRt = rt.parent as RectTransform;
            if (parentRt != null)
            {
                recoilDir = (parentRt.anchoredPosition.x <= 0f) ? -1f : 1f;
            }
        }

        float stepMultiplier = isUIElement ? 65f : 1f;
        Vector3 recoilLocalPos = originalLocalPos + new Vector3(recoilDir * knockbackDistance * stepMultiplier, 6f, 0f);
        SetVisualColor(hitFlashColor);

        float elapsed = 0f;
        float dur = hitFlashDuration;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            float shakeOffset = Mathf.Sin(elapsed * 65f) * (0.12f * stepMultiplier) * (1f - t);
            mover.localPosition = Vector3.Lerp(recoilLocalPos, originalLocalPos, t) + new Vector3(shakeOffset, 0f, 0f);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(0.88f, 1f, t),
                originalLocalScale.y * Mathf.Lerp(1.12f, 1f, t),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, recoilDir * Mathf.Lerp(-12f, 0f, t));
            yield return null;
        }

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }
}
