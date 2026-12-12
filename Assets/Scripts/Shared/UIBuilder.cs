using TMPro; // Thư viện TextMeshPro hỗ trợ hiển thị văn bản UI sắc nét (TextMeshProUGUI, căn lề, kiểu chữ)
using UnityEngine; // Thư viện lõi của Unity (GameObject, Transform, RectTransform, Color, Vector2, Object)
using UnityEngine.Events; // Thư viện sự kiện Unity (UnityAction cho callback nút bấm)
using UnityEngine.UI; // Thư viện UI chuẩn của Unity (Canvas, Image, Button, Outline, ColorBlock)

/// <summary>
/// Lớp tiện ích tĩnh hỗ trợ khởi tạo và cấu hình nhanh các thành phần giao diện UI bằng code
/// (Canvas, Panel, TextMeshPro, Button, Modal Overlay, viền Outline).
/// </summary>
public static class UIBuilder
{
    /// <summary>
    /// Tìm kiếm Canvas gốc (Root Canvas) đang hoạt động trong Scene hiện tại.
    /// Ưu tiên Canvas ở chế độ ScreenSpaceOverlay, sau đó mới đến các Root Canvas khác.
    /// </summary>
    /// <returns>Canvas phù hợp nhất tìm được, hoặc null nếu trong Scene không có Canvas nào.</returns>
    public static Canvas FindRootCanvas()
    {
        // Lấy danh sách toàn bộ Canvas đang tồn tại trong Scene
        Canvas[] canvases = Object.FindObjectsByType<Canvas>();
        // Biến dự phòng lưu Root Canvas đầu tiên tìm thấy nếu không có ScreenSpaceOverlay
        Canvas fallback = null;
        foreach (Canvas c in canvases)
        {
            // Bỏ qua các Canvas null hoặc đang bị tắt
            if (c == null || !c.isActiveAndEnabled) continue;
            // Ưu tiên trả về ngay nếu là Root Canvas dạng ScreenSpaceOverlay
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.isRootCanvas)
                return c;
            // Ghi nhận Root Canvas dự phòng đầu tiên
            if (fallback == null && c.isRootCanvas)
                fallback = c;
        }
        // Trả về Canvas dự phòng, hoặc phần tử đầu tiên nếu mảng có dữ liệu
        return fallback ?? (canvases.Length > 0 ? canvases[0] : null);
    }

    /// <summary>
    /// Kéo giãn một RectTransform để lấp đầy toàn bộ không gian của đối tượng cha (stretch full).
    /// </summary>
    /// <param name="rt">RectTransform cần căn chỉnh lấp đầy.</param>
    public static void FullFill(RectTransform rt)
    {
        if (rt == null) return;
        // Đặt neo (anchor) từ góc dưới-trái (0,0) đến góc trên-phải (1,1) và xóa toàn bộ lề offset
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Đảm bảo GameObject có gắn component Outline và thiết lập màu sắc cùng độ dày viền.
    /// </summary>
    /// <param name="go">GameObject cần gắn hoặc cập nhật Outline.</param>
    /// <param name="color">Màu sắc của đường viền.</param>
    /// <param name="distance">Khoảng cách (độ lệch X, Y) tạo độ dày cho viền.</param>
    /// <returns>Component Outline đã được cấu hình, hoặc null nếu go bị null.</returns>
    public static Outline EnsureOutline(GameObject go, Color color, Vector2 distance)
    {
        if (go == null) return null;
        // Lấy component Outline sẵn có; nếu chưa có thì thêm mới
        Outline outline = go.GetComponent<Outline>();
        if (outline == null) outline = go.AddComponent<Outline>();
        // Cập nhật màu viền và khoảng cách viền
        outline.effectColor = color;
        outline.effectDistance = distance;
        return outline;
    }

    /// <summary>
    /// Tạo một Panel UI cơ bản gồm RectTransform và Image với màu nền, kích thước và vị trí tùy chọn.
    /// </summary>
    /// <param name="parent">Transform cha sẽ chứa Panel mới tạo.</param>
    /// <param name="name">Tên của GameObject Panel.</param>
    /// <param name="color">Màu nền của Image trên Panel.</param>
    /// <param name="size">Kích thước (width, height) tùy chọn; bỏ qua nếu null.</param>
    /// <param name="anchoredPos">Vị trí neo (anchoredPosition) tùy chọn; bỏ qua nếu null.</param>
    /// <param name="raycastTarget">Cho phép Panel chặn/nhận sự kiện chuột (raycast) hay không.</param>
    /// <returns>RectTransform của Panel vừa tạo.</returns>
    public static RectTransform CreatePanel(
        Transform parent,
        string name,
        Color color,
        Vector2? size = null,
        Vector2? anchoredPos = null,
        bool raycastTarget = false)
    {
        // Khởi tạo GameObject với RectTransform và Image, rồi gắn vào parent
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        // Áp dụng kích thước và vị trí nếu người gọi có truyền vào
        if (size.HasValue) rt.sizeDelta = size.Value;
        if (anchoredPos.HasValue) rt.anchoredPosition = anchoredPos.Value;

        // Cấu hình màu nền và trạng thái nhận raycast cho Image
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = raycastTarget;
        return rt;
    }

    /// <summary>
    /// Tạo một đối tượng văn bản TextMeshProUGUI mới và cấu hình đầy đủ thuộc tính hiển thị.
    /// </summary>
    /// <param name="parent">Transform cha chứa đối tượng văn bản.</param>
    /// <param name="name">Tên GameObject của văn bản.</param>
    /// <param name="text">Nội dung chuỗi cần hiển thị.</param>
    /// <param name="fontSize">Cỡ chữ (font size).</param>
    /// <param name="color">Màu chữ.</param>
    /// <param name="alignment">Cách căn lề văn bản (mặc định căn giữa).</param>
    /// <param name="fontStyle">Kiểu chữ như Normal, Bold, Italic (mặc định Normal).</param>
    /// <param name="raycastTarget">Có nhận sự kiện raycast chuột hay không (mặc định false).</param>
    /// <param name="enableWordWrapping">Cho phép tự động xuống dòng khi tràn khung hay không (mặc định true).</param>
    /// <returns>Component TextMeshProUGUI vừa tạo.</returns>
    public static TextMeshProUGUI CreateTMP(
        Transform parent,
        string name,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        FontStyles fontStyle = FontStyles.Normal,
        bool raycastTarget = false,
        bool enableWordWrapping = true)
    {
        // Tạo GameObject chứa RectTransform và TextMeshProUGUI rồi đặt làm con của parent
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        // Thiết lập nội dung, kích thước, màu sắc, căn lề, kiểu chữ và chế độ xuống dòng
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = fontStyle;
        tmp.raycastTarget = raycastTarget;
        tmp.textWrappingMode = enableWordWrapping ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return tmp;
    }

    /// <summary>
    /// Tạo một nút bấm UI hoàn chỉnh có nền Image, viền Outline, hiệu ứng chuyển màu khi di chuột/nhấn,
    /// sự kiện onClick và nhãn chữ TextMeshProUGUI nằm bên trong.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút bấm.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="label">Chuỗi chữ hiển thị trên nút.</param>
    /// <param name="pos">Vị trí neo (anchoredPosition) của nút.</param>
    /// <param name="size">Kích thước (width, height) của nút.</param>
    /// <param name="bgColor">Màu nền của nút.</param>
    /// <param name="outlineColor">Màu viền bao quanh nút.</param>
    /// <param name="textColor">Màu chữ của nhãn bên trong nút.</param>
    /// <param name="fontSize">Cỡ chữ của nhãn.</param>
    /// <param name="onClick">Hàm callback thực thi khi người chơi nhấn nút (có thể null).</param>
    /// <param name="labelTmp">Tham số đầu ra trả về component TextMeshProUGUI của nhãn nút.</param>
    /// <returns>Component Button vừa được tạo.</returns>
    public static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 pos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        Color textColor,
        float fontSize,
        UnityAction onClick,
        out TextMeshProUGUI labelTmp)
    {
        // Khởi tạo GameObject nút gồm đầy đủ Image, Outline và Button
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        go.transform.SetParent(parent, false);

        // Đặt vị trí và kích thước nút
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        // Thiết lập màu nền cho nút
        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        // Thiết lập màu và độ dày viền Outline
        Outline ol = go.GetComponent<Outline>();
        ol.effectColor = outlineColor;
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        // Cấu hình bảng màu trạng thái (bình thường, hover sáng hơn, nhấn tối hơn) cho Button
        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;

        // Đăng ký sự kiện click nếu có callback truyền vào
        if (onClick != null)
            btn.onClick.AddListener(onClick);

        // Tạo nhãn chữ đậm nằm giữa nút và chừa đệm lề nhẹ 6px ngang, 3px dọc
        labelTmp = CreateTMP(go.transform, "Label", label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
        RectTransform lrt = labelTmp.rectTransform;
        FullFill(lrt);
        lrt.offsetMin = new Vector2(6f, 3f);
        lrt.offsetMax = new Vector2(-6f, -3f);
        return btn;
    }

    /// <summary>
    /// Tạo lớp phủ nền mờ toàn màn hình (Modal Overlay) dùng để làm tối nền phía sau hộp thoại
    /// và chặn thao tác nhấn chuột xuyên qua các phần tử UI bên dưới.
    /// </summary>
    /// <param name="parent">Transform cha (thường là Canvas) chứa lớp phủ.</param>
    /// <param name="name">Tên GameObject của lớp phủ.</param>
    /// <param name="backdropColor">Màu nền bán trong suốt của lớp phủ.</param>
    /// <returns>GameObject của lớp phủ Modal Overlay vừa tạo.</returns>
    public static GameObject CreateModalOverlay(Transform parent, string name, Color backdropColor)
    {
        // Tạo GameObject phủ toàn màn hình và bật raycastTarget để chặn click phía sau
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        FullFill(go.GetComponent<RectTransform>());
        Image img = go.GetComponent<Image>();
        img.color = backdropColor;
        img.raycastTarget = true;
        return go;
    }
}
