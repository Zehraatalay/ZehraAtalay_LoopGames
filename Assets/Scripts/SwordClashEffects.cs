using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle))]
public sealed class SwordClashEffects : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField, Min(1)] private int poolSize = 8;
    [SerializeField, Min(0.01f)] private float flashDuration = 0.14f;
    [SerializeField, Min(0.01f)] private float flashSize = 1.1f;
    [SerializeField, Min(0.01f), Tooltip("Length of the initial loft and slowdown, in seconds.")]
    private float swordFlightDuration = 0.52f;
    [SerializeField, Min(0.1f)] private float launchSpeed = 6.5f;
    [SerializeField, Min(0f)] private float arcHeight = 0.5f;
    [SerializeField, Min(0f)] private float spinSpeed = 680f;

    private sealed class Effect
    {
        public SpriteRenderer Flash;
        public SpriteRenderer First;
        public SpriteRenderer Second;
        public ArenaBattle.SwordClash Clash;
        public float Elapsed;
        public float FirstSpin;
        public Vector2 FirstDirection;
    }

    private ArenaBattle battle;
    private readonly Stack<Effect> available = new Stack<Effect>();
    private readonly List<Effect> active = new List<Effect>();
    private readonly Plane[] viewPlanes = new Plane[6];
    private Texture2D flashTexture;
    private Sprite flashSprite;

    private void Awake()
    {
        battle = GetComponent<ArenaBattle>();
        BuildFlash();
        for (int i = 0; i < poolSize; i++)
            available.Push(CreateEffect());
    }

    private void OnEnable()
    {
        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera == null)
        {
            Debug.LogError("Assign View Camera on Sword Clash Effects.", this);
            enabled = false;
            return;
        }

        battle.SwordClashed += PlayClash;
    }

    private void OnDisable()
    {
        if (battle != null)
            battle.SwordClashed -= PlayClash;

        for (int i = active.Count - 1; i >= 0; i--)
            StopEffect(i);
    }

    private void OnDestroy()
    {
        Destroy(flashSprite);
        Destroy(flashTexture);
    }

    private void PlayClash(ArenaBattle.SwordClash clash)
    {
        Effect effect = available.Count > 0 ? available.Pop() : CreateEffect();
        effect.Clash = clash;
        effect.Elapsed = 0f;
        effect.FirstDirection = clash.FirstDirection;
        Vector2 lever = (Vector2)clash.First.Position - clash.Point;
        float torque = lever.x * effect.FirstDirection.y - lever.y * effect.FirstDirection.x;
        effect.FirstSpin = torque < 0f ? -spinSpeed : spinSpeed;

        InitializeSword(effect.First, clash.First);
        InitializeSword(effect.Second, clash.Second);
        float z = (clash.First.Position.z + clash.Second.Position.z) * 0.5f;
        Transform flash = effect.Flash.transform;
        flash.SetPositionAndRotation(new Vector3(clash.Point.x, clash.Point.y, z),
            Quaternion.Euler(0f, 0f, Mathf.Atan2(effect.FirstDirection.y, effect.FirstDirection.x) * Mathf.Rad2Deg));
        flash.localScale = Vector3.one * (flashSize * 0.72f);
        effect.Flash.sortingLayerID = clash.First.SortingLayerId;
        effect.Flash.sortingOrder = Mathf.Max(clash.First.SortingOrder, clash.Second.SortingOrder) + 4;
        effect.Flash.color = Color.white;
        effect.Flash.enabled = true;

        active.Add(effect);
    }

    private void LateUpdate()
    {
        if (active.Count == 0)
            return;

        GeometryUtility.CalculateFrustumPlanes(viewCamera, viewPlanes);
        float deltaTime = Time.deltaTime;
        float speed = Mathf.Max(0.1f, launchSpeed);
        float arcDuration = Mathf.Max(0.01f, swordFlightDuration);

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Effect effect = active[i];
            effect.Elapsed += deltaTime;

            if (effect.Flash.enabled)
                UpdateFlash(effect);

            float arc = Mathf.Clamp01(effect.Elapsed / arcDuration);
            float afterArc = Mathf.Max(0f, effect.Elapsed - arcDuration);
            // Slow to 55% of launch speed, then keep moving off screen.
            float distance = speed * (arcDuration * (arc - 0.225f * arc * arc) + afterArc * 0.55f);
            float lift = 4f * arcHeight * arc * (1f - arc);

            UpdateFlyingSword(effect.First, effect.Clash.First, effect.FirstDirection, effect.FirstSpin,
                effect.Elapsed, distance, lift);
            UpdateFlyingSword(effect.Second, effect.Clash.Second, -effect.FirstDirection, -effect.FirstSpin,
                effect.Elapsed, distance, lift);

            if (!effect.Flash.enabled && !effect.First.enabled && !effect.Second.enabled)
                StopEffect(i);
        }
    }

    private void UpdateFlash(Effect effect)
    {
        float progress = Mathf.Clamp01(effect.Elapsed / flashDuration);
        if (progress >= 1f)
        {
            effect.Flash.enabled = false;
            return;
        }

        float alpha = 1f - progress;
        effect.Flash.color = new Color(1f, 1f, 1f, alpha * alpha);
        effect.Flash.transform.localScale = Vector3.one * (flashSize * Mathf.Lerp(0.72f, 1.12f, progress));
    }

    private void StopEffect(int index)
    {
        Effect effect = active[index];
        int last = active.Count - 1;
        active[index] = active[last];
        active.RemoveAt(last);

        effect.Flash.enabled = false;
        effect.First.enabled = false;
        effect.Second.enabled = false;
        effect.Clash = default;
        available.Push(effect);
    }

    private static void InitializeSword(SpriteRenderer visual, ArenaBattle.SwordPose sword)
    {
        visual.sprite = sword.Sprite;
        visual.sharedMaterial = sword.Material;
        visual.sortingLayerID = sword.SortingLayerId;
        visual.sortingOrder = sword.SortingOrder;
        visual.color = sword.Color;
        visual.transform.SetPositionAndRotation(sword.Position, sword.Rotation);
        visual.transform.localScale = sword.Scale;
        visual.enabled = true;
    }

    private void UpdateFlyingSword(SpriteRenderer visual, ArenaBattle.SwordPose sword, Vector2 direction,
        float spin, float elapsed, float distance, float lift)
    {
        if (!visual.enabled)
            return;

        Vector3 position = sword.Position + (Vector3)(direction * distance + Vector2.up * lift);
        Quaternion rotation = Quaternion.Euler(0f, 0f, spin * elapsed) * sword.Rotation;
        visual.transform.SetPositionAndRotation(position, rotation);

        if (!GeometryUtility.TestPlanesAABB(viewPlanes, visual.bounds))
            visual.enabled = false;
    }

    private Effect CreateEffect()
    {
        Effect effect = new Effect
        {
            Flash = CreateVisual("ClashFlash"),
            First = CreateVisual("ScatteredSword"),
            Second = CreateVisual("ScatteredSword")
        };
        effect.Flash.sprite = flashSprite;
        return effect;
    }

    private SpriteRenderer CreateVisual(string objectName)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(transform, false);
        SpriteRenderer visual = obj.AddComponent<SpriteRenderer>();
        visual.enabled = false;
        return visual;
    }

    private void BuildFlash()
    {
        const int size = 64;
        flashTexture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Sword Clash Flash",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                float radius = p.magnitude;
                float glow = Mathf.Clamp01(1f - radius / 0.78f);
                float core = Mathf.Clamp01(1f - radius / 0.19f);
                float angle = Mathf.Atan2(p.y, p.x);
                float spikes = Mathf.Pow(Mathf.Clamp01(Mathf.Cos(angle * 9f + 0.5f)), 10f);
                float spokeFade = Mathf.Clamp01(1f - radius / 0.94f);
                float alpha = Mathf.Clamp01(glow * glow * 0.55f + core + spikes * spokeFade * 0.75f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        flashTexture.SetPixels32(pixels);
        flashTexture.Apply(false, true);
        flashSprite = Sprite.Create(flashTexture, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
    }
}
