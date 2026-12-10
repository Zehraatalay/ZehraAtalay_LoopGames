using UnityEngine;

public readonly struct DeathReward
{
    public readonly Vector2 Center;
    public readonly float BodyRadius;
    public readonly OrbitingWeapons Winner;

    public DeathReward(Vector2 center, float bodyRadius, OrbitingWeapons winner)
    {
        Center = center;
        BodyRadius = bodyRadius;
        Winner = winner;
    }
}