using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaBattle : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private CharacterHealth player;
    [SerializeField] private Behaviour playerMovement;
    [SerializeField] private CharacterHealth[] enemies = new CharacterHealth[ArenaSpawnLayout.EnemyCount];
    [SerializeField] private ArenaPickupSupply pickupSupply;
    [SerializeField, Min(0.1f)] private float botSpeed = 2.6f;
    [SerializeField, Min(0f)] private float bounceSpeed = 4.2f;
    [SerializeField, Min(0.02f)] private float bounceDuration = 0.16f;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;


    // Oyuncu ve üç düşman arasındaki gövde temaslarını takip eder.
    private BodyContactTracker bodyContacts;
    private bool resumePlayerMovement;
    private const float HitCooldown = 0.40f;
    private const float HitThickness = 0.085f;
    public readonly struct SwordPose
    {
        public readonly Sprite Sprite;
        public readonly Material Material;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Vector3 Scale;
        public readonly Color Color;
        public readonly int SortingLayerId;
        public readonly int SortingOrder;

        public SwordPose(SpriteRenderer renderer)
        {
            Transform pose = renderer.transform;
            Sprite = renderer.sprite;
            Material = renderer.sharedMaterial;
            Position = pose.position;
            Rotation = pose.rotation;
            Scale = pose.lossyScale;
            Color = renderer.color;
            SortingLayerId = renderer.sortingLayerID;
            SortingOrder = renderer.sortingOrder;
        }
    }

    public readonly struct SwordClash
    {
        public readonly SwordPose First;
        public readonly SwordPose Second;
        public readonly Vector2 Point;
        public readonly Vector2 FirstDirection;

        public SwordClash(
            SwordPose first,
            SwordPose second,
            Vector2 point,
            Vector2 firstDirection)
        {
            First = first;
            Second = second;
            Point = point;
            FirstDirection = firstDirection;
        }
    }

    public event Action<SwordClash> SwordClashed;
    internal event Action<Fighter, Vector2> BodyHitResolved;
    internal event Action<Fighter, Vector2, float> FighterDied;
    internal event Action<Vector2, float, OrbitingWeapons> DeathRewardEarned;
    public event Action<OrbitingWeapons.PickupKind> PickupCollected;
    public bool? PlayerWon => roundState switch
    {
        RoundState.Won => true,
        RoundState.Lost => false,
        _ => null
    };


    private Fighter[] fighters;
    private enum RoundState
    {
        WaitingForLayout,
        Playing,
        Won,
        Lost
    }

    private RoundState roundState = RoundState.WaitingForLayout;

    private void Awake()
    {
        if (arenaLayout == null || player == null)
        {
            Debug.LogError("Assign Arena Layout and Player on Arena Battle.", this);
            enabled = false;
            return;
        }

        if (enemies == null || enemies.Length != ArenaSpawnLayout.EnemyCount)
        {
            Debug.LogError(
                $"Assign one enemy for each spawn position. Expected {ArenaSpawnLayout.EnemyCount}.",
                this);
            enabled = false;
            return;
        }

        fighters = new Fighter[1 + enemies.Length];
        bodyContacts = new BodyContactTracker(fighters);
        fighters[0] = BuildFighter(player);

        for (int i = 0; i < enemies.Length; i++)
        {
            CharacterHealth enemy = enemies[i];

            for (int j = 0; j <= i; j++)
            {
                if (fighters[j] == null || fighters[j].Health != enemy)
                    continue;

                Debug.LogError("Each fighter must be assigned only once.", this);
                enabled = false;
                return;
            }

            fighters[i + 1] = BuildFighter(enemy);
        }

        foreach (Fighter fighter in fighters)
        {
            if (fighter != null)
                continue;

            Debug.LogError(
                "Each fighter needs Health, Rigidbody2D, CircleCollider2D and OrbitingWeapons.",
                this);
            enabled = false;
            return;
        }

    }

    private void OnEnable()
    {
        if (fighters == null)
            return;

        foreach (Fighter fighter in fighters)
        {
            if (fighter?.Weapons != null)
                fighter.Weapons.PickupCollected += OnFighterPickupCollected;
        }
    }

    private void OnDisable()
    {
        if (fighters == null)
            return;

        foreach (Fighter fighter in fighters)
        {
            if (fighter?.Weapons != null)
                fighter.Weapons.PickupCollected -= OnFighterPickupCollected;
        }
    }

    private void OnFighterPickupCollected(OrbitingWeapons.PickupKind kind)
    {
        PickupCollected?.Invoke(kind);
    }

    private static Fighter BuildFighter(CharacterHealth health)
    {
        if (health == null ||
            !health.TryGetComponent(out Rigidbody2D body) ||
            !health.TryGetComponent(out CircleCollider2D collider) ||
            !health.TryGetComponent(out OrbitingWeapons weapons))
        {
            return null;
        }

        return new Fighter(health, body, collider, weapons);
    }

    private void FixedUpdate()
    {
        switch (roundState)
        {
            case RoundState.WaitingForLayout:
                TryPlaceEnemies();
                return;

            case RoundState.Playing:
                ResolveClashes();
                ResolveHits();

                if (!CheckRoundEnd())
                    UpdateBodyMovement();

                return;

            case RoundState.Won:
            case RoundState.Lost:
                return;
        }
    }

    private void TryPlaceEnemies()
    {
        Rect area = arenaLayout.PlayableArea;
        if (area.width <= 0f || area.height <= 0f)
            return;

        for (int i = 1; i < fighters.Length; i++)
        {
            fighters[i].Body.position =
                ArenaSpawnLayout.GetEnemyWorldPosition(i - 1, area);
        }

        roundState = RoundState.Playing;
    }
    
    private void UpdateBodyMovement()
    {
        float now = Time.fixedTime;

        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter first = fighters[i];
            if (!first.Alive)
                continue;

            for (int j = i + 1; j < fighters.Length; j++)
            {
                Fighter second = fighters[j];
                if (!second.Alive || !bodyContacts.TryBeginContact(i, j, out Vector2 away))
                    continue;

                StartBounce(first, away, now);
                StartBounce(second, -away, now);
            }
        }

        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter fighter = fighters[i];
            if (!fighter.Alive)
                continue;

            if (fighter.TryGetBounceVelocity(
                    now, bounceDuration, bounceSpeed, out Vector2 bounceVelocity))
            {
                fighter.Body.linearVelocity = bounceVelocity;
                continue;
            }

            if (i > 0)
            {
                IPickupLocator pickupLocator = pickupSupply != null ? pickupSupply : null;
                fighter.Body.linearVelocity = ArenaBotSteering.CalculateVelocity(
                    i, fighters, botSpeed, pickupLocator);
            }
            else if (resumePlayerMovement)
            {
                playerMovement.enabled = true;
                resumePlayerMovement = false;
            }
        }
    }

    private void StartBounce(Fighter fighter, Vector2 direction, float now)
    {
        fighter.BeginBounce(direction, now, bounceDuration);

        if (fighter == fighters[0] &&
            playerMovement != null &&
            playerMovement.enabled)
        {
            playerMovement.enabled = false;
            resumePlayerMovement = true;
        }
    }
    
    private void ResolveClashes()
    {
        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter first = fighters[i];
            if (!first.Alive || first.Weapons.WeaponCount == 0)
                continue;

            for (int j = i + 1; j < fighters.Length; j++)
            {
                Fighter second = fighters[j];

                if (!second.Alive ||
                    second.Weapons.WeaponCount == 0 ||
                    !SwordContactDetector.CanReach(first, second, HitThickness * 2f))
                {
                    continue;
                }

                ClashOnePair(first, second);
            }
        }
    }

    private void ClashOnePair(Fighter first, Fighter second)
    {
        if (!SwordContactDetector.TryFindSwordClash(
                first.Weapons,
                second.Weapons,
                HitThickness * 2f,
                out int firstIndex,
                out int secondIndex,
                out Vector2 point))
        {
            return;
        }

        SpriteRenderer firstSword = first.Weapons.GetWeapon(firstIndex);
        SpriteRenderer secondSword = second.Weapons.GetWeapon(secondIndex);

        Vector2 bodySeparation = first.Body.position - second.Body.position;
        Vector2 swordSeparation =
            firstSword.transform.position - secondSword.transform.position;

        Vector2 away = (bodySeparation.normalized + swordSeparation.normalized).normalized;
        if (away == Vector2.zero)
            away = Vector2.right;

        var clash = new SwordClash(
            new SwordPose(firstSword),
            new SwordPose(secondSword),
            point,
            away);

        first.Weapons.RemoveWeapon(firstIndex);
        second.Weapons.RemoveWeapon(secondIndex);
        SwordClashed?.Invoke(clash);
    }

    private void ResolveHits()
    {
        float now = Time.fixedTime;

        foreach (Fighter target in fighters)
        {
            if (!target.Alive)
            {
                target.SwordContacts.Clear();
                continue;
            }

            bool newContact = SwordContactDetector.TrackBodyContacts(
                target, fighters, HitThickness);

            if (!newContact)
                continue;

            Vector2 hitPoint = target.Body.position;
            if (!target.TryReceiveHit(now, HitCooldown))
                continue;
            if (target.Alive && target.HitRecoil != null)
                target.HitRecoil.Begin(target.LastHitDirection);

            BodyHitResolved?.Invoke(target, hitPoint);
        }
    }

    private bool CheckRoundEnd()
    {
        int livingEnemies = ResolveDeathsAndCountLivingEnemies();
        bool playerAlive = fighters[0].Alive;

        if (playerAlive && livingEnemies > 0)
            return false;

        FinishRound(playerAlive);
        return true;
    }

    private int ResolveDeathsAndCountLivingEnemies()
    {
        int livingEnemies = 0;

        foreach (Fighter fighter in fighters)
        {
            GameObject character = fighter.Health.gameObject;

            if (fighter.Health.CurrentHealth == 0 && character.activeSelf)
            {
                if (fighter.HitRecoil != null)
                    fighter.HitRecoil.Cancel();

                fighter.Body.linearVelocity = Vector2.zero;
                HandleDeath(fighter);
                character.SetActive(false);
            }

            if (fighter != fighters[0] && fighter.Alive)
                livingEnemies++;
        }

        return livingEnemies;
    }

    private void FinishRound(bool playerWon)
    {
        roundState = playerWon ? RoundState.Won : RoundState.Lost;

        if (playerMovement != null)
            playerMovement.enabled = false;

        foreach (Fighter fighter in fighters)
        {
            if (fighter.Health.TryGetComponent(out AppleDeathVisual visual))
                visual.StopBodyHit();

            fighter.Body.linearVelocity = Vector2.zero;
            fighter.Weapons.PauseOrbit();
        }

        if (roundFinishedChannel != null)
            roundFinishedChannel.Raise(playerWon);
    }

    private void HandleDeath(Fighter fighter)
    {
        Bounds bounds = fighter.Collider.bounds;
        Vector2 center = bounds.center;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        if (fighter != fighters[0])
        {
            Fighter winner = fighter.LastAttacker;
            if (winner != null && winner.Alive)
                DeathRewardEarned?.Invoke(center, radius, winner.Weapons);
        }

        FighterDied?.Invoke(fighter, center, radius);
    }
        
}