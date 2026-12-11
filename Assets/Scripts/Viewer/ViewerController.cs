using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// No-book mode: a list of lessons, and a detail screen that shows the lesson's 3D
/// model (orbit to inspect, live data) and/or its video full width.
/// </summary>
public class ViewerController : MonoBehaviour
{
    private enum Mode { Model, Video }

    [Header("Data")]
    public LessonCatalog catalog;
    [SerializeField] private string menuSceneName = "Menu";

    [Header("Scene")]
    public OrbitCameraController orbit;
    public Transform modelRoot;
    public VideoPlayer videoPlayer;
    public AudioSource narration;

    [Header("List screen")]
    public CanvasGroup listGroup;
    public UnityEngine.UI.Button listBackButton;
    public UnityEngine.UI.Button[] lessonButtons;

    [Header("Detail screen")]
    public CanvasGroup detailGroup;
    public RectTransform topBar;
    public RectTransform bottomBar;
    public UnityEngine.UI.Button detailBackButton;
    public TMP_Text titleText;
    public GameObject tabs;
    public UnityEngine.UI.Button modelTab;
    public UnityEngine.UI.Button videoTab;
    public UnityEngine.UI.Image modelTabBg;
    public UnityEngine.UI.Image videoTabBg;
    public TMP_Text modelTabLabel;
    public TMP_Text videoTabLabel;
    public CanvasGroup gestureHint;

    [Header("Video view")]
    public CanvasGroup videoGroup;
    public UnityEngine.UI.RawImage videoImage;
    public UnityEngine.UI.AspectRatioFitter videoAspect;
    public UnityEngine.UI.Button videoPlayButton;
    public UnityEngine.UI.Image videoPlayIcon;
    public UnityEngine.UI.Button videoReplayButton;

    [Header("Bottom bar")]
    public UnityEngine.UI.Button dataButton;
    public UnityEngine.UI.Image dataIcon;
    public UnityEngine.UI.Button narrationButton;
    public UnityEngine.UI.Image narrationIcon;
    public TMP_Text narrationLabel;
    public Sprite playIcon;
    public Sprite pauseIcon;
    public CanvasGroup dataGroup;
    public SimulationPanelView dataPanel;

    private int current = -1;
    private Mode mode;
    private GameObject modelInstance;
    private RenderTexture videoTexture;
    private bool dataOpen;
    private bool videoFinished;
    private float hintTimer;

    private void Awake()
    {
        listBackButton.onClick.AddListener(() => SceneManager.LoadScene(menuSceneName));
        detailBackButton.onClick.AddListener(ShowList);
        for (int i = 0; i < lessonButtons.Length; i++)
        {
            int index = i;
            lessonButtons[i].onClick.AddListener(() => Open(index));
        }
        modelTab.onClick.AddListener(() => SetMode(Mode.Model));
        videoTab.onClick.AddListener(() => SetMode(Mode.Video));
        videoPlayButton.onClick.AddListener(ToggleVideo);
        videoReplayButton.onClick.AddListener(ReplayVideo);
        dataButton.onClick.AddListener(() => { dataOpen = !dataOpen; RefreshBottom(); UpdateViewport(); });
        narrationButton.onClick.AddListener(ToggleNarration);

        videoTexture = new RenderTexture(1280, 720, 0) { name = "ViewerVideo" };
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoTexture;
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.loopPointReached += _ => { videoFinished = true; RefreshVideoControls(); };
        videoImage.texture = videoTexture;
        narration.playOnAwake = false;
        narration.loop = false;

        ShowList();
    }

    private void OnDestroy()
    {
        if (videoTexture != null) videoTexture.Release();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Time.timeSinceLevelLoad > 0.6f)
        {
            if (current >= 0) ShowList();
            else SceneManager.LoadScene(menuSceneName);
        }

        if (current >= 0 && narrationLabel != null)
        {
            bool playing = narration.isPlaying;
            narrationIcon.sprite = playing ? pauseIcon : playIcon;
            narrationLabel.text = playing ? "Dừng thuyết minh" : "Nghe thuyết minh";
        }

