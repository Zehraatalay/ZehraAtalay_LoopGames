using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaBattle : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private CharacterHealth player;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private CharacterHealth[] enemies = new CharacterHealth[ArenaSpawnLayout.EnemyCount];
    [SerializeField] private ArenaPickupSupply pickupSupply;
    [SerializeField, Min(0.1f)] private float botSpeed = 2.6f;
    [SerializeField, Min(0f)] private float bounceSpeed = 4.2f;
    [SerializeField, Min(0.02f)] private float bounceDuration = 0.16f;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private SwordClashedChannel swordClashedChannel;
    [SerializeField] private FighterHitChannel fighterHitChannel;
    [SerializeField] private FighterDiedChannel fighterDiedChannel;
    [SerializeField] private DeathRewardChannel deathRewardChannel;

    private CombatResolver combat;
    private FighterDeathResolver deaths;
    private FighterBounceResolver bounces;
    private bool resumePlayerMovement;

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
        bounces = new FighterBounceResolver(fighters, bounceSpeed, bounceDuration, OnBounceStarted);
        combat = new CombatResolver(fighters, RaiseSwordClash, RaiseFighterHit);
        deaths = new FighterDeathResolver(fighters, fighters[0], RaiseFighterDied, RaiseDeathReward);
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
            fighters[i].Body.position =
                ArenaSpawnLayout.GetEnemyWorldPosition(i - 1, area);
        }

        roundState = RoundState.Playing;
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

            if (i > 0)
            {
                IPickupLocator pickupLocator = pickupSupply != null ? pickupSupply : null;
                fighter.Body.linearVelocity = ArenaBotSteering.CalculateVelocity(
                    i, fighters, botSpeed, pickupLocator);
            }
            else if (resumePlayerMovement)
            {
                playerMovement.SetMovementLocked(false);
                resumePlayerMovement = false;
            }
        }
    }

    private void OnBounceStarted(Fighter fighter)
    {
        if (fighter != fighters[0] || playerMovement == null || playerMovement.IsMovementLocked)
            return;

        playerMovement.SetMovementLocked(true);
        resumePlayerMovement = true;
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

    private bool CheckRoundEnd()
    {
        int livingEnemies = deaths.ResolveDeaths();
        bool playerAlive = fighters[0].Alive;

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
        {
            if (fighter.Health.TryGetComponent(out AppleDeathVisual visual))
                visual.StopBodyHit();

            fighter.Body.linearVelocity = Vector2.zero;
            fighter.Weapons.PauseOrbit();
        }

        if (roundFinishedChannel != null)
            roundFinishedChannel.Raise(playerWon);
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