using ScratchCardAsset;
using UnityEngine;

[RequireComponent(typeof(ScratchCardManager))]
[DisallowMultipleComponent]
public sealed class ArenaScratchCoverFraming : MonoBehaviour
{
    [SerializeField] private ArenaLayout arenaLayout;

    // The whole artwork is framed for a 3:4 portrait arena.
    private const float FullArtworkAspect = 3f / 4f;
    private static readonly int SurfaceOffset = Shader.PropertyToID("_Offset");
    private ScratchCard card;

    private void Awake()
    {
        card = GetComponent<ScratchCardManager>().Card;
        if (arenaLayout != null && card != null)
            return;

        Debug.LogError("Assign the Arena Layout and Scratch Card before using cover framing.", this);
        enabled = false;
    }

    private void OnEnable()
    {
        arenaLayout.LayoutChanged += ApplyFraming;
        card.OnInitialized += OnCardInitialized;
        ApplyFraming(arenaLayout.PlayableArea);
    }

    private void OnDisable()
    {
        if (arenaLayout != null)
            arenaLayout.LayoutChanged -= ApplyFraming;
        if (card != null)
            card.OnInitialized -= OnCardInitialized;
    }

    private void OnCardInitialized(ScratchCard initializedCard)
    {
        ApplyFraming(arenaLayout.PlayableArea);
    }

    private void ApplyFraming(Rect area)
    {
        area = arenaLayout.ScratchArea;
        if (!card.Initialized || area.width <= 0f || area.height <= 0f)
            return;

        const float artworkAspect = 2f / 3f;
        float surfaceAspect = area.width / area.height;
        float width = Mathf.Min(1f, surfaceAspect / artworkAspect);
        float height = Mathf.Min(1f, artworkAspect / surfaceAspect);

        card.SurfaceMaterial.SetVector(SurfaceOffset, new Vector4(
            (1f - width) * 0.5f, (1f - height) * 0.5f, width, height));
    }
}
