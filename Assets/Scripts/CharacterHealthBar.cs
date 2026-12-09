using UnityEngine;

[DisallowMultipleComponent]
public sealed class CharacterHealthBar : MonoBehaviour
{
    [SerializeField] private CharacterHealth health;
    [SerializeField] private SpriteRenderer fill;

    [SerializeField] private Color healthyColor = new Color32(102, 218, 91, 255);
    [SerializeField] private Color warningColor = new Color32(255, 209, 74, 255);
    [SerializeField] private Color criticalColor = new Color32(242, 79, 83, 255);

    private Transform fillTransform;
    private Vector3 fullScale;
    private Vector3 fullPosition;
    private float fillWidth;

    private void Awake()
    {
        if (health == null || fill == null || fill.sprite == null)
        {
            Debug.LogError("Assign Character Health and the fill SpriteRenderer.", this);
            enabled = false;
            return;
        }

        fillTransform = fill.transform;
        fullScale = fillTransform.localScale;
        fullPosition = fillTransform.localPosition;
        fillWidth = fill.sprite.bounds.size.x * fullScale.x;
    }

    private void OnEnable()
    {
        health.HealthChanged += UpdateFill;
        UpdateFill(health.CurrentHealth, health.MaxHealth);
    }

    private void OnDisable()
    {
        if (health != null)
            health.HealthChanged -= UpdateFill;
    }

    private void UpdateFill(int currentHealth, int maxHealth)
    {
        float fraction = Mathf.Clamp01(currentHealth / (float)maxHealth);

        Vector3 scale = fullScale;
        scale.x *= fraction;
        fillTransform.localScale = scale;

        // Keep the left edge stationary as the center-pivot sprite shrinks.
        Vector3 position = fullPosition;
        position.x -= fillWidth * (1f - fraction) * 0.5f;
        fillTransform.localPosition = position;

        fill.enabled = fraction > 0f;
        if (fraction <= 0.35f)
            fill.color = criticalColor;
        else if (fraction <= 0.70f)
            fill.color = warningColor;
        else
            fill.color = healthyColor;
    }
}
