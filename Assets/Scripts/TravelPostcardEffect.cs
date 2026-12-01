using UnityEngine;
using UnityEngine.UI;

public enum TravelPaperLayout { Paper, Landscape, Portrait, Photograph, Challenge }

[RequireComponent(typeof(Image))]
public sealed class TravelPostcardEffect : BaseMeshEffect
{
    [SerializeField] private TravelPaperLayout layout;
    public TravelPaperLayout Layout { get => layout; set { layout = value; graphic.SetVerticesDirty(); } }
    public static Rect PhotoBounds(bool challenge) => Rect.MinMaxRect(.13f, challenge ? .365f : .24f, .87f, challenge ? .945f : .94f);
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        Rect r = graphic.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        Color C(byte red, byte green, byte blue, byte alpha = 255) => (Color)new Color32(red, green, blue, alpha) * graphic.color;
        void Quad(float x0, float y0, float x1, float y1, Color low, Color high)
        {
            Vector2 P(float x, float y) => new Vector2(r.xMin + r.width * x, r.yMin + r.height * y);
            int v = mesh.currentVertCount;
            mesh.AddVert(P(x0, y0), low, Vector2.zero); mesh.AddVert(P(x0, y1), high, Vector2.zero);
            mesh.AddVert(P(x1, y1), high, Vector2.zero); mesh.AddVert(P(x1, y0), low, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2); mesh.AddTriangle(v, v + 2, v + 3);
        }
        void FilmFrame(float bottom, float top)
        {
            Quad(.035f, bottom, .965f, top, C(37, 32, 30), C(69, 58, 50));
            Quad(.12f, bottom + .012f, .88f, top - .012f, C(18, 21, 23), C(25, 27, 28));
            float railHeight = (top - bottom) * r.height;
            int holes = Mathf.Max(3, Mathf.FloorToInt(railHeight / (r.width * .085f)));
            float pitch = railHeight / holes;
            float holeHeight = Mathf.Min(r.width * .038f, pitch * .52f);
            for (int i = 0; i < holes; i++)
            {
                float y = r.yMin + bottom * r.height + (i + .5f) * pitch - holeHeight / 2;
                foreach (float x in new[] { .055f, .90f })
                {
                    var hole = new Rect(r.xMin + x * r.width, y, r.width * .045f, holeHeight);
                    SummerPanelEffect.Rounded(mesh, hole, r.width * .008f, C(236, 219, 190), C(255, 248, 230));
                }
            }
        }
        float px = 1 / r.width, py = 1 / r.height;
        Quad(0, -3 * py, 1, 1 - 3 * py, C(67, 46, 53, 35), C(67, 46, 53, 35));
        Quad(0, 0, 1, 1, C(212, 192, 166), C(237, 219, 190));
        Quad(px, 2 * py, 1 - px, 1 - py, C(248, 238, 218), C(255, 250, 239));
        for (int i = 0; i < 16; i++)
        {
            float y = .03f + i * .06f;
            Quad(.01f, y, .99f, y + .4f * py, C(130, 96, 79, 7), C(130, 96, 79, 7));
        }
        if (layout == TravelPaperLayout.Landscape)
        {
            Quad(.025f - px, .08f - py, .37f + px, .92f + py, C(209, 194, 172), C(229, 213, 187));
            Quad(.39f, .10f, .39f + px, .9f, C(153, 117, 121, 55), C(153, 117, 121, 55));
            Quad(.42f, .43f, .78f, .43f + py, C(148, 110, 116, 35), C(148, 110, 116, 35));
        }
        else if (layout == TravelPaperLayout.Challenge)
        {
            FilmFrame(.34f, .975f);
            Quad(.06f, .245f, .70f, .245f + py, C(148, 110, 116, 35), C(148, 110, 116, 35));
        }
        else if (layout == TravelPaperLayout.Portrait)
        {
            Quad(.035f - px, .46f - py, .965f + px, .965f + py, C(209, 194, 172), C(229, 213, 187));
            Quad(.06f, .285f, .70f, .285f + py, C(148, 110, 116, 35), C(148, 110, 116, 35));
        }
        else if (layout == TravelPaperLayout.Photograph)
            FilmFrame(.21f, .97f);
        // Corner pen strokes echo the main postcard without competing with progress marks.
        Quad(.018f, .025f, .065f, .025f + py, C(159, 126, 127, 80), C(159, 126, 127, 80));
    }
}
