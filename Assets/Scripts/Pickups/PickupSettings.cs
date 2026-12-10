using UnityEngine;

[CreateAssetMenu(menuName = "Settings/Pickup Settings", fileName = "PickupSettings")]
public sealed class PickupSettings : ScriptableObject
{
    [Header("Pool")]
    [SerializeField, Min(1)] private int poolSize = 18;
    [SerializeField, Min(0), Tooltip("How many death reward bursts can be active at the same time.")]
    private int deathRewardCapacity = 3;

    [Header("Round Start")]
    [SerializeField, Min(1)] private int startingCount = 14;
    [SerializeField, Min(0)] private int startingNearPlayerCount = 6;

    [Header("Spawning")]
    [SerializeField, Min(0.05f)] private float minimumSpawnDelay = 0.30f;
    [SerializeField, Min(0.05f)] private float maximumSpawnDelay = 0.55f;
    [SerializeField, Min(0f)] private float edgePadding = 0.45f;
    [SerializeField, Min(0.05f)] private float minimumSpacing = 0.85f;

    [Header("Visual")]
    [SerializeField] private float degreesPerSecond = -55f;

    public int PoolSize => poolSize;
    public int StartingCount => startingCount;
    public int StartingNearPlayerCount => startingNearPlayerCount;
    public float MinimumSpawnDelay => minimumSpawnDelay;
    public float MaximumSpawnDelay => maximumSpawnDelay;
    public float EdgePadding => edgePadding;
    public float MinimumSpacing => minimumSpacing;
    public float DegreesPerSecond => degreesPerSecond;
    public int DeathRewardCapacity => deathRewardCapacity;
}