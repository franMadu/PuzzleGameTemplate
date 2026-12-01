using System;
using UnityEngine;
using UnityEngine.UI;

namespace OneHandPuzzle.Prototypes.NewPuzzle
{
    // Deform local regions of the existing UI sprite, preserving its hitbox and atlas UVs.
    [RequireComponent(typeof(Image))]
    public sealed class PrototypeCharacterJiggle : BaseMeshEffect
    {
        [Serializable]
        public sealed class Region
        {
            public string name;
            [Tooltip("Position within the cropped sprite: (0,0) bottom left, (1,1) top right.")]
            public Vector2 center;
            public Vector2 radius;
            public Vector2 direction;
            [Range(1, 10)] public float frequency = 3;
            [Range(0.05f, 0.95f)] public float damping = 0.3f;
            [Range(0.05f, 3)] public float impulse = 0.7f;
            [Range(0.001f, 0.04f)] public float maxDisplacement = 0.015f;
            [NonSerialized] internal float displacement;
            [NonSerialized] internal float velocity;

            internal void Pulse()
            {
                velocity = Mathf.Min(velocity + impulse, impulse * 2);
                displacement = Mathf.Min(displacement + maxDisplacement * 0.08f, maxDisplacement);
            }

            internal bool Simulate(float seconds)
            {
                if (displacement == 0 && velocity == 0) return false;
                // Exact damped-spring integration is independent of the rendering frame rate.
                float omega = 2 * Mathf.PI * Mathf.Max(0.1f, frequency);
                float decayRate = Mathf.Clamp(damping, 0.01f, 0.99f) * omega;
                float oscillation = Mathf.Sqrt(omega * omega - decayRate * decayRate);
                float decay = Mathf.Exp(-decayRate * seconds);
                float sine = Mathf.Sin(oscillation * seconds);
                float cosine = Mathf.Cos(oscillation * seconds);
                float next = decay * (displacement * cosine + (velocity + decayRate * displacement) / oscillation * sine);
                velocity = decay * (velocity * cosine - (decayRate * velocity + omega * omega * displacement) / oscillation * sine);
                displacement = Mathf.Clamp(next, -maxDisplacement, maxDisplacement);
                if (next != displacement && Mathf.Sign(velocity) == Mathf.Sign(next)) velocity = 0;
                if (Mathf.Abs(displacement) < 0.00001f && Mathf.Abs(velocity) < 0.0002f)
                    displacement = velocity = 0;
                return true;
            }

            internal float Weight(Vector2 point)
            {
                float distance = new Vector2((point.x - center.x) / Mathf.Max(0.001f, radius.x),
                    (point.y - center.y) / Mathf.Max(0.001f, radius.y)).magnitude;
                float weight = Mathf.Clamp01(1 - distance);
                return weight * weight * (3 - 2 * weight);
            }
        }

        [SerializeField, Range(12, 64)] private int meshColumns = 40;
        [SerializeField, Range(16, 96)] private int meshRows = 64;
        [Tooltip("Protect the face from nearby hair influences; coordinates are relative to the sprite.")]
        [SerializeField] private Vector2 faceCenter = new Vector2(0.55f, 0.735f);
        [SerializeField] private Vector2 faceRadius = new Vector2(0.155f, 0.09f);
        [Header("Idle sway")]
        [SerializeField] private bool idleSway = true;
        [SerializeField, Range(2, 10)] private float swayPeriod = 4.8f;
        [SerializeField, Range(0, 0.03f)] private float hipSway = 0.012f;
        [SerializeField, Range(0, 1)] private float shoulderCounterSway = 0.45f;
        [SerializeField, Range(0, 2)] private float bodyTilt = 0.55f;
        [SerializeField, Range(0, 0.005f)] private float breathingLift = 0.0015f;
        private float swayPhase;

