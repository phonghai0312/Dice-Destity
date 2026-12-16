using static CharacterEffectSprites;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class CharacterSpriteAnimator
{
    // =========================================================================
    // 1. HÀNH ĐỘNG CHÉM / TRỌNG KÍCH (STRIKE & HEAVY SLASH)
    // =========================================================================

    public void PlaySlashAttack(Transform targetTransform, Action onHitCallback = null)
    {
        PlaySlashAttack(targetTransform, false, onHitCallback);
    }

    public void PlaySlashAttack(Transform targetTransform, bool isHeavySlash, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(SlashAttackRoutine(targetTransform, isHeavySlash, onHitCallback));
    }

    private IEnumerator SlashAttackRoutine(Transform target, bool isHeavy, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;

        float dirSign = GetDirectionSignToTarget(mover, target);
        float stepMultiplier = isUIElement ? 85f : 1.2f;
        float distanceBoost = isHeavy ? 1.45f : 1.0f;

        Vector3 windupLocalPos = startLocalPos - new Vector3(dirSign * 0.45f * stepMultiplier * distanceBoost, -8f, 0f);
        Vector3 lungeLocalPos = startLocalPos + new Vector3(dirSign * 1.45f * stepMultiplier * distanceBoost, isHeavy ? 18f : 8f, 0f);

        // Pha 1: Lấy đà (Wind-up) — nghiêng người ra sau tụ lực
        float wTime = isHeavy ? windupTime * 1.35f : windupTime;
        float elapsed = 0f;
        if (isHeavy)
        {
            SetVisualColor(new Color(1f, 0.82f, 0.55f, 1f));
        }

        while (elapsed < wTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / wTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, windupLocalPos, t);
            mover.localScale = new Vector3(
                originalLocalScale.x * Mathf.Lerp(1f, 1.12f, t),
                originalLocalScale.y * Mathf.Lerp(1f, 0.88f, t),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, dirSign * Mathf.Lerp(0f, 10f, t));
            yield return null;
        }

        // Pha 2: Lao vút tới chém (Strike Lunge)
        float sTime = isHeavy ? strikeTime * 1.15f : strikeTime;
        elapsed = 0f;
        while (elapsed < sTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / sTime;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            mover.localPosition = Vector3.Lerp(windupLocalPos, lungeLocalPos, smoothT);
            mover.localScale = new Vector3(
                originalLocalScale.x * (isHeavy ? 1.18f : 1.08f),
                originalLocalScale.y * (isHeavy ? 1.12f : 1.06f),
                originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * Mathf.Lerp(-8f, isHeavy ? 18f : 13f, smoothT));
            yield return null;
        }
        mover.localPosition = lungeLocalPos;

        // Kích hoạt Vệt Kiếm Chém (Slash VFX) tại mục tiêu
        if (slashVFXObject != null) slashVFXObject.SetActive(true);
        if (target != null)
        {
            StartTrackedVFX(SpawnSlashArcVFX(
                target,
                isHeavy ? new Color(1f, 0.35f, 0.15f, 1f) : new Color(1f, 0.92f, 0.45f, 1f),
                isHeavy,
                dirSign));
        }

        onHit?.Invoke();

        yield return new WaitForSeconds(isHeavy ? 0.14f : 0.09f);
        if (slashVFXObject != null) slashVFXObject.SetActive(false);

        // Pha 3: Thu vũ khí nhảy lùi về vị trí ban đầu (Recover)
        SetVisualColor(baseVisualColor);
        elapsed = 0f;
        while (elapsed < recoverTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / recoverTime;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);
            mover.localPosition = Vector3.Lerp(lungeLocalPos, startLocalPos, easeT);
            mover.localScale = Vector3.Lerp(mover.localScale, originalLocalScale, t);
            mover.localRotation = Quaternion.Lerp(mover.localRotation, originalLocalRot, t);
            yield return null;
        }

        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 2. HÀNH ĐỘNG HÚT MÁU (VAMPIRIC STRIKE — CHÉM ĐỎ & HẤP THỤ SINH LỰC)
    // =========================================================================

    public void PlayVampiricAttack(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(VampiricAttackRoutine(targetTransform, onHitCallback));
    }

    private IEnumerator VampiricAttackRoutine(Transform target, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float dirSign = GetDirectionSignToTarget(mover, target);
        float stepMultiplier = isUIElement ? 85f : 1.2f;

        Vector3 windupPos = startLocalPos - new Vector3(dirSign * 0.38f * stepMultiplier, 0f, 0f);
        Vector3 lungePos = startLocalPos + new Vector3(dirSign * 1.35f * stepMultiplier, 12f, 0f);

        SetVisualColor(new Color(1f, 0.45f, 0.6f, 1f));

        float elapsed = 0f;
        while (elapsed < windupTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / windupTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, windupPos, t);
            mover.localScale = new Vector3(originalLocalScale.x * 1.08f, originalLocalScale.y * 0.9f, originalLocalScale.z);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < strikeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / strikeTime);
            mover.localPosition = Vector3.Lerp(windupPos, lungePos, t);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * 14f * t);
            yield return null;
        }

        if (target != null)
        {
            StartTrackedVFX(SpawnSlashArcVFX(target, new Color(0.95f, 0.12f, 0.32f, 1f), true, dirSign));
        }

        onHit?.Invoke();
        yield return new WaitForSeconds(0.1f);

        // Thu người về kèm hiệu ứng gồng hấp thụ máu
        elapsed = 0f;
        while (elapsed < recoverTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / recoverTime;
            mover.localPosition = Vector3.Lerp(lungePos, startLocalPos, 1f - Mathf.Pow(1f - t, 3f));
            mover.localRotation = Quaternion.Lerp(mover.localRotation, originalLocalRot, t);
            yield return null;
        }

        // Gồng nhẹ hồi sinh lực (hào quang xanh lục-đỏ)
        StartTrackedVFX(SpawnHealOrBuffAuraVFX(mover, new Color(0.3f, 0.95f, 0.55f, 0.85f)));
        SetVisualColor(new Color(0.65f, 1f, 0.75f, 1f));
        mover.localScale = new Vector3(originalLocalScale.x * 0.95f, originalLocalScale.y * 1.12f, originalLocalScale.z);
        mover.localPosition = startLocalPos + new Vector3(0f, isUIElement ? 14f : 0.18f, 0f);
        yield return new WaitForSeconds(0.18f);

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 5. HÀNH ĐỘNG ĐÂM ĐỘC / PHUN ĐỘC (POISON STING)
    // =========================================================================

    public void PlayPoisonStrike(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(PoisonStrikeRoutine(targetTransform, onHitCallback));
    }

    private IEnumerator PoisonStrikeRoutine(Transform target, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float dirSign = GetDirectionSignToTarget(mover, target);
        float stepMultiplier = isUIElement ? 80f : 1.15f;

        Vector3 thrustPos = startLocalPos + new Vector3(dirSign * 1.15f * stepMultiplier, 4f, 0f);
        SetVisualColor(new Color(0.75f, 0.45f, 1f, 1f));

        // Lao nhanh đâm mũi độc (Viper Thrust)
        float elapsed = 0f;
        float thrustTime = 0.12f;
        while (elapsed < thrustTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / thrustTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, thrustPos, t);
            mover.localScale = new Vector3(originalLocalScale.x * 1.14f, originalLocalScale.y * 0.92f, originalLocalScale.z);
            mover.localRotation = Quaternion.Euler(0f, 0f, -dirSign * 15f * t);
            yield return null;
        }

        if (target != null)
        {
            StartTrackedVFX(SpawnPoisonBurstVFX(target));
        }

        onHit?.Invoke();
        yield return new WaitForSeconds(0.1f);

        // Rút nhanh về vị trí cũ
        elapsed = 0f;
        while (elapsed < recoverTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / recoverTime;
            mover.localPosition = Vector3.Lerp(thrustPos, startLocalPos, t);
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

    // =========================================================================
    // 6. HÀNH ĐỘNG GIÁNG SẤM / GÂY CHOÁNG (SHOCK / STUN)
    // =========================================================================

    public void PlayShockStunStrike(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(ShockStunRoutine(targetTransform, onHitCallback));
    }

    private IEnumerator ShockStunRoutine(Transform target, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float dirSign = GetDirectionSignToTarget(mover, target);
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        Color thunderTint = new Color(1f, 0.95f, 0.45f, 1f);
        SetVisualColor(thunderTint);

        // Pha 1: Nhấc người tụ điện vàng rực trên cao
        float chargeTime = 0.15f;
        float elapsed = 0f;
        Vector3 highPos = startLocalPos + new Vector3(-dirSign * 14f * stepMultiplier, 26f * stepMultiplier, 0f);
        while (elapsed < chargeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / chargeTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, highPos, t);
            mover.localScale = new Vector3(originalLocalScale.x * 0.94f, originalLocalScale.y * 1.15f, originalLocalScale.z);
            yield return null;
        }

        // Pha 2: Giáng đòn sấm sét xuống mục tiêu
        Vector3 slamPos = startLocalPos + new Vector3(dirSign * 42f * stepMultiplier, -6f * stepMultiplier, 0f);
        elapsed = 0f;
        float slamTime = 0.1f;
        while (elapsed < slamTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / slamTime;
            mover.localPosition = Vector3.Lerp(highPos, slamPos, t);
            mover.localScale = new Vector3(originalLocalScale.x * 1.12f, originalLocalScale.y * 0.9f, originalLocalScale.z);
            yield return null;
        }

        if (target != null)
        {
            StartTrackedVFX(SpawnThunderShockVFX(target));
        }

        onHit?.Invoke();
        yield return new WaitForSeconds(0.14f);

        // Pha 3: Thu về
        elapsed = 0f;
        while (elapsed < recoverTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / recoverTime;
            mover.localPosition = Vector3.Lerp(slamPos, startLocalPos, t);
            mover.localScale = Vector3.Lerp(mover.localScale, originalLocalScale, t);
            yield return null;
        }

        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }
}
