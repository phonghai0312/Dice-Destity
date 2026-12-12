using UnityEngine; // Cung cấp MonoBehaviour, Transform, RectTransform, Canvas, CanvasGroup, Color, Vector2, Vector3
using UnityEngine.UI; // Cung cấp LayoutElement, Image và Outline cho hiệu ứng kéo thả và placeholder
using UnityEngine.EventSystems; // Cung cấp các giao diện IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler và PointerEventData

/// <summary>
/// ForgeDraggableCard — Thành phần gắn trên thẻ mặt xúc xắc (trong Pool) và ô xúc xắc (DieSlot) tại Lò Rèn,
/// hỗ trợ kéo-thả (Drag &amp; Drop) để gán mặt lên xúc xắc hoặc thả chồng hai mặt cùng loại trong Pool để cường hóa.
/// </summary>
public class ForgeDraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    /// <summary>
    /// Phân loại vị trí hiện tại của thẻ trong giao diện Lò Rèn.
    /// </summary>
    public enum CardLocation
    {
        /// <summary>Thẻ nằm trong kho mặt dự trữ (Pool) bên trái — có thể kéo đi hoặc nhận thả để ghép cường hóa.</summary>
        Pool,
        /// <summary>Thẻ là một ô mặt trên viên xúc xắc bên phải — chỉ nhận thả mặt từ Pool vào để ghi đè.</summary>
        DieSlot
    }

    /// <summary>Vị trí hiện tại của thẻ (Pool hoặc DieSlot).</summary>
    public CardLocation location;

    /// <summary>Chỉ số của mặt trong <c>playerFacePool</c> (chỉ dùng khi <see cref="location"/> là Pool).</summary>
    public int poolIndex = -1;

    /// <summary>Chỉ số viên xúc xắc chứa ô này (chỉ dùng khi <see cref="location"/> là DieSlot).</summary>
    public int dieIndex = -1;

    /// <summary>Chỉ số ô mặt trên viên xúc xắc từ 0 đến 5 (chỉ dùng khi <see cref="location"/> là DieSlot).</summary>
    public int slotIndex = -1;

    /// <summary>Dữ liệu mặt xúc xắc đang hiển thị trên thẻ hoặc ô này.</summary>
    public DiceFaceData faceData;

    /// <summary>Đánh dấu ô xúc xắc hiện đang bị khóa (không thể gán mặt vào).</summary>
    public bool isLockedSlot = false;

    /// <summary>Transform cha ban đầu của thẻ trước khi kéo, dùng để trả thẻ về đúng chỗ khi thả.</summary>
    private Transform originalParent;

    /// <summary>Thứ tự sibling ban đầu trong Grid trước khi kéo, dùng để giữ đúng vị trí khi trả về.</summary>
    private int originalSiblingIndex;

    /// <summary>GameObject giữ chỗ (placeholder) mờ tạm thời trong Grid khi thẻ đang được nhấc lên kéo.</summary>
    private GameObject placeholder;

    /// <summary>CanvasGroup của thẻ dùng để tắt raycast và làm mờ nhẹ trong lúc đang kéo.</summary>
    private CanvasGroup canvasGroup;

    /// <summary>Thành phần Outline của thẻ dùng để đổi màu viền nổi bật khi kéo.</summary>
    private Outline cardOutline;

    /// <summary>Màu viền mặc định được lưu lại ở Awake để khôi phục sau khi kết thúc kéo.</summary>
    private Color defaultOutlineColor = Color.white;

    /// <summary>RectTransform của thẻ để cập nhật tọa độ theo con trỏ chuột khi kéo.</summary>
    private RectTransform rectTransform;

    /// <summary>Tham chiếu tĩnh tới thẻ hiện đang được người chơi kéo (chỉ có tối đa 1 thẻ tại một thời điểm).</summary>
    private static ForgeDraggableCard currentlyDraggedCard;

    /// <summary>
    /// Tự động xóa trạng thái kéo tĩnh khi Unity khởi chạy lại phiên chơi (hỗ trợ Enter Play Mode không Domain Reload).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        currentlyDraggedCard = null;
    }

    /// <summary>
    /// Dọn dẹp trạng thái kéo nếu thẻ bị ẩn đột ngột trong lúc đang được kéo.
    /// </summary>
    private void OnDisable() => CleanupDragState();

    /// <summary>
    /// Dọn dẹp trạng thái kéo nếu thẻ bị hủy đột ngột trong lúc đang được kéo.
    /// </summary>
    private void OnDestroy() => CleanupDragState();

    /// <summary>
    /// Hủy placeholder còn sót và khôi phục trạng thái <see cref="CanvasGroup"/> cùng biến tĩnh <see cref="currentlyDraggedCard"/>.
    /// </summary>
    private void CleanupDragState()
    {
        // Hủy ô giữ chỗ tạm thời nếu vẫn còn tồn tại
        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }
        // Nếu chính thẻ này đang được kéo thì khôi phục raycast/alpha và giải phóng tham chiếu tĩnh
        if (currentlyDraggedCard == this)
        {
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.alpha = 1f;
            }
            currentlyDraggedCard = null;
        }
    }

    /// <summary>
    /// Khởi tạo và lưu tham chiếu tới <see cref="RectTransform"/>, <see cref="CanvasGroup"/> và <see cref="Outline"/> của thẻ.
    /// </summary>
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        cardOutline = GetComponent<Outline>();
        if (cardOutline != null)
        {
            defaultOutlineColor = cardOutline.effectColor;
        }
    }

    /// <summary>
    /// Xử lý sự kiện bắt đầu kéo thẻ: chỉ cho phép kéo thẻ hợp lệ từ Pool, tạo placeholder giữ chỗ trong Grid
    /// và nhấc thẻ lên Canvas gốc để di chuyển tự do phía trên mọi lớp UI.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ từ hệ thống EventSystem khi bắt đầu kéo.</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        // Chỉ cho phép kéo các thẻ có kỹ năng hợp lệ xuất phát từ Pool
        if (location == CardLocation.DieSlot) return; // Chỉ kéo từ Pool
        if (faceData == null || faceData.GetResolvedSkillKind() == DiceSkillKind.Blank) return;

        currentlyDraggedCard = this;

        // Xác định Canvas gốc để đưa thẻ lên trên cùng
        ForgeController controller = ForgeController.Instance;
        Canvas canvas = controller != null ? controller.RootCanvas : GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Lưu lại cha và vị trí ban đầu trong Grid để khôi phục khi thả
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // Tạo 1 ô placeholder mờ giữ chỗ trong Grid Pool để bố cục không bị xô lệch
        placeholder = new GameObject("DragPlaceholder", typeof(RectTransform), typeof(LayoutElement), typeof(Image));
        placeholder.transform.SetParent(originalParent, false);
        placeholder.transform.SetSiblingIndex(originalSiblingIndex);

        RectTransform pRt = placeholder.GetComponent<RectTransform>();
        pRt.sizeDelta = rectTransform.sizeDelta;

        LayoutElement le = placeholder.GetComponent<LayoutElement>();
        le.preferredWidth = rectTransform.sizeDelta.x;
        le.preferredHeight = rectTransform.sizeDelta.y;

        Image pImg = placeholder.GetComponent<Image>();
        pImg.color = new Color(0.12f, 0.10f, 0.20f, 0.45f);
        pImg.raycastTarget = false;

        Outline pOl = placeholder.AddComponent<Outline>();
        pOl.effectColor = new Color(0.45f, 0.45f, 0.70f, 0.5f);
        pOl.effectDistance = new Vector2(1.5f, -1.5f);

        // Đưa thẻ lên Canvas root để di chuyển tự do trên mọi layer
        transform.SetParent(canvas.transform, true);
        transform.SetAsLastSibling();

        // Tắt chặn raycast để sự kiện OnDrop có thể xuyên xuống thẻ/ô bên dưới, đồng thời phóng to nhẹ
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.94f;
        transform.localScale = Vector3.one * 1.06f;

        // Đổi viền sang màu vàng nổi bật khi đang kéo
        if (cardOutline != null)
        {
            cardOutline.effectColor = new Color(1f, 0.88f, 0.25f, 1f);
            cardOutline.effectDistance = new Vector2(3f, -3f);
        }

        // Cập nhật ngay vị trí thẻ theo con trỏ ở khung hình đầu tiên
        OnDrag(eventData);
    }

    /// <summary>
    /// Cập nhật vị trí của thẻ theo tọa độ con trỏ chuột trong không gian cục bộ của Canvas gốc.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ hiện tại trong lúc kéo.</param>
    public void OnDrag(PointerEventData eventData)
    {
        if (currentlyDraggedCard != this) return;

        ForgeController controller = ForgeController.Instance;
        Canvas canvas = controller != null ? controller.RootCanvas : GetComponentInParent<Canvas>();
        if (canvas == null) return;

        // Quy đổi tọa độ màn hình sang tọa độ cục bộ trên RectTransform của Canvas
        RectTransform canvasRt = canvas.transform as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, eventData.position, canvas.worldCamera, out Vector2 localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    /// <summary>
    /// Xử lý khi kết thúc kéo: hủy placeholder, trả thẻ về vị trí cũ trong Grid Pool và khôi phục trạng thái hiển thị ban đầu.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ khi nhả chuột kết thúc kéo.</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (currentlyDraggedCard != this) return;

        // Cho dù thả thành công hay không, thẻ trong Pool luôn quay về vị trí ban đầu (vì thẻ trong pool không biến mất)
        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }

        // Trả thẻ về lại cha và thứ tự ban đầu với tỉ lệ 1:1
        transform.SetParent(originalParent, false);
        transform.SetSiblingIndex(originalSiblingIndex);
        transform.localScale = Vector3.one;

        // Bật lại raycast và độ mờ 100%
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }

        // Khôi phục màu và độ dày viền ban đầu
        if (cardOutline != null)
        {
            cardOutline.effectColor = defaultOutlineColor;
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        currentlyDraggedCard = null;
    }

    /// <summary>
    /// Xử lý khi có một thẻ khác được thả xuống thẻ/ô này, chuyển tiếp cho <see cref="ForgeController.HandleCardDrop"/> xử lý nghiệp vụ.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ tại thời điểm thả.</param>
    public void OnDrop(PointerEventData eventData)
    {
        if (currentlyDraggedCard == null) return;
        ForgeController controller = ForgeController.Instance;
        if (controller == null) return;

        // Giao cặp thẻ (nguồn đang kéo, đích nhận thả) cho ForgeController xử lý gán hoặc ghép cường hóa
        controller.HandleCardDrop(currentlyDraggedCard, this);
    }
}
