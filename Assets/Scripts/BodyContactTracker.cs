using UnityEngine;

internal sealed class BodyContactTracker
{
    private const float ContactDistance = 0.02f;
    private const float ReleaseDistance = 0.12f;

    private readonly Fighter[] fighters;
    private readonly bool[,] touching;

    public BodyContactTracker(Fighter[] fighters)
    {
        this.fighters = fighters;
        touching = new bool[fighters.Length, fighters.Length];
    }

    public bool TryBeginContact(int firstIndex, int secondIndex, out Vector2 away)
    {
        away = Vector2.zero;

        CircleCollider2D first = fighters[firstIndex].Collider;
        CircleCollider2D second = fighters[secondIndex].Collider;

        ColliderDistance2D contact = first.Distance(second);
        if (!contact.isValid)
            return false;

        if (touching[firstIndex, secondIndex])
        {
            if (contact.distance > ReleaseDistance)
                touching[firstIndex, secondIndex] = false;

            return false;
        }

        if (contact.distance > ContactDistance)
            return false;

        touching[firstIndex, secondIndex] = true;

        Vector2 separation = (Vector2)first.bounds.center - (Vector2)second.bounds.center;
        away = separation.sqrMagnitude > 0.000001f
            ? separation.normalized
            : Vector2.right;

        return true;
    }
}