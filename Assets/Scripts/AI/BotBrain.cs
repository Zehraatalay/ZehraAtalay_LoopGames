using UnityEngine;

public abstract class BotBrain : ScriptableObject
{
    internal abstract Vector2 CalculateVelocity(
        int botIndex,
        Fighter[] fighters,
        float botSpeed,
        IPickupLocator pickupLocator);
}