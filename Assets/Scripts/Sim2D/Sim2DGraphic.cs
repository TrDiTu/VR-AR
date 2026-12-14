using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base for the textbook-style 2D drawings: shared colours, mesh helpers and a set of
/// text labels (children of this rect) that the subclass moves along with the drawing.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public abstract class Sim2DGraphic : MaskableGraphic
{
    public Color inkColor = new Color(0.06f, 0.09f, 0.16f);
    public Color springColor = new Color(0.36f, 0.42f, 0.52f);
    public Color bobColor = new Color(0.949f, 0.392f, 0.098f);
    public Color guideColor = new Color(0.36f, 0.39f, 0.47f, 0.55f);
    public Color velocityColor = new Color(0.10f, 0.55f, 0.35f);

    [Tooltip("Labels anchored at the centre of this rect; positioned by PlaceLabels.")]
    public RectTransform[] labels = new RectTransform[0];

    /// <summary>Move the labels to match the current state.</summary>
    public abstract void PlaceLabels();

    protected void SetLabel(int index, Vector2 position)
    {
        if (labels != null && index < labels.Length && labels[index] != null)
            labels[index].anchoredPosition = position;
    }

    protected void SetLabelVisible(int index, bool visible)
    {
        if (labels != null && index < labels.Length && labels[index] != null && labels[index].gameObject.activeSelf != visible)
            labels[index].gameObject.SetActive(visible);
    }

    // ------------------------------------------------------------------ mesh helpers

    protected static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < 0.01f) return;
        Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
        Vector2 e = d.normalized * (width * 0.5f);
        Quad(vh, a - e - n, a - e + n, b + e + n, b + e - n, c);
    }

    protected static void Dashed(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        float length = Vector2.Distance(a, b);
        Vector2 dir = (b - a) / Mathf.Max(0.001f, length);
        for (float s = 0f; s < length; s += 24f)
            Line(vh, a + dir * s, a + dir * Mathf.Min(s + 12f, length), width, c);
    }

    protected static void Rect(VertexHelper vh, Vector2 min, Vector2 max, Color c) =>
        Quad(vh, min, new Vector2(min.x, max.y), max, new Vector2(max.x, min.y), c);

    protected static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c2, Vector2 d, Color c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, c, Vector4.zero); vh.AddVert(b, c, Vector4.zero);
        vh.AddVert(c2, c, Vector4.zero); vh.AddVert(d, c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }

    protected static void Disc(VertexHelper vh, Vector2 center, float radius, Color c)
    {
        const int segments = 40;
        int start = vh.currentVertCount;
        vh.AddVert(center, c, Vector4.zero);
        for (int s = 0; s <= segments; s++)
        {
            float a = s * Mathf.PI * 2f / segments;
            vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector4.zero);
        }
        for (int s = 1; s <= segments; s++) vh.AddTriangle(start, start + s, start + s + 1);
    }

    /// <summary>Circular arc from angle a0 to a1 (radians, counter-clockwise from +x).</summary>
    protected static void Arc(VertexHelper vh, Vector2 center, float radius, float a0, float a1, float width, Color c, bool dashed = false)
    {
        int segments = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * radius / 10f));
        Vector2 prev = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
        for (int s = 1; s <= segments; s++)
        {
            float a = Mathf.Lerp(a0, a1, s / (float)segments);
            Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            if (!dashed || s % 2 == 1) Line(vh, prev, p, width, c);
            prev = p;
        }
    }

    protected static void Arrowhead(VertexHelper vh, Vector2 tip, Vector2 dir, float size, Color c)
    {
        dir = dir.normalized;
        Vector2 n = new Vector2(-dir.y, dir.x);
        Vector2 baseCenter = tip - dir * size;
        int i = vh.currentVertCount;
        vh.AddVert(tip, c, Vector4.zero);
        vh.AddVert(baseCenter + n * size * 0.55f, c, Vector4.zero);
        vh.AddVert(baseCenter - n * size * 0.55f, c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2);
    }

    /// <summary>Shaft plus arrowhead from a to b; skipped when too short to read.</summary>
    protected static void Arrow(VertexHelper vh, Vector2 from, Vector2 to, float width, float head, Color c)
    {
        Vector2 d = to - from;
        if (d.magnitude < head * 0.8f) return;
        Vector2 dir = d.normalized;
        Line(vh, from, to - dir * head * 0.7f, width, c);
        Arrowhead(vh, to, dir, head, c);
    }

    /// <summary>Hatched ceiling bar centred at x, with its underside at y.</summary>
    protected void Ceiling(VertexHelper vh, float cx, float y, float halfWidth)
    {
        Rect(vh, new Vector2(cx - halfWidth, y), new Vector2(cx + halfWidth, y + 10f), inkColor);
        for (float x = cx - halfWidth + 8f; x < cx + halfWidth; x += 22f)
            Line(vh, new Vector2(x, y + 10f), new Vector2(x + 14f, y + 28f), 3f, inkColor);
    }

    /// <summary>Zig-zag spring between two points with short straight leads.</summary>
    protected static void Spring(VertexHelper vh, Vector2 a, Vector2 b, int coils, float halfWidth, float width, Color c)
    {
        Vector2 d = b - a;
        float length = d.magnitude;
        if (length < 1f) return;
        Vector2 dir = d / length;
        Vector2 n = new Vector2(-dir.y, dir.x);
        float lead = Mathf.Min(18f, length * 0.15f);
        Vector2 zA = a + dir * lead, zB = b - dir * lead;
        Line(vh, a, zA, width, c);
        Line(vh, zB, b, width, c);
        Vector2 prev = zA;
        for (int i = 1; i <= coils * 2; i++)
        {
            Vector2 p = Vector2.Lerp(zA, zB, i / (float)(coils * 2));
            if (i != coils * 2) p += n * ((i % 2 == 0 ? -1f : 1f) * halfWidth);
            Line(vh, prev, p, width, c);
            prev = p;
        }
    }

    protected void Bob(VertexHelper vh, Vector2 center, float radius)
    {
        Disc(vh, center, radius, bobColor);
        Disc(vh, center + new Vector2(-0.3f, 0.3f) * radius, radius * 0.3f, new Color(1f, 1f, 1f, 0.35f));
    }

    protected static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
