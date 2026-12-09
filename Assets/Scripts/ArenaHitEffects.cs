using UnityEngine;
using Fighter = ArenaBattle.Fighter;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle))]
public sealed class ArenaHitEffects : MonoBehaviour
{
    [SerializeField] private ParticleSystem hitWhite;
    [SerializeField] private ParticleSystem hitGreen;
    [SerializeField] private ParticleSystem deathJuice;

    private ArenaBattle battle;

    private void Awake()
    {
        battle = GetComponent<ArenaBattle>();
    }

    private void OnEnable()
    {
        battle.BodyHitResolved += OnBodyHitResolved;
        battle.FighterDied += OnFighterDied;
    }

    private void OnDisable()
    {
        battle.BodyHitResolved -= OnBodyHitResolved;
        battle.FighterDied -= OnFighterDied;
    }

    private void OnBodyHitResolved(Fighter target, Vector2 hitPoint)
    {
        if (target.Alive)
            PlaySurvivingHit(target);

        EmitAt(hitWhite, hitPoint, 5);
        EmitAt(hitGreen, hitPoint, 7);
    }

    private static void EmitAt(ParticleSystem effect, Vector2 point, int count)
    {
        if (effect == null)
            return;

        effect.transform.position = new Vector3(
            point.x, point.y, effect.transform.position.z);

        effect.Emit(count);
    }

    private void OnFighterDied(Fighter fighter, Vector2 center, float radius)
    {
        if (fighter.Health.TryGetComponent(out AppleDeathVisual visual))
            visual.Play(battle, fighter.LastHitDirection);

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


    private void PlaySurvivingHit(Fighter target)
    {
        if (target.Health.TryGetComponent(out AppleDeathVisual visual))
            visual.PlayBodyHit(target.Body, target.LastHitDirection);

        if (deathJuice == null)
            return;

        float radius = Mathf.Max(
            target.Collider.bounds.extents.x,
            target.Collider.bounds.extents.y);

        Vector2 surfaceDirection =
            target.LastHitPoint - (Vector2)target.Collider.bounds.center;

        if (surfaceDirection.sqrMagnitude < 0.0001f)
            surfaceDirection = -target.LastHitDirection;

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
                position = target.LastHitPoint,
                velocity = outward * (radius * UnityEngine.Random.Range(5f, 9f)),
                startSize = radius * UnityEngine.Random.Range(0.20f, 0.34f),
                startLifetime = UnityEngine.Random.Range(0.14f, 0.22f),
                startColor = Color.Lerp(
                    new Color(0.20f, 0.78f, 0.08f),
                    new Color(0.55f, 1f, 0.23f),
                    UnityEngine.Random.value)
            };

            deathJuice.Emit(drop, 1);
        }
    }

}