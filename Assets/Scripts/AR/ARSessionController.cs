using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using Vuforia;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

/// <summary>
/// Single source of truth for the AR screen: which page is recognised, its video and
/// narration, global mute, and camera/Vuforia start-up state. Views only read this
/// state and call its commands; they never talk to Vuforia or media directly.
/// </summary>
[DisallowMultipleComponent]
public class ARSessionController : MonoBehaviour
{
    public enum SessionState { Starting, Running, PermissionDenied, Error }

    private const string MutedPrefKey = "ar.muted";

    [SerializeField] private string menuSceneName = "Menu";

    /// <summary>Raised whenever anything a view displays may have changed.</summary>
    public event Action Changed;

    public SessionState State { get; private set; } = SessionState.Starting;
    public string ErrorMessage { get; private set; } = "";
    public ARLesson ActiveLesson { get; private set; }
    public bool IsNarrationPlaying => playingNarration != null;
    public bool IsMuted { get; private set; }

    // Pages currently recognised, oldest first. The newest one is the active lesson.
    private readonly List<ARLesson> tracked = new List<ARLesson>();
    private readonly HashSet<VideoPlayer> finishedVideos = new HashSet<VideoPlayer>();
    private ARLesson[] lessons = Array.Empty<ARLesson>();

    private AudioSource playingNarration;
    private bool resumeVideoAfterNarration;
    private bool appPaused;
    private bool leaving;
    private bool waitingForPermissionSettings;

    private void Awake()
    {
        IsMuted = PlayerPrefs.GetInt(MutedPrefKey, 0) == 1;
        lessons = FindObjectsByType<ARLesson>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (ARLesson lesson in lessons)
        {
            ARLesson captured = lesson;
            var handler = lesson.GetComponent<DefaultObserverEventHandler>();
            if (handler != null)
            {
                // Follow the same events that show/hide the page's 3D content,
                // so the UI always matches what the user sees.
                handler.OnTargetFound.AddListener(() => OnPageFound(captured));
                handler.OnTargetLost.AddListener(() => OnPageLost(captured));
            }
            else if (lesson.TryGetComponent(out ObserverBehaviour observer))
            {
                observer.OnTargetStatusChanged += (_, status) =>
                {
                    bool visible = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
                    if (visible) OnPageFound(captured); else OnPageLost(captured);
                };
            }

            if (lesson.video != null)
            {
                lesson.video.playOnAwake = false;
                lesson.video.isLooping = false;
                lesson.video.loopPointReached += OnVideoFinished;
                lesson.video.prepareCompleted += _ => ApplyMute();
                lesson.video.errorReceived += (player, message) =>
                    Debug.LogError($"[ARSession] Video '{player.name}' on '{captured.title}' failed: {message}", player);
            }
            if (lesson.narration != null)
            {
                lesson.narration.playOnAwake = false;
                lesson.narration.loop = false;
            }
        }

        ApplyMute();
    }

    private void OnEnable()
    {
        VuforiaInitWatcher.Changed += RefreshSessionState;
        RefreshSessionState();
    }

    private void OnDisable()
    {
        VuforiaInitWatcher.Changed -= RefreshSessionState;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            GoBackToMenu();
            return;
        }

        if (State == SessionState.Starting) VuforiaInitWatcher.Poll();

