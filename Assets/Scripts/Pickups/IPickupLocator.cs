using UnityEngine;

internal interface IPickupLocator
{
    bool TryFindNearestPickup(Vector2 origin, out Vector2 position);
}