using TMPro;
using UnityEngine;

/// <summary>
/// Interactive 2D simulations for the no-book viewer. One panel serves every kind:
/// the three sliders, four readouts, x(t) graph and drawing are reconfigured by SetKind.
/// Motion uses closed-form solutions, as the 3D models do:
///   Spring    x = A·cos(ωt + φ), ω = √(k/m) (positive x downward; φ = 0 starts at x = +A)
///   Pendulum  α = α₀·cos(ωt + φ), ω = √(g/l) (small angles, g = 9.8 m/s²; m only changes the energy)
///   Damped    x = A₀·e^(−βt)·(cos ω_d t + β/ω_d·sin ω_d t), ω_d = √(ω₀² − β²)
///   Circle    x = A·cos(ωt + φ), the projection of uniform circular motion
/// </summary>
public class Sim2DSimulation : MonoBehaviour
{
    [Header("Inputs")]
    [Tooltip("Up to four parameter rows; kinds with fewer parameters hide the extra rows.")]
    public UnityEngine.UI.Slider[] sliders = new UnityEngine.UI.Slider[4];
    public TMP_Text[] sliderLabels = new TMP_Text[4];
    public TMP_Text[] sliderValues = new TMP_Text[4];
    [Tooltip("Layout element of the parameter card; its height follows the number of visible rows.")]
    public UnityEngine.UI.LayoutElement controlsLayout;
    public float controlsBaseHeight = 136f;
    public float sliderRowHeight = 122f;

    [Header("Drawings (one per kind)")]
    public Spring2DGraphic springDrawing;
    public Pendulum2DGraphic pendulumDrawing;
    public Circle2DGraphic circleDrawing;

    [Header("Outputs")]
    public LineGraph graph;
    public TMP_Text graphLabel;
    public TMP_Text[] statLabels = new TMP_Text[4];
    public TMP_Text[] statValues = new TMP_Text[4];

    [Header("Playback")]
    public UnityEngine.UI.Button playButton;
    public UnityEngine.UI.Image playIcon;
    public Sprite playSprite, pauseSprite;
    public UnityEngine.UI.Button resetButton;
    public UnityEngine.UI.Button speedButton;
    public TMP_Text speedLabel;

    // ------------------------------------------------------------------ parameters

    private struct Param
    {
        public string label, format;
        public float min, max, initial, step;
        public Param(string label, float min, float max, float initial, float step, string format)
        { this.label = label; this.min = min; this.max = max; this.initial = initial; this.step = step; this.format = format; }
    }

    // Slider sets per kind. Units are in the format strings (rich text is fine).
    private static readonly Param PhaseParam = new Param("Pha ban đầu φ", -180f, 180f, 0f, 15f, "{0:0}°");
    private static readonly Param[] SpringParams =
    {
        new Param("Khối lượng m", 0.05f, 1f, 0.2f, 0.05f, "{0:0.00} kg"),
        new Param("Độ cứng k", 5f, 100f, 10f, 1f, "{0:0} N/m"),
        new Param("Biên độ A", 1f, 10f, 5f, 0.5f, "{0:0.0} cm"),
        PhaseParam,
    };
    private static readonly Param[] PendulumParams =
    {
        new Param("Chiều dài dây l", 0.25f, 2f, 1f, 0.05f, "{0:0.00} m"),
        new Param("Khối lượng vật m", 0.05f, 1f, 0.2f, 0.05f, "{0:0.00} kg"),
        new Param("Biên độ góc α<sub>0</sub>", 2f, 10f, 6f, 0.5f, "{0:0.0}°"),
        PhaseParam,
    };
    private static readonly Param[] DampedParams =
    {
        new Param("Khối lượng m", 0.05f, 1f, 0.2f, 0.05f, "{0:0.00} kg"),
        new Param("Độ cứng k", 5f, 100f, 10f, 1f, "{0:0} N/m"),
        new Param("Hệ số cản β", 0f, 1.5f, 0.3f, 0.05f, "{0:0.00} s<sup>-1</sup>"),
    };
    private static readonly Param[] CircleParams =
    {
        new Param("Bán kính = biên độ A", 2f, 10f, 6f, 0.5f, "{0:0.0} cm"),
        new Param("Tốc độ góc ω", 0.5f, 6f, 2f, 0.1f, "{0:0.0} rad/s"),
        new Param("Pha ban đầu φ", -180f, 180f, 0f, 15f, "{0:0}°"),
    };

