using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class AppleDeathVisual : MonoBehaviour
{
    [SerializeField] private Material flashMaterial;
    [SerializeField, Min(0.05f)] private float duration = 0.32f;
    [SerializeField, Min(0f)] private float flashDuration = 0.11f;
    [SerializeField, Min(0f)] private float travelInBodyWidths = 2.4f;
    [SerializeField] private float spinDegrees = 270f;

    private Transform ghost;
    private SpriteRenderer[] sources;
    private SpriteRenderer[] copies;
    private SpriteRenderer body;
    private MaterialPropertyBlock properties;

    [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.10f;
    [SerializeField, Min(0.01f)] private float hitRecoilDuration = 0.12f;
    [SerializeField, Min(0f)] private float hitRecoilBodyWidths = 0.45f;

    private Material[] restMaterials;
    private Rigidbody2D hitBody;
    private Vector2 recoilVelocity;
    private float recoilTimeLeft;
    private Coroutine hitFlash;

    public void PlayBodyHit(Rigidbody2D fighterBody, Vector2 direction)
    {
        if (body == null || sources == null)
            return;

        if (flashMaterial != null)
        {
            if (hitFlash != null)
                StopCoroutine(hitFlash);

            hitFlash = StartCoroutine(FlashOnHit());
        }

        if (direction.sqrMagnitude < 0.0001f)
            return;

        hitBody = fighterBody;
        recoilTimeLeft = hitRecoilDuration;

        // Hız giderek azalırken toplam mesafe yaklaşık 0.45 elma genişliği.
        float distance = body.bounds.size.x * hitRecoilBodyWidths;
        recoilVelocity = direction.normalized * (2f * distance / hitRecoilDuration);
    }

    private IEnumerator FlashOnHit()
    {
        for (int i = 0; i < sources.Length; i++)
            sources[i].sharedMaterial = flashMaterial;

        yield return new WaitForSeconds(hitFlashDuration);

        RestoreBodyMaterials();
        hitFlash = null;
    }

    private void FixedUpdate()
    {
        if (recoilTimeLeft <= 0f || hitBody == null)
            return;

        float step = Mathf.Min(Time.fixedDeltaTime, recoilTimeLeft);
        float remainingAfterStep = recoilTimeLeft - step;
        float averageStrength =
            (recoilTimeLeft + remainingAfterStep) / (2f * hitRecoilDuration);

        hitBody.linearVelocity =
            recoilVelocity * (averageStrength * step / Time.fixedDeltaTime);

        recoilTimeLeft = remainingAfterStep;
    }

    private void RestoreBodyMaterials()
    {
        if (restMaterials == null)
            return;

        for (int i = 0; i < sources.Length; i++)
            sources[i].sharedMaterial = restMaterials[i];
    }

    public void StopBodyHit()
    {
        if (hitFlash != null)
        {
            StopCoroutine(hitFlash);
            hitFlash = null;
            RestoreBodyMaterials();
        }

        recoilTimeLeft = 0f;
        hitBody = null;
    }

    private void OnDisable()
    {
        StopBodyHit();
    }
    private void Awake()
    {
        Transform visual = transform.Find("WalkVisual");
        if (visual == null)
            return;

        Transform bodyTransform = visual.Find("Body");
        if (bodyTransform == null ||
            !bodyTransform.TryGetComponent(out body))
            return;

        sources = visual.GetComponentsInChildren<SpriteRenderer>(true);
        restMaterials = new Material[sources.Length];
        for (int i = 0; i < sources.Length; i++)
            restMaterials[i] = sources[i].sharedMaterial;
        copies = new SpriteRenderer[sources.Length];
        properties = new MaterialPropertyBlock();

        ghost = new GameObject(name + " Death Visual").transform;
        ghost.gameObject.SetActive(false);

        for (int i = 0; i < sources.Length; i++)
        {
            Transform part = new GameObject(sources[i].name).transform;
            part.SetParent(ghost, false);
            copies[i] = part.gameObject.AddComponent<SpriteRenderer>();
        }
    }

    public void Play(MonoBehaviour host, Vector2 direction)
    {
        if (ghost == null || ghost.gameObject.activeSelf)
            return;

        Vector3 origin = body.bounds.center;
        float width = body.bounds.size.x;
        ghost.SetPositionAndRotation(origin, Quaternion.identity);
        ghost.localScale = Vector3.one;

        for (int i = 0; i < sources.Length; i++)
        {
            SpriteRenderer source = sources[i];
            SpriteRenderer copy = copies[i];

            copy.enabled = source.enabled && source.gameObject.activeInHierarchy;
            copy.sprite = source.sprite;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            copy.color = source.color;
            copy.sortingLayerID = source.sortingLayerID;
            copy.sortingOrder = source.sortingOrder;
            copy.transform.SetPositionAndRotation(
                source.transform.position, source.transform.rotation);
            copy.transform.localScale = source.transform.lossyScale;
            copy.sharedMaterial = flashMaterial != null
                ? flashMaterial
                : source.sharedMaterial;

            source.GetPropertyBlock(properties);
            copy.SetPropertyBlock(properties);
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = new Vector2(0.55f, -1f);

        ghost.gameObject.SetActive(true);
        host.StartCoroutine(Animate(origin, direction.normalized, width));
    }

    private IEnumerator Animate(Vector3 origin, Vector2 direction, float width)
    {
        float elapsed = 0f;
        bool showingFlash = flashMaterial != null;
        float spin = direction.x >= 0f ? -spinDegrees : spinDegrees;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float travel = 1f - (1f - t) * (1f - t);
            float size = 1f - Mathf.SmoothStep(0f, 1f, t);

            ghost.position = origin +
                (Vector3)(direction * (width * travelInBodyWidths * travel));
            ghost.rotation = Quaternion.Euler(0f, 0f, spin * t);
            ghost.localScale = Vector3.one * size;

            if (showingFlash && elapsed >= flashDuration)
            {
                for (int i = 0; i < copies.Length; i++)
                    copies[i].sharedMaterial = sources[i].sharedMaterial;

                showingFlash = false;
            }

            yield return null;
            elapsed += Time.deltaTime;
        }

        ghost.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (ghost != null)
            Destroy(ghost.gameObject);
    }
}