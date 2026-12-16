using TMPro; // Cung cấp TextMeshProUGUI và TextAlignmentOptions không cần Reflection
using UnityEngine; // Cung cấp GameObject, Transform, RectTransform, Camera, AudioListener, Color, Vector2
using UnityEngine.UI; // Cung cấp Image, Outline, Button
using UnityEngine.EventSystems; // Cung cấp EventSystem và StandaloneInputModule

public partial class StageMapController
{
    // =========================================================================
    // 6. UI HELPERS & KHỞI TẠO HỆ THỐNG CƠ BẢN
    // =========================================================================

    /// <summary>
    /// Tạo một Panel dạng thẻ/viên thuốc (Pill Panel) có nền màu, viền Outline và tắt raycastTarget.
    /// </summary>
    private GameObject CreatePillPanel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor)
    {
        RectTransform rt = UIBuilder.CreatePanel(parent, name, bgColor, size, anchoredPos, raycastTarget: false);
        UIBuilder.EnsureOutline(rt.gameObject, outlineColor, new Vector2(1.5f, -1.5f));
        return rt.gameObject;
    }

    /// <summary>
    /// Tạo một nút bấm mang phong cách Dark Fantasy gồm nền Image, viền Outline dày 2px, Button và nhãn TextMeshProUGUI bên trong.
    /// </summary>
    private Button CreateStyledButton(
        Transform parent,
        string name,
        string caption,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        Color textColor,
        float fontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.color = bgColor;

        UIBuilder.EnsureOutline(go, outlineColor, new Vector2(2f, -2f));

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        CreateTMPChild(
            go.transform,
            "Label",
            caption,
            Vector2.zero,
            size - new Vector2(12f, 6f),
            fontSize,
            textColor);

        return btn;
    }

    /// <summary>
    /// Tạo đối tượng văn bản TextMeshProUGUI con tại vị trí và kích thước cho trước.
    /// </summary>
    private TextMeshProUGUI CreateTMPChild(
        Transform parent,
        string name,
        string text,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize,
        Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, text, fontSize, color, align);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return tmp;
    }

    /// <summary>
    /// Cập nhật nhanh nội dung nhãn chữ con TextMeshProUGUI bên trong một Button.
    /// </summary>
    private void UpdateButtonText(Button btn, string text)
    {
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        SetTMPText(tmp, text);
    }

    /// <summary>
    /// Gán an toàn chuỗi văn bản cho TextMeshProUGUI nếu tham chiếu khác null.
    /// </summary>
    private static void SetTMPText(TextMeshProUGUI tmpComp, string value)
    {
        if (tmpComp != null) tmpComp.text = value;
    }

    /// <summary>
    /// Chuyển tiếp nhanh tới UIBuilder.FullFill để kéo giãn RectTransform phủ toàn bộ cha.
    /// </summary>
    private static void FullFill(RectTransform rt) => UIBuilder.FullFill(rt);

    /// <summary>
    /// Đảm bảo Scene StageMap luôn có Camera chính (kèm AudioListener) và EventSystem
    /// để UI hoạt động đúng kể cả khi chạy độc lập Scene này.
    /// </summary>
    private static void EnsureCameraAndEventSystem()
    {
        if (FindAnyObjectByType<Camera>() == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.03f, 0.06f, 1f);
            cam.orthographic = true;
            cam.depth = -1;
            camGo.AddComponent<AudioListener>();
        }

        EventSystem es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            es = esGo.AddComponent<EventSystem>();
            System.Type inputSysModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysModule != null)
            {
                Component mod = esGo.AddComponent(inputSysModule);
                inputSysModule.GetMethod("AssignDefaultActions")?.Invoke(mod, null);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }
    }
}
