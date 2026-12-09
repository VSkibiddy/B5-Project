using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Zucker-Leiste oben rechts. Der Wert ist static und bleibt über alle Szenen erhalten.
/// Baut ihre UI selbst und erscheint automatisch in jeder Szene (außer "Tod").
/// Liegt sie schon im Canvas-Prefab, wird keine zweite erzeugt.
/// </summary>
public class ZuckerBar : MonoBehaviour
{
    const string StartScene = "Krankenhaus";    // hier 100 %
    const string LowScene = "Schlafzimmer";     // hier einmalig Startwert unten
    const string DeathScene = "Tod";

    [Header("Verbrauch")]
    [Tooltip("So viel Prozent gehen ...")]
    public float drainPercent = 5f;
    [Tooltip("... alle so viele Sekunden verloren (120 = zwei Minuten)")]
    public float drainSeconds = 120f;

    [Header("Werte")]
    [Tooltip("Startwert beim ersten Betreten von Schlafzimmer")]
    public float lowValue = 20f;
    [Tooltip("Unter diesem Wert blinkt die Leiste rot")]
    public float warnPercent = 20f;
    [Tooltip("Dieses Item füllt die Leiste beim Einsammeln auf")]
    public string refillItemName = "Zucker";
    public float refillPercent = 40f;

    [Header("Aussehen")]
    public Vector2 size = new Vector2(320f, 40f);
    [Tooltip("Abstand vom Rand oben rechts")]
    public Vector2 margin = new Vector2(30f, 30f);
    public float border = 4f;
    [Tooltip("Linie alle so viel Prozent")]
    public float lineEveryPercent = 20f;
    public float lineWidth = 2f;
    public Color lineColor = new Color(0.85f, 0.85f, 0.85f, 0.6f);
    public Color backgroundColor = new Color(0.08f, 0.08f, 0.08f, 0.85f);
    public Color fillColor = new Color(0.35f, 0.8f, 0.45f, 1f);
    public Color warnColor = new Color(0.9f, 0.1f, 0.1f, 1f);
    public Color warnDimColor = new Color(0.35f, 0.04f, 0.04f, 1f);
    [Tooltip("Blinken pro Sekunde")]
    public float blinkSpeed = 2.5f;
    [Tooltip("Liegt über Flashlight (50), unter Dialog (500)")]
    public int sortingOrder = 80;
    [Tooltip("Abdunkeln beim Tod, in Sekunden")]
    public float fadeSeconds = 1.5f;

    // Static = über Szenen hinweg
    static float value = 100f;
    static bool lowApplied;
    static bool dead;
    static readonly HashSet<ItemData> eaten = new HashSet<ItemData>();

    RectTransform fill;
    Image fillImage;
    Image fadeImage;
    GameObject fadeObject;
    RectTransform inner;
    readonly List<RectTransform> lines = new List<RectTransform>();
    readonly List<float> linePercents = new List<float>();

