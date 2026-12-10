using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaRoundResultView : MonoBehaviour
{
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private string winText = "WIN";
    [SerializeField] private string defeatText = "DEFEAT";

    private void Awake()
    {
        if (roundFinishedChannel == null || resultLabel == null)
        {
            Debug.LogError("Assign Round Finished Channel and Result Label on Arena Round Result View.", this);
            enabled = false;
            return;
        }

        resultLabel.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(ShowResult);
    }

    private void OnDisable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(ShowResult);
    }

    private void ShowResult(bool playerWon)
    {
        resultLabel.text = playerWon ? winText : defeatText;
        resultLabel.gameObject.SetActive(true);
    }
}