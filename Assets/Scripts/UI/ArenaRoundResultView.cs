using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ArenaBattle))]
public sealed class ArenaRoundResultView : MonoBehaviour
{
    [SerializeField] private TMP_Text resultLabel;

    private ArenaBattle battle;

    private void Awake()
    {
        battle = GetComponent<ArenaBattle>();
    }

    private void OnEnable()
    {
        battle.RoundFinished += ShowResult;

        if (resultLabel == null)
            return;

        if (battle.PlayerWon.HasValue)
            ShowResult(battle.PlayerWon.Value);
        else
            resultLabel.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        battle.RoundFinished -= ShowResult;
    }

    private void ShowResult(bool playerWon)
    {
        if (resultLabel == null)
            return;

        resultLabel.text = playerWon ? "WIN" : "DEFEAT";
        resultLabel.gameObject.SetActive(true);
    }
}