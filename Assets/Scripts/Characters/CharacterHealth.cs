using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CharacterHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 3;

    private int damageTaken;

    public int MaxHealth => Mathf.Max(1, maxHealth);
    public int CurrentHealth => Mathf.Max(0, MaxHealth - damageTaken);

    public event Action<int, int> HealthChanged;

    public void TakeDamage(int amount)
    {
        int appliedDamage = Mathf.Clamp(amount, 0, CurrentHealth);
        if (appliedDamage == 0)
            return;

        damageTaken += appliedDamage;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void RestoreFullHealth()
    {
        if (damageTaken == 0)
            return;

        damageTaken = 0;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

#if UNITY_EDITOR
    [ContextMenu("Test/Take 1 Damage")]
    private void TestDamage()
    {
        if (Application.isPlaying)
            TakeDamage(1);
    }

    [ContextMenu("Test/Restore Full Health")]
    private void TestRestore()
    {
        if (Application.isPlaying)
            RestoreFullHealth();
    }
#endif
}
