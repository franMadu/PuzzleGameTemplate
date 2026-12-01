using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // A native UI mesh keeps the comic outline and tail crisp at every canvas scale.
    public sealed class PrototypeSpeechBubbleGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect outer = rectTransform.rect;
            Color ink = new Color(0.12f, 0.09f, 0.16f, color.a);
            AddRoundedRect(mesh, outer, 24, ink);
            AddTail(mesh, outer, 0, ink);
            Rect inner = new Rect(outer.x + 3, outer.y + 3, outer.width - 6, outer.height - 6);
            AddRoundedRect(mesh, inner, 21, color);
            AddTail(mesh, outer, 4, color);
        }

        private static void AddRoundedRect(VertexHelper mesh, Rect rect, float radius, Color tint)
        {
            radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            int first = mesh.currentVertCount;
            mesh.AddVert(rect.center, tint, Vector2.zero);
            const int steps = 8;
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMin + radius : rect.xMax - radius,
                    corner < 2 ? rect.yMin + radius : rect.yMax - radius);
                for (int step = 0; step <= steps; step++)
                {
                    float angle = (180 + corner * 90 + step * 90f / steps) * Mathf.Deg2Rad;
                    mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
                }
            }
            const int vertices = 4 * (steps + 1);
            for (int i = 0; i < vertices; i++)
                mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % vertices);
        }

        private static void AddTail(VertexHelper mesh, Rect rect, float inset, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(rect.xMin + rect.width * 0.58f + inset, rect.yMin + 5), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin + rect.width * 0.67f, rect.yMin - 24 + inset * 1.5f), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin + rect.width * 0.74f - inset, rect.yMin + 5), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }
    }
}
