using UnityEngine;

[DisallowMultipleComponent]
public sealed class PickupSwordSynchronizer : MonoBehaviour
{
    [SerializeField] private Transform[] swordVisuals = new Transform[0];
    [SerializeField] private float startingAngle = -20f;
    [SerializeField] private float degreesPerSecond = -55f;

    private float angle;

    private void OnEnable()
    {
        angle = Mathf.Repeat(startingAngle, 360f);
        ApplyRotation();
    }

    private void LateUpdate()
    {
        angle = Mathf.Repeat(angle + degreesPerSecond * Time.deltaTime, 360f);
        ApplyRotation();
    }

    private void ApplyRotation()
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        foreach (Transform swordVisual in swordVisuals)
        {
            if (swordVisual != null && swordVisual.gameObject.activeInHierarchy)
                swordVisual.localRotation = rotation;
        }
    }
}
