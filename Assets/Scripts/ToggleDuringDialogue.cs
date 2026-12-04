using UnityEngine;
using Yarn.Unity;

public class ToggleDuringDialogue : MonoBehaviour
{
    public DialogueRunner runner;
    public GameObject target;

    void Update()
    {
        if (runner == null || target == null) return;

        bool running = runner.IsDialogueRunning;
        if (target.activeSelf != running)
            target.SetActive(running);
    }
}