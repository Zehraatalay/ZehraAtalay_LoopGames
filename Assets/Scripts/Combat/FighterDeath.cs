using UnityEngine;

public readonly struct FighterDeath
{
    public readonly GameObject Character;
    public readonly Vector2 Center;
    public readonly float Radius;
    public readonly Vector2 Direction;

    public FighterDeath(GameObject character, Vector2 center, float radius, Vector2 direction)
    {
        Character = character;
        Center = center;
        Radius = radius;
        Direction = direction;
    }
}