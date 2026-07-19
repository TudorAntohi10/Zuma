using UnityEngine;

public class PathManager : MonoBehaviour
{
    public Vector2[] waypoints;
    public bool waypointsLocked = false;

    private Vector2[] sampledPoints;
    private float[] sampledDistances;

    private const int SamplesPerSegment = 60;

    public float TotalLength { get; private set; }

    public Vector2[] SampledPoints => sampledPoints;

    private void Awake()
    {
        // Remove any LineRenderer components left over from old path-visual code
        foreach (var lr in GetComponentsInChildren<LineRenderer>())
            Destroy(lr.gameObject == gameObject ? lr : lr.gameObject);

        BuildTable();
    }

    private void OnValidate()
    {
        RebuildSpline();
    }

    public void BuildTable()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            sampledPoints    = new Vector2[0];
            sampledDistances = new float[0];
            TotalLength      = 0f;
            return;
        }

        int segCount     = waypoints.Length - 1;
        int totalSamples = segCount * SamplesPerSegment + 1;
        sampledPoints    = new Vector2[totalSamples];
        sampledDistances = new float[totalSamples];

        sampledPoints[0]    = waypoints[0];
        sampledDistances[0] = 0f;
        int idx = 1;

        for (int seg = 0; seg < segCount; seg++)
        {
            Vector2 p0, p1, p2, p3;
            p1 = waypoints[seg];
            p2 = waypoints[seg + 1];
            p0 = (seg == 0)            ? 2f * p1 - p2 : waypoints[seg - 1];
            p3 = (seg == segCount - 1) ? 2f * p2 - p1 : waypoints[seg + 2];

            for (int s = 1; s <= SamplesPerSegment; s++)
            {
                float t     = s / (float)SamplesPerSegment;
                Vector2 pos = CatmullRom(p0, p1, p2, p3, t);
                float dist  = sampledDistances[idx - 1] + Vector2.Distance(sampledPoints[idx - 1], pos);
                sampledPoints[idx]    = pos;
                sampledDistances[idx] = dist;
                idx++;
            }
        }

        TotalLength = sampledDistances[totalSamples - 1];
    }

    public void RebuildSpline()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            sampledPoints    = new Vector2[0];
            sampledDistances = new float[0];
            TotalLength      = 0f;
            return;
        }

        int segCount     = waypoints.Length - 1;
        int totalSamples = segCount * SamplesPerSegment + 1;
        sampledPoints    = new Vector2[totalSamples];
        sampledDistances = new float[totalSamples];

        sampledPoints[0]    = waypoints[0];
        sampledDistances[0] = 0f;
        int idx = 1;

        for (int seg = 0; seg < segCount; seg++)
        {
            Vector2 p0, p1, p2, p3;
            p1 = waypoints[seg];
            p2 = waypoints[seg + 1];
            p0 = (seg == 0)            ? 2f * p1 - p2 : waypoints[seg - 1];
            p3 = (seg == segCount - 1) ? 2f * p2 - p1 : waypoints[seg + 2];

            for (int s = 1; s <= SamplesPerSegment; s++)
            {
                float t     = s / (float)SamplesPerSegment;
                Vector2 pos = CatmullRom(p0, p1, p2, p3, t);
                float dist  = sampledDistances[idx - 1] + Vector2.Distance(sampledPoints[idx - 1], pos);
                sampledPoints[idx]    = pos;
                sampledDistances[idx] = dist;
                idx++;
            }
        }

        TotalLength = sampledDistances[totalSamples - 1];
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
        if (Application.isPlaying) return;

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
