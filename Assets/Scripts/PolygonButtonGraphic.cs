using UnityEngine;
using UnityEngine.UI;


[ExecuteAlways]
[RequireComponent(typeof(PolygonCollider2D))]
public class PolygonButtonGraphic : MaskableGraphic, ICanvasRaycastFilter
{
    [Tooltip("Dicke der Randlinie in Pixeln")]
    public float lineWidth = 6f;

    [Tooltip("Weicher Rand in Pixeln. 2-3 = glatte Kanten, 10-15 = sichtbares Leuchten")]
    public float feather = 3f;

    [Tooltip("Kanten, die NICHT gezeichnet werden. Kante 0 = Punkt 0 bis Punkt 1, Kante 1 = Punkt 1 bis Punkt 2, ... die letzte Kante geht zurück zu Punkt 0.")]
    public int[] hiddenEdges;

    PolygonCollider2D _poly;

    PolygonCollider2D Poly
    {
        get
        {
            if (_poly == null) _poly = GetComponent<PolygonCollider2D>();
            return _poly;
        }
    }

    // Beim Hinzufügen: ein Quadrat als Startform, das man dann im Scene-Fenster verformt
    protected override void Reset()
    {
        base.Reset();
        PolygonCollider2D p = GetComponent<PolygonCollider2D>();
        if (p != null)
        {
            p.SetPath(0, new Vector2[]
            {
                new Vector2(-100f, -100f),
                new Vector2( 100f, -100f),
                new Vector2( 100f,  100f),
                new Vector2(-100f,  100f)
            });
        }
    }

    // Im Editor ständig neu zeichnen, damit Änderungen am Polygon sofort sichtbar sind
    void Update()
    {
        if (!Application.isPlaying) SetVerticesDirty();
    }


    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        PolygonCollider2D p = Poly;
        if (p == null) return;

        float h = Mathf.Max(0.5f, lineWidth * 0.5f);
        float f = Mathf.Max(0f, feather);

        Color32 solid = color;
        Color32 clear = new Color32(solid.r, solid.g, solid.b, 0);

        for (int path = 0; path < p.pathCount; path++)
        {
            Vector2[] pts = p.GetPath(path);
            int n = pts.Length;
            if (n < 3) continue;

            int start = vh.currentVertCount;

            for (int i = 0; i < n; i++)
            {
                Vector2 prev = pts[(i + n - 1) % n];
                Vector2 cur = pts[i];
                Vector2 next = pts[(i + 1) % n];

                Vector2 d1 = (cur - prev).normalized;
                Vector2 d2 = (next - cur).normalized;
                Vector2 n1 = new Vector2(-d1.y, d1.x);
                Vector2 n2 = new Vector2(-d2.y, d2.x);

                Vector2 m = n1 + n2;
                if (m.sqrMagnitude < 0.0001f) m = n2; else m.Normalize();

                // Ecken nicht zu spitz werden lassen (Begrenzung der Gehrung)
                float scale = 1f / Mathf.Max(0.4f, Vector2.Dot(m, n2));

                Vector2 c = cur + p.offset;
                AddVert(vh, c - m * (h + f) * scale, clear);
                AddVert(vh, c - m * h * scale, solid);
                AddVert(vh, c + m * h * scale, solid);
                AddVert(vh, c + m * (h + f) * scale, clear);
            }

            // Bänder zwischen aufeinanderfolgenden Eckpunkten (3 Streifen: weich, Linie, weich)
            for (int i = 0; i < n; i++)
            {
                if (path == 0 && IsHidden(i)) continue; // versteckte Kante nicht zeichnen

                int a = start + i * 4;
                int b = start + ((i + 1) % n) * 4;
                for (int k = 0; k < 3; k++)
                {
                    vh.AddTriangle(a + k, b + k, b + k + 1);
                    vh.AddTriangle(a + k, b + k + 1, a + k + 1);
                }
            }
        }
    }

    // Prüft, ob eine Kante in der Liste "hiddenEdges" steht
    bool IsHidden(int edge)
    {
        if (hiddenEdges == null) return false;
        for (int k = 0; k < hiddenEdges.Length; k++)
        {
            if (hiddenEdges[k] == edge) return true;
        }
        return false;
    }

    static void AddVert(VertexHelper vh, Vector2 pos, Color32 col)
    {
        UIVertex v = UIVertex.simpleVert;
        v.position = pos;
        v.color = col;
        vh.AddVert(v);
    }

    // ---------- Klick nur innerhalb des Polygons ----------
    public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
    {
        PolygonCollider2D p = Poly;
        if (p == null) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, eventCamera, out Vector2 local))
            return false;

        local -= p.offset;

        for (int path = 0; path < p.pathCount; path++)
        {
            if (Inside(local, p.GetPath(path))) return true;
        }
        return false;
    }

    // Standard-Punkt-im-Polygon-Test
    static bool Inside(Vector2 pt, Vector2[] pts)
    {
        bool inside = false;
        for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
        {
            bool crosses = (pts[i].y > pt.y) != (pts[j].y > pt.y);
            if (crosses &&
                pt.x < (pts[j].x - pts[i].x) * (pt.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}