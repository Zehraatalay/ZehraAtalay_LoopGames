using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)]
public sealed class OrbitingWeapons : MonoBehaviour
{
    [SerializeField] private Sprite swordSprite;
    [SerializeField, Min(0f)] private float radius = 1.40f;
    [SerializeField, Min(0.01f)] private float swordScale = 1.15f;
    [SerializeField] private float degreesPerSecond = -80f;
    [SerializeField, Min(0)] private int prewarmCount = 4;
    [SerializeField] private int sortingOrder = 1;
    [SerializeField] private PickupCollectedChannel pickupCollectedChannel;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;

    private readonly List<SpriteRenderer> swords = new List<SpriteRenderer>();
    private Transform orbit;
    private int swordCount;
    private float angle;
    private float previousAngle;
    private bool orbitPaused;

    public int WeaponCount => swordCount;
    public float Reach => swordSprite == null ? 0f :
        transform.TransformVector(Vector3.right * (radius + swordSprite.bounds.extents.x * swordScale)).magnitude;

    public SpriteRenderer GetWeapon(int index) => swords[index];

    public void RemoveWeapon(int index)
    {
        if (index < 0 || index >= swordCount)
            return;

        SpriteRenderer removed = swords[index];
        int last = --swordCount;
        swords[index] = swords[last];
        swords[last] = removed;
        removed.gameObject.SetActive(false);
        ArrangeSwords();
    }

    private void PauseOrbit()
    {
        orbitPaused = true;
    }

    private void Awake()
    {
        if (swordSprite == null)
        {
            Debug.LogError("Assign Sword Sprite on Orbiting Weapons.", this);
            enabled = false;
            return;
        }

        orbit = new GameObject("WeaponOrbit").transform;
        orbit.SetParent(transform, false);

        for (int i = 0; i < prewarmCount; i++)
            CreateSword();
    }

    public void CollectSword()
    {
        AddWeapon();
        RaisePickupCollected(PickupKind.GroundSword);
    }

    public void CollectRewardSword(bool playGroupSound)
    {
        AddWeapon();

        if (playGroupSound)
            RaisePickupCollected(PickupKind.DeathRewardGroup); 
    }

    private void RaisePickupCollected(PickupKind kind)
    {
        if (pickupCollectedChannel != null)
            pickupCollectedChannel.Raise(kind);
    }

    public void AddWeapon()
    {
        if (orbit == null)
            return;

        if (swordCount == swords.Count)
            CreateSword();

        SpriteRenderer sword = swords[swordCount];
        swordCount++;
        ArrangeSwords();
        sword.gameObject.SetActive(true);
    }

    private void FixedUpdate()
    {
        if (swordCount == 0 || orbitPaused)
            return;

        previousAngle = angle;
        angle = Mathf.Repeat(angle + degreesPerSecond * Time.fixedDeltaTime, 360f);
        orbit.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void LateUpdate()
    {
        if (swordCount == 0 || orbitPaused)
            return;

        float fraction = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
        float renderedAngle = Mathf.LerpAngle(previousAngle, angle, fraction);
        orbit.localRotation = Quaternion.Euler(0f, 0f, renderedAngle);
    }

    private void ArrangeSwords()
    {
        if (swordCount == 0)
            return;

        float angleStep = 360f / swordCount;
        for (int i = 0; i < swordCount; i++)
        {
            Quaternion radialRotation = Quaternion.Euler(0f, 0f, i * angleStep);
            Transform sword = swords[i].transform;
            sword.localPosition = radialRotation * (Vector3.right * radius);
            sword.localRotation = radialRotation;
        }
    }

    private void CreateSword()
    {
        GameObject sword = new GameObject("OrbitSword");
        sword.SetActive(false);
        sword.transform.SetParent(orbit, false);
        sword.transform.localScale = new Vector3(swordScale, swordScale, 1f);

        SpriteRenderer renderer = sword.AddComponent<SpriteRenderer>();
        renderer.sprite = swordSprite;
        renderer.sortingOrder = sortingOrder;
        swords.Add(renderer);
    }
    private void OnEnable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(OnRoundFinished);
    }

    private void OnDisable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(OnRoundFinished);
    }

    private void OnRoundFinished(bool playerWon)
    {
        PauseOrbit();
    }
}