        // Narration reached its end on its own.
        if (playingNarration != null && !appPaused && !playingNarration.isPlaying)
            StopNarration(resumeVideo: true);
    }

    private void OnApplicationPause(bool paused)
    {
        appPaused = paused;
    }

    private void OnApplicationFocus(bool focused)
    {
        // Back from the system settings screen: retry if the camera is now allowed.
        if (focused && waitingForPermissionSettings && HasCameraPermission())
        {
            waitingForPermissionSettings = false;
            VuforiaInitWatcher.Retry();
        }
    }

    // ---------------------------------------------------------------- tracking

    private void OnPageFound(ARLesson lesson)
    {
        tracked.Remove(lesson);
        tracked.Add(lesson);
        SetActiveLesson(lesson);
    }

    private void OnPageLost(ARLesson lesson)
    {
        bool wasTracked = tracked.Remove(lesson);
        if (lesson.video != null && lesson.video.isPlaying) lesson.video.Pause();

        if (lesson == ActiveLesson)
        {
            StopNarration(resumeVideo: false);
            SetActiveLesson(tracked.Count > 0 ? tracked[tracked.Count - 1] : null);
        }
        else if (wasTracked)
        {
            Notify();
        }
    }

    private void SetActiveLesson(ARLesson lesson)
    {
        if (ActiveLesson != lesson && ActiveLesson != null)
        {
            StopNarration(resumeVideo: false);
            if (ActiveLesson.video != null && ActiveLesson.video.isPlaying) ActiveLesson.video.Pause();
        }

        ActiveLesson = lesson;

        // Continue where the video was paused; a finished video waits for "Xem lại".
        if (lesson != null && lesson.video != null && !IsNarrationPlaying
            && !finishedVideos.Contains(lesson.video) && !lesson.video.isPlaying)
        {
            lesson.video.Play();
        }

        Notify();
    }

    private void OnVideoFinished(VideoPlayer video)
    {
        finishedVideos.Add(video);
        Notify();
    }

    // ---------------------------------------------------------------- commands

    public void ReplayVideo()
    {
        VideoPlayer video = ActiveLesson != null ? ActiveLesson.video : null;
        if (video == null) return;

        StopNarration(resumeVideo: false);
        finishedVideos.Remove(video);
        video.frame = 0;
        video.Play();
        Notify();
    }

    public void ToggleNarration()
    {
        if (IsNarrationPlaying) StopNarration(resumeVideo: true);
        else StartNarration();
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        PlayerPrefs.SetInt(MutedPrefKey, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMute();
        Notify();
    }

    public void GoBackToMenu()
    {
        if (leaving) return;
        leaving = true;

        StopNarration(resumeVideo: false);
        foreach (ARLesson lesson in lessons)
            if (lesson != null && lesson.video != null) lesson.video.Stop();

        SceneManager.LoadScene(menuSceneName);
    }

    /// <summary>Ask for the camera again, or open the app's system settings if Android won't ask.</summary>
    public void RequestCameraPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var callbacks = new PermissionCallbacks();
        callbacks.PermissionGranted += _ => VuforiaInitWatcher.Retry();
        callbacks.PermissionDeniedAndDontAskAgain += _ => OpenAppSettings();
        Permission.RequestUserPermission(Permission.Camera, callbacks);
#else
        VuforiaInitWatcher.Retry();
#endif
    }

    // ---------------------------------------------------------------- helpers

    public bool LessonVideoFinished(ARLesson lesson) =>
        lesson != null && lesson.video != null && finishedVideos.Contains(lesson.video);

    private void StartNarration()
    {
        if (ActiveLesson == null || !ActiveLesson.HasNarration) return;

        VideoPlayer video = ActiveLesson.video;
        resumeVideoAfterNarration = video != null && video.isPlaying;
        if (resumeVideoAfterNarration) video.Pause();

        playingNarration = ActiveLesson.narration;
        playingNarration.time = 0f;
        playingNarration.Play();
        Notify();
    }

    private void StopNarration(bool resumeVideo)
    {
        if (playingNarration == null) return;

        playingNarration.Stop();
        playingNarration = null;

        if (resumeVideo && resumeVideoAfterNarration && ActiveLesson != null && ActiveLesson.video != null)
            ActiveLesson.video.Play();
        resumeVideoAfterNarration = false;
        Notify();
    }

    private void ApplyMute()
    {
        AudioListener.volume = IsMuted ? 0f : 1f;

        // Videos using Direct audio output bypass the AudioListener.
        foreach (ARLesson lesson in lessons)
        {
            VideoPlayer video = lesson != null ? lesson.video : null;
            if (video == null || video.audioOutputMode != VideoAudioOutputMode.Direct || !video.canSetDirectAudioVolume)
                continue;
            ushort tracks = (ushort)Mathf.Max(1, video.audioTrackCount);
            for (ushort t = 0; t < tracks; t++) video.SetDirectAudioMute(t, IsMuted);
        }
    }

    private void RefreshSessionState()
    {
        VuforiaInitError? result = VuforiaInitWatcher.Result;
        if (result == null) State = SessionState.Starting;
        else if (result == VuforiaInitError.NONE) State = SessionState.Running;
        else if (result == VuforiaInitError.PERMISSION_ERROR) State = SessionState.PermissionDenied;
        else
        {
            State = SessionState.Error;
            ErrorMessage = DescribeError(result.Value);
        }
        Notify();
    }

    private static string DescribeError(VuforiaInitError error)
    {
        switch (error)
        {
            case VuforiaInitError.DEVICE_NOT_SUPPORTED:
                return "Thiết bị này chưa hỗ trợ AR.";
            case VuforiaInitError.LICENSE_ERROR:
            case VuforiaInitError.LICENSE_CONFIG_MISSING_KEY:
            case VuforiaInitError.LICENSE_CONFIG_INVALID_KEY:
            case VuforiaInitError.LICENSE_CONFIG_KEY_CANCELED:
            case VuforiaInitError.LICENSE_CONFIG_PRODUCT_TYPE_MISMATCH:
            case VuforiaInitError.LICENSE_CONFIG_BAD_REQUEST:
            case VuforiaInitError.LICENSE_CONFIG_UNKNOWN:
                return "Giấy phép Vuforia không hợp lệ. Hãy liên hệ người phát triển.";
            case VuforiaInitError.LICENSE_CONFIG_NO_NETWORK_PERMANENT:
            case VuforiaInitError.LICENSE_CONFIG_NO_NETWORK_TRANSIENT:
                return "Không kết nối được mạng để kiểm tra giấy phép. Hãy thử lại khi có mạng.";
            default:
                return $"Không khởi động được camera AR ({error}).";
        }
    }

    private static bool HasCameraPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Permission.HasUserAuthorizedPermission(Permission.Camera);
#else
        return true;
#endif
    }

    private void OpenAppSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        waitingForPermissionSettings = true;
        AndroidJavaObject activity = AndroidApplication.currentActivity;
        string packageName = activity.Call<string>("getPackageName");
        using var uriClass = new AndroidJavaClass("android.net.Uri");
        using var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null);
        using var intent = new AndroidJavaObject("android.content.Intent",
            "android.settings.APPLICATION_DETAILS_SETTINGS", uri);
        intent.Call<AndroidJavaObject>("addFlags", 0x10000000); // FLAG_ACTIVITY_NEW_TASK
        activity.Call("startActivity", intent);
#endif
    }

    private void Notify() => Changed?.Invoke();
}
