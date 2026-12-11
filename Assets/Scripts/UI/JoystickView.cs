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

    private void LateUpdate()
    {
        // Keep the knob inside the ring.
        float travel = (background.rect.width - knob.rect.width) * 0.5f;
        knob.anchoredPosition = input.MoveInput * travel;
        group.alpha = input.IsPressed ? activeAlpha : idleAlpha;
    }
}