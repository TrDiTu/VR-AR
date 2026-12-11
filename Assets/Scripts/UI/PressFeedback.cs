using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Shrinks the element slightly while it is pressed, for tactile feedback.</summary>
public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float speed = 18f;

    private float target = 1f;
    private UnityEngine.UI.Selectable selectable;

    private void Awake() => selectable = GetComponent<UnityEngine.UI.Selectable>();

    private void OnDisable()
    {
        target = 1f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (selectable == null || selectable.IsInteractable()) target = pressedScale;
    }

    public void OnPointerUp(PointerEventData eventData) => target = 1f;
    public void OnPointerExit(PointerEventData eventData) => target = 1f;

    private void Update()
    {
        float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = new Vector3(s, s, 1f);
    }
}
