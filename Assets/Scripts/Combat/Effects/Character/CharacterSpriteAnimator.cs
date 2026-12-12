using static CharacterEffectSprites; // Nhập trực tiếp hàm EnsureProceduralSprites để khởi tạo sẵn các sprite hiệu ứng
using System; // Cung cấp kiểu delegate Action cho các callback va chạm / đạt đỉnh động tác
using System.Collections; // Cung cấp giao diện IEnumerator cho các Coroutine hoạt ảnh chiến đấu
using System.Collections.Generic; // Cung cấp List<T> để theo dõi các Coroutine và GameObject VFX tạm
using UnityEngine; // Cung cấp MonoBehaviour, SpriteRenderer, Transform, Vector3, Quaternion, Color, Mathf, Time, RectTransform, Coroutine
using UnityEngine.UI; // Cung cấp component Image để hỗ trợ diễn hoạt nhân vật hiển thị trên UI Canvas

/// <summary>
/// CharacterSpriteAnimator — Hệ thống hoạt ảnh hành động chiến đấu cho Hiệp Sĩ &amp; Quái Vật:
/// - Nhún nhún thở tự nhiên (Idle Bobbing / Squash &amp; Stretch)
/// - Chém thường &amp; Trọng kích (Slash / Heavy Cleave + Vệt kiếm VFX)
/// - Hút máu (Vampiric Slash + Hạt huyết khí bay về hồi phục)
/// - Gồng hồi máu &amp; Thanh tẩy (Heal / Purify Power-up + Vòng hào quang năng lượng)
/// - Dựng khiên phòng thủ &amp; Bất khuất (Guard Brace + Lá chắn quang học)
/// - Đâm độc (Venom Thrust + Vụ nổ độc tím)
/// - Giáng sấm gây choáng (Thunder Shock + Tia sét vàng)
/// - Gồng cuồng nộ (Enrage Roar cho Quái vật tích tụ sức mạnh)
/// - Trượt đòn (Miss / Blank Fumble) &amp; Nhận sát thương (Knockback + Hit Flash)
/// </summary>
public partial class CharacterSpriteAnimator : MonoBehaviour
{
    /// <summary>
    /// Bật hoặc tắt hiệu ứng nhún thở tự nhiên khi nhân vật đang đứng chờ lượt.
    /// </summary>
    [Header("1. Cài Đặt Nhún Nhún (Idle Bobbing / Breathing)")]
    [Tooltip("Bật/tắt hiệu ứng nhún nhún khi đứng chờ lượt")]
    public bool enableIdleBobbing = true;

    /// <summary>
    /// Tần số góc (tốc độ) của chu kỳ nhún thở (rad/giây).
    /// </summary>
    [Tooltip("Tốc độ thở / nhún")]
    public float bobSpeed = 2.6f;

    /// <summary>
    /// Biên độ nâng hạ theo trục Y khi thở (tự động nhân 60 lần nếu đối tượng là phần tử UI).
    /// </summary>
    [Tooltip("Biên độ nhấc người lên xuống (Y) — tự nhân theo UI nếu là RectTransform")]
    public float bobHeight = 0.08f;

    /// <summary>
    /// Cường độ co giãn tỷ lệ (Squash &amp; Stretch) đồng bộ với nhịp thở.
    /// </summary>
    [Tooltip("Độ co giãn cơ bắp (Squash & Stretch)")]
    public float squashStretchFactor = 0.03f;

    /// <summary>
    /// Độ lệch pha ban đầu (radian) giúp các nhân vật trên sân không nhún đồng bộ giống hệt nhau.
    /// </summary>
    [Tooltip("Độ lệch pha ngẫu nhiên để các nhân vật không nhún cùng một lúc")]
    public float timeOffset = 0f;

    /// <summary>
    /// Đối tượng GameObject con tùy chọn hiển thị vệt chém có sẵn (nếu được gán trong Inspector).
    /// </summary>
    [Header("2. Cài Đặt Đòn Chém (Slash Attack Settings)")]
    [Tooltip("Đối tượng Sprite vệt chém (Slash VFX child object tùy chọn)")]
    public GameObject slashVFXObject;

