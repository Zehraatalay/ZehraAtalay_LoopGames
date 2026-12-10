using UnityEngine;

[CreateAssetMenu(menuName = "AI/Standard Bot Brain", fileName = "StandardBotBrain")]
public sealed class StandardBotBrain : BotBrain
{
    internal override Vector2 CalculateVelocity(
        int botIndex,
        Fighter[] fighters,
        float botSpeed,
        IPickupLocator pickupLocator)
    {
        return ArenaBotSteering.CalculateVelocity(botIndex, fighters, botSpeed, pickupLocator);
    }
}