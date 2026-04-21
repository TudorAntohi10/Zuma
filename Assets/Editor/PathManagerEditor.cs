using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(PathManager))]
public class PathManagerEditor : Editor
{
    void OnSceneGUI()
    {
        PathManager pm = (PathManager)target;
        if (pm.waypoints == null) return;

        Undo.RecordObject(pm, "Move Waypoint");

        for (int i = 0; i < pm.waypoints.Length; i++)
        {
            Vector3 world = new Vector3(pm.waypoints[i].x, pm.waypoints[i].y, 0f);

            // Label
            Handles.Label(world + Vector3.up * 0.4f,
                i == 0 ? "START" : i == pm.waypoints.Length - 1 ? "SKULL" : i.ToString(),
                new GUIStyle { normal = { textColor = Color.yellow }, fontSize = 11 });

            // Draggable dot
            float size = HandleUtility.GetHandleSize(world) * 0.18f;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle(world, size, Vector3.zero, Handles.SphereHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                pm.waypoints[i] = new Vector2(moved.x, moved.y);
                pm.BuildTable();          // rebuild spline live
                EditorUtility.SetDirty(pm);
            }
        }

        // Draw the spline in Scene view so you can see it while editing
        if (pm.waypoints.Length >= 2)
        {
            Handles.color = new Color(1f, 0.8f, 0f, 0.9f);
            Vector3 prev = new Vector3(pm.waypoints[0].x, pm.waypoints[0].y, 0f);
            for (int i = 1; i < pm.waypoints.Length; i++)
            {
                Vector3 cur = new Vector3(pm.waypoints[i].x, pm.waypoints[i].y, 0f);
                Handles.DrawLine(prev, cur);
                prev = cur;
            }
        }
    }
}
