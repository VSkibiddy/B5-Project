using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

public class SimpleFade : MonoBehaviour
{
    public Image blackScreen;
    public bool fadeInOnStart; // Nur in "Schlafzimmer" anhaken
    static SimpleFade instance;

    void Awake() => instance = this;

    void Start()
    {
        blackScreen.raycastTarget = false;
        blackScreen.color = new Color(0, 0, 0, fadeInOnStart ? 1 : 0);
        if (fadeInOnStart) StartCoroutine(Fade(1, 0));
    }

    [YarnCommand("fade_load")]
    public static IEnumerator LoadScene(string sceneName)
    {
        yield return instance.StartCoroutine(instance.Fade(0, 1));
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < 1f; t += Time.deltaTime)
        {
            blackScreen.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t));
            yield return null;
        }
        blackScreen.color = new Color(0, 0, 0, to);
    }
}