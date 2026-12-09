using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class ArenaCameraFollow : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private Transform player;
    [SerializeField, Min(0.1f)] private float viewHalfHeight = 11.5f;
    [SerializeField, Min(0f)] private float followSmoothTime = 0.10f;
    [SerializeField, Min(0f)] private float fenceMargin = 0.85f;

    private Camera view;
    private Vector2 velocity;

    [SerializeField] private ArenaBattle arenaBattle;
    [SerializeField, Min(0f)] private float clashShakeDuration = 0.16f;
    [SerializeField, Range(0f, 0.02f)] private float clashShakeStrength = 0.006f;

    private Vector2 followPosition;
    private Vector2 shakeDirection;
    private float shakeTimeLeft;

    private void OnSwordClashed(ArenaBattle.SwordClash clash)
    {
        // Kamera dışındaki iki düşmanın savaşı oyuncunun ekranını sarsmasın.
        Vector3 viewport = view.WorldToViewportPoint(clash.Point);
        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f ||
            viewport.y < 0f || viewport.y > 1f)
            return;

        shakeDirection = clash.FirstDirection.sqrMagnitude > 0.001f
            ? clash.FirstDirection.normalized
            : Vector2.right;

        shakeTimeLeft = clashShakeDuration;
    }

    private void OnDisable()
    {
        if (arenaBattle != null)
            arenaBattle.SwordClashed -= OnSwordClashed;

        if (shakeTimeLeft > 0f)
            MoveCamera(followPosition);

        shakeTimeLeft = 0f;
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        if (arenaLayout == null || player == null || !view.orthographic)
        {
            Debug.LogError("Arena Camera Follow needs an orthographic camera, Arena Layout and Player.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (arenaLayout == null || player == null || view == null)
            return;

        view.orthographicSize = viewHalfHeight;
        velocity = Vector2.zero;
        shakeTimeLeft = 0f;
        followPosition = ClampToArena(player.position);
        MoveCamera(followPosition);

        if (arenaBattle != null)
            arenaBattle.SwordClashed += OnSwordClashed;
    }

    private void LateUpdate()
    {
        Vector2 target = ClampToArena(player.position);

        followPosition = followSmoothTime > 0f
            ? Vector2.SmoothDamp(followPosition, target, ref velocity, followSmoothTime)
            : target;

        followPosition = ClampToArena(followPosition);
        Vector2 offset = Vector2.zero;

        if (shakeTimeLeft > 0f && clashShakeDuration > 0f)
        {
            float t = 1f - shakeTimeLeft / clashShakeDuration;
            float fade = (1f - t) * (1f - t);
            float amplitude = 2f * view.orthographicSize * clashShakeStrength;
            float wave = Mathf.Cos(t * Mathf.PI * 4f);

            offset = shakeDirection * (amplitude * fade * wave);
            shakeTimeLeft = Mathf.Max(0f, shakeTimeLeft - Time.deltaTime);
        }

        MoveCamera(ClampToArena(followPosition + offset));
    }

    private Vector2 ClampToArena(Vector2 point)
    {
        Rect area = arenaLayout.PlayableArea;
        float halfHeight = view.orthographicSize;
        float halfWidth = halfHeight * view.aspect;
        return new Vector2(
            ClampAxis(point.x, area.xMin - fenceMargin, area.xMax + fenceMargin, halfWidth),
            ClampAxis(point.y, area.yMin - fenceMargin, area.yMax + fenceMargin, halfHeight));
    }

    private static float ClampAxis(float point, float min, float max, float halfView)
    {
        if (halfView * 2f >= max - min)
            return (min + max) * 0.5f;

        return Mathf.Clamp(point, min + halfView, max - halfView);
    }

    private void MoveCamera(Vector2 point)
    {
        transform.position = new Vector3(point.x, point.y, transform.position.z);
    }
}
