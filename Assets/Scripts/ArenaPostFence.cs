using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaPostFence : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private Sprite postSprite;
    [SerializeField] private Sprite connectorSprite;
    [SerializeField] private Sprite outsideSandSprite;
    [SerializeField, Min(0.1f)] private float postSpacing = 2.25f;
    [SerializeField, Min(0.1f)] private float postHeight = 0.80f;
    [SerializeField, Min(0.01f)] private float railWidth = 0.11f;
    [SerializeField] private Color postTint = new Color(1f, 0.94f, 0.82f);
    [SerializeField] private Color railColor = new Color(0.37f, 0.22f, 0.11f);
    [SerializeField] private Color railHighlight = new Color(0.65f, 0.42f, 0.20f);
    [SerializeField] private string sortingLayer = "Default";
    [SerializeField] private int sortingOrder = 4;

    private Sprite railSprite;

    private void Start()
    {
        if (arenaLayout == null || postSprite == null)
        {
            Debug.LogError("Assign Arena Layout and Post Sprite on Arena Post Fence.", this);
            return;
        }

        Texture2D white = Texture2D.whiteTexture;
        railSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            new Vector2(0.5f, 0.5f), white.width, 0, SpriteMeshType.FullRect);

        Rect area = arenaLayout.ScratchArea;
        Vector2 bottomLeft = area.min;
        Vector2 topRight = area.max;
        Vector2 bottomRight = new Vector2(topRight.x, bottomLeft.y);
        Vector2 topLeft = new Vector2(bottomLeft.x, topRight.y);

        BuildSide(bottomLeft, bottomRight);
        BuildSide(bottomRight, topRight);
        BuildSide(topRight, topLeft);
        BuildSide(topLeft, bottomLeft);
    }

    private void BuildOutsideSand(Rect area)
    {
        if (outsideSandSprite == null)
            return;

        Vector2 size = area.size;

        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                // Ortada zaten oynanabilir alan ve scratch yüzeyi var.
                if (x == 0 && y == 0)
                    continue;

                Vector2 center = area.center + new Vector2(x * size.x, y * size.y);

                SpriteRenderer sand = PlaceSprite(
                    "Outside Sand",
                    outsideSandSprite,
                    center,
                    0f,
                    size,
                    Color.white,
                    sortingOrder - 1);

                sand.flipX = x != 0;
                sand.flipY = y != 0;
            }
        }
    }

    private void BuildSide(Vector2 start, Vector2 end)
    {
        Vector2 line = end - start;
        float length = line.magnitude;
        Vector2 direction = line / length;
        Vector2 normal = new Vector2(-direction.y, direction.x);
        float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector2 center = (start + end) * 0.5f;

        PlaceSprite("Rail", connectorSprite, center, rotation,
            new Vector2(length, railWidth), Color.white, sortingOrder);

        int spans = Mathf.Max(1, Mathf.RoundToInt(length / postSpacing));
        float width = postHeight * postSprite.bounds.size.x / postSprite.bounds.size.y;
        for (int i = 0; i < spans; i++)
        {
            // Each side owns its first corner. The next side places the shared end corner.
            Vector2 point = Vector2.Lerp(start, end, (float)i / spans);
            PlaceSprite("Post", postSprite, point, 0f,
                new Vector2(width, postHeight), postTint, sortingOrder + 2);
        }
    }

    private SpriteRenderer PlaceSprite(string objectName, Sprite sprite, Vector2 center, float rotation,
        Vector2 worldSize, Color color, int order)
    {
        var item = new GameObject(objectName);
        item.layer = gameObject.layer;
        Transform itemTransform = item.transform;
        itemTransform.SetParent(transform, false);
        itemTransform.SetPositionAndRotation(
            new Vector3(center.x, center.y, transform.position.z),
            Quaternion.Euler(0f, 0f, rotation));

        Vector3 scale = itemTransform.lossyScale;
        Vector3 spriteSize = sprite.bounds.size;
        itemTransform.localScale = new Vector3(
            worldSize.x / (spriteSize.x * Mathf.Abs(scale.x)),
            worldSize.y / (spriteSize.y * Mathf.Abs(scale.y)), 1f);

        var renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = order;
        return renderer;
    }

    private void OnDestroy()
    {
        if (railSprite != null)
            Destroy(railSprite);
    }
}
