using System.Collections.Generic;
using UnityEngine;

internal static class SwordContactDetector
{
    public static bool TrackBodyContacts(
        Fighter target,
        Fighter[] fighters,
        float hitThickness)
    {
        target.SwordContacts.BeginScan();

        Bounds bounds = target.Collider.bounds;
        Vector2 center = bounds.center;
        float reach = Mathf.Max(bounds.extents.x, bounds.extents.y) + hitThickness;
        float reachSquared = reach * reach;
        bool foundNewContact = false;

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
                BladeGeometry blade = BladeGeometry.FromSprite(sword);
                Vector2 closestPoint = blade.ClosestPoint(center);

                if ((center - closestPoint).sqrMagnitude > reachSquared)
                    continue;

                bool isNewContact = target.SwordContacts.Record(sword);
                if (foundNewContact || !isNewContact)
                    continue;

                foundNewContact = true;
                target.LastHitDirection = center - attacker.Body.position;
                target.LastHitPoint = closestPoint;
                target.LastAttacker = attacker;
            }
        }

        target.SwordContacts.EndScan();
        return foundNewContact;
    }
    public static bool TryFindSwordClash(
        OrbitingWeapons first,
        OrbitingWeapons second,
        float thickness,
        out int firstIndex,
        out int secondIndex,
        out Vector2 point)
    {
        for (int a = 0; a < first.WeaponCount; a++)
        {
            BladeGeometry firstBlade = BladeGeometry.FromSprite(first.GetWeapon(a));

            for (int b = 0; b < second.WeaponCount; b++)
            {
                BladeGeometry secondBlade = BladeGeometry.FromSprite(second.GetWeapon(b));

                if (!firstBlade.TryGetClashPoint(secondBlade, thickness, out point))
                    continue;

                firstIndex = a;
                secondIndex = b;
                return true;
            }
        }

        firstIndex = -1;
        secondIndex = -1;
        point = default;
        return false;
    }
    public static bool CanReach(Fighter first, Fighter second, float margin)
    {
        float distance = first.Weapons.Reach + second.Weapons.Reach + margin;
        return (first.Body.position - second.Body.position).sqrMagnitude
            <= distance * distance;
    }
}