using UnityEngine;

internal readonly struct BladeGeometry
{
    private readonly Vector2 start;
    private readonly Vector2 end;

    private BladeGeometry(Vector2 start, Vector2 end)
    {
        this.start = start;
        this.end = end;
    }

    public static BladeGeometry FromSprite(SpriteRenderer sword)
    {
        Bounds bounds = sword.sprite.bounds;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Transform blade = sword.transform;

        Vector2 start = blade.TransformPoint(
            Mathf.Lerp(min.x, max.x, 0.08f),
            Mathf.Lerp(min.y, max.y, 0.22f),
            0f);

        Vector2 end = blade.TransformPoint(
            Mathf.Lerp(min.x, max.x, 0.94f),
            Mathf.Lerp(min.y, max.y, 0.64f),
            0f);

        return new BladeGeometry(start, end);
    }

    public Vector2 ClosestPoint(Vector2 point)
    {
        Vector2 edge = end - start;
        float lengthSquared = edge.sqrMagnitude;
        float along = lengthSquared > 0f
            ? Mathf.Clamp01(Vector2.Dot(point - start, edge) / lengthSquared)
            : 0f;

        return start + edge * along;
    }

    public bool TryGetClashPoint(BladeGeometry other, float thickness, out Vector2 point)
    {
        Vector2 u = end - start;
        Vector2 v = other.end - other.start;
        float determinant = Cross(u, v);

        if (Mathf.Abs(determinant) > 0.00001f)
        {
            Vector2 delta = other.start - start;
            float s = Cross(delta, v) / determinant;
            float t = Cross(delta, u) / determinant;

            if (s >= 0f && s <= 1f && t >= 0f && t <= 1f)
            {
                point = start + u * s;
                return true;
            }
        }

        float bestDistanceSquared = float.PositiveInfinity;
        point = default;

        ConsiderContact(start, other, ref bestDistanceSquared, ref point);
        ConsiderContact(end, other, ref bestDistanceSquared, ref point);
        ConsiderContact(other.start, this, ref bestDistanceSquared, ref point);
        ConsiderContact(other.end, this, ref bestDistanceSquared, ref point);

        return bestDistanceSquared <= thickness * thickness;
    }

    private static void ConsiderContact(
        Vector2 endpoint,
        BladeGeometry other,
        ref float bestDistanceSquared,
        ref Vector2 point)
    {
        Vector2 nearest = other.ClosestPoint(endpoint);
        float distanceSquared = (endpoint - nearest).sqrMagnitude;

        if (distanceSquared >= bestDistanceSquared)
            return;

        bestDistanceSquared = distanceSquared;
        point = (endpoint + nearest) * 0.5f;
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}