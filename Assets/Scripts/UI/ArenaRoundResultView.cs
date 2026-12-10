using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle))]
public sealed class ArenaRoundResultView : MonoBehaviour
{
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private RoundFinishedChannel roundFinishedChannel;
    private ArenaBattle battle;

    private void Awake()
    {
        battle = GetComponent<ArenaBattle>();
    }

    private void OnEnable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Subscribe(ShowResult);

        if (resultLabel == null)
            return;

        if (battle.PlayerWon.HasValue)
            ShowResult(battle.PlayerWon.Value);
        else
            resultLabel.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (roundFinishedChannel != null)
            roundFinishedChannel.Unsubscribe(ShowResult);
    }

    private void ShowResult(bool playerWon)
    {
        if (resultLabel == null)
            return;

        resultLabel.text = playerWon ? "WIN" : "DEFEAT";
        resultLabel.gameObject.SetActive(true);
    }
}