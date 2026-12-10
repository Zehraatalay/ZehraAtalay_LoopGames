using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaHitEffects : MonoBehaviour
{
    [SerializeField] private ParticleSystem hitWhite;
    [SerializeField] private ParticleSystem hitGreen;
    [SerializeField] private ParticleSystem deathJuice;
    [SerializeField] private FighterHitChannel fighterHitChannel;
    [SerializeField] private FighterDiedChannel fighterDiedChannel;

    private void OnEnable()
    {
        if (fighterHitChannel != null)
            fighterHitChannel.Subscribe(OnFighterHit);
        if (fighterDiedChannel != null)
            fighterDiedChannel.Subscribe(OnFighterDied);
    }

    private void OnDisable()
    {
        if (fighterHitChannel != null)
            fighterHitChannel.Unsubscribe(OnFighterHit);
        if (fighterDiedChannel != null)
            fighterDiedChannel.Unsubscribe(OnFighterDied);
    }

    private void OnFighterHit(FighterHit hit)
    {
        if (hit.Survived)
            PlaySurvivingHit(hit);

        EmitAt(hitWhite, hit.HitPoint, 5);
        EmitAt(hitGreen, hit.HitPoint, 7);
    }

    private static void EmitAt(ParticleSystem effect, Vector2 point, int count)
    {
        if (effect == null)
            return;

        effect.transform.position = new Vector3(
            point.x, point.y, effect.transform.position.z);

        effect.Emit(count);
    }

    private void OnFighterDied(FighterDeath death)
    {
        if (death.Character.TryGetComponent(out AppleDeathVisual visual))
            visual.Play(this, death.Direction);

        Vector2 center = death.Center;
        float radius = death.Radius;

        if (deathJuice == null)
            return;

        for (int i = 0; i < 9; i++)
        {
            float angle = (i + Random.Range(0f, 0.7f)) * (2f * Mathf.PI / 9f);
            Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            var drop = new ParticleSystem.EmitParams
            {
                position = center + radial * (radius * 0.18f),
                velocity = radial * (radius * Random.Range(4f, 9f)),
                startSize = radius * Random.Range(0.13f, 0.30f),
                startColor = Color.Lerp(
                    new Color(0.23f, 0.76f, 0.08f),
                    new Color(0.55f, 1f, 0.26f),
                    Random.value)
            };

            deathJuice.Emit(drop, 1);
        }
    }

    private void PlaySurvivingHit(FighterHit hit)
    {
        if (hit.Character.TryGetComponent(out AppleDeathVisual visual))
            visual.PlayBodyHit();

        if (deathJuice == null)
            return;

        float radius = hit.BodyRadius;
        Vector2 surfaceDirection = hit.ContactPoint - hit.BodyCenter;

        if (surfaceDirection.sqrMagnitude < 0.0001f)
            surfaceDirection = -hit.Direction;

        if (surfaceDirection.sqrMagnitude < 0.0001f)
            surfaceDirection = Vector2.up;

        float baseAngle = Mathf.Atan2(surfaceDirection.y, surfaceDirection.x);

        for (int i = 0; i < 7; i++)
        {
            float spread = Mathf.Lerp(-75f, 75f, i / 6f);
            float angle = baseAngle + spread * Mathf.Deg2Rad;
            Vector2 outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            var drop = new ParticleSystem.EmitParams
            {
                position = hit.ContactPoint,
                velocity = outward * (radius * Random.Range(5f, 9f)),
                startSize = radius * Random.Range(0.20f, 0.34f),
                startLifetime = Random.Range(0.14f, 0.22f),
                startColor = Color.Lerp(
                    new Color(0.20f, 0.78f, 0.08f),
                    new Color(0.55f, 1f, 0.23f),
                    Random.value)
            };

            deathJuice.Emit(drop, 1);
        }
    }
}