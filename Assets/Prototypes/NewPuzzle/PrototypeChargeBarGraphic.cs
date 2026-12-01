using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // A continuous, rounded UI mesh; no texture import or material is needed.
    public sealed class PrototypeChargeBarGraphic : MaskableGraphic
    {
        [SerializeField, Range(0, 8)] private float chargedSections;
        [SerializeField, Range(0, 8)] private int availableSections = 8;

        public void SetCharge(float sections, int capacity)
        {
            capacity = Mathf.Clamp(capacity, 0, TimeChargeMeter.TotalSections);
            sections = Mathf.Clamp(sections, 0, capacity);
            if (Mathf.Approximately(chargedSections, sections) && availableSections == capacity) return;
            chargedSections = sections;
            availableSections = capacity;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect outer = rectTransform.rect;
            if (outer.width <= 6 || outer.height <= 6) return;
            AddCapsule(mesh, outer, 0, new Color(0.23f, 0.28f, 0.38f), false);
            Rect track = new Rect(outer.x + 2, outer.y + 2, outer.width - 4, outer.height - 4);
            AddCapsule(mesh, track, 0, new Color(0.035f, 0.045f, 0.075f), false);
            if (availableSections == 0) return;

            float sectionWidth = track.width / TimeChargeMeter.TotalSections;
            float availableWidth = sectionWidth * availableSections;
            Rect available = new Rect(track.x, track.y, availableWidth, track.height);
            // The remaining track quietly previews the same cold-to-hot spectrum.
            AddCapsule(mesh, available, availableWidth, new Color(0.18f, 0.18f, 0.18f), true);
            float fillWidth = Mathf.Clamp(chargedSections, 0, availableSections) * sectionWidth;
            if (fillWidth > 0.01f)
                AddCapsule(mesh, new Rect(track.x, track.y, fillWidth, track.height),
                    availableWidth, Color.white, true);

            // Fine ticks retain the eight-section mechanic without breaking the bar into boxes.
            for (int i = 1; i < TimeChargeMeter.TotalSections; i++)
            {
                float x = track.x + sectionWidth * i;
                AddQuad(mesh, new Rect(x - 0.5f, track.y + 2, 1, 4), new Color(1, 1, 1, 0.28f));
            }
            if (availableSections < TimeChargeMeter.TotalSections)
            {
                float boundary = track.x + availableWidth;
                AddQuad(mesh, new Rect(boundary, track.y + 3, 1, track.height - 6), new Color(0.55f, 0.6f, 0.7f, 0.5f));
                for (float x = boundary + 10; x < track.xMax - 8; x += 14)
                    AddSlash(mesh, x, track.center.y, Mathf.Min(5, track.height * 0.25f));
            }
        }

        private static Color Temperature(float t)
        {
            // Ice blue -> electric blue -> cyan -> gold -> orange -> intense red.
            t = Mathf.Clamp01(t) * 5;
            int stop = Mathf.Min(4, Mathf.FloorToInt(t));
            return Color.Lerp(Stop(stop), Stop(stop + 1), t - stop);
        }

        private static Color Stop(int index)
        {
            switch (index)
            {
                case 0: return new Color(0.65f, 0.93f, 1);
                case 1: return new Color(0.12f, 0.5f, 1);
                case 2: return new Color(0.16f, 0.88f, 0.91f);
                case 3: return new Color(1, 0.86f, 0.25f);
                case 4: return new Color(1, 0.37f, 0.08f);
                default: return new Color(1, 0.015f, 0.065f);
            }
        }

        private void AddCapsule(VertexHelper mesh, Rect rect, float gradientWidth, Color tint, bool gradient)
        {
            const int steps = 192;
            float radius = Mathf.Min(rect.height, rect.width) * 0.5f;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float offset = rect.width * i / steps;
                float cap = offset < radius ? radius - offset : Mathf.Max(0, offset - (rect.width - radius));
                float half = Mathf.Sqrt(Mathf.Max(0, radius * radius - cap * cap));
                // On thin fills, use the full central height and round only the end caps.
                half += rect.height * 0.5f - radius;
                Color shade = gradient ? Temperature(offset / Mathf.Max(0.01f, gradientWidth)) * tint : tint;
                shade.a = color.a;
                Color top = gradient ? Color.Lerp(shade, new Color(tint.r, tint.g, tint.b, color.a), 0.12f) : shade;
                mesh.AddVert(new Vector2(rect.x + offset, rect.center.y - half), shade, Vector2.zero);
                mesh.AddVert(new Vector2(rect.x + offset, rect.center.y + half), top, Vector2.zero);
                if (i == steps) continue;
                int vertex = first + i * 2;
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
                mesh.AddTriangle(vertex + 1, vertex + 3, vertex + 2);
            }
        }

        private static void AddQuad(VertexHelper mesh, Rect rect, Color tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(rect.xMin, rect.yMin), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static void AddSlash(VertexHelper mesh, float x, float y, float halfHeight)
        {
            int first = mesh.currentVertCount;
            Color tint = new Color(0.5f, 0.56f, 0.67f, 0.22f);
            mesh.AddVert(new Vector2(x - 3, y - halfHeight), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x + 2, y + halfHeight), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x + 3, y + halfHeight), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x - 2, y - halfHeight), tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
