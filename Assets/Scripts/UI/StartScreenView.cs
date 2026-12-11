using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StartScreenView : MonoBehaviour
{
    [SerializeField] private SignalChannel roundStartRequested;
    [SerializeField] private CanvasGroup screen;
    [SerializeField] private RectTransform tapHint;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 3f;
    [SerializeField, Range(0f, 0.3f)] private float pulseAmount = 0.08f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;

    private bool started;

    private void Awake()
    {
        if (roundStartRequested == null || screen == null)
        {
            Debug.LogError("Assign Round Start Requested and Screen on Start Screen View.", this);
            enabled = false;
            return;
        }

        screen.gameObject.SetActive(true);
        screen.alpha = 1f;
        screen.interactable = true;
        screen.blocksRaycasts = true;
    }

    private void Update()
    {
        if (started || tapHint == null)
            return;

        float scale = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount;
        tapHint.localScale = new Vector3(scale, scale, 1f);
    }

    // Ekrandaki tam ekran butonun OnClick'ine bağlanır.
    public void StartGame()
    {
        if (started)
            return;

        started = true;
        roundStartRequested.Raise();
        StartCoroutine(FadeOut());
    }

    private IEnumerator FadeOut()
    {
        screen.interactable = false;
        screen.blocksRaycasts = false;

        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            screen.alpha = 1f - t / fadeDuration;
            yield return null;
        }

        screen.gameObject.SetActive(false);
    }
}