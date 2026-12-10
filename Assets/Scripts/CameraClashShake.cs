using UnityEngine;

internal struct CameraClashShake
{
    private Vector2 direction;
    private float timeLeft;

    public bool IsActive => timeLeft > 0f;

    public void Begin(Vector2 clashDirection, float duration)
    {
        direction = clashDirection.sqrMagnitude > 0.001f
            ? clashDirection.normalized
            : Vector2.right;

        timeLeft = duration;
    }

    public Vector2 Sample(float deltaTime, float duration, float amplitude)
    {
        if (!IsActive || duration <= 0f)
            return Vector2.zero;

        float t = 1f - timeLeft / duration;
        float fade = (1f - t) * (1f - t);
        float wave = Mathf.Cos(t * Mathf.PI * 4f);

        timeLeft = Mathf.Max(0f, timeLeft - deltaTime);
        return direction * (amplitude * fade * wave);
    }

    public void Stop()
    {
        timeLeft = 0f;
    }
}