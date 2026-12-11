using System;
using UnityEngine;
using Vuforia;

/// <summary>
/// Vuforia initialises at app start (DelayedInitialization is off), usually while the
/// Menu scene is showing. This records the outcome from the very beginning so the AR
/// scene can find out what happened even though it loads later.
/// </summary>
public static class VuforiaInitWatcher
{
    /// <summary>Null until Vuforia reports; NONE on success.</summary>
    public static VuforiaInitError? Result { get; private set; }

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        Result = null;
        VuforiaApplication.Instance.OnVuforiaInitialized += OnInitialized;
        VuforiaApplication.Instance.OnVuforiaStarted += OnStarted;
        Poll();
    }

    /// <summary>
    /// Initialisation can complete before this hook subscribes; the engine's own flags are
    /// authoritative then. Call while waiting for a result.
    /// </summary>
    public static void Poll()
    {
        if (Result == null && (VuforiaApplication.Instance.IsInitialized || VuforiaApplication.Instance.IsRunning))
        {
            Result = VuforiaInitError.NONE;
            Changed?.Invoke();
        }
    }

    private static void OnInitialized(VuforiaInitError error)
    {
        Result = error;
        Changed?.Invoke();
    }

    private static void OnStarted()
    {
        if (Result == VuforiaInitError.NONE) return;
        Result = VuforiaInitError.NONE;
        Changed?.Invoke();
    }

    /// <summary>Tear Vuforia down and start it again, e.g. after the camera permission was granted.</summary>
    public static void Retry()
    {
        Result = null;
        Changed?.Invoke();
        if (VuforiaApplication.Instance.IsInitialized) VuforiaApplication.Instance.Deinit();
        VuforiaApplication.Instance.Initialize();
    }
}
