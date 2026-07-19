using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;

public class MainMenuSetup : Editor
{
    [MenuItem("Zuma/Setup Main Menu Scene")]
    static void SetupMainMenu()
    {
        // ── Clear scene ──────────────────────────────────────────────────
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go == null) continue;
            if (go.transform.parent != null) continue;
            if (go.GetComponent<Camera>() != null) continue;
            Object.DestroyImmediate(go);
        }

        // ── Camera ───────────────────────────────────────────────────────
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cGO = new GameObject("Main Camera");
            cGO.tag = "MainCamera";
            cam = cGO.AddComponent<Camera>();
            cGO.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 8f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.backgroundColor = new Color(0.05f, 0.04f, 0.02f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        // ── AudioManager ─────────────────────────────────────────────────
        GameObject amGO = new GameObject("AudioManager");
        AudioManager am = amGO.AddComponent<AudioManager>();
        am.musicSource = amGO.AddComponent<AudioSource>();
        am.sfxSource   = amGO.AddComponent<AudioSource>();
        am.musicSource.loop = true;
        am.musicSource.playOnAwake = false;
        am.sfxSource.playOnAwake   = false;
        EditorUtility.SetDirty(amGO);

        // ── Background ───────────────────────────────────────────────────
        GameObject bgGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bgGO.name = "Background";
        bgGO.transform.position = new Vector3(0f, 0f, 10f);
        Object.DestroyImmediate(bgGO.GetComponent<MeshCollider>());
        Renderer bgRend = bgGO.GetComponent<Renderer>();
        Material bgMat = new Material(Shader.Find("Sprites/Default"));

        Texture2D bgTex = null;
        foreach (string g in AssetDatabase.FindAssets("t:Texture2D MenuBackground"))
        {
            bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
            if (bgTex != null) break;
        }
        if (bgTex != null)
        {
            bgMat.mainTexture = bgTex;
            float camH = 16f; float camW = camH * (16f / 9f);
            float imgA = (float)bgTex.width / bgTex.height;
            bgGO.transform.localScale = new Vector3(Mathf.Max(camW, camH * imgA), camH, 1f);
        }
        else
        {
            bgMat.color = new Color(0.07f, 0.05f, 0.02f, 1f);
            bgGO.transform.localScale = new Vector3(30f, 20f, 1f);
            Debug.Log("[Zuma] No MenuBackground texture found. Import one named 'MenuBackground' later.");
        }
        bgRend.material = bgMat;

        // ── Canvas ───────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Title ────────────────────────────────────────────────────────
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(canvasGO.transform, false);
        TextMeshProUGUI titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
        titleTxt.text = "ZUMA";
        titleTxt.fontSize = 96;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = new Color(0.95f, 0.78f, 0.15f, 1f);
        titleTxt.alignment = TextAlignmentOptions.Center;
        RectTransform titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.5f, 1f);
        titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.pivot     = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, -40f);
        titleRT.sizeDelta = new Vector2(500f, 120f);

        // Subtitle
        GameObject subGO = new GameObject("Subtitle");
        subGO.transform.SetParent(canvasGO.transform, false);
        TextMeshProUGUI subTxt = subGO.AddComponent<TextMeshProUGUI>();
        subTxt.text = "JUNGLE ADVENTURE";
        subTxt.fontSize = 24;
        subTxt.color = new Color(0.85f, 0.72f, 0.45f, 1f);
        subTxt.alignment = TextAlignmentOptions.Center;
        subTxt.characterSpacing = 6f;
        RectTransform subRT = subGO.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0.5f, 1f);
        subRT.anchorMax = new Vector2(0.5f, 1f);
        subRT.pivot     = new Vector2(0.5f, 1f);
        subRT.anchoredPosition = new Vector2(0f, -168f);
        subRT.sizeDelta = new Vector2(600f, 40f);

        // ── Level Select Panel ───────────────────────────────────────────
        GameObject lvlPanelGO = MakePanel(canvasGO.transform, "LevelPanel",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 40f), new Vector2(580f, 310f));

        // "SELECT LEVEL" header inside panel
        GameObject lvlHdrGO = new GameObject("LevelHeader");
        lvlHdrGO.transform.SetParent(lvlPanelGO.transform, false);
        TextMeshProUGUI lvlHdrTxt = lvlHdrGO.AddComponent<TextMeshProUGUI>();
        lvlHdrTxt.text = "SELECT LEVEL";
        lvlHdrTxt.fontSize = 18;
        lvlHdrTxt.fontStyle = FontStyles.Bold;
        lvlHdrTxt.color = new Color(0.9f, 0.72f, 0.2f, 1f);
        lvlHdrTxt.alignment = TextAlignmentOptions.Center;
        lvlHdrTxt.characterSpacing = 4f;
        RectTransform lvlHdrRT = lvlHdrGO.GetComponent<RectTransform>();
        lvlHdrRT.anchorMin = new Vector2(0f, 1f); lvlHdrRT.anchorMax = new Vector2(1f, 1f);
        lvlHdrRT.pivot = new Vector2(0.5f, 1f);
        lvlHdrRT.anchoredPosition = new Vector2(0f, -12f);
        lvlHdrRT.sizeDelta = new Vector2(0f, 28f);

        // 6 level buttons — 3 columns, 2 rows
        float btnW = 160f, btnH = 90f, gapX = 15f, gapY = 15f;
        float startX = -(btnW + gapX);          // col 0 centre x
        float row0Y  = -60f;
        float row1Y  = row0Y - btnH - gapY;

        for (int i = 0; i < GameData.TotalLevels; i++)
        {
            int col = i % 3;
            int row = i / 3;
            float bx = startX + col * (btnW + gapX);
            float by = (row == 0) ? row0Y : row1Y;
            MakeLevelButton(lvlPanelGO.transform, i + 1, bx, by, btnW, btnH);
        }

        // ── Settings Panel ───────────────────────────────────────────────
        GameObject settingsGO = MakePanel(canvasGO.transform, "SettingsPanel",
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 100f), new Vector2(760f, 110f));

        // Music row
        MakeVolumeRow(settingsGO.transform, "MUSIC", GameData.MusicVolume,
            out Slider musicSlider, -30f);
        // SFX row
        MakeVolumeRow(settingsGO.transform, "SFX", GameData.SFXVolume,
            out Slider sfxSlider, -72f);

        // ── Exit Button ──────────────────────────────────────────────────
        GameObject exitGO = MakeButton(canvasGO.transform, "ExitButton", "EXIT",
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-30f, 30f), new Vector2(160f, 50f),
            new Color(0.6f, 0.1f, 0.08f, 1f));

        // ── MainMenuManager ──────────────────────────────────────────────
        GameObject mmGO = new GameObject("MainMenuManager");
        MainMenuManager mm = mmGO.AddComponent<MainMenuManager>();
        mm.musicSlider = musicSlider;
        mm.sfxSlider   = sfxSlider;

        // Wire exit button
        Button exitBtn = exitGO.GetComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(exitBtn.onClick, mm.OnExitClick);

        EditorUtility.SetDirty(canvasGO);
        EditorUtility.SetDirty(mmGO);

        // ── EventSystem ──────────────────────────────────────────────────
        if (GameObject.Find("EventSystem") == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // ── Add scene to Build Settings at index 0 ───────────────────────
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveOpenScenes();

        string scenePath = EditorSceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(scenePath))
        {
            var existing = EditorBuildSettings.scenes;
            // Insert MainMenu at position 0, shift the rest
            bool found = false;
            foreach (var s in existing) if (s.path == scenePath) { found = true; break; }
            if (!found)
            {
                var updated = new EditorBuildSettingsScene[existing.Length + 1];
                updated[0] = new EditorBuildSettingsScene(scenePath, true);
                System.Array.Copy(existing, 0, updated, 1, existing.Length);
                EditorBuildSettings.scenes = updated;
                Debug.Log("[Zuma] MainMenu scene added to Build Settings at index 0.");
            }
        }

        Debug.Log("[Zuma] Main menu setup complete!");
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    static GameObject MakePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        // Border
        GameObject borderGO = new GameObject(name + "Border");
        borderGO.transform.SetParent(parent, false);
        Image borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(0.85f, 0.65f, 0.1f, 1f);
        RectTransform bRT = borderGO.GetComponent<RectTransform>();
        bRT.anchorMin = anchorMin; bRT.anchorMax = anchorMax;
        bRT.pivot = new Vector2(0.5f, 0.5f);
        bRT.anchoredPosition = pos;
        bRT.sizeDelta = size;

        // Inner
        GameObject innerGO = new GameObject(name);
        innerGO.transform.SetParent(borderGO.transform, false);
        Image innerImg = innerGO.AddComponent<Image>();
        innerImg.color = new Color(0.09f, 0.06f, 0.02f, 0.94f);
        RectTransform iRT = innerGO.GetComponent<RectTransform>();
        iRT.anchorMin = Vector2.zero; iRT.anchorMax = Vector2.one;
        iRT.offsetMin = new Vector2(3f, 3f); iRT.offsetMax = new Vector2(-3f, -3f);

        return innerGO;
    }

    static void MakeLevelButton(Transform parent, int levelIndex, float x, float y, float w, float h)
    {
        GameObject go = new GameObject("LevelBtn_" + levelIndex);
        go.transform.SetParent(parent, false);

        Image img = go.AddComponent<Image>();
        img.color = new Color(0.85f, 0.65f, 0.1f, 1f);

        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(1f, 0.85f, 0.3f, 1f);
        cb.pressedColor     = new Color(0.6f, 0.45f, 0.05f, 1f);
        cb.disabledColor    = new Color(0.25f, 0.22f, 0.18f, 0.85f);
        btn.colors = cb;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);

        // Label
        GameObject lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        TextMeshProUGUI lbl = lblGO.AddComponent<TextMeshProUGUI>();
        lbl.text = "LEVEL\n" + levelIndex;
        lbl.fontSize = 18;
        lbl.fontStyle = FontStyles.Bold;
        lbl.color = new Color(0.12f, 0.07f, 0.01f, 1f);
        lbl.alignment = TextAlignmentOptions.Center;
        RectTransform lblRT = lblGO.GetComponent<RectTransform>();
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;

        // LevelButton script
        LevelButton lb = go.AddComponent<LevelButton>();
        lb.levelIndex = levelIndex;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, lb.OnClick);
    }

    static void MakeVolumeRow(Transform parent, string labelStr, float initialValue,
        out Slider slider, float y)
    {
        // Label
        GameObject lblGO = new GameObject(labelStr + "Label");
        lblGO.transform.SetParent(parent, false);
        TextMeshProUGUI lbl = lblGO.AddComponent<TextMeshProUGUI>();
        lbl.text = labelStr;
        lbl.fontSize = 15;
        lbl.fontStyle = FontStyles.Bold;
        lbl.color = new Color(0.9f, 0.72f, 0.2f, 1f);
        lbl.alignment = TextAlignmentOptions.Right;
        lbl.characterSpacing = 2f;
        RectTransform lblRT = lblGO.GetComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0f, 1f); lblRT.anchorMax = new Vector2(0f, 1f);
        lblRT.pivot = new Vector2(0f, 0.5f);
        lblRT.anchoredPosition = new Vector2(14f, y);
        lblRT.sizeDelta = new Vector2(90f, 28f);

        slider = MakeSlider(parent, initialValue, 120f, y);
    }

    static Slider MakeSlider(Transform parent, float value, float x, float y)
    {
        GameObject go = new GameObject("Slider");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(520f, 22f);

        Slider s = go.AddComponent<Slider>();
        s.minValue = 0f; s.maxValue = 1f;

        // Background
        var bgGO  = new GameObject("Background"); bgGO.transform.SetParent(go.transform, false);
        var bgImg = bgGO.AddComponent<Image>(); bgImg.color = new Color(0.2f, 0.15f, 0.05f, 1f);
        var bgRT  = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0f, 0.25f); bgRT.anchorMax = new Vector2(1f, 0.75f);
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;

        // Fill Area
        var faGO = new GameObject("Fill Area"); faGO.transform.SetParent(go.transform, false);
        var faRT = faGO.AddComponent<RectTransform>();
        faRT.anchorMin = new Vector2(0f, 0.25f); faRT.anchorMax = new Vector2(1f, 0.75f);
        faRT.offsetMin = new Vector2(5f, 0f); faRT.offsetMax = new Vector2(-15f, 0f);

        var fillGO  = new GameObject("Fill"); fillGO.transform.SetParent(faGO.transform, false);
        var fillImg = fillGO.AddComponent<Image>(); fillImg.color = new Color(0.85f, 0.65f, 0.1f, 1f);
        var fillRT  = fillGO.GetComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = new Vector2(0f, 1f);
        fillRT.offsetMin = fillRT.offsetMax = Vector2.zero;

        // Handle
        var haGO = new GameObject("Handle Slide Area"); haGO.transform.SetParent(go.transform, false);
        var haRT = haGO.AddComponent<RectTransform>();
        haRT.anchorMin = Vector2.zero; haRT.anchorMax = Vector2.one;
        haRT.offsetMin = new Vector2(10f, 0f); haRT.offsetMax = new Vector2(-10f, 0f);

        var hGO  = new GameObject("Handle"); hGO.transform.SetParent(haGO.transform, false);
        var hImg = hGO.AddComponent<Image>(); hImg.color = new Color(1f, 0.85f, 0.3f, 1f);
        var hRT  = hGO.GetComponent<RectTransform>();
        hRT.sizeDelta = new Vector2(22f, 0f);
        hRT.anchorMin = new Vector2(0f, 0f); hRT.anchorMax = new Vector2(0f, 1f);
        hRT.offsetMin = hRT.offsetMax = Vector2.zero;

        s.fillRect   = fillRT;
        s.handleRect = hRT;
        s.targetGraphic = hImg;
        s.value = value;
        return s;
    }

    static GameObject MakeButton(Transform parent, string name, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>(); img.color = color;
        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = color * 1.3f; cb.pressedColor = color * 0.7f;
        btn.colors = cb;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;

        GameObject lblGO = new GameObject("Text");
        lblGO.transform.SetParent(go.transform, false);
        TextMeshProUGUI lbl = lblGO.AddComponent<TextMeshProUGUI>();
        lbl.text = label; lbl.fontSize = 20; lbl.fontStyle = FontStyles.Bold;
        lbl.color = Color.white; lbl.alignment = TextAlignmentOptions.Center;
        RectTransform lblRT = lblGO.GetComponent<RectTransform>();
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = lblRT.offsetMax = Vector2.zero;

        return go;
    }
}