    public const float MaxAmplitudeCm = 10f;   // spring and circle views
    public const float DampedStartCm = 8f;      // damped oscillator starts here
    private const float MaxLength = 2f;         // longest pendulum string (m)
    private const float Gravity = 9.8f;         // m/s², fixed: the lesson is about pendulums on Earth
    private const float MaxAngleDeg = 10f;      // graph range for the pendulum

    private Sim2DKind kind = Sim2DKind.Spring;
    private Param[] parameters = SpringParams;
    private readonly float[] values = new float[4];
    private float time;
    private bool playing = true;
    private bool slow;
    private bool initialized;
    private bool configuring;   // changing a slider's range fires onValueChanged; ignore those

    public Sim2DKind Kind => kind;

    private float P0 => values[0];
    private float P1 => values[1];
    private float P2 => values[2];
    private float P3 => values[3];
    /// <summary>Initial phase φ in radians (spring and pendulum; 0 for the other kinds).</summary>
    private float Phi => (kind == Sim2DKind.Spring || kind == Sim2DKind.Pendulum) ? P3 * Mathf.Deg2Rad : 0f;

    /// <summary>Angular frequency of the undamped motion (rad/s).</summary>
    private float Omega0
    {
        get
        {
            switch (kind)
            {
                case Sim2DKind.Pendulum: return Mathf.Sqrt(Gravity / P0);
                case Sim2DKind.Circle: return P1;
                default: return Mathf.Sqrt(P1 / P0);   // spring, damped: √(k/m)
            }
        }
    }

    /// <summary>Damped angular frequency (equals ω₀ for the other kinds).</summary>
    private float OmegaD => kind == Sim2DKind.Damped
        ? Mathf.Sqrt(Mathf.Max(0.0001f, Omega0 * Omega0 - P2 * P2))
        : Omega0;

    public float Period => 2f * Mathf.PI / OmegaD;

    // ------------------------------------------------------------------ lifecycle

    private void Awake()
    {
        for (int i = 0; i < sliders.Length; i++)
        {
            int index = i;
            sliders[i].onValueChanged.AddListener(v =>
            {
                if (configuring || index >= parameters.Length) return;
                values[index] = Snap(v, parameters[index].step);
                Restart();
            });
        }
        playButton.onClick.AddListener(() => { playing = !playing; RefreshPlayback(); });
        resetButton.onClick.AddListener(Restart);
        speedButton.onClick.AddListener(() => { slow = !slow; RefreshPlayback(); });
        initialized = true;
        ApplyKind();
    }

    // Each time the tab is shown: same parameters, motion from t = 0.
    private void OnEnable()
    {
        playing = true;
        Restart();
    }

    /// <summary>Switch to another simulation; sliders go back to that kind's defaults.</summary>
    public void SetKind(Sim2DKind newKind)
    {
        if (newKind == Sim2DKind.None) newKind = Sim2DKind.Spring;
        kind = newKind;
        if (!initialized) return;    // applied in Awake
        ApplyKind();
        if (isActiveAndEnabled) Restart();
    }

