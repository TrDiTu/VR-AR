using TMPro;
using UnityEngine;

/// <summary>
/// Interactive 2D spring oscillator: the user sets mass, stiffness and amplitude with
/// sliders; the drawing, x(t) graph and derived quantities (T, f, v_max, W) update live.
/// x = A·cos(ωt), ω = √(k/m), positive x downward, released from x = +A.
/// </summary>
public class Spring2DSimulation : MonoBehaviour
{
    public const float MaxAmplitudeCm = 10f;

    [Header("Inputs")]
    public UnityEngine.UI.Slider massSlider;
    public UnityEngine.UI.Slider stiffnessSlider;
    public UnityEngine.UI.Slider amplitudeSlider;
    public TMP_Text massValue;
    public TMP_Text stiffnessValue;
    public TMP_Text amplitudeValue;

    [Header("Outputs")]
    public Spring2DGraphic drawing;
    public LineGraph graph;
    public TMP_Text graphLabel;
    public TMP_Text[] statLabels = new TMP_Text[4];
    public TMP_Text[] statValues = new TMP_Text[4];
    public RectTransform labelO, labelPlusA, labelMinusA, labelX;

    [Header("Playback")]
    public UnityEngine.UI.Button playButton;
    public UnityEngine.UI.Image playIcon;
    public Sprite playSprite, pauseSprite;
    public UnityEngine.UI.Button resetButton;
    public UnityEngine.UI.Button speedButton;
    public TMP_Text speedLabel;

    private float mass = 0.2f, stiffness = 10f, amplitudeCm = 5f;
    private float time;
    private bool playing = true;
    private bool slow;

    public float Omega => Mathf.Sqrt(stiffness / mass);
    public float Period => 2f * Mathf.PI / Omega;

    private void Awake()
    {
        Setup(massSlider, 0.05f, 1f, mass, v => { mass = Snap(v, 0.05f); Restart(); });
        Setup(stiffnessSlider, 5f, 100f, stiffness, v => { stiffness = Mathf.Round(v); Restart(); });
        Setup(amplitudeSlider, 1f, MaxAmplitudeCm, amplitudeCm, v => { amplitudeCm = Snap(v, 0.5f); Restart(); });
        playButton.onClick.AddListener(() => { playing = !playing; RefreshPlayback(); });
        resetButton.onClick.AddListener(Restart);
        speedButton.onClick.AddListener(() => { slow = !slow; RefreshPlayback(); });

        statLabels[0].text = "Chu kỳ T";
        statLabels[1].text = "Tần số f";
        statLabels[2].text = "Vận tốc cực đại";
        statLabels[3].text = "Cơ năng W";
        graphLabel.text = "x (cm)";
    }

    private void OnEnable()
    {
        Restart();
        playing = true;
        RefreshPlayback();
    }

    /// <summary>Back to x = +A at t = 0 with the current parameters.</summary>
    public void Restart()
    {
        time = 0f;
        graph.Clear();
        graph.Range = MaxAmplitudeCm;
        // Show about three periods, within limits that keep the curve readable.
        graph.WindowSeconds = Mathf.Clamp(Period * 3f, 1.2f, 8f) * (slow ? 0.25f : 1f);
        RefreshInputs();
        RefreshStats();
        Step(0f);
    }

    private void Update()
    {
        if (!playing) return;
        float dt = Time.deltaTime * (slow ? 0.25f : 1f);
        Step(dt);
    }

    private void Step(float dt)
    {
        time += dt;
        float w = Omega;
        float x = amplitudeCm * Mathf.Cos(w * time);
        float v = -amplitudeCm * w * Mathf.Sin(w * time);
        drawing.SetState(x / MaxAmplitudeCm, amplitudeCm / MaxAmplitudeCm, v / (amplitudeCm * w));
        if (dt > 0f) graph.AddSample(x, dt);
        PlaceLabels();
    }

    private void RefreshInputs()
    {
        massValue.text = $"{mass:0.00} kg";
        stiffnessValue.text = $"{stiffness:0} N/m";
        amplitudeValue.text = $"{amplitudeCm:0.0} cm";
    }

    private void RefreshStats()
    {
        float w = Omega;
        float a = amplitudeCm / 100f;
        statValues[0].text = $"{Period:0.00} s";
        statValues[1].text = $"{1f / Period:0.00} Hz";
        statValues[2].text = $"{w * a * 100f:0} cm/s";
        statValues[3].text = $"{0.5f * stiffness * a * a * 1000f:0.0} mJ";
    }

    private void RefreshPlayback()
    {
        playIcon.sprite = playing ? pauseSprite : playSprite;
        speedLabel.text = slow ? "Chậm ×¼" : "Tốc độ ×1";
        graph.WindowSeconds = Mathf.Clamp(Period * 3f, 1.2f, 8f) * (slow ? 0.25f : 1f);
    }

    private void PlaceLabels()
    {
        Rect r = drawing.rectTransform.rect;
        float eq = drawing.EquilibriumY(r);
        float a = amplitudeCm / MaxAmplitudeCm * drawing.AmplitudePixels(r);
        float right = r.xMax - 30f;
        Set(labelO, drawing.AxisX(r) - 30f, eq);
        Set(labelPlusA, right, eq - a);
        Set(labelMinusA, right, eq + a);
        Set(labelX, drawing.AxisX(r) - 28f, eq - drawing.AmplitudePixels(r) - 46f);
    }

    private static void Set(RectTransform label, float x, float y)
    {
        if (label != null) label.anchoredPosition = new Vector2(x, y);
    }

    private static void Setup(UnityEngine.UI.Slider slider, float min, float max, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(onChange);
    }

    private static float Snap(float v, float step) => Mathf.Round(v / step) * step;
}
