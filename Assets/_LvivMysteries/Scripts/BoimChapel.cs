// Original Boim Chapel exterior. Geography supplies the footprint; carvings are original game artwork.
using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] boimTiles=new Texture2D[4];
        public static Texture2D BoimTile(int tile)=>boimTiles[tile]?boimTiles[tile]:boimTiles[tile]=SampleArchitecture("ChapterTwo/boim-elevation-v1",new Rect(tile%2*.5f,tile<2?.5f:0,.5f,.5f),192,96);
    }
    public static partial class WorldBuilder
    {
        // Project each original texture continuously across its projecting stonework.
        // Own the mesh before changing UVs; never modify Unity's shared primitive mesh.
        static void BoimProject(GameObject g,float width,float height,float baseY)
        {
            var mesh=g.GetComponent<MeshFilter>().mesh;var v=mesh.vertices;var uv=new Vector2[v.Length];
            for(int i=0;i<v.Length;i++){var p=root.InverseTransformPoint(g.transform.TransformPoint(v[i]));uv[i]=new Vector2(p.x/width+.5f,(p.y-baseY)/height);}mesh.uv=uv;
        }
        static void BoimElevation(float width,int tile)
        {
            var material=Mat("Boim original elevation "+tile,Color.white,PixelArt.BoimTile(tile));
            material.EnableKeyword("_EMISSION");material.SetTexture("_EmissionMap",PixelArt.BoimTile(tile));material.SetColor("_EmissionColor",new Color(.22f,.22f,.23f));material.SetFloat("_Smoothness",.04f);if(material.HasProperty("_SpecColor"))material.SetColor("_SpecColor",Color.black);
            void B(string name,Vector3 p,Vector3 size,float origin=0,float height=9.5f){var g=Cube(name,p,size,material,false);BoimProject(g,width,height,origin);}
            if(tile==0){
                var panel=Cube("Boim dark carved lower elevation",new Vector3(0,2.6f,.20f),new Vector3(width,5.2f,.12f),material,false);BoimProject(panel,width,5.2f,0);
                var upper=Mat("Boim original upper reliefs",Color.white,PixelArt.BoimTile(1));upper.EnableKeyword("_EMISSION");upper.SetTexture("_EmissionMap",PixelArt.BoimTile(1));upper.SetColor("_EmissionColor",new Color(.22f,.22f,.23f));if(upper.HasProperty("_SpecColor"))upper.SetColor("_SpecColor",Color.black);
                var relief=Cube("Boim three original sculpted narrative bays",new Vector3(0,7.2f,.20f),new Vector3(width,3.8f,.14f),upper,false);BoimProject(relief,width,3.8f,5.3f);
                foreach(float k in new[]{-.47f,-.29f,-.13f,.13f,.29f,.47f}){
                    B("Boim carved lower column",new Vector3(width*k,2.65f,.40f),new Vector3(.25f,4.6f,.42f),0,5.2f);
                    foreach(float y in new[]{.4f,4.85f})B("Boim carved column capital and foot",new Vector3(width*k,y,.46f),new Vector3(.42f,.33f,.58f),0,5.2f);
                }
                foreach(float k in new[]{-.32f,-.19f,0,.19f,.32f}){
                    float radius=width*(k==0?.105f:.058f);int before=root.childCount;
                    C2Arch(new Vector3(width*k,0,.42f),radius,k==0?2.65f:2.4f,.38f,root,material);BoimProject(root.GetChild(before).gameObject,width,5.2f,0);
                }
                foreach(float k in new[]{-.47f,-.16f,.16f,.47f}){
                    var g=Cube("Boim upper projecting relief pier",new Vector3(width*k,7.15f,.43f),new Vector3(.28f,3.4f,.48f),upper,false);BoimProject(g,width,3.8f,5.3f);
                }
                foreach(float y in new[]{.15f,5.2f,8.98f,9.35f})B("Boim articulated carved cornice",new Vector3(0,y,.46f),new Vector3(width+.55f,.26f,.86f));
                for(float x=-width/2+.35f;x<width/2;x+=.58f)B("Boim deep cornice modillion",new Vector3(x,8.78f,.48f),new Vector3(.22f,.35f,.7f));
            }else{
                var panel=Cube("Boim plaster and portrait elevation "+tile,new Vector3(0,4.65f,.2f),new Vector3(width,9.3f,.12f),material,false);BoimProject(panel,width,9.3f,0);
                foreach(float k in new[]{-.47f,-.16f,.16f,.47f})B("Boim side stone pilaster",new Vector3(width*k,4.4f,.36f),new Vector3(.32f,8.4f,.4f));
                foreach(float y in new[]{.2f,.65f,8.8f,9.3f})B("Boim side carved entablature",new Vector3(0,y,.4f),new Vector3(width+.5f,.28f,.74f));
            }
        }
        static void BoimCrown(float radius)
        {
            var copper=Mat("Boim original patinated copper",new Color(.89f,.93f,.90f),PixelArt.CopperPatina());if(copper.HasProperty("_SpecColor"))copper.SetColor("_SpecColor",Color.black);
            var seam=Mat("Boim copper standing seam",PixelArt.Hex("a1a98a"));var pink=Mat("Boim octagonal drum plaster",new Color(.87f,.82f,.77f),PixelArt.SquarePlaster());var stone=Mat("Boim drum limestone",PixelArt.Hex("746e5d"));
            Profile("Boim octagonal drum",Vector3.zero,new[]{new Vector2(radius,0),new Vector2(radius,2.2f)},pink,root,8);
            for(int side=0;side<8;side++)C2Group("Boim drum pilaster "+side,Vector3.zero,()=>{
                Cube("drum inset stone pilaster",new Vector3(0,1.1f,radius*.94f),new Vector3(.27f,2.2f,.23f),stone,false);
                Cube("drum lower stone coping",new Vector3(0,.15f,radius*.94f),new Vector3(radius*.83f,.23f,.38f),stone,false);
            },side*45);
            var profile=new[]{new Vector2(radius*1.08f,0),new Vector2(radius*1.08f,.25f),new Vector2(radius*.98f,.65f),new Vector2(radius*.85f,1.8f),new Vector2(radius*.66f,3.0f),new Vector2(radius*.40f,4.0f),new Vector2(radius*.31f,4.25f)};
            for(int side=0;side<8;side++)C2Group("Boim drum carved medallion",Vector3.up*1.15f,()=>{
                var disc=Profile("Boim drum round stone setting",new Vector3(0,0,radius*.94f),new[]{new Vector2(.55f,0),new Vector2(.55f,.12f)},stone,root,16);disc.transform.localRotation=Quaternion.Euler(90,0,0);
                foreach(int petal in new[]{0,1,2,3,4,5,6,7}){float a=petal*Mathf.PI/4;Carved("Boim original floral stone petal",new Vector3(Mathf.Cos(a)*.3f,Mathf.Sin(a)*.3f,radius*.96f),new Vector3(.2f,.24f,.12f),stone,root);}
            },side*45+22.5f);
            Profile("Boim Renaissance eight-sided copper dome",Vector3.up*2.2f,profile,copper,root,16);
            for(int side=0;side<16;side++){
                float a=side*Mathf.PI/8;Vector3 P(float r,float y)=>new Vector3(Mathf.Cos(a)*r,2.2f+y,Mathf.Sin(a)*r);
                for(int j=1;j<profile.Length;j++)Limb("Boim copper dome raised seam",P(profile[j-1].x,profile[j-1].y),P(profile[j].x,profile[j].y),.07f,seam,root);
            }
            float r=radius*.31f;Profile("Boim lantern recessed openings",Vector3.up*6.4f,new[]{new Vector2(r,0),new Vector2(r,2.75f)},C2Dark,root,8);
            for(int side=0;side<8;side++){
                int index=side;C2Group("Boim lantern arched bay "+side,Vector3.up*6.4f,()=>{
                    var painted=Mat("Boim lantern limestone",PixelArt.Hex("9d9380"));
                    foreach(int edge in new[]{-1,1})Cube("Boim lantern upright",new Vector3(edge*r*.37f,1.25f,r*.94f),new Vector3(.15f,2.5f,.2f),painted,false);
                    C2Arch(new Vector3(0,0,r*.96f),r*.29f,1.9f,.18f,root,painted);
                },index*45+22.5f);
            }
            Profile("Boim lantern cap",Vector3.up*9.1f,new[]{new Vector2(r*1.18f,0),new Vector2(r*1.18f,.18f),new Vector2(r,.5f),new Vector2(r*.58f,1.0f),new Vector2(.18f,1.2f)},copper,root,16);
            C2Group("Boim original seated crowning silhouette",Vector3.up*10.35f,()=>{
                Cube("Boim crown seat",new Vector3(0,.15f,0),new Vector3(.7f,.3f,.65f),stone,false);
                Carved("Boim draped seated figure",new Vector3(0,.65f,0),new Vector3(.5f,.85f,.45f),stone,root);Carved("Boim crown head",new Vector3(.08f,1.23f,.05f),new Vector3(.32f,.4f,.32f),stone,root);
                Limb("Boim seated knee",new Vector3(0,.45f,0),new Vector3(.38f,.28f,.35f),.23f,stone,root);
                Limb("Boim crown slender cross",new Vector3(-.43f,.1f,0),new Vector3(-.43f,1.75f,0),.08f,stone,root);Limb("Boim crown cross arm",new Vector3(-.8f,1.4f,0),new Vector3(-.08f,1.4f,0),.08f,stone,root);
            });
            var part=root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=Vector3.up*6;trigger.size=new Vector3(radius*2.2f,12,radius*2.2f);
        }
        static void C2Boim(GeoBuilding building)
        {
            var p=building.points;float signed=0,cx=0,cz=0;
            for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;float cross=p[i]*p[j+1]-p[j]*p[i+1];signed+=cross;cx+=(p[i]+p[j])*cross;cz+=(p[i+1]+p[j+1])*cross;}
            var center=new Vector3(cx/(3*signed),0,cz/(3*signed));float sign=Mathf.Sign(signed),score=float.NegativeInfinity;Vector3 normal=Vector3.zero;
            for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;var d=new Vector3(p[j]-p[i],0,p[j+1]-p[i+1]);if(d.magnitude<4)continue;var n=new Vector3(d.z,0,-d.x).normalized*sign;float s=Vector3.Dot(n,Vector3.left);if(s>score){score=s;normal=n;}}
            var rotation=Quaternion.LookRotation(normal);var local=new float[p.Length];float width=0,depth=0;
            for(int i=0;i<p.Length;i+=2){var v=Quaternion.Inverse(rotation)*(new Vector3(p[i],0,p[i+1])-center);local[i]=v.x;local[i+1]=v.z;width=Mathf.Max(width,Mathf.Abs(v.x)*2);depth=Mathf.Max(depth,Mathf.Abs(v.z)*2);}
            var landmark=C2Group("Authored Boim Chapel OSM way/40793097",center,()=>{
                var stone=Mat("Boim supporting stone walls",PixelArt.Hex("8c7d6c"));RingWalls(local,9.5f,stone,root,false);var walls=root.GetComponentsInChildren<OcclusionPart>();var faces=new Transform[4];
                for(int side=0;side<4;side++){int f=side;bool wide=f%2==0;faces[f]=C2Group("Boim authored face "+f,Quaternion.Euler(0,f*90,0)*new Vector3(0,0,(wide?depth:width)/2),()=>BoimElevation(wide?width:depth,f==0?0:f==2?2:3),f*90);faces[f].gameObject.AddComponent<OcclusionPart>();}
                foreach(var wall in walls){var box=wall.GetComponentInChildren<BoxCollider>();var v=root.InverseTransformPoint(box.bounds.center);int side=Mathf.Abs(v.x)/(width/2)>Mathf.Abs(v.z)/(depth/2)?v.x>0?1:3:v.z>0?0:2;wall.sharedOwner=faces[side].GetComponent<OcclusionPart>();wall.transform.SetParent(faces[side],true);}
                C2Group("Boim drum cupola lantern and sculpture",Vector3.up*9.5f,()=>BoimCrown(Mathf.Min(width,depth)*.48f));
            },rotation.eulerAngles.y);
            void Inspect(string suffix,string title,string text,Vector3 point){var a=C2Inspect("map.boim."+suffix,"LV_BOIM",title,text,center+rotation*point,2.5f);a.GetComponent<MapInspection>().viewTarget=landmark;}
            Inspect("portal","Боїми · західний портал","Каплиця має насичено різьблений західний фасад. Двері в цій прогулянці зачинені; споруду можна оглянути зовні.",new Vector3(0,0,depth/2+2.1f));
            Inspect("columns","Боїми · колони та капітелі","Поглянь на виступи колон, різьблені капітелі та глибину аркових прорізів. Графіка — авторська ігрова стилізація.",new Vector3(-width*.36f,0,depth/2+2.3f));
            Inspect("reliefs","Боїми · яруси різьби","Карниз відокремлює два яруси. У різьбі можна роздивитися фігури, рослинні мотиви та глибокі аркові ніші.",new Vector3(width*.36f,0,depth/2+2.3f));
            Inspect("dome","Боїми · купол і ліхтар","Ренесансний купол стоїть на восьмерику, вище — світловий ліхтар і скульптурне завершення.",new Vector3(width/2+2.3f,0,1.3f));
            Inspect("portraits","Боїми · східний бік","На історичному східному фасаді є портретні зображення. Портрети на цій ігровій споруді — оригінальні вигадані ілюстрації.",new Vector3(0,0,-depth/2-2.1f));
            C2BoimMissions();
        }
    }
}
