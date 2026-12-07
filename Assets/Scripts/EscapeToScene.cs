using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class EscapeToScene : MonoBehaviour
{
    public string sceneName = "Room";
    [Tooltip("An = zurück zur letzten Szene (sceneName nur als Ersatz)")]
    public bool backToPrevious;

    void Update()
    {
        if (!EscPressed()) return;
        if (MapPanel.IsOpen)
            MapPanel.Instance.Close();
        else if (InventoryUI.IsOpen)
            InventoryUI.Instance.Close();
        else if (backToPrevious && !string.IsNullOrEmpty(SceneLoader.PreviousScene))
            SceneManager.LoadScene(SceneLoader.PreviousScene);
        else
            SceneManager.LoadScene(sceneName);
    }

    static bool EscPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}