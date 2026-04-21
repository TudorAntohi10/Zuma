using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioSource musicSource;
    public AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetMusicVolume(GameData.MusicVolume);
        SetSFXVolume(GameData.SFXVolume);
    }

    public void SetMusicVolume(float v)
    {
        GameData.MusicVolume = v;
        if (musicSource != null) musicSource.volume = v;
    }

    public void SetSFXVolume(float v)
    {
        GameData.SFXVolume = v;
        if (sfxSource != null) sfxSource.volume = v;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }
}
