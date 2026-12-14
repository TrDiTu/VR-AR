/// <summary>Which interactive 2D simulation a lesson offers in the no-book viewer.</summary>
public enum Sim2DKind
{
    None = 0,
    /// <summary>Vertical spring oscillator: m, k, A.</summary>
    Spring = 1,
    /// <summary>Simple pendulum (small angles): l, g, α₀.</summary>
    Pendulum = 2,
    /// <summary>Damped spring oscillator: m, k, damping β.</summary>
    Damped = 3,
    /// <summary>Uniform circular motion and its projection on a diameter: A, ω, φ.</summary>
    Circle = 4,
}
