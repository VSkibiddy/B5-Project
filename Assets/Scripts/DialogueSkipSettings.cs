using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public class DialogueSkipSettings : DialoguePresenterBase
{
    [Serializable]
    public class NodeSetting
    {
        [Tooltip("Titel der Yarn-Node, z. B. Schlafzimmer1")]
        public string nodeName;

        [Tooltip("An = Spieler darf skippen | Aus = Skippen gesperrt")]
        public bool skippable = true;

        [Tooltip("An = Zeilen laufen automatisch weiter")]
        public bool autoAdvance = false;

        [Tooltip("Sekunden bis zur nächsten Zeile (nur mit Auto Advance)")]
        public float autoAdvanceDelay = 3f;
    }

    [Tooltip("Zeilen-Anzeige des Dialogs")]
    public LinePresenter linePresenter;

    [Tooltip("Weiter-Button des Dialogs")]
    public Button continueButton;

    [Tooltip("LineAdvancerInput.KeyCodes (Leertaste/Esc)")]
    public Behaviour keyInput;

    [Tooltip("Einstellungen pro Node. Nodes die hier fehlen, bleiben unverändert (skippbar, Standard-Auto-Advance)")]
    public NodeSetting[] nodes;

    bool defaultsSaved;
    bool defaultAuto;
    float defaultDelay;
    bool locked;

    // Sperre erzwingen
    void LateUpdate()
    {
        if (!locked) return;
        if (continueButton != null)
        {
            continueButton.interactable = false;
            continueButton.enabled = false;
        }
        if (keyInput != null) keyInput.enabled = false;
    }

    // Node betreten
    public override YarnTask OnNodeEnter(string node, CancellationToken token = default)
    {
        if (!defaultsSaved && linePresenter != null)
        {
            defaultAuto = linePresenter.autoAdvance;
            defaultDelay = linePresenter.autoAdvanceDelay;
            defaultsSaved = true;
        }

        Apply(Find(node));
        return YarnTask.CompletedTask;
    }

    // Dialog Ende
    public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
    {
        Apply(null);
        return YarnTask.CompletedTask;
    }

    NodeSetting Find(string node)
    {
        if (nodes == null) return null;
        foreach (var n in nodes)
            if (n.nodeName == node) return n;
        return null;
    }

    // Einstellung anwenden
    void Apply(NodeSetting s)
    {
        bool skippable = s == null || s.skippable;
        locked = !skippable;

        if (linePresenter != null && defaultsSaved)
        {
            linePresenter.autoAdvance = s != null ? s.autoAdvance : defaultAuto;
            linePresenter.autoAdvanceDelay = s != null ? s.autoAdvanceDelay : defaultDelay;
        }

        if (continueButton != null) continueButton.interactable = skippable;
        if (keyInput != null) keyInput.enabled = skippable;
    }
}