    // Beim Play-Start zurücksetzen
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        value = 100f;
        lowApplied = false;
        dead = false;
        eaten.Clear();
    }

    // Automatisch in jede Szene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureBar(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureBar(scene);

    static void EnsureBar(Scene scene)
    {
        if (scene.name == DeathScene) return;
        if (FindAnyObjectByType<ZuckerBar>() != null) return;

        var go = new GameObject("ZuckerBar", typeof(RectTransform));
        go.AddComponent<ZuckerBar>();
    }

    void Awake()
    {
        string scene = gameObject.scene.name;

        if (scene == StartScene)
        {
            value = 100f;
            lowApplied = false;
            dead = false;
        }
        else if (scene == LowScene && !lowApplied)
        {
            value = lowValue;
            lowApplied = true;
        }

        Build();
    }

    void OnEnable() => InventoryData.OnChanged += OnInventoryChanged;
    void OnDisable() => InventoryData.OnChanged -= OnInventoryChanged;

    // Item aufgenommen
    void OnInventoryChanged()
    {
        foreach (var item in InventoryData.Items)
        {
            if (item != null && item.itemName == refillItemName && eaten.Add(item))
                value = Mathf.Min(100f, value + refillPercent);
        }
    }

    void Update()
    {
        if (dead) return;

        value = Mathf.Max(0f, value - drainPercent / drainSeconds * Time.deltaTime);
        UpdateVisual();

        if (value <= 0f) StartCoroutine(Die());
    }

    void LateUpdate() => SnapLines();

    // Linien auf Pixel
    void SnapLines()
    {
        var canvas = inner != null ? inner.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        var root = canvas.rootCanvas;
        float s = root.scaleFactor;
        if (s <= 0f) return;

        var c = new Vector3[4];
        inner.GetWorldCorners(c);
        float left = c[0].x;
        float width = c[2].x - c[0].x;
        float w = Mathf.Max(1f, Mathf.Round(lineWidth * s));

        for (int i = 0; i < lines.Count; i++)
        {
            float edge = Mathf.Round(left + width * linePercents[i] / 100f - w / 2f);
            float centerWorld = edge + w / 2f;
            lines[i].sizeDelta = new Vector2(w / s, 0f);
            var pos = lines[i].position;
            lines[i].position = new Vector3(centerWorld, pos.y, pos.z);
        }
    }

    void UpdateVisual()
    {
        fill.anchorMax = new Vector2(value / 100f, 1f);

        if (value < warnPercent)
        {
            bool on = Mathf.Repeat(Time.unscaledTime * blinkSpeed, 1f) < 0.5f;
            fillImage.color = on ? warnColor : warnDimColor;
        }
        else
        {
            fillImage.color = fillColor;
        }
    }

    // Tod: abdunkeln, Szene laden
    IEnumerator Die()
    {
        dead = true;
        fadeObject.SetActive(true);

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fadeSeconds)
        {
            fadeImage.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        fadeImage.color = Color.black;

        SceneManager.LoadScene(DeathScene);
    }

    // UI selbst bauen
    void Build()
    {
        var rt = (RectTransform)transform;

        if (GetComponentInParent<Canvas>() == null)
        {
            // Eigenes Canvas, wenn keins da ist
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            Stretch(rt);
        }

        // Leiste, oben rechts
        var bar = NewRect("Bar", rt);
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1f, 1f);
        bar.sizeDelta = size;
        bar.anchoredPosition = new Vector2(-margin.x, -margin.y);

        var barCanvas = bar.gameObject.AddComponent<Canvas>();
        barCanvas.overrideSorting = true;
        barCanvas.sortingOrder = sortingOrder;

        var bg = bar.gameObject.AddComponent<Image>();
        bg.color = backgroundColor;
        bg.raycastTarget = false;

        inner = NewRect("Inner", bar);
        Stretch(inner);
        inner.offsetMin = new Vector2(border, border);
        inner.offsetMax = new Vector2(-border, -border);

        fill = NewRect("Fill", inner);
        Stretch(fill);
        fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = fillColor;
        fillImage.raycastTarget = false;

        // Linien alle 20 %
        for (float p = lineEveryPercent; p < 100f && lineEveryPercent > 0f; p += lineEveryPercent)
        {
            var line = NewRect("Line " + p, inner);
            // Auf ganze Pixel runden
            line.anchorMin = new Vector2(0f, 0f);
            line.anchorMax = new Vector2(0f, 1f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(lineWidth, 0f);
            line.anchoredPosition = new Vector2(Mathf.Round((size.x - 2f * border) * p / 100f), 0f);
            var lineImage = line.gameObject.AddComponent<Image>();
            lineImage.color = lineColor;
            lineImage.raycastTarget = false;
            lines.Add(line);
            linePercents.Add(p);
        }

        // Abdunkeln, erst beim Tod aktiv
        var fadeRect = NewRect("Fade", rt);
        Stretch(fadeRect);
        fadeObject = fadeRect.gameObject;
        var fadeCanvas = fadeObject.AddComponent<Canvas>();
        fadeCanvas.overrideSorting = true;
        fadeCanvas.sortingOrder = 1000;
        fadeObject.AddComponent<GraphicRaycaster>();
        fadeImage = fadeObject.AddComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        fadeObject.SetActive(false);

        UpdateVisual();
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
