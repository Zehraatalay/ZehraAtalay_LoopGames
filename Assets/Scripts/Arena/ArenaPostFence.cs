using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaPostFence : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private Sprite postSprite;
    [SerializeField] private Sprite horizontalRailSprite;
    [SerializeField] private Sprite verticalRailSprite;
    [SerializeField, Min(0.1f)] private float postSpacing = 2.25f;
    [SerializeField, Min(0.1f)] private float postHeight = 0.80f;
    [SerializeField] private float horizontalRailYOffset = 0f;
    [SerializeField] private Color tint = Color.white;
    [SerializeField] private string sortingLayer = "Default";
    [SerializeField] private int sortingOrder = 4;

    // Every fence sprite uses the same scale so the pixel-art proportions match.
    private float pixelScale;

    private void Start()
    {
        if (arenaLayout == null || postSprite == null ||
            horizontalRailSprite == null || verticalRailSprite == null)
        {
            Debug.LogError("Assign Arena Layout, Post Sprite and both Rail Sprites on Arena Post Fence.", this);
            return;
        }

        pixelScale = postHeight / postSprite.bounds.size.y;

        Rect area = arenaLayout.PlayableArea;
        Vector2 bottomLeft = area.min;
        Vector2 topRight = area.max;
        Vector2 bottomRight = new Vector2(topRight.x, bottomLeft.y);
        Vector2 topLeft = new Vector2(bottomLeft.x, topRight.y);

        BuildSide(bottomLeft, bottomRight, true);
        BuildSide(bottomRight, topRight, false);
        BuildSide(topRight, topLeft, true);
        BuildSide(topLeft, bottomLeft, false);
    }

    private void BuildSide(Vector2 start, Vector2 end, bool horizontal)
    {
        float length = Vector2.Distance(start, end);
        Vector2 center = (start + end) * 0.5f;
        float tiledLength = length / pixelScale;

        if (horizontal)
        {
            var size = new Vector2(tiledLength, horizontalRailSprite.bounds.size.y);
            PlaceTiled("Rail", horizontalRailSprite, center + Vector2.up * horizontalRailYOffset, size);
        }
        else
        {
            var size = new Vector2(verticalRailSprite.bounds.size.x, tiledLength);
            PlaceTiled("Rail", verticalRailSprite, center, size);
        }

        int spans = Mathf.Max(1, Mathf.RoundToInt(length / postSpacing));
        for (int i = 0; i < spans; i++)
        {
            // Each side owns its first corner. The next side places the shared end corner.
            Vector2 point = Vector2.Lerp(start, end, (float)i / spans);
            CreatePiece("Post", postSprite, point, sortingOrder + 2);
        }
    }

    private void PlaceTiled(string objectName, Sprite sprite, Vector2 position, Vector2 size)
    {
        SpriteRenderer renderer = CreatePiece(objectName, sprite, position, sortingOrder);
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.tileMode = SpriteTileMode.Continuous;
        renderer.size = size;
    }

    private SpriteRenderer CreatePiece(string objectName, Sprite sprite, Vector2 position, int order)
    {
        var item = new GameObject(objectName);
        item.layer = gameObject.layer;
        Transform itemTransform = item.transform;
        itemTransform.SetParent(transform, false);
        itemTransform.position = new Vector3(position.x, position.y, transform.position.z);

        Vector3 parentScale = transform.lossyScale;
        itemTransform.localScale = new Vector3(
            pixelScale / Mathf.Abs(parentScale.x),
            pixelScale / Mathf.Abs(parentScale.y), 1f);

        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = tint;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        return renderer;
    }
}