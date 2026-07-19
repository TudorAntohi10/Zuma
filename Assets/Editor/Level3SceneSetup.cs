using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;

public class Level3SceneSetup : Editor
{
    [MenuItem("Zuma/Setup Level 3 Scene")]
    static void SetupScene()
    {
        // ── Ball sequence: 60 balls, all 5 colours, hardest mix ─────────────
        BallColor[] level3Sequence = new BallColor[]
        {
            // Opening: quick triplets
            BallColor.Red,    BallColor.Red,    BallColor.Red,
            BallColor.Blue,   BallColor.Blue,   BallColor.Blue,
            BallColor.Green,  BallColor.Green,  BallColor.Green,

            // Mid: pairs that need planning
            BallColor.Purple, BallColor.Purple, BallColor.Yellow,
            BallColor.Yellow, BallColor.Red,    BallColor.Red,
            BallColor.Blue,   BallColor.Green,  BallColor.Blue,
            BallColor.Green,  BallColor.Purple, BallColor.Purple,

            // Harder: singles mixed in
            BallColor.Red,    BallColor.Blue,   BallColor.Red,
            BallColor.Yellow, BallColor.Green,  BallColor.Yellow,
            BallColor.Purple, BallColor.Red,    BallColor.Blue,
            BallColor.Green,  BallColor.Purple, BallColor.Yellow,

            // Intense: all 5 colours cycling fast
            BallColor.Red,    BallColor.Blue,   BallColor.Green,
            BallColor.Purple, BallColor.Yellow, BallColor.Red,
            BallColor.Green,  BallColor.Blue,   BallColor.Purple,
            BallColor.Yellow, BallColor.Red,    BallColor.Green,

            // Final stretch: pairs again then sprint
            BallColor.Blue,   BallColor.Blue,   BallColor.Purple,
            BallColor.Purple, BallColor.Yellow, BallColor.Yellow,
            BallColor.Red,    BallColor.Green,  BallColor.Red,
            BallColor.Green,  BallColor.Blue,   BallColor.Purple,
            BallColor.Yellow, BallColor.Red,    BallColor.Blue,
            BallColor.Green,  BallColor.Purple, BallColor.Yellow,
            BallColor.Red,    BallColor.Blue,   BallColor.Green,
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
        mainCam.backgroundColor = new Color(0.05f, 0.08f, 0.03f, 1f);
        mainCam.clearFlags = CameraClearFlags.SolidColor;
        EditorUtility.SetDirty(mainCam);

        // ── Background ───────────────────────────────────────────────────
        GameObject bgGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bgGO.name = "Background";
        bgGO.transform.position = new Vector3(0f, 0f, 10f);
        Object.DestroyImmediate(bgGO.GetComponent<MeshCollider>());

        Renderer bgRend = bgGO.GetComponent<Renderer>();
        Material bgMat = new Material(Shader.Find("Sprites/Default"));
        bgRend.material = bgMat;

        Texture2D bgTex = null;
        foreach (string guid in AssetDatabase.FindAssets("background_level3 t:Texture2D"))
        {
            bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
            if (bgTex != null) break;
        }
        if (bgTex == null)
        {
            foreach (string guid in AssetDatabase.FindAssets("background_level3 t:Sprite"))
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
            Debug.Log("[Zuma L3] Background loaded: " + bgTex.name);
        }
        else
        {
            bgMat.color = new Color(0.05f, 0.1f, 0.04f, 1f);
            bgGO.transform.localScale = new Vector3(30f, 20f, 1f);
            Debug.LogWarning("[Zuma L3] background_level3 texture not found. " +
                "Save your image as background_level3 in Assets and re-run Setup Level 3 Scene.");
        }
        EditorUtility.SetDirty(bgGO);

        // ── PathManager ───────────────────────────────────────────────────
        GameObject pathGO;
        PathManager pathManager;
        if (existingPM != null)
        {
            pathGO = existingPathRoot;
            pathManager = existingPM;
            Debug.Log("[Zuma L3] PathManager preserved.");
        }
        else
        {
            pathGO = new GameObject("PathManager");
            pathManager = pathGO.AddComponent<PathManager>();
            // Spiral path — outer oval then inner oval, ends at circular hole (right side)
            // Adjust these waypoints with the yellow dots in the Scene view
            pathManager.waypoints = new Vector2[]
            {
                new Vector2( 13f,   5f),   // entry off-screen right
                new Vector2(  9f,   6.5f), // outer top-right
                new Vector2(  0f,   7f),   // outer top
                new Vector2( -8f,   6f),   // outer top-left
                new Vector2(-11f,   0f),   // outer left
                new Vector2( -8f,  -5.5f), // outer bottom-left
                new Vector2(  0f,  -6.5f), // outer bottom
                new Vector2(  8f,  -5f),   // outer bottom-right
                new Vector2( 11f,  -1f),   // outer right lower
                new Vector2(  9f,   2f),   // transition to inner
                new Vector2(  6f,   4.5f), // inner top-right
                new Vector2(  0f,   4.5f), // inner top
                new Vector2( -6f,   0f),   // inner left
                new Vector2(  0f,  -3.5f), // inner bottom
                new Vector2(  5f,  -1f),   // inner bottom-right
                new Vector2(  5f,   0.5f), // skull — circular hole
            };
            pathManager.RebuildSpline();
            Debug.Log("[Zuma L3] Default spiral waypoints set — adjust in Scene view.");
        }
        EditorUtility.SetDirty(pathGO);

        // ── BallChain ─────────────────────────────────────────────────────
        GameObject chainGO = new GameObject("BallChain");
        BallChain ballChain = chainGO.AddComponent<BallChain>();
        ballChain.pathManager  = pathManager;
        ballChain.ballSequence = level3Sequence;
        ballChain.chainSpeed             = 1.05f;
        ballChain.ballDiameter           = 1.0f;
        ballChain.insertPushesForward    = true;
        ballChain.prePlacedBalls         = 20;
        ballChain.prePlacedStartDistance = 5f;
        EditorUtility.SetDirty(chainGO);

        // ── Shooter ───────────────────────────────────────────────────────
        GameObject shooterGO = new GameObject("Shooter");
        shooterGO.transform.position = new Vector3(0f, 0f, 0f);
        Shooter shooter = shooterGO.AddComponent<Shooter>();
        shooter.ballChain   = ballChain;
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
            SpriteRenderer sr = monkeyGO.AddComponent<SpriteRenderer>();
            sr.sprite = monkeySprite;
            sr.sortingOrder = 5;
            monkeyGO.transform.localScale = Vector3.one * 0.3f;
        }
        EditorUtility.SetDirty(shooterGO);

        // ── GameManager ───────────────────────────────────────────────────
        GameObject gmGO = new GameObject("GameManager");
        GameManager gameManager = gmGO.AddComponent<GameManager>();
        gameManager.ballChain = ballChain;
        gameManager.levelIndex = 3;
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

        GameObject borderGO = new GameObject("HUDBorder");
        borderGO.transform.SetParent(canvasGO.transform, false);
        borderGO.AddComponent<Image>().color = new Color(0.85f, 0.65f, 0.1f, 1f);
        RectTransform borderRect = borderGO.GetComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 1f); borderRect.anchorMax = new Vector2(0f, 1f);
        borderRect.pivot = new Vector2(0f, 1f);
        borderRect.anchoredPosition = new Vector2(14f, -14f);
        borderRect.sizeDelta = new Vector2(164f, 284f);

