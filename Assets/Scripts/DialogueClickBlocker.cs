using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class DialogueClickBlocker : MonoBehaviour
{
    [Tooltip("An = Hintergrund-Buttons sind während des Dialogs gesperrt | Aus = Hintergrund bleibt klickbar")]
    public bool blockBackgroundClicks = true;

    [Tooltip("Optional: Startet diesen Yarn-Node beim Laden der Szene automatisch (leer lassen = kein Auto-Start)")]
    public string autoStartNode;

    [Tooltip("An = Auto Start Node läuft nur beim ersten Betreten der Szene | Aus = läuft jedes Mal")]
    public bool playOnlyOnce = true;

    DialogueRunner runner;
    GameObject blocker;

    void Start()
    {
        runner = GetComponent<DialogueRunner>();
        if (runner == null) runner = FindFirstObjectByType<DialogueRunner>();
        if (runner == null) return;

        if (blockBackgroundClicks)
        {
            var canvas = runner.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                if (canvas.sortingOrder < 500) canvas.sortingOrder = 500;

                if (canvas.GetComponent<GraphicRaycaster>() == null)
                    canvas.gameObject.AddComponent<GraphicRaycaster>();

                blocker = new GameObject("BackgroundClickBlocker", typeof(RectTransform), typeof(Image));
                blocker.transform.SetParent(canvas.transform, false);
                blocker.transform.SetAsFirstSibling();

                var rt = (RectTransform)blocker.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;

                var img = blocker.GetComponent<Image>();
                img.color = Color.clear;
                img.raycastTarget = true;

                blocker.SetActive(false);
            }
        }

        if (!string.IsNullOrWhiteSpace(autoStartNode))
        {
            string flag = "played:" + autoStartNode;
            if (!playOnlyOnce || !GameState.Has(flag))
            {
                if (playOnlyOnce) GameState.Set(flag);
                runner.StartDialogue(autoStartNode);
            }
        }
    }

    void Update()
    {
        if (blocker != null && runner != null)
            blocker.SetActive(blockBackgroundClicks && runner.IsDialogueRunning);
    }
}