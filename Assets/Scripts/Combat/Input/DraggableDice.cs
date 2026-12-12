using UnityEngine; // Thư viện lõi Unity: cung cấp MonoBehaviour, RectTransform, Canvas, CanvasGroup, Vector2 và Screen.
using UnityEngine.EventSystems; // Cung cấp các interface sự kiện chuột/kéo thả UI (IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler).

/// <summary>
/// DraggableDice — Component gắn lên mỗi ô xúc xắc trong CombatScene để hỗ trợ:
/// - Kéo thả (Drag &amp; Drop) viên xúc xắc lên Hiệp Sĩ hoặc Quái Vật (kèm suy luận vùng thả theo nửa màn hình).
/// - Di chuột vào (Hover) để xem Tooltip chiến thuật và Highlight vòng tròn mục tiêu hợp lệ.
/// - Click chuột phải hoặc Double-Click chuột trái để dùng nhanh kỹ năng của viên xúc xắc (GDD 2.2).
/// </summary>
public class DraggableDice : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    /// <summary>Chỉ số ô xúc xắc (0..2) mà component này đại diện trên khay.</summary>
    [HideInInspector] public int slotIndex = -1;

    /// <summary>Tham chiếu tới SimpleCombatManager để kiểm tra điều kiện tương tác và thực thi kỹ năng.</summary>
    [HideInInspector] public SimpleCombatManager combatManager;

    /// <summary>Cờ do DropTarget bật lên khi xúc xắc được thả trúng trực tiếp vào một vùng DropTarget.</summary>
    [HideInInspector] public bool wasDroppedOnTarget = false;

    /// <summary>RectTransform của ô xúc xắc dùng để di chuyển theo con trỏ chuột khi kéo.</summary>
    private RectTransform rectTransform;

    /// <summary>CanvasGroup dùng để điều chỉnh độ mờ (alpha) và tắt blocksRaycasts trong lúc đang kéo.</summary>
    private CanvasGroup canvasGroup;

    /// <summary>Tọa độ neo (anchoredPosition) gốc trước khi bắt đầu kéo để khôi phục lại khay.</summary>
    private Vector2 originalPosition;

    /// <summary>Transform cha gốc của ô xúc xắc trước khi tạm thời đưa lên tầng cao nhất của Canvas.</summary>
    private Transform originalParent;

    /// <summary>Thứ tự sibling gốc trong đối tượng cha để giữ nguyên bố cục Layout khi trả về.</summary>
    private int originalSiblingIndex;

    /// <summary>Canvas chứa ô xúc xắc, dùng lấy hệ số scaleFactor khi tính độ dịch chuyển kéo.</summary>
    private Canvas canvas;

    /// <summary>Cờ đánh dấu viên xúc xắc hiện đang trong trạng thái bị kéo hay không.</summary>
    private bool isDragging;

    /// <summary>
    /// Hàm vòng đời Unity: lấy tham chiếu RectTransform, CanvasGroup (tự thêm nếu chưa có) và Canvas cha.
    /// </summary>
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        canvas = GetComponentInParent<Canvas>();
    }

    /// <summary>
    /// Hàm vòng đời Unity: nếu đối tượng bị tắt đột ngột khi đang kéo, tự động hủy trạng thái kéo,
    /// khôi phục CanvasGroup và đưa xúc xắc về lại vị trí gốc trên khay.
    /// </summary>
    private void OnDisable()
    {
        if (!isDragging) return;
        isDragging = false;
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }
        RestoreToSlotPosition();
    }

    /// <summary>
    /// Callback khi người chơi bắt đầu kéo ô xúc xắc:
    /// kiểm tra quyền tương tác và chặn kéo nếu là mặt Trống (Blank); lưu tọa độ/cha gốc,
    /// đưa lên tầng hiển thị trên cùng của Canvas và bật vòng sáng chỉ định mục tiêu.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ chuột từ hệ thống EventSystem.</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        // Chặn kéo nếu không ở pha PlayerAction, đang có animation hoặc ô đã dùng
        if (combatManager != null && !combatManager.CanInteractWithDiceSlot(slotIndex))
        {
            eventData.pointerDrag = null;
            return;
        }

        // Chặn kéo nếu viên xúc xắc là mặt Trống (Blank) và thông báo cho người chơi
        if (combatManager != null && combatManager.IsBlankDiceSlot(slotIndex))
        {
            combatManager.NotifyBlankDiceBlocked(slotIndex);
            eventData.pointerDrag = null;
            return;
        }

        if (canvas == null)
        {
            canvas = GetComponentInParent<Canvas>();
        }

        // Lưu lại trạng thái ban đầu để khôi phục sau khi kết thúc kéo
        wasDroppedOnTarget = false;
        isDragging = true;
        originalPosition = rectTransform.anchoredPosition;
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // Tạm thời chuyển lên con trực tiếp của Canvas và xếp cuối cùng để luôn nổi lên trên mọi UI khác
        if (canvas != null)
        {
            transform.SetParent(canvas.transform, true);
            transform.SetAsLastSibling();
        }

        // Làm mờ nhẹ và tắt blocksRaycasts để raycast chuột xuyên qua xúc xắc tới DropTarget bên dưới
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0.85f;
            canvasGroup.blocksRaycasts = false;
        }

        // Báo cho SimpleCombatManager bật vòng sáng gợi ý mục tiêu (Hiệp Sĩ hoặc Quái Vật)
        if (combatManager != null)
        {
            combatManager.OnDiceDragStateChanged(slotIndex, true);
        }
    }

    /// <summary>
    /// Callback mỗi khung hình khi đang kéo: cập nhật vị trí RectTransform theo độ lệch chuột chia cho scaleFactor của Canvas.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ chứa delta di chuyển chuột.</param>
    public void OnDrag(PointerEventData eventData)
    {
        if (rectTransform == null) return;
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / scale;
    }

    /// <summary>
    /// Callback khi người chơi thả chuột kết thúc kéo:
    /// khôi phục CanvasGroup, tắt vòng sáng mục tiêu, trả xúc xắc về khay;
    /// nếu chưa trúng DropTarget nhưng kéo xa hơn 65px thì suy luận mục tiêu theo vị trí ngang trên màn hình.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ chứa tọa độ nhấn ban đầu và tọa độ thả chuột.</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }

        if (combatManager != null)
        {
            combatManager.OnDiceDragStateChanged(slotIndex, false);
        }

        // Luôn trả xúc xắc về vị trí khay ban đầu để không làm vỡ bố cục UI và hỗ trợ Undo
        RestoreToSlotPosition();

        // Nếu người chơi kéo thả ra vùng màn hình tương ứng nhưng chưa trúng collider DropTarget,
        // kiểm tra vị trí thả chuột (nửa phải màn hình -> Quái, nửa trái -> Player)
        if (!wasDroppedOnTarget && combatManager != null)
        {
            Vector2 dropPos = eventData.position;
            float distMoved = Vector2.Distance(eventData.pressPosition, dropPos);
            if (distMoved > 65f)
            {
                DropTarget.TargetType inferredTarget = dropPos.x >= Screen.width * 0.45f
                    ? DropTarget.TargetType.Enemy
                    : DropTarget.TargetType.Player;
                combatManager.TryUseDiceFromDrag(slotIndex, inferredTarget);
            }
        }

        if (combatManager != null)
        {
            combatManager.RefreshDiceSlotVisuals();
        }
    }

    /// <summary>
    /// Đưa ô xúc xắc trở lại đúng đối tượng cha, thứ tự sibling và tọa độ gốc ban đầu trên khay.
    /// </summary>
    public void RestoreToSlotPosition()
    {
        if (originalParent != null && transform.parent != originalParent)
        {
            transform.SetParent(originalParent, true);
            transform.SetSiblingIndex(originalSiblingIndex);
        }
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = originalPosition;
        }
    }

    /// <summary>
    /// Callback khi con trỏ chuột di vào ô xúc xắc: yêu cầu hiển thị Tooltip mô tả mặt xúc xắc.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ chuột.</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (combatManager != null)
        {
            combatManager.ShowDiceTooltip(slotIndex);
        }
    }

    /// <summary>
    /// Callback khi con trỏ chuột rời khỏi ô xúc xắc: ẩn/đặt lại thanh Tooltip.
    /// </summary>
    /// <param name="eventData">Dữ liệu con trỏ chuột.</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (combatManager != null)
        {
            combatManager.HideTooltip();
        }
    }

    /// <summary>
    /// Callback khi người chơi click vào ô xúc xắc:
    /// nếu là Click chuột phải hoặc Double-Click chuột trái thì kích hoạt dùng ngay kỹ năng của viên xúc xắc này.
    /// </summary>
    /// <param name="eventData">Dữ liệu sự kiện click chuột (nút bấm và số lần click).</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (combatManager == null) return;

        // Click chuột phải hoặc Double-Click chuột trái -> kích hoạt dùng ngay kỹ năng của viên xúc xắc này!
        if (eventData.button == PointerEventData.InputButton.Right || eventData.clickCount >= 2)
        {
            combatManager.UseDiceSlotImmediately(slotIndex);
        }
    }
}