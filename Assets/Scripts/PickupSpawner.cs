using System.Collections;
using UnityEngine;

public class PickupSpawner : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private CollectiblePickup[] pickups;

    private const float EdgeClearance = 0.35f;

    private const int MaxSpawnAttempts = 8;
    private readonly Collider2D[] overlapResults = new Collider2D[1];


    private void OnEnable()
    {
        StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(1f, 2.5f));
            SpawnAvailablePickup();
        }
    }

    private void SpawnAvailablePickup()
    {
        foreach (CollectiblePickup pickup in pickups)
        {
            if (pickup.gameObject.activeSelf)
                continue;

            if (TryFindSpawnPosition(out Vector2 position))
            {
                pickup.transform.position = new Vector3(position.x, position.y, 0f);
                pickup.gameObject.SetActive(true);
            }

            return;
        }
    }

    private bool TryFindSpawnPosition(out Vector2 position)
    {
        position = default;

        Rect area = arenaLayout.PlayableArea;
        if (area.width <= 2f * EdgeClearance ||
            area.height <= 2f * EdgeClearance)
            return false;

        var filter = new ContactFilter2D { useTriggers = true };

        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            float x = Random.Range(area.xMin + EdgeClearance,
                                area.xMax - EdgeClearance);
            float y = Random.Range(area.yMin + EdgeClearance,
                                area.yMax - EdgeClearance);
            var candidate = new Vector2(x, y);

            int overlapCount = Physics2D.OverlapCircle(
                candidate, EdgeClearance, filter, overlapResults);

            if (overlapCount == 0)
            {
                position = candidate;
                return true;
            }
        }

        return false;
    }
}