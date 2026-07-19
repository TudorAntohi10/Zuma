using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shooter : MonoBehaviour
{
    public BallChain ballChain;
    public float barrelLength = 1.2f;

    private BallColor currentColor;
    private BallColor nextColor;
    private SpecialBallType currentSpecial = SpecialBallType.None;
    private GameObject currentBallVisual;
    private GameObject nextBallVisual;
    private GameObject specialLabel;
    private Camera mainCam;
    private bool canShoot = true;
    private float shootCooldown = 0.3f;
    private int shotsFired = 0;
    private const int SpecialEveryNShots = 8;

    private static readonly BallColor[] allColors = new BallColor[]
    {
        BallColor.Red, BallColor.Yellow, BallColor.Green, BallColor.Blue, BallColor.Purple
    };

    private void Start()
    {
        mainCam = Camera.main;
        currentColor = RandomColor();
        nextColor = RandomColor();

        currentBallVisual = CreateBallVisual(currentColor, 6);
        nextBallVisual = CreateBallVisual(nextColor, 6);

        ShowCurrentBall();
        ShowNextBall();
        UpdateSpecialLabel();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameManager.GameState.Playing)
            return;
        if (ballChain != null && ballChain.IsIntro)
            return;

        // Rotate shooter to face mouse
        if (mainCam != null)
        {
            Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;
            Vector2 dir = (mouseWorld - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Keep current ball glued to barrel tip every frame
        ShowCurrentBall();

        // Right click — swap current and next ball
        if (Input.GetMouseButtonDown(1))
        {
            BallColor temp = currentColor;
            currentColor = nextColor;
            nextColor = temp;
            ShowCurrentBall();
            ShowNextBall();
        }

        // Left click — fire
        if (Input.GetMouseButtonDown(0) && canShoot)
        {
            FireProjectile();
        }
    }

    private void FireProjectile()
    {
        if (mainCam == null) return;

        Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0f;
        Vector2 fireDir = (mouseWorld - transform.position).normalized;

        // Calculate barrel tip position
        Vector3 barrelTip = transform.position + transform.up * barrelLength;

        // Create projectile
        GameObject projGO = new GameObject("Projectile");
        projGO.transform.position = barrelTip;
        projGO.layer = LayerMask.NameToLayer("Ignore Raycast");

        SpriteRenderer sr = projGO.AddComponent<SpriteRenderer>();
        sr.sprite = BallChain.CreateCircleSprite();
        sr.sortingOrder = 2;
        projGO.transform.localScale = Vector3.one * 0.9f;

        CircleCollider2D col = projGO.AddComponent<CircleCollider2D>();
        col.radius = 0.5f;
        col.isTrigger = true;

        ProjectileBall proj = projGO.AddComponent<ProjectileBall>();
        proj.Launch(fireDir, ballChain, currentColor, currentSpecial);

        shotsFired++;
        currentColor   = nextColor;
        currentSpecial = (shotsFired % SpecialEveryNShots == 0)
            ? (Random.value < 0.5f ? SpecialBallType.Slow : SpecialBallType.Bomb)
            : SpecialBallType.None;
        nextColor = RandomColor();

        ShowCurrentBall();
        ShowNextBall();
        UpdateSpecialLabel();

        canShoot = false;
        StartCoroutine(ShootCooldown());
    }

    private IEnumerator ShootCooldown()
    {
        yield return new WaitForSeconds(shootCooldown);
        canShoot = true;
    }

    private void ShowCurrentBall()
    {
        if (currentBallVisual == null)
            currentBallVisual = CreateBallVisual(currentColor, 6);

        SpriteRenderer sr = currentBallVisual.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = currentSpecial == SpecialBallType.Slow ? new Color(0.3f, 0.9f, 1f)
                     : currentSpecial == SpecialBallType.Bomb ? new Color(1f, 0.4f, 0.05f)
                     : Ball.ColorMap[(int)currentColor];
        }

        currentBallVisual.transform.position = transform.position + transform.up * barrelLength;
        float pulse = currentSpecial != SpecialBallType.None ? 1f + 0.12f * Mathf.Sin(Time.time * 8f) : 1f;
        currentBallVisual.transform.localScale = Vector3.one * 0.9f * pulse;
    }

    private void UpdateSpecialLabel()
    {
        if (specialLabel == null)
        {
            specialLabel = new GameObject("SpecialLabel");
            specialLabel.layer = LayerMask.NameToLayer("Ignore Raycast");
            var sr = specialLabel.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
        }

        // Simple approach: tint the label object invisible and let the ball color speak
        // A TextMeshPro world label would need TMP dependency wiring — skip for now
        specialLabel.SetActive(false);
    }

    private void ShowNextBall()
    {
        if (nextBallVisual == null)
            nextBallVisual = CreateBallVisual(nextColor, 6);

        SpriteRenderer sr = nextBallVisual.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.color = Ball.ColorMap[(int)nextColor];

        // Fixed screen-space offset so "next" indicator doesn't rotate with the gun
        nextBallVisual.transform.position = transform.position + new Vector3(1.8f, -1.8f, 0f);
        nextBallVisual.transform.localScale = Vector3.one * 0.6f;
    }

    private GameObject CreateBallVisual(BallColor color, int sortOrder)
    {
        GameObject go = new GameObject("ShooterBallVisual");
        go.layer = LayerMask.NameToLayer("Ignore Raycast");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BallChain.CreateCircleSprite();
        sr.color = Ball.ColorMap[(int)color];
        sr.sortingOrder = sortOrder;  // above monkey (sortingOrder 5)

        go.transform.localScale = Vector3.one * 0.9f;
        return go;
    }

    private BallColor RandomColor()
    {
        // Only pick a color that still exists in the chain
        if (ballChain != null)
        {
            IReadOnlyList<Ball> chain = ballChain.GetChain();
            if (chain != null && chain.Count > 0)
            {
                HashSet<BallColor> present = new HashSet<BallColor>();
                foreach (Ball b in chain)
                    present.Add(b.ballColor);

                // Filter allColors down to what's present
                List<BallColor> available = new List<BallColor>();
                foreach (BallColor c in allColors)
                    if (present.Contains(c)) available.Add(c);

                if (available.Count > 0)
                    return available[Random.Range(0, available.Count)];
            }
        }

        // Fallback: chain is empty or unavailable
        return allColors[Random.Range(0, allColors.Length)];
    }
}
