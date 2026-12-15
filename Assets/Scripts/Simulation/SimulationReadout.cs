using DampedPendulumLab;
using HarmonicProjection;
using TextbookPendulum;
using TextbookSpring;
using UnityEngine;

/// <summary>
/// Read-only view of one apparatus for the data panel: a few live values and one
/// quantity to plot against time. Wraps the simulation components without changing them.
/// </summary>
public abstract class SimulationReadout
{
    public struct Stat
    {
        public string label;
        public string value;
        public Stat(string label, string value) { this.label = label; this.value = value; }
    }

    /// <summary>Axis caption of the plotted quantity, e.g. "x (cm)".</summary>
    public abstract string GraphLabel { get; }
    /// <summary>Current value of the plotted quantity, in GraphLabel units.</summary>
    public abstract float GraphValue { get; }
    /// <summary>Largest magnitude the plot should fit (half the vertical range).</summary>
    public abstract float GraphRange { get; }
    /// <summary>Seconds of history shown across the graph; 0 keeps the panel's default.</summary>
    public virtual float GraphWindow => 0f;
    /// <summary>Live values shown above the graph, already formatted.</summary>
    public abstract Stat[] Stats { get; }
    /// <summary>True while the apparatus is moving (the graph advances only then). A model hidden by another
    /// tab is inactive and frozen, so it must not count as running or the graph draws a flat line.</summary>
    public abstract bool IsRunning { get; }
    /// <summary>Start the experiment again from its initial state.</summary>
    public abstract void Restart();

    /// <summary>Finds the apparatus under root and wraps it, or returns null.</summary>
    public static SimulationReadout Find(GameObject root)
    {
        if (root == null) return null;
        var spring = root.GetComponentInChildren<VerticalSpring>(true);
        if (spring != null) return new SpringReadout(spring);
        var pendulum = root.GetComponentInChildren<SimplePendulum>(true);
        if (pendulum != null) return new PendulumReadout(pendulum);
        var damped = root.GetComponentInChildren<DampedPendulumExperiment>(true);
        if (damped != null) return new DampedReadout(damped);
        var projection = root.GetComponentInChildren<ProjectionExperiment>(true);
        if (projection != null) return new ProjectionReadout(projection);
        return null;
    }

    protected static string Cm(float metres) => $"{metres * 100f:+0.0;-0.0;0.0} cm";
    protected static string CmPerS(float metres) => $"{metres * 100f:+0;-0;0} cm/s";
    protected static string CmPerS2(float metres) => $"{metres * 100f:+0;-0;0} cm/s²";
    protected static string Seconds(float s) => $"{s:0.00} s";

    private sealed class SpringReadout : SimulationReadout
    {
        private readonly VerticalSpring s;
        public SpringReadout(VerticalSpring s) { this.s = s; }
        public override string GraphLabel => "x (cm)";
        public override float GraphValue => s.Displacement * 100f;
        public override float GraphRange => Mathf.Max(0.5f, s.EffectiveAmplitude * 100f);
        public override bool IsRunning => s.IsPlaying && s.isActiveAndEnabled;
        public override Stat[] Stats => new[]
        {
            new Stat("Li độ x", Cm(s.Displacement)),
            new Stat("Vận tốc v", CmPerS(s.Velocity)),
            new Stat("Gia tốc a", CmPerS2(s.Acceleration)),
            new Stat("Chu kỳ T", Seconds(s.Period)),
        };
        public override void Restart() { s.ResetSimulation(); s.Play(); }
    }

    private sealed class PendulumReadout : SimulationReadout
    {
        private readonly SimplePendulum p;
        public PendulumReadout(SimplePendulum p) { this.p = p; }
        public override string GraphLabel => "s (cm)";
        public override float GraphValue => p.ArcDisplacement * 100f;
        public override float GraphRange => Mathf.Max(0.5f, p.ActiveLength * p.amplitudeDegrees * Mathf.Deg2Rad * 100f);
        public override bool IsRunning => p.IsPlaying && p.isActiveAndEnabled;
        public override Stat[] Stats => new[]
        {
            new Stat("Li độ góc α", $"{p.AngleDegrees:+0.0;-0.0;0.0}°"),
            new Stat("Li độ cung s", Cm(p.ArcDisplacement)),
            new Stat("Vận tốc v", CmPerS(p.TangentialVelocity)),
            new Stat("Chu kỳ T", Seconds(p.Period)),
        };
        public override void Restart() { p.ResetSimulation(); p.Play(); }
    }

    private sealed class DampedReadout : SimulationReadout
    {
        private readonly DampedPendulumExperiment d;
        public DampedReadout(DampedPendulumExperiment d) { this.d = d; }
        public override string GraphLabel => "α (°)";
        public override float GraphValue => d.AngleRadians * Mathf.Rad2Deg;
        public override float GraphRange => Mathf.Max(1f, d.initialAngleDegrees);
        // The whole run (until the board reaches the end) fits the graph, like the paper trace in the textbook.
        public override float GraphWindow =>
            DampedPendulumExperiment.Travel / Mathf.Clamp(d.boardSpeed, 0.005f, 0.04f) / Mathf.Max(0.01f, d.playbackSpeed);
        public override bool IsRunning => d.IsRunning && d.isActiveAndEnabled;
        public override Stat[] Stats => new[]
        {
            new Stat("Li độ góc α", $"{d.AngleRadians * Mathf.Rad2Deg:+0.0;-0.0;0.0}°"),
            new Stat("Tốc độ góc ω", $"{d.AngularVelocity:+0.00;-0.00;0.00} rad/s"),
            new Stat("Chu kỳ T", Seconds(d.DampedPeriod)),
            new Stat("Thời gian", Seconds(d.ElapsedSeconds)),
        };
        public override void Restart() => d.RestartAndPlay();
    }

    private sealed class ProjectionReadout : SimulationReadout
    {
        private readonly ProjectionExperiment e;
        public ProjectionReadout(ProjectionExperiment e) { this.e = e; }
        public override string GraphLabel => "x (cm)";
        public override float GraphValue => e.Displacement * 100f;
        public override float GraphRange => Mathf.Max(0.5f, e.ActiveAmplitude * 100f);
        public override bool IsRunning => e.IsPlaying && e.isActiveAndEnabled;
        public override Stat[] Stats => new[]
        {
            new Stat("Li độ x", Cm(e.Displacement)),
            new Stat("Vận tốc v", CmPerS(e.Velocity)),
            new Stat("Gia tốc a", CmPerS2(e.Acceleration)),
            new Stat("Tần số f", $"{e.ActiveFrequencyHz:0.00} Hz"),
        };
        public override void Restart() { e.ResetSimulation(); e.Play(); }
    }
}
