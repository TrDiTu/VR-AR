using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Start screen: opens the AR scene; Android Back closes the app.</summary>
public class MenuView : MonoBehaviour
{
    public UnityEngine.UI.Button startButton;
    public UnityEngine.UI.Button libraryButton;
    public CanvasGroup content;
    [SerializeField] private string arSceneName = "Main";
    [SerializeField] private string librarySceneName = "Viewer";

    private bool loading;

    private void Awake()
    {
        startButton.onClick.AddListener(() => Load(arSceneName));
        if (libraryButton != null) libraryButton.onClick.AddListener(() => Load(librarySceneName));
        if (content != null) content.alpha = 0f;
    }

    private void Update()
    {
        if (content != null && content.alpha < 1f)
            content.alpha = Mathf.MoveTowards(content.alpha, 1f, Time.unscaledDeltaTime * 3f);

        // Ignore Back briefly after arriving: the same press that left the AR screen
        // can repeat here and would otherwise close the app.
        if (Time.timeSinceLevelLoad > 0.6f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Application.Quit();
    }

    private void Load(string sceneName)
    {
        if (loading) return;
        loading = true;
        startButton.interactable = false;
        if (libraryButton != null) libraryButton.interactable = false;
        SceneManager.LoadSceneAsync(sceneName);
    }
}
