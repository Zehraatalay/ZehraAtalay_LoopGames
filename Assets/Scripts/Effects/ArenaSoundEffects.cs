using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle), typeof(AudioSource))]
public sealed class ArenaSoundEffects : MonoBehaviour
{
    [SerializeField] private AudioClip swordClash;
    [SerializeField] private AudioClip appleHit;
    [SerializeField] private AudioClip bubblePickup;
    [SerializeField] private AudioClip rewardPickup;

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
        battle.SwordClashed += PlayClash;
        battle.BodyHitResolved += PlayHit;
        battle.PickupCollected += OnPickupCollected;
    }

    private void OnDisable()
    {
        battle.SwordClashed -= PlayClash;
        battle.BodyHitResolved -= PlayHit;
        battle.PickupCollected -= OnPickupCollected;
    }

    private void OnPickupCollected(OrbitingWeapons.PickupKind kind)
    {
        switch (kind)
        {
            case OrbitingWeapons.PickupKind.GroundSword:
                PlayPickup();
                break;

            case OrbitingWeapons.PickupKind.DeathRewardGroup:
                PlayRewardPickup();
                break;
        }
    }

    private void PlayClash(ArenaBattle.SwordClash clash)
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