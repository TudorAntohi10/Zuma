using System.Collections.Generic;
using UnityEngine;

public class BallChain : MonoBehaviour
{
    public PathManager pathManager;
    public float chainSpeed = 0.8f;
    public int totalBallsToSpawn = 35;
    public float ballDiameter = 1.0f;
    public bool insertPushesForward = false;

    // Fixed ball order. If non-empty, overrides random spawning and sets totalBallsToSpawn.
    public BallColor[] ballSequence = new BallColor[0];

    // How many balls to pre-place on the path at the start of the level
    public int prePlacedBalls = 0;
    // Distance along the path where the back of the pre-placed chain starts
    public float prePlacedStartDistance = 5f;

    // Every Nth normally-spawned ball becomes a reverse ball (0 = disabled)
    public int reverseEveryNBalls = 10;

    private List<Ball> chain = new List<Ball>();
    private int ballsSpawned = 0;
    private int ballsPopped = 0;

    // Movement state
    private enum MoveState { Advancing, Reversing, Paused }
    private MoveState moveState = MoveState.Advancing;
    private float stateTimer = 0f;
    private float reverseSpeed = 0f;

    // Special ability state
    private float slowTimer = 0f;

    // Gap tracking: sorted list of "front segment start" indices, one per active gap
    private List<int> gapFrontIndices = new List<int>();

    // Intro rush animation
    public bool IsIntro { get; private set; }
    private float introTraveled = 0f;
    private const float IntroTravelDistance = 8f;
    private const float IntroSpeed          = 4f;

    private int reverseBallCounter = 0;

    private static Sprite cachedCircleSprite   = null;
    private static Sprite cachedTriangleSprite = null;

    public bool IsEmpty => chain.Count == 0 && ballsSpawned >= totalBallsToSpawn;

    private static readonly BallColor[] allColors =
    {
        BallColor.Red, BallColor.Yellow, BallColor.Green, BallColor.Blue, BallColor.Purple
    };

    // Expose chain for Shooter aim line
    public IReadOnlyList<Ball> GetChain() => chain;

    private void Awake()
    {
        if (ballSequence != null && ballSequence.Length > 0)
            totalBallsToSpawn = ballSequence.Length;
    }

    private void Start()
    {
        if (prePlacedBalls <= 0 || pathManager == null) return;

        int count = Mathf.Min(prePlacedBalls, totalBallsToSpawn);
        for (int i = 0; i < count; i++)
        {
            BallColor color = (ballSequence != null && ballSequence.Length > i)
                ? ballSequence[i]
                : allColors[Random.Range(0, allColors.Length)];

            float dist = prePlacedStartDistance + i * ballDiameter;
            Ball ball = SpawnBallObject(color, dist);
            chain.Add(ball);
            ballsSpawned++;
        }

        UpdateBallPositions();

        if (prePlacedBalls > 0)
            IsIntro = true;
    }

    private void FillChainFromStart()
    {
        while (ballsSpawned < totalBallsToSpawn)
        {
            float nextDist = (chain.Count > 0 ? chain[0].distanceOnPath : 0f) - ballDiameter;
            if (nextDist < 0f) break;
            BallColor color = (ballSequence != null && ballSequence.Length > ballsSpawned)
                ? ballSequence[ballsSpawned]
                : allColors[Random.Range(0, allColors.Length)];
            Ball ball = SpawnBallObject(color, nextDist);
            chain.Insert(0, ball);
            ballsSpawned++;
        }
        UpdateBallPositions();
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        if (IsIntro)
        {
            float step = IntroSpeed * Time.deltaTime;
            introTraveled += step;
            if (introTraveled >= IntroTravelDistance)
            {
                step -= (introTraveled - IntroTravelDistance);
                IsIntro = false;
            }
            for (int i = 0; i < chain.Count; i++)
                chain[i].distanceOnPath += step;
            FillChainFromStart();
            UpdateBallPositions();
            return;
        }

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
        if (slowTimer > 0f) slowTimer -= Time.deltaTime;
        float progress = totalBallsToSpawn > 0 ? (float)ballsPopped / totalBallsToSpawn : 0f;
        float speed = chainSpeed * (1f + progress * 1.0f);
        return slowTimer > 0f ? speed * 0.4f : speed;
    }

