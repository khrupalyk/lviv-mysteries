using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] korniaktTiles=new Texture2D[4];
        static Texture2D copperPatina;
        public static Texture2D CopperPatina()
        {
            if(copperPatina)return copperPatina;const int n=64;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int panel=x/16,cluster=(y/11+panel*3)%5;pixels[y*n+x]=Hex(x%16<2?"344e46":x%16==2?"a0af89":new[]{"69896e","739476","5e8066","7f9a77","64836b"}[cluster]);}
            copperPatina=Texture(n,n,pixels);copperPatina.name="Original clustered patinated copper seams";return copperPatina;
        }

        public static Texture2D KorniaktTier(int index)=>korniaktTiles[index]?korniaktTiles[index]:korniaktTiles[index]=SampleArchitecture("ChapterTwo/korniakt-tiers-v2",new Rect(index%2*.5f,index<2?.5f:0,.5f,.5f),96,96);
    }
    public static partial class WorldBuilder
    {
        static void KorniaktPaint(GameObject g,float width,float height,Material material)
        {
            var f=g.GetComponent<MeshFilter>();var mesh=f.mesh;var v=mesh.vertices;var uv=new Vector2[v.Length];
            for(int i=0;i<v.Length;i++){var p=root.InverseTransformPoint(g.transform.TransformPoint(v[i]));uv[i]=new Vector2(p.x/width+.5f,p.y/height);}mesh.uv=uv;g.GetComponent<Renderer>().sharedMaterial=material;
        }
        static void KorniaktFace(float width,float height,int tier)
        {
            var material=Mat("Korniakt original painted tier "+tier,Color.white,PixelArt.KorniaktTier(tier));
            PaintedPanel("Korniakt paired niche painted elevation",new Vector3(0,height/2,.36f),Quaternion.identity,new Vector2(width,height),PixelArt.KorniaktTier(tier),root);
            foreach(float x in new[]{-width*.44f,0,width*.44f}){
                var pier=Cube("Korniakt projecting niche pilaster",new Vector3(x,height*.48f,.57f),new Vector3(width*.075f,height*.82f,.42f),material,false);KorniaktPaint(pier,width,height,material);
                foreach(float y in new[]{height*.11f,height*.87f}){var capital=Cube("Korniakt pilaster capital",new Vector3(x,y,.63f),new Vector3(width*.11f,.35f,.6f),material,false);KorniaktPaint(capital,width,height,material);}
            }
            foreach(int side in new[]{-1,1}){
                var before=root.childCount;C2Arch(new Vector3(side*width*.205f,0,.55f),width*.115f,height*(tier==3?.55f:.76f),.4f,root,material);KorniaktPaint(root.GetChild(before).gameObject,width,height,material);
            }
            foreach(float y in new[]{.2f,height-.7f,height-.15f}){
                var belt=Cube("Korniakt developed stone cornice",new Vector3(0,y,.62f),new Vector3(width+.6f,y<1?.4f:.35f,.95f),material,false);KorniaktPaint(belt,width,height,material);
            }
            for(float x=-width/2+.6f;x<width/2;x+=1.15f){var bracket=Cube("Korniakt cornice bracket",new Vector3(x,height-1.05f,.57f),new Vector3(.28f,.55f,.6f),material,false);KorniaktPaint(bracket,width,height,material);}
        }
        static void KorniaktCrown(float width)
        {
            var copper=Mat("Korniakt oxidised green copper",Color.white,PixelArt.CopperPatina());var edge=Mat("Korniakt copper raised seam",PixelArt.Hex("a5b092"));var shadow=Mat("Korniakt lantern aperture",PixelArt.Hex("344d48"));
            copper.SetFloat("_Smoothness",.08f);if(copper.HasProperty("_SpecColor"))copper.SetColor("_SpecColor",Color.black);
            for(int side=0;side<4;side++)C2Group("Korniakt curved copper roof pediment",Quaternion.Euler(0,side*90,0)*new Vector3(0,0,width*.36f),()=>{
                var outline=new[]{new Vector3(-4.3f,.1f,0),new Vector3(-3.5f,.6f,0),new Vector3(-2.7f,.95f,0),new Vector3(-1.9f,1.9f,0),new Vector3(-1.1f,3.0f,0),new Vector3(0,3.5f,0),new Vector3(1.1f,3.0f,0),new Vector3(1.9f,1.9f,0),new Vector3(2.7f,.95f,0),new Vector3(3.5f,.6f,0),new Vector3(4.3f,.1f,0)};
                var vertices=new System.Collections.Generic.List<Vector3>{new Vector3(0,.1f,0)};vertices.AddRange(outline);var triangles=new System.Collections.Generic.List<int>();for(int i=1;i<outline.Length;i++)triangles.AddRange(new[]{0,i,i+1,0,i+1,i});var mesh=new Mesh{name="Original curved copper pediment"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.uv=vertices.Select(v=>new Vector2(v.x*.2f,v.y*.2f)).ToArray();mesh.normals=Enumerable.Repeat(Vector3.forward,vertices.Count).ToArray();var g=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=copper;
                for(int i=0;i<outline.Length-1;i++)Limb("Korniakt pediment raised edge",outline[i]+Vector3.forward*.05f,outline[i+1]+Vector3.forward*.05f,.15f,edge,root);
                var disk=Profile("Korniakt roof decorative cartouche",new Vector3(0,1.7f,.12f),new[]{new Vector2(.75f,0),new Vector2(.75f,.15f)},edge,root,12);disk.transform.rotation=Quaternion.Euler(90,0,0);
            },side*90);
            Profile("Korniakt baroque helmet",Vector3.zero,new[]{new Vector2(4.6f,0),new Vector2(4.6f,.35f),new Vector2(4.1f,.8f),new Vector2(3,1.5f),new Vector2(2.2f,3),new Vector2(2.1f,3.7f),new Vector2(2.65f,4.5f),new Vector2(2.85f,5.1f),new Vector2(2.6f,5.7f)},copper,root,16);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;Vector3 P(float radius,float y)=>new(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);
                Limb("Korniakt helmet raised seam",P(4.2f,.7f),P(2.2f,3.5f),.11f,edge,root);
            }
            Profile("Korniakt open lantern shadow",new Vector3(0,5.6f,0),new[]{new Vector2(2.2f,0),new Vector2(2.2f,3.0f)},shadow,root,8);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var p=new Vector3(Mathf.Cos(a)*2.24f,5.6f,Mathf.Sin(a)*2.24f);Profile("Korniakt lantern upright",p,new[]{new Vector2(.19f,0),new Vector2(.19f,2.9f)},edge,root,6);}
            Profile("Korniakt lantern hood and finial",new Vector3(0,8.5f,0),new[]{new Vector2(2.7f,0),new Vector2(2.7f,.35f),new Vector2(2.15f,.65f),new Vector2(1.35f,1.7f),new Vector2(.55f,2.8f),new Vector2(.38f,3.5f),new Vector2(.55f,4.05f),new Vector2(.25f,4.6f),new Vector2(.12f,5.1f)},copper,root,16);
            Limb("Korniakt cross vertical",new Vector3(0,13.4f,0),new Vector3(0,16,0),.11f,edge,root);Limb("Korniakt cross arm",new Vector3(-.65f,15.1f,0),new Vector3(.65f,15.1f,0),.11f,edge,root);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
                var p=new Vector3(x*(width/2-.55f),0,z*(width/2-.55f));var stone=Mat("Korniakt corner pinnacle stone",PixelArt.Hex("666959"));
                C2Group("Korniakt stepped corner obelisk",p,()=>{
                Cube("Korniakt corner obelisk plinth",Vector3.up*.6f,new Vector3(1.3f,1.2f,1.3f),C2Stone,false);
                Profile("Korniakt carved tapering pinnacle",Vector3.up*1.2f,new[]{new Vector2(.5f,0),new Vector2(.5f,.25f),new Vector2(.32f,.6f),new Vector2(.32f,.85f),new Vector2(.4f,.95f),new Vector2(.25f,1.7f),new Vector2(.32f,1.8f),new Vector2(.18f,2.7f),new Vector2(.25f,2.8f),new Vector2(.08f,4.3f),new Vector2(0,5)},stone,root,4);
                });
            }
            var part=root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=Vector3.up*8;trigger.size=new Vector3(width+2,16,width+2);
        }
        static void C2Korniakt(GeoBuilding building)
        {
            var p=building.points;float twiceArea=0,cx=0,cz=0;
            for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;float cross=p[i]*p[j+1]-p[j]*p[i+1];twiceArea+=cross;cx+=(p[i]+p[j])*cross;cz+=(p[i+1]+p[j+1])*cross;}
            var center=new Vector3(cx/(3*twiceArea),0,cz/(3*twiceArea));
            int edge=0;float longest=0;for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;float length=new Vector2(p[j]-p[i],p[j+1]-p[i+1]).sqrMagnitude;if(length>longest){longest=length;edge=i;}}
            int next=(edge+2)%p.Length;var right=new Vector3(p[next]-p[edge],0,p[next+1]-p[edge+1]).normalized;var rotation=Quaternion.LookRotation(Vector3.Cross(right,Vector3.up));var local=new float[p.Length];float width=0,depth=0;
            for(int i=0;i<p.Length;i+=2){var v=Quaternion.Inverse(rotation)*(new Vector3(p[i],0,p[i+1])-center);local[i]=v.x;local[i+1]=v.z;width=Mathf.Max(width,Mathf.Abs(v.x)*2);depth=Mathf.Max(depth,Mathf.Abs(v.z)*2);}
            var landmark=C2Group("Authored Korniakt Tower OSM relation/8706513",center,()=>{
                float[] heights={15,16,11,8},scales={1,.985f,.95f,.84f};float baseY=0;
                for(int tier=0;tier<4;tier++){
                    int index=tier;float h=heights[tier],scale=scales[tier],w=width*scale,d=depth*scale;var ring=local.Select(v=>v*scale).ToArray();
                    C2Group("Korniakt stone tier "+tier,Vector3.up*baseY,()=>{
                        RingWalls(ring,h,C2Stone,root,false);var physical=root.GetComponentsInChildren<OcclusionPart>();var faces=new Transform[4];
                        for(int side=0;side<4;side++){int f=side;bool wide=f%2==0;faces[f]=C2Group("Korniakt authored face "+f,Quaternion.Euler(0,f*90,0)*new Vector3(0,0,(wide?d:w)/2),()=>KorniaktFace(wide?w:d,h,index),f*90);faces[f].gameObject.AddComponent<OcclusionPart>();}
                        foreach(var wall in physical){var box=wall.GetComponentInChildren<BoxCollider>();var v=root.InverseTransformPoint(box.bounds.center);int side=Mathf.Abs(v.x)/(w/2)>Mathf.Abs(v.z)/(d/2)?v.x>0?1:3:v.z>0?0:2;wall.sharedOwner=faces[side].GetComponent<OcclusionPart>();wall.transform.SetParent(faces[side],true);}
                    });baseY+=h;
                }
                C2Group("Korniakt cupola lantern and four obelisks",Vector3.up*50,()=>KorniaktCrown(Mathf.Min(width,depth)*.84f));
            },rotation.eulerAngles.y);
            var inspect=C2Inspect("map.korniakt","korniakt.tower","Вежа Корнякта","Чотири кам’яні яруси, парні видовжені ніші та зелена баня з ліхтарем. Деталі тут — оригінальна ігрова стилізація архітектури.",center+Vector3.forward*15,4);inspect.GetComponent<MapInspection>().viewTarget=landmark;
        }
    }
}
