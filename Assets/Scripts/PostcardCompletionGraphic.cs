using UnityEngine;
using UnityEngine.UI;

public enum PostcardMark { None, Completed, Perfect }

// Progress marks are authored Canvas children; rendering never creates UI or changes saves.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PostcardCompletionGraphic : MaskableGraphic
{
    [SerializeField] private PostcardMark mark;
    public PostcardMark Mark => mark;
    public static void Set(Transform card, PostcardMark value)
    {
        var child = card.Find("Completion Mark");
        if (child == null) return;
        var graphic = child.GetComponent<PostcardCompletionGraphic>();
        graphic.mark = value;
        graphic.raycastTarget = false;
        graphic.SetVerticesDirty();
        child.gameObject.SetActive(value != PostcardMark.None);
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (mark == PostcardMark.None) return;
        var r = rectTransform.rect;
        float unit = Mathf.Min(r.width, r.height);
        Vector2 P(Vector2 p) => r.center + p * unit;
        Color ink = new Color32(187, 79, 112, 235) * color;
        void Stroke(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * Mathf.Max(1.1f, width * unit) * .5f;
            int v = mesh.currentVertCount;
            mesh.AddVert(P(a) - n, tint, Vector2.zero); mesh.AddVert(P(a) + n, tint, Vector2.zero);
            mesh.AddVert(P(b) + n, tint, Vector2.zero); mesh.AddVert(P(b) - n, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2); mesh.AddTriangle(v, v + 2, v + 3);
        }
        void Heart(Vector2 center, float size, float tilt, bool filled)
        {
            Vector2 Point(int i)
            {
                float t = i * Mathf.PI * 2 / 64;
                float sine = Mathf.Sin(t);
                Vector2 p = new Vector2(16 * sine * sine * sine,
                    13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)) / 32;
                float a = tilt * Mathf.Deg2Rad;
                p = new Vector2(p.x * Mathf.Cos(a) - p.y * Mathf.Sin(a), p.x * Mathf.Sin(a) + p.y * Mathf.Cos(a));
                return center + p * size;
            }
            for (int i = 0; i < 64; i++)
            {
                Vector2 a = Point(i), b = Point(i + 1);
                Stroke(a, b, .022f + .006f * Mathf.Sin(i * .7f), ink);
                if (!filled) continue;
                int v = mesh.currentVertCount;
                Color wash = ink; wash.a *= .20f;
                mesh.AddVert(P(center), wash, Vector2.zero); mesh.AddVert(P(a), wash, Vector2.zero); mesh.AddVert(P(b), wash, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
            }
        }
        if (mark == PostcardMark.Completed)
        {
            Heart(new Vector2(0, .04f), .61f, -12, true);
            // A loose pen circle reads as a personal mark in a travel album.
            for (int i = 0; i < 64; i++)
            {
                Vector2 Ring(int j)
                {
                    float a = j * Mathf.PI * 2 / 64;
                    float radius = .41f + .008f * Mathf.Sin(a * 3 + .7f);
                    return new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * .86f);
                }
                Stroke(Ring(i), Ring(i + 1), .014f, ink);
            }
        }
        else
        {
            Heart(new Vector2(-.27f, .12f), .38f, 18, false);
            Heart(new Vector2(.06f, -.01f), .64f, -12, true);
            Heart(new Vector2(.35f, .26f), .29f, -22, false);
            Stroke(new Vector2(-.31f, -.35f), new Vector2(.34f, -.28f), .020f, ink);
            Stroke(new Vector2(-.18f, -.42f), new Vector2(.29f, -.37f), .013f, ink);
        }
    }
}