    public void ApplySlow(float duration)
    {
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void ExplodeBomb(int centerIndex)
    {
        if (chain.Count == 0) return;
        centerIndex = Mathf.Clamp(centerIndex, 0, chain.Count - 1);

        int from = Mathf.Max(0, centerIndex - 2);
        int to   = Mathf.Min(chain.Count - 1, centerIndex + 2);
        int count = to - from + 1;

        Vector3 popCenter = chain[centerIndex].transform.position;
        for (int i = from; i <= to; i++)
        {
            PopEffect.Spawn(chain[i].transform.position, Ball.ColorMap[(int)chain[i].ballColor]);
        }

        int points = count * 100;
        List<Ball> toRemove = chain.GetRange(from, count);
        chain.RemoveRange(from, count);
        foreach (Ball b in toRemove) Destroy(b.gameObject);

        ballsPopped += count;
        AdjustGapsAfterRemoval(from, count);
        if (from > 0 && from < chain.Count)
            AddGap(from);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(points);
            GameManager.Instance.uiManager?.ShowScorePopup(points, popCenter);
            GameManager.Instance.uiManager?.UpdateProgress(totalBallsToSpawn - ballsPopped, totalBallsToSpawn);
        }

        moveState = MoveState.Reversing;
        reverseSpeed = GetEffectiveSpeed() * 2f;
        stateTimer = 0.35f;

        if (from < chain.Count) CheckMatches(from);
        else if (chain.Count > 0) CheckMatches(chain.Count - 1);
    }

    private void TrySpawnNewBall()
    {
        if (ballsSpawned >= totalBallsToSpawn) return;
        bool gapAtBack = chain.Count == 0 || chain[0].distanceOnPath > ballDiameter;
        if (!gapAtBack) return;

        BallColor color = (ballSequence != null && ballSequence.Length > 0)
            ? ballSequence[ballsSpawned]
            : allColors[Random.Range(0, allColors.Length)];
        Ball newBall = SpawnBallObject(color, 0f);
        chain.Insert(0, newBall);
        ballsSpawned++;

        reverseBallCounter++;
        if (reverseEveryNBalls > 0 && reverseBallCounter % reverseEveryNBalls == 0)
            newBall.MakeReverse();

        // Inserting at index 0 shifts all existing indices up — keep gap indices valid
        for (int i = 0; i < gapFrontIndices.Count; i++) gapFrontIndices[i]++;

        // If the new ball spawned far from the rest of the chain (e.g. after intro rush), track the gap
        if (chain.Count > 1 && chain[1].distanceOnPath - chain[0].distanceOnPath > ballDiameter)
            AddGap(1);

        if (GameManager.Instance?.uiManager != null)
            GameManager.Instance.uiManager.UpdateProgress(totalBallsToSpawn - ballsPopped, totalBallsToSpawn);
    }

    private void AdvanceChain(float amount)
    {
        // Only advance up to the nearest gap — front segments wait for back to catch up
        int first = gapFrontIndices.Count > 0 ? gapFrontIndices[0] : chain.Count;
        int limit = (first > 0 && first < chain.Count) ? first : chain.Count;
        for (int i = 0; i < limit; i++)
            chain[i].distanceOnPath += amount;
    }

