using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class MusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float volume = 0.4f;
    [SerializeField] private PlayerPreferences preferences;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.clip = music;
        source.volume = volume;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        if (preferences != null)
            preferences.Changed += ApplyPreferences;
        ApplyPreferences();
    }

    private void OnDisable()
    {
        if (preferences != null)
            preferences.Changed -= ApplyPreferences;
    }

    private void Start()
    {
        if (music == null)
        {
            Debug.LogError("Assign Music on Music Player.", this);
            return;
        }

        source.Play();
    }

    // Muting instead of stopping keeps the track position when music is turned back on.
    private void ApplyPreferences()
    {
        source.mute = preferences != null && !preferences.MusicEnabled;
    }
}