using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CharacterNameplate : MonoBehaviour
{
    [SerializeField] private Transform countryFlag;
    [SerializeField] private TextMeshPro playerName;
    [SerializeField, Min(0.01f)] private float flagWidth = 0.42f;
    [SerializeField, Min(0f)] private float gap = 0.12f;
    [SerializeField, Min(0.1f)] private float maxNameWidth = 3f;
    [SerializeField, Tooltip("Player only: shows the saved nickname.")]
    private PlayerPreferences nicknameSource;

    private string defaultName;

    private void OnEnable()
    {
        if (countryFlag == null || playerName == null ||
            countryFlag.parent != transform || playerName.transform.parent != transform)
        {
            Debug.LogError("Assign CountryFlag and PlayerName as direct children of this character.", this);
            enabled = false;
            return;
        }

        RectTransform textRect = playerName.rectTransform;
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maxNameWidth);

        playerName.alignment = TextAlignmentOptions.Left;
        playerName.textWrappingMode = TextWrappingModes.NoWrap;
        playerName.overflowMode = TextOverflowModes.Truncate;
        playerName.richText = false;
        playerName.margin = Vector4.zero;
        playerName.OnPreRenderText += AlignRenderedName;
        if (defaultName == null)
            defaultName = playerName.text;

        if (nicknameSource != null)
        {
            nicknameSource.Changed += ApplyNickname;
            ApplyNickname();
        }

        Align(Mathf.Min(playerName.preferredWidth, maxNameWidth));
    }

    private void OnDisable()
    {
        if (playerName != null)
            playerName.OnPreRenderText -= AlignRenderedName;
        if (nicknameSource != null)
            nicknameSource.Changed -= ApplyNickname;
    }

    private void AlignRenderedName(TMP_TextInfo info)
    {
        float nameWidth = info.lineCount > 0 ? info.lineInfo[0].maxAdvance : 0f;
        Align(Mathf.Clamp(nameWidth, 0f, maxNameWidth));
    }

    private void Align(float nameWidth)
    {
        RectTransform textRect = playerName.rectTransform;
        float scaledNameWidth = nameWidth * Mathf.Abs(textRect.localScale.x);
        float visibleGap = scaledNameWidth > 0f ? gap : 0f;
        float leftEdge = -(flagWidth + visibleGap + scaledNameWidth) * 0.5f;

        Vector3 flagPosition = countryFlag.localPosition;
        flagPosition.x = leftEdge + flagWidth * 0.5f;
        if (countryFlag.localPosition != flagPosition)
            countryFlag.localPosition = flagPosition;

        Vector3 textPosition = textRect.localPosition;
        textPosition.x = leftEdge + flagWidth + visibleGap;
        textPosition.y = flagPosition.y;
        if (textRect.localPosition != textPosition)
            textRect.localPosition = textPosition;
    }

    private void ApplyNickname()
    {
        string nickname = nicknameSource.Nickname;
        playerName.text = string.IsNullOrWhiteSpace(nickname) ? defaultName : nickname;
    }
}

