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

    
    [SerializeField] private SwordClashedChannel swordClashedChannel;
    [SerializeField, Min(0f)] private float clashShakeDuration = 0.16f;
    [SerializeField, Range(0f, 0.02f)] private float clashShakeStrength = 0.006f;

    private Vector2 followPosition;
    private CameraClashShake clashShake;


    private void OnSwordClashed(SwordClash clash)
    {
        // Kamera dışındaki iki düşmanın savaşı oyuncunun ekranını sarsmasın.
        Vector3 viewport = view.WorldToViewportPoint(clash.Point);
        if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f ||
            viewport.y < 0f || viewport.y > 1f)
            return;

        clashShake.Begin(clash.FirstDirection, clashShakeDuration);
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
        clashShake.Stop();
        followPosition = ClampToArena(player.position);
        MoveCamera(followPosition);

        if (swordClashedChannel != null)
            swordClashedChannel.Subscribe(OnSwordClashed);
    }

    private void OnDisable()
    {
        if (swordClashedChannel != null)
            swordClashedChannel.Unsubscribe(OnSwordClashed);

        if (clashShake.IsActive)
            MoveCamera(followPosition);

        clashShake.Stop();
    }

    private void LateUpdate()
    {
        Vector2 target = ClampToArena(player.position);

        followPosition = followSmoothTime > 0f
            ? Vector2.SmoothDamp(followPosition, target, ref velocity, followSmoothTime)
            : target;

        followPosition = ClampToArena(followPosition);

        float amplitude = 2f * view.orthographicSize * clashShakeStrength;
        Vector2 offset = clashShake.Sample(
            Time.deltaTime, clashShakeDuration, amplitude);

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
