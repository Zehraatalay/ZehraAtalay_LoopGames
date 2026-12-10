using UnityEngine;

internal static class ArenaSpawnLayout
{
    private static readonly Vector2[] enemyPositions =
    {
        new Vector2(0.34f, 0.69f),
        new Vector2(0.66f, 0.69f),
        new Vector2(0.50f, 0.31f)
    };

    public static int EnemyCount => enemyPositions.Length;

    public static Vector2 GetEnemyWorldPosition(int enemyIndex, Rect playableArea)
    {
        Vector2 point = enemyPositions[enemyIndex];

        return new Vector2(
            Mathf.Lerp(playableArea.xMin, playableArea.xMax, point.x),
            Mathf.Lerp(playableArea.yMin, playableArea.yMax, point.y));
    }
}