using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Settings/Player Preferences", fileName = "PlayerPreferences")]
public sealed class PlayerPreferences : ScriptableObject
{
    private const string SoundKey = "pref.sound";
    private const string MusicKey = "pref.music";
    private const string VibrationKey = "pref.vibration";
        private const string NicknameKey = "pref.nickname";

    public event Action Changed;

    public bool SoundEnabled
    {
        get => Load(SoundKey);
        set => Save(SoundKey, value);
    }

    public bool MusicEnabled
    {
        get => Load(MusicKey);
        set => Save(MusicKey, value);
    }

    public bool VibrationEnabled
    {
        get => Load(VibrationKey);
        set => Save(VibrationKey, value);
    }
        public string Nickname
    {
        get => PlayerPrefs.GetString(NicknameKey, string.Empty);
        set
        {
            if (Nickname == value)
                return;

            PlayerPrefs.SetString(NicknameKey, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    private static bool Load(string key) => PlayerPrefs.GetInt(key, 1) == 1;

    private void Save(string key, bool value)
    {
        if (Load(key) == value)
            return;

        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}