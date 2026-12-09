using System;
using UnityEngine;

public class PickupCollector : MonoBehaviour
{
    [SerializeField] private int collectedCount;
    [SerializeField] private OrbitingWeapons orbitingWeapons;
    public int CollectedCount => collectedCount;
    public event Action<int> CountChanged;

    public void Collect()
    {
        collectedCount++;
        orbitingWeapons?.CollectSword();
        CountChanged?.Invoke(collectedCount);
    }
}