    /// <summary>
    /// Thời gian lấy đà lùi ra sau trước khi lao chém (giây).
    /// </summary>
    [Tooltip("Thời gian lấy đà ra sau (giây)")]
    public float windupTime = 0.11f;

    /// <summary>
    /// Thời gian lao vút tới trước để tung đòn chém (giây).
    /// </summary>
    [Tooltip("Thời gian lao tới chém (giây)")]
    public float strikeTime = 0.13f;

    /// <summary>
    /// Thời gian thu vũ khí và lùi về vị trí đứng ban đầu (giây).
    /// </summary>
    [Tooltip("Thời gian thu vũ khí lùi về vị trí cũ (giây)")]
    public float recoverTime = 0.22f;

    /// <summary>
    /// Màu chớp đỏ phủ lên nhân vật khi trúng đòn nhận sát thương.
    /// </summary>
    [Header("3. Hiệu Ứng Bị Chém / Chịu Sát Thương (Take Damage)")]
    public Color hitFlashColor = new Color(1f, 0.28f, 0.28f, 1f);

    /// <summary>
    /// Thời lượng chớp đỏ và rung giật lùi khi nhận sát thương (giây).
    /// </summary>
    public float hitFlashDuration = 0.22f;

    /// <summary>
    /// Khoảng cách bị đẩy giật lùi theo trục X khi trúng đòn (tự nhân hệ số nếu là UI).
    /// </summary>
    public float knockbackDistance = 0.42f;

    // Tham chiếu component hiển thị (hỗ trợ cả SpriteRenderer trong World Space lẫn Image trong UI)
    /// <summary>
    /// Component <see cref="SpriteRenderer"/> tìm thấy trên đối tượng con (nếu nhân vật là sprite 2D thế giới).
    /// </summary>
    private SpriteRenderer spriteRenderer;

    /// <summary>
    /// Component <see cref="Image"/> tìm thấy trên chính đối tượng hoặc con (nếu nhân vật nằm trên UI Canvas).
    /// </summary>
    private Image uiImage;

    /// <summary>
    /// Transform thực sự sẽ bị dịch chuyển, co giãn và xoay trong suốt quá trình diễn hoạt.
    /// </summary>
    private Transform targetVisualTransform;

    /// <summary>
    /// Cờ xác định nhân vật đang được hiển thị dưới dạng phần tử UI (<c>true</c>) hay đối tượng World Space (<c>false</c>).
    /// </summary>
    private bool isUIElement = false;

    /// <summary>
    /// Vị trí cục bộ gốc của <see cref="targetVisualTransform"/> để làm mốc khôi phục sau mỗi hành động.
    /// </summary>
    private Vector3 originalLocalPos;

    /// <summary>
    /// Tỷ lệ cục bộ gốc của <see cref="targetVisualTransform"/>.
    /// </summary>
    private Vector3 originalLocalScale;

    /// <summary>
    /// Góc xoay cục bộ gốc của <see cref="targetVisualTransform"/>.
    /// </summary>
    private Quaternion originalLocalRot;

    /// <summary>
    /// Màu gốc ban đầu của SpriteRenderer hoặc UI Image trước khi bị nhuộm màu hiệu ứng.
    /// </summary>
    private Color baseVisualColor = Color.white;

    /// <summary>
    /// Cờ đánh dấu nhân vật hiện có đang thực thi một hành động chiến đấu (tạm khóa hiệu ứng nhún thở).
    /// </summary>
    private bool isExecutingAction = false;

    /// <summary>
    /// Cờ đánh dấu đã áp dụng nhún thở ít nhất một lần (ngăn <see cref="RefreshOriginTransform"/> ghi đè nhầm vị trí đang nhún).
    /// </summary>
    private bool hasAppliedIdleBobbing = false;

    /// <summary>
    /// Tham chiếu tới Coroutine hành động chiến đấu đang chạy hiện tại.
    /// </summary>
    private Coroutine currentActionCoroutine;

    /// <summary>
    /// Danh sách các Coroutine VFX phụ đang chạy song song để có thể dừng đồng loạt khi hủy hành động.
    /// </summary>
    private readonly List<Coroutine> activeVfxCoroutines = new List<Coroutine>();

