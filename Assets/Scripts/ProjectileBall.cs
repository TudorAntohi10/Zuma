using UnityEngine;

public class ProjectileBall : MonoBehaviour
{
    public BallColor ballColor;
    public SpecialBallType specialType = SpecialBallType.None;
    public float speed = 15f;

    private Vector2 direction;
    private BallChain chain;
    private bool hasHit = false;

    public void Launch(Vector2 dir, BallChain ballChain, BallColor color, SpecialBallType special = SpecialBallType.None)
    {
        direction  = dir.normalized;
        chain      = ballChain;
        ballColor  = color;
        specialType = special;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.color = VisualColor();
    }

    private void Update()
    {
        if (hasHit) return;

        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        Vector3 pos = transform.position;
        if (Mathf.Abs(pos.x) > 20f || Mathf.Abs(pos.y) > 20f)
        {
            Destroy(gameObject);
            return;
        }

        if (chain == null) return;

        int nearestIndex = chain.FindNearestBallIndex(transform.position);
        if (nearestIndex < 0) return;

        float distToNearest = chain.GetDistanceToIndex(nearestIndex, transform.position);
        if (distToNearest < 0.6f)
        {
            hasHit = true;
            chain.InsertProjectile(this, nearestIndex, direction);
            Destroy(gameObject);
        }
    }

    public Color VisualColor()
    {
        switch (specialType)
        {
            case SpecialBallType.Slow: return new Color(0.3f, 0.9f, 1f);
            case SpecialBallType.Bomb: return new Color(1f, 0.4f, 0.05f);
            default:                   return Ball.ColorMap[(int)ballColor];
        }
    }
}
