using UnityEngine;

[DisallowMultipleComponent]
public sealed class JoystickView : MonoBehaviour
{
    [SerializeField] private PointerDragInput input;
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform knob;
    [SerializeField] private CanvasGroup group;
    [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.45f;
    [SerializeField, Range(0f, 1f)] private float activeAlpha = 0.9f;

    private RectTransform area;
    private Canvas canvas;
    private Vector2 idlePosition;

    private void Awake()
    {
        area = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        idlePosition = background.anchoredPosition;
    }

    private void LateUpdate()
    {
        if (!input.IsPressed)
        {
            background.anchoredPosition = idlePosition;
            knob.anchoredPosition = Vector2.zero;
            group.alpha = idleAlpha;
            return;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            area, input.DragOrigin, null, out Vector2 origin);
        background.anchoredPosition = origin;
        knob.anchoredPosition = input.MoveInput * (input.DragRadius / canvas.scaleFactor);
        group.alpha = activeAlpha;
    }
}