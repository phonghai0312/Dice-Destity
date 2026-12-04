using System.Collections.Generic;
using UnityEngine;

internal static class LightningGeometry
{
    internal static void BuildChargeArcsAroundPoint(List<BoltPolyline> list, Vector2 center, float chargeProgress, int seed)
    {
        list.Clear();
        System.Random rng = new System.Random(seed);

        int arcCount = 5 + Mathf.RoundToInt(chargeProgress * 4f);
        for (int a = 0; a < arcCount; a++)
        {
            float startAngle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float radiusStart = Mathf.Lerp(25f, 95f, (float)rng.NextDouble());
            Vector2 p0 = center + new Vector2(Mathf.Cos(startAngle) * radiusStart, Mathf.Sin(startAngle) * radiusStart * 0.85f - 30f);

            float arcLen = Mathf.Lerp(75f, 155f, (float)rng.NextDouble());
            float dirAngle = startAngle + Mathf.Lerp(-1.1f, 1.1f, (float)rng.NextDouble());
            Vector2 pEnd = p0 + new Vector2(Mathf.Cos(dirAngle) * arcLen, Mathf.Sin(dirAngle) * arcLen);

            list.Add(GenerateJaggedBolt(p0, pEnd, 6, 18f, 4.2f, 0.95f, rng));
        }

        Vector2 groundL = center + new Vector2(-135f, -135f);
        Vector2 groundR = center + new Vector2(115f, -135f);
        list.Add(GenerateJaggedBolt(groundL, groundR, 8, 14f, 5.0f, 1.0f, rng));
    }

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

                Vector2 branchOrigin = mainBolt.points[i];
                float side = (rng.Next(0, 2) == 0) ? 1f : -1f;
                float angleDeg = side * Mathf.Lerp(22f, 54f, (float)rng.NextDouble());
                Vector2 branchDir = RotateVec(mainDir, angleDeg);
                float branchLen = Mathf.Lerp(95f, 225f, (float)rng.NextDouble());
                Vector2 branchEnd = branchOrigin + branchDir * branchLen;

                BoltPolyline branch = GenerateJaggedBolt(branchOrigin, branchEnd, 6, 18f, 4.6f * widthMultiplier, 0.85f, rng, taperFromThickToZero: true);
                list.Add(branch);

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

    internal static BoltPolyline CreateStraightSwordCutBeam(Vector2 a, Vector2 b, float peakHalfWidth, float intensity)
    {
        const int steps = 5;
        Vector2[] pts = new Vector2[steps];
        float[] widths = new float[steps];
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)(steps - 1);
            pts[i] = Vector2.Lerp(a, b, t);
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

    internal static BoltPolyline GenerateAnimeMainHorizontalBolt(
        Vector2 a,
        Vector2 b,
        int segments,
        float maxAmplitude,
        float baseHalfWidth,
        System.Random rng,
        float intensity = 1f)
    {
        Vector2 diff = b - a;
        Vector2 dir = diff.normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        Vector2[] pts = new Vector2[segments + 1];
        float[] widths = new float[segments + 1];
        pts[0] = a;
        pts[segments] = b;
        widths[0] = 0.6f;
        widths[segments] = 0.6f;

        float prevOffset = 0f;
        for (int i = 1; i < segments; i++)
        {
            float t = i / (float)segments;
            float envelope = Mathf.Sin(t * Mathf.PI);

            bool sharpSnap = (i % 3 == 0);
            float rawRand = (float)(rng.NextDouble() * 2.0 - 1.0);
            float offset = sharpSnap
                ? -Mathf.Sign(prevOffset == 0f ? rawRand : prevOffset) * Mathf.Lerp(0.55f, 1.0f, (float)rng.NextDouble()) * maxAmplitude * envelope
                : rawRand * maxAmplitude * 0.62f * envelope;

            prevOffset = offset;
            float forwardJitter = (float)(rng.NextDouble() * 2.0 - 1.0) * 12f;
            pts[i] = Vector2.Lerp(a, b, t) + normal * offset + dir * forwardJitter;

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
                pts[i] = i == 0 ? a : b;
            }
            else
            {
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

        widths[segments] = 0.2f;
        return new BoltPolyline
        {
            points = pts,
            halfWidths = widths,
            intensity = intensity
        };
    }

    internal static Vector2 RotateVec(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(rad);
        float s = Mathf.Sin(rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
