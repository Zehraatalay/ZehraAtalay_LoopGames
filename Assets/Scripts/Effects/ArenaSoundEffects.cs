using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle), typeof(AudioSource))]
public sealed class ArenaSoundEffects : MonoBehaviour
{
    [SerializeField] private AudioClip swordClash;
    [SerializeField] private AudioClip appleHit;
    [SerializeField] private AudioClip bubblePickup;
    [SerializeField] private AudioClip rewardPickup;
    [SerializeField] private PickupCollectedChannel pickupCollectedChannel;
    [SerializeField] private SwordClashedChannel swordClashedChannel;

    private ArenaBattle battle;
    private AudioSource source;
    private float nextBubbleTime;

    private void Awake()
    {
        battle = GetComponent<ArenaBattle>();
        source = GetComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        if (swordClashedChannel != null)
            swordClashedChannel.Subscribe(PlayClash);
        battle.BodyHitResolved += PlayHit;
        if (pickupCollectedChannel != null)
            pickupCollectedChannel.Subscribe(OnPickupCollected);
    }

    private void OnDisable()
    {
        if (swordClashedChannel != null)
            swordClashedChannel.Unsubscribe(PlayClash);
        battle.BodyHitResolved -= PlayHit;
        if (pickupCollectedChannel != null)
            pickupCollectedChannel.Unsubscribe(OnPickupCollected);
    }

    private void OnPickupCollected(PickupKind kind)
    {
        switch (kind)
        {
            case PickupKind.GroundSword:
                PlayPickup();
                break;

            case PickupKind.DeathRewardGroup:
                PlayRewardPickup();
                break;
        }
    }

    private void PlayClash(SwordClash clash)
    {
        if (swordClash != null)
            source.PlayOneShot(swordClash, 0.65f);
    }

    private void PlayHit(Fighter target, Vector2 hitPoint)
    {
        if (appleHit != null)
            source.PlayOneShot(appleHit, 0.80f);
    }

    private void PlayPickup()
    {
        if (bubblePickup == null || Time.unscaledTime < nextBubbleTime)
            return;

        nextBubbleTime = Time.unscaledTime + 0.06f;
        source.PlayOneShot(bubblePickup, 0.55f);
    }
    private void PlayRewardPickup()
    {
        if (rewardPickup != null)
            source.PlayOneShot(rewardPickup, 0.55f);
    }
}