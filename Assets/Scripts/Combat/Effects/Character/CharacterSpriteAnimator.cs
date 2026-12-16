using static CharacterEffectSprites;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// CharacterSpriteAnimator — Hệ thống hoạt ảnh hành động chiến đấu cho Hiệp Sĩ & Quái Vật:
/// - Nhún nhún thở tự nhiên (Idle Bobbing / Squash & Stretch)
/// - Chém thường & Trọng kích (Slash / Heavy Cleave + Vệt kiếm VFX)
/// - Hút máu (Vampiric Slash + Hạt huyết khí bay về hồi phục)
/// - Gồng hồi máu & Thanh tẩy (Heal / Purify Power-up + Vòng hào quang năng lượng)
/// - Dựng khiên phòng thủ & Bất khuất (Guard Brace + Lá chắn quang học)
/// - Đâm độc (Venom Thrust + Vụ nổ độc tím)
/// - Giáng sấm gây choáng (Thunder Shock + Tia sét vàng)
/// - Gồng cuồng nộ (Enrage Roar cho Quái vật tích tụ sức mạnh)
/// - Trượt đòn (Miss / Blank Fumble) & Nhận sát thương (Knockback + Hit Flash)
/// </summary>
public partial class CharacterSpriteAnimator : MonoBehaviour
{
    [Header("1. Cài Đặt Nhún Nhún (Idle Bobbing / Breathing)")]
    [Tooltip("Bật/tắt hiệu ứng nhún nhún khi đứng chờ lượt")]
    public bool enableIdleBobbing = true;
    [Tooltip("Tốc độ thở / nhún")]
    public float bobSpeed = 2.6f;
    [Tooltip("Biên độ nhấc người lên xuống (Y) — tự nhân theo UI nếu là RectTransform")]
    public float bobHeight = 0.08f;
    [Tooltip("Độ co giãn cơ bắp (Squash & Stretch)")]
    public float squashStretchFactor = 0.03f;
    [Tooltip("Độ lệch pha ngẫu nhiên để các nhân vật không nhún cùng một lúc")]
    public float timeOffset = 0f;

    [Header("2. Cài Đặt Đòn Chém (Slash Attack Settings)")]
    [Tooltip("Đối tượng Sprite vệt chém (Slash VFX child object tùy chọn)")]
    public GameObject slashVFXObject;
    [Tooltip("Thời gian lấy đà ra sau (giây)")]
    public float windupTime = 0.11f;
    [Tooltip("Thời gian lao tới chém (giây)")]
    public float strikeTime = 0.13f;
    [Tooltip("Thời gian thu vũ khí lùi về vị trí cũ (giây)")]
    public float recoverTime = 0.22f;

    [Header("3. Hiệu Ứng Bị Chém / Chịu Sát Thương (Take Damage)")]
    public Color hitFlashColor = new Color(1f, 0.28f, 0.28f, 1f);
    public float hitFlashDuration = 0.22f;
    public float knockbackDistance = 0.42f;

    // Component References (Supports both SpriteRenderer and UI Image)
    private SpriteRenderer spriteRenderer;
    private Image uiImage;
    private Transform targetVisualTransform;
    private bool isUIElement = false;
    private Vector3 originalLocalPos;
    private Vector3 originalLocalScale;
    private Quaternion originalLocalRot;
    private Color baseVisualColor = Color.white;
    private bool isExecutingAction = false;
    private Coroutine currentActionCoroutine;
    private readonly List<GameObject> activeTempVFX = new List<GameObject>();

    public bool IsExecutingAction => isExecutingAction;

