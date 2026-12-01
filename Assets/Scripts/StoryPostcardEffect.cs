using UnityEngine;
using UnityEngine.UI;

// Paper, postal details and the action share the same normalized layout.
[RequireComponent(typeof(Image))]
public sealed class StoryPostcardEffect : BaseMeshEffect
{
    [SerializeField] private bool actionSurface;
    public bool ActionSurface { get => actionSurface; set { actionSurface = value; graphic.SetVerticesDirty(); } }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        Rect r = graphic.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        Color C(byte red, byte green, byte blue, byte alpha = 255) =>
            (Color)new Color32(red, green, blue, alpha) * graphic.color;
        Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width, r.yMin + y * r.height);
        void Quad(float x0, float y0, float x1, float y1, Color bottom, Color top)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(P(x0, y0), bottom, Vector2.zero); mesh.AddVert(P(x0, y1), top, Vector2.zero);
            mesh.AddVert(P(x1, y1), top, Vector2.zero); mesh.AddVert(P(x1, y0), bottom, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        void Line(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * width * .5f;
            int start = mesh.currentVertCount;
            mesh.AddVert(a - n, tint, Vector2.zero); mesh.AddVert(a + n, tint, Vector2.zero);
            mesh.AddVert(b + n, tint, Vector2.zero); mesh.AddVert(b - n, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        if (actionSurface)
        {
            Quad(.49f, .065f, .94f, .265f, C(88, 49, 80), C(123, 75, 105));
            Quad(.49f, .26f, .94f, .265f, C(190, 139, 163), C(190, 139, 163));
            return;
        }
        Quad(0, -.018f, 1, .985f, C(39, 23, 31, 32), C(39, 23, 31, 32));
        Quad(0, 0, 1, 1, C(219, 200, 172), C(238, 221, 194));
        Quad(.003f, .007f, .997f, .993f, C(250, 241, 222), C(255, 250, 238));
        Quad(.039f, .089f, .434f, .926f, C(216, 202, 181), C(239, 225, 203));
        Line(P(.46f, .08f), P(.46f, .92f), 1, C(149, 113, 111, 65));
        // Restrained paper fibres and ruled correspondence lines.
        for (int i = 0; i < 27; i++)
        {
            float y = .025f + i * .035f;
            Line(P(.01f, y), P(.99f, y + .001f), .45f, C(147, 112, 81, 7));
        }
        for (int i = 0; i < 2; i++)
            Line(P(.5f, .45f - i * .08f), P(.93f, .45f - i * .08f), .7f, C(127, 91, 106, 35));
        // Perforated stamp: a small sea-green sun over waves, without gold ornament.
        Quad(.855f, .765f, .95f, .94f, C(199, 220, 208), C(220, 232, 214));
        for (int i = 0; i < 8; i++)
        {
            float x = .855f + i * .095f / 7;
            Line(P(x, .765f), P(x, .775f), 1.8f, C(255, 250, 238));
            Line(P(x, .93f), P(x, .94f), 1.8f, C(255, 250, 238));
        }
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.PI * 2 / 24, b = (i + 1) * Mathf.PI * 2 / 24;
            Vector2 Sun(float angle) => P(.9025f, .87f) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r.height * .026f;
            Line(Sun(a), Sun(b), 1.3f, C(89, 126, 117));
        }
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 16; i++)
            {
                Vector2 Wave(int step) => P(.872f + step * .061f / 16,
                    .803f + row * .022f + Mathf.Sin(step * Mathf.PI / 8) * .006f);
                Line(Wave(i), Wave(i + 1), .8f, C(89, 126, 117));
            }
    }
}
