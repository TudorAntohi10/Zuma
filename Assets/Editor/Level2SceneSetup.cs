using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;

public class Level2SceneSetup : Editor
{
    [MenuItem("Zuma/Setup Level 2 Scene")]
    static void SetupScene()
    {
        // ── Ball sequence: 45 balls, all 5 colours ───────────────────────
        BallColor[] level2Sequence = new BallColor[]
        {
            // Block 1: one triplet of every colour (easy opening)
            BallColor.Red,    BallColor.Red,    BallColor.Red,
            BallColor.Blue,   BallColor.Blue,   BallColor.Blue,
            BallColor.Purple, BallColor.Purple, BallColor.Purple,
            BallColor.Green,  BallColor.Green,  BallColor.Green,
            BallColor.Yellow, BallColor.Yellow, BallColor.Yellow,

            // Block 2: alternating pairs – need to plan ahead
            BallColor.Red,    BallColor.Red,    BallColor.Blue,
            BallColor.Blue,   BallColor.Green,  BallColor.Green,
            BallColor.Purple, BallColor.Purple, BallColor.Yellow,
            BallColor.Yellow, BallColor.Red,    BallColor.Blue,
            BallColor.Green,  BallColor.Purple, BallColor.Yellow,

            // Block 3: scattered mix – hardest section
            BallColor.Red,    BallColor.Blue,   BallColor.Purple,
            BallColor.Green,  BallColor.Yellow, BallColor.Red,
            BallColor.Blue,   BallColor.Green,  BallColor.Purple,
            BallColor.Yellow, BallColor.Red,    BallColor.Blue,
            BallColor.Green,  BallColor.Purple, BallColor.Yellow,
        };

        // ── Preserve existing PathManager ────────────────────────────────
        PathManager existingPM = Object.FindFirstObjectByType<PathManager>();
        GameObject existingPathRoot = null;
        if (existingPM != null)
        {
            existingPathRoot = existingPM.gameObject;
            while (existingPathRoot.transform.parent != null)
                existingPathRoot = existingPathRoot.transform.parent.gameObject;
        }

        // Clear scene except camera and PathManager
        GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        foreach (GameObject go in allObjects)
        {
            if (go == null) continue;
            if (go.transform.parent != null) continue;
            if (go.GetComponent<Camera>() != null) continue;
            if (go == existingPathRoot) continue;
            Object.DestroyImmediate(go);
        }

        // ── Camera ───────────────────────────────────────────────────────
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
        mainCam.backgroundColor = new Color(0.05f, 0.08f, 0.05f, 1f);
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        EditorUtility.SetDirty(mainCam);

        // ── Background ───────────────────────────────────────────────────
        // Save the image the user provided as Assets/Sprites/background_level2.png,
        // then re-run this setup to apply it.
        GameObject bgGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bgGO.name = "Background";
        bgGO.transform.position = new Vector3(0f, 0f, 10f);
        Object.DestroyImmediate(bgGO.GetComponent<MeshCollider>());

        Renderer bgRend = bgGO.GetComponent<Renderer>();
        Material bgMat = new Material(Shader.Find("Sprites/Default"));
        bgRend.material = bgMat;

        Texture2D bgTex = null;
        foreach (string guid in AssetDatabase.FindAssets("background_level2 t:Texture2D"))
        {
            bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
            if (bgTex != null) break;
        }
        if (bgTex == null)
        {
            foreach (string guid in AssetDatabase.FindAssets("background_level2 t:Sprite"))
            {
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (spr != null) { bgTex = spr.texture; break; }
            }
        }

        if (bgTex != null)
        {
            bgMat.mainTexture = bgTex;
            float camH = mainCam.orthographicSize * 2f;
            float camW = camH * (16f / 9f);
            float imgAspect = (float)bgTex.width / bgTex.height;
            float scaleX = Mathf.Max(camW, camH * imgAspect);
            bgGO.transform.localScale = new Vector3(scaleX, camH, 1f);
            Debug.Log("[Zuma L2] Background loaded: " + bgTex.name);
        }
        else
        {
            bgMat.color = new Color(0.08f, 0.12f, 0.06f, 1f);
            bgGO.transform.localScale = new Vector3(30f, 20f, 1f);
            Debug.LogWarning("[Zuma L2] background_level2 texture not found. " +
                "Save your image as Assets/Sprites/background_level2.png and re-run Setup Level 2 Scene.");
        }
        EditorUtility.SetDirty(bgGO);

        // ── Path – triangular spiral matching the Mayan ruins image ──────
        GameObject pathGO;
        PathManager pathManager;
        if (existingPM != null)
        {
            pathGO = existingPathRoot;
            pathManager = existingPM;
            Debug.Log("[Zuma L2] PathManager preserved.");
        }
        else
        {
            pathGO = new GameObject("PathManager");
            pathManager = pathGO.AddComponent<PathManager>();
            Debug.Log("[Zuma L2] PathManager created — add waypoints in the Scene view.");
        }
        EditorUtility.SetDirty(pathGO);

        // ── BallChain ─────────────────────────────────────────────────────
        GameObject chainGO = new GameObject("BallChain");
        BallChain ballChain = chainGO.AddComponent<BallChain>();
        ballChain.pathManager = pathManager;
        ballChain.ballSequence = level2Sequence;
        ballChain.chainSpeed = 0.9f;      // slightly faster than Level 1
        ballChain.ballDiameter = 1.0f;
        EditorUtility.SetDirty(chainGO);

        // ── Shooter ───────────────────────────────────────────────────────
        GameObject shooterGO = new GameObject("Shooter");
        shooterGO.transform.position = new Vector3(0f, -1f, 0f);
        Shooter shooter = shooterGO.AddComponent<Shooter>();
        shooter.ballChain = ballChain;
        shooter.barrelLength = 1.4f;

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
        }
        EditorUtility.SetDirty(shooterGO);

