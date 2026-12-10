using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaPickupSupply : MonoBehaviour, IPickupLocator
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private ArenaBattle arenaBattle;
    [SerializeField] private CollectiblePickup pickupTemplate;
    [SerializeField] private Transform player;
    [SerializeField, Min(1)] private int poolSize = 18;
    [SerializeField, Min(1)] private int startingCount = 14;
    [SerializeField, Min(0)] private int startingNearPlayerCount = 6;
    [SerializeField, Min(0.05f)] private float minimumSpawnDelay = 0.30f;
    [SerializeField, Min(0.05f)] private float maximumSpawnDelay = 0.55f;
    [SerializeField, Min(0f)] private float edgePadding = 0.45f;
    [SerializeField, Min(0.05f)] private float minimumSpacing = 0.85f;
    [SerializeField] private float degreesPerSecond = -55f;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
   
    private static readonly int ReservedDeathSlots = ArenaSpawnLayout.EnemyCount * ArenaDeathRewards.SwordsPerDeath;
    internal struct Slot
    {
        public GameObject Object;
        public Transform Root;
        public Transform Sword;

        public void Activate(Vector2 position, Quaternion rotation)
        {
            Vector3 previousPosition = Root.position;
            Root.position = new Vector3(position.x, position.y, previousPosition.z);
            Sword.localRotation = rotation;
            Object.SetActive(true);
        }
    }

    private readonly Collider2D[] overlaps = new Collider2D[1];
    private ContactFilter2D spawnFilter;
    private Slot[] slots;
    private int GroundSlotCount => slots.Length - ReservedDeathSlots;
    private bool ready;
    private bool stopped;
    private float nextSpawnTime;
    private float angle = -20f;
    private void OnEnable()
    {
        if (arenaBattle == null)
        {
            Debug.LogError("Assign Arena Battle on Arena Pickup Supply.", this);
            enabled = false;
            return;
        }

        arenaBattle.DeathRewardEarned += OnDeathRewardEarned;
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(OnRoundFinished);

        if (arenaBattle.PlayerWon.HasValue)
            stopped = true;
    }

    private void OnDisable()
    {
        if (arenaBattle == null)
            return;

        arenaBattle.DeathRewardEarned -= OnDeathRewardEarned;
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(OnRoundFinished);
    }

    private void OnRoundFinished(bool playerWon)
    {
        stopped = true;
    }

    private IEnumerator Start()
    {
        if (arenaLayout == null || pickupTemplate == null || player == null ||
            pickupTemplate.SwordVisual == null)
        {
            Debug.LogError("Assign the arena, player and a pickup template with a Sword Visual.", this);
            enabled = false;
            yield break;
        }

        pickupTemplate.gameObject.SetActive(false);
        slots = new Slot[Mathf.Max(1, poolSize) + ReservedDeathSlots];
        spawnFilter = new ContactFilter2D { useTriggers = true };

        for (int i = 0; i < slots.Length; i++)
        {
            CollectiblePickup pickup = Instantiate(pickupTemplate, transform);
            pickup.name = "PooledSwordPickup";
            if (i >= GroundSlotCount)
            {
                foreach (Collider2D collider in pickup.GetComponentsInChildren<Collider2D>(true))
                    collider.enabled = false;
            }
            slots[i] = new Slot
            {
                Object = pickup.gameObject,
                Root = pickup.transform,
                Sword = pickup.SwordVisual
            };
        }

        // Let the arena layout and enemy placement finish before filling the floor.
        var nextPhysicsStep = new WaitForFixedUpdate();
        do
        {
            yield return nextPhysicsStep;
        }
        while (!stopped && !TryGetSpawnArea(out _));

        if (stopped || !TryGetSpawnArea(out Rect area))
            yield break;

        PlaceStartingPickups(area);
        ScheduleNextSpawn();
        ready = true;
    }

    private void PlaceStartingPickups(Rect area)
    {
        int number = Mathf.Clamp(startingCount, 1, GroundSlotCount);
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        int nearbyCount = Mathf.Clamp(startingNearPlayerCount, 0, number);
        for (int i = 0; i < number; i++)
        {
            Vector2 position;
            if ((i < nearbyCount && TryFindNearPlayer(area, out position)) ||
                TryFindOpenPoint(area, out position))
            {
                slots[i].Activate(position, rotation);
            }
        }
    }

    private void LateUpdate()
    {
        if (!ready || stopped)
            return;

        angle = Mathf.Repeat(angle + degreesPerSecond * Time.deltaTime, 360f);
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        int freeSlot = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            if (slot.Object.activeSelf)
                slot.Sword.localRotation = rotation;
            else if (freeSlot < 0 && i < GroundSlotCount)
                freeSlot = i;
            
        }

        if (freeSlot < 0 || Time.time < nextSpawnTime)
            return;

        ScheduleNextSpawn();
        if (TryGetSpawnArea(out Rect area) && TryFindOpenPoint(area, out Vector2 position))
            slots[freeSlot].Activate(position, rotation);
    }

    private void OnDeathRewardEarned(
        Vector2 center,
        float bodyRadius,
        OrbitingWeapons winner)
    {
        if (!ready || stopped || winner == null)
            return;

        ArenaDeathRewards.Drop(
            this,
            slots,
            GroundSlotCount,
            center,
            bodyRadius,
            Quaternion.Euler(0f, 0f, angle),
            winner);
    }

    public bool TryFindNearestPickup(Vector2 origin, out Vector2 position)
    {
        position = default;
        if (!ready || stopped)
            return false;

        float best = float.PositiveInfinity;
        for (int i = 0; i < GroundSlotCount; i++)
        {
            Slot slot = slots[i];
            if (!slot.Object.activeInHierarchy)
                continue;

            Vector2 location = slot.Root.position;
            float distance = (location - origin).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                position = location;
            }
        }
        return best < float.PositiveInfinity;
    }

    private bool TryGetSpawnArea(out Rect area)
    {
        area = arenaLayout.PlayableArea;
        area.xMin += edgePadding;
        area.yMin += edgePadding;
        area.xMax -= edgePadding;
        area.yMax -= edgePadding;
        return area.width > 0f && area.height > 0f;
    }

    private bool TryFindNearPlayer(Rect area, out Vector2 position)
    {
        Vector2 origin = player.position;
        for (int i = 0; i < 24; i++)
        {
            float direction = Random.Range(0f, 2f * Mathf.PI);
            Vector2 radial = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction));
            position = origin + radial * Random.Range(1.5f, 3.1f);
            if (area.Contains(position) && IsOpen(position))
                return true;
        }

        position = default;
        return false;
    }

    private bool TryFindOpenPoint(Rect area, out Vector2 position)
    {
        for (int i = 0; i < 36; i++)
        {
            position = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            if (IsOpen(position))
                return true;
        }

        position = default;
        return false;
    }

    private bool IsOpen(Vector2 position)
    {
        float minimumSquared = minimumSpacing * minimumSpacing;
        foreach (Slot slot in slots)
        {
            if (slot.Object.activeSelf && (position - (Vector2)slot.Root.position).sqrMagnitude < minimumSquared)
                return false;
        }

        return Physics2D.OverlapCircle(position, 0.35f, spawnFilter, overlaps) == 0;
    }

    private void ScheduleNextSpawn()
    {
        float last = Mathf.Max(minimumSpawnDelay, maximumSpawnDelay);
        nextSpawnTime = Time.time + Random.Range(minimumSpawnDelay, last);
    }
}
