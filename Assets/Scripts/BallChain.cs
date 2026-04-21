using System.Collections.Generic;
using UnityEngine;

public class BallChain : MonoBehaviour
{
    public PathManager pathManager;
    public float chainSpeed = 0.8f;
    public int totalBallsToSpawn = 35;
    public float ballDiameter = 1.0f;

    private List<Ball> chain = new List<Ball>();
    private int ballsSpawned = 0;
    private int ballsPopped = 0;

    // Movement state
    private enum MoveState { Advancing, Reversing, Paused }
    private MoveState moveState = MoveState.Advancing;
    private float stateTimer = 0f;
    private float reverseSpeed = 0f;

    // Gap tracking: index of the first ball of the "front" segment that waits for the back
    private int gapFrontIndex = -1;

    private static Sprite cachedCircleSprite = null;

    public bool IsEmpty => chain.Count == 0 && ballsSpawned >= totalBallsToSpawn;

    private static readonly BallColor[] allColors =
    {
        BallColor.Red, BallColor.Yellow, BallColor.Green, BallColor.Blue, BallColor.Purple
    };

    // Expose chain for Shooter aim line
    public IReadOnlyList<Ball> GetChain() => chain;

    private void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        float effectiveSpeed = GetEffectiveSpeed();

        switch (moveState)
        {
            case MoveState.Advancing:
                TrySpawnNewBall();
                AdvanceChain(effectiveSpeed * Time.deltaTime);
                CheckGapClosure();
                CheckFrontBallReachedEnd();
                break;

            case MoveState.Reversing:
                stateTimer -= Time.deltaTime;
                ReverseChain(reverseSpeed * Time.deltaTime);
                if (stateTimer <= 0f)
                {
                    moveState = MoveState.Paused;
                    stateTimer = 0.25f;
                }
                break;

            case MoveState.Paused:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    moveState = MoveState.Advancing;
                break;
        }

        UpdateBallPositions();

