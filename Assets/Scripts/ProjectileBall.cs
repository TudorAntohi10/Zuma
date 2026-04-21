using UnityEngine;

public class ProjectileBall : MonoBehaviour
{
    public BallColor ballColor;
    public float speed = 15f;

    private Vector2 direction;
    private BallChain chain;
    private SpriteRenderer spriteRenderer;

    private bool hasHit = false;

    public void Launch(Vector2 dir, BallChain ballChain, BallColor color)
    {
        direction = dir.normalized;
        chain = ballChain;
        ballColor = color;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Ball.ColorMap[(int)color];
        }
    }

    private void Update()
    {
        if (hasHit) return;

        // Move projectile
        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        // Check if off screen
        Vector3 pos = transform.position;
        if (Mathf.Abs(pos.x) > 20f || Mathf.Abs(pos.y) > 20f)
        {
            Destroy(gameObject);
            return;
        }

        // Check proximity to chain balls
        if (chain == null) return;

        int nearestIndex = chain.FindNearestBallIndex(transform.position);
        if (nearestIndex < 0) return;

        // We need to access chain balls - use the public method via chain
        float distToNearest = chain.GetDistanceToIndex(nearestIndex, transform.position);

        if (distToNearest < 0.6f)
        {
            hasHit = true;
            chain.InsertProjectile(this, nearestIndex, direction);
            Destroy(gameObject);
        }
    }
}