        [Header("Click spring regions")]
        [SerializeField] private Region[] regions =
        {
            new Region { name = "Hair - crown", center = new Vector2(0.5f, 0.9f), radius = new Vector2(0.24f, 0.11f),
                direction = new Vector2(1, 0.15f), frequency = 3.4f, damping = 0.27f, impulse = 0.45f, maxDisplacement = 0.01f },
            new Region { name = "Hair - left strands", center = new Vector2(0.32f, 0.715f), radius = new Vector2(0.115f, 0.15f),
                direction = new Vector2(1, -0.2f), frequency = 2.6f, damping = 0.25f, impulse = 0.65f, maxDisplacement = 0.018f },
            new Region { name = "Hair - right strands", center = new Vector2(0.695f, 0.69f), radius = new Vector2(0.09f, 0.135f),
                direction = new Vector2(-1, 0.2f), frequency = 2.9f, damping = 0.28f, impulse = 0.6f, maxDisplacement = 0.016f },
            new Region { name = "Chest", center = new Vector2(0.64f, 0.47f), radius = new Vector2(0.30f, 0.14f),
                direction = new Vector2(0.08f, 1), frequency = 3.3f, damping = 0.24f, impulse = 1.05f, maxDisplacement = 0.032f },
            new Region { name = "Clothing - loose hem", center = new Vector2(0.59f, 0.22f), radius = new Vector2(0.31f, 0.16f),
                direction = new Vector2(0.65f, 0.7f), frequency = 2.1f, damping = 0.38f, impulse = 0.45f, maxDisplacement = 0.014f },
            new Region { name = "Shoulder - left", center = new Vector2(0.295f, 0.60f), radius = new Vector2(0.12f, 0.085f),
                direction = new Vector2(-0.3f, 1), frequency = 3.2f, damping = 0.42f, impulse = 0.4f, maxDisplacement = 0.009f },
            new Region { name = "Shoulder - right", center = new Vector2(0.705f, 0.595f), radius = new Vector2(0.09f, 0.07f),
                direction = new Vector2(0.3f, 1), frequency = 3.4f, damping = 0.4f, impulse = 0.4f, maxDisplacement = 0.008f },
            new Region { name = "Thigh - left", center = new Vector2(0.45f, 0.065f), radius = new Vector2(0.19f, 0.095f),
                direction = new Vector2(0.35f, 1), frequency = 2.8f, damping = 0.4f, impulse = 0.6f, maxDisplacement = 0.012f },
            new Region { name = "Thigh - right", center = new Vector2(0.8f, 0.055f), radius = new Vector2(0.15f, 0.09f),
                direction = new Vector2(-0.25f, 1), frequency = 3, damping = 0.38f, impulse = 0.6f, maxDisplacement = 0.012f },
            // Only the lateral hip/glute contours are visible in this frontal artwork.
            new Region { name = "Glute - left contour", center = new Vector2(0.32f, 0.155f), radius = new Vector2(0.15f, 0.115f),
                direction = new Vector2(0.8f, 0.6f), frequency = 2.7f, damping = 0.35f, impulse = 0.6f, maxDisplacement = 0.014f },
            new Region { name = "Glute - right contour", center = new Vector2(0.84f, 0.145f), radius = new Vector2(0.12f, 0.105f),
                direction = new Vector2(-0.8f, 0.6f), frequency = 2.9f, damping = 0.36f, impulse = 0.6f, maxDisplacement = 0.014f }
        };

        public void Pulse()
        {
            if (!IsActive() || regions == null) return;
            foreach (var region in regions) region?.Pulse();
            graphic.SetVerticesDirty();
        }

        public void Configure(Region[] configuration, Vector2 protectedCenter, Vector2 protectedRadius)
        {
            // Copy settings so animation never mutates a shared ScriptableObject or another portrait.
            regions = configuration == null ? Array.Empty<Region>() : Array.ConvertAll(configuration, region => region == null ? null :
                new Region { name = region.name, center = region.center, radius = region.radius, direction = region.direction,
                    frequency = region.frequency, damping = region.damping, impulse = region.impulse, maxDisplacement = region.maxDisplacement });
            faceCenter = protectedCenter;
            faceRadius = protectedRadius;
            ResetJiggle();
        }

        private void LateUpdate() => Simulate(Time.unscaledDeltaTime);

        private void Simulate(float seconds)
        {
            if (seconds <= 0) return;
            bool changed = false;
            if (idleSway)
            {
                swayPhase = Mathf.Repeat(swayPhase + seconds * (2 * Mathf.PI / Mathf.Max(0.1f, swayPeriod)), 2 * Mathf.PI);
                changed = true;
            }
            if (regions != null)
                foreach (var region in regions)
                    if (region != null) changed |= region.Simulate(seconds);
            if (changed) graphic.SetVerticesDirty();
        }

        public void ResetJiggle()
        {
            if (regions != null)
                foreach (var region in regions)
                    if (region != null) region.displacement = region.velocity = 0;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            swayPhase = 0;
            ResetJiggle();
            base.OnDisable();
        }

