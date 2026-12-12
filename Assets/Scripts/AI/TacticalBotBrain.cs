using UnityEngine;

[CreateAssetMenu(menuName = "AI/Tactical Bot Brain", fileName = "TacticalBotBrain")]
public sealed class TacticalBotBrain : BotBrain
{
    [Header("Arming")]
    [SerializeField, Min(0), Tooltip("Bot keeps collecting until it has this many more swords than its target.")]
    private int weaponLead = 1;
    [SerializeField, Min(1), Tooltip("Bot stops collecting once it holds this many swords.")]
    private int maxWeaponsToCollect = 12;

    [Header("Targeting")]
    [SerializeField, Min(0f), Tooltip("Unarmed rivals inside this distance are attacked right away.")]
    private float opportunityRange = 2.5f;

    [Header("Safety")]
    [SerializeField, Min(0f), Tooltip("Extra distance kept from stronger rivals' sword reach.")]
    private float safetyMargin = 0.6f;
    [SerializeField, Range(0f, 1f)] private float threatAvoidance = 0.8f;
    [SerializeField, Range(0f, 1f)] private float orbitStrength = 0.6f;

    internal override Vector2 CalculateVelocity(
        int botIndex,
        Fighter[] fighters,
        float botSpeed,
        IPickupLocator pickupLocator)
    {
        Fighter bot = fighters[botIndex];
        Vector2 desired = DesiredVelocity(bot, fighters, botSpeed, pickupLocator);
        return ArenaBotSteering.AvoidBotCrowding(botIndex, desired, fighters, botSpeed);
    }

    private Vector2 DesiredVelocity(
        Fighter bot,
        Fighter[] fighters,
        float botSpeed,
        IPickupLocator pickupLocator)
    {
        Fighter target = ChooseTarget(bot, fighters);
        if (target == null)
            return Vector2.zero;

        int ownSwords = bot.Weapons.WeaponCount;
        int targetSwords = target.Weapons.WeaponCount;
        bool targetUnarmed = targetSwords == 0;
        bool hasAdvantage = ownSwords > 0 && (targetUnarmed || ownSwords >= targetSwords + weaponLead);

        if (hasAdvantage)
            return Attack(bot, target, botSpeed);

        bool wantsMore = ownSwords < maxWeaponsToCollect;
        if (wantsMore &&
            pickupLocator != null &&
            pickupLocator.TryFindNearestPickup(bot.Body.position, out Vector2 pickup))
        {
            return Collect(bot, pickup, fighters, botSpeed);
        }

        if (ownSwords > 0 && ownSwords >= targetSwords)
            return Attack(bot, target, botSpeed);

        return Kite(bot, target, fighters, botSpeed);
    }

    private Fighter ChooseTarget(Fighter bot, Fighter[] fighters)
    {
        Fighter nearest = null;
        Fighter nearestUnarmed = null;
        float nearestDistance = float.PositiveInfinity;
        float unarmedDistance = opportunityRange * opportunityRange;

        foreach (Fighter candidate in fighters)
        {
            if (candidate == bot || !candidate.Alive)
                continue;

            float distance = (candidate.Body.position - bot.Body.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = candidate;
            }

            if (candidate.Weapons.WeaponCount == 0 && distance < unarmedDistance)
            {
                unarmedDistance = distance;
                nearestUnarmed = candidate;
            }
        }

        bool canPunish = bot.Weapons.WeaponCount > 0 && nearestUnarmed != null;
        return canPunish ? nearestUnarmed : nearest;
    }

    private Vector2 Attack(Fighter bot, Fighter target, float botSpeed)
    {
        Vector2 offset = target.Body.position - bot.Body.position;
        float distance = offset.magnitude;
        Vector2 forward = distance > 0.001f ? offset / distance : Vector2.right;

        float standOff = Mathf.Max(0.15f, bot.Weapons.Reach * 0.7f);
        float approach = Mathf.Clamp((distance - standOff) * 4f, 0f, botSpeed);

        float sideStepRange = Mathf.Max(0.2f, standOff * 0.5f);
        float proximity = 1f - Mathf.Clamp01((distance - standOff) / sideStepRange);
        Vector2 side = new Vector2(-forward.y, forward.x);

        Vector2 velocity = forward * approach + side * (botSpeed * 0.4f * proximity);
        return Vector2.ClampMagnitude(velocity, botSpeed);
    }

    private Vector2 Collect(Fighter bot, Vector2 pickup, Fighter[] fighters, float botSpeed)
    {
        Vector2 toPickup = (pickup - bot.Body.position) / Time.fixedDeltaTime;
        Vector2 velocity = Vector2.ClampMagnitude(toPickup, botSpeed);
        velocity += ThreatPush(bot, fighters) * (botSpeed * threatAvoidance);
        return Vector2.ClampMagnitude(velocity, botSpeed);
    }

    private Vector2 Kite(Fighter bot, Fighter target, Fighter[] fighters, float botSpeed)
    {
        Vector2 offset = bot.Body.position - target.Body.position;
        float distance = offset.magnitude;
        Vector2 away = distance > 0.001f ? offset / distance : Vector2.up;

        float safeDistance = target.Weapons.Reach + safetyMargin;
        float retreat = Mathf.Clamp((safeDistance - distance) * 4f, -botSpeed * 0.5f, botSpeed);
        Vector2 orbit = new Vector2(-away.y, away.x);

        Vector2 velocity = away * retreat + orbit * (botSpeed * orbitStrength);
        velocity += ThreatPush(bot, fighters) * (botSpeed * threatAvoidance);
        return Vector2.ClampMagnitude(velocity, botSpeed);
    }

    private Vector2 ThreatPush(Fighter bot, Fighter[] fighters)
    {
        Vector2 push = Vector2.zero;
        int ownSwords = bot.Weapons.WeaponCount;

        foreach (Fighter other in fighters)
        {
            if (other == bot || !other.Alive || other.Weapons.WeaponCount == 0)
                continue;

            if (other.Weapons.WeaponCount < ownSwords)
                continue;

            Vector2 delta = bot.Body.position - other.Body.position;
            float distance = delta.magnitude;
            float dangerRadius = other.Weapons.Reach + safetyMargin;
            if (distance >= dangerRadius || distance < 0.001f)
                continue;

            float weight = 1f - distance / dangerRadius;
            push += delta / distance * weight;
        }

        return Vector2.ClampMagnitude(push, 1f);
    }
}