    private void ApplyKind()
    {
        switch (kind)
        {
            case Sim2DKind.Pendulum: parameters = PendulumParams; break;
            case Sim2DKind.Damped: parameters = DampedParams; break;
            case Sim2DKind.Circle: parameters = CircleParams; break;
            default: parameters = SpringParams; break;
        }
        configuring = true;
        for (int i = 0; i < sliders.Length; i++)
        {
            bool used = i < parameters.Length;
            GameObject row = sliders[i].transform.parent.gameObject;   // label + slider block
            if (row.activeSelf != used) row.SetActive(used);
            if (!used) continue;
            Param p = parameters[i];
            values[i] = p.initial;
            // Widen first so neither bound clamps the value mid-change, then narrow.
            sliders[i].minValue = Mathf.Min(sliders[i].minValue, p.min);
            sliders[i].maxValue = Mathf.Max(sliders[i].maxValue, p.max);
            sliders[i].minValue = p.min;
            sliders[i].maxValue = p.max;
            sliders[i].SetValueWithoutNotify(p.initial);
            sliderLabels[i].text = p.label;
        }
        configuring = false;
        if (controlsLayout != null)
        {
            float h = controlsBaseHeight + parameters.Length * sliderRowHeight;
            controlsLayout.minHeight = controlsLayout.preferredHeight = h;
        }

        bool spring = kind == Sim2DKind.Spring || kind == Sim2DKind.Damped;
        Show(springDrawing, spring);
        Show(pendulumDrawing, kind == Sim2DKind.Pendulum);
        Show(circleDrawing, kind == Sim2DKind.Circle);
        if (springDrawing != null) springDrawing.SetTank(kind == Sim2DKind.Damped, 0f);

        string[] stats;
        switch (kind)
        {
            case Sim2DKind.Pendulum:
                stats = new[] { "Chu kỳ T", "Tần số f", "Tốc độ cực đại", "Cơ năng W" };
                graphLabel.text = "α (°)";
                break;
            case Sim2DKind.Damped:
                stats = new[] { "Chu kỳ T", "Thời gian t", "Biên độ hiện tại", "Cơ năng còn lại" };
                graphLabel.text = "x (cm)";
                break;
            case Sim2DKind.Circle:
                stats = new[] { "Chu kỳ T", "Tốc độ cực đại", "Li độ x", "Pha ωt + φ" };
                graphLabel.text = "x (cm)";
                break;
            default:
                stats = new[] { "Chu kỳ T", "Tần số f", "Vận tốc cực đại", "Cơ năng W" };
                graphLabel.text = "x (cm)";
                break;
        }
        for (int i = 0; i < statLabels.Length && i < stats.Length; i++) statLabels[i].text = stats[i];
    }

