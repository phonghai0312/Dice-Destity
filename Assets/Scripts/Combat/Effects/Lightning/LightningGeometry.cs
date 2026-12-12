using System.Collections.Generic; // Cung cấp kiểu List<T> để lưu tập hợp các BoltPolyline được sinh ra
using UnityEngine; // Cung cấp Vector2 và Mathf để tính toán hình học 2D

/// <summary>
/// Lớp tĩnh nội bộ chuyên sinh hình học đường gấp khúc (<see cref="BoltPolyline"/>) cho hệ thống
/// hiệu ứng sấm sét và ánh mắt lóe sáng phong cách Anime trên giao diện UI.
/// </summary>
internal static class LightningGeometry
{
    /// <summary>
    /// Sinh tập hợp các tia hồ quang điện nhỏ bắn tung tóe xung quanh một điểm tâm (kèm một tia điện chạy ngang mặt đất)
    /// dùng cho pha tụ lực trước khi phóng sét.
    /// </summary>
    /// <param name="list">Danh sách đích để ghi các đường tia sét (sẽ được xóa sạch trước khi điền).</param>
    /// <param name="center">Tọa độ tâm nhân vật trong không gian cục bộ của Canvas.</param>
    /// <param name="chargeProgress">Tiến độ tụ lực [0..1] quyết định số lượng tia điện (từ 5 đến 9 tia).</param>
    /// <param name="seed">Hạt giống ngẫu nhiên để tạo mẫu giật điện khác nhau theo từng khung hình.</param>
    internal static void BuildChargeArcsAroundPoint(List<BoltPolyline> list, Vector2 center, float chargeProgress, int seed)
    {
        list.Clear();
        System.Random rng = new System.Random(seed);

        // Số tia hồ quang tăng dần theo tiến độ tụ lực
        int arcCount = 5 + Mathf.RoundToInt(chargeProgress * 4f);
        for (int a = 0; a < arcCount; a++)
        {
            // Chọn điểm xuất phát ngẫu nhiên trên vòng elip quanh thân nhân vật
            float startAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float radiusStart = Mathf.Lerp(25f, 95f, (float)rng.NextDouble());
            Vector2 p0 = center + new Vector2(Mathf.Cos(startAngle) * radiusStart, Mathf.Sin(startAngle) * radiusStart * 0.85f - 30f);

            // Phóng tia điện ra ngoài theo góc lệch ngẫu nhiên so với phương bán kính
            float arcLen = Mathf.Lerp(75f, 155f, (float)rng.NextDouble());
            float dirAngle = startAngle + Mathf.Lerp(-1.1f, 1.1f, (float)rng.NextDouble());
            Vector2 pEnd = p0 + new Vector2(Mathf.Cos(dirAngle) * arcLen, Mathf.Sin(dirAngle) * arcLen);

            list.Add(GenerateJaggedBolt(p0, pEnd, 6, 18f, 4.2f, 0.95f, rng));
        }

        // Thêm một tia sét chạy ngang dưới chân nhân vật tạo cảm giác tích điện mặt đất
        Vector2 groundL = center + new Vector2(-135f, -135f);
        Vector2 groundR = center + new Vector2(115f, -135f);
        list.Add(GenerateJaggedBolt(groundL, groundR, 8, 14f, 5.0f, 1.0f, rng));
    }

