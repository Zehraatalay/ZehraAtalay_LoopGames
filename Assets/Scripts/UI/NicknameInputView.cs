using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NicknameInputView : MonoBehaviour
{
    [SerializeField] private PlayerPreferences preferences;
    [SerializeField] private TMP_InputField input;
    [SerializeField, Min(1)] private int maxLength = 14;

    private void Awake()
    {
        if (preferences == null || input == null)
        {
            Debug.LogError("Assign Preferences and Input on Nickname Input View.", this);
            enabled = false;
            return;
        }

        input.characterLimit = maxLength;
        input.SetTextWithoutNotify(preferences.Nickname);
    }

    private void OnEnable()
    {
        if (input != null)
            input.onValueChanged.AddListener(Save);
    }

    private void OnDisable()
    {
        if (input != null)
            input.onValueChanged.RemoveListener(Save);
    }

    private void Save(string value)
    {
        preferences.Nickname = value.Trim();
    }
}