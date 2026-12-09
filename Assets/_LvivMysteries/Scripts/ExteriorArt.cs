using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static Sprite canopy;
        public static Sprite TreeCanopy()
        {
            if(canopy!=null)return canopy;const int n=96;var p=new Color32[n*n];var rng=new System.Random(72);
            void Oval(int cx,int cy,int rx,int ry,Color32 color)
            {for(int y=Mathf.Max(0,cy-ry);y<Mathf.Min(n,cy+ry);y++)for(int x=Mathf.Max(0,cx-rx);x<Mathf.Min(n,cx+rx);x++)if((x-cx)*(x-cx)/(float)(rx*rx)+(y-cy)*(y-cy)/(float)(ry*ry)<1)p[y*n+x]=color;}
            Oval(47,42,38,31,Hex("344f3e"));Oval(44,61,30,28,Hex("4e7048"));
            for(int i=0;i<44;i++)
            {int x=rng.Next(17,78),y=rng.Next(20,80);if((x-46)*(x-46)+(y-50)*(y-50)>1500)continue;int r=rng.Next(6,14);Oval(x/2*2,y/2*2,r,r*3/4,Hex(i%3==0?"6d8a4b":i%3==1?"849b53":"557947"));if(i%3==0)Oval(x-2,y+3,r*2/3,r/3,Hex("b3b96b"));}
            canopy=Sprite.Create(Texture(n,n,p),new Rect(0,0,n,n),new Vector2(.5f,0),12);return canopy;
        }
        public static Sprite SoftDisc(Color color)
        {
            int n=32;var p=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/15.5f;var c=color;c.a*=Mathf.Clamp01(1-d*d);p[y*n+x]=c;}
            return Sprite.Create(Texture(n,n,p),new Rect(0,0,n,n),new Vector2(.5f,.5f),8);
        }
    }
    public static partial class WorldBuilder
    {
        static Material ShadowMaterial()
        {var material=new Material(Shader.Find("Sprites/Default")){name="Baked violet shadow",color=new Color(.17f,.16f,.24f,.23f)};return material;}
        static void FlowerBox(Vector3 p,Quaternion q,Transform parent)
        {
            var box=Cube("window flower box",p+q*Vector3.forward*.32f,new Vector3(1.5f,.3f,.5f),Mat("window box terracotta",PixelArt.Hex("a36d54")),false,parent);box.transform.rotation=q;
            for(int i=-1;i<=1;i++)
            {
                var leaf=Cube("flower leaves",p+q*new Vector3(i*.43f,.23f,.35f),new Vector3(.55f,.3f,.6f),Mat("flower leaf",PixelArt.Hex("587449")),false,parent);leaf.transform.rotation=q;
                for(int j=0;j<2;j++)Cube("geranium bloom",p+q*new Vector3(i*.43f+j*.14f-.07f,.4f,.45f),new Vector3(.18f,.18f,.16f),Mat("geranium coral",PixelArt.Hex("cc7566")),false,parent);
            }
        }
        static void OrnamentalTree(Vector3 p)
        {
            var wood=Mat("tree bark",PixelArt.Hex("68533f"));var stone=Surface("tree planter stone",Color.white,0);
            Cube("tree planter",p+Vector3.up*.25f,new Vector3(2,.5f,2),stone);
            Cube("planter soil",p+Vector3.up*.52f,new Vector3(1.65f,.08f,1.65f),Mat("soil",PixelArt.Hex("534739")),false);
            Round("tree trunk",p+Vector3.up*2.2f,new Vector3(.35f,2,.35f),wood);
            foreach(int side in new[]{-1,1}){var branch=Cube("tree branch",p+new Vector3(side*.5f,3.3f,0),new Vector3(.2f,2,.2f),wood,false);branch.transform.rotation=Quaternion.Euler(0,0,side*-32);}
            Picture("pixel canopy",PixelArt.TreeCanopy(),p+Vector3.up*2.5f,1,Quaternion.Euler(38,45,0)).AddComponent<ChapterBillboard>();
            Picture("tree contact shadow",PixelArt.SoftDisc(new Color(.12f,.15f,.17f,.3f)),p+Vector3.up*.085f,1.5f,Quaternion.Euler(90,0,0));
        }
        static void GroundShadows(GeoWorld geo)
        {
            var verts=new List<Vector3>();var triangles=new List<int>();
            foreach(var b in geo.buildings)
            {
                if(RynokArtCatalog.Find(b.id)!=null&&RynokGroundShadow(b))continue;
                var offset=new Vector3(-b.height*.48f,0,b.height*.65f);
                int start=verts.Count;for(int i=0;i<b.roofVertices.Length;i+=2)verts.Add(new Vector3(b.roofVertices[i],.081f,b.roofVertices[i+1])+offset);
                foreach(var index in b.roofTriangles)triangles.Add(start+index);
                for(int i=0;i<b.points.Length;i+=2)
                {
                    int j=(i+2)%b.points.Length;var a=new Vector3(b.points[i],.081f,b.points[i+1]);var c=new Vector3(b.points[j],.081f,b.points[j+1]);int n=verts.Count;
                    verts.AddRange(new[]{a,c,c+offset,a+offset});triangles.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
                }
            }
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(verts);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            var g=new GameObject("Static afternoon building shadows",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=ShadowMaterial();
        }
        static void ExteriorFinishing(GeoWorld geo)
        {
            GroundShadows(geo);

            foreach(var p in new[]{new Vector3(48,0,-26),new Vector3(56,0,20),new Vector3(-47,0,7),new Vector3(-42,0,-22),new Vector3(32,0,54),new Vector3(-8,0,-38),new Vector3(75,0,14)})OrnamentalTree(p);
            // Small cafe terrace sits beside the frontage, outside the entrance approach.
            var timber=Surface("terrace timber",Color.white,2);var cream=Mat("terrace canvas",PixelArt.Paper);
            foreach(var p in new[]{new Vector3(82,0,2),new Vector3(77,0,5)})
            {
                Round("terrace table",p+Vector3.up*1.2f,new Vector3(1.8f,.13f,1.8f),timber);Round("terrace table leg",p+Vector3.up*.6f,new Vector3(.2f,.6f,.2f),timber);
                foreach(int side in new[]{-1,1}){Cube("terrace chair seat",p+new Vector3(side*1.2f,.6f,0),new Vector3(.6f,.15f,.6f),timber,false);Cube("terrace chair back",p+new Vector3(side*1.45f,1,0),new Vector3(.15f,.8f,.65f),timber,false);}
                Round("parasol pole",p+Vector3.up*2,new Vector3(.12f,2,.12f),timber);
                var roof=GameObject.CreatePrimitive(PrimitiveType.Cylinder);roof.name="ivory terrace parasol";roof.transform.SetParent(root);roof.transform.position=p+Vector3.up*3.7f;roof.transform.localScale=new Vector3(4,.12f,4);roof.GetComponent<Renderer>().sharedMaterial=cream;roof.GetComponent<Collider>().enabled=false;UnityEngine.Object.Destroy(roof.GetComponent<Collider>());
            }
            RynokStreetDressing();
            // Photographer's tripod and camera make the existing optional discovery readable.
            var iron=Mat("photographer iron",PixelArt.Ink);var tripod=new Vector3(56,0,7);
            for(int i=0;i<3;i++){float angle=i*120*Mathf.Deg2Rad;var leg=Cube("camera tripod leg",tripod+new Vector3(Mathf.Sin(angle)*.3f,.7f,Mathf.Cos(angle)*.3f),new Vector3(.09f,1.5f,.09f),iron,false);leg.transform.rotation=Quaternion.Euler(Mathf.Cos(angle)*20,0,-Mathf.Sin(angle)*20);}
            Cube("box camera",tripod+Vector3.up*1.6f,new Vector3(.8f,.55f,.65f),Mat("camera leather",PixelArt.Hex("705443")),false);
            Round("camera lens",tripod+new Vector3(0,1.6f,-.4f),new Vector3(.3f,.2f,.3f),iron).transform.rotation=Quaternion.Euler(90,0,0);
        }
    }
}