        // ── GameManager ───────────────────────────────────────────────────
        GameObject gmGO = new GameObject("GameManager");
        GameManager gameManager = gmGO.AddComponent<GameManager>();
        gameManager.ballChain = ballChain;
        gameManager.levelIndex = 2;
        EditorUtility.SetDirty(gmGO);

        // ── UI Canvas ─────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // HUD border + panel
        GameObject borderGO = new GameObject("HUDBorder");
        borderGO.transform.SetParent(canvasGO.transform, false);
        Image borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(0.85f, 0.65f, 0.1f, 1f);
        RectTransform borderRect = borderGO.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 1f);
        borderRect.anchorMax = new Vector2(0f, 1f);
        borderRect.pivot = new Vector2(0f, 1f);
        borderRect.anchoredPosition = new Vector2(14f, -14f);
        borderRect.sizeDelta = new Vector2(164f, 284f);

        GameObject panelGO = new GameObject("HUDPanel");
        panelGO.transform.SetParent(borderGO.transform, false);
        Image panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0.10f, 0.07f, 0.03f, 0.92f);
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = new Vector2(3f, 3f);
        panelRect.offsetMax = new Vector2(-3f, -3f);

        // Header
        GameObject headerGO = new GameObject("HUDHeader");
        headerGO.transform.SetParent(panelGO.transform, false);
        Image headerImg = headerGO.AddComponent<Image>();
        headerImg.color = new Color(0.85f, 0.65f, 0.1f, 0.9f);
        RectTransform headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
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

        // Row helper
        TextMeshProUGUI MakeRow(GameObject parent, string label, string value, float yOffset)
        {
            GameObject lGO = new GameObject(label + "Label");
            lGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI lTxt = lGO.AddComponent<TextMeshProUGUI>();
            lTxt.text = label; lTxt.fontSize = 13; lTxt.fontStyle = FontStyles.Bold;
            lTxt.color = new Color(0.9f, 0.72f, 0.2f, 1f);
            lTxt.alignment = TextAlignmentOptions.Center;
            lTxt.characterSpacing = 3f;
            RectTransform lRect = lGO.GetComponent<RectTransform>();
            lRect.anchorMin = new Vector2(0f, 1f); lRect.anchorMax = new Vector2(1f, 1f);
            lRect.pivot = new Vector2(0.5f, 1f);
            lRect.anchoredPosition = new Vector2(0f, yOffset);
            lRect.sizeDelta = new Vector2(0f, 22f);

            GameObject vGO = new GameObject(label + "Value");
            vGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI vTxt = vGO.AddComponent<TextMeshProUGUI>();
            vTxt.text = value; vTxt.fontSize = 30; vTxt.fontStyle = FontStyles.Bold;
            vTxt.color = Color.white;
            vTxt.alignment = TextAlignmentOptions.Center;
            RectTransform vRect = vGO.GetComponent<RectTransform>();
            vRect.anchorMin = new Vector2(0f, 1f); vRect.anchorMax = new Vector2(1f, 1f);
            vRect.pivot = new Vector2(0.5f, 1f);
            vRect.anchoredPosition = new Vector2(0f, yOffset - 22f);
            vRect.sizeDelta = new Vector2(0f, 38f);
            return vTxt;
        }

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

        TextMeshProUGUI scoreText    = MakeRow(panelGO, "SCORE", "0", -50f);
        MakeDivider(panelGO, -118f);
        TextMeshProUGUI livesText    = MakeRow(panelGO, "LIVES", "3", -128f);
        MakeDivider(panelGO, -196f);
        TextMeshProUGUI progressText = MakeRow(panelGO, "BALLS", level2Sequence.Length.ToString(), -206f);

        // End panel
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

        GameObject msgGO = new GameObject("MessageText");
        msgGO.transform.SetParent(endPanelGO.transform, false);
        TextMeshProUGUI messageText = msgGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "YOU WIN!"; messageText.fontSize = 48;
        messageText.color = Color.white;
        messageText.alignment = TextAlignmentOptions.Center;
        RectTransform msgRect = msgGO.GetComponent<RectTransform>();
        msgRect.anchorMin = new Vector2(0f, 0.5f); msgRect.anchorMax = new Vector2(1f, 1f);
        msgRect.pivot = new Vector2(0.5f, 0.5f);
        msgRect.offsetMin = new Vector2(10f, 10f); msgRect.offsetMax = new Vector2(-10f, -10f);

        // Restart button
        GameObject btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(endPanelGO.transform, false);
        btnGO.AddComponent<Image>().color = new Color(0.2f, 0.6f, 0.2f, 1f);
        Button btn = btnGO.AddComponent<Button>();
        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.25f, 0f); btnRect.anchorMax = new Vector2(0.75f, 0.45f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.offsetMin = btnRect.offsetMax = Vector2.zero;

        GameObject btnLblGO = new GameObject("Text");
        btnLblGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI btnTxt = btnLblGO.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "Restart"; btnTxt.fontSize = 24; btnTxt.color = Color.white;
        btnTxt.alignment = TextAlignmentOptions.Center;
        RectTransform btnLblRect = btnLblGO.GetComponent<RectTransform>();
        btnLblRect.anchorMin = Vector2.zero; btnLblRect.anchorMax = Vector2.one;
        btnLblRect.offsetMin = btnLblRect.offsetMax = Vector2.zero;

        RestartButton restartScript = btnGO.AddComponent<RestartButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, restartScript.OnClick);

        // Menu button
        GameObject menuBtnGO = new GameObject("MenuButton");
        menuBtnGO.transform.SetParent(endPanelGO.transform, false);
        menuBtnGO.AddComponent<Image>().color = new Color(0.15f, 0.35f, 0.6f, 1f);
        Button menuBtn = menuBtnGO.AddComponent<Button>();
        RectTransform menuBtnRect = menuBtnGO.GetComponent<RectTransform>();
        menuBtnRect.anchorMin = new Vector2(0.25f, 0f); menuBtnRect.anchorMax = new Vector2(0.75f, 0.22f);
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

        MenuButton menuScript = menuBtnGO.AddComponent<MenuButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(menuBtn.onClick, menuScript.OnClick);

        endPanelGO.SetActive(false);
        EditorUtility.SetDirty(canvasGO);

        // EventSystem
        if (GameObject.Find("EventSystem") == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Wire UIManager
        UIManager uiManager = gmGO.AddComponent<UIManager>();
        uiManager.scoreText    = scoreText;
        uiManager.livesText    = livesText;
        uiManager.progressText = progressText;
        uiManager.messageText  = messageText;
        uiManager.endPanel     = endPanelGO;
        gameManager.uiManager  = uiManager;
        EditorUtility.SetDirty(gmGO);

        // Add Level2 scene to Build Settings
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveOpenScenes();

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
            }
        }

        Debug.Log("[Zuma] Level 2 scene setup complete! 45 balls, triangular path.");
    }
}
