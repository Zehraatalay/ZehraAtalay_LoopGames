using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class FighterHitRecoil : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.12f;
    [SerializeField, Min(0f)] private float distanceInBodyWidths = 0.45f;

    private Rigidbody2D body;
    private SpriteRenderer bodyVisual;
    private Vector2 initialVelocity;
    private float timeLeft;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        Transform bodyTransform = transform.Find("WalkVisual/Body");
        if (bodyTransform != null)
            bodyTransform.TryGetComponent(out bodyVisual);
    }

    public void Begin(Vector2 direction)
    {
        if (bodyVisual == null || direction.sqrMagnitude < 0.0001f)
            return;

        float distance = bodyVisual.bounds.size.x * distanceInBodyWidths;
        initialVelocity = direction.normalized * (2f * distance / duration);
        timeLeft = duration;
    }

    private void FixedUpdate()
    {
        if (timeLeft <= 0f)
            return;

        float fixedStep = Time.fixedDeltaTime;
        float step = Mathf.Min(fixedStep, timeLeft);
        float remaining = timeLeft - step;
        float averageStrength = (timeLeft + remaining) / (2f * duration);

        body.linearVelocity = initialVelocity * (averageStrength * step / fixedStep);
        timeLeft = remaining;
    }

    public void Cancel()
    {
        timeLeft = 0f;
    }

    private void OnDisable()
    {
        Cancel();
    }
}