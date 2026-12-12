using UnityEngine; // Thư viện lõi của Unity (Sprite, Texture2D, Color, Mathf, Vector2, Rect, HideFlags)

/// <summary>
/// Lớp tĩnh sinh tự động các Sprite UI cơ bản bằng thuật toán (procedural) tại runtime
/// như hình vuông trắng, vòng tròn mềm, vòng tròn sắc nét, nhẫn sáng, vết chém, khiên và bánh răng,
/// kèm cơ chế cache để tái sử dụng hiệu quả mà không cần file ảnh rời.
/// </summary>
public static class ProceduralUISprites
{
    /// <summary>Bộ nhớ đệm cho Sprite hình vuông màu trắng đặc 4x4, kiểu Sprite.</summary>
    private static Sprite cachedWhiteSprite;

    /// <summary>Bộ nhớ đệm cho Sprite hình tròn viền mờ mềm (falloff bậc 2), kiểu Sprite.</summary>
    private static Sprite cachedSoftCircleSprite;

    /// <summary>Bộ nhớ đệm cho Sprite hình bầu dục/tròn mờ dùng cho bóng đổ mềm (falloff mũ 1.8), kiểu Sprite.</summary>
    private static Sprite cachedSoftOvalSprite;

    /// <summary>Bộ nhớ đệm cho Sprite hình vòng nhẫn phát sáng, kiểu Sprite.</summary>
    private static Sprite cachedRingSprite;

    /// <summary>Bộ nhớ đệm cho Sprite vệt chém cong (slash), kiểu Sprite.</summary>
    private static Sprite cachedSlashSprite;

    /// <summary>Bộ nhớ đệm cho Sprite biểu tượng tấm khiên (shield), kiểu Sprite.</summary>
    private static Sprite cachedShieldSprite;

    /// <summary>Bộ nhớ đệm cho Sprite hình tròn cạnh sắc nét có khử răng cưa nhẹ, kiểu Sprite.</summary>
    private static Sprite cachedSharpCircleSprite;

    /// <summary>Bộ nhớ đệm cho Sprite biểu tượng bánh răng 8 răng (dùng cho nút Cài đặt), kiểu Sprite.</summary>
    private static Sprite cachedGearSprite;