        if (gestureHint != null && hintTimer > 0f)
        {
            hintTimer -= Time.unscaledDeltaTime;
            gestureHint.alpha = Mathf.Clamp01(hintTimer / 0.6f);
        }
    }

    // ---------------------------------------------------------------- navigation

    private void ShowList()
    {
        current = -1;
        StopMedia();
        if (modelInstance != null) Destroy(modelInstance);
        modelInstance = null;
        dataPanel.Bind(null);
        orbit.InputEnabled = false;
        SetGroup(listGroup, true);
        SetGroup(detailGroup, false);
        SetGroup(videoGroup, false);
        SetGroup(dataGroup, false);
    }

    private void Open(int index)
    {
        LessonCatalog.Lesson lesson = catalog.lessons[index];
        current = index;
        titleText.text = lesson.title;

        if (modelInstance != null) Destroy(modelInstance);
        modelInstance = null;
        if (lesson.HasModel)
        {
            modelInstance = Instantiate(lesson.model, modelRoot);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            Canvas.ForceUpdateCanvases();
            UpdateViewport();
            orbit.Frame(ComputeBounds(modelInstance));
        }
        dataPanel.Bind(modelInstance);

        videoPlayer.clip = lesson.video;
        videoFinished = false;
        narration.clip = lesson.narration;

        tabs.SetActive(lesson.HasModel && lesson.HasVideo);
        dataOpen = false;
        SetGroup(listGroup, false);
        SetGroup(detailGroup, true);
        SetMode(lesson.HasModel ? Mode.Model : Mode.Video);
    }

    private void SetMode(Mode newMode)
    {
        LessonCatalog.Lesson lesson = catalog.lessons[current];
        mode = newMode;
        bool showModel = mode == Mode.Model && lesson.HasModel;

        modelRoot.gameObject.SetActive(showModel);
        orbit.InputEnabled = showModel;
        SetGroup(videoGroup, !showModel);

        if (showModel)
        {
            if (videoPlayer.isPlaying) videoPlayer.Pause();
            hintTimer = 3.5f;
        }
        else
        {
            hintTimer = 0f;
            if (gestureHint != null) gestureHint.alpha = 0f;
            if (lesson.HasVideo && !videoPlayer.isPlaying && !videoFinished && !narration.isPlaying) videoPlayer.Play();
        }

        StyleTab(modelTabBg, modelTabLabel, mode == Mode.Model);
        StyleTab(videoTabBg, videoTabLabel, mode == Mode.Video);
        RefreshVideoControls();
        RefreshBottom();
    }

    // ---------------------------------------------------------------- media

    private void ToggleVideo()
    {
        if (videoPlayer.clip == null) return;
        if (videoPlayer.isPlaying) videoPlayer.Pause();
        else if (videoFinished) ReplayVideo();
        else { narration.Stop(); videoPlayer.Play(); }
        RefreshVideoControls();
    }

    private void ReplayVideo()
    {
        if (videoPlayer.clip == null) return;
        narration.Stop();
        videoFinished = false;
        videoPlayer.frame = 0;
        videoPlayer.Play();
        RefreshVideoControls();
    }

    private void ToggleNarration()
    {
        if (narration.clip == null) return;
        if (narration.isPlaying) { narration.Stop(); return; }
        if (videoPlayer.isPlaying) videoPlayer.Pause();
        narration.Play();
        RefreshVideoControls();
    }

    private void StopMedia()
    {
        narration.Stop();
        videoPlayer.Stop();
    }

    // ---------------------------------------------------------------- view state

    private void RefreshVideoControls()
    {
        videoPlayIcon.sprite = videoPlayer.isPlaying ? pauseIcon : playIcon;
    }

    private void RefreshBottom()
    {
        if (current < 0) return;
        LessonCatalog.Lesson lesson = catalog.lessons[current];
        bool hasData = mode == Mode.Model && dataPanel.HasSimulation;
        dataButton.gameObject.SetActive(hasData);
        dataIcon.color = dataOpen ? UITheme.Accent : UITheme.Ink;
        narrationButton.gameObject.SetActive(lesson.narration != null);
        SetGroup(dataGroup, hasData && dataOpen);
    }

    /// <summary>Tell the camera which part of the screen is free of UI, so the model sits there.</summary>
    private void UpdateViewport()
    {
        if (current < 0) return;
        var canvas = GetComponent<Canvas>();
        bool overlay = canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.worldCamera == null;
        float height = overlay ? Screen.height : canvas.worldCamera.pixelHeight;

        float ScreenY(Vector3 world) => overlay ? world.y
            : RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, world).y;

        RectTransform upperUi = tabs.activeSelf ? (RectTransform)tabs.transform : topBar;
        RectTransform lowerUi = dataGroup.alpha > 0.5f ? (RectTransform)dataPanel.transform : bottomBar;
        upperUi.GetWorldCorners(corners);
        float top = ScreenY(corners[0]);
        lowerUi.GetWorldCorners(corners);
        float bottom = ScreenY(corners[1]);
        orbit.SetViewport(bottom / height, top / height);
    }

    private static readonly Vector3[] corners = new Vector3[4];

    private static void StyleTab(UnityEngine.UI.Image bg, TMP_Text label, bool selected)
    {
        bg.color = selected ? Color.white : new Color(1f, 1f, 1f, 0f);
        label.color = selected ? UITheme.Ink : UITheme.InkMuted;
    }

    private static void SetGroup(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private static Bounds ComputeBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(root.transform.position, Vector3.one * 0.5f);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
