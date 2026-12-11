using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PauseMenuView : MonoBehaviour
{
    [SerializeField] private PlayerPreferences preferences;
    [SerializeField] private SignalChannel roundStartRequested;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject menu;
    [SerializeField] private Toggle soundToggle;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Toggle vibrationToggle;

    private bool paused;

    private void Awake()
    {
        if (preferences == null || pauseButton == null || menu == null ||
            soundToggle == null || musicToggle == null || vibrationToggle == null)
        {
            Debug.LogError("Assign preferences, pause button, menu and all toggles on Pause Menu View.", this);
            enabled = false;
            return;
        }

        // With a start screen the button appears only once the round begins.
        pauseButton.SetActive(roundStartRequested == null);
        menu.SetActive(false);
    }

    private void OnEnable()
    {
        if (roundStartRequested != null)
            roundStartRequested.Subscribe(OnRoundStarted);
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(OnRoundFinished);

        soundToggle.onValueChanged.AddListener(SetSound);
        musicToggle.onValueChanged.AddListener(SetMusic);
        vibrationToggle.onValueChanged.AddListener(SetVibration);
    }

    private void OnDisable()
    {
        if (roundStartRequested != null)
            roundStartRequested.Unsubscribe(OnRoundStarted);
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(OnRoundFinished);

        soundToggle.onValueChanged.RemoveListener(SetSound);
        musicToggle.onValueChanged.RemoveListener(SetMusic);
        vibrationToggle.onValueChanged.RemoveListener(SetVibration);

        // Time scale survives scene reloads, so never leave the game frozen.
        Resume();
    }

    // Pause button OnClick.
    public void Pause()
    {
        if (paused)
            return;

        paused = true;
        Time.timeScale = 0f;

        soundToggle.SetIsOnWithoutNotify(preferences.SoundEnabled);
        musicToggle.SetIsOnWithoutNotify(preferences.MusicEnabled);
        vibrationToggle.SetIsOnWithoutNotify(preferences.VibrationEnabled);
        menu.SetActive(true);
    }

    // Resume button OnClick.
    public void Resume()
    {
        if (!paused)
            return;

        paused = false;
        Time.timeScale = 1f;
        menu.SetActive(false);
    }

    private void OnRoundStarted() => pauseButton.SetActive(true);

    private void OnRoundFinished(bool playerWon)
    {
        Resume();
        pauseButton.SetActive(false);
    }

    private void SetSound(bool on) => preferences.SoundEnabled = on;
    private void SetMusic(bool on) => preferences.MusicEnabled = on;
    private void SetVibration(bool on) => preferences.VibrationEnabled = on;
}