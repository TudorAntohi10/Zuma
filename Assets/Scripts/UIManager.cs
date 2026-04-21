using System.Collections;
using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI livesText;
    public TextMeshProUGUI messageText;
    public GameObject endPanel;
    public TextMeshProUGUI progressText;

    private void Start()
    {
        HideEndScreen();
        UpdateScore(0);
        UpdateLives(3);
    }

    public void UpdateScore(int s)
    {
        if (scoreText != null)
            scoreText.text = s.ToString();
    }

    public void UpdateLives(int l)
    {
        if (livesText != null)
            livesText.text = l.ToString();
    }

    public void ShowEndScreen(bool won)
    {
        if (endPanel != null)
            endPanel.SetActive(true);

        if (messageText != null)
            messageText.text = won ? "YOU WIN!" : "GAME OVER";
    }

    public void HideEndScreen()
    {
        if (endPanel != null)
            endPanel.SetActive(false);
    }

    public void UpdateProgress(int remaining, int total)
    {
        if (progressText != null)
            progressText.text = remaining.ToString();
    }

    public void ShowScorePopup(int points, Vector3 worldPos)
    {
        StartCoroutine(FloatingScore(points, worldPos));
    }

    private IEnumerator FloatingScore(int points, Vector3 worldPos)
    {
        GameObject go = new GameObject("ScorePopup");
        go.transform.position = worldPos + Vector3.up * 0.3f;

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = "+" + points;
        tm.fontSize = 24;
        tm.color = Color.yellow;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;

        float elapsed = 0f;
        float duration = 0.9f;
        Vector3 startPos = go.transform.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            go.transform.position = startPos + Vector3.up * t * 1.5f;
            Color c = tm.color;
            c.a = 1f - t;
            tm.color = c;
            yield return null;
        }

        Destroy(go);
    }
}
