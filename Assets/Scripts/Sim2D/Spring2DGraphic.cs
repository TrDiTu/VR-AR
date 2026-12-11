using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Textbook-style drawing of a vertical spring oscillator as a UI mesh: ceiling support,
/// zig-zag spring, bob, equilibrium line O, ±A guides, a displacement axis and the
/// velocity arrow. Positions are schematic: amplitude maps to a fixed share of the height.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class Spring2DGraphic : MaskableGraphic
{
    public Color inkColor = new Color(0.06f, 0.09f, 0.16f);
    public Color springColor = new Color(0.36f, 0.42f, 0.52f);
    public Color bobColor = new Color(0.949f, 0.392f, 0.098f);
    public Color guideColor = new Color(0.36f, 0.39f, 0.47f, 0.55f);
    public Color velocityColor = new Color(0.10f, 0.55f, 0.35f);

    /// <summary>Displacement as a fraction of the largest amplitude the view supports (-1..1, + is down).</summary>
    public float Displacement { get; private set; }
    /// <summary>Current amplitude as a fraction of the largest amplitude (0..1).</summary>
    public float Amplitude { get; private set; } = 0.5f;
    /// <summary>Velocity as a fraction of the largest possible velocity at this amplitude (-1..1).</summary>
    public float Velocity { get; private set; }

    public const float BobRadius = 40f;

    public void SetState(float displacement, float amplitude, float velocity)
    {
        Displacement = displacement; Amplitude = amplitude; Velocity = velocity;
        SetVerticesDirty();
    }

    // Layout shared with the label positions in Spring2DSimulation.
    public float SupportY(Rect r) => r.yMax - 40f;
    public float EquilibriumY(Rect r) => r.yMin + r.height * 0.42f;
    public float AmplitudePixels(Rect r) => r.height * 0.26f;   // largest amplitude on screen
    public float SpringX(Rect r) => r.center.x + r.width * 0.08f;
    public float AxisX(Rect r) => r.xMin + 56f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float cx = SpringX(r);
        float supportY = SupportY(r);
        float eqY = EquilibriumY(r);
        float ampPx = AmplitudePixels(r);
        float bobY = eqY - Displacement * ampPx;   // + displacement is downward

        // Ceiling with hatching.
        Rect(vh, new Vector2(cx - 120f, supportY), new Vector2(cx + 120f, supportY + 10f), inkColor);
        for (float x = cx - 112f; x < cx + 120f; x += 22f)
            Line(vh, new Vector2(x, supportY + 10f), new Vector2(x + 14f, supportY + 28f), 3f, inkColor);

        // Equilibrium line and ±A guides across the drawing.
        Dashed(vh, new Vector2(r.xMin + 24f, eqY), new Vector2(r.xMax - 24f, eqY), 3f, guideColor);
        float a = Amplitude * ampPx;
        Dashed(vh, new Vector2(cx - 90f, eqY + a), new Vector2(r.xMax - 24f, eqY + a), 2f, guideColor);
        Dashed(vh, new Vector2(cx - 90f, eqY - a), new Vector2(r.xMax - 24f, eqY - a), 2f, guideColor);

        // Displacement axis (x points down, origin at O).
        float ax = AxisX(r);
        Line(vh, new Vector2(ax, eqY + ampPx + 30f), new Vector2(ax, eqY - ampPx - 40f), 3f, inkColor);
        Arrowhead(vh, new Vector2(ax, eqY - ampPx - 56f), Vector2.down, 20f, inkColor);
        Line(vh, new Vector2(ax - 10f, eqY), new Vector2(ax + 10f, eqY), 3f, inkColor);
        // Current position marker on the axis.
        Line(vh, new Vector2(ax, bobY), new Vector2(cx - BobRadius - 6f, bobY), 2f, new Color(bobColor.r, bobColor.g, bobColor.b, 0.45f));
        Disc(vh, new Vector2(ax, bobY), 7f, bobColor);

        // Spring: short straight leads plus a zig-zag between support and bob.
        float top = supportY, bottom = bobY + BobRadius;
        float lead = 18f;
        Line(vh, new Vector2(cx, top), new Vector2(cx, top - lead), 4f, springColor);
        Line(vh, new Vector2(cx, bottom + lead), new Vector2(cx, bottom), 4f, springColor);
        const int coils = 12;
        float zTop = top - lead, zBottom = bottom + lead;
        Vector2 prev = new Vector2(cx, zTop);
        for (int i = 1; i <= coils * 2; i++)
        {
            float t = i / (float)(coils * 2);
            float y = Mathf.Lerp(zTop, zBottom, t);
            float x = i == coils * 2 ? cx : cx + (i % 2 == 0 ? -1f : 1f) * 34f;
            var p = new Vector2(x, y);
            Line(vh, prev, p, 4f, springColor);
            prev = p;
        }

        // Bob with a soft highlight.
        Disc(vh, new Vector2(cx, bobY), BobRadius, bobColor);
        Disc(vh, new Vector2(cx - 12f, bobY + 12f), 12f, new Color(1f, 1f, 1f, 0.35f));

        // Velocity arrow beside the bob (+ velocity is downward).
        float len = Velocity * 120f;
        if (Mathf.Abs(len) > 8f)
        {
            float vx = cx + BobRadius + 36f;
            Vector2 from = new Vector2(vx, bobY), to = new Vector2(vx, bobY - len);
            Line(vh, from, to - new Vector2(0, -Mathf.Sign(len) * 14f), 6f, velocityColor);
            Arrowhead(vh, to, len > 0 ? Vector2.down : Vector2.up, 22f, velocityColor);
        }
    }

    // ------------------------------------------------------------------ mesh helpers

    private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < 0.01f) return;
        Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
        Vector2 e = d.normalized * (width * 0.5f);
        Quad(vh, a - e - n, a - e + n, b + e + n, b + e - n, c);
    }

    private static void Dashed(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        float length = Vector2.Distance(a, b);
        Vector2 dir = (b - a) / Mathf.Max(0.001f, length);
        for (float s = 0f; s < length; s += 24f)
            Line(vh, a + dir * s, a + dir * Mathf.Min(s + 12f, length), width, c);
    }

    private static void Rect(VertexHelper vh, Vector2 min, Vector2 max, Color c) =>
        Quad(vh, min, new Vector2(min.x, max.y), max, new Vector2(max.x, min.y), c);

    private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c2, Vector2 d, Color c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, c, Vector4.zero); vh.AddVert(b, c, Vector4.zero);
        vh.AddVert(c2, c, Vector4.zero); vh.AddVert(d, c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }

    private static void Disc(VertexHelper vh, Vector2 center, float radius, Color c)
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

    private static void Arrowhead(VertexHelper vh, Vector2 tip, Vector2 dir, float size, Color c)
    {
        Vector2 n = new Vector2(-dir.y, dir.x);
        Vector2 baseCenter = tip - dir * size;
        int i = vh.currentVertCount;
        vh.AddVert(tip, c, Vector4.zero);
        vh.AddVert(baseCenter + n * size * 0.55f, c, Vector4.zero);
        vh.AddVert(baseCenter - n * size * 0.55f, c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2);
    }
}
