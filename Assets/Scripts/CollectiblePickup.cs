using UnityEngine;

public class CollectiblePickup : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!gameObject.activeInHierarchy)
            return;

        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out PickupCollector collector))
            return;

        gameObject.SetActive(false);
        collector.Collect();
        
    }
}