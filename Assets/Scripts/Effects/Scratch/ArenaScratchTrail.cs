using ScratchCardAsset;
using ScratchCardAsset.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;

[RequireComponent(typeof(ScratchCardManager))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public sealed class ArenaScratchTrail : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;
    [SerializeField] private Rigidbody2D playerBody;
    [SerializeField] private OrbitingWeapons[] swordOwners = new OrbitingWeapons[0];
    [SerializeField, Min(0.1f)] private float brushDiameter = 0.45f;
    [SerializeField, Min(0f)] private float bodyBrushDiameter = 1.35f;
    [SerializeField] private Vector2 swordTip = new Vector2(0.98f, 0.96f);
    [SerializeField, Min(0.01f)] private float sampleDistance = 0.10f;
    [SerializeField, Range(15, 120)] private int maskUpdatesPerSecond = 30;

    private static readonly ProfilerMarker CollectTrailSamples = new ProfilerMarker("ArenaScratch.CollectTrails");
    private static readonly ProfilerMarker SubmitMaskDraw = new ProfilerMarker("ArenaScratch.DrawMask");

    private ScratchCardManager manager;
    private ScratchCard card;
    private SpriteRenderer surface;
    private Texture sourceBrush;
    private Texture2D cleanBrush;
    private Rect area;
    private long lastMaskSlot = -1;
    private Mesh brushMesh;
    private CommandBuffer brushCommands;

    private struct StrokeState
    {
        public Vector2 LastStamp;
        public Vector3 LocalSlot;
        public int LastSeenFrame;
    }
    
    private readonly ScratchStrokeSampler strokeSampler = new ScratchStrokeSampler();
    private readonly ScratchStampBatch stampBatch = new ScratchStampBatch();

    private void Awake()
    {
        manager = GetComponent<ScratchCardManager>();
        card = manager.Card;
        surface = manager.SpriteRendererCard;
        sourceBrush = manager.BrushTexture;
        if (arenaLayout == null || card == null ||
            surface == null || manager.ScratchSurfaceSprite == null ||
            manager.RenderType != ScratchCardRenderType.SpriteRenderer)
        {
            Debug.LogError("ArenaScratchTrail needs Arena Layout and a configured SpriteRenderer Scratch Card.", this);
            enabled = false;
            return;
        }

        if (swordOwners.Length == 0 && playerBody != null &&
            playerBody.TryGetComponent(out OrbitingWeapons playerWeapons))
        {
            swordOwners = new[] { playerWeapons };
        }

        cleanBrush = CreateCleanBrush();
        manager.BrushTexture = cleanBrush;

        brushMesh = new Mesh { name = "Arena scratch stamps" };
        brushMesh.MarkDynamic();
        brushCommands = new CommandBuffer { name = "Arena scratch" };

        manager.InputEnabled = false;
        manager.CheckCanvasRaycasts = false;
        if (manager.Progress != null)
        {
            manager.Progress.enabled = false;
            manager.Progress = null;
        }
    }

    private void OnEnable()
    {
        arenaLayout.LayoutChanged += ApplyLayout;
        ApplyLayout(arenaLayout.PlayableArea);
    }

    private void OnDisable()
    {
        if (arenaLayout != null)
            arenaLayout.LayoutChanged -= ApplyLayout;

        strokeSampler.Clear();
        stampBatch.Clear();
        lastMaskSlot = -1;
    }

    private void OnDestroy()
    {
        if (cleanBrush != null)
        {
            if (manager != null && manager.BrushTexture == cleanBrush)
                manager.BrushTexture = sourceBrush;

            Destroy(cleanBrush);
        }

        brushCommands?.Release();
        if (brushMesh != null)
            Destroy(brushMesh);
    }

    private void ApplyLayout(Rect playableArea)
    {
        playableArea = arenaLayout.ScratchArea;
        if (area != playableArea)
        {
            strokeSampler.Clear();
            stampBatch.Clear();
            lastMaskSlot = -1;
        }

        area = playableArea;
        if (area.width <= 0f || area.height <= 0f)
            return;

        Sprite sprite = manager.ScratchSurfaceSprite;
        Transform surfaceTransform = surface.transform;
        Vector3 worldPosition = surfaceTransform.position;
        surfaceTransform.position = new Vector3(area.center.x, area.center.y, worldPosition.z);
        surfaceTransform.localScale = new Vector3(
            area.width / sprite.bounds.size.x,
            area.height / sprite.bounds.size.y,
            1f);
    }

    private static Texture2D CreateCleanBrush()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Arena circular scratch brush",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                float opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 0.99f, point.magnitude));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(opacity * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void LateUpdate()
    {
        if (!card.Initialized || area.width <= 0f || area.height <= 0f || card.BrushMaterial == null)
            return;

        Vector2 unitsToUv = new Vector2(1f / area.width, 1f / area.height);
        Vector2 swordHalfBrush = unitsToUv * (brushDiameter * 0.5f);
        Vector2 bodyHalfBrush = unitsToUv * (bodyBrushDiameter * 0.5f);
        int frame = Time.frameCount;

        using (CollectTrailSamples.Auto())
        {
            foreach (OrbitingWeapons owner in swordOwners)
            {
                if (owner == null || !owner.isActiveAndEnabled)
                    continue;

                Transform actor = owner.transform;
                if (bodyBrushDiameter > 0f)
                    RecordStroke(actor, actor.position, Vector3.zero, bodyHalfBrush, bodyBrushDiameter, frame);

                for (int i = 0; i < owner.WeaponCount; i++)
                    AddTip(owner.GetWeapon(i), swordHalfBrush, frame);
            }
        }

        if (stampBatch.IsEmpty)
            return;

        // Keep samples from every frame, but submit to the mask at a fixed cadence.
        long maskSlot = (long)(Time.unscaledTimeAsDouble * Mathf.Max(1, maskUpdatesPerSecond));
        if (maskSlot == lastMaskSlot)
            return;

        using (SubmitMaskDraw.Auto())
            DrawStamps(unitsToUv * (Mathf.Max(brushDiameter, bodyBrushDiameter) * 0.5f));

        lastMaskSlot = maskSlot;
        stampBatch.Clear();
    }

    private void AddTip(SpriteRenderer sword, Vector2 halfBrush, int frame)
    {
        Transform pose = sword.transform;
        Vector3 localPosition = pose.localPosition;
        Bounds spriteBounds = sword.sprite.bounds;
        float tipX = sword.flipX ? 1f - swordTip.x : swordTip.x;
        float tipY = sword.flipY ? 1f - swordTip.y : swordTip.y;
        Vector2 position = pose.TransformPoint(
            Mathf.Lerp(spriteBounds.min.x, spriteBounds.max.x, tipX),
            Mathf.Lerp(spriteBounds.min.y, spriteBounds.max.y, tipY), 0f);

        RecordStroke(pose, position, localPosition, halfBrush, brushDiameter, frame);
    }

    private void RecordStroke(
        Transform source,
        Vector2 position,
        Vector3 localPosition,
        Vector2 halfBrush,
        float diameter,
        int frame)
    {
        strokeSampler.Record(
            source, position, localPosition, halfBrush,
            diameter, sampleDistance, frame, area, stampBatch);
    }

    private void DrawStamps(Vector2 halfBrush)
    {
        stampBatch.WriteTo(brushMesh, halfBrush);
        brushCommands.Clear();
        brushCommands.SetRenderTarget(card.RenderTarget);
        brushCommands.DrawMesh(brushMesh, Matrix4x4.identity, card.BrushMaterial);
        RenderTexture previousTarget = RenderTexture.active;
        GL.PushMatrix();
        try
        {
            GL.LoadOrtho();
            Graphics.ExecuteCommandBuffer(brushCommands);
        }
        finally
        {
            GL.PopMatrix();
            RenderTexture.active = previousTarget;
        }
    }
}
