using UnityEngine;

public interface IMovementInput
{
    // Uzunluğu 0..1 aralığında olan hareket yönü.
    Vector2 MoveInput { get; }
}