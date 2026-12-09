using UnityEngine;

[RequireComponent(typeof(PickupCollector))]
public class PickupIndicator : MonoBehaviour
{
    [SerializeField] private GameObject marker;

    private PickupCollector collector;

    private void Awake()
    {
        collector = GetComponent<PickupCollector>();
    }

    private void OnEnable()
    {
        collector.CountChanged += Refresh;
        Refresh(collector.CollectedCount);
    }

    private void OnDisable()
    {
        collector.CountChanged -= Refresh;
    }

    private void Refresh(int count)
    {
        bool showMarker = count > 0;
        if (marker.activeSelf != showMarker)
            marker.SetActive(showMarker);
    }
}