    /// <summary>
    /// Dựng toàn bộ đại cảnh tia sét Anime rẹt ngang bao gồm 6 lớp thành phần:
    /// đường kiếm ánh kim, tia sét chính, 2 tia sét phụ xoắn quanh, các nhánh sét phân tách,
    /// đường gió tốc độ (speedlines) và chùm sét nổ chữ X ngay trên thân mục tiêu.
    /// </summary>
    /// <param name="list">Danh sách đích nhận tất cả các <see cref="BoltPolyline"/> của khung hình.</param>
    /// <param name="startPt">Điểm bắt đầu vệt sét trên Canvas.</param>
    /// <param name="currentTip">Đầu mũi hiện tại của vệt sét (kéo dài dần theo tiến độ lướt).</param>
    /// <param name="enemyPt">Tọa độ trung tâm kẻ địch để kích nổ chùm sét khi cắt qua.</param>
    /// <param name="fullSpanReached">Đã lướt hết toàn bộ chiều dài quỹ đạo hay chưa.</param>
    /// <param name="impactExploded">Đã chạm mốc kích nổ sát thương cao trào hay chưa.</param>
    /// <param name="widthMultiplier">Hệ số nhân bề rộng tổng thể (phình to lúc nổ, thu nhỏ lúc tan biến).</param>
    /// <param name="seed">Hạt giống ngẫu nhiên cho khung hình hiện tại.</param>
    internal static void BuildHorizontalAnimeThunderScene(
        List<BoltPolyline> list,
        Vector2 startPt,
        Vector2 currentTip,
        Vector2 enemyPt,
        bool fullSpanReached,
        bool impactExploded,
        float widthMultiplier,
        int seed)
    {
        list.Clear();
        System.Random rng = new System.Random(seed);

        // Bỏ qua nếu đoạn lướt quá ngắn chưa đủ dựng hình
        float spanLen = Vector2.Distance(startPt, currentTip);
        if (spanLen < 20f) return;

        // 1. Đường kiếm chớp ánh kim thẳng tắp cắt xuyên qua trung tâm
        list.Add(CreateStraightSwordCutBeam(startPt, currentTip, 5.6f * widthMultiplier, 1.15f));

        // 2. Tia sét rồng chính (Main Heavy Golden Thunder Bolt) rẹt ngang từ đầu tới cuối
        BoltPolyline mainBolt = GenerateAnimeMainHorizontalBolt(startPt, currentTip, 18, 42f, 11.8f * widthMultiplier, rng);
        list.Add(mainBolt);

        // 3. Hai tia sét phụ xoắn quấn quanh đường lướt
        Vector2 coilOffsetUp = new Vector2(0f, 28f);
        Vector2 coilOffsetDown = new Vector2(0f, -26f);
        list.Add(GenerateAnimeMainHorizontalBolt(startPt + coilOffsetUp * 0.3f, currentTip - coilOffsetUp * 0.2f, 15, 52f, 5.8f * widthMultiplier, rng, 0.88f));
        list.Add(GenerateAnimeMainHorizontalBolt(startPt + coilOffsetDown * 0.3f, currentTip - coilOffsetDown * 0.2f, 14, 48f, 5.2f * widthMultiplier, rng, 0.84f));

        // 4. Các nhánh sét con phân tách sắc nhọn phóng ra từ các đốt gấp khúc của tia chính
        if (mainBolt.points != null && mainBolt.points.Length > 4)
        {
            Vector2 mainDir = (currentTip - startPt).normalized;
            for (int i = 2; i < mainBolt.points.Length - 2; i += 2)
            {
                if (rng.NextDouble() > 0.72) continue;

                // Tách nhánh cấp 1 từ đốt gấp khúc thứ i của tia chính
                Vector2 branchOrigin = mainBolt.points[i];
                float side = (rng.Next(0, 2) == 0) ? 1f : -1f;
                float angleDeg = side * Mathf.Lerp(22f, 54f, (float)rng.NextDouble());
                Vector2 branchDir = RotateVec(mainDir, angleDeg);
                float branchLen = Mathf.Lerp(95f, 225f, (float)rng.NextDouble());
                Vector2 branchEnd = branchOrigin + branchDir * branchLen;

                BoltPolyline branch = GenerateJaggedBolt(branchOrigin, branchEnd, 6, 18f, 4.6f * widthMultiplier, 0.85f, rng, taperFromThickToZero: true);
                list.Add(branch);

                // Xác suất 55% tách thêm nhánh con cấp 2 (twig) rẽ ngược phía từ nhánh cấp 1
                if (branch.points.Length > 3 && rng.NextDouble() < 0.55)
                {
                    Vector2 twigOrigin = branch.points[2];
                    Vector2 twigDir = RotateVec(branchDir, -side * Mathf.Lerp(24f, 42f, (float)rng.NextDouble()));
                    Vector2 twigEnd = twigOrigin + twigDir * Mathf.Lerp(45f, 95f, (float)rng.NextDouble());
                    list.Add(GenerateJaggedBolt(twigOrigin, twigEnd, 4, 10f, 2.6f * widthMultiplier, 0.75f, rng, taperFromThickToZero: true));
                }
            }
        }

        // 5. Các đường Speedlines lướt gió vàng kim song song
        const int speedLineCount = 7;
        for (int s = 0; s < speedLineCount; s++)
        {
            // Rải dọc theo trục Y nhưng chừa khoảng trống quanh trục giữa để không đè lên tia chính
            float yOff = Mathf.Lerp(-125f, 125f, (float)rng.NextDouble());
            if (Mathf.Abs(yOff) < 22f) yOff += (yOff >= 0f ? 28f : -28f);

            float t0 = Mathf.Lerp(0.0f, 0.55f, (float)rng.NextDouble());
            float lenFrac = Mathf.Lerp(0.18f, 0.42f, (float)rng.NextDouble());
            float t1 = Mathf.Min(1f, t0 + lenFrac);

            Vector2 slStart = Vector2.Lerp(startPt, currentTip, t0) + new Vector2(0f, yOff);
            Vector2 slEnd = Vector2.Lerp(startPt, currentTip, t1) + new Vector2(0f, yOff);
            list.Add(CreateStraightSwordCutBeam(slStart, slEnd, 2.2f * widthMultiplier, 0.65f));
        }

        // 6. Chùm sấm sét chữ X nổ tung ngay trên thân Quái Vật khi cắt ngang qua
        if (fullSpanReached)
        {
            float burstScale = impactExploded ? 1.38f : 0.95f;
            int burstSpokes = impactExploded ? 6 : 4;
            for (int b = 0; b < burstSpokes; b++)
            {
                float angle = (b * (360f / burstSpokes)) + Mathf.Lerp(-18f, 18f, (float)rng.NextDouble());
                float rad = angle * Mathf.Deg2Rad;
                float len = Mathf.Lerp(115f, 210f, (float)rng.NextDouble()) * burstScale;
                Vector2 spokeEnd = enemyPt + new Vector2(Mathf.Cos(rad) * len, Mathf.Sin(rad) * len * 0.85f);
                list.Add(GenerateJaggedBolt(enemyPt, spokeEnd, 6, 22f, 5.8f * widthMultiplier * burstScale, 1.0f, rng, taperFromThickToZero: true));
            }
        }
    }

