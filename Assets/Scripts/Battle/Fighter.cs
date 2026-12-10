using UnityEngine;

internal sealed class Fighter
{
    public CharacterHealth Health { get; }
    public Rigidbody2D Body { get; }
    public CircleCollider2D Collider { get; }
    public OrbitingWeapons Weapons { get; }
    public FighterHitRecoil HitRecoil { get; }
    public bool IsPlayer { get; }

    public bool Alive =>
        Health.gameObject.activeInHierarchy && Health.CurrentHealth > 0;

    private float nextHitTime;
    private Vector2 bounceDirection;
    private float bounceEndTime;

    public SwordContactHistory SwordContacts { get; } = new SwordContactHistory();

    public Vector2 LastHitDirection { get; private set; }
    public Vector2 LastHitPoint { get; private set; }
    public Fighter LastAttacker { get; private set; }

    public void RecordSwordContact(Fighter attacker, Vector2 direction, Vector2 point)
    {
        LastAttacker = attacker;
        LastHitDirection = direction;
        LastHitPoint = point;
    }

    public Fighter(
        CharacterHealth health,
        Rigidbody2D body,
        CircleCollider2D collider,
        OrbitingWeapons weapons,
        bool isPlayer)
    {
        Health = health;
        Body = body;
        Collider = collider;
        Weapons = weapons;
        IsPlayer = isPlayer;
        HitRecoil = body.GetComponent<FighterHitRecoil>();
    }

    public bool TryReceiveHit(float now, float cooldown)
    {
        if (now < nextHitTime)
            return false;

        nextHitTime = now + cooldown;

        int weaponCount = Weapons.WeaponCount;
        if (weaponCount > 0)
        {
            Weapons.RemoveWeapon(weaponCount - 1);
            return true;
        }

        int healthBeforeHit = Health.CurrentHealth;
        Health.TakeDamage(1);
        return Health.CurrentHealth < healthBeforeHit;
    }

    public void BeginBounce(Vector2 direction, float now, float duration)
    {
        if (bounceEndTime > now)
        {
            Vector2 combined = bounceDirection + direction;
            if (combined.sqrMagnitude > 0.0001f)
                direction = combined.normalized;
        }

        bounceDirection = direction;
        bounceEndTime = now + duration;
    }

    public bool TryGetBounceVelocity(
        float now,
        float duration,
        float speed,
        out Vector2 velocity)
    {
        float remaining = bounceEndTime - now;
        if (remaining <= 0f)
        {
            velocity = Vector2.zero;
            return false;
        }

        float strength = Mathf.Clamp01(remaining / duration);
        velocity = bounceDirection * (speed * strength);
        return true;
    }

}