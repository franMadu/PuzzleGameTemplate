using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class PuzzleTutorialGuideGraphic : MaskableGraphic
{
    private static readonly Color32 Shadow = new Color32(23, 24, 31, 245);
    private static readonly Color32 Target = new Color32(255, 213, 91, 255);
    private static readonly Color32 Region = new Color32(135, 222, 255, 255);
    private static readonly Color32 Done = new Color32(129, 233, 176, 255);
    private int phase = -1;
    private int source = -1;
    private int destination;
    private bool complete;

    public void ShowMove(int currentPhase, int from, int to)
    {
        phase = currentPhase;
        source = from;
        destination = to;
        SetVerticesDirty();
    }

    public void FinishPhase(bool puzzleSolved)
    {
        source = -1;
        complete = puzzleSolved;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (phase < 0 || complete) return;

        float unit = rectTransform.rect.width / 3;
        float line = unit * .035f;
        int nextPhase = source >= 0 ? phase : phase + 1;
        if (nextPhase > 1) Frame(mesh, Area(0, 2, line), line, Done);
        if (nextPhase > 2) Frame(mesh, Area(3, 6, line), line, Done);
        if (source < 0) return;

        switch (phase)
        {
            case 1: Frame(mesh, Area(0, 2, line), line, Region); break;
            case 2: Frame(mesh, Area(3, 6, line), line, Region); break;
            case 3: Frame(mesh, Area(4, 8, line), line, Region); break;
        }

        Rect tile = Area(source, source, line * 2.45f);
        Rect hole = Area(destination, destination, line * 2.45f);
        Frame(mesh, tile, line * 1.45f, Target);
        Corners(mesh, hole, line, unit * .19f);
        Vector2 direction = (hole.center - tile.center).normalized;
        Vector2 start = tile.center + direction * unit * .15f;
        Vector2 tip = hole.center - direction * unit * .16f;
        Arrow(mesh, start, tip, unit, line * 2.05f, Shadow);
        Arrow(mesh, start, tip, unit, line * 1.25f, Target);
    }

    private Rect Area(int topLeft, int bottomRight, float inset)
    {
        var board = rectTransform.rect;
        float dx = board.width / 3;
        float dy = board.height / 3;
        return Rect.MinMaxRect(board.xMin + topLeft % 3 * dx + inset,
            board.yMax - (bottomRight / 3 + 1) * dy + inset,
            board.xMin + (bottomRight % 3 + 1) * dx - inset,
            board.yMax - topLeft / 3 * dy - inset);
    }

    private static void Frame(VertexHelper mesh, Rect rect, float line, Color32 color)
    {
        Stroke(mesh, rect.min, new Vector2(rect.xMax, rect.yMin), line, color);
        Stroke(mesh, rect.min, new Vector2(rect.xMin, rect.yMax), line, color);
        Stroke(mesh, rect.max, new Vector2(rect.xMin, rect.yMax), line, color);
        Stroke(mesh, rect.max, new Vector2(rect.xMax, rect.yMin), line, color);
    }

    private static void Corners(VertexHelper mesh, Rect rect, float line, float length)
    {
        Corner(mesh, rect.min, Vector2.one, line, length);
        Corner(mesh, rect.max, -Vector2.one, line, length);
        Corner(mesh, new Vector2(rect.xMin, rect.yMax), new Vector2(1, -1), line, length);
        Corner(mesh, new Vector2(rect.xMax, rect.yMin), new Vector2(-1, 1), line, length);
    }

    private static void Corner(VertexHelper mesh, Vector2 point, Vector2 toward, float line, float length)
    {
        Stroke(mesh, point, point + Vector2.right * toward.x * length, line, Color.white);
        Stroke(mesh, point, point + Vector2.up * toward.y * length, line, Color.white);
    }

    private static void Arrow(VertexHelper mesh, Vector2 start, Vector2 tip, float unit, float line, Color32 color)
    {
        Vector2 direction = (tip - start).normalized;
        Vector2 back = tip - direction * unit * .22f;
        Vector2 wing = Vector2.Perpendicular(direction) * unit * .13f;
        Segment(mesh, start, tip, line, color);
        Segment(mesh, back + wing, tip, line, color);
        Segment(mesh, back - wing, tip, line, color);
    }

    private static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float line, Color32 color)
    {
        Segment(mesh, start, end, line * 1.8f, Shadow);
        Segment(mesh, start, end, line, color);
    }

    private static void Segment(VertexHelper mesh, Vector2 start, Vector2 end, float line, Color32 color)
    {
        Vector2 direction = (end - start).normalized;
        Vector2 cap = direction * (line * .5f);
        Vector2 side = Vector2.Perpendicular(cap);
        int index = mesh.currentVertCount;
        mesh.AddVert(start - cap + side, color, Vector2.zero);
        mesh.AddVert(start - cap - side, color, Vector2.zero);
        mesh.AddVert(end + cap - side, color, Vector2.zero);
        mesh.AddVert(end + cap + side, color, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
