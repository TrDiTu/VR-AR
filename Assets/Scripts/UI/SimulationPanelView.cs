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

    private void Awake()
    {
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

    private void Update()
    {
        if (readout == null) return;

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
