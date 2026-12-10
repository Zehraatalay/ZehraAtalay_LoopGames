using UnityEngine;

[CreateAssetMenu(menuName = "Settings/Battle Settings", fileName = "BattleSettings")]
public sealed class BattleSettings : ScriptableObject
{
    [Header("Bots")]
    [SerializeField, Min(0.1f)] private float botSpeed = 2.6f;

    [Header("Body Bounce")]
    [SerializeField, Min(0f)] private float bounceSpeed = 4.2f;
    [SerializeField, Min(0.02f)] private float bounceDuration = 0.16f;

    [Header("Combat")]
    [SerializeField, Min(0f)] private float hitCooldown = 0.40f;
    [SerializeField, Min(0.001f)] private float hitThickness = 0.085f;

    public float BotSpeed => botSpeed;
    public float BounceSpeed => bounceSpeed;
    public float BounceDuration => bounceDuration;
    public float HitCooldown => hitCooldown;
    public float HitThickness => hitThickness;
}
