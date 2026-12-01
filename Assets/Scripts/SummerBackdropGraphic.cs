using UnityEngine;
using UnityEngine.UI;

// Quiet background for secondary menus; the main menu displays the player's wallpaper directly.
public sealed class SummerBackdropGraphic : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        Color top = new Color32(228, 242, 243, 255);
        Color bottom = new Color32(251, 248, 239, 255);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMin), bottom * color, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMin), bottom * color, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMax, rect.yMax), top * color, Vector2.zero);
        mesh.AddVert(new Vector2(rect.xMin, rect.yMax), top * color, Vector2.zero);
        mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
    }

}