    private static void Show(Component c, bool visible)
    {
        if (c != null && c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
    }

    // ------------------------------------------------------------------ simulation

    /// <summary>Back to t = 0 with the current parameters.</summary>
    public void Restart()
    {
        time = 0f;
        graph.Clear();
        graph.Range = kind == Sim2DKind.Pendulum ? MaxAngleDeg : MaxAmplitudeCm;
        RefreshInputs();
        RefreshPlayback();
        Step(0f);
    }

    private void Update()
    {
        if (!playing) return;
        Step(Time.deltaTime * (slow ? 0.25f : 1f));
    }

    private void Step(float dt)
    {
        time += dt;
        float t = time;
        float plotted;
        switch (kind)
        {
            case Sim2DKind.Pendulum:
            {
                float w = Omega0;
                float a0 = P2 * Mathf.Deg2Rad;
                float angle = a0 * Mathf.Cos(w * t + Phi);
                float rate = -a0 * w * Mathf.Sin(w * t + Phi);
                pendulumDrawing.SetState(angle, a0, P0 / MaxLength, a0 > 0f ? rate / (a0 * w) : 0f);
                plotted = angle * Mathf.Rad2Deg;
                break;
            }
            case Sim2DKind.Damped:
            {
                float b = P2, wd = OmegaD, w0 = Omega0;
                float env = DampedStartCm * Mathf.Exp(-b * t);
                float cos = Mathf.Cos(wd * t), sin = Mathf.Sin(wd * t);
                float x = env * (cos + b / wd * sin);
                // dx/dt = −A₀·e^(−βt)·(ω₀²/ω_d)·sin(ω_d t)
                float v = -DampedStartCm * Mathf.Exp(-b * t) * (w0 * w0 / wd) * sin;
                springDrawing.SetState(x / MaxAmplitudeCm, env / MaxAmplitudeCm, v / (DampedStartCm * w0));
                springDrawing.SetTank(true, b / DampedParams[2].max);
                plotted = x;
                RefreshDampedStats(env);
                break;
            }
            case Sim2DKind.Circle:
            {
                float phase = P1 * t + P2 * Mathf.Deg2Rad;
                circleDrawing.SetState(phase, P0 / MaxAmplitudeCm);
                plotted = P0 * Mathf.Cos(phase);
                statValues[2].text = $"{plotted:+0.0;−0.0;0.0} cm";
                statValues[3].text = $"{Mathf.Repeat(phase * Mathf.Rad2Deg, 360f):0}°";
                break;
            }
            default:
            {
                float w = Omega0;
                float x = P2 * Mathf.Cos(w * t + Phi);
                float v = -P2 * w * Mathf.Sin(w * t + Phi);
                springDrawing.SetState(x / MaxAmplitudeCm, P2 / MaxAmplitudeCm, v / (P2 * w));
                plotted = x;
                break;
            }
        }
        if (dt > 0f) graph.AddSample(plotted, dt);
        ActiveDrawing()?.PlaceLabels();
    }

    private Sim2DGraphic ActiveDrawing()
    {
        switch (kind)
        {
            case Sim2DKind.Pendulum: return pendulumDrawing;
            case Sim2DKind.Circle: return circleDrawing;
            default: return springDrawing;
        }
    }

    // ------------------------------------------------------------------ readouts

    private void RefreshInputs()
    {
        for (int i = 0; i < sliderValues.Length && i < parameters.Length; i++)
            sliderValues[i].text = string.Format(parameters[i].format, values[i]);

        float T = Period;
        switch (kind)
        {
            case Sim2DKind.Pendulum:
            {
                float l = P0, m = P1, g = Gravity, a0 = P2 * Mathf.Deg2Rad;
                statValues[0].text = $"{T:0.00} s";
                statValues[1].text = $"{1f / T:0.00} Hz";
                // Exact speed at the bottom from energy conservation: v = √(2gl(1 − cos α₀)).
                statValues[2].text = $"{Mathf.Sqrt(2f * g * l * (1f - Mathf.Cos(a0))) * 100f:0} cm/s";
                // Mechanical energy W = mgl(1 − cos α₀): grows with m, while T does not change.
                statValues[3].text = $"{m * g * l * (1f - Mathf.Cos(a0)) * 1000f:0.0} mJ";
                break;
            }
            case Sim2DKind.Damped:
                statValues[0].text = $"{T:0.00} s";
                RefreshDampedStats(DampedStartCm);
                break;
            case Sim2DKind.Circle:
                statValues[0].text = $"{T:0.00} s";
                statValues[1].text = $"{P1 * P0:0} cm/s";
                break;
            default:
            {
                float a = P2 / 100f;
                statValues[0].text = $"{T:0.00} s";
                statValues[1].text = $"{1f / T:0.00} Hz";
                statValues[2].text = $"{Omega0 * a * 100f:0} cm/s";
                statValues[3].text = $"{0.5f * P1 * a * a * 1000f:0.0} mJ";
                break;
            }
        }
    }

    private void RefreshDampedStats(float envelopeCm)
    {
        statValues[1].text = $"{time:0.0} s";
        statValues[2].text = $"{envelopeCm:0.0} cm";
        // Energy follows the square of the amplitude envelope.
        float ratio = envelopeCm / DampedStartCm;
        statValues[3].text = $"{ratio * ratio * 100f:0}%";
    }

    private void RefreshPlayback()
    {
        playIcon.sprite = playing ? pauseSprite : playSprite;
        speedLabel.text = slow ? "Chậm ×¼" : "Tốc độ ×1";
        graph.WindowSeconds = WindowSeconds() * (slow ? 0.25f : 1f);
    }

    /// <summary>About three periods, within limits that keep the curve readable; longer when damped so the decay shows.</summary>
    private float WindowSeconds() => kind == Sim2DKind.Damped
        ? Mathf.Clamp(Period * 6f, 4f, 12f)
        : Mathf.Clamp(Period * 3f, 1.2f, 8f);

    private static float Snap(float v, float step) => Mathf.Round(v / step) * step;
}
