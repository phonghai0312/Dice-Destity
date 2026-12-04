using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// ForgeDraggableCard — Thành phần hỗ trợ Kéo-Thả (Drag & Drop) và Click chọn:
/// </summary>
public class ForgeDraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public enum CardLocation
    {
        Pool,
        DieSlot
    }

    public CardLocation location;
    public int poolIndex = -1;
    public int dieIndex = -1;
    public int slotIndex = -1;
    public DiceFaceData faceData;
    public bool isLockedSlot = false;

    [System.NonSerialized] public bool dropSuccessful = false;

    private Transform originalParent;
    private int originalSiblingIndex;
    private GameObject placeholder;
    private CanvasGroup canvasGroup;
    private Outline cardOutline;
    private Color defaultOutlineColor = Color.white;
    private RectTransform rectTransform;

    private static ForgeDraggableCard currentlyDraggedCard;
    public static ForgeDraggableCard CurrentlyDragged => currentlyDraggedCard;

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

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (location == CardLocation.DieSlot) return; // Chỉ kéo từ Pool
        if (faceData == null || faceData.skillKind == DiceSkillKind.Blank) return;

        currentlyDraggedCard = this;
        dropSuccessful = false;

        ForgeController controller = ForgeController.Instance;
        Canvas canvas = controller != null ? controller.RootCanvas : GetComponentInParent<Canvas>();
        if (canvas == null) return;

        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // Tạo 1 ô placeholder mờ giữ chỗ trong Grid Pool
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

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.94f;
        transform.localScale = Vector3.one * 1.06f;

        if (cardOutline != null)
        {
            cardOutline.effectColor = new Color(1f, 0.88f, 0.25f, 1f);
            cardOutline.effectDistance = new Vector2(3f, -3f);
        }

        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (currentlyDraggedCard != this) return;

        ForgeController controller = ForgeController.Instance;
        Canvas canvas = controller != null ? controller.RootCanvas : GetComponentInParent<Canvas>();
        if (canvas == null) return;

        RectTransform canvasRt = canvas.transform as RectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, eventData.position, canvas.worldCamera, out Vector2 localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (currentlyDraggedCard != this) return;

        // Cho dù thả thành công hay không, thẻ trong Pool luôn quay về vị trí ban đầu (vì thẻ trong pool không biến mất)
        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }

        transform.SetParent(originalParent, false);
        transform.SetSiblingIndex(originalSiblingIndex);
        transform.localScale = Vector3.one;

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }

        if (cardOutline != null)
        {
            cardOutline.effectColor = defaultOutlineColor;
            cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        currentlyDraggedCard = null;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (currentlyDraggedCard == null) return;
        ForgeController controller = ForgeController.Instance;
        if (controller == null) return;

        controller.HandleCardDrop(currentlyDraggedCard, this);
    }
}