        private Vector2 OffsetFor(Vector2 point)
        {
            if (regions == null) return Vector2.zero;
            float faceDistance = new Vector2((point.x - faceCenter.x) / Mathf.Max(0.001f, faceRadius.x),
                (point.y - faceCenter.y) / Mathf.Max(0.001f, faceRadius.y)).magnitude;
            float protection = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.85f, 1.15f, faceDistance));
            Vector2 offset = Vector2.zero;
            foreach (var region in regions)
                if (region != null && region.displacement != 0)
                    offset += region.direction.normalized * (region.displacement * region.Weight(point));
            // Pin the sprite border; positions move but texture coordinates never leave the sprite.
            float edge = Mathf.Min(Mathf.Min(point.x, 1 - point.x), Mathf.Min(point.y, 1 - point.y));
            return offset * (protection * Mathf.SmoothStep(0, 1, edge / 0.035f));
        }

        private Vector2 IdleOffsetFor(Vector2 point, Vector2 size)
        {
            if (!idleSway) return Vector2.zero;
            float wave = Mathf.Sin(swayPhase);
            float anchored = Mathf.SmoothStep(0, 1, point.y / 0.16f);
            float upperBody = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.65f, point.y));
            float lateral = Mathf.Lerp(hipSway, -hipSway * shoulderCounterSway, upperBody) * wave * size.x;
            // Above the shoulders the same rigid tilt/translation preserves the face's shape.
            Vector2 relative = Vector2.Scale(point - new Vector2(0.56f, 0.18f), size);
            float angle = wave * bodyTilt * Mathf.Deg2Rad;
            float sine = Mathf.Sin(angle), cosine = Mathf.Cos(angle);
            Vector2 rotated = new Vector2(relative.x * cosine - relative.y * sine, relative.x * sine + relative.y * cosine);
            return (rotated - relative + new Vector2(lateral, Mathf.Sin(swayPhase * 2) * breathingLift * size.y)) * anchored;
        }

        public Vector2 DeformPoint(Vector2 point, Vector2 size) =>
            Vector2.Scale(point + OffsetFor(point), size) + IdleOffsetFor(point, size);

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || regions == null || mesh.currentVertCount != 4) return;
            var image = (Image)graphic;
            if (image.type != Image.Type.Simple || image.useSpriteMesh) return;
            bool moving = idleSway;
            foreach (var region in regions)
                if (region != null && region.displacement != 0) { moving = true; break; }
            if (!moving) return;

            // Use the Image's actual quad, including preserveAspect, crop and atlas UVs.
            UIVertex bottomLeft = default, topLeft = default, topRight = default, bottomRight = default;
            mesh.PopulateUIVertex(ref bottomLeft, 0);
            mesh.PopulateUIVertex(ref topLeft, 1);
            mesh.PopulateUIVertex(ref topRight, 2);
            mesh.PopulateUIVertex(ref bottomRight, 3);
            Vector2 size = (Vector2)topRight.position - (Vector2)bottomLeft.position;
            if (size.x <= 0 || size.y <= 0) return;
            int columns = Mathf.Clamp(meshColumns, 12, 64), rows = Mathf.Clamp(meshRows, 16, 96);
            mesh.Clear();
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float u = (float)x / columns, v = (float)y / rows;
                Vector2 position = DeformPoint(new Vector2(u, v), size);
                UIVertex vertex = bottomLeft;
                vertex.position = bottomLeft.position + new Vector3(position.x, position.y);
                vertex.uv0 = Vector4.Lerp(Vector4.Lerp(bottomLeft.uv0, bottomRight.uv0, u),
                    Vector4.Lerp(topLeft.uv0, topRight.uv0, u), v);
                vertex.uv1 = Vector4.Lerp(Vector4.Lerp(bottomLeft.uv1, bottomRight.uv1, u),
                    Vector4.Lerp(topLeft.uv1, topRight.uv1, u), v);
                vertex.color = Color.Lerp(Color.Lerp(bottomLeft.color, bottomRight.color, u),
                    Color.Lerp(topLeft.color, topRight.color, u), v);
                mesh.AddVert(vertex);
                if (x == columns || y == rows) continue;
                int index = y * (columns + 1) + x;
                mesh.AddTriangle(index, index + columns + 1, index + 1);
                mesh.AddTriangle(index + 1, index + columns + 1, index + columns + 2);
            }
        }
    }
}
