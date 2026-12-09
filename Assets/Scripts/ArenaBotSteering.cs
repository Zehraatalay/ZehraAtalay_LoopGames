using UnityEngine;
using Fighter = ArenaBattle.Fighter;

internal static class ArenaBotSteering
{
    public static Vector2 CalculateVelocity(
        int botIndex,
        Fighter[] fighters,
        float botSpeed,
        ArenaPickupSupply pickupSupply,
        Transform[] pickups)
    {
        Fighter bot = fighters[botIndex];
        Vector2 desiredVelocity = DesiredBotVelocity(
            bot, fighters, botSpeed, pickupSupply, pickups);

        return AvoidBotCrowding(botIndex, desiredVelocity, fighters, botSpeed);
    }

    private static Vector2 DesiredBotVelocity(
    Fighter bot,
    Fighter[] fighters,
    float botSpeed,
    ArenaPickupSupply pickupSupply,
    Transform[] pickups)
    {
        Vector2 origin = bot.Body.position;

        if (bot.Weapons.WeaponCount == 0 &&
            TryFindPickup(origin, pickupSupply, pickups, out Vector2 pickupPosition))
        {
            Vector2 velocityToPickup = (pickupPosition - origin) / Time.fixedDeltaTime;
            return Vector2.ClampMagnitude(velocityToPickup, botSpeed);
        }

        Fighter rival = FindNearestRival(bot, fighters);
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

    private static Vector2 AvoidBotCrowding(
    int botIndex,
    Vector2 desiredVelocity,
    Fighter[] fighters,
    float botSpeed)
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

    private static Fighter FindNearestRival(Fighter bot, Fighter[] fighters)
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

    private static bool TryFindPickup(
    Vector2 origin,
    ArenaPickupSupply pickupSupply,
    Transform[] pickups,
    out Vector2 position)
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
}