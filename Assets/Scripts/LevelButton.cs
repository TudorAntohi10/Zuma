using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class LevelButton : MonoBehaviour
{
    public int levelIndex;

    private Button button;
    private Image bg;
    private TextMeshProUGUI label;

    private static readonly Color ColorUnlocked = new Color(0.85f, 0.65f, 0.1f, 1f);
    private static readonly Color ColorLocked    = new Color(0.25f, 0.22f, 0.18f, 0.85f);

    private void Start() => Refresh();

    public void Refresh()
    {
        if (button == null) button = GetComponent<Button>();
        if (bg     == null) bg     = GetComponent<Image>();
        if (label  == null) label  = GetComponentInChildren<TextMeshProUGUI>();

        bool unlocked = levelIndex <= GameData.HighestUnlockedLevel;

        if (button) button.interactable = unlocked;
        if (bg)     bg.color = unlocked ? ColorUnlocked : ColorLocked;

        if (label)
        {
            label.text  = unlocked ? "LEVEL\n" + levelIndex : "LEVEL\n" + levelIndex;
            label.color = unlocked ? new Color(0.12f, 0.07f, 0.01f, 1f) : new Color(0.5f, 0.5f, 0.5f, 1f);
        }
    }

    public void OnClick()
    {
        SceneManager.LoadScene(GameData.LevelSceneName(levelIndex));
    }
}
