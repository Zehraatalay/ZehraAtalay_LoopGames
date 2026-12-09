using ScratchCardAsset;
using UnityEngine;

public class ScratchMotionTest : MonoBehaviour
{
    [SerializeField] private ScratchCardManager scratchCardManager;
    [SerializeField] private float travelDistance = 0.75f;
    [SerializeField] private float speed = 1.5f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.timeSinceLevelLoad * speed) * travelDistance;
        transform.position = startPosition + Vector3.right * offset;

        if (scratchCardManager == null || !scratchCardManager.Card.Initialized)
            return;

        Vector2 screenPosition =
            scratchCardManager.MainCamera.WorldToScreenPoint(transform.position);

        scratchCardManager.Card.Input.Scratch(screenPosition);
    }
}