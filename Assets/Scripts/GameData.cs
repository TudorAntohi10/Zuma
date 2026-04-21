using UnityEngine;

public static class GameData
{
    public static int HighestUnlockedLevel
    {
        get => PlayerPrefs.GetInt("HighestUnlockedLevel", 1);
        private set { PlayerPrefs.SetInt("HighestUnlockedLevel", value); PlayerPrefs.Save(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        set { PlayerPrefs.SetFloat("MusicVolume", value); PlayerPrefs.Save(); }
    }

    public static float SFXVolume
    {
        get => PlayerPrefs.GetFloat("SFXVolume", 1.0f);
        set { PlayerPrefs.SetFloat("SFXVolume", value); PlayerPrefs.Save(); }
    }

    public static void UnlockNextLevel(int justCompleted)
    {
        int next = justCompleted + 1;
        if (next > HighestUnlockedLevel)
            HighestUnlockedLevel = next;
    }

    public static string LevelSceneName(int index) => "Level" + index;
    public const string MainMenuScene = "MainMenu";
    public const int TotalLevels = 6;
}
