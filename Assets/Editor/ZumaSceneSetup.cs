using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public class ZumaSceneSetup : Editor
{
    [MenuItem("Zuma/Setup Scene")]
    static void SetupScene()
    {
        // 1. Find existing PathManager and get its root so we can preserve it
        PathManager existingPM = Object.FindFirstObjectByType<PathManager>();
        GameObject existingPathRoot = null;
        if (existingPM != null)
        {
            existingPathRoot = existingPM.gameObject;
            while (existingPathRoot.transform.parent != null)
                existingPathRoot = existingPathRoot.transform.parent.gameObject;
        }

        // Clear existing objects except the camera and the PathManager
        GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (GameObject go in allObjects)
        {
            if (go == null) continue;
            if (go.transform.parent != null) continue;
            if (go.GetComponent<Camera>() != null) continue;
            if (go == existingPathRoot) continue;
            Object.DestroyImmediate(go);
        }

        // 2. Set up Main Camera
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            mainCam = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 8f;
        mainCam.transform.position = new Vector3(0f, 0f, -10f);
        mainCam.backgroundColor = new Color(0.1f, 0.1f, 0.15f, 1f);
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        EditorUtility.SetDirty(mainCam);

        // 3. Background quad — searches the whole project for any asset named "Background"
        GameObject bgGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bgGO.name = "Background";
        bgGO.transform.position = new Vector3(0f, 0f, 10f); // far behind everything
        Object.DestroyImmediate(bgGO.GetComponent<MeshCollider>());

        Renderer bgRend = bgGO.GetComponent<Renderer>();
        Material bgMat = new Material(Shader.Find("Sprites/Default"));
        bgRend.material = bgMat;

        // Try to find a texture/sprite named "Background" anywhere in the project
        Texture2D bgTex = null;
        foreach (string guid in AssetDatabase.FindAssets("Background t:Texture2D"))
        {
            bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
            if (bgTex != null) break;
        }
        if (bgTex == null)
        {
            foreach (string guid in AssetDatabase.FindAssets("Background t:Sprite"))
            {
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (spr != null) { bgTex = spr.texture; break; }
            }
        }

        if (bgTex != null)
        {
            bgMat.mainTexture = bgTex;
            // Scale quad to cover the full camera view (cover mode, no distortion)
            float camH = mainCam.orthographicSize * 2f;           // 16 units tall
            float camW = camH * (16f / 9f);                       // assume 16:9
            float imgAspect = (float)bgTex.width / bgTex.height;
            float scaleX = Mathf.Max(camW, camH * imgAspect);
            bgGO.transform.localScale = new Vector3(scaleX, camH, 1f);
            Debug.Log("[Zuma] Background loaded: " + bgTex.name + " (" + bgTex.width + "x" + bgTex.height + ")");
        }
        else
        {
            bgMat.color = new Color(0.08f, 0.08f, 0.12f, 1f);
            bgGO.transform.localScale = new Vector3(30f, 20f, 1f);
            Debug.Log("[Zuma] No Background texture found in project. Import your image and re-run Setup Scene.");
        }
        EditorUtility.SetDirty(bgGO);

        // 4. Reuse existing PathManager if present, otherwise create a default one
        GameObject pathGO;
        PathManager pathManager;
        if (existingPM != null)
        {
            pathGO = existingPathRoot;
            pathManager = existingPM;
            Debug.Log("[Zuma] PathManager preserved — user waypoints unchanged.");
        }
        else
        {
            pathGO = new GameObject("PathManager");
            pathManager = pathGO.AddComponent<PathManager>();
            Debug.Log("[Zuma] PathManager created — add waypoints in the Scene view.");
        }
        EditorUtility.SetDirty(pathGO);

        // 5. Create BallChain — Level 1: 30 balls, 3 colours, fixed sequence
        BallColor[] level1Sequence = new BallColor[]
        {
            // Block 1: clear triplets (easy opening)
            BallColor.Red,    BallColor.Red,    BallColor.Red,
            BallColor.Yellow, BallColor.Yellow, BallColor.Yellow,
            BallColor.Green,  BallColor.Green,  BallColor.Green,
            // Block 2: interleaved pairs (mid challenge)
            BallColor.Red,    BallColor.Yellow, BallColor.Red,
            BallColor.Yellow, BallColor.Green,  BallColor.Yellow,
            BallColor.Green,  BallColor.Red,    BallColor.Green,
            // Block 3: triplets again (relief)
            BallColor.Red,    BallColor.Red,    BallColor.Red,
            BallColor.Green,  BallColor.Green,  BallColor.Green,
            BallColor.Yellow, BallColor.Yellow, BallColor.Yellow,
            // Block 4: final trio
            BallColor.Red,    BallColor.Green,  BallColor.Yellow,
        };

        GameObject chainGO = new GameObject("BallChain");
        BallChain ballChain = chainGO.AddComponent<BallChain>();
        ballChain.pathManager = pathManager;
        ballChain.ballSequence = level1Sequence;
        ballChain.chainSpeed = 0.8f;
        ballChain.ballDiameter = 1.0f;
        EditorUtility.SetDirty(chainGO);

        // 6. Create Shooter — centre of the arena
        GameObject shooterGO = new GameObject("Shooter");
        shooterGO.transform.position = new Vector3(0f, 0f, 0f);
        Shooter shooter = shooterGO.AddComponent<Shooter>();
        shooter.ballChain = ballChain;
        shooter.barrelLength = 1.4f;

        // Load monkey sprite
        Sprite monkeySprite = null;
        foreach (string guid in AssetDatabase.FindAssets("Monkey_Shooter t:Sprite"))
        {
            monkeySprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (monkeySprite != null) break;
        }

        if (monkeySprite != null)
        {
            GameObject monkeyGO = new GameObject("MonkeyVisual");
            monkeyGO.transform.SetParent(shooterGO.transform, false);
            SpriteRenderer monkeySR = monkeyGO.AddComponent<SpriteRenderer>();
            monkeySR.sprite = monkeySprite;
            monkeySR.sortingOrder = 5;
            monkeyGO.transform.localScale = Vector3.one * 0.3f;
            monkeyGO.transform.localPosition = Vector3.zero;
            Debug.Log("[Zuma] Monkey sprite loaded.");
        }
        else
            Debug.LogWarning("[Zuma] Monkey_Shooter.png not found as Sprite — set Texture Type to 'Sprite (2D and UI)' and re-run Setup Scene.");

        EditorUtility.SetDirty(shooterGO);

        // 7. Create GameManager
        GameObject gmGO = new GameObject("GameManager");
        GameManager gameManager = gmGO.AddComponent<GameManager>();
        gameManager.ballChain = ballChain;
        gameManager.levelIndex = 1;
        EditorUtility.SetDirty(gmGO);

        // 8. Create UI Canvas
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── HUD Panel (left side) ────────────────────────────────────────
        // Outer golden border
        GameObject borderGO = new GameObject("HUDBorder");
        borderGO.transform.SetParent(canvasGO.transform, false);
        Image borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(0.85f, 0.65f, 0.1f, 1f);
        RectTransform borderRect = borderGO.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 1f);
        borderRect.anchorMax = new Vector2(0f, 1f);
        borderRect.pivot   = new Vector2(0f, 1f);
        borderRect.anchoredPosition = new Vector2(14f, -14f);
        borderRect.sizeDelta = new Vector2(164f, 284f);

        // Inner dark panel
        GameObject panelGO = new GameObject("HUDPanel");
        panelGO.transform.SetParent(borderGO.transform, false);
        Image panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.07f, 0.03f, 0.92f);
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = new Vector2(3f,  3f);
        panelRect.offsetMax = new Vector2(-3f, -3f);

        // ── Header strip ──────────────────────────────────────────────────
        GameObject headerGO = new GameObject("HUDHeader");
        headerGO.transform.SetParent(panelGO.transform, false);
        Image headerImg = headerGO.AddComponent<Image>();
        headerImg.color = new Color(0.85f, 0.65f, 0.1f, 0.9f);
        RectTransform headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot   = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 40f);

        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(headerGO.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "ZUMA";
        titleText.fontSize = 22;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(0.15f, 0.08f, 0.02f, 1f);
        titleText.alignment = TextAlignmentOptions.Center;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero; titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = Vector2.zero; titleRect.offsetMax = Vector2.zero;

        // ── Helper: add a label + value row ──────────────────────────────
        // Returns the value TMP so UIManager can update it
        TextMeshProUGUI MakeRow(GameObject parent, string label, string value, float yOffset)
        {
            // Label
            GameObject lGO = new GameObject(label + "Label");
            lGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI lTxt = lGO.AddComponent<TextMeshProUGUI>();
            lTxt.text = label;
            lTxt.fontSize = 13;
            lTxt.fontStyle = FontStyles.Bold;
            lTxt.color = new Color(0.9f, 0.72f, 0.2f, 1f);
            lTxt.alignment = TextAlignmentOptions.Center;
            lTxt.characterSpacing = 3f;
            RectTransform lRect = lGO.GetComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0f, 1f); lRect.anchorMax = new Vector2(1f, 1f);
            lRect.pivot = new Vector2(0.5f, 1f);
            lRect.anchoredPosition = new Vector2(0f, yOffset);
            lRect.sizeDelta = new Vector2(0f, 22f);

            // Value
            GameObject vGO = new GameObject(label + "Value");
            vGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI vTxt = vGO.AddComponent<TextMeshProUGUI>();
            vTxt.text = value;
            vTxt.fontSize = 30;
            vTxt.fontStyle = FontStyles.Bold;
            vTxt.color = Color.white;
            vTxt.alignment = TextAlignmentOptions.Center;
            RectTransform vRect = vGO.GetComponent<RectTransform>();
            vRect.anchorMin = new Vector2(0f, 1f); vRect.anchorMax = new Vector2(1f, 1f);
            vRect.pivot = new Vector2(0.5f, 1f);
            vRect.anchoredPosition = new Vector2(0f, yOffset - 22f);
            vRect.sizeDelta = new Vector2(0f, 38f);
            return vTxt;
        }

        // ── Divider helper ───────────────────────────────────────────────
        void MakeDivider(GameObject parent, float yOffset)
        {
            GameObject dGO = new GameObject("Divider");
            dGO.transform.SetParent(parent.transform, false);
            Image dImg = dGO.AddComponent<Image>();
            dImg.color = new Color(0.85f, 0.65f, 0.1f, 0.5f);
            RectTransform dRect = dGO.GetComponent<RectTransform>();
            dRect.anchorMin = new Vector2(0f, 1f); dRect.anchorMax = new Vector2(1f, 1f);
            dRect.pivot = new Vector2(0.5f, 1f);
            dRect.anchoredPosition = new Vector2(0f, yOffset);
            dRect.sizeDelta = new Vector2(-16f, 2f);
        }

        // Rows: y offsets start below the 40px header
        TextMeshProUGUI scoreText    = MakeRow(panelGO, "SCORE", "0",  -50f);
        MakeDivider(panelGO, -118f);
        TextMeshProUGUI livesText    = MakeRow(panelGO, "LIVES", "3",  -128f);
        MakeDivider(panelGO, -196f);
        TextMeshProUGUI progressText = MakeRow(panelGO, "BALLS", level1Sequence.Length.ToString(), -206f);

        // End Panel (center, initially inactive)
        GameObject endPanelGO = new GameObject("EndPanel");
        endPanelGO.transform.SetParent(canvasGO.transform, false);
        Image panelImage = endPanelGO.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.85f);
        RectTransform endRect = endPanelGO.GetComponent<RectTransform>();
        endRect.anchorMin = new Vector2(0.5f, 0.5f);
        endRect.anchorMax = new Vector2(0.5f, 0.5f);
        endRect.pivot = new Vector2(0.5f, 0.5f);
        endRect.anchoredPosition = Vector2.zero;
        endRect.sizeDelta = new Vector2(400f, 240f);

        // Message Text inside EndPanel
        GameObject msgGO = new GameObject("MessageText");
        msgGO.transform.SetParent(endPanelGO.transform, false);
        TextMeshProUGUI messageText = msgGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "YOU WIN!";
        messageText.fontSize = 48;
        messageText.color = Color.white;
        messageText.alignment = TextAlignmentOptions.Center;
        RectTransform msgRect = msgGO.GetComponent<RectTransform>();
        msgRect.anchorMin = new Vector2(0f, 0.5f);
        msgRect.anchorMax = new Vector2(1f, 1f);
        msgRect.pivot = new Vector2(0.5f, 0.5f);
        msgRect.offsetMin = new Vector2(10f, 10f);
        msgRect.offsetMax = new Vector2(-10f, -10f);

        // Restart Button inside EndPanel
        GameObject btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(endPanelGO.transform, false);
        Image btnImage = btnGO.AddComponent<Image>();
        btnImage.color = new Color(0.2f, 0.6f, 0.2f, 1f);
        Button btn = btnGO.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0.3f, 0.8f, 0.3f, 1f);
        cb.pressedColor = new Color(0.1f, 0.4f, 0.1f, 1f);
        btn.colors = cb;
        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.25f, 0f);
        btnRect.anchorMax = new Vector2(0.75f, 0.45f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;

        // Button label
        GameObject btnLabelGO = new GameObject("Text");
        btnLabelGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI btnText = btnLabelGO.AddComponent<TextMeshProUGUI>();
        btnText.text = "Restart";
        btnText.fontSize = 24;
        btnText.color = Color.white;
        btnText.alignment = TextAlignmentOptions.Center;
        RectTransform btnLabelRect = btnLabelGO.GetComponent<RectTransform>();
        btnLabelRect.anchorMin = Vector2.zero;
        btnLabelRect.anchorMax = Vector2.one;
        btnLabelRect.offsetMin = Vector2.zero;
        btnLabelRect.offsetMax = Vector2.zero;

        // Add RestartButton component and wire up onClick as a PERSISTENT listener
        // (AddListener alone is not serialized and dies on scene reload)
        RestartButton restartScript = btnGO.AddComponent<RestartButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, restartScript.OnClick);

        // Menu Button inside EndPanel
        GameObject menuBtnGO = new GameObject("MenuButton");
        menuBtnGO.transform.SetParent(endPanelGO.transform, false);
        Image menuBtnImg = menuBtnGO.AddComponent<Image>();
        menuBtnImg.color = new Color(0.15f, 0.35f, 0.6f, 1f);
        Button menuBtn = menuBtnGO.AddComponent<Button>();
        ColorBlock mcb = menuBtn.colors;
        mcb.highlightedColor = new Color(0.25f, 0.5f, 0.8f, 1f);
        mcb.pressedColor     = new Color(0.08f, 0.2f, 0.4f, 1f);
        menuBtn.colors = mcb;
        RectTransform menuBtnRect = menuBtnGO.GetComponent<RectTransform>();
        menuBtnRect.anchorMin = new Vector2(0.25f, 0f);
        menuBtnRect.anchorMax = new Vector2(0.75f, 0.22f);
        menuBtnRect.pivot = new Vector2(0.5f, 0.5f);
        menuBtnRect.offsetMin = menuBtnRect.offsetMax = Vector2.zero;

        GameObject menuLblGO = new GameObject("Text");
        menuLblGO.transform.SetParent(menuBtnGO.transform, false);
        TextMeshProUGUI menuLbl = menuLblGO.AddComponent<TextMeshProUGUI>();
        menuLbl.text = "MENU"; menuLbl.fontSize = 20; menuLbl.fontStyle = FontStyles.Bold;
        menuLbl.color = Color.white; menuLbl.alignment = TextAlignmentOptions.Center;
        RectTransform menuLblRect = menuLblGO.GetComponent<RectTransform>();
        menuLblRect.anchorMin = Vector2.zero; menuLblRect.anchorMax = Vector2.one;
        menuLblRect.offsetMin = menuLblRect.offsetMax = Vector2.zero;

        // Wire menu button
        MenuButton menuScript = menuBtnGO.AddComponent<MenuButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(menuBtn.onClick, menuScript.OnClick);

        // Deactivate end panel initially
        endPanelGO.SetActive(false);

        EditorUtility.SetDirty(canvasGO);

        // 9. Create EventSystem for UI interaction
        GameObject existingES = GameObject.Find("EventSystem");
        if (existingES == null)
        {
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystemGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            EditorUtility.SetDirty(eventSystemGO);
        }

        // 10. Create UIManager on GameManager and assign references
        UIManager uiManager = gmGO.AddComponent<UIManager>();
        uiManager.scoreText    = scoreText;
        uiManager.livesText    = livesText;
        uiManager.progressText = progressText;
        uiManager.messageText  = messageText;
        uiManager.endPanel     = endPanelGO;

        gameManager.uiManager = uiManager;
        EditorUtility.SetDirty(gmGO);

        // 11. Add scene to Build Settings so SceneManager.LoadScene works at runtime
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveOpenScenes();

        // Re-fetch path after save
        string scenePath = EditorSceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(scenePath))
        {
            var existing = EditorBuildSettings.scenes;
            bool found = false;
            foreach (var s in existing)
                if (s.path == scenePath) { found = true; break; }

            if (!found)
            {
                var updated = new EditorBuildSettingsScene[existing.Length + 1];
                System.Array.Copy(existing, updated, existing.Length);
                updated[existing.Length] = new EditorBuildSettingsScene(scenePath, true);
                EditorBuildSettings.scenes = updated;
                Debug.Log("Scene added to Build Settings: " + scenePath);
            }
        }

        Debug.Log("Zuma scene setup complete!");
    }

    private static Sprite CreateEditorCircleSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size * 0.5f;
        float radius = 30f;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center + 0.5f;
                float dy = y - center + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = (dist <= radius) ? Color.white : Color.clear;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
