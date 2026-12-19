using UnityEngine;

/// <summary>
/// Centralized audio: one looping ambient music source + one-shot SFX.
/// Persists across scenes (DontDestroyOnLoad).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sources (auto-created if empty)")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("SFX Clips")]
    public AudioClip pickupSfx;   // evidence found
    public AudioClip talkSfx;     // dialogue / hint
    public AudioClip doorSfx;     // accusation desk
    public AudioClip pageSfx;     // evidence panel open
    public AudioClip uiClickSfx;
    public AudioClip winSfx;
    public AudioClip loseSfx;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public void PlaySfx(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
            sfxSource.PlayOneShot(clip);
    }

    public void PlayUiClick()
    {
        PlaySfx(uiClickSfx);
    }
}
