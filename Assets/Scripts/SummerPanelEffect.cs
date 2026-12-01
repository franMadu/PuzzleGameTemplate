using UnityEngine;
using UnityEngine.UI;

// Rounded Canvas geometry keeps authored Images and their existing Button references intact.
[RequireComponent(typeof(Image))]
public sealed class SummerPanelEffect : BaseMeshEffect
{
    [SerializeField, Min(0)] private float radius = 20;
    public float Radius { get => radius; set { radius = value; graphic.SetVerticesDirty(); } }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        var rect = graphic.rectTransform.rect;
        if (rect.width <= 0 || rect.height <= 0) return;
        mesh.Clear();
        Color tint = graphic.color;
        Color edge = Color.Lerp(tint, PuzzleUI.Ink, .12f); edge.a = tint.a;
        Rounded(mesh, rect, radius, edge, edge);
        rect = new Rect(rect.x + 1.5f, rect.y + 1.5f, Mathf.Max(0, rect.width - 3), Mathf.Max(0, rect.height - 3));
        Color top = Color.Lerp(tint, Color.white, .07f); top.a = tint.a;
        Rounded(mesh, rect, Mathf.Max(0, radius - 1.5f), tint, top);
    }

    public static void Rounded(VertexHelper mesh, Rect rect, float radius, Color bottom, Color top)
    {
        radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * .5f);
        int start = mesh.currentVertCount;
        void Vertex(Vector2 point) => mesh.AddVert(point, Color.Lerp(bottom, top,
            Mathf.InverseLerp(rect.yMin, rect.yMax, point.y)), Vector2.zero);
        Vertex(rect.center);
        const int steps = 8;
        for (int corner = 0; corner < 4; corner++)
        {
            var center = new Vector2(corner == 0 || corner == 3 ? rect.xMin + radius : rect.xMax - radius,
                corner < 2 ? rect.yMin + radius : rect.yMax - radius);
            for (int step = 0; step <= steps; step++)
            {
                float angle = (180 + corner * 90 + step * 90f / steps) * Mathf.Deg2Rad;
                Vertex(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }
        const int count = 4 * (steps + 1);
        for (int i = 0; i < count; i++) mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % count);
    }
}
