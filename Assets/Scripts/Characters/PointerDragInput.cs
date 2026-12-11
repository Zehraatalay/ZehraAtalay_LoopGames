using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PointerDragInput : MonoBehaviour, IMovementInput
{
    [SerializeField, Range(0.01f, 0.5f)] private float dragRadiusScreenFraction = 0.08f;

    private Pointer activePointer;
    private Vector2 dragStart;

    public Vector2 MoveInput { get; private set; }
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
            activePointer = null;
            MoveInput = Vector2.zero;
            return;
        }

        Vector2 position = pointer.position.ReadValue();

        if (activePointer != pointer)
        {
            activePointer = pointer;
            dragStart = position;
        }

        MoveInput = Vector2.ClampMagnitude((position - dragStart) / DragRadius, 1f);
    }

    private void OnDisable()
    {
        activePointer = null;
        MoveInput = Vector2.zero;
    }
}