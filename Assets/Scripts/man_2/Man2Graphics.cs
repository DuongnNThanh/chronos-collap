using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Đường kẻ dày nhiều đoạn (mạch máu, vết rạch...). Điểm tính theo toạ độ cục bộ của RectTransform (stretch kín panel).
/// Vùng bấm chỉ nằm sát đường kẻ (không phải cả khung).</summary>
[RequireComponent(typeof(CanvasRenderer))]      // UGUI mới: Graphic chỉ yêu cầu RectTransform; thiếu CanvasRenderer thì GraphicRaycaster ném lỗi mỗi khung hình và MỌI nút UI hỏng
public class Man2Line : MaskableGraphic, ICanvasRaycastFilter
{
    public List<Vector2> points = new List<Vector2>();
    public float width = 12f;
    [Tooltip("Hệ số bề rộng tại từng điểm (0..1+); null hoặc lệch số điểm thì bề rộng đều. Dùng để vẽ mạch máu thon hai đầu")]
    public float[] widths;
    public bool hittable = false;
    public float hitPad = 10f;

    public void Set(List<Vector2> pts, float w, Color c)
    {
        points = pts; width = w; color = c;
        SetVerticesDirty(); SetMaterialDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (points == null || points.Count < 2) return;
        float h = width * 0.5f;
        bool varW = widths != null && widths.Length == points.Count;
        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector2 a = points[i], b = points[i + 1];
            Vector2 dir = (b - a);
            if (dir.sqrMagnitude < 0.0001f) continue;
            dir.Normalize();
            float ha = varW ? h * widths[i] : h, hb = varW ? h * widths[i + 1] : h;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 ext = dir * Mathf.Min(ha, hb);          // kéo dài một chút để các đoạn nối liền nhau
            int s = vh.currentVertCount;
            vh.AddVert(a - ext + perp * ha, color, Vector2.zero);
            vh.AddVert(a - ext - perp * ha, color, Vector2.zero);
            vh.AddVert(b + ext - perp * hb, color, Vector2.zero);
            vh.AddVert(b + ext + perp * hb, color, Vector2.zero);
            vh.AddTriangle(s, s + 1, s + 2);
            vh.AddTriangle(s, s + 2, s + 3);
        }
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
    {
        if (!hittable || points == null) return false;
        Vector2 lp;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, cam, out lp)) return false;
        return Man2Geo.DistanceToPolyline(lp, points) <= width * 0.5f + hitPad;
    }
}

/// <summary>Đa giác tô màu (miếng băng gạc, ô của vết thương...). Toạ độ cục bộ quanh pivot; vẽ theo kiểu quạt từ tâm
/// (đúng cho đa giác lồi hoặc lõm nhẹ). Vùng bấm đúng theo hình đa giác.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class Man2Poly : MaskableGraphic, ICanvasRaycastFilter
{
    public List<Vector2> points = new List<Vector2>();
    public Color outlineColor = new Color(0.1f, 0.09f, 0.1f, 1f);
    public float outline = 0f;

    public void Set(List<Vector2> pts, Color fillColor)
    {
        points = pts; color = fillColor;
        SetVerticesDirty(); SetMaterialDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (points == null || points.Count < 3) return;
        Vector2 c = Man2Geo.Centroid(points);
        vh.AddVert(c, color, Vector2.zero);
        for (int i = 0; i < points.Count; i++) vh.AddVert(points[i], color, Vector2.zero);
        for (int i = 0; i < points.Count; i++)
            vh.AddTriangle(0, 1 + i, 1 + (i + 1) % points.Count);
        if (outline > 0f)
        {
            float h = outline * 0.5f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Count];
                Vector2 dir = (b - a).normalized;
                Vector2 n = new Vector2(-dir.y, dir.x) * h;
                int s = vh.currentVertCount;
                vh.AddVert(a + n, outlineColor, Vector2.zero); vh.AddVert(a - n, outlineColor, Vector2.zero);
                vh.AddVert(b - n, outlineColor, Vector2.zero); vh.AddVert(b + n, outlineColor, Vector2.zero);
                vh.AddTriangle(s, s + 1, s + 2); vh.AddTriangle(s, s + 2, s + 3);
            }
        }
    }

    public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
    {
        if (points == null || points.Count < 3) return false;
        Vector2 lp;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, cam, out lp)) return false;
        return Man2Geo.PointInPolygon(lp, points);
    }
}

/// <summary>Hình học 2D nhỏ.</summary>
public static class Man2Geo
{
    /// <summary>Làm mượt đường gấp khúc bằng Catmull-Rom: mỗi đoạn lấy perSeg điểm.</summary>
    public static List<Vector2> CatmullRom(List<Vector2> ctrl, int perSeg)
    {
        var res = new List<Vector2>();
        int n = ctrl.Count;
        for (int i = 0; i < n - 1; i++)
        {
            Vector2 p0 = ctrl[Mathf.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(n - 1, i + 2)];
            for (int k = 0; k < perSeg; k++)
            {
                float t = k / (float)perSeg, t2 = t * t, t3 = t2 * t;
                res.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        res.Add(ctrl[n - 1]);
        return res;
    }

    public static Vector2 Centroid(List<Vector2> p)
    {
        Vector2 s = Vector2.zero;
        for (int i = 0; i < p.Count; i++) s += p[i];
        return s / Mathf.Max(1, p.Count);
    }

    public static bool PointInPolygon(Vector2 pt, List<Vector2> poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            Vector2 a = poly[i], b = poly[j];
            if ((a.y > pt.y) != (b.y > pt.y) && pt.x < (b.x - a.x) * (pt.y - a.y) / (b.y - a.y + 1e-9f) + a.x) inside = !inside;
        }
        return inside;
    }

    public static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    public static float DistanceToPolyline(Vector2 p, List<Vector2> pts)
    {
        float best = float.MaxValue;
        for (int i = 0; i < pts.Count - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, pts[i], pts[i + 1]));
        return best;
    }

    public static bool SegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4)
    {
        float d1 = Cross(p4 - p3, p1 - p3), d2 = Cross(p4 - p3, p2 - p3);
        float d3 = Cross(p2 - p1, p3 - p1), d4 = Cross(p2 - p1, p4 - p1);
        return ((d1 > 0) != (d2 > 0)) && ((d3 > 0) != (d4 > 0));
    }

    private static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

    public static bool PolylinesIntersect(List<Vector2> a, List<Vector2> b)
    {
        for (int i = 0; i < a.Count - 1; i++)
            for (int j = 0; j < b.Count - 1; j++)
                if (SegmentsIntersect(a[i], a[i + 1], b[j], b[j + 1])) return true;
        return false;
    }
}