    private void ReverseChain(float amount)
    {
        // Move back-most ball first, then enforce spacing so balls never pile up at 0
        chain[0].distanceOnPath = Mathf.Max(0f, chain[0].distanceOnPath - amount);
        for (int i = 1; i < chain.Count; i++)
        {
            float desired = chain[i].distanceOnPath - amount;
            float minDist = chain[i - 1].distanceOnPath + ballDiameter;
            chain[i].distanceOnPath = Mathf.Max(minDist, desired);
        }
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

    private void AddGap(int frontIndex)
    {
        if (!gapFrontIndices.Contains(frontIndex))
        {
            gapFrontIndices.Add(frontIndex);
            gapFrontIndices.Sort();
        }
    }

    private void AdjustGapsAfterRemoval(int removeFrom, int removeCount)
    {
        // Drop any gap indices that fell inside the removed range
        gapFrontIndices.RemoveAll(g => g >= removeFrom && g < removeFrom + removeCount);
        // Shift down indices that were above the removed range
        for (int i = 0; i < gapFrontIndices.Count; i++)
            if (gapFrontIndices[i] >= removeFrom + removeCount)
                gapFrontIndices[i] -= removeCount;
    }

    private void CheckGapClosure()
    {
        // Prune any stale indices
        gapFrontIndices.RemoveAll(g => g <= 0 || g >= chain.Count);
        if (gapFrontIndices.Count == 0) return;

        int frontIdx = gapFrontIndices[0];
        float spacing = chain[frontIdx].distanceOnPath - chain[frontIdx - 1].distanceOnPath;
        if (spacing <= ballDiameter)
        {
            // Snap back segment to touch the front segment exactly
            chain[frontIdx - 1].distanceOnPath = chain[frontIdx].distanceOnPath - ballDiameter;
            gapFrontIndices.RemoveAt(0);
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
        else if (insertPushesForward)
        {
            // Place new ball snug against the ball behind it — balls in front make room
            if (insertIndex == 0)
                newBall.distanceOnPath = Mathf.Max(0f, chain[0].distanceOnPath - ballDiameter);
            else if (insertIndex >= chain.Count)
                newBall.distanceOnPath = chain[chain.Count - 1].distanceOnPath + ballDiameter;
            else
                newBall.distanceOnPath = chain[insertIndex - 1].distanceOnPath + ballDiameter;
        }
        else
        {
            // Original behaviour — balls behind make room
            if (insertIndex == 0)
                newBall.distanceOnPath = Mathf.Max(0f, chain[0].distanceOnPath - ballDiameter);
            else if (insertIndex >= chain.Count)
                newBall.distanceOnPath = chain[chain.Count - 1].distanceOnPath + ballDiameter;
            else
                newBall.distanceOnPath = (chain[insertIndex - 1].distanceOnPath + chain[insertIndex].distanceOnPath) * 0.5f;
        }

        chain.Insert(insertIndex, newBall);

        for (int i = 0; i < gapFrontIndices.Count; i++)
            if (insertIndex <= gapFrontIndices[i]) gapFrontIndices[i]++;

        if (insertPushesForward)
        {
            // Push balls in front forward to make room
            for (int i = insertIndex + 1; i < chain.Count; i++)
            {
                float minAllowed = chain[i - 1].distanceOnPath + ballDiameter;
                if (chain[i].distanceOnPath < minAllowed)
                    chain[i].distanceOnPath = minAllowed;
                else
                    break;
            }
        }
        else
        {
            // Push balls behind back to make room
            for (int i = insertIndex - 1; i >= 0; i--)
            {
                float maxAllowed = chain[i + 1].distanceOnPath - ballDiameter;
                if (chain[i].distanceOnPath > maxAllowed)
                    chain[i].distanceOnPath = maxAllowed;
                else
                    break;
            }

            // Ensure no forward overlap
            for (int i = insertIndex + 1; i < chain.Count; i++)
            {
                float minAllowed = chain[i - 1].distanceOnPath + ballDiameter;
                if (chain[i].distanceOnPath < minAllowed)
                    chain[i].distanceOnPath = minAllowed;
                else
                    break;
            }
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

        // Check for reverse ball before removal
        bool hasReverseBall = false;
        for (int i = left; i <= right; i++)
            if (chain[i].isReverse) { hasReverseBall = true; break; }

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

        // Update gap list: remove gaps inside removed range, shift remaining, add new gap
        AdjustGapsAfterRemoval(left, matchCount);
        if (left > 0 && left < chain.Count)
            AddGap(left);

        int points = matchCount * 100;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(points);
            GameManager.Instance.uiManager?.ShowScorePopup(points, popCenter);
            GameManager.Instance.uiManager?.UpdateProgress(totalBallsToSpawn - ballsPopped, totalBallsToSpawn);
        }

        // Reverse ball: long 3-second reversal. Normal match: short 0.35s recoil.
        moveState    = MoveState.Reversing;
        reverseSpeed = hasReverseBall ? chainSpeed * 0.8f : GetEffectiveSpeed() * 2f;
        stateTimer   = hasReverseBall ? 3f : 0.35f;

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

        if (proj.specialType == SpecialBallType.Bomb)
        {
            ExplodeBomb(nearestIndex);
            return;
        }

        if (proj.specialType == SpecialBallType.Slow)
        {
            ApplySlow(4f);
            return;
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

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float c = size * 0.5f;
        float radius = c - 2f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - c + 0.5f;
                float dy = y - c + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > radius + 1f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Normalized -1..1 coords (y flipped so +1 = top)
                float nx =  dx / radius;
                float ny = -dy / radius;

                // Soft edge alpha
                float alpha = Mathf.Clamp01(radius + 1f - dist);

                // Diffuse shading: lit from upper-left
                float diffuse = Mathf.Clamp01(0.6f + 0.4f * (nx * -0.5f + ny * 0.8f));

                // Specular highlight: small bright spot upper-left
                float shx = nx + 0.35f;
                float shy = ny - 0.45f;
                float specDist = Mathf.Sqrt(shx * shx + shy * shy);
                float specular = Mathf.Pow(Mathf.Clamp01(1f - specDist / 0.38f), 2.5f) * 0.85f;

                // Rim darkening near the edge
                float rim = Mathf.Clamp01((dist - radius * 0.75f) / (radius * 0.25f));
                float rimDark = rim * 0.35f;

                float brightness = Mathf.Clamp01(diffuse + specular - rimDark);
                pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedCircleSprite;
    }

    public static Sprite CreateTriangleSprite()
    {
        if (cachedTriangleSprite != null) return cachedTriangleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

        // Right-pointing filled triangle
        int ax = 10, ay = 8;   // bottom-left vertex
        int bx = 10, by = 55;  // top-left vertex
        int cx = 54, cy = 32;  // right tip

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d1 = TriSign(x, y, ax, ay, bx, by);
                float d2 = TriSign(x, y, bx, by, cx, cy);
                float d3 = TriSign(x, y, cx, cy, ax, ay);
                bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                if (!(hasNeg && hasPos))
                    pixels[y * size + x] = Color.white;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        cachedTriangleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedTriangleSprite;
    }

    private static float TriSign(int px, int py, int ax, int ay, int bx, int by)
    {
        return (px - bx) * (ay - by) - (ax - bx) * (py - by);
    }
}
