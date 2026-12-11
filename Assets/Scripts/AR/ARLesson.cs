using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Describes one textbook page (Vuforia image target): its display title and
/// the media that belongs to it. Lives on the same GameObject as the ImageTargetBehaviour.
/// </summary>
[DisallowMultipleComponent]
public class ARLesson : MonoBehaviour
{
    [Tooltip("Title shown in the top bar while this page is recognised.")]
    public string title = "Bài học";

    [Tooltip("Optional. Video that plays on the page while it is tracked.")]
    public VideoPlayer video;

    [Tooltip("Optional. Narration started from the bottom bar.")]
    public AudioSource narration;

    [Tooltip("Optional. The 3D apparatus placed on this page; enables the live data panel.")]
    public GameObject model;

    public bool HasVideo => video != null;
    public bool HasNarration => narration != null && narration.clip != null;
    public bool HasModel => model != null;

    private void Reset()
    {
        video = GetComponentInChildren<VideoPlayer>(true);
        narration = GetComponentInChildren<AudioSource>(true);
    }
}
