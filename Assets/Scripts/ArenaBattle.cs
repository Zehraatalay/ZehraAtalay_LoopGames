using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaBattle : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private CharacterHealth player;
    [SerializeField] private Behaviour playerMovement;
    [SerializeField] private CharacterHealth[] enemies = new CharacterHealth[3];
    [SerializeField] private ArenaPickupSupply pickupSupply;
    [SerializeField] private Transform[] pickups = new Transform[0];
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField, Min(0.1f)] private float botSpeed = 2.6f;
    [SerializeField, Min(0f)] private float bounceSpeed = 4.2f;
    [SerializeField, Min(0.02f)] private float bounceDuration = 0.16f;
    [SerializeField] private ParticleSystem hitWhite;
    [SerializeField] private ParticleSystem hitGreen;
    [SerializeField] private ParticleSystem deathPuff;
    [SerializeField] private ParticleSystem deathJuice;

// Oyuncu ve üç düşman arasındaki gövde temaslarını takip eder.
private readonly bool[,] bodyContacts = new bool[4, 4];
private bool resumePlayerMovement;
    private const float HitCooldown = 0.40f;
    private const float HitThickness = 0.085f;

    private static readonly Vector2[] SpawnPositions =
    {
        new Vector2(0.34f, 0.69f),
        new Vector2(0.66f, 0.69f),
        new Vector2(0.50f, 0.31f)
    };

    private sealed class Fighter
    {
        public CharacterHealth Health;
        public Rigidbody2D Body;
        public CircleCollider2D Collider;
        public OrbitingWeapons Weapons;
        public float NextHitTime;
        public Vector2 BounceDirection;
        public float BounceEndTime;

        public HashSet<SpriteRenderer> PreviousContacts = new HashSet<SpriteRenderer>();
        public HashSet<SpriteRenderer> Contacts = new HashSet<SpriteRenderer>();

        public bool Alive => Health.gameObject.activeInHierarchy && Health.CurrentHealth > 0;
        public Vector2 LastHitDirection;
        public Vector2 LastHitPoint;
        public Fighter LastAttacker;


    }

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
    public event Action AppleHit;

    private struct Blade
    {
        public Vector2 Start;
        public Vector2 End;
    }

    private Fighter[] fighters;
    private bool placed;
    private bool finished;

    private void Awake()
    {
        if (arenaLayout == null || player == null || enemies.Length != 3)
        {
            Debug.LogError("Assign Arena Layout, Player, and exactly three Enemies.", this);
            enabled = false;
            return;
        }

        fighters = new Fighter[4];
        fighters[0] = BuildFighter(player);

        for (int i = 0; i < enemies.Length; i++)
        {
            CharacterHealth enemy = enemies[i];

            for (int j = 0; j <= i; j++)
            {
                if (fighters[j] == null || fighters[j].Health != enemy)
                    continue;

                Debug.LogError("Assign three distinct enemies and the player.", this);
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

        if (resultLabel != null)
            resultLabel.gameObject.SetActive(false);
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

        return new Fighter
        {
            Health = health,
            Body = body,
            Collider = collider,
            Weapons = weapons
        };
    }

    private void FixedUpdate()
    {
        if (finished)
            return;

        if (!placed)
        {
            Rect area = arenaLayout.PlayableArea;
            if (area.width <= 0f || area.height <= 0f)
                return;

            for (int i = 1; i < fighters.Length; i++)
            {
                Fighter enemy = fighters[i];
                Vector2 point = SpawnPositions[i - 1];

                enemy.Body.position = new Vector2(
                    Mathf.Lerp(area.xMin, area.xMax, point.x),
                    Mathf.Lerp(area.yMin, area.yMax, point.y));
            }

            placed = true;
            return;
        }

        ResolveClashes();
        ResolveHits();

        if (CheckRoundEnd())
            return;

        UpdateBodyMovement();
    }

    
    private static void EmitAt(ParticleSystem effect, Vector2 point, int count)
    {
        if (effect == null)
            return;

        effect.transform.position = new Vector3(
            point.x, point.y, effect.transform.position.z);

        effect.Emit(count);
    }
    private Vector2 DesiredBotVelocity(Fighter bot)
    {
        Vector2 origin = bot.Body.position;

        if (bot.Weapons.WeaponCount == 0 && TryFindPickup(origin, out Vector2 pickupPosition))
        {
            Vector2 velocityToPickup = (pickupPosition - origin) / Time.fixedDeltaTime;
            return Vector2.ClampMagnitude(velocityToPickup, botSpeed);
        }

        Fighter rival = FindNearestRival(bot);
        if (rival == null)
            return Vector2.zero;

        Vector2 offset = rival.Body.position - origin;

        if (bot.Weapons.WeaponCount == 0)
        {
            if (rival.Weapons.WeaponCount > 0)
                return -offset.normalized * (botSpeed * 0.7f);

            return Vector2.zero;
        }

        float distance = offset.magnitude;
        float standOff = Mathf.Max(0.15f, bot.Weapons.Reach * 0.70f);
        Vector2 forward = distance > 0.001f ? offset / distance : Vector2.right;

        float approach = Mathf.Clamp((distance - standOff) * 4f, 0f, botSpeed);
        Vector2 velocity = forward * approach;

        // Bot başka bir botla kılıç mesafesine girince hafifçe yan adım atsın.
        if (rival != fighters[0])
        {
            float sideStepRange = Mathf.Max(0.2f, standOff * 0.35f);
            float proximity = 1f - Mathf.Clamp01((distance - standOff) / sideStepRange);

            Vector2 side = new Vector2(-forward.y, forward.x);
            velocity += side * (botSpeed * 0.35f * proximity);
        }

        return Vector2.ClampMagnitude(velocity, botSpeed);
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
                if (!second.Alive)
                    continue;

                ColliderDistance2D contact = first.Collider.Distance(second.Collider);
                if (!contact.isValid)
                    continue;

                // Yeni bir sekme için önce iki gövdenin ayrılması gerekir.
                if (bodyContacts[i, j])
                {
                    if (contact.distance > 0.12f)
                        bodyContacts[i, j] = false;

                    continue;
                }

                if (contact.distance > 0.02f)
                    continue;

                bodyContacts[i, j] = true;

                Vector2 away = (Vector2)first.Collider.bounds.center
                            - (Vector2)second.Collider.bounds.center;

                away = away.sqrMagnitude > 0.000001f
                    ? away.normalized
                    : Vector2.right;

                StartBounce(first, away, now);
                StartBounce(second, -away, now);
            }
        }

        for (int i = 0; i < fighters.Length; i++)
        {
            Fighter fighter = fighters[i];
            if (!fighter.Alive)
                continue;

            float remaining = fighter.BounceEndTime - now;
            if (remaining > 0f)
            {
                // İlk anda hızlı ayrılır, sonra yavaşlar.
                float strength = Mathf.Clamp01(remaining / bounceDuration);
                fighter.Body.linearVelocity =
                    fighter.BounceDirection * (bounceSpeed * strength);
                continue;
            }

            if (i > 0)
            {
                Vector2 desiredVelocity = DesiredBotVelocity(fighter);
                fighter.Body.linearVelocity = AvoidBotCrowding(i, desiredVelocity);
            }
            else if (resumePlayerMovement)
            {
                fighter.Body.linearVelocity = Vector2.zero;
                playerMovement.enabled = true;
                resumePlayerMovement = false;
            }
        }
    }

    private void StartBounce(Fighter fighter, Vector2 direction, float now)
    {
        if (fighter.BounceEndTime > now)
        {
            Vector2 combined = fighter.BounceDirection + direction;
            if (combined.sqrMagnitude > 0.0001f)
                direction = combined.normalized;
        }

        fighter.BounceDirection = direction;
        fighter.BounceEndTime = now + bounceDuration;

        if (fighter == fighters[0] &&
            playerMovement != null &&
            playerMovement.enabled)
        {
            playerMovement.enabled = false;
            resumePlayerMovement = true;
        }
    }
    private Vector2 AvoidBotCrowding(int botIndex, Vector2 desiredVelocity)
    {
        Fighter bot = fighters[botIndex];
        Bounds ownBounds = bot.Collider.bounds;
        Vector2 center = ownBounds.center;
        float ownRadius = Mathf.Max(ownBounds.extents.x, ownBounds.extents.y);

        Vector2 away = Vector2.zero;
        float strongest = 0f;

        // fighters[0] oyuncu. Burada yalnızca diğer botları kontrol ediyoruz.
        for (int i = 1; i < fighters.Length; i++)
        {
            Fighter other = fighters[i];
            if (i == botIndex || !other.Alive)
                continue;

            Bounds otherBounds = other.Collider.bounds;
            float otherRadius = Mathf.Max(otherBounds.extents.x, otherBounds.extents.y);
            float contactDistance = ownRadius + otherRadius;
            float buffer = Mathf.Max(0.05f, contactDistance * 0.25f);

            Vector2 delta = center - (Vector2)otherBounds.center;
            float distance = delta.magnitude;
            float weight = Mathf.Clamp01(
                (contactDistance + buffer - distance) / buffer);

            if (weight <= strongest)
                continue;

            strongest = weight;
            away = distance > 0.001f
                ? delta / distance
                : (botIndex < i ? Vector2.left : Vector2.right);
        }

        if (strongest <= 0f)
            return desiredVelocity;

        float inwardSpeed = Mathf.Max(0f, -Vector2.Dot(desiredVelocity, away));
        desiredVelocity += away * (inwardSpeed * strongest);

        Vector2 tangent = new Vector2(-away.y, away.x);
        desiredVelocity += (away * 0.45f + tangent * 0.65f)
            * (botSpeed * strongest);

        return Vector2.ClampMagnitude(desiredVelocity, botSpeed);
    }
        
    private Fighter FindNearestRival(Fighter bot)
    {
        Fighter nearest = null;
        float best = float.PositiveInfinity;

        foreach (Fighter candidate in fighters)
        {
            if (candidate == bot || !candidate.Alive)
                continue;

            float distance = (candidate.Body.position - bot.Body.position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private bool TryFindPickup(Vector2 origin, out Vector2 position)
    {
        if (pickupSupply != null)
            return pickupSupply.TryFindNearestPickup(origin, out position);

        position = default;
        float best = float.PositiveInfinity;

        foreach (Transform pickup in pickups)
        {
            if (pickup == null || !pickup.gameObject.activeInHierarchy)
                continue;

            Vector2 point = pickup.position;
            float distance = (point - origin).sqrMagnitude;

            if (distance < best)
            {
                best = distance;
                position = point;
            }
        }

        return best < float.PositiveInfinity;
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
                    !CanReach(first, second, HitThickness * 2f))
                {
                    continue;
                }

                ClashOnePair(first, second);
            }
        }
    }

    private void ClashOnePair(Fighter first, Fighter second)
    {
        for (int a = 0; a < first.Weapons.WeaponCount; a++)
        {
            SpriteRenderer firstSword = first.Weapons.GetWeapon(a);
            Blade bladeA = ReadBlade(firstSword);
            Debug.DrawLine(bladeA.Start, bladeA.End, Color.cyan, Time.fixedDeltaTime);

            for (int b = 0; b < second.Weapons.WeaponCount; b++)
            {
                SpriteRenderer secondSword = second.Weapons.GetWeapon(b);
                Blade bladeB = ReadBlade(secondSword);
                Debug.DrawLine(bladeB.Start, bladeB.End, Color.yellow, Time.fixedDeltaTime);

                if (!TryGetClashPoint(bladeA, bladeB, 2f * HitThickness, out Vector2 point))
                    continue;

                Vector2 separate = first.Body.position - second.Body.position;
                Vector2 swordSeparation =
                    firstSword.transform.position - secondSword.transform.position;

                Vector2 away = (separate.normalized + swordSeparation.normalized).normalized;
                if (away == Vector2.zero)
                    away = Vector2.right;

                var clash = new SwordClash(
                    new SwordPose(firstSword),
                    new SwordPose(secondSword),
                    point,
                    away);

                first.Weapons.RemoveWeapon(a);
                second.Weapons.RemoveWeapon(b);
                SwordClashed?.Invoke(clash);
                return;
            }
        }
    }

    private void ResolveHits()
    {
        foreach (Fighter target in fighters)
        {
            if (!target.Alive)
            {
                target.PreviousContacts.Clear();
                continue;
            }

            target.Contacts.Clear();
            bool newContact = false;
            Vector2 hitPoint = target.Body.position;
            Bounds body = target.Collider.bounds;
            Vector2 center = body.center;
            float reach = Mathf.Max(body.extents.x, body.extents.y) + HitThickness;

            foreach (Fighter attacker in fighters)
            {
                if (attacker == target ||
                    !attacker.Alive ||
                    attacker.Weapons.WeaponCount == 0 ||
                    !CanReach(attacker, target, reach))
                {
                    continue;
                }

                for (int i = 0; i < attacker.Weapons.WeaponCount; i++)
                {
                    SpriteRenderer sword = attacker.Weapons.GetWeapon(i);
                    Blade blade = ReadBlade(sword);
                    Vector2 closestPoint = ClosestPointOnBlade(center, blade);

                    if ((center - closestPoint).sqrMagnitude > reach * reach)
                        continue;

                    target.Contacts.Add(sword);
                    if (!newContact && !target.PreviousContacts.Contains(sword))
                    {
                        newContact = true;
                        target.LastHitDirection = center - attacker.Body.position;
                        target.LastHitPoint = closestPoint;
                        target.LastAttacker = attacker;
                    }
                }
            }

            HashSet<SpriteRenderer> oldContacts = target.PreviousContacts;
            target.PreviousContacts = target.Contacts;
            target.Contacts = oldContacts;

            if (newContact && Time.fixedTime >= target.NextHitTime)
            {
                target.NextHitTime = Time.fixedTime + HitCooldown;
                int weaponCount = target.Weapons.WeaponCount;
                if (weaponCount > 0)
                {
                    target.Weapons.RemoveWeapon(weaponCount - 1);
                    AppleHit?.Invoke();
                    PlaySurvivingHit(target);
                    EmitAt(hitWhite, hitPoint, 5);
                    EmitAt(hitGreen, hitPoint, 7);
                    continue;
                }
                int healthBeforeHit = target.Health.CurrentHealth;
                target.Health.TakeDamage(1);

                int healthAfterHit = target.Health.CurrentHealth;
                if (healthAfterHit < healthBeforeHit)
                    AppleHit?.Invoke();
                if (healthAfterHit > 0 && healthAfterHit < healthBeforeHit)
                    PlaySurvivingHit(target);
                EmitAt(hitWhite, hitPoint, 5);
                EmitAt(hitGreen, hitPoint, 7);
            }
        }
    }

    private static bool CanReach(Fighter first, Fighter second, float margin)
    {
        float distance = first.Weapons.Reach + second.Weapons.Reach + margin;
        return (first.Body.position - second.Body.position).sqrMagnitude <= distance * distance;
    }

    private static Blade ReadBlade(SpriteRenderer sword)
    {
        Bounds sprite = sword.sprite.bounds;
        Vector3 min = sprite.min;
        Vector3 max = sprite.max;
        Transform blade = sword.transform;

        return new Blade
        {
            Start = blade.TransformPoint(
                Mathf.Lerp(min.x, max.x, 0.08f),
                Mathf.Lerp(min.y, max.y, 0.22f),
                0f),
            End = blade.TransformPoint(
                Mathf.Lerp(min.x, max.x, 0.94f),
                Mathf.Lerp(min.y, max.y, 0.64f),
                0f)
        };
    }

    private static Vector2 ClosestPointOnBlade(Vector2 point, Blade blade)
    {
        Vector2 edge = blade.End - blade.Start;
        float length = edge.sqrMagnitude;

        float along = length > 0f
            ? Mathf.Clamp01(Vector2.Dot(point - blade.Start, edge) / length)
            : 0f;

        return blade.Start + edge * along;
    }

    private static bool TryGetClashPoint(Blade a, Blade b, float thickness, out Vector2 point)
    {
        Vector2 u = a.End - a.Start;
        Vector2 v = b.End - b.Start;
        float determinant = Cross(u, v);

        if (Mathf.Abs(determinant) > 0.00001f)
        {
            Vector2 delta = b.Start - a.Start;
            float s = Cross(delta, v) / determinant;
            float t = Cross(delta, u) / determinant;

            if (s >= 0f && s <= 1f && t >= 0f && t <= 1f)
            {
                point = a.Start + u * s;
                return true;
            }
        }

        float bestDistance = float.PositiveInfinity;
        point = default;

        ConsiderContact(a.Start, b, ref bestDistance, ref point);
        ConsiderContact(a.End, b, ref bestDistance, ref point);
        ConsiderContact(b.Start, a, ref bestDistance, ref point);
        ConsiderContact(b.End, a, ref bestDistance, ref point);

        return bestDistance <= thickness * thickness;
    }

    private static void ConsiderContact(
        Vector2 endpoint,
        Blade other,
        ref float bestDistance,
        ref Vector2 point)
    {
        Vector2 nearest = ClosestPointOnBlade(endpoint, other);
        float distance = (endpoint - nearest).sqrMagnitude;

        if (distance >= bestDistance)
            return;

        bestDistance = distance;
        point = (endpoint + nearest) * 0.5f;
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private bool CheckRoundEnd()
    {
        int remaining = 0;

        foreach (Fighter fighter in fighters)
        {
            if (fighter.Health.CurrentHealth == 0 && fighter.Health.gameObject.activeSelf)
            {
                fighter.Body.linearVelocity = Vector2.zero;
                PlayDeath(fighter);
                fighter.Health.gameObject.SetActive(false);
            }

            if (fighter != fighters[0] && fighter.Alive)
                remaining++;
        }

        bool playerAlive = fighters[0].Alive;
        if (playerAlive && remaining > 0)
            return false;

        finished = true;

        if (pickupSupply != null)
            pickupSupply.StopSpawning();

        if (playerMovement != null)
            playerMovement.enabled = false;

        foreach (Fighter fighter in fighters)
        {
            if (fighter.Health.TryGetComponent(out AppleDeathVisual visual))
                visual.StopBodyHit();

            fighter.Body.linearVelocity = Vector2.zero;
            fighter.Weapons.PauseOrbit();
        }

        if (resultLabel != null)
        {
            resultLabel.text = playerAlive ? "WIN" : "DEFEAT";
            resultLabel.gameObject.SetActive(true);
        }

        return true;
    }

    private void PlaySurvivingHit(Fighter target)
    {
        if (target.Health.TryGetComponent(out AppleDeathVisual visual))
            visual.PlayBodyHit(target.Body, target.LastHitDirection);

        if (deathJuice == null)
            return;

        float radius = Mathf.Max(
            target.Collider.bounds.extents.x,
            target.Collider.bounds.extents.y);

        Vector2 surfaceDirection =
            target.LastHitPoint - (Vector2)target.Collider.bounds.center;

        if (surfaceDirection.sqrMagnitude < 0.0001f)
            surfaceDirection = -target.LastHitDirection;

        if (surfaceDirection.sqrMagnitude < 0.0001f)
            surfaceDirection = Vector2.up;

        float baseAngle = Mathf.Atan2(surfaceDirection.y, surfaceDirection.x);

        for (int i = 0; i < 7; i++)
        {
            float spread = Mathf.Lerp(-75f, 75f, i / 6f);
            float angle = baseAngle + spread * Mathf.Deg2Rad;
            Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            var drop = new ParticleSystem.EmitParams
            {
                position = target.LastHitPoint,
                velocity = outward * (radius * UnityEngine.Random.Range(5f, 9f)),
                startSize = radius * UnityEngine.Random.Range(0.20f, 0.34f),
                startLifetime = UnityEngine.Random.Range(0.14f, 0.22f),
                startColor = Color.Lerp(
                    new Color(0.20f, 0.78f, 0.08f),
                    new Color(0.55f, 1f, 0.23f),
                    UnityEngine.Random.value)
            };

            deathJuice.Emit(drop, 1);
        }
    }
    private void PlayDeath(Fighter fighter)
    {
        Bounds bounds = fighter.Collider.bounds;
        Vector2 center = bounds.center;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        if (fighter != fighters[0] && pickupSupply != null)
        {
            Fighter winner = fighter.LastAttacker;

            if (winner != null && winner.Alive)
                pickupSupply.DropDeathSwords(center, radius, winner.Weapons);
        }
        if (fighter.Health.TryGetComponent(out AppleDeathVisual visual))
            visual.Play(this, fighter.LastHitDirection);

        if (deathJuice == null)
            return;

        for (int i = 0; i < 9; i++)
        {
            float angle = (i + UnityEngine.Random.Range(0f, 0.7f)) * (2f * Mathf.PI / 9f);
            Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            var drop = new ParticleSystem.EmitParams
            {
                position = center + radial * (radius * 0.18f),
                velocity = radial * (radius * UnityEngine.Random.Range(4f, 9f)),
                startSize = radius * UnityEngine.Random.Range(0.13f, 0.30f),
                startColor = Color.Lerp(
                    new Color(0.23f, 0.76f, 0.08f),
                    new Color(0.55f, 1f, 0.26f),
                    UnityEngine.Random.value)
            };

            deathJuice.Emit(drop, 1);
        }
    }
}