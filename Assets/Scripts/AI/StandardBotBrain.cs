using UnityEngine;

[CreateAssetMenu(menuName = "AI/Standard Bot Brain", fileName = "StandardBotBrain")]
public sealed class StandardBotBrain : BotBrain
{
    [SerializeField, Range(0.3f, 1f), Tooltip("Scales bot speed. Lower is easier.")]
    private float speedMultiplier = 0.75f;

    internal override Vector2 CalculateVelocity(
        int botIndex,
        Fighter[] fighters,
        float botSpeed,
        IPickupLocator pickupLocator)
    {
        return ArenaBotSteering.CalculateVelocity(
            botIndex, fighters, botSpeed * speedMultiplier, pickupLocator);
    }
}