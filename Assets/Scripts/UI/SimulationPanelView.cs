using TMPro;
using UnityEngine;

/// <summary>
/// Live data card for an apparatus: four values and a scrolling graph of the main
/// quantity. Used on the AR screen and in the no-book viewer.
/// </summary>
public class SimulationPanelView : MonoBehaviour
{
    public TMP_Text[] statLabels = new TMP_Text[4];
    public TMP_Text[] statValues = new TMP_Text[4];
    public TMP_Text graphLabel;
    public LineGraph graph;
    public UnityEngine.UI.Button restartButton;

    private SimulationReadout readout;
    private float textTimer;

    public bool HasSimulation => readout != null;

    private float defaultWindow;

    private void Awake()
    {
        if (defaultWindow <= 0f) defaultWindow = graph.WindowSeconds;
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
    }

    /// <summary>Show data for the apparatus under root (null clears the panel).</summary>
    public void Bind(GameObject root)
    {
        readout = SimulationReadout.Find(root);
        graph.Clear();
        textTimer = 0f;
        if (readout == null) return;

        graph.Range = readout.GraphRange;
        if (defaultWindow <= 0f) defaultWindow = graph.WindowSeconds;   // Bind may run before Awake
        graph.WindowSeconds = readout.GraphWindow > 0f ? readout.GraphWindow : defaultWindow;
        graphLabel.text = readout.GraphLabel;
        RefreshText();
    }

    public void Restart()
    {
        if (readout == null) return;
        readout.Restart();
        graph.Clear();
        graph.Range = readout.GraphRange;
    }

    // LateUpdate: sample after the apparatus has advanced this frame. In Update the order against the
    // model's own Update is arbitrary, and on a long frame a stale value shows as a flat step in the graph.
    private void LateUpdate()
    {
        if (readout == null) return;

        // Re-read the range every frame: a model instantiated under an inactive parent has not run
        // Awake yet when Bind is called, so its amplitude (and the range) is still 0 at that point.
        float range = readout.GraphRange;
        if (!Mathf.Approximately(range, graph.Range)) graph.Range = range;

        if (readout.IsRunning) graph.AddSample(readout.GraphValue, Time.deltaTime);

        textTimer -= Time.unscaledDeltaTime;
        if (textTimer <= 0f)
        {
            textTimer = 0.1f;
            RefreshText();
        }
    }

    private void RefreshText()
    {
        SimulationReadout.Stat[] stats = readout.Stats;
        for (int i = 0; i < statValues.Length; i++)
        {
            bool has = i < stats.Length;
            if (statLabels[i] != null) statLabels[i].text = has ? stats[i].label : "";
            if (statValues[i] != null) statValues[i].text = has ? stats[i].value : "";
        }
    }
}
