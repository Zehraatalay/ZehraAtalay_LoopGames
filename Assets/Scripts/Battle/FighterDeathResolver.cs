using System;
using UnityEngine;

internal sealed class FighterDeathResolver
{
    private readonly Fighter[] fighters;
    private readonly Fighter player;
    private readonly Action<FighterDeath> died;
    private readonly Action<DeathReward> rewardEarned;

    public FighterDeathResolver(
        Fighter[] fighters,
        Fighter player,
        Action<FighterDeath> died,
        Action<DeathReward> rewardEarned)
    {
        this.fighters = fighters;
        this.player = player;
        this.died = died;
        this.rewardEarned = rewardEarned;
    }

    // Canı biten karakterleri sahneden kaldırır ve hâlâ yaşayan düşman sayısını döndürür.
    public int ResolveDeaths()
    {
        int livingEnemies = 0;

        foreach (Fighter fighter in fighters)
        {
            GameObject character = fighter.Health.gameObject;

            if (fighter.Health.CurrentHealth == 0 && character.activeSelf)
                Kill(fighter, character);

            if (fighter != player && fighter.Alive)
                livingEnemies++;
        }

        return livingEnemies;
    }

    private void Kill(Fighter fighter, GameObject character)
    {
        if (fighter.HitRecoil != null)
            fighter.HitRecoil.Cancel();

        fighter.Body.linearVelocity = Vector2.zero;

        Bounds bounds = fighter.Collider.bounds;
        Vector2 center = bounds.center;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        if (fighter != player)
        {
            Fighter winner = fighter.LastAttacker;
            if (winner != null && winner.Alive)
                rewardEarned?.Invoke(new DeathReward(center, radius, winner.Weapons));
        }

        died?.Invoke(new FighterDeath(character, center, radius, fighter.LastHitDirection));
        character.SetActive(false);
    }
}