using System.Collections.Generic;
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

    private readonly Dictionary<Transform, StrokeState> strokes = new Dictionary<Transform, StrokeState>(32);
    private readonly List<Vector3> vertices = new List<Vector3>(256);
    private readonly List<Vector2> uv = new List<Vector2>(256);
    private readonly List<Color32> colors = new List<Color32>(256);
    private readonly List<int> indices = new List<int>(384);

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

        strokes.Clear();
        ClearBatch();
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
            strokes.Clear();
            ClearBatch();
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

        if (vertices.Count == 0)
            return;

        // Keep samples from every frame, but submit to the mask at a fixed cadence.
        long maskSlot = (long)(Time.unscaledTimeAsDouble * Mathf.Max(1, maskUpdatesPerSecond));
        if (maskSlot == lastMaskSlot)
            return;

        using (SubmitMaskDraw.Auto())
            DrawStamps(unitsToUv * (Mathf.Max(brushDiameter, bodyBrushDiameter) * 0.5f));

        lastMaskSlot = maskSlot;
        ClearBatch();
    }

    private void ClearBatch()
    {
        vertices.Clear();
        uv.Clear();
        colors.Clear();
        indices.Clear();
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

    private void RecordStroke(Transform source, Vector2 position, Vector3 localPosition,
        Vector2 halfBrush, float diameter, int frame)
    {
        bool hadState = strokes.TryGetValue(source, out StrokeState state);
        if (hadState && state.LastSeenFrame == frame)
            return;

        bool continuous = hadState && state.LastSeenFrame == frame - 1 &&
            state.LocalSlot == localPosition;
        float distanceSquared = (position - state.LastStamp).sqrMagnitude;
        const float maxStrokeDistance = 2f;
        float interval = Mathf.Clamp(diameter * 0.4f, 0.005f, sampleDistance);

        if (!continuous || distanceSquared > maxStrokeDistance * maxStrokeDistance)
        {
            AddStamp(position, halfBrush);
            state.LastStamp = position;
        }
        else if (distanceSquared >= interval * interval)
        {
            // Overlap adjacent stamps as the tip moves, including at low frame rates.
            int steps = Mathf.CeilToInt(Mathf.Sqrt(distanceSquared) / interval);
            for (int i = 1; i <= steps; i++)
                AddStamp(Vector2.Lerp(state.LastStamp, position, (float)i / steps), halfBrush);

            state.LastStamp = position;
        }

        state.LocalSlot = localPosition;
        state.LastSeenFrame = frame;
        strokes[source] = state;
    }

    private void AddStamp(Vector2 position, Vector2 halfBrush)
    {
        // Keep the reusable mesh within its default 16-bit index range.
        const int maxVertexCount = 65532;
        if (vertices.Count >= maxVertexCount)
            return;

        Vector2 center = new Vector2(
            (position.x - area.xMin) / area.width,
            (position.y - area.yMin) / area.height);
        Vector2 min = center - halfBrush;
        Vector2 max = center + halfBrush;
        if (max.x <= 0f || max.y <= 0f || min.x >= 1f || min.y >= 1f)
            return;

        int start = vertices.Count;
        vertices.Add(new Vector3(min.x, max.y, 0f));
        vertices.Add(new Vector3(max.x, max.y, 0f));
        vertices.Add(new Vector3(max.x, min.y, 0f));
        vertices.Add(new Vector3(min.x, min.y, 0f));
        uv.Add(Vector2.up);
        uv.Add(Vector2.one);
        uv.Add(Vector2.right);
        uv.Add(Vector2.zero);
        for (int i = 0; i < 4; i++)
            colors.Add(new Color32(255, 255, 255, 255));
        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
        indices.Add(start + 2);
        indices.Add(start + 3);
        indices.Add(start);
    }

    private void DrawStamps(Vector2 halfBrush)
    {
        // All sword and body strokes share the plugin's mask and a single draw.
        brushMesh.Clear(false);
        brushMesh.SetVertices(vertices);
        brushMesh.SetUVs(0, uv);
        brushMesh.SetColors(colors);
        brushMesh.SetTriangles(indices, 0, false);
        // Stamps intersect the unit quad and can overhang by up to one stamp width.
        brushMesh.bounds = new Bounds(new Vector3(0.5f, 0.5f, 0f),
            new Vector3(1f + 4f * halfBrush.x, 1f + 4f * halfBrush.y, 1f));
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
