using UnityEngine;
using UnityEngine.UI;

// A font-independent question mark stays visible when the shared font atlas is rebuilt.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class GalleryQuestionGraphic : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float unit = Mathf.Min(rect.width, rect.height) * .78f;
        if (unit <= 0) return;
        Vector2 P(Vector2 point) => rect.center + point * unit;
        void Disc(Vector2 center, float radius)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector2 Point(int j) => P(center) + new Vector2(Mathf.Cos(j * Mathf.PI / 8), Mathf.Sin(j * Mathf.PI / 8)) * radius * unit;
                int v = mesh.currentVertCount;
                mesh.AddVert(P(center), color, Vector2.zero); mesh.AddVert(Point(i), color, Vector2.zero); mesh.AddVert(Point(i + 1), color, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
            }
        }
        void Stroke(Vector2 a, Vector2 b)
        {
            Vector2 normal = new Vector2(a.y - b.y, b.x - a.x).normalized * unit * .031f;
            int v = mesh.currentVertCount;
            mesh.AddVert(P(a) - normal, color, Vector2.zero); mesh.AddVert(P(a) + normal, color, Vector2.zero);
            mesh.AddVert(P(b) + normal, color, Vector2.zero); mesh.AddVert(P(b) - normal, color, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2); mesh.AddTriangle(v, v + 2, v + 3);
            Disc(b, .031f);
        }
        void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Vector2 previous = a;
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20f, s = 1 - t;
                Vector2 next = s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
                Stroke(previous, next); previous = next;
            }
        }
        Disc(new Vector2(-.18f, .15f), .031f);
        Curve(new Vector2(-.18f, .15f), new Vector2(-.18f, .43f), new Vector2(.20f, .43f), new Vector2(.20f, .15f));
        Curve(new Vector2(.20f, .15f), new Vector2(.20f, .02f), new Vector2(0, .025f), new Vector2(0, -.12f));
        Stroke(new Vector2(0, -.12f), new Vector2(0, -.16f));
        Disc(new Vector2(0, -.31f), .039f);
    }
}