        GameObject panelGO = new GameObject("HUDPanel");
        panelGO.transform.SetParent(borderGO.transform, false);
        panelGO.AddComponent<Image>().color = new Color(0.10f, 0.07f, 0.03f, 0.92f);
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = new Vector2(3f, 3f); panelRect.offsetMax = new Vector2(-3f, -3f);

        GameObject headerGO = new GameObject("HUDHeader");
        headerGO.transform.SetParent(panelGO.transform, false);
        headerGO.AddComponent<Image>().color = new Color(0.85f, 0.65f, 0.1f, 0.9f);
        RectTransform headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f); headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero; headerRect.sizeDelta = new Vector2(0f, 40f);

        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(headerGO.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "ZUMA"; titleText.fontSize = 22; titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(0.15f, 0.08f, 0.02f, 1f);
        titleText.alignment = TextAlignmentOptions.Center;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero; titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;

        TextMeshProUGUI MakeRow(GameObject parent, string lbl, string val, float y)
        {
            GameObject lGO = new GameObject(lbl + "Label");
            lGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI lTxt = lGO.AddComponent<TextMeshProUGUI>();
            lTxt.text = lbl; lTxt.fontSize = 13; lTxt.fontStyle = FontStyles.Bold;
            lTxt.color = new Color(0.9f, 0.72f, 0.2f, 1f);
            lTxt.alignment = TextAlignmentOptions.Center; lTxt.characterSpacing = 3f;
            RectTransform lR = lGO.GetComponent<RectTransform>();
            lR.anchorMin = new Vector2(0f, 1f); lR.anchorMax = new Vector2(1f, 1f);
            lR.pivot = new Vector2(0.5f, 1f); lR.anchoredPosition = new Vector2(0f, y);
            lR.sizeDelta = new Vector2(0f, 22f);

            GameObject vGO = new GameObject(lbl + "Value");
            vGO.transform.SetParent(parent.transform, false);
            TextMeshProUGUI vTxt = vGO.AddComponent<TextMeshProUGUI>();
            vTxt.text = val; vTxt.fontSize = 30; vTxt.fontStyle = FontStyles.Bold;
            vTxt.color = Color.white; vTxt.alignment = TextAlignmentOptions.Center;
            RectTransform vR = vGO.GetComponent<RectTransform>();
            vR.anchorMin = new Vector2(0f, 1f); vR.anchorMax = new Vector2(1f, 1f);
            vR.pivot = new Vector2(0.5f, 1f); vR.anchoredPosition = new Vector2(0f, y - 22f);
            vR.sizeDelta = new Vector2(0f, 38f);
            return vTxt;
        }

        void MakeDivider(GameObject parent, float y)
        {
            GameObject dGO = new GameObject("Divider");
            dGO.transform.SetParent(parent.transform, false);
            dGO.AddComponent<Image>().color = new Color(0.85f, 0.65f, 0.1f, 0.5f);
            RectTransform dR = dGO.GetComponent<RectTransform>();
            dR.anchorMin = new Vector2(0f, 1f); dR.anchorMax = new Vector2(1f, 1f);
            dR.pivot = new Vector2(0.5f, 1f); dR.anchoredPosition = new Vector2(0f, y);
            dR.sizeDelta = new Vector2(-16f, 2f);
        }

        TextMeshProUGUI scoreText    = MakeRow(panelGO, "SCORE", "0", -50f);
        MakeDivider(panelGO, -118f);
        TextMeshProUGUI livesText    = MakeRow(panelGO, "LIVES", "3", -128f);
        MakeDivider(panelGO, -196f);
        TextMeshProUGUI progressText = MakeRow(panelGO, "BALLS", level3Sequence.Length.ToString(), -206f);

        GameObject endPanelGO = new GameObject("EndPanel");
        endPanelGO.transform.SetParent(canvasGO.transform, false);
        endPanelGO.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        RectTransform endRect = endPanelGO.GetComponent<RectTransform>();
        endRect.anchorMin = new Vector2(0.5f, 0.5f); endRect.anchorMax = new Vector2(0.5f, 0.5f);
        endRect.pivot = new Vector2(0.5f, 0.5f);
        endRect.anchoredPosition = Vector2.zero; endRect.sizeDelta = new Vector2(400f, 240f);

        GameObject msgGO = new GameObject("MessageText");
        msgGO.transform.SetParent(endPanelGO.transform, false);
        TextMeshProUGUI messageText = msgGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "YOU WIN!"; messageText.fontSize = 48;
        messageText.color = Color.white; messageText.alignment = TextAlignmentOptions.Center;
        RectTransform msgRect = msgGO.GetComponent<RectTransform>();
        msgRect.anchorMin = new Vector2(0f, 0.5f); msgRect.anchorMax = new Vector2(1f, 1f);
        msgRect.pivot = new Vector2(0.5f, 0.5f);
        msgRect.offsetMin = new Vector2(10f, 10f); msgRect.offsetMax = new Vector2(-10f, -10f);

        GameObject btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(endPanelGO.transform, false);
        btnGO.AddComponent<Image>().color = new Color(0.2f, 0.6f, 0.2f, 1f);
        Button btn = btnGO.AddComponent<Button>();
        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.25f, 0f); btnRect.anchorMax = new Vector2(0.75f, 0.45f);
        btnRect.pivot = new Vector2(0.5f, 0.5f); btnRect.offsetMin = btnRect.offsetMax = Vector2.zero;
        GameObject btnLblGO = new GameObject("Text");
        btnLblGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI btnTxt = btnLblGO.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "Restart"; btnTxt.fontSize = 24; btnTxt.color = Color.white;
        btnTxt.alignment = TextAlignmentOptions.Center;
        RectTransform btnLR = btnLblGO.GetComponent<RectTransform>();
        btnLR.anchorMin = Vector2.zero; btnLR.anchorMax = Vector2.one;
        btnLR.offsetMin = btnLR.offsetMax = Vector2.zero;
        RestartButton restartScript = btnGO.AddComponent<RestartButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, restartScript.OnClick);

        GameObject menuBtnGO = new GameObject("MenuButton");
        menuBtnGO.transform.SetParent(endPanelGO.transform, false);
        menuBtnGO.AddComponent<Image>().color = new Color(0.15f, 0.35f, 0.6f, 1f);
        Button menuBtn = menuBtnGO.AddComponent<Button>();
        RectTransform mBtnRect = menuBtnGO.GetComponent<RectTransform>();
        mBtnRect.anchorMin = new Vector2(0.25f, 0f); mBtnRect.anchorMax = new Vector2(0.75f, 0.22f);
        mBtnRect.pivot = new Vector2(0.5f, 0.5f); mBtnRect.offsetMin = mBtnRect.offsetMax = Vector2.zero;
        GameObject mLblGO = new GameObject("Text");
        mLblGO.transform.SetParent(menuBtnGO.transform, false);
        TextMeshProUGUI mLbl = mLblGO.AddComponent<TextMeshProUGUI>();
        mLbl.text = "MENU"; mLbl.fontSize = 20; mLbl.fontStyle = FontStyles.Bold;
        mLbl.color = Color.white; mLbl.alignment = TextAlignmentOptions.Center;
        RectTransform mLR = mLblGO.GetComponent<RectTransform>();
        mLR.anchorMin = Vector2.zero; mLR.anchorMax = Vector2.one;
        mLR.offsetMin = mLR.offsetMax = Vector2.zero;
        MenuButton menuScript = menuBtnGO.AddComponent<MenuButton>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(menuBtn.onClick, menuScript.OnClick);

        endPanelGO.SetActive(false);
        EditorUtility.SetDirty(canvasGO);

        if (GameObject.Find("EventSystem") == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        UIManager uiManager = gmGO.AddComponent<UIManager>();
        uiManager.scoreText    = scoreText;
        uiManager.livesText    = livesText;
        uiManager.progressText = progressText;
        uiManager.messageText  = messageText;
        uiManager.endPanel     = endPanelGO;
        gameManager.uiManager  = uiManager;
        EditorUtility.SetDirty(gmGO);

        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveOpenScenes();

        string scenePath = EditorSceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(scenePath))
        {
            var existing = EditorBuildSettings.scenes;
            bool found = false;
            foreach (var s in existing) if (s.path == scenePath) { found = true; break; }
            if (!found)
            {
                var updated = new EditorBuildSettingsScene[existing.Length + 1];
                System.Array.Copy(existing, updated, existing.Length);
                updated[existing.Length] = new EditorBuildSettingsScene(scenePath, true);
                EditorBuildSettings.scenes = updated;
            }
        }

        Debug.Log("[Zuma] Level 3 setup complete! 60 balls, spiral path.");
    }
}
