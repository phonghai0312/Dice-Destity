using System.Collections.Generic; // Cung cấp kiểu List<T> để lưu danh sách các đường gấp khúc tia sét
using UnityEngine; // Cung cấp Vector2, Color, Mathf
using UnityEngine.UI; // Cung cấp lớp cơ sở MaskableGraphic và VertexHelper để tự dựng lưới UI (Mesh)

/// <summary>
/// Cấu trúc dữ liệu mô tả một đường gấp khúc (polyline) đại diện cho một tia sét hoặc tia lóe sáng.
/// </summary>
internal sealed class BoltPolyline
{
    /// <summary>
    /// Mảng các điểm tọa độ 2D (trong không gian cục bộ của Canvas) tạo nên trục giữa của tia sét.
    /// </summary>
    public Vector2[] points;

    /// <summary>
    /// Mảng nửa bề rộng (half-width) tương ứng tại từng điểm trong <see cref="points"/> để tạo độ dày biến thiên.
    /// </summary>
    public float[] halfWidths;

    /// <summary>
    /// Hệ số cường độ sáng của tia sét (ảnh hưởng trực tiếp tới độ đục alpha khi vẽ).
    /// </summary>
    public float intensity = 1f;
}

/// <summary>
/// Custom UI Graphic vẽ trực tiếp lưới đa giác tia sét sắc nét ở mọi độ phân giải,
/// tự nội suy dải màu mềm từ lõi trắng -&gt; vàng kim -&gt; quầng sáng hổ phách.
/// </summary>
internal sealed class AnimeLightningGraphic : MaskableGraphic
{
    /// <summary>
    /// Danh sách các đường tia sét sẽ được dựng lưới và hiển thị trong khung hình hiện tại.
    /// </summary>
    public readonly List<BoltPolyline> Polylines = new List<BoltPolyline>();

    /// <summary>
    /// Độ trong suốt tổng thể (0..1) áp dụng lên toàn bộ các lớp tia sét.
    /// </summary>
    public float MasterAlpha = 1f;

    /// <summary>
    /// Màu lõi trong cùng của tia sét (mặc định trắng ngà chói lòa).
    /// </summary>
    public Color CoreColor = new Color(1f, 0.99f, 0.90f, 1f);

    /// <summary>
    /// Màu thân giữa của tia sét (mặc định vàng kim rực rỡ).
    /// </summary>
    public Color MidGoldColor = new Color(1f, 0.84f, 0.08f, 1f);

    /// <summary>
    /// Màu quầng hào quang phát sáng bên ngoài tia sét (mặc định cam hổ phách).
    /// </summary>
    public Color OuterGlowColor = new Color(1f, 0.52f, 0.02f, 0.68f);

    /// <summary>
    /// Bộ đệm tạm lưu vector pháp tuyến miter tại từng đỉnh nhằm tránh cấp phát bộ nhớ lặp lại mỗi frame.
    /// </summary>
    private Vector2[] scratchNormals = new Vector2[32];

    /// <summary>
    /// Bộ đệm tạm lưu hệ số kéo giãn bề rộng góc gấp (miter scale) tại từng đỉnh.
    /// </summary>
    private float[] scratchScales = new float[32];

    /// <summary>
    /// Đảm bảo hai mảng bộ đệm tạm đủ sức chứa tối thiểu <paramref name="n"/> phần tử
    /// (mở rộng theo lũy thừa của 2 để giảm số lần cấp phát).
    /// </summary>
    /// <param name="n">Số lượng điểm tối thiểu cần chứa.</param>
    private void EnsureScratchCapacity(int n)
    {
        if (scratchNormals.Length < n)
        {
            int cap = Mathf.NextPowerOfTwo(n);
            scratchNormals = new Vector2[cap];
            scratchScales = new float[cap];
        }
    }

    /// <summary>
    /// Ghi đè phương thức dựng lưới của Unity UI để vẽ lần lượt 3 lớp chồng lên nhau cho mọi tia sét:
    /// Lớp 1 (Quầng sáng mềm) -&gt; Lớp 2 (Thân vàng sắc cạnh) -&gt; Lớp 3 (Lõi trắng chói).
    /// </summary>
    /// <param name="vh">Trình trợ giúp thêm đỉnh (vertex) và tam giác (triangle) vào Mesh UI.</param>
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        // Bỏ qua dựng lưới nếu gần như trong suốt hoàn toàn hoặc không có tia sét nào
        if (MasterAlpha <= 0.005f || Polylines.Count == 0) return;

        // Lớp 1: Quầng hào quang vàng cam lan rộng (mép ngoài alpha = 0)
        for (int i = 0; i < Polylines.Count; i++)
        {
            BoltPolyline poly = Polylines[i];
            if (poly == null || poly.points == null || poly.points.Length < 2) continue;
            Color centerGlow = OuterGlowColor;
            centerGlow.a *= MasterAlpha * poly.intensity;
            Color edgeZero = new Color(OuterGlowColor.r, OuterGlowColor.g, OuterGlowColor.b, 0f);
            AddFeatheredRibbon(vh, poly.points, poly.halfWidths, 3.2f, centerGlow, edgeZero);
        }

