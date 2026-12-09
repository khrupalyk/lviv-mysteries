using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material C2Wood=>Mat("ChapterTwo carved walnut",Color.white,PixelArt.CarvedWalnut());
        static Material C2Stone=>Mat("ChapterTwo warm limestone",Color.white,PixelArt.CarvedLimestone());
        static Material C2Dark=>Mat("ChapterTwo deep walnut",PixelArt.Hex("473735"));
        static Material C2Brass=>Mat("ChapterTwo aged brass",PixelArt.Hex("bf955a"));
        static Sprite chapterContactShadow;
        static void C2ContactShadow(Vector3 p,Vector2 size)
        {
            if(chapterContactShadow==null)chapterContactShadow=PixelArt.SoftDisc(new Color(.13f,.11f,.15f,.32f));
            var g=new GameObject("authored contact shading",typeof(SpriteRenderer));g.transform.SetParent(root,false);g.transform.localPosition=p+Vector3.up*.14f;g.transform.localRotation=Quaternion.Euler(90,0,0);g.transform.localScale=new Vector3(size.x/4,size.y/4,1);g.GetComponent<SpriteRenderer>().sprite=chapterContactShadow;
        }
        static void C2Table(Vector3 p){C2ContactShadow(p,new Vector2(4,3.5f));CWTable(p);C2TableFinishing(p);}
        static Transform C2Group(string name,Vector3 p,Action make,float yaw=0)
        {
            var previous=root;var g=new GameObject(name).transform;g.SetParent(previous,false);root=g;make();root=previous;g.localPosition=p;g.localRotation=Quaternion.Euler(0,yaw,0);return g;
        }
        static void C2Wayfinding(Vector3 p)
        {
            C2Group("authored district wayfinding",p,()=>{
                Cube("wayfinding post",new Vector3(0,1.25f,0),new Vector3(.16f,2.5f,.16f),C2Dark,false);
                Cube("carved direction board",new Vector3(0,2.3f,0),new Vector3(2.4f,1,.16f),C2Wood,false);
                foreach(float x in new[]{-.8f,-.5f,-.2f})Cube("city symbol column",new Vector3(x,2.2f,.12f),new Vector3(.11f,.44f,.06f),C2Stone,false);
                Cube("city symbol cornice",new Vector3(-.5f,2.5f,.12f),new Vector3(.85f,.12f,.06f),C2Stone,false);
                Cube("direction arrow shaft",new Vector3(.48f,2.3f,.12f),new Vector3(.7f,.13f,.06f),C2Brass,false);
                foreach(int side in new[]{-1,1}){var tip=Cube("direction arrow head",new Vector3(.81f,2.3f+side*.13f,.12f),new Vector3(.4f,.13f,.06f),C2Brass,false);tip.transform.localRotation=Quaternion.Euler(0,0,-side*40);}
            },225);
        }
        static WorldAction C2Inspect(string id,string poi,string title,string text,Vector3 p,float range=3)
        {
            var a=Action(id,ActionKind.Chapter,"Оглянути: "+title,p,range);var m=a.gameObject.AddComponent<MapInspection>();m.poiId=poi;m.title=title;m.text=text;return a;
        }
        static void C2Npc(string id,string poi,string name,Vector3 p,int role,string line)
        {
            var a=C2Inspect(id,poi,name,line,p);a.prompt="Поговорити: "+name;var art=new GameObject("Original fictional resident");art.transform.SetParent(a.transform,false);art.transform.localScale=Vector3.one*1.3f;art.AddComponent<SpriteRenderer>().sprite=PixelArt.DistrictResident(id);art.AddComponent<ChapterBillboard>();
        }
        static GameObject PassageWall(Vector3 a,Vector3 b,float height,Material material,Quaternion q,Transform parent,out bool passage)
        {
            var d=b-a;float length=d.magnitude;var cuts=new List<Vector2>();
            foreach(var path in activeGeography?.passages??Array.Empty<GeoRoad>())for(int i=0;i<path.points.Length-2;i+=2){
                var c=new Vector3(path.points[i],0,path.points[i+1]);var e=new Vector3(path.points[i+2],0,path.points[i+3]);var v=e-c;
                float cross=d.x*v.z-d.z*v.x;if(Mathf.Abs(cross)<.001f)continue;
                var off=c-a;float t=(off.x*v.z-off.z*v.x)/cross,u=(off.x*d.z-off.z*d.x)/cross;
                if(t<0||t>1||u<-.03f||u>1.03f)continue;
                float half=path.width*.5f;cuts.Add(new Vector2(Mathf.Max(0,t*length-half),Mathf.Min(length,t*length+half)));
            }
            passage=cuts.Count>0;float bottom=passage?3.4f:0;
            var wall=Cube("plaster wall",(a+b)*.5f+Vector3.up*(height+bottom)*.5f,new Vector3(length,height-bottom,.18f),material,true,parent);wall.transform.rotation=q;
            if(!passage)return wall;
            cuts.Sort((x,y)=>x.x.CompareTo(y.x));float at=0;
            void Pier(float left,float right){if(right-left<.05f)return;var g=Cube("passage ground pier",a+d*((left+right)*.5f/length)+Vector3.up*1.7f,new Vector3(right-left,3.4f,.18f),material,true,parent);g.transform.rotation=q;}
            foreach(var cut in cuts){Pier(at,cut.x);at=Mathf.Max(at,cut.y);}Pier(at,length);return wall;
        }
        static void ChapterTwoAreas(GeoWorld geo)
        {
            foreach(var area in geo.areas??Array.Empty<GeoArea>()){
                var g=new GameObject("OSM pedestrian area "+area.id,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root);var v=new Vector3[area.roofVertices.Length/2];var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++){v[i]=new Vector3(area.roofVertices[i*2],.085f,area.roofVertices[i*2+1]);uv[i]=new Vector2(v[i].x,v[i].z)*PavingUvPerMeter;}
                var m=new Mesh{name=g.name};m.vertices=v;m.uv=uv;m.triangles=area.roofTriangles;m.RecalculateNormals();g.GetComponent<MeshFilter>().sharedMesh=m;g.GetComponent<Renderer>().sharedMaterial=Mat("cobblestone",Color.white,paving);
            }
        }
        static void C2Arch(Vector3 p,float radius,float spring,float thickness,Transform parent,Material material)
        {
            int segments=12;var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int n=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            for(int i=0;i<segments;i++){
                float a=i*Mathf.PI/segments,b=(i+1)*Mathf.PI/segments;Vector3 P(float angle,float r,float z)=>p+new Vector3(Mathf.Cos(angle)*r,spring+Mathf.Sin(angle)*r,z);
                var a0=P(a,radius,-thickness/2);var a1=P(a,radius+.3f,-thickness/2);var b0=P(b,radius,-thickness/2);var b1=P(b,radius+.3f,-thickness/2);var back=Vector3.forward*thickness;
                Quad(a0,b0,b1,a1);Quad(a1+back,b1+back,b0+back,a0+back);Quad(a0,a0+back,b0+back,b0);Quad(a1,b1,b1+back,a1+back);
            }
            var mesh=new Mesh{name="Segmented masonry arch"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        static void C2Column(Vector3 p,float height,float radius=.25f)
        {
            Profile("moulded column",p,new[]{new Vector2(radius*1.6f,0),new Vector2(radius*1.6f,.18f),new Vector2(radius*1.25f,.25f),new Vector2(radius,.4f),new Vector2(radius*.82f,height-.45f),new Vector2(radius*1.25f,height-.3f),new Vector2(radius*1.6f,height-.15f),new Vector2(radius*1.6f,height)},C2Stone,root,10);
            var collision=new GameObject("column collision");collision.transform.SetParent(root);collision.transform.position=p+Vector3.up*height*.5f;collision.AddComponent<BoxCollider>().size=new Vector3(radius*2,height,radius*2);
        }
        static void C2ArcadeSpandrel(Vector3 p)
        {
            // Solid masonry above each arch, with a readable pale face and a darker gallery behind.
            var vertices=new List<Vector3>();var triangles=new List<int>();var normals=new List<Vector3>();
            for(int side=-1;side<=1;side+=2)for(int i=0;i<12;i++){
                float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;int n=vertices.Count;
                vertices.AddRange(new[]{p+new Vector3(Mathf.Cos(a)*1.95f,2.1f+Mathf.Sin(a)*1.95f,side*.28f),p+new Vector3(Mathf.Cos(b)*1.95f,2.1f+Mathf.Sin(b)*1.95f,side*.28f),p+new Vector3(Mathf.Cos(b)*1.95f,4.1f,side*.28f),p+new Vector3(Mathf.Cos(a)*1.95f,4.1f,side*.28f)});
                for(int k=0;k<4;k++)normals.Add(Vector3.forward*side);
                if(side==1)triangles.AddRange(new[]{n+2,n+1,n,n+3,n+2,n});else triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            var mesh=new Mesh{name="courtyard stone spandrel"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);var stoneUV=new Vector2[vertices.Count];for(int i=0;i<stoneUV.Length;i++)stoneUV[i]=new Vector2(vertices[i].x,vertices[i].y)*.24f;mesh.uv=stoneUV;
            var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=Mat("courtyard pale spandrel",Color.white,PixelArt.Environment14(0));
        }
        static void C2Picture(string name,Vector3 p,Vector2 size,int tile,float yaw=180,Texture2D artwork=null)
        {
            var q=Quaternion.Euler(0,yaw,0);var back=Cube("carved picture frame "+name,p,new Vector3(size.x+.22f,size.y+.22f,.13f),C2Wood,false);back.transform.rotation=q;
            PaintedPanel("original illustration "+name,p+q*Vector3.forward*.1f,q,size,artwork?artwork:PixelArt.ChapterPaint(tile),root);
            foreach(int side in new[]{-1,1}){var rail=Cube("picture gilt frame",p+q*new Vector3(side*(size.x/2+.08f),0,.09f),new Vector3(.07f,size.y+.2f,.07f),C2Brass,false);rail.transform.rotation=q;}
        }
        static void C2Floor(float width,float depth,bool courtyard=false)
        {
            var g=Cube("patterned tiled floor",new Vector3(0,-.12f,0),new Vector3(width,.24f,depth),courtyard?Mat("courtyard pale paving",Color.white,PixelArt.Environment14(4)):Mat("ChapterTwo encaustic tiles",Color.white,PixelArt.QuietCafeTiles()));
            var m=g.GetComponent<MeshFilter>().mesh;var vertices=m.vertices;var uv=m.uv;for(int i=0;i<uv.Length;i++){var p=g.transform.TransformPoint(vertices[i]);uv[i]=new Vector2(p.x,p.z)*(courtyard?.28f:.45f);}m.uv=uv;
        }
        static void C2BookStack(Vector3 p,int variant)
        {
            string[] colors={"834f46","405b57","a27b41","4f596f","806178"};int count=3+variant%4;
            for(int i=0;i<count;i++){
                var mat=Mat("original book binding "+(variant+i)%5,PixelArt.Hex(colors[(variant+i)%5]));float width=.56f+(i%3)*.1f;var q=Quaternion.Euler(0,(variant%3-1)*8+i*4,0);
                var pages=Cube("aged book pages",p+Vector3.up*(i*.15f+.065f),new Vector3(width,.105f,.45f),Mat("book ivory pages",PixelArt.Paper),false);pages.transform.rotation=q;
                foreach(float y in new[]{.005f,.127f}){var cover=Cube("original embossed book cover",p+Vector3.up*(i*.15f+y),new Vector3(width+.045f,.025f,.49f),mat,false);cover.transform.rotation=q;}
                var spine=Cube("book bound spine",p+q*new Vector3(0,i*.15f+.065f,-.245f),new Vector3(width+.03f,.15f,.04f),mat,false);spine.transform.rotation=q;
            }
        }
        static void C2Stall(int variant)
        {
            C2StallFinishing(variant);
            C2ContactShadow(new Vector3(.35f,0,-.2f),new Vector2(4.7f,3));
            Cube("market trestle top",new Vector3(0,1.05f,0),new Vector3(3.3f,.15f,1.5f),C2Wood);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Cube("trestle leg",new Vector3(x*1.25f,.5f,z*.5f),new Vector3(.16f,1,.16f),C2Dark,false);
            Cube("table rear stretcher",new Vector3(0,.3f,.5f),new Vector3(2.6f,.14f,.14f),C2Dark,false);
            C2BookStack(new Vector3(-1,1.14f,-.15f),variant);C2BookStack(new Vector3(0,1.14f,-.15f),variant+2);
            if(variant<6)C2BookStack(new Vector3(1,1.14f,-.15f),variant+4);
            if(variant%3==0){
                foreach(int x in new[]{-1,1})Cube("awning timber mast",new Vector3(x*1.55f,1.65f,.6f),new Vector3(.11f,3.3f,.11f),C2Dark,false);
                for(int stripe=0;stripe<8;stripe++){var c=Cube("market striped cloth",new Vector3(-1.4f+stripe*.4f,3.25f,0),new Vector3(.4f,.06f,2.2f),stripe%2==0?C2Stone:Mat("market sage canvas",PixelArt.Green),false);c.transform.rotation=Quaternion.Euler(-8,0,0);}
            }
            if(variant%2==0){Cube("book crate",new Vector3(1.8f,.3f,.5f),new Vector3(.75f,.6f,.65f),C2Wood);PaintedPanel("upright vintage book spines",new Vector3(1.8f,.65f,.16f),Quaternion.Euler(0,180,0),new Vector2(.7f,.65f),PixelArt.ChapterPaint(2),root);}
            if(variant%2==1){
                Cube("raised book display backing",new Vector3(0,1.85f,.58f),new Vector3(2.9f,1.3f,.12f),C2Wood,false);
                PaintedPanel("upright original market bindings",new Vector3(0,1.85f,.49f),Quaternion.Euler(0,180,0),new Vector2(2.7f,1.15f),PixelArt.ChapterPaint(2),root);
            }
            if(variant%3==1){
                Cube("postcard rack",new Vector3(1,1.55f,-.05f),new Vector3(.7f,.8f,.08f),C2Wood,false);
                PaintedPanel("original roofscape postcard",new Vector3(1,1.55f,-.10f),Quaternion.Euler(0,180,0),new Vector2(.62f,.72f),PixelArt.ChapterPaint(4),root);
            }
            if(variant%4==0){var record=Profile("vintage record",new Vector3(.9f,1.16f,0),new[]{new Vector2(.33f,0),new Vector2(0,0)},C2Dark,root,20);Profile("record label",record.transform.position+Vector3.up*.01f,new[]{new Vector2(.11f,0),new Vector2(0,0)},C2Brass,root,12);}
            C2StallArt14(variant);
        }
        static void C2Fedorov()
        {
            C2ContactShadow(new Vector3(.3f,0,-.3f),new Vector2(5.5f,5.5f));C2PrinterDetails();
            var bronze=E14Bronze;
            Cube("monument granite foundation",new Vector3(0,.22f,0),new Vector3(4.4f,.44f,4.4f),C2Stone);
            Cube("monument granite pedestal",new Vector3(0,1.05f,0),new Vector3(2.8f,1.5f,2.8f),Mat("monument granite",PixelArt.Hex("77786b")));
            Profile("printer long robe",new Vector3(0,1.8f,0),new[]{new Vector2(.8f,0),new Vector2(.75f,.3f),new Vector2(.57f,1.4f),new Vector2(.65f,2.7f),new Vector2(.42f,3)},bronze,root,10);
            for(int i=-2;i<=2;i++)Limb("robe fold",new Vector3(i*.2f,1.9f,-.6f),new Vector3(i*.13f,4.4f,-.42f),.09f,Mat("Environment14 raised robe patina",PixelArt.Hex("7b785a")),root);
            Carved("printer head",new Vector3(0,5.2f,-.1f),new Vector3(.65f,.85f,.64f),bronze,root);Carved("printer beard",new Vector3(0,4.96f,-.35f),new Vector3(.5f,.56f,.35f),bronze,root);
            Limb("extended left arm",new Vector3(-.48f,4.4f,0),new Vector3(-1.35f,3.6f,-.15f),.35f,bronze,root);Carved("open printer hand",new Vector3(-1.48f,3.55f,-.2f),new Vector3(.36f,.18f,.46f),bronze,root);
            Limb("book arm",new Vector3(.5f,4.4f,0),new Vector3(.85f,3.85f,-.48f),.34f,bronze,root);C2FedorovArt14();
        }
        static void ChapterTwoFrontage(ChapterTwoLocation location,Vector3 center,float width,float height,Quaternion q,Transform parent)
        {
            parent.name="Authored frontage "+location.id;
            void B(string name,Vector3 p,Vector3 size,Material mat){var g=Cube(name,center+q*p,size,mat,false,parent);g.transform.rotation=q;}
            B("painted stone base",new Vector3(0,.65f,.16f),new Vector3(width,1.3f,.28f),C2Stone);
            int rows=Mathf.Clamp(Mathf.FloorToInt((height-1.7f)/3.5f),1,3);
            for(int row=1;row<=rows;row++){
                B("merchant stringcourse",new Vector3(0,row*4.15f,.25f),new Vector3(width,.24f,.5f),C2Stone);
                int count=location.id=="LV_ITALIAN_COURTYARD"?6:Mathf.Max(1,Mathf.FloorToInt(width/3.2f));for(int i=0;i<count;i++){float x=(i+.5f)*width/count-width/2;if(row==1&&Mathf.Abs(x)<2.5f)continue;SquareWindow(center+q*new Vector3(x,row*3.5f,.3f),q,parent,2);
                    if(location.id=="LV_ITALIAN_COURTYARD")foreach(int side in new[]{-1,1}){var ped=Cube("Kornyakt window pediment",center+q*new Vector3(x+side*.56f,row*3.5f+1.25f,.42f),new Vector3(1.3f,.18f,.4f),C2Stone,false,parent);ped.transform.rotation=q*Quaternion.Euler(0,0,-side*19);}
                }
            }
            B("deep carved entrance",new Vector3(0,1.8f,.35f),new Vector3(2.9f,3.6f,.5f),C2Dark);
            PaintedPanel("carved walnut portal",center+q*new Vector3(0,1.8f,.63f),q,new Vector2(2.6f,3.5f),PixelArt.Painted(7),parent);
            var prev=root;root=parent;
            foreach(int side in new[]{-1,1})B("portal stone pilaster",new Vector3(side*1.6f,1.9f,.55f),new Vector3(.38f,3.8f,.62f),C2Stone);
            var arch=new GameObject("authored entrance arch").transform;arch.SetParent(parent);arch.position=center;arch.rotation=q;C2Arch(new Vector3(0,0,.5f),1.4f,3.2f,.65f,arch,C2Stone);
            B("original venue sign",new Vector3(0,5.4f,.47f),new Vector3(Mathf.Min(width-.4f,5.2f),.8f,.25f),C2Dark);
            if(location.id=="LV_ITALIAN_COURTYARD"){
                for(int band=0;band<Mathf.FloorToInt(height/.65f);band++)B("palace fine rustication",new Vector3(0,.4f+band*.65f,.11f),new Vector3(width,.055f,.055f),C2Stone);
                B("Kornyakt sculptural parapet",new Vector3(0,height+.38f,.2f),new Vector3(width,.75f,.55f),C2Stone);
                for(int i=0;i<5;i++){float x=-width*.4f+i*width*.2f;B("parapet sculptural pedestal",new Vector3(x,height+.95f,.2f),new Vector3(.45f,.4f,.5f),C2Stone);B("original parapet finial",new Vector3(x,height+1.35f,.2f),new Vector3(.27f,.45f,.3f),C2Brass);}
            }else if(location.id=="LV_VIRMENKA"){
                B("original coffee cup sign",new Vector3(0,5.35f,.72f),new Vector3(.7f,.5f,.1f),C2Brass);B("cup sign saucer",new Vector3(0,5.03f,.74f),new Vector3(.95f,.08f,.1f),C2Brass);
                B("cup sign handle",new Vector3(.45f,5.4f,.74f),new Vector3(.2f,.3f,.1f),C2Brass);
                for(int i=-1;i<=1;i++)B("fictional coffee steam sign",new Vector3(i*.2f,5.85f,.74f),new Vector3(.06f,.28f,.1f),C2Brass);
                B("cafe entrance canopy",new Vector3(0,4.95f,1),new Vector3(4,.15f,1.7f),Mat("Virmenka burgundy canopy",PixelArt.Hex("795250")));
            }else if(location.id=="LV_DZYGA"){
                PaintedPanel("original gallery exterior placard",center+q*new Vector3(Mathf.Min(2.6f,width/2-.7f),2.15f,.38f),q,new Vector2(1.1f,1.6f),PixelArt.ChapterPaint(9),parent);
                foreach(int side in new[]{-1,1})B("gallery sign square frame",new Vector3(side*.35f,5.4f,.72f),new Vector3(.07f,.65f,.08f),C2Brass);
                foreach(int side in new[]{-1,1})B("gallery sign square frame",new Vector3(0,5.4f+side*.3f,.72f),new Vector3(.75f,.07f,.08f),C2Brass);
            }else{
                B("original bench sign seat",new Vector3(0,5.25f,.72f),new Vector3(1,.12f,.1f),C2Brass);B("original bench sign back",new Vector3(0,5.55f,.72f),new Vector3(1,.2f,.1f),C2Brass);
                foreach(int side in new[]{-1,1})B("original bench sign leg",new Vector3(side*.36f,5.12f,.72f),new Vector3(.08f,.3f,.1f),C2Brass);
            }
            root=prev;
        }
        static void MergeAuthoredFrontage(Transform building,string id)
        {
            var location=Array.Find(ChapterTwoMap.Locations,p=>p.enabled&&p.buildingId==id&&p.facadeEdges!=null&&p.facadeEdges.Length>1);if(location==null)return;
            var primary=building.Find("Authored frontage "+location.id);if(primary==null)return;
            foreach(var part in building.GetComponentsInChildren<OcclusionPart>())if(part.name=="Authored frontage continuation "+location.id){part.sharedOwner=primary.GetComponent<OcclusionPart>();part.transform.SetParent(primary,true);}
        }
    }
}
