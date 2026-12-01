using UnityEngine;
using UnityEngine.UI;

public sealed class TitleCoverShadowGraphic : RawImage
{
    private Vector2 groundProjection;
    private float groundSlope;
    private float groundHeightAtLeft;

    public void SetGroundProjection(Vector2 projection, Vector2 firstFoot, Vector2 lastFoot)
    {
        groundProjection = projection;
        float distance = lastFoot.x - firstFoot.x;
        groundSlope = Mathf.Approximately(distance, 0) ? 0 : (lastFoot.y - firstFoot.y) / distance;
        groundHeightAtLeft = firstFoot.y - firstFoot.x * groundSlope;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        base.OnPopulateMesh(mesh);
        var rect = GetPixelAdjustedRect();
        UIVertex vertex = default;
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            // The shoes can touch the painted ground at different depths.
            float sole = rect.yMin + rect.height * (groundHeightAtLeft + vertex.uv0.x * groundSlope);
            var point = vertex.position;
            float aboveGround = point.y - sole;
            vertex.position = new Vector2(point.x + aboveGround * groundProjection.x, sole + aboveGround * groundProjection.y);
            mesh.SetUIVertex(vertex, i);
        }
    }
}
