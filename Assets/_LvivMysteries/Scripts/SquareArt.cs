using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        public static Texture2D SquarePlaster()=>Painted(0);
    }
    public static partial class WorldBuilder
    {
        // Low-poly sculptural surfaces. Profile radii are authored, not Unity cylinder primitives.
        static GameObject Profile(string name,Vector3 p,Vector2[] profile,Material mat,Transform parent,int sides=12)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int y=0;y<profile.Length;y++)for(int j=0;j<=sides;j++){float a=j*Mathf.PI*2/sides;v.Add(new Vector3(Mathf.Cos(a)*profile[y].x,profile[y].y,Mathf.Sin(a)*profile[y].x));uv.Add(new Vector2(j/(float)sides,profile[y].y*.3f));}
            for(int y=0;y<profile.Length-1;y++)for(int j=0;j<sides;j++){int k=y*(sides+1)+j;ix.AddRange(new[]{k,k+sides+1,k+1,k+1,k+sides+1,k+sides+2});}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);if(mat.HasProperty("_RynokVertexColors")&&mat.GetFloat("_RynokVertexColors")>.5f){var colors=new Color[v.Count];System.Array.Fill(colors,Color.white);mesh.colors=colors;}mesh.RecalculateNormals();
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent);go.transform.position=p;go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=mat;return go;
        }
        static GameObject Carved(string name,Vector3 p,Vector3 scale,Material mat,Transform parent)
        {var g=Profile(name,p,new[]{new Vector2(0,-.5f),new Vector2(.36f,-.32f),new Vector2(.5f,0),new Vector2(.36f,.32f),new Vector2(0,.5f)},mat,parent,8);g.transform.localScale=scale;return g;}
        static void Limb(string name,Vector3 a,Vector3 b,float radius,Material mat,Transform parent)
        {var g=Carved(name,(a+b)/2,new Vector3(radius,(b-a).magnitude,radius),mat,parent);g.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        static void DetailedFountain(Vector3 p,string id,Transform parent)
        {
            if(RynokArtCatalog.Find("40887647")!=null){if(id=="fountain.diana")RynokDiana(p,parent);else RynokSculpture(p,id,parent);return;}
            var stone=Mat("fountain carved limestone",PixelArt.Hex("b6b6a1"));var edge=Mat("fountain worn edges",PixelArt.Hex("ded2b7"));var statue=Mat("sculpture weathered stone",PixelArt.Hex("8f9986"));var shade=Mat("sculpture crevice",PixelArt.Hex("657766"));
            Profile("octagonal stepped basin",p,new[]{new Vector2(0,.05f),new Vector2(3.15f,.05f),new Vector2(3.15f,.2f),new Vector2(2.95f,.28f),new Vector2(2.95f,.68f),new Vector2(3.03f,.76f),new Vector2(3.03f,.93f),new Vector2(2.62f,.93f),new Vector2(2.62f,.76f),new Vector2(2.55f,.35f),new Vector2(0,.35f)},stone,parent,8);
            Profile("worn coping lip",p,new[]{new Vector2(2.61f,.91f),new Vector2(3.04f,.91f),new Vector2(3.04f,1.02f),new Vector2(2.61f,1.02f)},edge,parent,8);
            var water=Profile("animated water",p,new[]{new Vector2(2.57f,.68f),new Vector2(0,.68f)},Mat("deep teal water",PixelArt.Hex("518d92")),parent,32);water.AddComponent<WaterMotion>();
            for(int i=0;i<3;i++)Profile("water ripple",p,new[]{new Vector2(.88f+i*.43f,.70f),new Vector2(.85f+i*.43f,.70f)},Mat("water silver reflection",PixelArt.Hex("97bdba")),water.transform,32);
            Profile("moulded pedestal",p,new[]{new Vector2(0,.7f),new Vector2(1,.7f),new Vector2(1,.88f),new Vector2(.73f,1),new Vector2(.61f,1.55f),new Vector2(.83f,1.65f),new Vector2(.83f,1.83f),new Vector2(0,1.83f)},edge,parent,8);
            bool female=id.EndsWith("diana")||id.EndsWith("amphitrite");float lean=id.EndsWith("neptune")?-.18f:.12f;
            Vector3 hip=p+new Vector3(lean,2.65f,0),shoulder=p+new Vector3(-lean,3.45f,0);
            Limb("sculpted torso",hip,shoulder,.68f,statue,parent);Carved("pelvis",hip,new Vector3(.7f,.5f,.48f),statue,parent);
            for(int s=-1;s<=1;s+=2){var knee=p+new Vector3(s*.21f,2.3f,s*.13f);Limb("bent thigh",hip+Vector3.right*s*.17f,knee,.31f,statue,parent);Limb("calf",knee,p+new Vector3(s*.3f,1.9f,-.1f),.22f,statue,parent);Carved("foot",p+new Vector3(s*.3f,1.86f,-.25f),new Vector3(.25f,.19f,.48f),statue,parent);}
            if(female){Profile("folded stone drapery",p+new Vector3(lean,0,0),new[]{new Vector2(.5f,2),new Vector2(.44f,2.35f),new Vector2(.35f,2.75f)},statue,parent,10);for(int s=-2;s<=2;s++)Limb("robe fold",p+new Vector3(s*.14f,2.05f,-.35f),hip+new Vector3(s*.1f,0,-.28f),.075f,edge,parent);}
            Limb("neck",shoulder,p+new Vector3(-lean,3.72f,0),.23f,statue,parent);Carved("head",p+new Vector3(-lean,3.92f,-.02f),new Vector3(.44f,.55f,.42f),statue,parent);Carved("hair",p+new Vector3(-lean,4.07f,.05f),new Vector3(.48f,.33f,.45f),shade,parent);Carved("nose",p+new Vector3(-lean,3.94f,-.24f),new Vector3(.11f,.15f,.16f),edge,parent);
            for(int s=-1;s<=1;s+=2){var elbow=p+new Vector3(s*.57f,3.12f,s*.08f);var hand=p+new Vector3(s*.88f,s==1?3.7f:2.92f,-.13f);Limb("upper arm",shoulder+Vector3.right*s*.29f,elbow,.26f,statue,parent);Limb("forearm",elbow,hand,.2f,statue,parent);Carved("hand",hand,Vector3.one*.22f,statue,parent);}
            if(id.EndsWith("neptune")){Limb("trident",p+new Vector3(.9f,1.9f,-.12f),p+new Vector3(.9f,4.8f,-.12f),.12f,shade,parent);Limb("trident cross",p+new Vector3(.5f,4.35f,-.12f),p+new Vector3(1.3f,4.35f,-.12f),.13f,shade,parent);for(int i=0;i<3;i++)Limb("trident tine",p+new Vector3(.5f+i*.4f,4.3f,-.12f),p+new Vector3(.5f+i*.4f,4.95f,-.12f),.14f,shade,parent);Carved("beard",p+new Vector3(-lean,3.69f,-.17f),new Vector3(.34f,.42f,.3f),shade,parent);}
            else if(id.EndsWith("diana")){for(int i=0;i<10;i++){float a=-1.3f+i*.26f,b=a+.26f;Limb("bow",p+new Vector3(1+Mathf.Cos(a)*.5f,3.2f+Mathf.Sin(a),0),p+new Vector3(1+Mathf.Cos(b)*.5f,3.2f+Mathf.Sin(b),0),.12f,shade,parent);}Limb("bowstring",p+new Vector3(1.13f,2.23f,0),p+new Vector3(1.13f,4.17f,0),.055f,edge,parent);}
            else if(id.EndsWith("amphitrite")){for(int i=0;i<7;i++){var g=Carved("shell fluting",p+new Vector3(-.85f+i*.15f,2.85f+Mathf.Sin(i*Mathf.PI/6)*.4f,-.25f),new Vector3(.17f,.65f,.16f),edge,parent);g.transform.rotation=Quaternion.Euler(0,0,45-i*15);}}
            else {Limb("hunter spear",p+new Vector3(.95f,1.85f,0),p+new Vector3(.95f,4.65f,0),.11f,shade,parent);Carved("hound",p+new Vector3(-.85f,2.07f,.15f),new Vector3(.42f,.43f,.85f),shade,parent);Carved("hound head",p+new Vector3(-.85f,2.37f,-.23f),new Vector3(.32f,.45f,.36f),statue,parent);for(int i=0;i<4;i++)Limb("hound paw",p+new Vector3(-1+i%2*.3f,2.04f,-.12f+i/2*.5f),p+new Vector3(-1+i%2*.3f,1.82f,-.12f+i/2*.5f),.12f,statue,parent);}
        }
        static void SquareWindow(Vector3 p,Quaternion q,Transform parent,int family,bool hall=false,FacadeGeometry drawing=null)
        {
            var trim=Mat("square carved trim",PixelArt.Hex("e0d0af"));var shadow=Mat("square recess shadow",PixelArt.Hex("7a7164"));
            void Block(string n,Vector3 off,Vector3 size,Material m){if(drawing!=null){drawing.Box(n,p+q*off,size,m,q);return;}var g=Cube(n,p+q*off,size,m,false,parent);g.transform.rotation=q;}
            if(drawing!=null)drawing.Panel("painted window relief",p+q*Vector3.forward*.25f,q,hall?new Vector2(1.12f,1.72f):new Vector2(1.95f,2.75f),PixelArt.Painted(hall?6:2));else PaintedPanel("painted window relief",p+q*Vector3.forward*.25f,q,hall?new Vector2(1.12f,1.72f):new Vector2(1.95f,2.75f),PixelArt.Painted(hall?6:2),parent);
            Block("projecting sill",new Vector3(0,-1.02f,.18f),new Vector3(1.8f,.19f,.48f),trim);
            Block("lintel shadow",new Vector3(0,1.08f,.06f),new Vector3(1.8f,.15f,.2f),shadow);
            Block("carved window hood",new Vector3(0,1.2f,.15f),new Vector3(1.9f,.2f,.4f),trim);
            foreach(int s in new[]{-1,1}){Block("sill corbel",new Vector3(s*.53f,-1.2f,.1f),new Vector3(.2f,.3f,.28f),trim);}
            if(!hall&&family%3==0)foreach(int s in new[]{-1,1}){if(drawing!=null){drawing.Box("broken triangular pediment",p+q*new Vector3(s*.42f,1.49f,.14f),new Vector3(1,.16f,.3f),trim,q*Quaternion.Euler(0,0,-s*24));continue;}var g=Cube("broken triangular pediment",p+q*new Vector3(s*.42f,1.49f,.14f),new Vector3(1,.16f,.3f),trim,false,parent);g.transform.rotation=q*Quaternion.Euler(0,0,-s*24);}
        }
        static void SquareFacade(Vector3 mid,float len,float height,Quaternion q,Transform parent,int family,bool hall=false,FacadeGeometry drawing=null)
        {
            var trim=Mat("square carved trim",PixelArt.Hex("e0d0af"));var dark=Mat("square ironwork",PixelArt.Hex("444b49"));
            void B(string n,Vector3 o,Vector3 size,Material m){if(drawing!=null){drawing.Box(n,mid+q*o,size,m,q);return;}var g=Cube(n,mid+q*o,size,m,false,parent);g.transform.rotation=q;}
            B("rain gutter",new Vector3(0,height+.18f,.34f),new Vector3(len,.14f,.2f),dark);
            B("deep crown cornice",new Vector3(0,height,.22f),new Vector3(len,.22f,.65f),trim);B("cornice shadow line",new Vector3(0,height-.36f,.13f),new Vector3(len,.09f,.25f),dark);
            for(float x=-len/2+.5f;x<len/2;x+=1.25f)B("cornice bracket",new Vector3(x,height-.55f,.23f),new Vector3(.22f,.45f,.45f),trim);
            for(int s=-1;s<=1;s+=2)for(float y=.5f;y<height-.6f;y+=.8f)B("corner quoin",new Vector3(s*(len/2-.3f),y,.16f),new Vector3(.6f,.42f,.33f),trim);
            if(!hall&&len>7){B("rainwater downpipe",new Vector3(len/2-.65f,height/2,.32f),new Vector3(.13f,height,.15f),dark);}
            if(len>6&&!hall){
                if(family%2==0){for(int stripe=0;stripe<7;stripe++)B("striped canvas awning",new Vector3(-1.5f+stripe*.5f,3,.9f),new Vector3(.49f,.15f,1.5f),stripe%2==0?trim:Mat("muted awning red",PixelArt.Hex("9d6354")));B("awning valance",new Vector3(0,2.85f,1.6f),new Vector3(3.5f,.3f,.12f),trim);}
                foreach(int side in new[]{-1,1}){B("wall lantern bracket",new Vector3(side*1.05f,2.5f,.5f),new Vector3(.12f,.12f,.8f),dark);B("wall lantern glass",new Vector3(side*1.05f,2.25f,.85f),new Vector3(.3f,.5f,.3f),Mat("lantern amber",PixelArt.Hex("e4ba78")));B("wall lantern cap",new Vector3(side*1.05f,2.55f,.85f),new Vector3(.44f,.12f,.44f),dark);}
                B("shop fascia",new Vector3(0,2.65f,.3f),new Vector3(2.8f,.4f,.24f),Mat("square walnut",PixelArt.Hex("684d3e")));for(int s=-1;s<=1;s+=2){B("shopfront glazing",new Vector3(s*2,1.25f,.18f),new Vector3(1.4f,1.9f,.15f),Mat("square amber glazing",PixelArt.Hex(family%2==0?"bc9c63":"718d8c")));B("shop window transom",new Vector3(s*2,1.55f,.3f),new Vector3(1.4f,.12f,.1f),trim);}}
        }
    }
}