    /// <summary>
    /// Tạo một đường kiếm ánh sáng thẳng tắp nối từ <paramref name="a"/> tới <paramref name="b"/>,
    /// nhọn ở hai đầu và dày nhất ở khoảng giữa theo hàm sin.
    /// </summary>
    /// <param name="a">Điểm đầu đoạn thẳng.</param>
    /// <param name="b">Điểm cuối đoạn thẳng.</param>
    /// <param name="peakHalfWidth">Nửa bề rộng lớn nhất ở chính giữa đường sáng.</param>
    /// <param name="intensity">Cường độ sáng của tia.</param>
    /// <returns>Đối tượng <see cref="BoltPolyline"/> thẳng đã dựng sẵn điểm và bề rộng.</returns>
    internal static BoltPolyline CreateStraightSwordCutBeam(Vector2 a, Vector2 b, float peakHalfWidth, float intensity)
    {
        const int steps = 5;
        Vector2[] pts = new Vector2[steps];
        float[] widths = new float[steps];
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)(steps - 1);
            pts[i] = Vector2.Lerp(a, b, t);
            // Hồ sơ bề rộng hình thoi mềm: 0 ở hai đầu và đạt đỉnh ở giữa
            float profile = Mathf.Sin(t * Mathf.PI);
            widths[i] = peakHalfWidth * Mathf.Pow(profile, 0.65f);
        }

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    /// <summary>
    /// Sinh một tia sét ngang chủ đạo kiểu Anime có các đốt bẻ ngoặt đảo chiều sắc nét định kỳ (mỗi 3 đốt)
    /// kết hợp phình dày ở các góc gập để tạo cảm giác năng lượng mạnh mẽ.
    /// </summary>
    /// <param name="a">Điểm đầu tia sét.</param>
    /// <param name="b">Điểm cuối tia sét.</param>
    /// <param name="segments">Số đoạn chia dọc theo chiều dài tia sét.</param>
    /// <param name="maxAmplitude">Biên độ lệch ngang tối đa so với trục thẳng nối a và b.</param>
    /// <param name="baseHalfWidth">Nửa bề rộng cơ sở của thân tia sét.</param>
    /// <param name="rng">Bộ sinh số ngẫu nhiên theo seed của khung hình.</param>
    /// <param name="intensity">Hệ số cường độ sáng (mặc định 1f).</param>
    /// <returns>Đối tượng <see cref="BoltPolyline"/> đại diện cho tia sét chính.</returns>
    internal static BoltPolyline GenerateAnimeMainHorizontalBolt(
        Vector2 a,
        Vector2 b,
        int segments,
        float maxAmplitude,
        float baseHalfWidth,
        System.Random rng,
        float intensity = 1f)
    {
        // Tính vector hướng trục chính (dir) và vector pháp tuyến vuông góc (normal)
        Vector2 diff = b - a;
        Vector2 dir = diff.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        Vector2[] pts = new Vector2[segments + 1];
        float[] widths = new float[segments + 1];
        pts[0] = a;
        pts[segments] = b;
        widths[0] = 0.6f;
        widths[segments] = 0.6f;

        // Lưu độ lệch đốt trước để ép các đốt bẻ gắt (sharpSnap) đổi dấu liên tục kiểu zích-zắc Anime
        float prevOffset = 0f;
        for (int i = 1; i < segments; i++)
        {
            float t = i / (float)segments;
            // Bao hình sin giúp hai đầu tia sét gom gọn lại về điểm đầu/cuối
            float envelope = Mathf.Sin(t * Mathf.PI);

            bool sharpSnap = (i % 3 == 0);
            float rawRand = (float)(rng.NextDouble() * 2.0 - 1.0);
            float offset = sharpSnap
                ? -Mathf.Sign(prevOffset == 0f ? rawRand : prevOffset) * Mathf.Lerp(0.55f, 1.0f, (float)rng.NextDouble()) * maxAmplitude * envelope
                : rawRand * maxAmplitude * 0.62f * envelope;

            prevOffset = offset;
            // Thêm độ lệch nhẹ dọc theo trục tiến (forwardJitter) để góc gập tự nhiên hơn
            float forwardJitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 12f;
            pts[i] = Vector2.Lerp(a, b, t) + normal * offset + dir * forwardJitter;

            // Tăng độ dày tại các đốt bẻ gắt (kinkBoost) để tia sét có điểm nhấn sắc cạnh
            float kinkBoost = sharpSnap ? 1.38f : Mathf.Lerp(0.75f, 1.12f, (float)rng.NextDouble());
            widths[i] = baseHalfWidth * Mathf.Pow(envelope, 0.35f) * kinkBoost;
        }

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    /// <summary>
    /// Sinh một tia sét gấp khúc đa dụng giữa hai điểm <paramref name="a"/> và <paramref name="b"/>
    /// (dùng cho tia hồ quang tụ lực, nhánh sét con và tia sét nổ chữ X).
    /// </summary>
    /// <param name="a">Điểm gốc của tia sét.</param>
    /// <param name="b">Điểm ngọn của tia sét.</param>
    /// <param name="segments">Số đoạn chia nhỏ của đường gấp khúc.</param>
    /// <param name="maxJitter">Biên độ nhiễu lệch vuông góc tối đa.</param>
    /// <param name="baseHalfWidth">Nửa bề rộng cơ sở.</param>
    /// <param name="intensity">Cường độ sáng của tia.</param>
    /// <param name="rng">Bộ sinh số ngẫu nhiên.</param>
    /// <param name="taperFromThickToZero">Nếu <c>true</c>, tia dày ở gốc và vuốt nhọn dần về 0 ở ngọn; nếu <c>false</c>, phình ở giữa và nhọn ở cả hai đầu.</param>
    /// <returns>Đối tượng <see cref="BoltPolyline"/> của tia sét gấp khúc.</returns>
    internal static BoltPolyline GenerateJaggedBolt(
        Vector2 a,
        Vector2 b,
        int segments,
        float maxJitter,
        float baseHalfWidth,
        float intensity,
        System.Random rng,
        bool taperFromThickToZero = false)
    {
        Vector2 diff = b - a;
        Vector2 dir = diff.sqrMagnitude > 0.001f ? diff.normalized : Vector2.right;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        Vector2[] pts = new Vector2[segments + 1];
        float[] widths = new float[segments + 1];

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            if (i == 0 || i == segments)
            {
                // Neo chặt điểm đầu và điểm cuối
                pts[i] = i == 0 ? a : b;
            }
            else
            {
                // Tính độ lệch ngẫu nhiên theo pháp tuyến dựa trên kiểu vuốt nhọn
                float env = taperFromThickToZero ? (1f - t * 0.65f) : Mathf.Sin(t * Mathf.PI);
                float off = (float)(rng.NextDouble() * 2.0 - 1.0) * maxJitter * env;
                pts[i] = Vector2.Lerp(a, b, t) + normal * off;
            }

            if (taperFromThickToZero)
            {
                widths[i] = baseHalfWidth * Mathf.Pow(1f - t, 0.75f);
            }
            else
            {
                widths[i] = baseHalfWidth * Mathf.Sin(t * Mathf.PI);
            }
        }

        // Giữ mũi tia thật sắc nhọn tại đỉnh cuối
        widths[segments] = 0.2f;
        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    /// <summary>
    /// Dựng hiệu ứng ánh mắt đỏ huyết lóe sáng (Crimson Eye Glint) gồm tia chữ thập ngang-dọc,
    /// hai tia chéo nhỏ và một dải khí đỏ uốn lượn bay ngược về phía sau đầu nhân vật.
    /// </summary>
    /// <param name="list">Danh sách đích nhận các đường tia lóe sáng.</param>
    /// <param name="eyeCenter">Tọa độ khe mắt trên Canvas.</param>
    /// <param name="dirSign">Hướng nhìn của nhân vật (+1 sang phải, -1 sang trái).</param>
    /// <param name="headTiltDeg">Góc nghiêng đầu hiện tại (độ) để xoay chùm sáng khớp theo mũ giáp.</param>
    /// <param name="flareScale">Hệ số phóng đại độ lóe sáng (dao động theo nhịp thoại và xung sáng).</param>
    /// <param name="timeSec">Thời gian đã trôi qua (giây) để tạo sóng uốn lượn cho vệt khí đỏ.</param>
    internal static void BuildCrimsonEyeGlint(
        List<BoltPolyline> list,
        Vector2 eyeCenter,
        float dirSign,
        float headTiltDeg,
        float flareScale,
        float timeSec)
    {
        list.Clear();

        // Tia sáng ngang dài bất đối xứng (kéo dài hơn về phía hướng nhìn)
        float leftSpan = 110f * flareScale;
        float rightSpan = 142f * flareScale;
        Vector2 hDir = RotateVec(Vector2.right, headTiltDeg * 0.45f);
        Vector2 vDir = new Vector2(-hDir.y, hDir.x);

        Vector2 hStart = eyeCenter - hDir * (dirSign >= 0f ? leftSpan : rightSpan);
        Vector2 hEnd = eyeCenter + hDir * (dirSign >= 0f ? rightSpan : leftSpan);
        list.Add(CreateEyeFlareSpike(hStart, eyeCenter, hEnd, 6.0f * Mathf.Sqrt(flareScale), 1.2f));

        // Tia sáng dọc tạo hình ngôi sao chữ thập
        float vSpan = 32f * Mathf.Sqrt(flareScale);
        list.Add(CreateEyeFlareSpike(eyeCenter - vDir * vSpan, eyeCenter, eyeCenter + vDir * vSpan, 3.8f, 1.05f));

        // Hai tia chéo nhỏ lệch ±32 độ tăng độ sắc nét cho ánh mắt
        float diagSpan = 24f * flareScale;
        Vector2 d1 = RotateVec(hDir, 32f);
        Vector2 d2 = RotateVec(hDir, -32f);
        list.Add(CreateEyeFlareSpike(eyeCenter - d1 * diagSpan, eyeCenter, eyeCenter + d1 * diagSpan, 2.4f, 0.85f));
        list.Add(CreateEyeFlareSpike(eyeCenter - d2 * diagSpan, eyeCenter, eyeCenter + d2 * diagSpan, 2.4f, 0.85f));

        // Dải khí đỏ (wisp) uốn sóng hình sin bay vút lên phía sau mũ giáp
        const int wispSteps = 8;
        Vector2[] wispPts = new Vector2[wispSteps];
        float[] wispWidths = new float[wispSteps];
        float wispLen = 86f * flareScale;
        for (int i = 0; i < wispSteps; i++)
        {
            float t = i / (float)(wispSteps - 1);
            float wave = Mathf.Sin(timeSec * 9.0f - t * 4.5f) * (10f * t);
            wispPts[i] = eyeCenter + new Vector2(-dirSign * wispLen * t, (22f * t) + wave);
            wispWidths[i] = Mathf.Lerp(4.5f, 0.2f, Mathf.Pow(t, 0.7f));
        }

        list.Add(new BoltPolyline
        {
            points = wispPts,
            halfWidths = wispWidths,
            intensity = 0.90f
        });
    }

    /// <summary>
    /// Tạo một mũi sáng nhọn đối xứng 5 điểm đi qua tâm <paramref name="center"/>,
    /// dày ở tâm và vuốt nhọn nhanh về hai đầu <paramref name="start"/> và <paramref name="end"/>.
    /// </summary>
    /// <param name="start">Điểm mút thứ nhất của tia sáng.</param>
    /// <param name="center">Tâm phát sáng (nơi bề rộng đạt cực đại).</param>
    /// <param name="end">Điểm mút thứ hai của tia sáng.</param>
    /// <param name="centerHalfWidth">Nửa bề rộng tại tâm tia sáng.</param>
    /// <param name="intensity">Cường độ sáng của mũi tia.</param>
    /// <returns>Đối tượng <see cref="BoltPolyline"/> hình mũi sao lóe sáng.</returns>
    private static BoltPolyline CreateEyeFlareSpike(Vector2 start, Vector2 center, Vector2 end, float centerHalfWidth, float intensity)
    {
        Vector2[] pts =
        {
            start,
            Vector2.Lerp(start, center, 0.72f),
            center,
            Vector2.Lerp(center, end, 0.28f),
            end
        };

        float[] widths =
        {
            0.1f,
            centerHalfWidth * 0.42f,
            centerHalfWidth,
            centerHalfWidth * 0.42f,
            0.1f
        };

        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    /// <summary>
    /// Xoay một vector 2D ngược chiều kim đồng hồ một góc tính bằng độ.
    /// </summary>
    /// <param name="v">Vector 2D đầu vào.</param>
    /// <param name="degrees">Góc xoay tính bằng độ.</param>
    /// <returns>Vector 2D sau khi đã xoay.</returns>
    internal static Vector2 RotateVec(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad);
        float s = Mathf.Sin(rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
