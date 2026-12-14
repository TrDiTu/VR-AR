using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Textbook-style drawing of a vertical spring oscillator: ceiling support, zig-zag
/// spring, bob, equilibrium line O, ±A guides, a displacement axis and the velocity arrow.
/// For damped oscillations the bob hangs in a liquid tank whose tint shows the damping.
/// Positions are schematic: the largest amplitude maps to a fixed share of the height.
/// Labels: 0 = "O", 1 = "+A", 2 = "−A", 3 = "x".
/// </summary>
public class Spring2DGraphic : Sim2DGraphic
{
    public Color liquidColor = new Color(0.25f, 0.55f, 0.85f);

    /// <summary>Displacement as a fraction of the largest amplitude the view supports (-1..1, + is down).</summary>
    public float Displacement { get; private set; }
    /// <summary>Current amplitude (or damped envelope) as a fraction of the largest amplitude (0..1).</summary>
    public float Amplitude { get; private set; } = 0.5f;
    /// <summary>Velocity as a fraction of the largest possible velocity (-1..1).</summary>
    public float Velocity { get; private set; }
    /// <summary>Draw the liquid tank around the bob (damped mode).</summary>
    public bool ShowTank { get; private set; }
    /// <summary>Damping strength 0..1, shown as the liquid's opacity.</summary>
    public float Damping { get; private set; }

    public const float BobRadius = 40f;

    public void SetState(float displacement, float amplitude, float velocity)
    {
        Displacement = displacement; Amplitude = amplitude; Velocity = velocity;
        SetVerticesDirty();
    }

    public void SetTank(bool show, float damping)
    {
        ShowTank = show; Damping = Mathf.Clamp01(damping);
        SetVerticesDirty();
    }

    // Layout shared with the label positions.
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

        // Liquid tank behind the bob: the darker the liquid, the stronger the drag.
        float tankHalf = 92f;
        float tankTop = eqY + ampPx + BobRadius + 26f;
        float tankBottom = eqY - ampPx - BobRadius - 24f;
        if (ShowTank)
        {
            float fillTop = tankTop - 22f;
            Rect(vh, new Vector2(cx - tankHalf, tankBottom), new Vector2(cx + tankHalf, fillTop),
                WithAlpha(liquidColor, 0.06f + 0.30f * Damping));
            Line(vh, new Vector2(cx - tankHalf, fillTop), new Vector2(cx + tankHalf, fillTop), 2f,
                WithAlpha(liquidColor, 0.25f + 0.5f * Damping));
        }

        Ceiling(vh, cx, supportY, 120f);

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
        Line(vh, new Vector2(ax, bobY), new Vector2(cx - BobRadius - 6f, bobY), 2f, WithAlpha(bobColor, 0.45f));
        Disc(vh, new Vector2(ax, bobY), 7f, bobColor);

        Spring(vh, new Vector2(cx, supportY), new Vector2(cx, bobY + BobRadius), 12, 34f, 4f, springColor);
        Bob(vh, new Vector2(cx, bobY), BobRadius);

        // Tank walls in front of the liquid edge.
        if (ShowTank)
        {
            Color glass = WithAlpha(inkColor, 0.55f);
            Line(vh, new Vector2(cx - tankHalf, tankTop), new Vector2(cx - tankHalf, tankBottom), 4f, glass);
            Line(vh, new Vector2(cx + tankHalf, tankTop), new Vector2(cx + tankHalf, tankBottom), 4f, glass);
            Line(vh, new Vector2(cx - tankHalf, tankBottom), new Vector2(cx + tankHalf, tankBottom), 4f, glass);
        }

        // Velocity arrow beside the bob (+ velocity is downward).
        float len = Velocity * 120f;
        if (Mathf.Abs(len) > 8f)
        {
            float vx = cx + BobRadius + (ShowTank ? 70f : 36f);
            Arrow(vh, new Vector2(vx, bobY), new Vector2(vx, bobY - len), 6f, 22f, velocityColor);
        }
    }

    public override void PlaceLabels()
    {
        Rect r = rectTransform.rect;
        float eq = EquilibriumY(r);
        float a = Amplitude * AmplitudePixels(r);
        float right = r.xMax - 30f;
        SetLabel(0, new Vector2(AxisX(r) - 30f, eq));
        SetLabel(1, new Vector2(right, eq - a));
        SetLabel(2, new Vector2(right, eq + a));
        SetLabel(3, new Vector2(AxisX(r) - 28f, eq - AmplitudePixels(r) - 46f));
    }
}
