using UnityEngine;
using UnityEngine.UI;

public enum MenuIcon { Home, Chapters, Gallery, Challenges, Shop }

// Small UI symbols use Canvas geometry, so they do not depend on font glyph coverage.
[RequireComponent(typeof(CanvasRenderer))]
public class MenuIconGraphic : MaskableGraphic
{
    [SerializeField] private MenuIcon icon;
    [SerializeField] private bool illustrated;
    public MenuIcon Icon { get => icon; set { icon = value; SetVerticesDirty(); } }
    public bool Illustrated { get => illustrated; set { illustrated = value; SetVerticesDirty(); } }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (illustrated) { PopulateIllustration(mesh); return; }
        var r = rectTransform.rect;
        float side = Mathf.Min(r.width, r.height);
        Vector2 P(float x, float y) => r.center + new Vector2(x, y) * side;
        void Line(float x1, float y1, float x2, float y2)
        {
            Vector2 a = P(x1, y1), b = P(x2, y2);
            Vector2 n = new Vector2(-(b-a).y, (b-a).x).normalized * side * .035f;
            int start = mesh.currentVertCount;
            mesh.AddVert(a-n,color,Vector2.zero); mesh.AddVert(a+n,color,Vector2.zero);
            mesh.AddVert(b+n,color,Vector2.zero); mesh.AddVert(b-n,color,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start,start+2,start+3);
        }
        void Box(float x1,float y1,float x2,float y2)
        { Line(x1,y1,x2,y1); Line(x2,y1,x2,y2); Line(x2,y2,x1,y2); Line(x1,y2,x1,y1); }
        switch(icon)
        {
            case MenuIcon.Home:
                Line(-.4f,0,0,.36f); Line(0,.36f,.4f,0); Box(-.28f,-.35f,.28f,.06f); Box(-.09f,-.35f,.09f,-.12f); break;
            case MenuIcon.Chapters:
                Box(-.39f,-.31f,.39f,.31f); Line(0,-.31f,0,.31f);
                Line(-.3f,.16f,-.09f,.16f); Line(.09f,.16f,.3f,.16f); Line(-.3f,0,-.09f,0); Line(.09f,0,.3f,0); break;
            case MenuIcon.Gallery:
                Box(-.39f,-.31f,.39f,.31f); Line(-.3f,-.2f,-.04f,.08f); Line(-.04f,.08f,.3f,-.2f); Box(.17f,.13f,.24f,.2f); break;
            case MenuIcon.Challenges:
                Box(-.33f,-.33f,.33f,.33f); Line(-.33f,0,.33f,0); Line(0,-.33f,0,.33f);
                Box(-.07f,-.07f,.07f,.07f); break;
            case MenuIcon.Shop:
                Box(-.32f,-.34f,.32f,.17f); Line(-.15f,.17f,-.15f,.34f); Line(-.15f,.34f,.15f,.34f); Line(.15f,.34f,.15f,.17f); break;
        }
    }

    private void PopulateIllustration(VertexHelper mesh)
    {
        var r = rectTransform.rect;
        float side = Mathf.Min(r.width, r.height);
        Vector2 P(float x, float y) => r.center + new Vector2(x, y) * side;
        Color ink = new Color32(80, 66, 67, 255);
        Color cream = new Color32(255, 246, 223, 255);
        Color sage = new Color32(109, 155, 137, 255);
        Color coral = new Color32(205, 129, 112, 255);
        Color blue = new Color32(131, 178, 188, 255);
        Color plum = new Color32(139, 102, 130, 255);
        Color sand = new Color32(221, 184, 125, 255);
        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int v = mesh.currentVertCount;
            tint *= color;
            mesh.AddVert(a, tint, Vector2.zero); mesh.AddVert(b, tint, Vector2.zero); mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
        }
        void Line(float x0, float y0, float x1, float y1, float width, Color tint)
        {
            Vector2 a = P(x0, y0), b = P(x1, y1);
            Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized * side * width * .5f;
            Triangle(a - n, a + n, b + n, tint); Triangle(a - n, b + n, b - n, tint);
        }
        void Box(float x0, float y0, float x1, float y1, Color tint, float radius = .035f)
        {
            SummerPanelEffect.Rounded(mesh, new Rect(P(x0, y0), new Vector2(x1 - x0, y1 - y0) * side),
                radius * side, tint * color, Color.Lerp(tint, Color.white, .12f) * color);
        }
        void Disc(float x, float y, float radius, Color tint)
        {
            for (int i = 0; i < 48; i++)
            {
                Vector2 Point(int j) => P(x, y) + new Vector2(Mathf.Cos(j * Mathf.PI / 24), Mathf.Sin(j * Mathf.PI / 24)) * side * radius;
                Triangle(P(x, y), Point(i), Point(i + 1), tint);
            }
        }
        // Small paper-cut shadows keep all five illustrations in one visual family.
        Color shadow = new Color(.22f, .13f, .17f, .13f);
        Box(-.35f, -.38f, .37f, .24f, shadow, .08f);
        switch (icon)
        {
            case MenuIcon.Home:
                Box(-.29f, -.32f, .29f, .15f, ink);
                Box(-.26f, -.29f, .26f, .15f, cream);
                Box(.15f, .15f, .25f, .37f, coral);
                Triangle(P(-.43f, .10f), P(0, .46f), P(.43f, .10f), ink);
                Triangle(P(-.37f, .12f), P(0, .42f), P(.37f, .12f), coral);
                Box(-.085f, -.29f, .085f, -.025f, sage);
                Box(-.215f, -.04f, -.125f, .055f, blue, .015f);
                Box(.125f, -.04f, .215f, .055f, blue, .015f);
                Disc(.035f, -.17f, .012f, cream);
                break;
            case MenuIcon.Chapters:
                Box(-.33f, -.38f, .31f, .39f, ink, .07f);
                Box(-.30f, -.35f, .28f, .37f, sage, .05f);
                Box(-.20f, -.33f, .25f, -.22f, cream);
                Box(-.205f, -.15f, .205f, .25f, cream);
                Line(-.12f, .13f, .12f, .13f, .025f, plum);
                Line(-.12f, .045f, .07f, .045f, .019f, sand);
                Line(-.23f, -.29f, -.23f, .31f, .018f, new Color32(207, 226, 204, 255));
                Box(.11f, .28f, .19f, .43f, coral, .005f);
                break;
            case MenuIcon.Gallery:
                Box(-.37f, -.28f, .28f, .38f, plum);
                Box(-.30f, -.35f, .38f, .29f, ink);
                Box(-.27f, -.32f, .35f, .27f, cream);
                Box(-.22f, -.19f, .30f, .21f, blue, .008f);
                Disc(.16f, .11f, .055f, cream);
                Triangle(P(-.22f, -.19f), P(-.05f, .07f), P(.14f, -.19f), sage);
                Triangle(P(-.02f, -.19f), P(.14f, -.02f), P(.30f, -.19f), new Color32(91, 133, 125, 255));
                Line(-.12f, -.26f, .19f, -.26f, .018f, sand);
                break;
            case MenuIcon.Challenges:
                Disc(0, 0, .39f, ink); Disc(0, .015f, .36f, sand); Disc(0, .015f, .30f, cream);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    Line(Mathf.Cos(a) * .245f, .015f + Mathf.Sin(a) * .245f,
                        Mathf.Cos(a) * .28f, .015f + Mathf.Sin(a) * .28f, .018f, plum);
                }
                Triangle(P(-.09f, -.05f), P(.10f, .27f), P(.09f, .07f), coral);
                Triangle(P(-.09f, -.05f), P(-.10f, -.24f), P(.09f, .07f), sage);
                Disc(0, .015f, .035f, ink);
                Box(-.075f, .38f, .075f, .45f, sand);
                break;
            case MenuIcon.Shop:
                Box(-.32f, -.35f, .32f, .20f, ink, .06f);
                Box(-.29f, -.32f, .29f, .18f, sand, .04f);
                Box(-.23f, -.23f, .23f, .12f, cream);
                Line(-.15f, .12f, -.15f, .37f, .055f, coral);
                Line(-.15f, .37f, .15f, .37f, .055f, coral);
                Line(.15f, .37f, .15f, .12f, .055f, coral);
                Disc(0, -.07f, .072f, sage);
                Line(-.03f, -.07f, .03f, -.07f, .018f, cream);
                Line(0, -.10f, 0, -.04f, .018f, cream);
                break;
        }
    }
}