    private void Awake()
    {
        CacheVisualComponents();
        EnsureProceduralSprites();

        if (timeOffset == 0f)
        {
            timeOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        if (slashVFXObject != null)
        {
            slashVFXObject.SetActive(false);
        }
    }

    public void CacheVisualComponents()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        uiImage = GetComponent<Image>();
        if (uiImage == null)
        {
            uiImage = GetComponentInChildren<Image>();
        }

        if (spriteRenderer != null)
        {
            targetVisualTransform = spriteRenderer.transform;
            isUIElement = false;
            baseVisualColor = spriteRenderer.color;
        }
        else if (uiImage != null)
        {
            targetVisualTransform = uiImage.transform;
            isUIElement = true;
            baseVisualColor = uiImage.color;
        }
        else
        {
            targetVisualTransform = transform;
            isUIElement = GetComponent<RectTransform>() != null;
            baseVisualColor = Color.white;
        }

        originalLocalPos = targetVisualTransform.localPosition;
        originalLocalScale = targetVisualTransform.localScale;
        originalLocalRot = targetVisualTransform.localRotation;
    }

    /// <summary>
    /// Cập nhật lại tọa độ gốc sau khi hệ thống UI thiết kế lại bố cục.
    /// </summary>
    public void RefreshOriginTransform()
    {
        if (targetVisualTransform == null) CacheVisualComponents();
        if (!isExecutingAction && targetVisualTransform != null)
        {
            originalLocalPos = targetVisualTransform.localPosition;
            originalLocalScale = targetVisualTransform.localScale;
            originalLocalRot = targetVisualTransform.localRotation;
        }
    }

    private void Update()
    {
        if (enableIdleBobbing && !isExecutingAction && targetVisualTransform != null)
        {
            ApplyIdleBobbing();
        }
    }

    private void ApplyIdleBobbing()
    {
        float wave = Mathf.Sin((Time.time * bobSpeed) + timeOffset);
        float effectiveBobHeight = isUIElement ? (bobHeight * 60f) : bobHeight;

        Vector3 newPos = originalLocalPos;
        newPos.y += wave * effectiveBobHeight;
        targetVisualTransform.localPosition = newPos;

        Vector3 newScale = originalLocalScale;
        newScale.y += wave * (originalLocalScale.y * squashStretchFactor);
        newScale.x -= wave * (originalLocalScale.x * (squashStretchFactor * 0.5f));
        targetVisualTransform.localScale = newScale;
        targetVisualTransform.localRotation = originalLocalRot;
    }

    private void StopCurrentActionAndReset()
    {
        if (currentActionCoroutine != null)
        {
            StopCoroutine(currentActionCoroutine);
            currentActionCoroutine = null;
        }

        CleanupTempVFX();

        if (targetVisualTransform != null)
        {
            targetVisualTransform.localPosition = originalLocalPos;
            targetVisualTransform.localScale = originalLocalScale;
            targetVisualTransform.localRotation = originalLocalRot;
        }
        SetVisualColor(baseVisualColor);
        isExecutingAction = false;
    }

    private void CleanupTempVFX()
    {
        for (int i = activeTempVFX.Count - 1; i >= 0; i--)
        {
            if (activeTempVFX[i] != null)
            {
                Destroy(activeTempVFX[i]);
            }
        }
        activeTempVFX.Clear();
    }

    private void OnDisable()
    {
        StopCurrentActionAndReset();
    }

    // =========================================================================
    // HỆ THỐNG PROCEDURAL VFX (TỰ ĐỘNG VẼ HIỆU ỨNG KIẾM CHÉM, KHIÊN, HÀO QUANG)
    // =========================================================================

    private float GetDirectionSignToTarget(Transform mover, Transform target)
    {
        if (target == null) return 1f;
        return (target.position.x >= mover.position.x) ? 1f : -1f;
    }

    private Color GetVisualColor()
    {
        if (spriteRenderer != null) return spriteRenderer.color;
        if (uiImage != null) return uiImage.color;
        return Color.white;
    }

    private void SetVisualColor(Color c)
    {
        if (spriteRenderer != null) spriteRenderer.color = c;
        if (uiImage != null) uiImage.color = c;
    }
}
