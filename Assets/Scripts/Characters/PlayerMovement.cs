using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;

    private Rigidbody2D body;
    private IMovementInput input;
    private bool movementLocked;

    public bool IsMovementLocked => movementLocked;

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        input = GetComponent<IMovementInput>();

        if (input == null)
        {
            Debug.LogError("Player Movement needs a component that implements IMovementInput.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (movementLocked)
            return;

        body.linearVelocity = input.MoveInput * moveSpeed;
    }
}