        // Lớp 2: Thân tia sét Vàng Sấm Sét sắc cạnh
        for (int i = 0; i < Polylines.Count; i++)
        {
            BoltPolyline poly = Polylines[i];
            if (poly == null || poly.points == null || poly.points.Length < 2) continue;
            Color bodyCol = MidGoldColor;
            bodyCol.a *= MasterAlpha * Mathf.Clamp01(poly.intensity * 1.1f);
            Color bodyEdge = new Color(MidGoldColor.r, MidGoldColor.g, MidGoldColor.b, 0f);
            AddSolidCoreWithSoftEdge(vh, poly.points, poly.halfWidths, 1.0f, 1.38f, bodyCol, bodyEdge);
        }

        // Lớp 3: Lõi trắng ngà chói lòa ở tâm tia sét
        for (int i = 0; i < Polylines.Count; i++)
        {
            BoltPolyline poly = Polylines[i];
            if (poly == null || poly.points == null || poly.points.Length < 2) continue;
            Color coreCol = CoreColor;
            coreCol.a *= MasterAlpha * Mathf.Clamp01(poly.intensity * 1.15f);
            Color coreEdge = new Color(MidGoldColor.r, MidGoldColor.g, MidGoldColor.b, 0f);
            AddSolidCoreWithSoftEdge(vh, poly.points, poly.halfWidths, 0.42f, 0.70f, coreCol, coreEdge);
        }
    }

    /// <summary>
    /// Tính toán vector pháp tuyến trung bình (miter normal) và hệ số bù bề rộng tại từng điểm gấp khúc
    /// của đường polyline để dải lưới không bị thắt cổ chai hoặc nhọn quá mức ở góc gập.
    /// </summary>
    /// <param name="pts">Mảng các điểm trên đường polyline.</param>
    /// <param name="outNormals">Mảng đầu ra chứa vector pháp tuyến đơn vị tại từng điểm.</param>
    /// <param name="outScales">Mảng đầu ra chứa hệ số nhân bề rộng miter (giới hạn trong [1.0, 1.85]).</param>
    private static void ComputeMiterNormals(Vector2[] pts, Vector2[] outNormals, float[] outScales)
    {
        int n = pts.Length;
        for (int i = 0; i < n; i++)
        {
            // Pháp tuyến đoạn trước (nPrev) và đoạn sau (nNext)
            Vector2 nPrev = Vector2.zero;
            Vector2 nNext = Vector2.zero;

            if (i > 0)
            {
                Vector2 d = pts[i] - pts[i - 1];
                if (d.sqrMagnitude > 0.0001f)
                {
                    d.Normalize();
                    // Xoay 90 độ ngược chiều kim đồng hồ để lấy pháp tuyến
                    nPrev = new Vector2(-d.y, d.x);
                }
            }

            if (i < n - 1)
            {
                Vector2 d = pts[i + 1] - pts[i];
                if (d.sqrMagnitude > 0.0001f)
                {
                    d.Normalize();
                    nNext = new Vector2(-d.y, d.x);
                }
            }

            if (i == 0)
            {
                // Điểm đầu tiên: dùng pháp tuyến của đoạn kế tiếp
                outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                outScales[i] = 1f;
            }
            else if (i == n - 1)
            {
                // Điểm cuối cùng: dùng pháp tuyến của đoạn liền trước
                outNormals[i] = nPrev.sqrMagnitude > 0.001f ? nPrev : Vector2.up;
                outScales[i] = 1f;
            }
            else
            {
                // Điểm gấp khúc ở giữa: lấy phân giác (tổng 2 pháp tuyến) và tính hệ số bù góc
                Vector2 sum = nPrev + nNext;
                if (sum.sqrMagnitude < 0.001f)
                {
                    // Trường hợp gập ngược 180 độ: rơi về pháp tuyến đoạn sau
                    outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                    outScales[i] = 1f;
                }
                else
                {
                    sum.Normalize();
                    outNormals[i] = sum;
                    // Kẹp tích vô hướng tối thiểu 0.38 và kẹp miter scale tối đa 1.85 để tránh gai nhọn
                    float dot = Mathf.Max(0.38f, Vector2.Dot(sum, nNext));
                    outScales[i] = Mathf.Clamp(1f / dot, 1f, 1.85f);
                }
            }
        }
    }

    /// <summary>
    /// Thêm một dải lưới mềm (3 đỉnh trên mỗi mặt cắt: mép trái - tâm - mép phải),
    /// màu đậm ở tâm và mờ dần về <paramref name="outerColor"/> ở hai mép để tạo quầng hào quang.
    /// </summary>
    /// <param name="vh">VertexHelper đích để thêm đỉnh và tam giác.</param>
    /// <param name="pts">Mảng các điểm trục giữa.</param>
    /// <param name="halfWidths">Mảng nửa bề rộng cơ sở tại từng điểm.</param>
    /// <param name="widthScale">Hệ số phóng đại bề rộng cho lớp quầng sáng.</param>
    /// <param name="centerColor">Màu ở trục giữa dải sáng.</param>
    /// <param name="outerColor">Màu ở hai mép ngoài cùng (thường có alpha = 0).</param>
    private void AddFeatheredRibbon(
        VertexHelper vh,
        Vector2[] pts,
        float[] halfWidths,
        float widthScale,
        Color centerColor,
        Color outerColor)
    {
        int n = pts.Length;
        EnsureScratchCapacity(n);
        ComputeMiterNormals(pts, scratchNormals, scratchScales);

        // Chỉ số đỉnh bắt đầu của dải lưới mới trong VertexHelper
        int baseIdx = vh.currentVertCount;
        for (int i = 0; i < n; i++)
        {
            float hw = halfWidths[i] * widthScale * scratchScales[i];
            Vector2 offset = scratchNormals[i] * hw;

            // Thêm 3 đỉnh theo mặt cắt ngang: mép ngoài trái -> tâm -> mép ngoài phải
            vh.AddVert(pts[i] - offset, outerColor, Vector2.zero);
            vh.AddVert(pts[i], centerColor, Vector2.zero);
            vh.AddVert(pts[i] + offset, outerColor, Vector2.zero);
        }

        // Nối từng cặp mặt cắt liên tiếp thành 4 tam giác (2 hình tứ giác hai bên trục tâm)
        for (int i = 0; i < n - 1; i++)
        {
            int r0 = baseIdx + i * 3;
            int r1 = baseIdx + (i + 1) * 3;

            vh.AddTriangle(r0, r0 + 1, r1 + 1);
            vh.AddTriangle(r0, r1 + 1, r1);

            vh.AddTriangle(r0 + 1, r0 + 2, r1 + 2);
            vh.AddTriangle(r0 + 1, r1 + 2, r1 + 1);
        }
    }

    /// <summary>
    /// Thêm một dải lưới có lõi đặc sắc nét và viền chống răng cưa mềm (4 đỉnh trên mỗi mặt cắt:
    /// mép ngoài trái - mép lõi trái - mép lõi phải - mép ngoài phải).
    /// </summary>
    /// <param name="vh">VertexHelper đích để thêm đỉnh và tam giác.</param>
    /// <param name="pts">Mảng các điểm trục giữa.</param>
    /// <param name="halfWidths">Mảng nửa bề rộng cơ sở tại từng điểm.</param>
    /// <param name="innerScale">Hệ số bề rộng cho phần lõi đặc màu đồng nhất.</param>
    /// <param name="outerScale">Hệ số bề rộng cho phần viền ngoài mờ dần.</param>
    /// <param name="innerColor">Màu của phần lõi đặc.</param>
    /// <param name="outerColor">Màu ở mép ngoài cùng để khử răng cưa.</param>
    private void AddSolidCoreWithSoftEdge(
        VertexHelper vh,
        Vector2[] pts,
        float[] halfWidths,
        float innerScale,
        float outerScale,
        Color innerColor,
        Color outerColor)
    {
        int n = pts.Length;
        EnsureScratchCapacity(n);
        ComputeMiterNormals(pts, scratchNormals, scratchScales);

        int baseIdx = vh.currentVertCount;
        for (int i = 0; i < n; i++)
        {
            float s = scratchScales[i];
            Vector2 nrm = scratchNormals[i];
            float hwInner = halfWidths[i] * innerScale * s;
            float hwOuter = halfWidths[i] * outerScale * s;

            // Thêm 4 đỉnh theo mặt cắt ngang: ngoài trái -> lõi trái -> lõi phải -> ngoài phải
            vh.AddVert(pts[i] - nrm * hwOuter, outerColor, Vector2.zero);
            vh.AddVert(pts[i] - nrm * hwInner, innerColor, Vector2.zero);
            vh.AddVert(pts[i] + nrm * hwInner, innerColor, Vector2.zero);
            vh.AddVert(pts[i] + nrm * hwOuter, outerColor, Vector2.zero);
        }

        // Nối từng cặp mặt cắt liên tiếp thành 6 tam giác (viền trái, lõi giữa, viền phải)
        for (int i = 0; i < n - 1; i++)
        {
            int r0 = baseIdx + i * 4;
            int r1 = baseIdx + (i + 1) * 4;

            vh.AddTriangle(r0, r0 + 1, r1 + 1);
            vh.AddTriangle(r0, r1 + 1, r1);

            vh.AddTriangle(r0 + 1, r0 + 2, r1 + 2);
            vh.AddTriangle(r0 + 1, r1 + 2, r1 + 1);

            vh.AddTriangle(r0 + 2, r0 + 3, r1 + 3);
            vh.AddTriangle(r0 + 2, r1 + 3, r1 + 2);
        }
    }
}
