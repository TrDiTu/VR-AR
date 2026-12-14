using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scrolling time plot drawn as a UI mesh: newest sample on the right, a zero axis
/// and dashed ±range guides. Feed it with AddSample every frame.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LineGraph : MaskableGraphic
{
    [SerializeField] private float windowSeconds = 6f;
    [SerializeField] private float lineWidth = 6f;
    public Color lineColor = new Color(0.949f, 0.392f, 0.098f);
    public Color axisColor = new Color(0.36f, 0.39f, 0.47f, 0.55f);
    public Color guideColor = new Color(0.36f, 0.39f, 0.47f, 0.25f);

    private const int Capacity = 512;
    private readonly float[] values = new float[Capacity];
    private readonly float[] times = new float[Capacity];
    private int count, head;
    private float clock;
    private float range = 1f;
    // Samples are stored at most every window / MaxPoints seconds, so the history always spans
    // the whole window whatever the frame rate (120 Hz phones, uncapped editors).
    private const int MaxPoints = 400;
    private float latestValue;
    private bool hasLatest;

    public float Range
    {
        get => range;
        set { range = Mathf.Max(0.0001f, value); SetVerticesDirty(); }
    }

    /// <summary>Seconds of history shown across the full width.</summary>
    public float WindowSeconds
    {
        get => windowSeconds;
        set { windowSeconds = Mathf.Max(0.2f, value); SetVerticesDirty(); }
    }

    public void Clear()
    {
        count = 0; head = 0; clock = 0f; hasLatest = false;
        SetVerticesDirty();
    }

    public void AddSample(float value, float deltaTime)
    {
        clock += deltaTime;
        latestValue = value;
        hasLatest = true;
        if (count > 0 && clock - times[(head - 1 + Capacity) % Capacity] < windowSeconds / MaxPoints)
        {
            SetVerticesDirty();   // only the live end point moves this frame
            return;
        }
        values[head] = value;
        times[head] = clock;
        head = (head + 1) % Capacity;
        if (count < Capacity) count++;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float midY = r.center.y;
        float halfH = r.height * 0.5f * 0.88f;

        // Axis and ±range guides.
        Line(vh, new Vector2(r.xMin, midY), new Vector2(r.xMax, midY), 2f, axisColor);
        for (float x = r.xMin; x < r.xMax; x += 28f)
        {
            float x2 = Mathf.Min(x + 14f, r.xMax);
            Line(vh, new Vector2(x, midY + halfH), new Vector2(x2, midY + halfH), 2f, guideColor);
            Line(vh, new Vector2(x, midY - halfH), new Vector2(x2, midY - halfH), 2f, guideColor);
        }

        if (count < 1 || !hasLatest) return;

        // Oldest -> newest, mapped so "now" sits at the right edge.
        Vector2 prev = Vector2.zero;
        bool hasPrev = false;
        for (int i = 0; i < count; i++)
        {
            int idx = (head - count + i + Capacity) % Capacity;
            float age = clock - times[idx];
            if (age > windowSeconds) continue;
            float x = r.xMax - (age / windowSeconds) * r.width;
            float y = midY + Mathf.Clamp(values[idx] / range, -1.1f, 1.1f) * halfH;
            var p = new Vector2(x, y);
            if (hasPrev) Line(vh, prev, p, lineWidth, lineColor);
            prev = p; hasPrev = true;
        }

        // Live end point at "now", between stored samples.
        var now = new Vector2(r.xMax, midY + Mathf.Clamp(latestValue / range, -1.1f, 1.1f) * halfH);
        if (hasPrev) Line(vh, prev, now, lineWidth, lineColor);
        prev = now; hasPrev = true;

        // Current-value dot.
        if (hasPrev) Dot(vh, prev, lineWidth * 1.6f, lineColor);
    }

    private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 dir = b - a;
        if (dir.sqrMagnitude < 0.0001f) return;
        Vector2 n = new Vector2(-dir.y, dir.x).normalized * (width * 0.5f);
        // Extend slightly so consecutive segments join without gaps.
        Vector2 ext = dir.normalized * (width * 0.25f);
        int i = vh.currentVertCount;
        vh.AddVert(a - ext - n, c, Vector4.zero);
        vh.AddVert(a - ext + n, c, Vector4.zero);
        vh.AddVert(b + ext + n, c, Vector4.zero);
        vh.AddVert(b + ext - n, c, Vector4.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    private static void Dot(VertexHelper vh, Vector2 center, float radius, Color c)
    {
        const int segments = 16;
        int start = vh.currentVertCount;
        vh.AddVert(center, c, Vector4.zero);
        for (int s = 0; s <= segments; s++)
        {
            float a = s * Mathf.PI * 2f / segments;
            vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector4.zero);
        }
        for (int s = 1; s <= segments; s++) vh.AddTriangle(start, start + s, start + s + 1);
    }
}
