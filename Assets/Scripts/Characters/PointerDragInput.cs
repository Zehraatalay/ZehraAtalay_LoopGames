using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PointerDragInput : MonoBehaviour, IMovementInput
{
    [SerializeField, Range(0.01f, 0.5f)] private float dragRadiusScreenFraction = 0.06f;
    [SerializeField, Range(0f, 0.5f), Tooltip("Ignore tiny finger jitter, as a fraction of the radius.")]
    private float deadZone = 0.12f;
    [SerializeField, Range(0.1f, 1f), Tooltip("Fraction of the radius that already gives full speed.")]
    private float fullSpeedAt = 0.45f;

    private Pointer activePointer;
    private Vector2 dragStart;

    public Vector2 MoveInput { get; private set; }
    public Vector2 KnobOffset { get; private set; }
    public bool IsPressed => activePointer != null;
    public Vector2 DragOrigin => dragStart;
    public float DragRadius => Screen.height * dragRadiusScreenFraction;

    private void Update()
    {
        Pointer pointer = Touchscreen.current;
        if (pointer == null || !pointer.press.isPressed)
            pointer = Mouse.current;

        if (pointer == null || !pointer.press.isPressed)
        {
            Release();
            return;
        }

        Vector2 position = pointer.position.ReadValue();
        if (activePointer != pointer)
        {
            activePointer = pointer;
            dragStart = position;
        }

        float radius = DragRadius;
        Vector2 offset = position - dragStart;
        float distance = offset.magnitude;

        // Drag the origin along so turning around never needs a long swipe back.
        if (distance > radius)
        {
            dragStart = position - offset / distance * radius;
            offset = position - dragStart;
            distance = radius;
        }

        KnobOffset = offset / radius;

        float amount = distance / radius;
        if (amount <= deadZone)
        {
            MoveInput = Vector2.zero;
            return;
        }

        float strength = Mathf.Clamp01((amount - deadZone) / Mathf.Max(0.01f, fullSpeedAt - deadZone));
        MoveInput = offset / distance * strength;
    }

    private void Release()
    {
        activePointer = null;
        MoveInput = Vector2.zero;
        KnobOffset = Vector2.zero;
    }

    private void OnDisable()
    {
        Release();
    }
}