    /// <summary>
    /// Danh sách các GameObject VFX tạm đang tồn tại để dọn dẹp sạch sẽ khi reset hoặc tắt đối tượng.
    /// </summary>
    private readonly List<GameObject> activeTempVFX = new List<GameObject>();

    /// <summary>
    /// Cho biết nhân vật hiện có đang thực hiện một hoạt ảnh hành động chiến đấu hay không.
    /// </summary>
    public bool IsExecutingAction => isExecutingAction;

    /// <summary>
    /// Khởi tạo bộ nhớ đệm component hình ảnh, nạp sẵn các sprite hiệu ứng thủ tục,
    /// chọn độ lệch pha ngẫu nhiên cho nhịp thở và ẩn đối tượng vệt chém tùy chọn.
    /// </summary>
    private void Awake()
    {
        CacheVisualComponents();
        EnsureProceduralSprites();

        // Gán độ lệch pha ngẫu nhiên nếu chưa được thiết lập thủ công
        if (timeOffset == 0f)
        {
            timeOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        if (slashVFXObject != null)
        {
            slashVFXObject.SetActive(false);
        }
    }

    /// <summary>
    /// Tự động dò tìm và lưu tham chiếu tới <see cref="SpriteRenderer"/> hoặc <see cref="Image"/>,
    /// xác định chế độ UI/World Space và ghi nhận vị trí, tỷ lệ, góc xoay, màu sắc gốc.
    /// </summary>
    public void CacheVisualComponents()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        uiImage = GetComponent<Image>();
        if (uiImage == null)
        {
            uiImage = GetComponentInChildren<Image>();
        }

        // Ưu tiên SpriteRenderer, tiếp đến UI Image, cuối cùng dùng chính transform gốc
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
    /// Cập nhật lại tọa độ gốc sau khi hệ thống UI thiết kế lại bố cục
    /// (chỉ thực hiện khi chưa chạy hành động nào và chưa bắt đầu nhún thở).
    /// </summary>
    public void RefreshOriginTransform()
    {
        if (targetVisualTransform == null) CacheVisualComponents();
        if (!isExecutingAction && !hasAppliedIdleBobbing && targetVisualTransform != null)
        {
            originalLocalPos = targetVisualTransform.localPosition;
            originalLocalScale = targetVisualTransform.localScale;
            originalLocalRot = targetVisualTransform.localRotation;
        }
    }

    /// <summary>
    /// Cập nhật hiệu ứng nhún thở tự nhiên mỗi khung hình khi nhân vật đang rảnh rỗi.
    /// </summary>
    private void Update()
    {
        if (enableIdleBobbing && !isExecutingAction && targetVisualTransform != null)
        {
            ApplyIdleBobbing();
        }
    }

    /// <summary>
    /// Tính toán và áp dụng sóng sin nhún lên xuống kết hợp co giãn nhẹ (Squash &amp; Stretch) theo nhịp thở.
    /// </summary>
    private void ApplyIdleBobbing()
    {
        hasAppliedIdleBobbing = true;
        // Sóng sin dao động trong [-1, 1] theo thời gian thực và độ lệch pha riêng
        float wave = Mathf.Sin((Time.time * bobSpeed) + timeOffset);
        float effectiveBobHeight = isUIElement ? (bobHeight * 60f) : bobHeight;

        Vector3 newPos = originalLocalPos;
        newPos.y += wave * effectiveBobHeight;
        targetVisualTransform.localPosition = newPos;

        // Khi nâng lên thì kéo dãn nhẹ trục Y và thu hẹp nhẹ trục X để giữ thể tích tự nhiên
        Vector3 newScale = originalLocalScale;
        newScale.y += wave * (originalLocalScale.y * squashStretchFactor);
        newScale.x -= wave * (originalLocalScale.x * (squashStretchFactor * 0.5f));
        targetVisualTransform.localScale = newScale;
        targetVisualTransform.localRotation = originalLocalRot;
    }

    /// <summary>
    /// Dừng ngay hành động chiến đấu hiện tại (nếu có), dọn sạch toàn bộ VFX tạm
    /// và khôi phục vị trí, tỷ lệ, góc xoay, màu sắc của nhân vật về trạng thái gốc.
    /// </summary>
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

    /// <summary>
    /// Dừng toàn bộ các Coroutine VFX phụ và hủy mọi GameObject VFX tạm đang còn tồn tại.
    /// </summary>
    private void CleanupTempVFX()
    {
        for (int i = activeVfxCoroutines.Count - 1; i >= 0; i--)
        {
            if (activeVfxCoroutines[i] != null)
            {
                StopCoroutine(activeVfxCoroutines[i]);
            }
        }
        activeVfxCoroutines.Clear();

        for (int i = activeTempVFX.Count - 1; i >= 0; i--)
        {
            if (activeTempVFX[i] != null)
            {
                Destroy(activeTempVFX[i]);
            }
        }
        activeTempVFX.Clear();
    }

    /// <summary>
    /// Dừng hành động và dọn dẹp VFX an toàn khi component bị vô hiệu hóa.
    /// </summary>
    private void OnDisable()
    {
        StopCurrentActionAndReset();
    }

    // =========================================================================
    // 1. HÀNH ĐỘNG CHÉM / TRỌNG KÍCH (STRIKE & HEAVY SLASH)
    // =========================================================================

    /// <summary>
    /// Thực hiện hoạt ảnh đòn chém thường về phía mục tiêu.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu bị chém.</param>
    /// <param name="onHitCallback">Hàm gọi lại đúng thời điểm lưỡi kiếm chạm mục tiêu.</param>
    public void PlaySlashAttack(Transform targetTransform, Action onHitCallback = null)
    {
        PlaySlashAttack(targetTransform, false, onHitCallback);
    }

    /// <summary>
    /// Thực hiện hoạt ảnh đòn chém thường hoặc Trọng Kích (Heavy Slash) về phía mục tiêu.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu bị chém.</param>
    /// <param name="isHeavySlash">Nếu <c>true</c>, dùng động tác Trọng Kích (lấy đà lâu hơn, lao xa hơn, vệt chém chữ X cam đỏ).</param>
    /// <param name="onHitCallback">Hàm gọi lại đúng thời điểm đòn chém trúng mục tiêu.</param>
    public void PlaySlashAttack(Transform targetTransform, bool isHeavySlash, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(SlashAttackRoutine(targetTransform, isHeavySlash, onHitCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt 3 pha của đòn chém: Lấy đà (Wind-up) -&gt; Lao chém &amp; VFX (Strike) -&gt; Thu về (Recover).
    /// </summary>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <param name="isHeavy">Đánh dấu đòn Trọng Kích hay chém thường.</param>
    /// <param name="onHit">Callback kích hoạt khi chém trúng.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator SlashAttackRoutine(Transform target, bool isHeavy, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;

        // Xác định hướng tấn công, hệ số bước nhảy theo UI/World và mức tăng tầm lao cho Trọng Kích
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

        // Gọi callback gây sát thương ngay khoảnh khắc tiếp xúc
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

    /// <summary>
    /// Thực hiện hoạt ảnh đòn chém hút máu (vệt chém đỏ thẫm kèm nhịp hào quang hồi phục sinh lực).
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu bị hút máu.</param>
    /// <param name="onHitCallback">Hàm gọi lại đúng khoảnh khắc chém trúng mục tiêu.</param>
    public void PlayVampiricAttack(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(VampiricAttackRoutine(targetTransform, onHitCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt đòn chém hút máu: nhuộm đỏ lấy đà -&gt; lao chém chữ X đỏ thẫm -&gt; lùi về và gồng hào quang hồi máu.
    /// </summary>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <param name="onHit">Callback kích hoạt khi chém trúng.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator VampiricAttackRoutine(Transform target, Action onHit)
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float dirSign = GetDirectionSignToTarget(mover, target);
        float stepMultiplier = isUIElement ? 85f : 1.2f;

        Vector3 windupPos = startLocalPos - new Vector3(dirSign * 0.38f * stepMultiplier, 0f, 0f);
        Vector3 lungePos = startLocalPos + new Vector3(dirSign * 1.35f * stepMultiplier, 12f, 0f);

        // Nhuộm sắc đỏ hồng huyết khí trong lúc lấy đà và lao chém
        SetVisualColor(new Color(1f, 0.45f, 0.6f, 1f));

        // Pha 1: Lấy đà lùi nhẹ
        float elapsed = 0f;
        while (elapsed < windupTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / windupTime;
            mover.localPosition = Vector3.Lerp(startLocalPos, windupPos, t);
            mover.localScale = new Vector3(originalLocalScale.x * 1.08f, originalLocalScale.y * 0.9f, originalLocalScale.z);
            yield return null;
        }

        // Pha 2: Lao tới chém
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

        // Trả về trạng thái ban đầu
        SetVisualColor(baseVisualColor);
        mover.localPosition = originalLocalPos;
        mover.localScale = originalLocalScale;
        mover.localRotation = originalLocalRot;
        isExecutingAction = false;
    }

    // =========================================================================
    // 3. HÀNH ĐỘNG GỒNG HỒI MÁU / THANH TẨY (REGENERATE & PURIFY POWER-UP)
    // =========================================================================

    /// <summary>
    /// Thực hiện hoạt ảnh gồng tụ nội lực và bùng nổ hào quang cho kỹ năng Hồi Máu hoặc Thanh Tẩy.
    /// </summary>
    /// <param name="isPurify">Nếu <c>true</c>, dùng tông màu xanh lam bạch kim (Thanh Tẩy); ngược lại dùng xanh ngọc (Hồi Máu).</param>
    /// <param name="onPeakCallback">Hàm gọi lại đúng khoảnh khắc bùng nổ năng lượng (cộng máu / xóa hiệu ứng xấu).</param>
    public void PlayHealPowerUp(bool isPurify = false, Action onPeakCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(HealPowerUpRoutine(isPurify, onPeakCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt 3 pha Hồi Máu / Thanh Tẩy: Hạ trọng tâm rung nhẹ tụ lực -&gt; Vươn người bùng hào quang -&gt; Hạ xuống.
    /// </summary>
    /// <param name="isPurify">Chọn bảng màu Thanh Tẩy hay Hồi Máu.</param>
    /// <param name="onPeak">Callback gọi tại đỉnh bùng nổ năng lượng.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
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

    /// <summary>
    /// Thực hiện hoạt ảnh bước trụ vững và giương lá chắn quang học (Phòng Thủ hoặc Bất Khuất).
    /// </summary>
    /// <param name="isIronWall">Nếu <c>true</c>, dùng khiên vàng kim Bất Khuất; ngược lại dùng khiên xanh băng.</param>
    /// <param name="onBraceCallback">Hàm gọi lại đúng lúc dựng khiên (cộng giáp / kích hoạt trạng thái thủ).</param>
    public void PlayGuardBrace(bool isIronWall = false, Action onBraceCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(GuardBraceRoutine(isIronWall, onBraceCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt tư thế dựng khiên: xác định hướng mặt vào giữa sân -&gt; bước trụ giương khiên -&gt; giữ nhịp -&gt; trở về.
    /// </summary>
    /// <param name="isIronWall">Phân biệt kỹ năng Bất Khuất và Phòng Thủ thường.</param>
    /// <param name="onBrace">Callback kích hoạt khi lá chắn bật lên.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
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
    // 5. HÀNH ĐỘNG ĐÂM ĐỘC / PHUN ĐỘC (POISON STING)
    // =========================================================================

    /// <summary>
    /// Thực hiện hoạt ảnh đâm độc nhanh kèm vụ nổ độc tím - axit tại mục tiêu.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu trúng độc.</param>
    /// <param name="onHitCallback">Hàm gọi lại đúng khoảnh khắc đâm trúng.</param>
    public void PlayPoisonStrike(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(PoisonStrikeRoutine(targetTransform, onHitCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt cú đâm độc kiểu rắn mổ (Viper Thrust) và rút nhanh về vị trí ban đầu.
    /// </summary>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <param name="onHit">Callback kích hoạt khi đòn độc chạm mục tiêu.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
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

    /// <summary>
    /// Thực hiện hoạt ảnh bật cao tụ điện vàng rồi giáng sấm gây choáng xuống mục tiêu.
    /// </summary>
    /// <param name="targetTransform">Transform của mục tiêu bị giáng sấm.</param>
    /// <param name="onHitCallback">Hàm gọi lại đúng thời điểm tia sét giáng trúng mục tiêu.</param>
    public void PlayShockStunStrike(Transform targetTransform, Action onHitCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(ShockStunRoutine(targetTransform, onHitCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt 3 pha Giáng Sấm: Bật cao tụ điện -&gt; Giáng đòn &amp; VFX tia sét -&gt; Thu về.
    /// </summary>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <param name="onHit">Callback kích hoạt khi sấm giáng trúng.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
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

    // =========================================================================
    // 7. HÀNH ĐỘNG GỒNG CUỒNG NỘ / TÍCH TỤ SỨC MẠNH (ENRAGE / BUFF CHARGE)
    // =========================================================================

    /// <summary>
    /// Thực hiện hoạt ảnh gồng cuồng nộ, rung lắc phình to kèm hào quang lửa cam (dùng cho quái vật hoặc buff sức mạnh).
    /// </summary>
    /// <param name="onPeakCallback">Hàm gọi lại khi đạt đỉnh cuồng nộ (tại 45% thời lượng).</param>
    public void PlayEnrageCharge(Action onPeakCallback = null)
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(EnrageChargeRoutine(onPeakCallback));
    }

    /// <summary>
    /// Coroutine diễn hoạt gồng cuồng nộ: rung ngang tần số cao, nhấc người, phình tỷ lệ lên 1.22x và nhuộm đỏ cam.
    /// </summary>
    /// <param name="onPeak">Callback kích hoạt một lần khi đạt đỉnh gồng.</param>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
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

            // Kích hoạt hiệu ứng buff/cuồng nộ đúng một lần tại mốc 45%
            if (!triggeredPeak && t >= 0.45f)
            {
                triggeredPeak = true;
                onPeak?.Invoke();
            }

            float shakeX = Mathf.Sin(elapsed * 85f) * 6f * stepMultiplier;
            float liftY = Mathf.Sin(t * Mathf.PI) * 16f * stepMultiplier;
            mover.localPosition = startLocalPos + new Vector3(shakeX, liftY, 0f);

            // Phình toàn thân theo hình sin đạt cực đại +22% ở giữa thời lượng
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

    /// <summary>
    /// Thực hiện hoạt ảnh lắc lư hụt đà và tối màu nhẹ khi nhân vật tung xúc xắc ra mặt Trống (Miss / Blank).
    /// </summary>
    public void PlayMissFumble()
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(MissFumbleRoutine());
    }

    /// <summary>
    /// Coroutine diễn hoạt nhân vật lảo đảo sang hai bên trong 0.3s rồi trở về vị trí gốc.
    /// </summary>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator MissFumbleRoutine()
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;
        Vector3 startLocalPos = originalLocalPos;
        float stepMultiplier = isUIElement ? 1f : 0.015f;

        // Phủ tông xám mờ thể hiện trạng thái hụt đòn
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

    /// <summary>
    /// Thực hiện hoạt ảnh chớp đỏ, bị đẩy giật lùi và rung người khi nhân vật nhận sát thương.
    /// </summary>
    public void PlayTakeDamage()
    {
        StopCurrentActionAndReset();
        currentActionCoroutine = StartCoroutine(TakeDamageRoutine());
    }

    /// <summary>
    /// Coroutine diễn hoạt trạng thái trúng đòn: đẩy giật ra xa tâm sân đấu, chớp màu <see cref="hitFlashColor"/>
    /// rồi rung tắt dần trở về vị trí gốc.
    /// </summary>
    /// <returns>Bộ lặp Coroutine của Unity.</returns>
    private IEnumerator TakeDamageRoutine()
    {
        isExecutingAction = true;
        Transform mover = targetVisualTransform != null ? targetVisualTransform : transform;

        // Xác định hướng giật lùi ra phía mép ngoài màn hình (người bên trái giật sang trái, bên phải giật sang phải)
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
            // Rung tắt dần theo (1 - t) trong khi trượt từ vị trí bị đẩy lùi về vị trí gốc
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

    /// <summary>
    /// Áp dụng màu hiển thị lên <see cref="spriteRenderer"/> và/hoặc <see cref="uiImage"/> hiện có.
    /// </summary>
    /// <param name="c">Màu mới cần gán cho hình ảnh nhân vật.</param>
    private void SetVisualColor(Color c)
    {
        if (spriteRenderer != null) spriteRenderer.color = c;
        if (uiImage != null) uiImage.color = c;
    }
}
