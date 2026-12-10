using System;
using UnityEngine;

internal sealed class CombatResolver
{
    private const float HitCooldown = 0.40f;
    private const float HitThickness = 0.085f;

    private readonly Fighter[] fighters;
    private readonly Action<SwordClash> swordClashed;
    private readonly Action<Fighter, Vector2> fighterHit;

    public CombatResolver(
        Fighter[] fighters,
        Action<SwordClash> swordClashed,
        Action<Fighter, Vector2> fighterHit)
    {
        this.fighters = fighters;
        this.swordClashed = swordClashed;
        this.fighterHit = fighterHit;
    }

    public void Tick(float now)
    {
        ResolveClashes();
        ResolveHits(now);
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
        swordClashed?.Invoke(clash);
    }

    private void ResolveHits(float now)
    {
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

            fighterHit?.Invoke(target, hitPoint);
        }
    }
}