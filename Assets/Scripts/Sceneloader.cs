using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    static string currentScene;
    static string previousScene;

    // Letzte Szene
    public static string PreviousScene => previousScene;

    // Beim Play-Start leeren
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        currentScene = null;
        previousScene = null;
    }

    // Szenenwechsel merken
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        currentScene = SceneManager.GetActiveScene().name;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || scene.name == currentScene) return;
        previousScene = currentScene;
        currentScene = scene.name;
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // Zurück, sonst Ersatz
    public void LoadPrevious(string fallbackScene)
    {
        SceneManager.LoadScene(string.IsNullOrEmpty(previousScene) ? fallbackScene : previousScene);
    }
}