    /// <summary>
    /// Xóa toàn bộ các biến cache tĩnh khi Unity khởi tạo lại subsystem (hỗ trợ Domain Reload tắt trong Editor).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCaches()
    {
        // Đặt tất cả tham chiếu Sprite cache về null để sinh mới sạch sẽ ở phiên chạy kế tiếp
        cachedWhiteSprite = null;
        cachedSoftCircleSprite = null;
        cachedSoftOvalSprite = null;
        cachedRingSprite = null;
        cachedSlashSprite = null;
        cachedShieldSprite = null;
        cachedSharpCircleSprite = null;
        cachedGearSprite = null;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite ô vuông màu trắng đặc 4x4 (dùng làm nền thanh tiến trình, vạch kẻ hoặc phủ màu).
    /// </summary>
    /// <returns>Sprite màu trắng đặc đã được cache.</returns>
    public static Sprite GetWhiteSprite()
    {
        if (cachedWhiteSprite != null) return cachedWhiteSprite;

        // Tạo texture 4x4 và tô toàn bộ pixel bằng màu trắng tuyệt đối
        Texture2D tex = CreateTexture(4, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        cachedWhiteSprite = CreateSprite(tex);
        return cachedWhiteSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite hình tròn phát sáng mờ dần từ tâm ra biên (độ mờ giảm theo bình phương khoảng cách).
    /// </summary>
    /// <returns>Sprite hình tròn mềm 64x64 đã được cache.</returns>
    public static Sprite GetSoftCircleSprite()
    {
        if (cachedSoftCircleSprite != null) return cachedSoftCircleSprite;

        // Độ phân giải texture vuông 64x64
        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                // Chuẩn hóa tọa độ pixel về đoạn [-1, 1] và tính khoảng cách tới tâm
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                // Tính độ trong suốt alpha giảm mượt về 0 ở rìa tròn (alpha^2)
                float alpha = Mathf.Clamp01(1f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }
        tex.Apply();
        cachedSoftCircleSprite = CreateSprite(tex);
        return cachedSoftCircleSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite tròn/oval mờ có độ suy giảm alpha theo lũy thừa 1.8 (phù hợp vẽ bóng đổ dưới chân).
    /// </summary>
    /// <returns>Sprite hình mờ mềm 64x64 đã được cache.</returns>
    public static Sprite GetSoftOvalSprite()
    {
        if (cachedSoftOvalSprite != null) return cachedSoftOvalSprite;

        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                // Quy đổi tọa độ pixel sang hệ chuẩn hóa [-1, 1] và tính khoảng cách tâm
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                // Suy giảm alpha bằng hàm mũ 1.8 để vùng giữa đậm hơn một chút so với SoftCircle
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = Mathf.Pow(alpha, 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedSoftOvalSprite = CreateSprite(tex);
        return cachedSoftOvalSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite hình tròn viền sắc nét (có vùng chuyển tiếp khử răng cưa mảnh ở mép).
    /// </summary>
    /// <returns>Sprite hình tròn sắc nét 64x64 đã được cache.</returns>
    public static Sprite GetSharpCircleSprite()
    {
        if (cachedSharpCircleSprite != null) return cachedSharpCircleSprite;

        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        // Tâm hình tròn và bán kính tính theo đơn vị pixel
        float center = (res - 1) * 0.5f;
        float radius = res * 0.46f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                // Tính khoảng cách từ pixel đến tâm và làm mịn nhẹ viền trong khoảng ~1.25px
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01((radius - dist) * 0.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedSharpCircleSprite = CreateSprite(tex);
        return cachedSharpCircleSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite vòng nhẫn tròn phát sáng (đậm nhất ở bán kính chuẩn hóa 0.72).
    /// </summary>
    /// <returns>Sprite vòng nhẫn 64x64 đã được cache.</returns>
    public static Sprite GetRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;

        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                // Chuẩn hóa tọa độ và tính độ lệch so với bán kính vòng nhẫn 0.72 (độ dày 0.18)
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.72f) / 0.18f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }
        tex.Apply();
        cachedRingSprite = CreateSprite(tex);
        return cachedRingSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite vệt chém hình cung parabol thuôn nhọn dần về hai đầu (dùng cho hiệu ứng tấn công).
    /// </summary>
    /// <returns>Sprite vệt chém 64x64 đã được cache.</returns>
    public static Sprite GetSlashSprite()
    {
        if (cachedSlashSprite != null) return cachedSlashSprite;

        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                // Tính khoảng cách theo trục Y tới đường cong parabol và hệ số thuôn nhọn ở hai mép X
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                float arcDist = Mathf.Abs(ny - (-0.28f * nx * nx + 0.1f));
                float taper = Mathf.Clamp01(1f - Mathf.Abs(nx));
                float alpha = Mathf.Clamp01(1f - arcDist / (0.16f * taper + 0.02f)) * taper;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedSlashSprite = CreateSprite(tex);
        return cachedSlashSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite hình tấm khiên có phần viền đậm và phần ruột bán trong suốt (dùng cho hiệu ứng giáp).
    /// </summary>
    /// <returns>Sprite tấm khiên 64x64 đã được cache.</returns>
    public static Sprite GetShieldSprite()
    {
        if (cachedShieldSprite != null) return cachedShieldSprite;

        const int res = 64;
        Texture2D tex = CreateTexture(res, res);
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (x / (float)(res - 1)) * 2f - 1f;
                float ny = (y / (float)(res - 1)) * 2f - 1f;
                // Nửa trên khiên thẳng rộng 0.68, nửa dưới thu hẹp dần về đáy tạo mũi nhọn
                float shieldWidth = ny > 0f ? 0.68f : Mathf.Lerp(0.05f, 0.68f, (ny + 0.9f) / 0.9f);
                bool inside = Mathf.Abs(nx) <= shieldWidth && ny >= -0.88f && ny <= 0.78f;
                // Tính khoảng cách tới cạnh gần nhất để phân biệt phần viền sáng và phần ruột mờ
                float edgeDist = Mathf.Min(shieldWidth - Mathf.Abs(nx), Mathf.Min(0.78f - ny, ny + 0.88f));
                float alpha = inside ? (edgeDist < 0.12f ? 0.95f : 0.42f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedShieldSprite = CreateSprite(tex);
        return cachedShieldSprite;
    }

    /// <summary>
    /// Lấy hoặc tạo mới Sprite biểu tượng bánh răng cơ khí 8 răng có lỗ tròn ở tâm (dùng cho nút Cài đặt).
    /// </summary>
    /// <returns>Sprite bánh răng 64x64 đã được cache.</returns>
    public static Sprite GetGearSprite()
    {
        if (cachedGearSprite != null) return cachedGearSprite;

        const int size = 64;
        Texture2D tex = CreateTexture(size, size);
        // Tọa độ tâm và bán kính tối đa của bánh răng
        float cx = (size - 1) * 0.5f;
        float cy = (size - 1) * 0.5f;
        float maxR = size * 0.46f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Chuyển sang tọa độ cực (bán kính r và góc angle) để tạo 8 răng đều quanh chu vi
                float dx = (x - cx) / maxR;
                float dy = (y - cy) / maxR;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                // Sóng cos tần số 8 quyết định vùng nhô răng (outerR = 1.0) hay hõm răng (0.76)
                float toothWave = Mathf.Cos(angle * 8f);
                float outerR = toothWave > 0.15f ? 1.0f : 0.76f;
                bool insideOuter = r <= outerR;
                bool outsideHole = r >= 0.34f;
                // Chỉ tô trắng phần thân nằm giữa lỗ tâm và đường biên răng
                float alpha = (insideOuter && outsideHole) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedGearSprite = CreateSprite(tex);
        return cachedGearSprite;
    }

    /// <summary>
    /// Khởi tạo đối tượng Texture2D chuẩn RGBA32 với bộ lọc Bilinear, chế độ Clamp và không lưu vào Scene.
    /// </summary>
    /// <param name="width">Chiều rộng texture theo pixel.</param>
    /// <param name="height">Chiều cao texture theo pixel.</param>
    /// <returns>Texture2D mới tạo sẵn sàng ghi pixel.</returns>
    private static Texture2D CreateTexture(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        return tex;
    }

    /// <summary>
    /// Tạo một Sprite từ Texture2D đã vẽ xong với tâm pivot nằm chính giữa (0.5, 0.5).
    /// </summary>
    /// <param name="tex">Texture2D nguồn dùng để tạo Sprite.</param>
    /// <returns>Sprite mới tạo với cờ HideAndDontSave.</returns>
    private static Sprite CreateSprite(Texture2D tex)
    {
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
