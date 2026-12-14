using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Textbook-style drawing of a simple pendulum: ceiling, string, bob, the vertical
/// rest line, ±α₀ guides, the dashed arc the bob travels on, the angle α and the
/// velocity arrow (tangent to the arc). Angles are drawn true to size; the string
/// length is drawn in proportion to l.
/// Labels: 0 = "O", 1 = "α₀", 2 = "l", 3 = "α".
/// </summary>
public class Pendulum2DGraphic : Sim2DGraphic
{
    /// <summary>Current angle in radians (+ is to the right).</summary>
    public float Angle { get; private set; }
    /// <summary>Angular amplitude in radians.</summary>
    public float AngleAmplitude { get; private set; } = 0.1f;
    /// <summary>String length as a fraction of the longest string the view supports (0..1).</summary>
    public float LengthFraction { get; private set; } = 0.5f;
    /// <summary>Velocity as a fraction of the largest speed (-1..1).</summary>
    public float Velocity { get; private set; }

    public const float BobRadius = 32f;

    public void SetState(float angle, float amplitude, float lengthFraction, float velocity)
    {
        Angle = angle; AngleAmplitude = amplitude; LengthFraction = Mathf.Clamp01(lengthFraction); Velocity = velocity;
        SetVerticesDirty();
    }

    public Vector2 Pivot(Rect r) => new Vector2(r.center.x, r.yMax - 40f);
    public float MaxLength(Rect r) => Mathf.Max(80f, r.height - 40f - BobRadius - 70f);
    public float LengthPixels(Rect r) => Mathf.Max(BobRadius * 1.8f, MaxLength(r) * LengthFraction);
    private static Vector2 Dir(float angle) => new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        Vector2 pivot = Pivot(r);
        float len = LengthPixels(r);
        Vector2 bob = pivot + Dir(Angle) * len;

        Ceiling(vh, pivot.x, pivot.y, 120f);

        // Rest line, ±α₀ guides and the arc of travel.
        Dashed(vh, pivot, pivot + Dir(0f) * (len + BobRadius + 24f), 3f, guideColor);
        Dashed(vh, pivot, pivot + Dir(AngleAmplitude) * len, 2f, guideColor);
        Dashed(vh, pivot, pivot + Dir(-AngleAmplitude) * len, 2f, guideColor);
        float down = -Mathf.PI * 0.5f;
        float extra = Mathf.Min(0.12f, 40f / len);
        Arc(vh, pivot, len, down - AngleAmplitude - extra, down + AngleAmplitude + extra, 2f, guideColor, dashed: true);

        // Angle α between the rest line and the string.
        float arcR = Mathf.Min(90f, len * 0.4f);
        if (Mathf.Abs(Angle) > 0.005f)
            Arc(vh, pivot, arcR, down, down + Angle, 3f, inkColor);

        // String and pivot.
        Line(vh, pivot, bob, 3f, inkColor);
        Disc(vh, pivot, 7f, inkColor);
        Bob(vh, bob, BobRadius);

        // Velocity arrow, tangent to the arc.
        float vLen = Velocity * 120f;
        if (Mathf.Abs(vLen) > 8f)
        {
            Vector2 tangent = new Vector2(Mathf.Cos(Angle), Mathf.Sin(Angle));
            Vector2 from = bob + tangent * (Mathf.Sign(vLen) * (BobRadius + 6f));
            Arrow(vh, from, from + tangent * vLen, 6f, 22f, velocityColor);
        }
    }

    public override void PlaceLabels()
    {
        Rect r = rectTransform.rect;
        Vector2 pivot = Pivot(r);
        float len = LengthPixels(r);
        float down = -Mathf.PI * 0.5f;
        SetLabel(0, pivot + Dir(0f) * (len + BobRadius + 44f));
        SetLabel(1, pivot + Dir(AngleAmplitude) * (len + BobRadius + 34f) + new Vector2(30f, 0f));
        SetLabel(2, pivot + Dir(Angle) * (len * 0.5f) + new Vector2(-34f, 0f));
        float arcR = Mathf.Min(90f, len * 0.4f);
        float mid = down + Angle * 0.5f;
        Vector2 alphaPos = pivot + new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * (arcR + 26f) + new Vector2(Mathf.Sign(Angle) * 26f, 0f);
        SetLabel(3, alphaPos);
        SetLabelVisible(3, Mathf.Abs(Angle) > 0.02f);
    }
}
