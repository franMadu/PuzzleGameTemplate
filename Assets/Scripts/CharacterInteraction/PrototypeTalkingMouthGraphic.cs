using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // Sample only the mouth of an existing expression, leaving the portrait and pose intact.
    public sealed class PrototypeTalkingMouthGraphic : MaskableGraphic
    {
        [SerializeField] private Image portrait;
        [SerializeField] private PrototypeCharacterJiggle deformation;
        [SerializeField] private Texture2D openMouthTexture;
        [Tooltip("Pixel rectangle in the source texture, measured from the bottom left.")]
        [SerializeField] private Rect sourcePixels = new Rect(585, 824, 100, 100);
        [Tooltip("Rectangle within the cropped portrait sprite, measured from the bottom left.")]
        [SerializeField] private Rect targetRegion = new Rect(383f / 781, 819f / 1254, 100f / 781, 100f / 1254);
        [SerializeField] private Vector2 maskCenter = new Vector2(0.47f, 0.55f);
        [SerializeField] private Vector2 maskRadius = new Vector2(0.38f, 0.35f);
        [SerializeField, Range(0.05f, 0.5f)] private float maskFeather = 0.2f;
        private bool mouthOpen;
        public bool IsMouthOpen => mouthOpen;
        public override Texture mainTexture => openMouthTexture != null ? openMouthTexture : base.mainTexture;

        public void Configure(Texture2D texture, Rect source, Rect target, Vector2 center, Vector2 radius, float feather)
        {
            mouthOpen = false;
            openMouthTexture = texture;
            sourcePixels = source;
            targetRegion = target;
            maskCenter = center;
            maskRadius = radius;
            maskFeather = feather;
            SetAllDirty();
        }

        public void SetMouthOpen(bool open)
        {
            if (mouthOpen == open) return;
            mouthOpen = open;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            // Rebuild after the portrait's springs advance, keeping the patch on its face.
            if (mouthOpen) SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            mouthOpen = false;
            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!mouthOpen || portrait == null || portrait.sprite == null || openMouthTexture == null) return;
            Rect rect = portrait.GetPixelAdjustedRect();
            if (portrait.preserveAspect)
            {
                float spriteAspect = portrait.sprite.rect.width / portrait.sprite.rect.height;
                if (spriteAspect > rect.width / rect.height)
                {
                    float height = rect.width / spriteAspect;
                    rect.y += (rect.height - height) * portrait.rectTransform.pivot.y;
                    rect.height = height;
                }
                else
                {
                    float width = rect.height * spriteAspect;
                    rect.x += (rect.width - width) * portrait.rectTransform.pivot.x;
                    rect.width = width;
                }
            }
            const int steps = 16;
            for (int y = 0; y <= steps; y++)
            for (int x = 0; x <= steps; x++)
            {
                float u = (float)x / steps, v = (float)y / steps;
                Vector2 point = targetRegion.position + Vector2.Scale(new Vector2(u, v), targetRegion.size);
                Vector2 local = deformation != null ? deformation.DeformPoint(point, rect.size) : Vector2.Scale(point, rect.size);
                // The child stretches over the portrait, sharing its local coordinate system.
                Vector3 world = portrait.rectTransform.TransformPoint(new Vector3(rect.x + local.x, rect.y + local.y));
                Vector3 position = rectTransform.InverseTransformPoint(world);
                float distance = new Vector2((u - maskCenter.x) / Mathf.Max(0.001f, maskRadius.x),
                    (v - maskCenter.y) / Mathf.Max(0.001f, maskRadius.y)).magnitude;
                Color tint = color;
                tint.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - maskFeather, 1, distance));
                Vector2 uv = new Vector2((sourcePixels.x + u * sourcePixels.width) / openMouthTexture.width,
                    (sourcePixels.y + v * sourcePixels.height) / openMouthTexture.height);
                mesh.AddVert(position, tint, uv);
                if (x == steps || y == steps) continue;
                int index = y * (steps + 1) + x;
                mesh.AddTriangle(index, index + steps + 1, index + 1);
                mesh.AddTriangle(index + 1, index + steps + 1, index + steps + 2);
            }
        }
    }
}
