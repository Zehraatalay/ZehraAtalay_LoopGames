using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SettingsPanelView : MonoBehaviour
{
    [SerializeField] private PlayerPreferences preferences;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle soundToggle;
    [SerializeField] private Toggle vibrationToggle;
    [SerializeField] private Toggle hardModeToggle;

    private void OnEnable()
    {
        if (preferences == null || musicToggle == null || soundToggle == null || vibrationToggle == null)
        {
            Debug.LogError("Assign preferences and all toggles on Settings Panel View.", this);
            return;
        }

        // Sync before listening so opening the panel never writes back old values.
        musicToggle.SetIsOnWithoutNotify(preferences.MusicEnabled);
        soundToggle.SetIsOnWithoutNotify(preferences.SoundEnabled);
        vibrationToggle.SetIsOnWithoutNotify(preferences.VibrationEnabled);
        if (hardModeToggle != null)
        {
            hardModeToggle.SetIsOnWithoutNotify(preferences.HardModeEnabled);
            hardModeToggle.onValueChanged.AddListener(OnHardModeChanged);
        }

        musicToggle.onValueChanged.AddListener(SetMusic);
        soundToggle.onValueChanged.AddListener(SetSound);
        vibrationToggle.onValueChanged.AddListener(SetVibration);
    }

    private void OnDisable()
    {
        if (musicToggle != null) musicToggle.onValueChanged.RemoveListener(SetMusic);
        if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(SetSound);
        if (vibrationToggle != null) vibrationToggle.onValueChanged.RemoveListener(SetVibration);
        if (hardModeToggle != null)
            hardModeToggle.onValueChanged.RemoveListener(OnHardModeChanged);
    }

    private void SetMusic(bool on) => preferences.MusicEnabled = on;
    private void SetSound(bool on) => preferences.SoundEnabled = on;
    private void SetVibration(bool on) => preferences.VibrationEnabled = on;
    private void OnHardModeChanged(bool isOn)
    {
        preferences.HardModeEnabled = isOn;
    }
}