using UnityEngine;

[DisallowMultipleComponent]
public sealed class PauseMenuView : MonoBehaviour
{
    [SerializeField] private SignalChannel roundStartRequested;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject menu;

    private bool paused;

    private void Awake()
    {
        if (pauseButton == null || menu == null)
        {
            Debug.LogError("Assign Pause Button and Menu on Pause Menu View.", this);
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
    }

    private void OnDisable()
    {
        if (roundStartRequested != null)
            roundStartRequested.Unsubscribe(OnRoundStarted);
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(OnRoundFinished);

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
        menu.SetActive(true);
    }

    // Close (X) button OnClick.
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
}