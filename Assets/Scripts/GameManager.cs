using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int score = 0;
    public int lives = 3;

    public enum GameState { Playing, Won, Lost }
    public GameState State { get; private set; } = GameState.Playing;

    public BallChain ballChain;
    public UIManager uiManager;
    public int levelIndex = 1; // set this in the Inspector for each level scene

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (uiManager != null)
        {
            uiManager.UpdateScore(score);
            uiManager.UpdateLives(lives);
        }
    }

    private void Update()
    {
        if (State == GameState.Playing)
        {
            if (ballChain != null && ballChain.IsEmpty)
            {
                CheckWin();
            }
        }
    }

    public void AddScore(int points)
    {
        score += points;
        if (uiManager != null)
        {
            uiManager.UpdateScore(score);
        }
    }

    public void OnBallReachedEnd()
    {
        lives--;
        if (uiManager != null)
        {
            uiManager.UpdateLives(lives);
        }

        if (lives <= 0)
        {
            SetState(GameState.Lost);
        }
    }

    public void CheckWin()
    {
        if (ballChain != null && ballChain.IsEmpty)
        {
            SetState(GameState.Won);
        }
    }

    private void SetState(GameState s)
    {
        State = s;
        if (s == GameState.Won)
            GameData.UnlockNextLevel(levelIndex);
        if (uiManager != null)
            uiManager.ShowEndScreen(s == GameState.Won);
    }
}
