using TMPro; // Cung cấp TextMeshProUGUI, TextAlignmentOptions và FontStyles
using UnityEngine; // Cung cấp Transform, Vector2, Color, RectTransform của Unity
using UnityEngine.UI; // Cung cấp thành phần Button của hệ thống Unity UI

/// <summary>
/// Lớp tĩnh nội bộ cung cấp các hàm tiện ích khởi tạo nhanh thành phần UI (nhãn chữ, nút bấm)
/// dùng chung cho giao diện Lò Rèn (Forge) thông qua <see cref="UIBuilder"/>.
/// </summary>
internal static class ForgeWidgets
{
    /// <summary>
    /// Tạo một đối tượng <see cref="TextMeshProUGUI"/> căn giữa, không chặn raycast, với vị trí và kích thước chỉ định.
    /// </summary>
    /// <param name="parent">Transform cha chứa đối tượng văn bản.</param>
    /// <param name="name">Tên GameObject của nhãn văn bản.</param>
    /// <param name="pos">Tọa độ neo (anchoredPosition) tương đối so với cha.</param>
    /// <param name="size">Kích thước khung chữ (sizeDelta).</param>
    /// <param name="fontSize">Cỡ chữ hiển thị.</param>
    /// <param name="color">Màu chữ.</param>
    /// <returns>Thành phần <see cref="TextMeshProUGUI"/> vừa được khởi tạo.</returns>
    internal static TextMeshProUGUI CreateTMP(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        // Khởi tạo TMP rỗng thông qua UIBuilder với căn giữa và tắt raycastTarget
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, "", fontSize, color, TextAlignmentOptions.Center, FontStyles.Normal, false);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }

    /// <summary>
    /// Tạo một nút bấm (<see cref="Button"/>) có màu nền, viền outline và nhãn chữ căn giữa ở bên trong.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút bấm.</param>
    /// <param name="name">Tên GameObject của nút bấm.</param>
    /// <param name="pos">Tọa độ neo (anchoredPosition) của nút.</param>
    /// <param name="size">Kích thước rộng × cao của nút.</param>
    /// <param name="bgColor">Màu nền của nút.</param>
    /// <param name="outlineColor">Màu viền Outline của nút.</param>
    /// <param name="labelTmp">Tham số đầu ra trả về thành phần <see cref="TextMeshProUGUI"/> của nhãn trên nút.</param>
    /// <returns>Thành phần <see cref="Button"/> vừa được khởi tạo.</returns>
    internal static Button CreateSimpleButton(
        Transform parent,
        string name,
        Vector2 pos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        out TextMeshProUGUI labelTmp)
    {
        // Tạo nút cơ bản qua UIBuilder với chữ trắng cỡ 13.5
        Button btn = UIBuilder.CreateButton(parent, name, "", pos, size, bgColor, outlineColor, Color.white, 13.5f, null, out labelTmp);
        // Căn chỉnh lại RectTransform của nhãn chữ nằm chính giữa nút và chừa lề trong (padding)
        RectTransform lrt = labelTmp.rectTransform;
        lrt.anchorMin = new Vector2(0.5f, 0.5f);
        lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = size - new Vector2(10f, 6f);
        return btn;
    }
}