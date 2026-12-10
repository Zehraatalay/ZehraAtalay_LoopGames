using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;

    private Rigidbody2D body;
    private Pointer activePointer;
    private Vector2 dragStart;
    private Vector2 moveInput;
    private bool movementLocked;

    public bool IsMovementLocked => movementLocked;

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        Pointer pointer = Touchscreen.current;
        if (pointer == null || !pointer.press.isPressed)
            pointer = Mouse.current;

        if (pointer == null || !pointer.press.isPressed)
        {
            activePointer = null;
            moveInput = Vector2.zero;
            return;
        }

        Vector2 position = pointer.position.ReadValue();

        if (activePointer != pointer)
        {
            activePointer = pointer;
            dragStart = position;
        }

        float dragRadius = Screen.height * 0.08f;
        moveInput = Vector2.ClampMagnitude((position - dragStart) / dragRadius, 1f);
    }

    private void FixedUpdate()
    {
        if (movementLocked)
            return;

        body.linearVelocity = moveInput * moveSpeed;
    }
}