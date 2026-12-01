using UnityEngine;
using UnityEngine.UI;

// Draw navigation arrows without relying on font glyphs.
public sealed class PageArrowGraphic : MaskableGraphic
{
    [SerializeField] private bool right;
    public bool Right { get => right; set { right = value; SetVerticesDirty(); } }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        float scale = Mathf.Min(rect.width, rect.height);
        Vector2 Point(float x, float y) => rect.center + new Vector2(right ? x : -x, y) * scale;
        var points = new[] { Point(-.25f, .36f), Point(-.09f, .48f), Point(.35f, 0),
            Point(-.09f, -.48f), Point(-.25f, -.36f), Point(.08f, 0) };
        foreach (var point in points) mesh.AddVert(point, color, Vector2.zero);
        mesh.AddTriangle(0, 1, 5); mesh.AddTriangle(1, 2, 5);
        mesh.AddTriangle(2, 3, 5); mesh.AddTriangle(3, 4, 5);
    }
}
