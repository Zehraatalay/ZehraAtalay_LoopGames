using UnityEngine;

public sealed class CollectiblePickup : MonoBehaviour
{
    [SerializeField] private Transform swordVisual;

    public Transform SwordVisual => swordVisual;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!gameObject.activeInHierarchy)
            return;

        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out OrbitingWeapons weapons))
            return;

        gameObject.SetActive(false);
        weapons.CollectSword();
    }
}