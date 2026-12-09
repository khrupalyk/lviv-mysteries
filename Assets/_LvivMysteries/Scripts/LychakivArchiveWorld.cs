using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material ArchiveMat(int i)=>Mat("Archive original painted material "+i,Color.white,PixelArt.ArchiveTile(i));
        static Material ArchiveIron=>Mat("Archive gateway muted green iron",PixelArt.Hex("586b5a"));
        static void ArchivePointedArch(float x,float radius,float spring,float thickness,float depth)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{new Vector2(a.x,a.y)*.4f,new Vector2(b.x,b.y)*.4f,new Vector2(c.x,c.y)*.4f,new Vector2(d.x,d.y)*.4f});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            Vector3 P(int side,int step,float r,float z){float a=step*Mathf.PI/36;return new Vector3(x+side*r*(2*Mathf.Cos(a)-1),spring+2*r*Mathf.Sin(a),z);}
            foreach(int side in new[]{-1,1})for(int i=0;i<12;i++){
                var a=P(side,i,radius,depth/2);var b=P(side,i+1,radius,depth/2);var c=P(side,i+1,radius+thickness,depth/2);var d=P(side,i,radius+thickness,depth/2);var back=Vector3.back*depth;
                if(side<0){Quad(a,b,c,d);Quad(d+back,c+back,b+back,a+back);}else{Quad(d,c,b,a);Quad(a+back,b+back,c+back,d+back);}Quad(a,a+back,b+back,b);Quad(d,c,c+back,d+back);
            }
            HillMesh("Archive original pointed stone arch",vertices,triangles,uv,ArchiveMat(2),false);
            foreach(int side in new[]{-1,1})FolkBox("Archive deep carved arch jamb",new Vector3(x+side*(radius+thickness/2),spring/2,0),new Vector3(thickness,spring,depth),ArchiveMat(2),false);
        }
        static void ArchiveGateCrown(float x,float radius,float spring,float peak)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            Vector3 P(int side,int step){float a=step*Mathf.PI/36;return new Vector3(x+side*radius*(2*Mathf.Cos(a)-1),spring+2*radius*Mathf.Sin(a),.12f);}
            foreach(int side in new[]{-1,1})for(int i=0;i<12;i++){
                var a=P(side,i);var b=P(side,i+1);float Top(float xx)=>peak-Mathf.Abs(xx-x)*.78f;var c=new Vector3(b.x,Top(b.x),b.z);var d=new Vector3(a.x,Top(a.x),a.z);int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{new Vector2(a.x,a.y)*.35f,new Vector2(b.x,b.y)*.35f,new Vector2(c.x,c.y)*.35f,new Vector2(d.x,d.y)*.35f});tris.AddRange(side<0?new[]{n,n+1,n+2,n,n+2,n+3}:new[]{n+2,n+1,n,n+3,n+2,n});
            }
            HillMesh("Archive stone pointed spandrel",vertices,tris,uv,ArchiveMat(2),false);
            foreach(int side in new[]{-1,1})Limb("Archive gable stone coping",new Vector3(x,peak+.08f,.27f),new Vector3(x+side*radius,peak-radius*.78f+.08f,.27f),.23f,C2Stone,root);
        }
        static Transform ArchiveGateway(Vector3 position,float yaw)
        {
            return C2Group("Original Lychakiv game gateway at source foot gate1630255425",position,()=>{
                foreach(int side in new[]{-1,1})foreach(float x in new[]{3.25f,7.1f}){
                    float height=x<4?7.1f:4.5f;FolkBox("Archive gate substantial stone pier",new Vector3(side*x,height/2,0),new Vector3(x<4?1.45f:1.1f,height,1),ArchiveMat(2));
                    foreach(float y in new[]{.25f,.55f,height-.3f,height})FolkBox("Archive gate layered pier moulding",new Vector3(side*x,y,.04f),new Vector3(x<4?1.7f:1.4f,.18f,1.2f),C2Stone,false);
                    if(x<4){ArchivePointedArch(side*x,.42f,6.45f,.16f,.35f);Profile("Archive slender stone pinnacle",new Vector3(side*x,7.7f,0),new[]{new Vector2(.55f,0),new Vector2(.45f,.3f),new Vector2(.34f,.7f),new Vector2(.06f,2.6f)},ArchiveMat(2),root,4);}
                    else Profile("Archive outer gate finial",new Vector3(side*x,height,0),new[]{new Vector2(.27f,0),new Vector2(.15f,.4f),new Vector2(.04f,1.4f)},C2Stone,root,4);
                }
                ArchivePointedArch(0,2.45f,2.7f,.28f,.85f);ArchiveGateCrown(0,2.76f,2.7f,9.5f);Profile("Archive central stone finial",new Vector3(0,9.5f,0),new[]{new Vector2(.24f,0),new Vector2(.14f,.5f),new Vector2(.04f,1.6f)},C2Stone,root,6);
                foreach(int side in new[]{-1,1}){ArchivePointedArch(side*5.25f,1.25f,2.45f,.22f,.65f);ArchiveGateCrown(side*5.25f,1.5f,2.45f,6.1f);}
                foreach(float x in new[]{-5.25f,0,5.25f}){
                    float r=x==0?2.35f:1.2f;for(float offset=-r;offset<=r;offset+=.32f)FolkBox("Archive green gate vertical bars",new Vector3(x+offset,1.85f,.08f),new Vector3(.09f,3.7f,.1f),ArchiveIron,false);
                    foreach(float y in new[]{.3f,1.4f,3.6f})FolkBox("Archive green gate transverse rails",new Vector3(x,y,.12f),new Vector3(r*2,.12f,.16f),ArchiveIron,false);
                }
                Profile("Archive original circular leaf medallion",new Vector3(0,8.0f,.27f),new[]{new Vector2(.55f,0),new Vector2(.48f,.13f)},C2Stone,root,16).transform.localRotation=Quaternion.Euler(90,0,0);
                foreach(int side in new[]{-1,1})Carved("Archive invented abstract medallion leaf",new Vector3(side*.17f,8,.47f),new Vector3(.18f,.48f,.16f),C2Stone,root);
                // This quiet boundary is scenery; the game portal opens a fictional
                // archive and never lets the player manipulate or collect graves.
                var barrier=new GameObject("Closed cemetery threshold collision");barrier.transform.SetParent(root,false);var box=barrier.AddComponent<BoxCollider>();box.center=new Vector3(0,2,0);box.size=new Vector3(15.5f,4,.65f);
            },yaw);
        }
        static void C2LychakivApproach()
        {
            var geo=ChapterTwoMap.Geography(LychakivArchiveMap.Area);activeGeography=geo;paving=PixelArt.Paving();var d=LychakivArchiveMap.Details;var bounds=geo.bounds;
            FolkBox("Lychakiv public approach ground",new Vector3((bounds[0]+bounds[1])/2,-.13f,(bounds[2]+bounds[3])/2),new Vector3(bounds[1]-bounds[0]+20,.26f,bounds[3]-bounds[2]+20),Mat("Archive quiet moss ground",Color.white,PixelArt.HillGrass()),true);
            foreach(var road in geo.roads){bool cemetery=true;for(int i=0;i<road.points.Length;i+=2)if(!LychakivArchiveMap.InsideCemetery(road.points[i],road.points[i+1]))cemetery=false;if(!cemetery)CreateRoad(road);}
            ChapterTwoAreas(geo);foreach(var b in geo.buildings)if(!d.suppressGenericBuildings.Contains(b.id))CreateBuilding(b,b.styleIndex);
            int seed=0;for(int x=-5;x<=5;x++)for(int z=-5;z<=5;z++){
                var p=d.gate.Position+new Vector3(x*11+(z%2)*2.7f,0,z*11);p.y=0;
                if(Vector3.Distance(p,d.gate.Position)<13||Vector3.Distance(p,d.arrival.Position)<7||!C2Clear(p,1.2f)||geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(i=>FolkSegmentDistance(p,new Vector3(r.points[i*2],0,r.points[i*2+1]),new Vector3(r.points[i*2+2],0,r.points[i*2+3]))<r.width/2+2.8f)))continue;HillTree(p,seed++,1.05f+(seed%4)*.06f);
            }
            foreach(var ring in d.cemeteryRings)for(int i=0;i<ring.points.Length;i+=2){
                int j=(i+2)%ring.points.Length;var a=new Vector3(ring.points[i],0,ring.points[i+1]);var b=new Vector3(ring.points[j],0,ring.points[j+1]);int count=Mathf.CeilToInt(Vector3.Distance(a,b)/2);
                for(int n=0;n<count;n++){var p=Vector3.Lerp(a,b,(n+.5f)/count);if(p.x<bounds[0]||p.x>bounds[1]||p.z<bounds[2]||p.z>bounds[3])continue;var barrier=new GameObject("Source cemetery boundary collision");barrier.transform.SetParent(root,false);barrier.transform.localPosition=p+Vector3.up;barrier.transform.localRotation=Quaternion.Euler(0,-Mathf.Atan2(b.z-a.z,b.x-a.x)*Mathf.Rad2Deg,0);barrier.AddComponent<BoxCollider>().size=new Vector3(Vector3.Distance(a,b)/count+.08f,2,.4f);if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(d.gate.x,d.gate.z))<8.2f)continue;C2Group("Lychakiv source boundary quiet brick wall",p,()=>{FolkBox("Archive source boundary wall",new Vector3(0,1.1f,0),new Vector3(Vector3.Distance(a,b)/count+.06f,2.2f,.4f),Mat("Archive boundary warm brick",Color.white,PixelArt.ChapterPaint(0)));FolkBox("Archive boundary stone coping",new Vector3(0,2.23f,0),new Vector3(Vector3.Distance(a,b)/count+.08f,.14f,.54f),C2Stone,false);},-Mathf.Atan2(b.z-a.z,b.x-a.x)*Mathf.Rad2Deg);}
            }
            var gateway=ArchiveGateway(d.gate.Position,d.yaw);var q=Quaternion.Euler(0,d.yaw,0);
            C2Group("Archive contextual public reading stand",d.outside.Position+q*Vector3.left*5.5f,()=>{FolkBox("Archive context lectern body",new Vector3(0,.6f,0),new Vector3(1.25f,1.2f,.55f),C2Wood,true);FolkBox("Archive context pale panel",new Vector3(0,1.35f,.1f),new Vector3(1.55f,.65f,.12f),ArchiveMat(4),false);},d.yaw);
            var inspect=C2Inspect("map.lychakiv.gateway",LychakivArchiveMap.Location,"Личаків · брама","Личаківський цвинтар — місце пам’яті. Його історія починається 1786 року. Джерело: офіційний туристичний сайт міста. Ігровий архів, персонажі та листи вигадані; вони не відтворюють написи на могилах.",d.outside.Position+q*Vector3.right*6,3.2f);inspect.GetComponent<MapInspection>().viewTarget=gateway;inspect.GetComponent<MapInspection>().viewButtonTitle="ОГЛЯНУТИ БРАМУ";
            C2Inspect("map.lychakiv.context",LychakivArchiveMap.Location,"Пам’ять та історія","Історичний контекст відділено від гри. За кнопкою відкривається авторська архівна кімната, а не реальна будівля цвинтаря. Усі листи й родини в ігрових документах вигадані.",d.outside.Position+q*Vector3.left*4,3);
            Portal("entry."+LychakivArchiveMap.Location,ActionKind.DoorIn,"Увійти до читальні",d.outside.Position,LychakivArchiveMap.Scene,"ch2.entry",3.8f);
            Portal("ch2.lychakiv.return",ActionKind.DoorOut,"Перейти до Старого міста",d.arrival.Position,"OldTown","ch2.lychakiv.return",4);C2Wayfinding(d.arrival.Position+Vector3.right*4);
        }
        static void ArchiveReadingLamp(Vector3 p)
        {
            C2Group("Archive green shaded reading lamp",p,()=>{Profile("Archive brass desk lamp base",Vector3.zero,new[]{new Vector2(.38f,0),new Vector2(.42f,.08f),new Vector2(.28f,.16f),new Vector2(.12f,.24f),new Vector2(.08f,.8f)},C2Brass,root,12);Limb("Archive lamp curved arm",new Vector3(0,.7f,0),new Vector3(.25f,1.1f,0),.08f,C2Brass,root);var shade=Profile("Archive original green lamp shade",new Vector3(.25f,.94f,0),new[]{new Vector2(.48f,0),new Vector2(.43f,.24f),new Vector2(.28f,.37f)},ArchiveIron,root,12);FolkBox("Archive warm lamp underside",new Vector3(.25f,.94f,0),new Vector3(.64f,.06f,.43f),Mat("Archive amber reading light",PixelArt.Hex("e8c886")),false);});
        }
        static void ArchiveCabinet(Vector3 p,float yaw,int variant)
        {
            C2Group("Archive carved cabinet "+variant,p,()=>{
                FolkBox("Archive cabinet recessed shadow",new Vector3(0,2.45f,0),new Vector3(2.7f,4.9f,.65f),C2Dark,true);
                foreach(int side in new[]{-1,1})FolkBox("Archive cabinet carved side stile",new Vector3(side*1.35f,2.5f,.45f),new Vector3(.2f,5,.35f),ArchiveMat(0),false);
                foreach(float y in new[]{.2f,1.55f,2.6f,3.65f,4.65f,4.95f})FolkBox("Archive cabinet thick shelf and cornice",new Vector3(0,y,.35f),new Vector3(y>4.8f?3:2.8f,.14f,.9f),ArchiveMat(0),false);
                foreach(int side in new[]{-1,1}){var q=Quaternion.identity;PaintedPanel("Archive original carved cabinet door",new Vector3(side*.65f,.87f,.86f),q,new Vector2(1.1f,1.2f),PixelArt.ArchiveTile(1),root);FolkBox("Archive cabinet small brass handle",new Vector3(side*.17f,.9f,.9f),new Vector3(.08f,.24f,.1f),C2Brass,false);}
                string[] colors={"704e42","465e53","977a4e","6b5d72","a08b68"};
                for(int row=0;row<3;row++)for(int book=0;book<8;book++){float x=-1.04f+book*.29f;float h=.55f+((book+row+variant)%3)*.12f;var mat=Mat("Archive original book binding "+(book+row+variant)%5,PixelArt.Hex(colors[(book+row+variant)%5]));FolkBox("Archive distinct upright bound folio",new Vector3(x,1.65f+row*1.05f+h/2,.53f),new Vector3(.21f,h,.47f),mat,false);foreach(float y in new[]{1.74f+row*1.05f,1.65f+row*1.05f+h-.12f})FolkBox("Archive quiet embossed spine band",new Vector3(x,y,.78f),new Vector3(.18f,.045f,.03f),C2Brass,false);}
            },yaw);
        }
        static void ArchivePicture(int index,Vector3 p,float yaw,Vector2 size)
        {
            var q=Quaternion.Euler(0,yaw,0);var frame=Cube("Archive original illustration frame "+index,p,new Vector3(size.x+.3f,size.y+.3f,.15f),C2Wood,false);frame.transform.rotation=q;PaintedPanel("Archive fictional illustration "+index,p+q*Vector3.forward*.1f,q,size,PixelArt.ArchiveIllustration(index),root);
            foreach(int side in new[]{-1,1}){var rail=Cube("Archive brass picture rail",p+q*new Vector3(side*(size.x/2+.08f),0,.12f),new Vector3(.08f,size.y+.25f,.1f),C2Brass,false);rail.transform.rotation=q;}
        }
        static void ArchiveCardCatalogue(Vector3 p)
        {
            C2Group("Archive original card catalogue",p,()=>{
                FolkBox("Archive card catalogue walnut case",new Vector3(0,.8f,0),new Vector3(2.65f,1.6f,.9f),ArchiveMat(0),true);FolkBox("Archive card catalogue overhanging top",new Vector3(0,1.64f,0),new Vector3(2.9f,.15f,1.1f),C2Wood,false);
                for(int row=0;row<4;row++)for(int col=0;col<3;col++){
                    var q=new Vector3(-.84f+col*.84f,.25f+row*.35f,-.48f);FolkBox("Archive individual catalogue drawer",q,new Vector3(.76f,.29f,.1f),C2Wood,false);FolkBox("Archive quiet brass drawer label",q+new Vector3(0,.02f,-.065f),new Vector3(.28f,.08f,.03f),C2Brass,false);FolkBox("Archive catalogue pull",q+new Vector3(0,-.07f,-.095f),new Vector3(.2f,.05f,.06f),C2Brass,false);
                }
                C2BookStack(new Vector3(.6f,1.74f,0),1);FolkBox("Archive blank archival folder",new Vector3(-.6f,1.78f,0),new Vector3(.8f,.08f,.65f),ArchiveMat(4),false);
            });
        }
        static void ArchiveDisplay(int index)
        {
            var p=LychakivArchiveMap.Displays[index];C2Group("Archive reading vitrine "+index,p,()=>{
                FolkBox("Archive display carved plinth",new Vector3(0,.75f,0),new Vector3(2.6f,1.5f,1.2f),ArchiveMat(0),true);FolkBox("Archive display layered top",new Vector3(0,1.55f,0),new Vector3(2.8f,.16f,1.4f),C2Wood,false);
                foreach(int side in new[]{-1,1})PaintedPanel("Archive display carved front",new Vector3(side*.65f,.8f,-.63f),Quaternion.Euler(0,180,0),new Vector2(1.1f,1.1f),PixelArt.ArchiveTile(1),root);
                var q=Quaternion.Euler(90,0,0);PaintedPanel("Archive fictional illustrated document",new Vector3(0,1.65f,0),q,new Vector2(1.8f,1),PixelArt.ArchiveIllustration(index),root);
                foreach(int side in new[]{-1,1}){FolkBox("Archive vitrine raised brass side",new Vector3(side*1.34f,1.85f,0),new Vector3(.08f,.55f,1.3f),C2Brass,false);FolkBox("Archive vitrine clear view frame",new Vector3(0,2.1f,side*.65f),new Vector3(2.7f,.07f,.07f),C2Brass,false);}
            });
            var action=C2Inspect("map.lychakiv.illustration."+index,LychakivArchiveMap.Location,LychakivArchiveMap.Titles[index],"Оригінальна вигадана ілюстрація для гри. Вона не є архівною фотографією, свідченням реальної родини чи зображенням конкретного поховання.",p+Vector3.back*1.7f,2.5f);var t=PixelArt.ArchiveIllustration(index);action.GetComponent<MapInspection>().illustration=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100);action.GetComponent<MapInspection>().viewButtonTitle="ОГЛЯНУТИ ІЛЮСТРАЦІЮ";
        }
        static void C2LychakivArchive()
        {
            activeGeography=new GeoWorld{buildings=Array.Empty<GeoBuilding>(),roads=Array.Empty<GeoRoad>(),pois=Array.Empty<GeoPoi>(),passages=Array.Empty<GeoRoad>()};paving=PixelArt.Paving();
            FolkBox("Archive quiet walnut plank floor",new Vector3(0,-.12f,0),new Vector3(24,.24f,20),ArchiveMat(0),true);Cube("Archive original burgundy reading rug",new Vector3(0,.035f,-1.5f),new Vector3(12,.07f,10),ArchiveMat(3),false);
            var plaster=Mat("Archive warm upper plaster",PixelArt.Hex("c6ad8d"),PixelArt.SquarePlaster());
            var back=C2Group("Archive north wall and attached carved furniture",Vector3.zero,()=>{FolkBox("Archive back plaster wall",new Vector3(0,3.6f,9.85f),new Vector3(24,7.2f,.3f),plaster,true);foreach(float y in new[]{.2f,1.7f,6.7f,7.05f})FolkBox("Archive layered north cornice",new Vector3(0,y,9.55f),new Vector3(24,.18f,.45f),C2Wood,false);for(int i=0;i<4;i++)ArchiveCabinet(new Vector3(-8.8f+i*5.8f,0,9.1f),180,i);for(int i=0;i<12;i++)PaintedPanel("Archive continuous north walnut panelling",new Vector3(-11+i*2,.9f,9.63f),Quaternion.Euler(0,180,0),new Vector2(1.9f,1.5f),PixelArt.ArchiveTile(1),root);foreach(float x in new[]{-5.8f,0,5.8f})ArchiveCardCatalogue(new Vector3(x,0,8.8f));foreach(float x in new[]{-11.35f,-5.85f,0,5.85f,11.35f}){FolkBox("Archive carved room pilaster",new Vector3(x,3.35f,9.48f),new Vector3(.28f,6.6f,.4f),ArchiveMat(0),false);FolkBox("Archive pilaster capital",new Vector3(x,6.55f,9.43f),new Vector3(.65f,.24f,.54f),C2Wood,false);}});
            var east=C2Group("Archive east wall and attached ornaments",Vector3.zero,()=>{FolkBox("Archive east plaster wall",new Vector3(11.85f,3.6f,0),new Vector3(.3f,7.2f,20),plaster,true);foreach(float y in new[]{.2f,1.7f,6.7f,7.05f})FolkBox("Archive layered east cornice",new Vector3(11.55f,y,0),new Vector3(.45f,.18f,20),C2Wood,false);for(int i=0;i<3;i++){float z=-5.6f+i*5.4f;C2Group("Archive tall recessed amber window",new Vector3(11.55f,2.2f,z),()=>{FolkBox("Archive window deep reveal",new Vector3(0,1.8f,0),new Vector3(2.7f,3.8f,.14f),C2Dark,false);FolkBox("Archive quiet amber glazing",new Vector3(0,1.8f,.08f),new Vector3(2.4f,3.5f,.08f),ArchiveMat(5),false);C2Arch(new Vector3(0,0,.18f),1.25f,2.6f,.25f,root,C2Wood);foreach(int side in new[]{-1,1})FolkBox("Archive tall carved window jamb",new Vector3(side*1.3f,1.35f,.18f),new Vector3(.2f,2.7f,.3f),C2Wood,false);FolkBox("Archive window broad sill",new Vector3(0,0,.27f),new Vector3(3,.2f,.6f),C2Wood,false);foreach(float y in new[]{1.1f,2.3f})FolkBox("Archive window strong transom",new Vector3(0,y,.17f),new Vector3(2.5f,.1f,.12f),C2Wood,false);FolkBox("Archive window central mullion",new Vector3(0,1.8f,.17f),new Vector3(.1f,3.5f,.12f),C2Wood,false);},-90);}
            });east.gameObject.AddComponent<OcclusionPart>();
            foreach(int side in new[]{-1,1}){FolkBox("Archive front cutaway skirting",new Vector3(side*7,.3f,-9.85f),new Vector3(9,.6f,.3f),C2Wood,true);FolkBox("Archive west cutaway skirting",new Vector3(-11.85f,.3f,0),new Vector3(.3f,.6f,20),C2Wood,true);}
            for(int i=0;i<4;i++){ArchivePicture(i,new Vector3(-8.8f+i*5.8f,5.9f,9.59f),180,new Vector2(2,1.5f));ArchiveDisplay(i);}
            C2Group("Archive central carved reading counter",new Vector3(0,0,3),()=>{FolkBox("Archive counter plinth",new Vector3(0,.82f,0),new Vector3(5.6f,1.64f,1.5f),ArchiveMat(0),true);FolkBox("Archive counter layered timber top",new Vector3(0,1.7f,0),new Vector3(6,.18f,1.8f),C2Wood,false);for(int i=-1;i<=1;i++)PaintedPanel("Archive counter original carved front",new Vector3(i*1.7f,.84f,-.78f),Quaternion.Euler(0,180,0),new Vector2(1.55f,1.25f),PixelArt.ArchiveTile(1),root);ArchiveReadingLamp(new Vector3(1.7f,1.81f,0));C2BookStack(new Vector3(-1.8f,1.81f,0),3);FolkBox("Archive blank letter bundle",new Vector3(0,1.88f,0),new Vector3(1.1f,.12f,.7f),ArchiveMat(4),false);FolkBox("Archive original sage ribbon",new Vector3(0,1.95f,0),new Vector3(.12f,.03f,.75f),ArchiveIron,false);});
            C2Group("Archive original rolling book cart",new Vector3(-10,0,.5f),()=>{foreach(float y in new[]{.5f,1.3f})FolkBox("Archive book cart tray",new Vector3(0,y,0),new Vector3(1.7f,.13f,.9f),C2Wood,false);foreach(int side in new[]{-1,1})FolkBox("Archive cart turned post",new Vector3(side*.75f,.8f,0),new Vector3(.12f,1.6f,.12f),C2Wood,false);C2BookStack(new Vector3(-.35f,1.4f,0),2);C2BookStack(new Vector3(.35f,.6f,0),4);});
            foreach(int side in new[]{-1,1}){C2StreetBench(new Vector3(side*8.5f,0,-7.2f),0,.9f);CWModel("FlowerPlanter",new Vector3(side*10.5f,0,-8.2f),0,1.2f);ArchiveReadingLamp(new Vector3(side*6,1.66f,-3.5f));C2ContactShadow(new Vector3(side*6,0,-3.5f),new Vector2(4,2.8f));}
            for(int i=0;i<3;i++)CWModel("Lantern",new Vector3(-6+i*6,5,9.15f),180,.8f);
            var fill=new GameObject("Archive static warm reading fill");fill.transform.SetParent(root,false);fill.transform.localPosition=new Vector3(0,4,0);var light=fill.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.72f,.43f);light.intensity=1.5f;light.range=17;light.shadows=UnityEngine.LightShadows.None;
            C2Npc("map.lychakiv.archivist",LychakivArchiveMap.Location,"Олена · архіварка",new Vector3(0,0,5.2f),3,"Це авторська читальня. Документи, люди й родинні історії тут вигадані. Історичне пояснення Личакова міститься на окремому стенді. Бережемо місце пам’яті; досліджуємо лише наші ігрові листи.");
            C2Inspect("map.lychakiv.archive.context",LychakivArchiveMap.Location,"Читальня · матеріали справи","Внутрішній план, меблі та всі чотири ілюстрації створено для гри. Вони не відтворюють музейну експозицію чи реальні документи. На міській мапі позначено публічний вхід, а не координати цієї вигаданої кімнати.",new Vector3(0,0,-6.5f),3);
            C2Inspect("map.lychakiv.letters",LychakivArchiveMap.Location,"Пакунок листів","Тут можна перечитати вже знайдені авторські листи. Нові документи оглядай на чотирьох різних ілюстрованих столах. Історичний контекст подано на окремому стенді.",new Vector3(0,0,1),2.5f);
            Portal("exit."+LychakivArchiveMap.Location,ActionKind.DoorOut,"Повернутися до публічного входу",new Vector3(0,0,-9.1f),LychakivArchiveMap.Area,"ch2.lv_lychakiv",2.6f);C2LychakivMissions();
        }
    }
}
