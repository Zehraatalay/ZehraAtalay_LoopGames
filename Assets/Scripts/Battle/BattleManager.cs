using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class BattleManager : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private CharacterHealth player;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private CharacterHealth[] enemies = new CharacterHealth[0];
    [SerializeField, Tooltip("Normalized (0-1) positions inside the playable area, one per enemy.")]
    private Vector2[] enemySpawnPoints =
    {
        new Vector2(0.34f, 0.69f),
        new Vector2(0.66f, 0.69f),
        new Vector2(0.50f, 0.31f)
    };
    [SerializeField, FormerlySerializedAs("pickupSupply"), Tooltip("Any component that implements IPickupLocator.")]
    private MonoBehaviour pickupLocatorSource;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private SwordClashedChannel swordClashedChannel;
    [SerializeField] private FighterHitChannel fighterHitChannel;
    [SerializeField] private FighterDiedChannel fighterDiedChannel;
    [SerializeField] private DeathRewardChannel deathRewardChannel;
    [SerializeField] private SignalChannel roundStartRequested;
    [SerializeField] private BattleSettings settings;
    [SerializeField] private BotBrain botBrain;
    [SerializeField] private BotBrain hardBotBrain;
    [SerializeField] private PlayerPreferences preferences;

    private CombatResolver combat;
    private IPickupLocator pickupLocator;
    private FighterDeathResolver deaths;
    private FighterBounceResolver bounces;
    private bool resumePlayerMovement;
    private Fighter playerFighter;
    private bool startRequested;                                   

    private Fighter[] fighters;

    private enum RoundState
    {
        WaitingForLayout,
        WaitingForStart,
        Playing,
        Won,
        Lost
    }

    private RoundState roundState = RoundState.WaitingForLayout;

    private void Awake()
    {
        #if !UNITY_WEBGL
        Application.targetFrameRate = 60;
        #endif
        if (arenaLayout == null || player == null || settings == null || botBrain == null)
        {
            Debug.LogError("Assign Arena Layout, Player, Battle Settings and Bot Brain on Battle Manager.", this);
            enabled = false;
            return;
        }
        pickupLocator = pickupLocatorSource as IPickupLocator;
        if (pickupLocatorSource != null && pickupLocator == null)
        {
            Debug.LogError("Pickup Locator Source must implement IPickupLocator.", this);
            enabled = false;
            return;
        }

        if (enemies == null || enemies.Length == 0 ||
            enemySpawnPoints == null || enemySpawnPoints.Length != enemies.Length)
        {
            Debug.LogError("Assign at least one enemy and exactly one spawn point per enemy.", this);
            enabled = false;
            return;
        }

        fighters = new Fighter[1 + enemies.Length];
        playerFighter = BuildFighter(player, true);   
        fighters[0] = playerFighter;                   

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

            fighters[i + 1] = BuildFighter(enemy, false);   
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

        bounces = new FighterBounceResolver(fighters, settings.BounceSpeed, settings.BounceDuration, OnBounceStarted);
        combat = new CombatResolver(fighters, settings.HitCooldown, settings.HitThickness, RaiseSwordClash, RaiseFighterHit);
        deaths = new FighterDeathResolver(fighters, RaiseFighterDied, RaiseDeathReward);   

        if (roundStartRequested != null && playerMovement != null)
            playerMovement.SetMovementLocked(true);
    }

    private void OnEnable()
    {
        if (roundStartRequested != null)
            roundStartRequested.Subscribe(OnRoundStartRequested);
    }

    private void OnDisable()
    {
        if (roundStartRequested != null)
            roundStartRequested.Unsubscribe(OnRoundStartRequested);
    }

    private void OnRoundStartRequested()
    {
        startRequested = true;
    }

    private void BeginRound()
    {
        if (hardBotBrain != null && preferences != null && preferences.HardModeEnabled)
            botBrain = hardBotBrain;
        roundState = RoundState.Playing;

        if (playerMovement != null)
            playerMovement.SetMovementLocked(false);
    }

    private static Fighter BuildFighter(CharacterHealth health, bool isPlayer)
    {
        if (health == null ||
            !health.TryGetComponent(out Rigidbody2D body) ||
            !health.TryGetComponent(out CircleCollider2D collider) ||
            !health.TryGetComponent(out OrbitingWeapons weapons))
        {
            return null;
        }

        return new Fighter(health, body, collider, weapons, isPlayer);
    }

    private void FixedUpdate()
    {
        switch (roundState)
        {
            case RoundState.WaitingForLayout:
                TryPlaceEnemies();
                return;

            case RoundState.WaitingForStart:
                if (startRequested)
                    BeginRound();
                return;

            case RoundState.Playing:
                combat.Tick(Time.fixedTime);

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
            fighters[i].Body.position = ToWorldPoint(enemySpawnPoints[i - 1], area);
        }

        roundState = roundStartRequested != null ? RoundState.WaitingForStart : RoundState.Playing;
    }

    private static Vector2 ToWorldPoint(Vector2 normalized, Rect area)
    {
        return new Vector2(
            Mathf.Lerp(area.xMin, area.xMax, normalized.x),
            Mathf.Lerp(area.yMin, area.yMax, normalized.y));
    }

    private void UpdateBodyMovement()
    {
        float now = Time.fixedTime;
        bounces.BeginNewContactBounces(now);

        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter fighter = fighters[i];
            if (!fighter.Alive)
                continue;

            if (bounces.TryApplyBounce(fighter, now))
                continue;

            if (!fighter.IsPlayer)   
            {
                fighter.Body.linearVelocity = botBrain.CalculateVelocity(i, fighters, settings.BotSpeed, pickupLocator);
            }
            else if (resumePlayerMovement)
            {
                playerMovement.SetMovementLocked(false);
                resumePlayerMovement = false;
            }
        }
    }
    private void OnValidate()
    {
        if (pickupLocatorSource != null && !(pickupLocatorSource is IPickupLocator))
        {
            Debug.LogWarning($"{pickupLocatorSource.GetType().Name} does not implement IPickupLocator.", this);
            pickupLocatorSource = null;
        }
    }

    private void OnBounceStarted(Fighter fighter)
    {
        if (!fighter.IsPlayer || playerMovement == null || playerMovement.IsMovementLocked)   
            return;

        playerMovement.SetMovementLocked(true);
        resumePlayerMovement = true;
    }

    private bool CheckRoundEnd()
    {
        int livingEnemies = deaths.ResolveDeaths();
        bool playerAlive = playerFighter.Alive;   

        if (playerAlive && livingEnemies > 0)
            return false;

        FinishRound(playerAlive);
        return true;
    }

    private void FinishRound(bool playerWon)
    {
        roundState = playerWon ? RoundState.Won : RoundState.Lost;

        if (playerMovement != null)
            playerMovement.SetMovementLocked(true);

        foreach (Fighter fighter in fighters)
            fighter.Body.linearVelocity = Vector2.zero;

        if (roundFinishedChannel != null)
            roundFinishedChannel.Raise(playerWon);
    }

    private void RaiseFighterHit(Fighter target, Vector2 hitPoint)
    {
        if (fighterHitChannel == null)
            return;

        Bounds bounds = target.Collider.bounds;
        fighterHitChannel.Raise(new FighterHit(
            target.Health.gameObject,
            hitPoint,
            target.LastHitPoint,
            target.LastHitDirection,
            bounds.center,
            Mathf.Max(bounds.extents.x, bounds.extents.y),
            target.Alive));
    }

    private void RaiseSwordClash(SwordClash clash)
    {
        if (swordClashedChannel != null)
            swordClashedChannel.Raise(clash);
    }

    private void RaiseFighterDied(FighterDeath death)
    {
        if (fighterDiedChannel != null)
            fighterDiedChannel.Raise(death);
    }

    private void RaiseDeathReward(DeathReward reward)
    {
        if (deathRewardChannel != null)
            deathRewardChannel.Raise(reward);
    }
}