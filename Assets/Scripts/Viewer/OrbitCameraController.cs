using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Orbit camera for inspecting a model: one-finger drag rotates, pinch (or mouse
/// wheel) zooms, double tap resets. Gestures that start on UI are ignored.
/// </summary>
[RequireComponent(typeof(Camera))]
public class OrbitCameraController : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 0.25f;   // degrees per pixel
    [SerializeField] private float minPitch = -5f, maxPitch = 70f;
    [SerializeField] private float smoothing = 12f;

    private Vector3 pivot;
    private float yaw = 25f, pitch = 15f, distance = 1.5f;
    private float targetYaw, targetPitch, targetDistance;
    private float minDistance = 0.3f, maxDistance = 4f;
    private float homeYaw, homePitch, homeDistance;
    private Bounds framed;
    private bool hasFrame;
    // Vertical band of the screen (0 = bottom, 1 = top) not covered by UI; the model is fitted into it.
    private float viewMin = 0f, viewMax = 1f;
    private float shift, targetShift;
    private bool gestureBlocked;
    private float lastTapTime;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    public bool InputEnabled { get; set; } = true;

    private void OnEnable() => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    /// <summary>Aim at bounds and choose a distance that fits them in the free screen band.</summary>
    public void Frame(Bounds bounds)
    {
        framed = bounds;
        hasFrame = true;
        pivot = bounds.center;
        homeYaw = 25f; homePitch = 15f;
        yaw = targetYaw = homeYaw;
        pitch = targetPitch = homePitch;
        Fit();
        distance = targetDistance;
        shift = targetShift;
        Apply();
    }

    /// <summary>Set the free band of the screen (normalised, bottom = 0) and refit the model into it.</summary>
    public void SetViewport(float yMin, float yMax)
    {
        viewMin = Mathf.Clamp01(Mathf.Min(yMin, yMax));
        viewMax = Mathf.Clamp01(Mathf.Max(yMin, yMax));
        if (viewMax - viewMin < 0.15f) { viewMin = 0f; viewMax = 1f; }
        if (hasFrame) Fit();
    }

    private void Fit()
    {
        var cam = GetComponent<Camera>();
        Vector3 e = framed.extents;
        float band = viewMax - viewMin;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanBand = tanV * band;
        float tanH = tanV * cam.aspect;
        // The default view looks slightly from the side, so the footprint is roughly max(x, z).
        float horizontal = Mathf.Max(e.x, e.z);
        float fit = Mathf.Max(horizontal / tanH, e.y / tanBand) + horizontal * 0.5f;
        fit = Mathf.Max(0.1f, fit);

        homeDistance = fit * 0.92f;
        minDistance = fit * 0.3f; maxDistance = fit * 2.5f;
        targetDistance = homeDistance;
        targetShift = (viewMin + viewMax) - 1f;   // (centre - 0.5) * 2, in half-heights
        cam.nearClipPlane = Mathf.Max(0.005f, fit * 0.02f);
        cam.farClipPlane = fit * 20f;
    }

    public void ResetView()
    {
        targetYaw = homeYaw; targetPitch = homePitch; targetDistance = homeDistance;
    }

    private void Update()
    {
        if (InputEnabled) ReadInput();

        float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        yaw = Mathf.LerpAngle(yaw, targetYaw, k);
        pitch = Mathf.Lerp(pitch, targetPitch, k);
        distance = Mathf.Lerp(distance, targetDistance, k);
        shift = Mathf.Lerp(shift, targetShift, k);
        Apply();
    }

    private void ReadInput()
    {
        var touches = Touch.activeTouches;
        if (touches.Count > 0)
        {
            Touch first = touches[0];
            if (first.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                gestureBlocked = OverUI(first.screenPosition);
                if (!gestureBlocked && touches.Count == 1)
                {
                    if (Time.unscaledTime - lastTapTime < 0.3f) ResetView();
                    lastTapTime = Time.unscaledTime;
                }
            }
            if (gestureBlocked) return;

            if (touches.Count == 1)
            {
                Rotate(first.delta);
            }
            else
            {
                Touch second = touches[1];
                float now = Vector2.Distance(first.screenPosition, second.screenPosition);
                float before = Vector2.Distance(first.screenPosition - first.delta, second.screenPosition - second.delta);
                if (before > 1f) Zoom(before / now);
            }
            return;
        }

        gestureBlocked = false;
        var mouse = Mouse.current;
        if (mouse == null) return;
        if (mouse.leftButton.wasPressedThisFrame) gestureBlocked = OverUI(mouse.position.ReadValue());
        if (mouse.leftButton.isPressed && !gestureBlocked) Rotate(mouse.delta.ReadValue());
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f && !OverUI(mouse.position.ReadValue())) Zoom(scroll > 0 ? 0.9f : 1.1f);
    }

    private void Rotate(Vector2 delta)
    {
        targetYaw += delta.x * rotateSpeed;
        targetPitch = Mathf.Clamp(targetPitch - delta.y * rotateSpeed, minPitch, maxPitch);
    }

    private void Zoom(float factor)
    {
        targetDistance = Mathf.Clamp(targetDistance * factor, minDistance, maxDistance);
    }

    private bool OverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPosition };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }

    private void Apply()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        // Move the camera down so the pivot appears at the centre of the free band.
        float tanV = Mathf.Tan(GetComponent<Camera>().fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 offset = rot * new Vector3(0f, -shift * distance * tanV, -distance);
        transform.position = pivot + offset;
        transform.rotation = rot;
    }
}
