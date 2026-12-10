using System.Collections;
using UnityEngine;
using Slot = ArenaPickupSupply.Slot;

internal static class ArenaDeathRewards
{
    internal const int SwordsPerDeath = 5;

    public static void Drop(
        MonoBehaviour coroutineHost,
        Slot[] slots,
        int firstRewardSlot,
        Vector2 center,
        float bodyRadius,
        Quaternion rotation,
        OrbitingWeapons winner)
    {
        int dropped = 0;

        for (int i = firstRewardSlot; i < slots.Length && dropped < SwordsPerDeath; i++)
        {
            Slot slot = slots[i];
            if (slot.Object.activeSelf)
                continue;

            Vector2 offset = dropped == 0
                ? Vector2.zero
                : Random.insideUnitCircle * (bodyRadius * 0.32f);

            slot.Activate(center + offset, rotation);
            coroutineHost.StartCoroutine(FlyToWinner(slot, winner, dropped));
            dropped++;
        }
    }

    private static IEnumerator FlyToWinner(Slot slot, OrbitingWeapons winner, int index)
    {
        Vector3 start = slot.Root.position;
        float delay = 0.12f + index * 0.008f;
        const float travelTime = 0.16f;
        float elapsed = 0f;

        while (elapsed < delay + travelTime)
        {
            if (winner == null || !winner.gameObject.activeInHierarchy)
            {
                slot.Object.SetActive(false);
                yield break;
            }

            if (elapsed >= delay)
            {
                float t = Mathf.Clamp01((elapsed - delay) / travelTime);
                Vector3 destination = winner.transform.position;
                destination.z = start.z;
                slot.Root.position = Vector3.LerpUnclamped(start, destination, t * t);
            }

            yield return null;
            elapsed += Time.deltaTime;
        }

        slot.Object.SetActive(false);

        if (winner != null && winner.gameObject.activeInHierarchy)
            winner.CollectRewardSword(index == 0);
    }
}