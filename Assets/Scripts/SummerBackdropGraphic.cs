using UnityEngine;
using UnityEngine.UI;

// The puzzle scenes can use a landscape while secondary menus use the flat gradient.
public sealed class SummerBackdropGraphic : MaskableGraphic
{
    [SerializeField] private Texture2D scenery;
    private Texture2D sceneryOverride;

    private Texture2D ActiveScenery => sceneryOverride != null ? sceneryOverride : scenery;
    public override Texture mainTexture => ActiveScenery != null ? ActiveScenery : base.mainTexture;

    public void SetSceneryOverride(Texture2D texture)
    {
        if (sceneryOverride == texture) return;
        sceneryOverride = texture;
        SetMaterialDirty();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        if (rect.width <= 0 || rect.height <= 0) return;

        Color top = new Color32(228, 242, 243, 255);
        Color bottom = new Color32(251, 248, 239, 255);
        Vector2 min = Vector2.zero;
        Vector2 max = Vector2.zero;
        var texture = ActiveScenery;
        if (texture != null)
        {
            float textureAspect = texture.width / (float)texture.height;
            float viewAspect = rect.width / rect.height;
            var crop = new Vector2(Mathf.Min(1, viewAspect / textureAspect), Mathf.Min(1, textureAspect / viewAspect));
            min = (Vector2.one - crop) * .5f;
            max = min + crop;
            top = bottom = Color.white;
        }

        mesh.AddVert(new Vector2(rect.xMin, rect.yMin), bottom * color, min);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMin), bottom * color, new Vector2(max.x, min.y));
        mesh.AddVert(new Vector2(rect.xMax, rect.yMax), top * color, max);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMax), top * color, new Vector2(min.x, max.y));
        mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
    }
}
