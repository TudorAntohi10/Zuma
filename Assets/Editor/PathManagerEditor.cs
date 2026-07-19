using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PathManager))]
public class PathManagerEditor : Editor
{
    void OnEnable()
    {
        Debug.Log("[PathManagerEditor] OnEnable — editor attached");
        SceneView.duringSceneGui += DrawSceneGUI;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= DrawSceneGUI;
    }

    void DrawSceneGUI(SceneView sv)
    {
        if (Application.isPlaying) return;
        PathManager pm = target as PathManager;
        if (pm == null || pm.waypoints == null || pm.waypoints.Length == 0) return;

        bool changed = false;
        for (int i = 0; i < pm.waypoints.Length; i++)
        {
            Vector3 world = new Vector3(pm.waypoints[i].x, pm.waypoints[i].y, 0f);

            Handles.color = i == 0 ? Color.green
                          : i == pm.waypoints.Length - 1 ? Color.red
                          : Color.yellow;
            Handles.DrawSolidDisc(world, Vector3.forward, 0.4f);
            Handles.color = Color.black;
            Handles.DrawWireDisc(world, Vector3.forward, 0.44f);

            if (!pm.waypointsLocked)
            {
                Handles.color = Color.yellow;
                EditorGUI.BeginChangeCheck();
                Vector3 newPos = Handles.FreeMoveHandle(world, 0.4f, Vector3.zero, Handles.CircleHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(pm, "Move Waypoint");
                    pm.waypoints[i] = new Vector2(newPos.x, newPos.y);
                    changed = true;
                }
            }

            string lbl = i == 0 ? "START" : i == pm.waypoints.Length - 1 ? "END" : i.ToString();
            Handles.Label(world + Vector3.up * 0.6f, lbl);
        }

        // Draw the actual Catmull-Rom spline curve (not just straight waypoint lines)
        Vector2[] curve = pm.SampledPoints;
        if (curve != null && curve.Length > 1)
        {
            Handles.color = new Color(1f, 0.85f, 0f, 0.9f);
            for (int i = 0; i < curve.Length - 1; i++)
                Handles.DrawLine(
                    new Vector3(curve[i].x,     curve[i].y,     0f),
                    new Vector3(curve[i + 1].x, curve[i + 1].y, 0f));
        }
        else if (pm.waypoints.Length >= 2)
        {
            Handles.color = new Color(1f, 0.85f, 0f, 0.5f);
            for (int i = 0; i < pm.waypoints.Length - 1; i++)
                Handles.DrawLine(
                    new Vector3(pm.waypoints[i].x,     pm.waypoints[i].y,     0f),
                    new Vector3(pm.waypoints[i + 1].x, pm.waypoints[i + 1].y, 0f));
        }

        if (changed)
        {
            pm.RebuildSpline();
            EditorUtility.SetDirty(pm);
            sv.Repaint();
        }
    }

    public override void OnInspectorGUI()
    {
        PathManager pm = (PathManager)target;

        // Lock toggle
        EditorGUILayout.Space();
        GUI.backgroundColor = pm.waypointsLocked ? new Color(1f, 0.4f, 0.4f) : new Color(0.4f, 1f, 0.4f);
        if (GUILayout.Button(pm.waypointsLocked ? "LOCKED - Click to Unlock" : "UNLOCKED - Click to Lock", GUILayout.Height(30)))
        {
            Undo.RecordObject(pm, "Toggle Waypoint Lock");
            pm.waypointsLocked = !pm.waypointsLocked;
            EditorUtility.SetDirty(pm);
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;
        EditorGUILayout.Space();

        if (pm.waypointsLocked)
        {
            EditorGUILayout.HelpBox($"Path is locked. {pm.waypoints?.Length ?? 0} waypoints — read only.", MessageType.Info);
            // Show as read-only labels
            if (pm.waypoints != null)
            {
                EditorGUI.BeginDisabledGroup(true);
                for (int i = 0; i < pm.waypoints.Length; i++)
                {
                    string label = i == 0 ? "[0] START" : i == pm.waypoints.Length - 1 ? $"[{i}] END" : $"[{i}]";
                    EditorGUILayout.Vector2Field(label, pm.waypoints[i]);
                }
                EditorGUI.EndDisabledGroup();
            }
            return;
        }

        // Editable mode
        EditorGUILayout.LabelField("Waypoints", EditorStyles.boldLabel);
        int newCount = EditorGUILayout.IntField("Count", pm.waypoints?.Length ?? 0);
        if (newCount != (pm.waypoints?.Length ?? 0) && newCount >= 0)
        {
            Undo.RecordObject(pm, "Resize Waypoints");
            System.Array.Resize(ref pm.waypoints, newCount);
            pm.RebuildSpline();
            EditorUtility.SetDirty(pm);
        }

        if (pm.waypoints != null)
        {
            for (int i = 0; i < pm.waypoints.Length; i++)
            {
                string label = i == 0 ? "[0] START" : i == pm.waypoints.Length - 1 ? $"[{i}] END" : $"[{i}]";
                EditorGUI.BeginChangeCheck();
                Vector2 v = EditorGUILayout.Vector2Field(label, pm.waypoints[i]);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(pm, "Move Waypoint");
                    pm.waypoints[i] = v;
                    pm.RebuildSpline();
                    EditorUtility.SetDirty(pm);
                    SceneView.RepaintAll();
                }
            }
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Rebuild Spline"))
        {
            pm.RebuildSpline();
            EditorUtility.SetDirty(pm);
            SceneView.RepaintAll();
        }
    }
}
