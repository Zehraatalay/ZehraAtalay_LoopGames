using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class GroundTileLayout : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private SpriteRenderer groundBackground;
    [SerializeField] private TileBase groundTile;
    [SerializeField] private TileBase grass2Tile;
    [SerializeField] private TileBase grass9Tile;
    [SerializeField] private TileBase stoneTile;
    [SerializeField] private int seed = 42;
    [SerializeField, Tooltip("Pick a new seed every time the scene starts. Turn off to reproduce a layout.")]
    private bool randomSeedEachPlay = true;
    [SerializeField, Range(0, 100)] private int grass2Chance = 10;
    [SerializeField, Range(0, 100)] private int grass9Chance = 8;
    [SerializeField, Range(0, 100)] private int stoneChance = 6;

    private Tilemap tilemap;
    private BoundsInt paintedBounds;
    private Rect paintedPlayableArea;


    private void Awake()
    {
        tilemap = GetComponent<Tilemap>();

        if (randomSeedEachPlay)
            seed = Random.Range(int.MinValue, int.MaxValue);
    }

    private void OnEnable()
    {
        arenaLayout.LayoutChanged += Paint;

        if (arenaLayout.PlayableArea.width > 0f)
            Paint(arenaLayout.PlayableArea);
    }

    private void OnDisable()
    {
        arenaLayout.LayoutChanged -= Paint;
    }

    private void Paint(Rect playableArea)
    {
        Bounds background = groundBackground.bounds;
        Vector3Int min = tilemap.WorldToCell(background.min);
        Vector3Int max = tilemap.WorldToCell(background.max);

        var bounds = new BoundsInt(
            min.x, min.y, 0,
            max.x - min.x + 1, max.y - min.y + 1, 1);

        if (bounds.Equals(paintedBounds) && playableArea.Equals(paintedPlayableArea))
            return;

        var tiles = new TileBase[bounds.size.x * bounds.size.y];
        int index = 0;

        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector3 cellMin = tilemap.CellToWorld(new Vector3Int(x, y, 0));
                Vector3 cellMax = tilemap.CellToWorld(new Vector3Int(x + 1, y + 1, 0));

                bool insideFence =
                    cellMin.x >= playableArea.xMin &&
                    cellMin.y >= playableArea.yMin &&
                    cellMax.x <= playableArea.xMax &&
                    cellMax.y <= playableArea.yMax;

                tiles[index++] = insideFence ? PickTile(x, y) : groundTile;
            }
        }
        tilemap.ClearAllTiles();
        tilemap.SetTilesBlock(bounds, tiles);
        paintedBounds = bounds;
        paintedPlayableArea = playableArea;
    }

    private TileBase PickTile(int x, int y)
    {
        uint roll;
        unchecked
        {
            uint hash = (uint)(x * 73856093 ^ y * 19349663 ^ seed);
            hash = (hash ^ (hash >> 16)) * 0x45d9f3bu;
            roll = (hash ^ (hash >> 16)) % 100u;
        }

        int threshold = grass2Chance;
        if (roll < threshold) return grass2Tile;

        threshold += grass9Chance;
        if (roll < threshold) return grass9Tile;

        threshold += stoneChance;
        if (roll < threshold) return stoneTile;

        return groundTile;

        return groundTile;
    }
}