using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class ArenaLayout : MonoBehaviour
{
    [SerializeField] private Vector2 arenaCenter;
    [SerializeField] private Vector2 arenaSize = new Vector2(36f, 48f);
    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private BoxCollider2D leftWall;
    [SerializeField] private BoxCollider2D rightWall;
    [SerializeField] private BoxCollider2D topWall;
    [SerializeField] private BoxCollider2D bottomWall;
    [SerializeField, Min(0.05f)] private float wallThickness = 0.6f;

    public event Action<Rect> LayoutChanged;

    public Rect PlayableArea
    {
        get
        {
            Vector2 size = Vector2.Max(arenaSize, Vector2.one);
            return new Rect(arenaCenter - size * 0.5f, size);
        }
    }

    [SerializeField, Min(0f)] private float scratchPadding = 3f;
    public Rect ScratchArea
    {
        get
        {
            Rect area = PlayableArea;
            return Rect.MinMaxRect(
                area.xMin - scratchPadding, area.yMin - scratchPadding,
                area.xMax + scratchPadding, area.yMax + scratchPadding);
        }
    }

    private void Awake()
    {
        Rect area = PlayableArea;
        if (ground != null)
        {
            Bounds bounds = ground.bounds;
            if (bounds.size.x > 0f && bounds.size.y > 0f)
            {
                Transform groundTransform = ground.transform;
                Vector3 scale = groundTransform.localScale;
                Rect groundArea = ScratchArea;
                scale.x *= groundArea.width / bounds.size.x;
                scale.y *= groundArea.height / bounds.size.y;
                groundTransform.localScale = scale;

                Vector3 centerOffset = ground.bounds.center - groundTransform.position;
                Vector3 position = groundTransform.position;
                position.x = area.center.x - centerOffset.x;
                position.y = area.center.y - centerOffset.y;
                groundTransform.position = position;
            }
        }

        if (leftWall == null || rightWall == null || topWall == null || bottomWall == null)
        {
            Debug.LogError("Assign all four BoxCollider2D walls on Arena Layout.", this);
        }
        else
        {
            float thickness = Mathf.Max(0.05f, wallThickness);
            float halfWall = thickness * 0.5f;
            Vector2 verticalSize = new Vector2(thickness, area.height + 2f * thickness);
            Vector2 horizontalSize = new Vector2(area.width, thickness);
            PlaceWall(leftWall, new Vector2(area.xMin - halfWall, area.center.y), verticalSize);
            PlaceWall(rightWall, new Vector2(area.xMax + halfWall, area.center.y), verticalSize);
            PlaceWall(topWall, new Vector2(area.center.x, area.yMax + halfWall), horizontalSize);
            PlaceWall(bottomWall, new Vector2(area.center.x, area.yMin - halfWall), horizontalSize);
        }
    }

    private void Start()
    {
        LayoutChanged?.Invoke(PlayableArea);
    }

    private static void PlaceWall(BoxCollider2D wall, Vector2 center, Vector2 worldSize)
    {
        Transform wallTransform = wall.transform;
        Vector3 scale = wallTransform.lossyScale;
        wallTransform.position = new Vector3(center.x, center.y, wallTransform.position.z);
        wall.offset = Vector2.zero;
        wall.size = new Vector2(worldSize.x / Mathf.Abs(scale.x), worldSize.y / Mathf.Abs(scale.y));
    }
}