        if (IsEmpty)
            GameManager.Instance.CheckWin();
    }

    private float GetEffectiveSpeed()
    {
        // Chain speeds up as you clear balls — up to 2x at 100% cleared
        float progress = totalBallsToSpawn > 0 ? (float)ballsPopped / totalBallsToSpawn : 0f;
        return chainSpeed * (1f + progress * 1.0f);
    }

    private void TrySpawnNewBall()
    {
        if (ballsSpawned >= totalBallsToSpawn) return;
        bool gapAtBack = chain.Count == 0 || chain[0].distanceOnPath > ballDiameter;
        if (!gapAtBack) return;

        BallColor color = allColors[Random.Range(0, allColors.Length)];
        Ball newBall = SpawnBallObject(color, 0f);
        chain.Insert(0, newBall);
        ballsSpawned++;

        // Inserting at index 0 shifts all existing indices up — keep gapFrontIndex valid
        if (gapFrontIndex >= 0) gapFrontIndex++;

        if (GameManager.Instance?.uiManager != null)
            GameManager.Instance.uiManager.UpdateProgress(totalBallsToSpawn - ballsPopped, totalBallsToSpawn);
    }

    private void AdvanceChain(float amount)
    {
        // If there's a gap, only advance the back segment — front waits for back to catch up
        int limit = (gapFrontIndex > 0 && gapFrontIndex < chain.Count) ? gapFrontIndex : chain.Count;
        for (int i = 0; i < limit; i++)
            chain[i].distanceOnPath += amount;
    }

    private void ReverseChain(float amount)
    {
        for (int i = 0; i < chain.Count; i++)
            chain[i].distanceOnPath = Mathf.Max(0f, chain[i].distanceOnPath - amount);
    }

    private void CheckFrontBallReachedEnd()
    {
        if (chain.Count == 0) return;
        Ball front = chain[chain.Count - 1];
        if (pathManager.IsOffEnd(front.distanceOnPath))
        {
            chain.RemoveAt(chain.Count - 1);
            Destroy(front.gameObject);
            GameManager.Instance.OnBallReachedEnd();
        }
    }

    private void CheckGapClosure()
    {
        if (gapFrontIndex <= 0 || gapFrontIndex >= chain.Count)
        {
            gapFrontIndex = -1;
            return;
        }

        float spacing = chain[gapFrontIndex].distanceOnPath - chain[gapFrontIndex - 1].distanceOnPath;
        if (spacing <= ballDiameter)
        {
            // Snap back segment to touch the front segment exactly
            chain[gapFrontIndex - 1].distanceOnPath = chain[gapFrontIndex].distanceOnPath - ballDiameter;
            int junction = gapFrontIndex - 1;
            gapFrontIndex = -1;
            CheckMatches(junction);
        }
    }

    private void PullChainForward(float amount)
    {
        // Close gaps when chain has retracted — iterate from front to back
        for (int i = chain.Count - 2; i >= 0; i--)
        {
            float idealDist = chain[i + 1].distanceOnPath - ballDiameter;
            if (chain[i].distanceOnPath < idealDist)
            {
                chain[i].distanceOnPath += Mathf.Min(amount, idealDist - chain[i].distanceOnPath);
            }
        }
    }

    public void UpdateBallPositions()
    {
        if (pathManager == null) return;
        foreach (Ball b in chain)
            b.transform.position = pathManager.GetPosition(b.distanceOnPath);
    }

    public void InsertBall(Ball newBall, int insertIndex)
    {
        insertIndex = Mathf.Clamp(insertIndex, 0, chain.Count);

        if (chain.Count == 0)
        {
            newBall.distanceOnPath = 0f;
        }
        else if (insertIndex == 0)
        {
            newBall.distanceOnPath = Mathf.Max(0f, chain[0].distanceOnPath - ballDiameter);
        }
        else if (insertIndex >= chain.Count)
        {
            newBall.distanceOnPath = chain[chain.Count - 1].distanceOnPath + ballDiameter;
        }
        else
        {
            newBall.distanceOnPath = (chain[insertIndex - 1].distanceOnPath + chain[insertIndex].distanceOnPath) * 0.5f;
        }

        chain.Insert(insertIndex, newBall);

        // If a ball was inserted at or before the gap front, adjust the gap index
        if (gapFrontIndex >= 0 && insertIndex <= gapFrontIndex) gapFrontIndex++;

        // Push balls behind the insertion point back to make room
        for (int i = insertIndex - 1; i >= 0; i--)
        {
            float maxAllowed = chain[i + 1].distanceOnPath - ballDiameter;
            if (chain[i].distanceOnPath > maxAllowed)
                chain[i].distanceOnPath = maxAllowed;
            else
                break;
        }

        // Ensure no overlap forward from insertion
        for (int i = insertIndex + 1; i < chain.Count; i++)
        {
            float minAllowed = chain[i - 1].distanceOnPath + ballDiameter;
            if (chain[i].distanceOnPath < minAllowed)
                chain[i].distanceOnPath = minAllowed;
            else
                break;
        }

        CheckMatches(insertIndex);
        UpdateBallPositions();
    }

    private void CheckMatches(int centerIndex)
    {
        if (chain.Count == 0) return;
        centerIndex = Mathf.Clamp(centerIndex, 0, chain.Count - 1);

        BallColor matchColor = chain[centerIndex].ballColor;

        int left = centerIndex;
        while (left > 0 && chain[left - 1].ballColor == matchColor)
            left--;

        int right = centerIndex;
        while (right < chain.Count - 1 && chain[right + 1].ballColor == matchColor)
            right++;

        int matchCount = right - left + 1;
        if (matchCount < 3) return;

        // Calculate center position for score popup
        Vector3 popCenter = pathManager.GetPosition(chain[left + matchCount / 2].distanceOnPath);

        // Spawn pop effects for each removed ball
        for (int i = left; i <= right; i++)
        {
            Color ballColor = Ball.ColorMap[(int)chain[i].ballColor];
            Vector3 ballPos = chain[i].transform.position;
            PopEffect.Spawn(ballPos, ballColor);
        }

        // Remove from chain
        List<Ball> toRemove = chain.GetRange(left, matchCount);
        chain.RemoveRange(left, matchCount);
        foreach (Ball b in toRemove)
            Destroy(b.gameObject);

        ballsPopped += matchCount;

        // Record the gap: front segment (left..end) waits for back segment (0..left-1) to catch up
        gapFrontIndex = (left > 0 && left < chain.Count) ? left : -1;

        int points = matchCount * 100;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(points);
            GameManager.Instance.uiManager?.ShowScorePopup(points, popCenter);
            GameManager.Instance.uiManager?.UpdateProgress(totalBallsToSpawn - ballsPopped, totalBallsToSpawn);
        }

        // Trigger authentic Zuma reversal
        moveState = MoveState.Reversing;
        reverseSpeed = GetEffectiveSpeed() * 2f;
        stateTimer = 0.35f;

        // Check chain reaction at junction
        if (left < chain.Count)
            CheckMatches(left);
        else if (chain.Count > 0)
            CheckMatches(chain.Count - 1);
    }

    public int GetInsertionIndexForDistance(float dist)
    {
        for (int i = 0; i < chain.Count; i++)
            if (dist < chain[i].distanceOnPath) return i;
        return chain.Count;
    }

    public int FindNearestBallIndex(Vector2 worldPos)
    {
        int nearest = -1;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < chain.Count; i++)
        {
            float d = Vector2.Distance(chain[i].transform.position, worldPos);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = i;
            }
        }
        return nearest;
    }

    public float GetDistanceToIndex(int index, Vector2 worldPos)
    {
        if (index < 0 || index >= chain.Count) return float.MaxValue;
        return Vector2.Distance(chain[index].transform.position, worldPos);
    }

    public void InsertProjectile(ProjectileBall proj, int nearestIndex, Vector2 approachDir)
    {
        if (chain.Count == 0) return;
        nearestIndex = Mathf.Clamp(nearestIndex, 0, chain.Count - 1);

        float nearestDist = chain[nearestIndex].distanceOnPath;
        Vector2 pathDir = pathManager.GetDirection(nearestDist);
        float dot = Vector2.Dot(approachDir.normalized, pathDir);

        int insertIndex;
        float insertDist;

        if (dot > 0f)
        {
            insertIndex = nearestIndex + 1;
            insertDist = chain[nearestIndex].distanceOnPath + ballDiameter * 0.5f;
        }
        else
        {
            insertIndex = nearestIndex;
            insertDist = chain[nearestIndex].distanceOnPath - ballDiameter * 0.5f;
        }

        Ball newBall = SpawnBallObject(proj.ballColor, insertDist);
        InsertBall(newBall, insertIndex);
    }

    public Ball SpawnBallObject(BallColor color, float distance)
    {
        GameObject go = new GameObject("Ball_" + color);
        go.layer = LayerMask.NameToLayer("Ignore Raycast");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CreateCircleSprite();
        sr.sortingOrder = 1;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.5f;
        col.isTrigger = true;

        Ball ball = go.AddComponent<Ball>();
        ball.spriteRenderer = sr;
        ball.distanceOnPath = distance;
        ball.SetColor(color);

        go.transform.localScale = Vector3.one * ballDiameter;

        if (pathManager != null)
            go.transform.position = pathManager.GetPosition(distance);

        return ball;
    }

    public static Sprite CreateCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float center = size * 0.5f;
        float radius = 30f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center + 0.5f;
                float dy = y - center + 0.5f;
                // Soft edge for anti-aliasing
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - (dist - (radius - 1f)));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }
}
