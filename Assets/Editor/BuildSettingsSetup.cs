using UnityEditor;

public class BuildSettingsSetup
{
    [MenuItem("Zuma/Fix Build Settings")]
    static void FixBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Level1.unity",   true),
            new EditorBuildSettingsScene("Assets/Level2.unity",   true),
            new EditorBuildSettingsScene("Assets/Level3.unity",   true),
        };

        EditorUtility.DisplayDialog("Build Settings", "Scenes registered:\n0 - MainMenu\n1 - Level1\n2 - Level2\n3 - Level3", "OK");
    }
}
