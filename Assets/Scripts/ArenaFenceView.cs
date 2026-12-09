using System.Collections.Generic;
using UnityEngine;

public class ArenaFenceView : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;

    [SerializeField] private Transform bottomLeftPost;
    [SerializeField] private Transform bottomRightPost;
    [SerializeField] private Transform topLeftPost;
    [SerializeField] private Transform topRightPost;

    [SerializeField] private Sprite horizontalConnector;
    [SerializeField] private Sprite verticalConnector;

    private const float CornerInset = 0.18f;
    private readonly List<SpriteRenderer> connectors = new List<SpriteRenderer>();

    private void OnEnable()
    {
        arenaLayout.LayoutChanged += Apply;
        Apply(arenaLayout.PlayableArea);
    }

    private void OnDisable()
    {
        arenaLayout.LayoutChanged -= Apply;
    }

    private void Apply(Rect area)
    {
        if (area.width <= 0f || area.height <= 0f)
            return;

        Vector2 bottomLeft = new Vector2(area.xMin, area.yMin);
        Vector2 bottomRight = new Vector2(area.xMax, area.yMin);
        Vector2 topLeft = new Vector2(area.xMin, area.yMax);
        Vector2 topRight = new Vector2(area.xMax, area.yMax);

        bottomLeftPost.position = bottomLeft;
        bottomRightPost.position = bottomRight;
        topLeftPost.position = topLeft;
        topRightPost.position = topRight;

        if (horizontalConnector == null || verticalConnector == null)
            return;

        int usedCount = 0;
        PlaceEdge(bottomLeft, bottomRight, horizontalConnector, true, ref usedCount);
        PlaceEdge(topLeft, topRight, horizontalConnector, true, ref usedCount);
        PlaceEdge(bottomLeft, topLeft, verticalConnector, false, ref usedCount);
        PlaceEdge(bottomRight, topRight, verticalConnector, false, ref usedCount);

        for (int i = usedCount; i < connectors.Count; i++)
            connectors[i].gameObject.SetActive(false);
    }

    private void PlaceEdge(Vector2 start, Vector2 end, Sprite sprite,
                           bool horizontal, ref int usedCount)
    {
        Vector2 edge = end - start;
        float edgeLength = edge.magnitude;
        float usableLength = edgeLength - 2f * CornerInset;

        if (usableLength <= 0f)
            return;

        float spriteLength = horizontal ? sprite.bounds.size.x : sprite.bounds.size.y;
        int pieceCount = Mathf.CeilToInt(usableLength / spriteLength);
        float pieceLength = usableLength / pieceCount;
        float lengthScale = pieceLength / spriteLength;
        Vector2 direction = edge / edgeLength;

        for (int i = 0; i < pieceCount; i++)
        {
            if (usedCount == connectors.Count)
            {
                var piece = new GameObject("FenceConnector");
                piece.transform.SetParent(transform, false);

                var renderer = piece.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = -2;
                connectors.Add(renderer);
            }

            SpriteRenderer connector = connectors[usedCount++];
            connector.sprite = sprite;
            connector.transform.position =
                start + direction * (CornerInset + (i + 0.5f) * pieceLength);

            connector.transform.localScale = horizontal
                ? new Vector3(lengthScale, 1f, 1f)
                : new Vector3(1f, lengthScale, 1f);

            connector.gameObject.SetActive(true);
        }
    }
}