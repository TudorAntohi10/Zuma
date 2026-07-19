using UnityEngine;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;

    private void Start()
    {
        // Restore saved volumes
        if (musicSlider)
        {
            musicSlider.value = GameData.MusicVolume;
            musicSlider.onValueChanged.AddListener(v =>
            {
                GameData.MusicVolume = v;
                if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
            });
        }

        if (sfxSlider)
        {
            sfxSlider.value = GameData.SFXVolume;
            sfxSlider.onValueChanged.AddListener(v =>
            {
                GameData.SFXVolume = v;
                if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v);
            });
        }

        // Refresh all level buttons with current unlock state
        foreach (LevelButton lb in FindObjectsByType<LevelButton>(FindObjectsSortMode.None))
            lb.Refresh();
    }

    public void OnExitClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
