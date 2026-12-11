using TMPro;
using UnityEngine;

/// <summary>
/// Overlay for the AR screen. Reads ARSessionController and shows one of:
/// starting, scanning (no page yet), lesson (page recognised), or a blocking card
/// (camera permission / start-up error). All transitions are animated.
/// </summary>
public class ARHudView : MonoBehaviour
{
    [Header("Logic")]
    public ARSessionController session;

    [Header("Top bar")]
    public UnityEngine.UI.Button backButton;
    public UnityEngine.UI.Button muteButton;
    public UnityEngine.UI.Image muteIcon;
    public Sprite soundOnIcon;
    public Sprite soundOffIcon;
    public CanvasGroup titleGroup;
    public TMP_Text titleText;

    [Header("Scanning")]
    public CanvasGroup scanGroup;
    public RectTransform scanFrame;

    [Header("Starting")]
    public CanvasGroup startingGroup;

    [Header("Lesson controls")]
    public RectTransform bottomBar;
    public CanvasGroup bottomGroup;
    public UnityEngine.UI.Button replayButton;
    public UnityEngine.UI.Button narrationButton;
    public UnityEngine.UI.Image narrationIcon;
    public TMP_Text narrationLabel;
    public Sprite playIcon;
    public Sprite pauseIcon;

    [Header("Live data")]
    public UnityEngine.UI.Button dataButton;
    public UnityEngine.UI.Image dataIcon;
    public CanvasGroup dataGroup;
    public SimulationPanelView dataPanel;

    [Header("Blocking card")]
    public CanvasGroup blockerGroup;
    public TMP_Text blockerTitle;
    public TMP_Text blockerBody;
    public UnityEngine.UI.Button blockerButton;
    public TMP_Text blockerButtonLabel;

    private const float FadeSpeed = 10f;
    private float bottomBarShownY;
    private float bottomBarHiddenY;
    private bool showBottom, showScan, showStarting, showBlocker, showTitle, showData;
    private bool dataOpen;
    private ARLesson boundLesson;

    private void Awake()
    {
        backButton.onClick.AddListener(() => session.GoBackToMenu());
        muteButton.onClick.AddListener(() => session.ToggleMute());
        replayButton.onClick.AddListener(() => session.ReplayVideo());
        narrationButton.onClick.AddListener(() => session.ToggleNarration());
        blockerButton.onClick.AddListener(OnBlockerAction);
        dataButton.onClick.AddListener(() => { dataOpen = !dataOpen; Refresh(); });

        bottomBarShownY = bottomBar.anchoredPosition.y;
        bottomBarHiddenY = -(bottomBar.rect.height + 160f);
        SetInstant(bottomGroup, false);
        SetInstant(scanGroup, false);
        SetInstant(startingGroup, false);
        SetInstant(blockerGroup, false);
        SetInstant(titleGroup, false);
        SetInstant(dataGroup, false);
        bottomBar.anchoredPosition = new Vector2(bottomBar.anchoredPosition.x, bottomBarHiddenY);
    }

    private void OnEnable()
    {
        session.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        session.Changed -= Refresh;
    }

    private void Refresh()
    {
        ARLesson lesson = session.ActiveLesson;
        bool running = session.State == ARSessionController.SessionState.Running;

        showStarting = session.State == ARSessionController.SessionState.Starting;
        showBlocker = session.State == ARSessionController.SessionState.PermissionDenied
                      || session.State == ARSessionController.SessionState.Error;
        showScan = running && lesson == null;
        showTitle = running && lesson != null;
        showBottom = running && lesson != null && (lesson.HasVideo || lesson.HasNarration || lesson.HasModel);

        if (lesson != boundLesson)
        {
            boundLesson = lesson;
            dataPanel.Bind(lesson != null ? lesson.model : null);
        }
        bool hasData = lesson != null && dataPanel.HasSimulation;
        showData = showBottom && hasData && dataOpen;

        muteIcon.sprite = session.IsMuted ? soundOffIcon : soundOnIcon;

        if (lesson != null)
        {
            titleText.text = lesson.title;
            replayButton.gameObject.SetActive(lesson.HasVideo);
            narrationButton.gameObject.SetActive(lesson.HasNarration);
            narrationIcon.sprite = session.IsNarrationPlaying ? pauseIcon : playIcon;
            narrationLabel.text = session.IsNarrationPlaying ? "Tạm dừng" : "Thuyết minh";
            dataButton.gameObject.SetActive(hasData);
            dataIcon.color = dataOpen ? UITheme.Accent : UITheme.Ink;
        }

        if (session.State == ARSessionController.SessionState.PermissionDenied)
        {
            blockerTitle.text = "Cần quyền dùng camera";
            blockerBody.text = "Ứng dụng dùng camera để nhận diện trang sách và hiển thị mô hình 3D. Ảnh từ camera không được lưu hay gửi đi đâu.";
            blockerButtonLabel.text = "Cấp quyền camera";
        }
        else if (session.State == ARSessionController.SessionState.Error)
        {
            blockerTitle.text = "Không mở được camera AR";
            blockerBody.text = session.ErrorMessage;
            blockerButtonLabel.text = "Về màn hình chính";
        }
    }

    private void OnBlockerAction()
    {
        if (session.State == ARSessionController.SessionState.PermissionDenied) session.RequestCameraPermission();
        else session.GoBackToMenu();
    }

    private void Update()
    {
        float k = 1f - Mathf.Exp(-FadeSpeed * Time.unscaledDeltaTime);

        Fade(scanGroup, showScan, k);
        Fade(startingGroup, showStarting, k);
        Fade(blockerGroup, showBlocker, k);
        Fade(titleGroup, showTitle, k);
        Fade(bottomGroup, showBottom, k);
        Fade(dataGroup, showData, k);

        Vector2 p = bottomBar.anchoredPosition;
        p.y = Mathf.Lerp(p.y, showBottom ? bottomBarShownY : bottomBarHiddenY, k);
        bottomBar.anchoredPosition = p;

        // Gentle "breathing" of the scan frame invites the user to aim at a page.
        if (scanGroup.alpha > 0.01f)
        {
            float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 2.4f);
            scanFrame.localScale = new Vector3(s, s, 1f);
        }
    }

    private static void Fade(CanvasGroup group, bool visible, float k)
    {
        group.alpha = Mathf.Lerp(group.alpha, visible ? 1f : 0f, k);
        if (!visible && group.alpha < 0.01f) group.alpha = 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private static void SetInstant(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }
}
