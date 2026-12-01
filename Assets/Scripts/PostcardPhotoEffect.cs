using UnityEngine;
using UnityEngine.UI;

// Crop the photograph to its frame without stretching it when the Canvas resizes.
[RequireComponent(typeof(RawImage))]
public sealed class PostcardPhotoEffect : BaseMeshEffect
{
    public override void ModifyMesh(VertexHelper mesh)
    {
        var image = (RawImage)graphic;
        if (!IsActive() || image.texture == null) return;
        var rect = image.rectTransform.rect;
        if (rect.width <= 0 || rect.height <= 0) return;
        float sourceAspect = image.texture.width / (float)image.texture.height;
        float frameAspect = rect.width / rect.height;
        float width = Mathf.Min(1, frameAspect / sourceAspect);
        float height = Mathf.Min(1, sourceAspect / frameAspect);
        var vertex = new UIVertex();
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.uv0 = new Vector4((1 - width) * .5f + vertex.uv0.x * width,
                (1 - height) * .5f + vertex.uv0.y * height, 0, 0);
            mesh.SetUIVertex(vertex, i);
        }
    }
}
