using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Toggle))]
public sealed class ToggleSwitchView : MonoBehaviour
{
    [SerializeField] private RectTransform track;
    [SerializeField] private Graphic onFill;
    [SerializeField] private RectTransform knob;
    [SerializeField] private TMP_Text knobLabel;
    [SerializeField] private string onText = "ON";
    [SerializeField] private string offText = "OFF";
    [SerializeField, Min(0.01f)] private float slideDuration = 0.1f;

    private Toggle toggle;
    private float position;

    private void Awake()
    {
        toggle = GetComponent<Toggle>();
        if (track == null || onFill == null || knob == null || knobLabel == null)
        {
            Debug.LogError("Assign Track, On Fill, Knob and Knob Label on Toggle Switch View.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        position = toggle.isOn ? 1f : 0f;
        Apply();
    }

    private void Update()
    {
        float target = toggle.isOn ? 1f : 0f;
        if (Mathf.Approximately(position, target))
            return;

        // Unscaled so the switch still animates while the game is paused.
        position = Mathf.MoveTowards(position, target, Time.unscaledDeltaTime / slideDuration);
        Apply();
    }

    private void Apply()
    {
        float travel = (track.rect.width - knob.rect.width) * 0.5f;
        knob.anchoredPosition = new Vector2(Mathf.Lerp(-travel, travel, position), 0f);
        onFill.canvasRenderer.SetAlpha(position);
        knobLabel.text = position > 0.5f ? onText : offText;
    }
}