using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BoltPolyline
{
    public Vector2[] points;
    public float[] halfWidths;
    public float intensity = 1f;
}

/// <summary>
/// Custom UI Graphic vẽ trực tiếp lưới đa giác tia sét sắc nét ở mọi độ phân giải,
/// tự nội suy dải màu mềm từ lõi trắng -> vàng kim -> quầng sáng hổ phách.
/// </summary>
internal sealed class AnimeLightningGraphic : MaskableGraphic
{
    public readonly List<BoltPolyline> Polylines = new List<BoltPolyline>();
    public float MasterAlpha = 1f;

    public Color CoreColor = new Color(1f, 0.99f, 0.90f, 1f);
    public Color MidGoldColor = new Color(1f, 0.84f, 0.08f, 1f);
    public Color OuterGlowColor = new Color(1f, 0.52f, 0.02f, 0.68f);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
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

    private static void ComputeMiterNormals(Vector2[] pts, Vector2[] outNormals, float[] outScales)
    {
        int n = pts.Length;
        for (int i = 0; i < n; i++)
        {
            Vector2 nPrev = Vector2.zero;
            Vector2 nNext = Vector2.zero;

            if (i > 0)
            {
                Vector2 d = pts[i] - pts[i - 1];
                if (d.sqrMagnitude > 0.0001f)
                {
                    d.Normalize();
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
                outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                outScales[i] = 1f;
            }
            else if (i == n - 1)
            {
                outNormals[i] = nPrev.sqrMagnitude > 0.001f ? nPrev : Vector2.up;
                outScales[i] = 1f;
            }
            else
            {
                Vector2 sum = nPrev + nNext;
                if (sum.sqrMagnitude < 0.001f)
                {
                    outNormals[i] = nNext.sqrMagnitude > 0.001f ? nNext : Vector2.up;
                    outScales[i] = 1f;
                }
                else
                {
                    sum.Normalize();
                    outNormals[i] = sum;
                    float dot = Mathf.Max(0.38f, Vector2.Dot(sum, nNext));
                    outScales[i] = Mathf.Clamp(1f / dot, 1f, 1.85f);
                }
            }
        }
    }

    private static void AddFeatheredRibbon(
        VertexHelper vh,
        Vector2[] pts,
        float[] halfWidths,
        float widthScale,
        Color centerColor,
        Color outerColor)
    {
        int n = pts.Length;
        Vector2[] normals = new Vector2[n];
        float[] scales = new float[n];
        ComputeMiterNormals(pts, normals, scales);

        int baseIdx = vh.currentVertCount;
        for (int i = 0; i < n; i++)
        {
            float hw = halfWidths[i] * widthScale * scales[i];
            Vector2 offset = normals[i] * hw;

            vh.AddVert(pts[i] - offset, outerColor, Vector2.zero);
            vh.AddVert(pts[i], centerColor, Vector2.zero);
            vh.AddVert(pts[i] + offset, outerColor, Vector2.zero);
        }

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

    private static void AddSolidCoreWithSoftEdge(
        VertexHelper vh,
        Vector2[] pts,
        float[] halfWidths,
        float innerScale,
        float outerScale,
        Color innerColor,
        Color outerColor)
    {
        int n = pts.Length;
        Vector2[] normals = new Vector2[n];
        float[] scales = new float[n];
        ComputeMiterNormals(pts, normals, scales);

        int baseIdx = vh.currentVertCount;
        for (int i = 0; i < n; i++)
        {
            float s = scales[i];
            Vector2 nrm = normals[i];
            float hwInner = halfWidths[i] * innerScale * s;
            float hwOuter = halfWidths[i] * outerScale * s;

            vh.AddVert(pts[i] - nrm * hwOuter, outerColor, Vector2.zero);
            vh.AddVert(pts[i] - nrm * hwInner, innerColor, Vector2.zero);
            vh.AddVert(pts[i] + nrm * hwInner, innerColor, Vector2.zero);
            vh.AddVert(pts[i] + nrm * hwOuter, outerColor, Vector2.zero);
        }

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
