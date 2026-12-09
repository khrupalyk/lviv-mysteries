using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] folkTiles=new Texture2D[6];static readonly Sprite[] folkGarden=new Sprite[4];
        public static Sprite FolkGarden(int i)
        {
            if(folkGarden[i])return folkGarden[i];var t=SampleArchitecture("ChapterTwo/folkmuseum-garden-atlas-v1",new Rect(i%2*.5f,i<2?.5f:0,.5f,.5f),112,96,true);return folkGarden[i]=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,0),60);
        }
        public static Texture2D FolkTile(int i)
        {
            if(folkTiles[i])return folkTiles[i];var t=SampleArchitecture("ChapterTwo/folkmuseum-material-atlas-v1",new Rect(i%3/3f,i<3?.5f:0,1/3f,.5f),64,64);t.wrapMode=TextureWrapMode.Repeat;return folkTiles[i]=t;
        }
    }
    public static partial class WorldBuilder
    {
        static Material FolkMat(int i)=>Mat("Folk original material "+i,Color.white,PixelArt.FolkTile(i));
        static GameObject FolkBox(string name,Vector3 p,Vector3 size,Material mat,bool collision=false)
        {
            var g=Cube(name,p,size,mat,collision);if(mat.mainTexture){var filter=g.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var uv=mesh.uv;var n=mesh.normals;
                for(int i=0;i<uv.Length;i++)uv[i]=Vector2.Scale(uv[i],Mathf.Abs(n[i].y)>.9f?new Vector2(size.x/4,size.z/2):Mathf.Abs(n[i].x)>.9f?new Vector2(size.z/4,size.y/2):new Vector2(size.x/4,size.y/2));mesh.uv=uv;filter.sharedMesh=mesh;}return g;
        }
        static void FolkRoof(string name,float width,float depth,float eave,float rise,Material mat,bool hip,Material gable)
        {
            C2Group(name,Vector3.zero,()=>{
                float x=width/2,z=depth/2,r=hip?width*.23f:x;var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
                void Plane(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float span,float slope){int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,new Vector2((span-Vector3.Distance(b,c))/8,slope/2),new Vector2((span+Vector3.Distance(b,c))/8,slope/2),new Vector2(span/4,0)});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
                float slope=Mathf.Sqrt(rise*rise+z*z);Plane(new Vector3(-x,eave,-z),new Vector3(-r,eave+rise,0),new Vector3(r,eave+rise,0),new Vector3(x,eave,-z),width,slope);Plane(new Vector3(x,eave,z),new Vector3(r,eave+rise,0),new Vector3(-r,eave+rise,0),new Vector3(-x,eave,z),width,slope);
                HillMesh("Folk source-independent roof with cross-slope courses",vertices,triangles,uv,mat,false);
                var endVertices=new List<Vector3>{new(-x,eave,z),new(-r,eave+rise,0),new(-x,eave,-z),new(x,eave,-z),new(r,eave+rise,0),new(x,eave,z)};float endSlope=hip?Mathf.Sqrt(rise*rise+(x-r)*(x-r)):rise;var endUV=new List<Vector2>{Vector2.zero,new(depth/8,endSlope/2),new(depth/4,0),Vector2.zero,new(depth/8,endSlope/2),new(depth/4,0)};HillMesh("Folk roof end courses aligned to eaves",endVertices,new List<int>{0,1,2,3,4,5},endUV,hip?mat:gable,false);
                foreach(int side in new[]{-1,1})FolkBox("Folk substantial eaves",new Vector3(0,eave-.07f,side*z),new Vector3(width+.2f,.22f,.28f),FolkMat(5));
                FolkBox("Folk capped roof ridge",new Vector3(0,eave+rise+.04f,0),new Vector3(r*2+.4f,.24f,.34f),FolkMat(5));
                if(hip){for(int band=0;band<5;band++){float t=band/5f;float y=eave+rise*t;float w=Mathf.Lerp(width,r*2,t),d=depth*(1-t);foreach(int side in new[]{-1,1})FolkBox("Folk broad thatch bundle course",new Vector3(0,y,side*d/2),new Vector3(w,.16f,.25f),mat);}}
                else foreach(int side in new[]{-1,1}){Limb("Folk gable verge timber",new Vector3(side*x,eave,-z),new Vector3(side*r,eave+rise,0),.16f,FolkMat(5),root);Limb("Folk rear verge timber",new Vector3(side*r,eave+rise,0),new Vector3(side*x,eave,z),.16f,FolkMat(5),root);}
            }).gameObject.AddComponent<OcclusionPart>();
        }
        static void FolkWindow(float x,float z,float y=1.8f,bool pale=true)
        {
            var wood=pale?Mat("Folk ivory window surrounds",PixelArt.Hex("d5c3a0")):FolkMat(1);FolkBox("Folk deep window shadow",new Vector3(x,y,z),new Vector3(1.32f,1.48f,.16f),C2Dark);
            FolkBox("Folk quiet reflected glass",new Vector3(x,y,z-.10f),new Vector3(1.05f,1.2f,.08f),Mat("Folk soft blue reflected panes",PixelArt.Hex("677b78")));
            foreach(int s in new[]{-1,1})FolkBox("Folk carved window jamb",new Vector3(x+s*.71f,y,z-.18f),new Vector3(.18f,1.75f,.27f),wood);
            foreach(int s in new[]{-1,1})FolkBox("Folk window lintel sill",new Vector3(x,y+s*.82f,z-.18f),new Vector3(1.65f,.18f,.35f),wood);
            FolkBox("Folk strong mullion",new Vector3(x,y,z-.18f),new Vector3(.1f,1.3f,.12f),FolkMat(5));FolkBox("Folk transom",new Vector3(x,y-.1f,z-.19f),new Vector3(1.15f,.09f,.13f),FolkMat(5));
        }
        static void FolkDoor(float x,float z,float height=2.5f)
        {
            FolkBox("Folk recessed threshold shadow",new Vector3(x,height/2,z),new Vector3(1.8f,height,.16f),C2Dark);FolkBox("Folk plank door",new Vector3(x,height/2,z-.11f),new Vector3(1.45f,height-.18f,.13f),FolkMat(5));
            foreach(int side in new[]{-1,1})FolkBox("Folk deep door post",new Vector3(x+side*.92f,height/2,z-.2f),new Vector3(.23f,height+.26f,.35f),FolkMat(1));FolkBox("Folk carved door lintel",new Vector3(x,height+.04f,z-.2f),new Vector3(2.14f,.3f,.4f),FolkMat(1));
            foreach(float y in new[]{.7f,1.9f})FolkBox("Folk original iron hinge",new Vector3(x-.35f,y,z-.21f),new Vector3(.83f,.09f,.06f),C2Dark);FolkBox("Folk iron latch",new Vector3(x+.45f,1.18f,z-.23f),new Vector3(.09f,.3f,.1f),C2Dark);
            FolkBox("Folk broad stone threshold",new Vector3(x,.12f,z-.42f),new Vector3(2.35f,.24f,.9f),C2Stone,true);
        }
        static void FolkCarving(Vector3 p,float width,int variant)
        {
            var a=new ArchitecturalMesh();var pale=Mat("Folk original carved honey edge",PixelArt.Hex("bd965e"));var dark=FolkMat(5);
            a.Box(dark,p,new Vector3(width,.6f,.13f));for(int i=0;i<Mathf.FloorToInt(width/.8f);i++){float x=p.x-width/2+.4f+i*.8f;float y=p.y;float z=p.z-.09f;float h=.16f+(variant%2)*.03f;a.Rod(pale,new Vector3(x-.24f,y,z),new Vector3(x,y+h,z),.07f);a.Rod(pale,new Vector3(x,y+h,z),new Vector3(x+.24f,y,z),.07f);if(variant%2==0){a.Rod(pale,new Vector3(x+.24f,y,z),new Vector3(x,y-h,z),.07f);a.Rod(pale,new Vector3(x,y-h,z),new Vector3(x-.24f,y,z),.07f);}}
            a.Build("Original fictional geometric wood carving",root);
        }
        static void FolkBody(float w,float d,float h,Material wall,bool logs,int style)
        {
            FolkBox("Folk broad stone footing",new Vector3(0,.17f,0),new Vector3(w+.35f,.34f,d+.35f),C2Stone,true);
            // Separate foreground wall groups and roof retain ground/collision when faded.
            C2Group("Folk front wall and attached trim",Vector3.zero,()=>{FolkBox("Folk front timber or plaster",new Vector3(0,h/2,-d/2),new Vector3(w,h,.3f),wall);FolkDoor(style==2?-3:0,-d/2-.2f);FolkWindow(style==2?1.4f:-w*.31f,-d/2-.2f,1.8f,style!=4);FolkWindow(w*.31f,-d/2-.2f,1.8f,style!=4);FolkCarving(new Vector3(0,h-.12f,-d/2-.23f),w-.4f,style);}).gameObject.AddComponent<OcclusionPart>();
            C2Group("Folk west wall and corner details",Vector3.zero,()=>{FolkBox("Folk west wall",new Vector3(-w/2,h/2,0),new Vector3(.3f,h,d),wall);}).gameObject.AddComponent<OcclusionPart>();
            FolkBox("Folk rear wall",new Vector3(0,h/2,d/2),new Vector3(w,h,.3f),wall);FolkBox("Folk east wall",new Vector3(w/2,h/2,0),new Vector3(.3f,h,d),wall);
            var block=new GameObject("Folk solid house collision");block.transform.SetParent(root,false);var box=block.AddComponent<BoxCollider>();box.center=new Vector3(0,h/2,0);box.size=new Vector3(w,h,d);
            if(logs)for(float y=.55f;y<h;y+=.37f)foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                var g=Profile("Folk projecting hewn log end",new Vector3(sx*(w/2-.2f),y,sz*d/2),new[]{new Vector2(.19f,0),new Vector2(.19f,.65f)},FolkMat(style==4?0:1),root,8);g.transform.localRotation=Quaternion.Euler(0,0,sx*90);
            }
        }
        static void FolkFence(Vector3 p,float length,int style=0)
        {
            var a=new ArchitecturalMesh();for(float x=-length/2;x<=length/2;x+=1.8f)a.Box(FolkMat(5),p+new Vector3(x,.65f,0),new Vector3(.14f,1.3f,.14f));
            for(int row=0;row<5;row++)for(float x=-length/2;x<length/2;x+=.9f)a.Rod(FolkMat(1),p+new Vector3(x,.25f+row*.18f,-.06f),p+new Vector3(x+.9f,.29f+row*.18f,.06f),.075f);a.Build("Original woven garden fence",root);var g=new GameObject("Folk woven fence collision");g.transform.SetParent(root,false);var c=g.AddComponent<BoxCollider>();c.center=p+Vector3.up*.65f;c.size=new Vector3(length,1.3f,.18f);
        }
        static void FolkHouse(int style)
        {
            var center=FolkMuseumMap.Houses[style];var group=C2Group("Folk authored house "+style+" "+FolkMuseumMap.Regions[style],center,()=>{
                float w=style==2?18:style==0?15:12,d=style==1?8.5f:8,h=style==4?2.8f:3.1f;var wall=style==3||style==2?FolkMat(2):FolkMat(style==4?0:1);FolkBody(w,d,h,wall,style!=2&&style!=3,style);
                FolkRoof("Folk independent foreground roof",w+1.5f,d+1.8f,h+.15f,style==0?4:3.8f,FolkMat(style==0||style==1?4:3),style==3,FolkMat(5));
                if(style==0){
                    FolkBox("Folk long gallery stone step",new Vector3(0,.12f,-d/2-1.2f),new Vector3(w+.7f,.24f,2.6f),C2Stone,true);
                    for(int i=-3;i<=3;i++){float x=i*2.2f;FolkBox("Folk gallery carved column",new Vector3(x,1.55f,-d/2-2),new Vector3(.18f,2.9f,.18f),FolkMat(1));foreach(int side in new[]{-1,1})Limb("Folk gallery forked bracket",new Vector3(x,2.2f,-d/2-2),new Vector3(x+side*.65f,2.9f,-d/2-2),.12f,FolkMat(1),root);}
                    FolkCarving(new Vector3(0,2.95f,-d/2-2),w,0);var porch=C2Group("Folk gallery separate roof",new Vector3(0,0,-d/2-1),()=>FolkRoof("Folk gallery shelter",w+1.2f,2.8f,3.15f,.65f,FolkMat(4),false,FolkMat(5)));porch.gameObject.AddComponent<OcclusionPart>();
                }
                if(style==1){C2Group("Folk third sheltering rear wing",new Vector3(0,0,5.7f),()=>{FolkBox("Folk rear service body",new Vector3(0,.9f,0),new Vector3(15,1.8f,3),FolkMat(0),true);FolkRoof("Folk third low roof",16,3.8f,1.8f,1.3f,FolkMat(4),true,FolkMat(5));});foreach(int side in new[]{-1,1}){var wing=C2Group("Folk low sheltering service wing",new Vector3(side*(w/2+1.4f),0,1.4f),()=>{FolkBox("Folk low timber service body",new Vector3(0,1,0),new Vector3(2.8f,2,8.5f),FolkMat(0),true);FolkRoof("Folk low service roof",3.6f,9.5f,1.9f,1.3f,FolkMat(4),true,FolkMat(5));});wing.gameObject.AddComponent<OcclusionPart>();}}
                if(style==2){FolkBox("Folk attached board service bay",new Vector3(w/2-2.8f,1.55f,0),new Vector3(5.4f,3.1f,d+.04f),FolkMat(5));FolkDoor(w/2-2.8f,-d/2-.3f);}
                if(style==3){FolkFence(new Vector3(-w/2-2,.02f,-d/2-1),5,3);FolkFence(new Vector3(w/2+2,.02f,-d/2-1),5,3);for(int i=-2;i<=2;i++){var peg=FolkBox("Folk projecting thatch ridge stave",new Vector3(i*1.2f,6.7f,0),new Vector3(.15f,1.6f,.15f),FolkMat(5));peg.transform.localRotation=Quaternion.Euler(25,0,i%2==0?15:-15);}}
                if(style==4){C2Group("Folk separate board store shed",new Vector3(-11,0,2),()=>{FolkBox("Folk service shed",new Vector3(0,1.15f,0),new Vector3(4,2.3f,4),FolkMat(5),true);FolkRoof("Folk shed shelter",4.6f,4.8f,2.3f,1.6f,FolkMat(3),false,FolkMat(5));});}
                foreach(int side in new[]{-1,1}){var p=new Vector3(side*(w/2-1),0,-d/2-2.6f);CWModel("FlowerPlanter",p,0,.7f);}
                FolkHouseDressing(style,w,d,h);
                C2ContactShadow(new Vector3(1,0,.3f),new Vector2(w+5,d+5));
            });var marker=group.gameObject.AddComponent<FolkHouseMarker>();marker.index=style;marker.region=FolkMuseumMap.Regions[style];
            var stop=center+new Vector3(0,.05f,style==0?-8.4f:-6.4f);var inspect=C2Inspect("map.folk.house."+style,FolkMuseumMap.Location,FolkMuseumMap.Regions[style]+" · хата",FolkMuseumMap.Notes[style],stop,3.2f).GetComponent<MapInspection>();inspect.viewTarget=group;inspect.viewYawOffset=-165;inspect.viewButtonTitle="ОГЛЯНУТИ ХАТУ";
        }
        static void FolkLane(Vector3 a,Vector3 b,float width=5)
        {
            var d=b-a;var g=FolkBox("Folk clear compacted-earth walking lane",(a+b)/2+Vector3.up*.035f,new Vector3(width,.07f,d.magnitude+.2f),Mat("Folk quiet packed-earth paths",Color.white,PixelArt.HillPath()),true);g.transform.localRotation=Quaternion.LookRotation(d);
        }
        static void C2FolkMuseum()
        {
            activeGeography=new GeoWorld{buildings=Array.Empty<GeoBuilding>(),roads=Array.Empty<GeoRoad>(),passages=Array.Empty<GeoRoad>(),pois=Array.Empty<GeoPoi>()};paving=PixelArt.Paving();
            FolkBox("Folk original exhibit ground",new Vector3(0,-.13f,0),new Vector3(180,.26f,220),Mat("Folk quiet moss grass",Color.white,PixelArt.HillGrass()),true);
            FolkLane(new Vector3(0,0,-48),new Vector3(0,0,51),6);foreach(int i in new[]{0,1,2,3})FolkLane(new Vector3(0,0,i<2?-25:6),FolkMuseumMap.Houses[i]+new Vector3(0,0,-8),4.8f);
            for(int i=0;i<5;i++)FolkHouse(i);
            int plant=0;foreach(float z in new[]{-36f,-31f,-13f,-5f,14f,22f,28f})foreach(int side in new[]{-1,1})FolkPlant(new Vector3(side*4.4f,.09f,z),plant++%4,1.05f);
            int seed=0;for(int z=-42;z<=52;z+=12)foreach(int side in new[]{-1,1})HillTree(new Vector3(side*39,0,z),seed++,.85f+(seed%3)*.1f);for(int x=-30;x<=30;x+=12){HillTree(new Vector3(x,0,55),seed++,.9f);HillTree(new Vector3(x,0,-50),seed++,.8f);}
            for(int z=-70;z<=80;z+=13)foreach(int side in new[]{-1,1}){HillTree(new Vector3(side*(52+seed%8),0,z),seed++,.9f+(seed%4)*.08f);}
            for(int x=-50;x<=50;x+=12)foreach(int side in new[]{-1,1})HillTree(new Vector3(x,0,side*73),seed++,.95f);
            foreach(int side in new[]{-1,1}){FolkFence(new Vector3(side*18,0,-40),22);C2StreetBench(new Vector3(side*8,0,-34),0);}
            C2Wayfinding(new Vector3(-5,0,-43));C2Npc("map.folk.keeper",FolkMuseumMap.Location,"Ганна · доглядачка",new Vector3(5,0,-32),3,"Ласкаво просимо до авторської експозиції! П’ять хат показують різні архітектурні силуети. Їхні плани та розміщення вигадані для гри; історичні пояснення відділені від нашої детективної історії.");
            C2Inspect("map.folk.layout",FolkMuseumMap.Location,"П’ять хат","Це умовна ігрова експозиція, а не точний план Шевченківського гаю. На міській мапі позначено вхід. Можна оглянути п’ять різних хат, пройти доріжками й повернутися до вхідної брами.",new Vector3(-4,0,-33),3);
            Portal("exit."+FolkMuseumMap.Location,ActionKind.DoorOut,"Повернутися до вхідної брами",new Vector3(0,0,-47),FolkMuseumMap.Area,"ch2.lv_shevchenkivskyi",3);C2FolkMissions();
        }
        static float FolkSegmentDistance(Vector3 p,Vector3 a,Vector3 b){var d=b-a;return Vector3.Distance(p,a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        static void C2MuseumApproach()
        {
            var geo=ChapterTwoMap.Geography(FolkMuseumMap.Area);activeGeography=geo;paving=PixelArt.Paving();var d=FolkMuseumMap.Details;var b=geo.bounds;
            FolkBox("Museum source approach ground",new Vector3((b[0]+b[1])/2,-.13f,(b[2]+b[3])/2),new Vector3(b[1]-b[0]+20,.26f,b[3]-b[2]+20),Mat("Museum approach quiet park ground",Color.white,PixelArt.HillGrass()),true);
            foreach(var road in geo.roads)CreateRoad(road);ChapterTwoAreas(geo);foreach(var building in geo.buildings)if(!d.suppressGenericBuildings.Contains(building.id))CreateBuilding(building,building.styleIndex);
            int seed=0;foreach(var t in geo.treeAnchors??Array.Empty<SvobodyTree>()){var p=new Vector3(t.x,0,t.z);if(Vector3.Distance(p,d.gate.Position)<9||Vector3.Distance(p,d.arrival.Position)<6||!C2Clear(p,1.2f)||geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(i=>FolkSegmentDistance(p,new Vector3(r.points[i*2],0,r.points[i*2+1]),new Vector3(r.points[i*2+2],0,r.points[i*2+3]))<r.width*.5f+2)))continue;HillTree(p,seed++,.95f);}
            for(int row=0;row<3;row++)foreach(int side in new[]{-1,1}){var p=d.gate.Position+Quaternion.Euler(0,d.yaw,0)*new Vector3(side*(13+row*5),0,-7-row*7);p.y=0;if(C2Clear(p,1)&&!geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(i=>FolkSegmentDistance(p,new Vector3(r.points[i*2],0,r.points[i*2+1]),new Vector3(r.points[i*2+2],0,r.points[i*2+3]))<r.width/2+3)))HillTree(p,seed++,.95f);}
            // Authored planting gives the public approach depth; imported footprint
            // and road clearances still decide where trunks may stand.
            for(int xx=-4;xx<=4;xx++)for(int zz=-4;zz<=4;zz++){var p=d.gate.Position+new Vector3(xx*11+(zz%2)*3,0,zz*11);p.y=0;if(Vector3.Distance(p,d.gate.Position)<10||Vector3.Distance(p,d.arrival.Position)<7||!C2Clear(p,1.2f)||geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(i=>FolkSegmentDistance(p,new Vector3(r.points[i*2],0,r.points[i*2+1]),new Vector3(r.points[i*2+2],0,r.points[i*2+3]))<r.width/2+3)))continue;HillTree(p,seed++,.9f+(seed%4)*.06f);}
            foreach(var ring in d.museumRings)for(int i=0;i<ring.points.Length;i+=2){int j=(i+2)%ring.points.Length;var start=new Vector3(ring.points[i],0,ring.points[i+1]);var finish=new Vector3(ring.points[j],0,ring.points[j+1]);var delta=finish-start;int pieces=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/2));for(int n=0;n<pieces;n++){var mid=Vector3.Lerp(start,finish,(n+.5f)/pieces);if(mid.x<b[0]-1||mid.x>b[1]+1||mid.z<b[2]-1||mid.z>b[3]+1||Vector2.Distance(new Vector2(mid.x,mid.z),new Vector2(d.gate.x,d.gate.z))<3.3f)continue;float length=delta.magnitude/pieces;C2Group("Museum source boundary fence relation18986322",mid,()=>FolkFence(Vector3.zero,length),-Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg);}}
            var q=Quaternion.Euler(0,d.yaw,0);C2Group("Museum original game threshold at source gate",d.gate.Position,()=>{foreach(int side in new[]{-1,1}){FolkBox("Museum low gate stone pier",new Vector3(side*3,1.3f,0),new Vector3(.9f,2.6f,.9f),C2Stone,true);FolkBox("Museum open gate timber post",new Vector3(side*3,3,0),new Vector3(.25f,1.1f,.25f),FolkMat(5));}FolkBox("Museum original tree-sign header",new Vector3(0,3.5f,0),new Vector3(6.7f,.7f,.3f),FolkMat(5));FolkCarving(new Vector3(0,3.5f,-.2f),5.6f,1);},d.yaw);
            foreach(int side in new[]{-1,1})C2StreetBench(d.gate.Position+q*new Vector3(side*8,0,5),d.yaw);C2Wayfinding(d.arrival.Position+Vector3.right*4);
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)FolkPlant(d.gate.Position+q*new Vector3(side*(5.8f+i*2),0,1.7f),i%4,1.2f);
            C2Inspect("map.folk.approach",FolkMuseumMap.Location,"Шевченківський гай · вхід","Положення брами й підхід спираються на локальні дані OpenStreetMap. Вигляд порога стилізовано для гри. За брамою — п’ять авторських архітектурних зразків з умовним планом.",d.outside.Position+q*Vector3.right*3,3.2f);
            Portal("entry."+FolkMuseumMap.Location,ActionKind.DoorIn,"Оглянути експозицію гаю",d.outside.Position,FolkMuseumMap.Scene,"ch2.entry",3.5f);
            Portal("ch2.museum.return",ActionKind.DoorOut,"Перейти до Старого міста",d.arrival.Position,"OldTown","ch2.museum.return",4);
        }
    }
}
