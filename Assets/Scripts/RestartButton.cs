using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartButton : MonoBehaviour
{
    public void OnClick()
    {
        // Load by name — works both in-editor and in builds
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
