using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEditor.SceneManagement;

public static class MainMenuBackgroundSetup
{
    [MenuItem("Zuma/Setup Main Menu Background")]
    static void Setup()
    {
        const string texPath = "Assets/Images/MainMenuBackground.png";

        // ── 1. Import as Sprite ───────────────────────────────────────────
        TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[MainMenuBackground] File not found: " + texPath);
            return;
        }

        importer.textureType       = TextureImporterType.Sprite;
        importer.spriteImportMode  = SpriteImportMode.Single;
        importer.maxTextureSize    = 2048;
        importer.filterMode        = FilterMode.Bilinear;
        importer.mipmapEnabled     = false;
        importer.wrapMode          = TextureWrapMode.Clamp;
        AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
        if (bgSprite == null)
        {
            Debug.LogError("[MainMenuBackground] Could not load sprite after import.");
            return;
        }

        // ── 2. Find Canvas ────────────────────────────────────────────────
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[MainMenuBackground] No Canvas found in scene.");
            return;
        }

        // ── 3. Remove old background if already added ─────────────────────
        Transform old = canvas.transform.Find("BackgroundImage");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        old = canvas.transform.Find("BackgroundOverlay");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // ── 4. Full-screen background image ───────────────────────────────
        GameObject bgGO = new GameObject("BackgroundImage");
        bgGO.layer = canvas.gameObject.layer;
        bgGO.transform.SetParent(canvas.transform, false);
        bgGO.transform.SetAsFirstSibling();

        RectTransform bgRT = bgGO.AddComponent<RectTransform>();
        bgRT.anchorMin       = Vector2.zero;
        bgRT.anchorMax       = Vector2.one;
        bgRT.offsetMin       = Vector2.zero;
        bgRT.offsetMax       = Vector2.zero;

        Image bgImg          = bgGO.AddComponent<Image>();
        bgImg.sprite         = bgSprite;
        bgImg.type           = Image.Type.Simple;
        bgImg.preserveAspect = false;
        bgImg.raycastTarget  = false;

        // ── 5. Dark overlay — improves button / text readability ──────────
        GameObject overlayGO = new GameObject("BackgroundOverlay");
        overlayGO.layer = canvas.gameObject.layer;
        overlayGO.transform.SetParent(canvas.transform, false);
        overlayGO.transform.SetSiblingIndex(1);

        RectTransform ovRT = overlayGO.AddComponent<RectTransform>();
        ovRT.anchorMin      = Vector2.zero;
        ovRT.anchorMax      = Vector2.one;
        ovRT.offsetMin      = Vector2.zero;
        ovRT.offsetMax      = Vector2.zero;

        Image ovImg         = overlayGO.AddComponent<Image>();
        ovImg.color         = new Color(0f, 0f, 0f, 0.35f);
        ovImg.raycastTarget = false;

        // ── 6. Disable the old 3D quad ────────────────────────────────────
        GameObject oldQuad = GameObject.Find("Background");
        if (oldQuad != null && oldQuad.GetComponent<MeshRenderer>() != null)
        {
            oldQuad.SetActive(false);
            EditorUtility.SetDirty(oldQuad);
        }

        // ── 7. Set camera clear colour to black ───────────────────────────
        Camera cam = Object.FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = Color.black;
            EditorUtility.SetDirty(cam);
        }

        EditorUtility.SetDirty(canvas.gameObject);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("[MainMenuBackground] Done. Background image added to Canvas.");
    }
}
