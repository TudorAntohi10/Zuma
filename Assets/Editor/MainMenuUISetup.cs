using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEditor.SceneManagement;

public static class MainMenuUISetup
{
    [MenuItem("Zuma/Setup Main Menu UI")]
    static void Setup()
    {
        // ── 1. Disable level buttons 4, 5, 6 ─────────────────────────────────
        foreach (string name in new[] { "LevelBtn_4", "LevelBtn_5", "LevelBtn_6" })
        {
            GameObject go = FindInScene(name);
            if (go == null) { Debug.LogWarning("[MainMenuUI] Not found: " + name); continue; }
            go.SetActive(false);
            EditorUtility.SetDirty(go);
        }

        // ── 2. Semi-transparent gold colours for buttons 1, 2, 3 ─────────────
        ColorBlock gold = ColorBlock.defaultColorBlock;
        gold.normalColor      = new Color(0.85f, 0.65f, 0.1f,  0.35f);
        gold.highlightedColor = new Color(1f,    0.9f,  0.25f, 0.65f);
        gold.pressedColor     = new Color(0.6f,  0.45f, 0.05f, 0.8f);
        gold.selectedColor    = gold.highlightedColor;
        gold.colorMultiplier  = 1f;

        foreach (string name in new[] { "LevelBtn_1", "LevelBtn_2", "LevelBtn_3" })
        {
            GameObject go = FindInScene(name);
            if (go == null) { Debug.LogWarning("[MainMenuUI] Not found: " + name); continue; }

            Button btn = go.GetComponent<Button>();
            if (btn != null) { btn.colors = gold; EditorUtility.SetDirty(btn); }

            // Ensure Image base colour is fully opaque white so ColorBlock alpha works
            Image img = go.GetComponent<Image>();
            if (img != null) { img.color = Color.white; EditorUtility.SetDirty(img); }
        }

        // ── 3. LevelPanelBorder → fully transparent ───────────────────────────
        SetImageAlpha("LevelPanelBorder", new Color(0.85f, 0.65f, 0.1f, 0f));

        // ── 4. LevelPanel inner background → fully transparent ────────────────
        SetImageAlpha("LevelPanel", new Color(0.09f, 0.06f, 0.02f, 0f));

        // ── 5. Remove (destroy) the settings panel if it still exists ─────────
        GameObject settings = FindInScene("SettingsPanelBorder");
        if (settings != null)
        {
            Object.DestroyImmediate(settings);
            Debug.Log("[MainMenuUI] Destroyed SettingsPanelBorder.");
        }

        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[MainMenuUI] Done — press Ctrl+S to save the scene permanently.");
    }

    static void SetImageAlpha(string goName, Color colour)
    {
        GameObject go = FindInScene(goName);
        if (go == null) { Debug.LogWarning("[MainMenuUI] Not found: " + goName); return; }
        Image img = go.GetComponent<Image>();
        if (img == null) img = go.GetComponentInChildren<Image>();
        if (img != null) { img.color = colour; EditorUtility.SetDirty(img); }
    }

    // Finds a GameObject by name including inactive objects in the loaded scene
    static GameObject FindInScene(string name)
    {
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.isLoaded && go.name == name)
                return go;
        return null;
    }
}
