using UnityEngine;

public class PathManager : MonoBehaviour
{
    public Vector2[] waypoints;

    // Arc-length parameterized lookup table built from Catmull-Rom samples
    private Vector2[] sampledPoints;
    private float[] sampledDistances;

    private const int SamplesPerSegment = 60;

    public float TotalLength { get; private set; }

    // Set false when a background image already shows the track
    public bool showPathVisual = false;

    private LineRenderer pathLine;

    private void Awake()
    {
        BuildTable();
        SetupPathVisual();
    }

    private void OnValidate()
    {
        BuildTable();
    }

    private void SetupPathVisual()
    {
        pathLine = GetComponent<LineRenderer>();
        if (pathLine == null)
            pathLine = gameObject.AddComponent<LineRenderer>();

        pathLine.useWorldSpace = true;
        pathLine.positionCount = 0;
        pathLine.startWidth = 1.1f;
        pathLine.endWidth = 1.1f;
        pathLine.sortingOrder = -1;

        Material mat = new Material(Shader.Find("Sprites/Default"));
        pathLine.material = mat;

        // Outer dark track color
        pathLine.startColor = new Color(0.18f, 0.18f, 0.25f, 1f);
        pathLine.endColor   = new Color(0.18f, 0.18f, 0.25f, 1f);

        DrawPathLine();
    }

    private void DrawPathLine()
    {
        if (pathLine == null) return;
        pathLine.enabled = showPathVisual;
        if (!showPathVisual || sampledPoints == null || sampledPoints.Length == 0) return;

        pathLine.positionCount = sampledPoints.Length;
        for (int i = 0; i < sampledPoints.Length; i++)
            pathLine.SetPosition(i, new Vector3(sampledPoints[i].x, sampledPoints[i].y, 0.5f));
    }

    public void BuildTable()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            sampledPoints = new Vector2[0];
            sampledDistances = new float[0];
            TotalLength = 0f;
            return;
        }

        int segCount = waypoints.Length - 1;
        int totalSamples = segCount * SamplesPerSegment + 1;
        sampledPoints = new Vector2[totalSamples];
        sampledDistances = new float[totalSamples];

        sampledPoints[0] = waypoints[0];
        sampledDistances[0] = 0f;
        int idx = 1;

        for (int seg = 0; seg < segCount; seg++)
        {
            // Catmull-Rom needs four control points per segment
            Vector2 p0, p1, p2, p3;
            p1 = waypoints[seg];
            p2 = waypoints[seg + 1];

            // Ghost points at the ends to keep the curve through all waypoints
            p0 = (seg == 0)           ? 2f * p1 - p2 : waypoints[seg - 1];
            p3 = (seg == segCount - 1) ? 2f * p2 - p1 : waypoints[seg + 2];

            for (int s = 1; s <= SamplesPerSegment; s++)
            {
                float t = s / (float)SamplesPerSegment;
                Vector2 pos = CatmullRom(p0, p1, p2, p3, t);
                float dist = sampledDistances[idx - 1] + Vector2.Distance(sampledPoints[idx - 1], pos);
                sampledPoints[idx] = pos;
                sampledDistances[idx] = dist;
                idx++;
            }
        }

        TotalLength = sampledDistances[totalSamples - 1];

        DrawPathLine();
        DrawCenterLine();
    }

    // Second line renderer for the bright center stripe
    private LineRenderer centerLine;

    private void DrawCenterLine()
    {
        if (sampledPoints == null || sampledPoints.Length == 0) return;

        if (centerLine == null)
        {
            GameObject clGO = new GameObject("PathCenterLine");
            clGO.transform.SetParent(transform, false);
            centerLine = clGO.AddComponent<LineRenderer>();
            centerLine.useWorldSpace = true;
            centerLine.startWidth = 0.25f;
            centerLine.endWidth   = 0.25f;
            centerLine.sortingOrder = 0;
            Material mat = new Material(Shader.Find("Sprites/Default"));
            centerLine.material = mat;
            centerLine.startColor = new Color(0.55f, 0.55f, 0.7f, 0.6f);
            centerLine.endColor   = new Color(0.55f, 0.55f, 0.7f, 0.6f);
        }

        centerLine.enabled = showPathVisual;
        if (!showPathVisual) return;

        centerLine.positionCount = sampledPoints.Length;
        for (int i = 0; i < sampledPoints.Length; i++)
            centerLine.SetPosition(i, new Vector3(sampledPoints[i].x, sampledPoints[i].y, 0.4f));
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3
        );
    }

    public Vector2 GetPosition(float distance)
    {
        if (sampledPoints == null || sampledPoints.Length == 0)
            return Vector2.zero;

        distance = Mathf.Clamp(distance, 0f, TotalLength);

        // Binary search in arc-length table
        int lo = 0, hi = sampledDistances.Length - 1;
        while (lo < hi - 1)
        {
            int mid = (lo + hi) / 2;
            if (sampledDistances[mid] < distance) lo = mid;
            else hi = mid;
        }

        float segLen = sampledDistances[hi] - sampledDistances[lo];
        float localT = (segLen > 0f) ? (distance - sampledDistances[lo]) / segLen : 0f;
        return Vector2.Lerp(sampledPoints[lo], sampledPoints[hi], localT);
    }

    public Vector2 GetDirection(float distance)
    {
        float delta = 0.15f;
        Vector2 a = GetPosition(Mathf.Max(0f, distance - delta));
        Vector2 b = GetPosition(Mathf.Min(TotalLength, distance + delta));
        Vector2 dir = b - a;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
    }

    public bool IsOffEnd(float distance)
    {
        return distance >= TotalLength;
    }

    private void OnDrawGizmos()
    {
        if (sampledPoints != null && sampledPoints.Length > 1)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < sampledPoints.Length - 1; i++)
                Gizmos.DrawLine(sampledPoints[i], sampledPoints[i + 1]);
        }
        else if (waypoints != null && waypoints.Length > 1)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length - 1; i++)
                Gizmos.DrawLine(waypoints[i], waypoints[i + 1]);
        }

        if (waypoints != null)
        {
            Gizmos.color = Color.red;
            foreach (Vector2 wp in waypoints)
                Gizmos.DrawSphere(new Vector3(wp.x, wp.y, 0f), 0.15f);
        }
    }
}
