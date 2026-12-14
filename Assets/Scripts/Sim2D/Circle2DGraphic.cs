using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Uniform circular motion and its projection, as in the textbook figure: point M moves
/// on a circle of radius A, P is its projection on the Ox axis, and a horizontal spring
/// oscillator underneath moves in step with P (x = A·cos(ωt + φ)).
/// Labels: 0 = "O", 1 = "M", 2 = "P", 3 = "x".
/// </summary>
public class Circle2DGraphic : Sim2DGraphic
{
    public Color pointColor = new Color(0.16f, 0.36f, 0.75f);

    /// <summary>Phase ωt + φ in radians (counter-clockwise from +x).</summary>
    public float Phase { get; private set; }
    /// <summary>Radius as a fraction of the largest radius the view supports (0..1).</summary>
    public float RadiusFraction { get; private set; } = 0.5f;

    public const float BobRadius = 26f;

    public void SetState(float phase, float radiusFraction)
    {
        Phase = phase; RadiusFraction = Mathf.Clamp01(radiusFraction);
        SetVerticesDirty();
    }

    public float MaxRadius(Rect r) => Mathf.Max(40f, Mathf.Min(r.width * 0.5f - 66f, r.height * 0.3f));
    // Centred in the space above the spring oscillator, keeping room for the labels on top.
    public Vector2 Center(Rect r) => new Vector2(r.center.x,
        Mathf.Min((SpringY(r) + 90f + r.yMax - 20f) * 0.5f, r.yMax - MaxRadius(r) - 56f));
    public float SpringY(Rect r) => r.yMin + 70f;
    private float RadiusPixels(Rect r) => Mathf.Max(8f, RadiusFraction * MaxRadius(r));

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        Vector2 c = Center(r);
        float maxR = MaxRadius(r);
        float rad = RadiusPixels(r);
        Vector2 u = new Vector2(Mathf.Cos(Phase), Mathf.Sin(Phase));
        Vector2 m = c + u * rad;
        Vector2 p = new Vector2(m.x, c.y);
        float springY = SpringY(r);
        Vector2 bob = new Vector2(m.x, springY);

        // Ox axis through the centre, and the circle M travels on.
        Line(vh, new Vector2(c.x - maxR - 36f, c.y), new Vector2(c.x + maxR + 36f, c.y), 3f, inkColor);
        Arrowhead(vh, new Vector2(c.x + maxR + 54f, c.y), Vector2.right, 20f, inkColor);
        Arc(vh, c, rad, 0f, Mathf.PI * 2f, 3f, WithAlpha(inkColor, 0.55f));
        // ±A ticks on the axis.
        Line(vh, new Vector2(c.x - rad, c.y - 10f), new Vector2(c.x - rad, c.y + 10f), 3f, inkColor);
        Line(vh, new Vector2(c.x + rad, c.y - 10f), new Vector2(c.x + rad, c.y + 10f), 3f, inkColor);

        // Phase angle at O, from Ox to OM.
        float shown = Mathf.Repeat(Phase, Mathf.PI * 2f);
        float arcR = Mathf.Min(44f, rad * 0.45f);
        if (shown > 0.03f) Arc(vh, c, arcR, 0f, shown, 3f, WithAlpha(pointColor, 0.8f));

        // Rotation direction: an arrowhead on the circle just ahead of M.
        float ahead = Phase + Mathf.Clamp(60f / rad, 0.25f, 0.9f);
        Vector2 aheadPos = c + new Vector2(Mathf.Cos(ahead), Mathf.Sin(ahead)) * rad;
        Arrowhead(vh, aheadPos, new Vector2(-Mathf.Sin(ahead), Mathf.Cos(ahead)), 18f, WithAlpha(inkColor, 0.55f));

        // OM, the projection line M→P, and the guide from P down to the spring's bob.
        Line(vh, c, m, 4f, pointColor);
        Dashed(vh, m, p, 3f, WithAlpha(bobColor, 0.8f));
        Dashed(vh, p, bob + new Vector2(0f, BobRadius + 4f), 2f, guideColor);
        // Equilibrium line shared by the projection and the spring oscillator.
        Dashed(vh, new Vector2(c.x, c.y - 14f), new Vector2(c.x, springY - BobRadius - 16f), 2f, guideColor);

        // Horizontal spring oscillator: wall on the left, bob under P.
        float wallX = r.xMin + 14f;
        Rect(vh, new Vector2(wallX - 10f, springY - 60f), new Vector2(wallX, springY + 60f), inkColor);
        for (float y = springY - 56f; y < springY + 60f; y += 22f)
            Line(vh, new Vector2(wallX - 10f, y), new Vector2(wallX - 26f, y + 14f), 3f, inkColor);
        Line(vh, new Vector2(wallX, springY - BobRadius - 4f), new Vector2(r.xMax - 16f, springY - BobRadius - 4f), 3f, WithAlpha(inkColor, 0.4f));
        Spring(vh, new Vector2(wallX, springY), new Vector2(bob.x - BobRadius, springY), 7, 16f, 3f, springColor);
        Bob(vh, bob, BobRadius);

        // Points: M on the circle, P on the axis, O at the centre.
        Disc(vh, c, 6f, inkColor);
        Disc(vh, m, 13f, pointColor);
        Disc(vh, p, 11f, bobColor);
    }

    public override void PlaceLabels()
    {
        Rect r = rectTransform.rect;
        Vector2 c = Center(r);
        float rad = RadiusPixels(r);
        Vector2 u = new Vector2(Mathf.Cos(Phase), Mathf.Sin(Phase));
        Vector2 m = c + u * rad;
        SetLabel(0, c + new Vector2(-24f, -28f));
        SetLabel(1, m + u * 38f);
        // P sits below the axis, or above it when M is below (so OM never covers the letter).
        SetLabel(2, new Vector2(m.x + 22f, c.y + (u.y >= 0f ? -30f : 30f)));
        SetLabel(3, new Vector2(c.x + MaxRadius(r) + 50f, c.y + 30f));
    }
}
