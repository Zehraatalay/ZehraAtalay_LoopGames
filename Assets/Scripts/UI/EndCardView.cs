using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EndCardView : MonoBehaviour
{
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private CanvasGroup card;
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private string winText = "YOU WIN!";
    [SerializeField] private string defeatText = "DEFEATED";
    [SerializeField, Min(0f)] private float showDelay = 1.2f;
    [SerializeField, Min(0.01f)] private float popDuration = 0.3f;

    private void Awake()
    {
        if (roundFinishedChannel == null || card == null || content == null || resultLabel == null)
        {
            Debug.LogError("Assign channel, card, content and result label on End Card View.", this);
            enabled = false;
            return;
        }

        SetVisible(false);
    }

    private void OnEnable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(OnRoundFinished);
    }

    private void OnDisable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(OnRoundFinished);
    }

    private void OnRoundFinished(bool playerWon)
    {
        resultLabel.text = playerWon ? winText : defeatText;
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        yield return new WaitForSecondsRealtime(showDelay);

        card.gameObject.SetActive(true);
        for (float t = 0f; t < popDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / popDuration;
            card.alpha = k;
            content.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(k));
            yield return null;
        }

        content.localScale = Vector3.one;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        card.gameObject.SetActive(visible);
        card.alpha = visible ? 1f : 0f;
        card.interactable = visible;
        card.blocksRaycasts = visible;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}