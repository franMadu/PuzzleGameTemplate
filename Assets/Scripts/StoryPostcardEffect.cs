using UnityEngine;
using UnityEngine.UI;

// The journal and its action share the same normalized layout.
[RequireComponent(typeof(Image))]
public sealed class StoryPostcardEffect : BaseMeshEffect
{
    [SerializeField] private bool actionSurface;
    public bool ActionSurface { get => actionSurface; set { actionSurface = value; graphic.SetVerticesDirty(); } }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        Rect r = graphic.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        Color C(byte red, byte green, byte blue, byte alpha = 255) =>
            (Color)new Color32(red, green, blue, alpha) * graphic.color;
        Vector2 P(float x, float y) => new Vector2(r.xMin + x * r.width, r.yMin + y * r.height);
        Rect Area(float x0, float y0, float x1, float y1)
        {
            var min = P(x0, y0);
            var max = P(x1, y1);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        void Panel(float x0, float y0, float x1, float y1, float radius, Color bottom, Color top)
            => SummerPanelEffect.Rounded(mesh, Area(x0, y0, x1, y1), radius, bottom, top);
        float unit = Mathf.Min(r.width, r.height);

        if (actionSurface)
        {
            Panel(.51f, .080f, .953f, .253f, unit * .034f, C(92, 54, 82), C(122, 76, 105));
            return;
        }

        Panel(.005f, -.035f, 1.005f, .965f, unit * .052f, C(47, 29, 42, 105), C(47, 29, 42, 40));
        Panel(0, 0, 1, 1, unit * .052f, C(135, 85, 109), C(173, 120, 139));
        Panel(.014f, .025f, .984f, .965f, unit * .038f, C(222, 200, 177), C(238, 218, 195));
        Panel(.022f, .053f, .465f, .973f, unit * .036f, C(246, 232, 209), C(253, 246, 229));
        Panel(.465f, .053f, .976f, .973f, unit * .036f, C(251, 240, 218), C(255, 250, 238));
        Panel(.456f, .067f, .474f, .956f, unit * .005f, C(164, 120, 110, 75), C(164, 120, 110, 35));

        // A mounted snapshot and the faint ruling of the facing page.
        Panel(.050f, .107f, .426f, .906f, unit * .021f, C(204, 175, 151), C(222, 197, 173));
        Panel(.055f, .117f, .421f, .899f, unit * .018f, C(255, 245, 221), C(255, 251, 240));
        for (int i = 0; i < 4; i++)
        {
            float y = .305f + i * .077f;
            var rule = C(146, 102, 117, 27);
            Panel(.513f, y, .948f, y + .0025f, 0, rule, rule);
        }
        Panel(.514f, .746f, .95f, .751f, 0, C(184, 145, 153), C(184, 145, 153));
        Panel(.427f, .815f, .456f, .974f, unit * .010f, C(120, 156, 142), C(155, 181, 156));
    }
}
