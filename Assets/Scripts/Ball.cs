using UnityEngine;

public class Ball : MonoBehaviour
{
    public BallColor ballColor;
    public float distanceOnPath;
    public bool isActive = true;
    public bool isReverse;

    public static readonly Color[] ColorMap = new Color[]
    {
        new Color(0.95f, 0.2f, 0.2f),   // Red
        new Color(0.95f, 0.85f, 0.1f),  // Yellow
        new Color(0.2f, 0.85f, 0.3f),   // Green
        new Color(0.2f, 0.5f, 1f),      // Blue
        new Color(0.7f, 0.2f, 0.9f),    // Purple
    };

    public SpriteRenderer spriteRenderer;
    private SpriteRenderer outlineRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        CreateOutline();
    }

    private void CreateOutline()
    {
        GameObject outlineGO = new GameObject("Outline");
        outlineGO.transform.SetParent(transform, false);
        outlineGO.transform.localScale = Vector3.one * 1.18f;

        outlineRenderer = outlineGO.AddComponent<SpriteRenderer>();
        outlineRenderer.sprite = BallChain.CreateCircleSprite();
        outlineRenderer.color = new Color(0f, 0f, 0f, 0.55f);
        outlineRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 1) - 1;
    }

    public void SetColor(BallColor c)
    {
        ballColor = c;
        if (spriteRenderer != null)
            spriteRenderer.color = ColorMap[(int)c];
    }

    public void MakeReverse()
    {
        isReverse = true;
        int baseOrder = spriteRenderer != null ? spriteRenderer.sortingOrder : 1;

        // Derive a very dark version of the ball's own hue
        Color ballCol = ColorMap[(int)ballColor];
        Color.RGBToHSV(ballCol, out float h, out float s, out float v);
        Color darkColor = Color.HSVToRGB(h, Mathf.Min(s * 1.1f, 1f), 0.28f);

        // Near-black shadow — slightly larger, sits behind the coloured triangle
        GameObject shadowGO = new GameObject("ReverseMarkerShadow");
        shadowGO.transform.SetParent(transform, false);
        SpriteRenderer shadowSR = shadowGO.AddComponent<SpriteRenderer>();
        shadowSR.sprite = BallChain.CreateTriangleSprite();
        shadowSR.color = new Color(0f, 0f, 0f, 0.55f);
        shadowSR.sortingOrder = baseOrder + 2;
        shadowGO.transform.localScale = Vector3.one * 0.63f;

        // Dark-hued triangle on top
        GameObject triGO = new GameObject("ReverseMarker");
        triGO.transform.SetParent(transform, false);
        SpriteRenderer triSR = triGO.AddComponent<SpriteRenderer>();
        triSR.sprite = BallChain.CreateTriangleSprite();
        triSR.color = darkColor;
        triSR.sortingOrder = baseOrder + 3;
        triGO.transform.localScale = Vector3.one * 0.50f;
    }
}
