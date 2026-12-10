using ScratchCardAsset;
using UnityEngine;

[RequireComponent(typeof(ScratchCardManager))]
[DisallowMultipleComponent]
public sealed class ArenaScratchCoverFraming : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;

    private const float ArtworkAspect = 2f / 3f;
    private static readonly int SurfaceOffset = Shader.PropertyToID("_Offset");

    private ScratchCard card;

    private void Awake()
    {
        card = GetComponent<ScratchCardManager>().Card;

        if (arenaLayout == null || card == null)
        {
            Debug.LogError(
                "Assign the Arena Layout and Scratch Card before using cover framing.",
                this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        arenaLayout.LayoutChanged += OnLayoutChanged;
        card.OnInitialized += OnCardInitialized;
        ApplyFraming();
    }

    private void OnDisable()
    {
        if (arenaLayout != null)
            arenaLayout.LayoutChanged -= OnLayoutChanged;

        if (card != null)
            card.OnInitialized -= OnCardInitialized;
    }

    private void OnLayoutChanged(Rect _)
    {
        ApplyFraming();
    }

    private void OnCardInitialized(ScratchCard _)
    {
        ApplyFraming();
    }

    private void ApplyFraming()
    {
        if (!card.Initialized)
            return;

        Rect area = arenaLayout.ScratchArea;
        if (area.width <= 0f || area.height <= 0f)
            return;

        float surfaceAspect = area.width / area.height;
        float width = Mathf.Min(1f, surfaceAspect / ArtworkAspect);
        float height = Mathf.Min(1f, ArtworkAspect / surfaceAspect);

        card.SurfaceMaterial.SetVector(SurfaceOffset, new Vector4(
            (1f - width) * 0.5f,
            (1f - height) * 0.5f,
            width,
            height));
    }
}