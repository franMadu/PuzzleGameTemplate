using UnityEngine;
using UnityEngine.UI;

// Paper luggage tags for the main menu's travel utilities.
[RequireComponent(typeof(Image))]
public sealed class TravelUtilityTagEffect : BaseMeshEffect
{
    [SerializeField] private bool sage;
    public bool Sage { get => sage; set { sage = value; graphic.SetVerticesDirty(); } }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;
        mesh.Clear();
        Rect r = graphic.rectTransform.rect;
        if (r.width <= 0 || r.height <= 0) return;
        Color Tint(Color32 c) => (Color)c * graphic.color;
        void Polygon(Rect box, Color tint)
        {
            float cut = Mathf.Min(10, box.height * .15f);
            Vector2[] points = { new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin),
                new Vector2(box.xMax, box.yMax-cut), new Vector2(box.xMax-cut, box.yMax),
                new Vector2(box.xMin+cut, box.yMax), new Vector2(box.xMin, box.yMax-cut) };
            int v=mesh.currentVertCount; mesh.AddVert(box.center,tint,Vector2.zero);
            foreach(var p in points) mesh.AddVert(p,tint,Vector2.zero);
            for(int i=0;i<points.Length;i++)mesh.AddTriangle(v,v+1+i,v+1+(i+1)%points.Length);
        }
        void Line(Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 n=new Vector2(a.y-b.y,b.x-a.x).normalized*width*.5f;
            int v=mesh.currentVertCount;
            mesh.AddVert(a-n,tint,Vector2.zero);mesh.AddVert(a+n,tint,Vector2.zero);
            mesh.AddVert(b+n,tint,Vector2.zero);mesh.AddVert(b-n,tint,Vector2.zero);
            mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v,v+2,v+3);
        }
        void Circle(Vector2 center,float radius,Color tint)
        {
            int v=mesh.currentVertCount;mesh.AddVert(center,tint,Vector2.zero);
            for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32;mesh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,tint,Vector2.zero);}
            for(int i=0;i<32;i++)mesh.AddTriangle(v,v+1+i,v+1+(i+1)%32);
        }
        var ink=Tint(new Color32(114,94,86,255));
        Vector2 hole=new Vector2(r.center.x,r.yMax-7);
        // A short twine loop continues above the tag into the edge of the scene.
        Vector2 previous=hole;
        for(int i=1;i<=16;i++){
            float t=i/16f;
            var next=hole+new Vector2(Mathf.Sin(t*Mathf.PI)*7,t*34);
            Line(previous,next,1.4f,Tint(new Color32(182,155,115,255))); previous=next;
        }
        Polygon(new Rect(r.x+1,r.y-3,r.width,r.height),Tint(new Color32(51,39,37,45)));
        Polygon(r,Tint(new Color32(190,168,137,255)));
        Polygon(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),sage?Tint(new Color32(225,236,218,255)):Tint(new Color32(255,245,219,255)));
        Line(new Vector2(r.xMin+11,r.yMin+6),new Vector2(r.xMax-11,r.yMin+6),.7f,Tint(new Color32(173,142,123,70)));
        Circle(hole,3.1f,ink); Circle(hole,1.6f,Tint(new Color32(229,216,185,255)));
    }
}
