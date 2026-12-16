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
    // HỆ THỐNG HỖ TRỢ DÙNG CHUNG CHO CÁC PARTIAL (ATTACKS / REACTIONS / OVERLAYS / ULTIMATE)
    // =========================================================================

    /// <summary>
    /// Khởi chạy một Coroutine VFX và ghi nhận vào danh sách <see cref="activeVfxCoroutines"/>
    /// để có thể dừng an toàn khi nhân vật chuyển sang hành động khác hoặc bị vô hiệu hóa.
    /// </summary>
    /// <param name="routine">Coroutine VFX cần chạy.</param>
    private void StartTrackedVFX(IEnumerator routine)
    {
        if (routine == null || !isActiveAndEnabled) return;
        Coroutine co = StartCoroutine(routine);
        if (co != null) activeVfxCoroutines.Add(co);
    }

    /// <summary>
    /// Xác định dấu hướng ngang từ nhân vật đang di chuyển tới mục tiêu theo trục X trong không gian thế giới.
    /// </summary>
    /// <param name="mover">Transform của nhân vật đang thực hiện hành động.</param>
    /// <param name="target">Transform của mục tiêu.</param>
    /// <returns>Trả về <c>1f</c> nếu mục tiêu nằm bên phải (hoặc null), ngược lại trả về <c>-1f</c>.</returns>
    private float GetDirectionSignToTarget(Transform mover, Transform target)
    {
        if (target == null) return 1f;
        return (target.position.x >= mover.position.x) ? 1f : -1f;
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
