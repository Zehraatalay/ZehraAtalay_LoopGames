using UnityEngine;

public readonly struct FighterHit
{
    public readonly GameObject Character;
    public readonly Vector2 HitPoint;
    public readonly Vector2 ContactPoint;
    public readonly Vector2 Direction;
    public readonly Vector2 BodyCenter;
    public readonly float BodyRadius;
    public readonly bool Survived;

    public FighterHit(
        GameObject character,
        Vector2 hitPoint,
        Vector2 contactPoint,
        Vector2 direction,
        Vector2 bodyCenter,
        float bodyRadius,
        bool survived)
    {
        Character = character;
        HitPoint = hitPoint;
        ContactPoint = contactPoint;
        Direction = direction;
        BodyCenter = bodyCenter;
        BodyRadius = bodyRadius;
        Survived = survived;
    }
}