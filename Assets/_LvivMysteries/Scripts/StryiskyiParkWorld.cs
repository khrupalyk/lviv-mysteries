using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material ParkCream=>Mat("Park original pale arcade masonry",Color.white,PixelArt.CarvedLimestone());
        static Material ParkPink=>Mat("Park restrained rose stone trim",PixelArt.Hex("ccb69c"),PixelArt.CarvedLimestone());
        static Material ParkGlass=>Mat("Park original illustrated wall glazing",Color.white,PixelArt.ParkGlass(1));
        static void ParkPlant(Vector3 p,int variant,float scale=1)
        {
            var g=new GameObject("Original fictional park plant variant "+variant,typeof(SpriteRenderer),typeof(ChapterBillboard));g.transform.SetParent(root,false);g.transform.localPosition=p+Vector3.up*.13f;g.transform.localScale=Vector3.one*scale;g.GetComponent<SpriteRenderer>().sprite=PixelArt.ParkPlant(variant);
        }
        static void ParkTree(Vector3 p,int seed,float scale)
        {
            int index=root.childCount;C2Tree(p,seed,scale,false,true);var crown=root.GetChild(index).GetComponentsInChildren<SpriteRenderer>().First(r=>r.name=="Painted linden canopy");if(seed%4==0){crown.sprite=PixelArt.AutumnCrown();crown.color=new Color(.92f,.88f,.77f);crown.flipX=seed%2==0;}
        }
        static Transform ParkArcade()
        {
            var d=StryiskyiParkMap.Details;
            var group=C2Group("Authored Parkova arcade on source public-path entrance",d.gate.Position,()=>{
                FolkBox("Park authored paved entrance apron",new Vector3(0,.035f,0),new Vector3(26,.07f,7),Mat("Park arcade paving",Color.white,PixelArt.Paving()),true);
                foreach(float x in new[]{-6f,-2f,2f,6f}){
                    C2Column(new Vector3(x,0,0),4.3f,.31f);
                    FolkBox("Park column stone base",new Vector3(x,.2f,0),new Vector3(.95f,.4f,.95f),ParkPink,true);
                    FolkBox("Park fluted capital abacus",new Vector3(x,4.25f,0),new Vector3(1.04f,.2f,.9f),ParkCream);
                    foreach(int side in new[]{-1,1}){var scroll=Profile("Park capital volute",new Vector3(x+side*.32f,4.02f,.25f),new[]{new Vector2(.15f,0),new Vector2(.2f,.08f),new Vector2(.15f,.16f)},ParkCream,root,8);scroll.transform.localRotation=Quaternion.Euler(90,0,0);}
                }
                foreach(float x in new[]{-4f,0f,4f}){
                    C2Arch(new Vector3(x,0,0),1.7f,4.3f,.45f,root,ParkCream);
                    C2Arch(new Vector3(x,0,-.02f),2.05f,4.3f,.34f,root,ParkPink);
                }
                foreach(int side in new[]{-1,1}){
                    FolkBox("Park outer pilaster",new Vector3(side*11.5f,2.25f,0),new Vector3(1,4.5f,1),ParkCream,true);
                    FolkBox("Park rose recessed pilaster panel",new Vector3(side*11.5f,2.2f,.53f),new Vector3(.65f,3.1f,.1f),ParkPink);
                    C2Arch(new Vector3(side*9.5f,0,0),1.95f,2.7f,.45f,root,ParkCream);
                    foreach(float x in new[]{7.55f,11.45f})FolkBox("Park side portal carved jamb",new Vector3(side*x,1.35f,0),new Vector3(.26f,2.7f,.65f),ParkCream,true);
                    FolkBox("Park outer entablature shadow",new Vector3(side*9,4.6f,0),new Vector3(5.9f,.3f,1.15f),ParkPink);
                    FolkBox("Park layered entablature cornice",new Vector3(side*9,4.85f,0),new Vector3(6.2f,.22f,1.4f),ParkCream);
                    Profile("Park original stone finial",new Vector3(side*11.5f,4.96f,0),new[]{new Vector2(.5f,0),new Vector2(.3f,.3f),new Vector2(.4f,.65f),new Vector2(.2f,.95f),new Vector2(.46f,1.1f)},ParkCream,root,8);
                    C2ContactShadow(new Vector3(side*11.5f,0,0),new Vector2(2.3f,2));
                }
            },d.yaw);group.localScale=new Vector3(d.arcadeWidthScale,1,1);return group;
        }
        static Transform ParkGreenhouse()
        {
            var d=StryiskyiParkMap.Details;var p=d.greenhouse.points;
            return C2Group("Authored greenhouse on nonrectangular source footprint186460865",Vector3.zero,()=>{
                for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;var a=new Vector3(p[i],0,p[i+1]);var b=new Vector3(p[j],0,p[j+1]);var delta=b-a;float length=delta.magnitude;var q=Quaternion.LookRotation(new Vector3(-delta.z,0,delta.x));
                    var plinth=FolkBox("Park greenhouse masonry plinth",(a+b)/2+Vector3.up*.34f,new Vector3(length,.68f,.42f),ParkPink,true);plinth.transform.localRotation=q;
                    int bays=Mathf.Max(1,Mathf.RoundToInt(length/2.1f));
                    for(int k=0;k<bays;k++){
                        var center=Vector3.Lerp(a,b,(k+.5f)/bays);var glass=Cube("Park recessed shaded glazing",center+Vector3.up*2.45f,new Vector3(length/bays-.13f,3.45f,.09f),ParkGlass,false);glass.transform.localRotation=q;
                        foreach(float y in new[]{.76f,2.1f,3.15f,4.23f}){var bar=Cube("Park visible glazing transom",center+Vector3.up*y,new Vector3(length/bays+.04f,.13f,.22f),ParkCream,false);bar.transform.localRotation=q;}
                        var post=Cube("Park continuous window mullion",a+delta*(k/(float)bays)+Vector3.up*2.5f,new Vector3(.15f,3.8f,.22f),ParkCream,false);post.transform.localRotation=q;
                        // Original broad clusters behind glass, rather than reference-photo panels.
                        foreach(int side in new[]{-1,1}){var reflected=Cube("Park broad reflected glass highlight",center+q*new Vector3(side*length/bays*.23f,2.9f,.065f),new Vector3(.18f,1.35f,.025f),Mat("Park gentle glass highlight",PixelArt.Hex("a9b4a0")),false);reflected.transform.localRotation=q;}
                    }
                    var solid=new GameObject("Park greenhouse wall collision");solid.transform.SetParent(root,false);solid.transform.localPosition=(a+b)/2+Vector3.up*2.15f;solid.transform.localRotation=q;solid.AddComponent<BoxCollider>().size=new Vector3(length,4.3f,.25f);
                }
                var vertices=new List<Vector3>();var uv=new List<Vector2>();for(int i=0;i<d.greenhouseRoofVertices.Length;i+=3){var v=new Vector3(d.greenhouseRoofVertices[i],d.greenhouseRoofVertices[i+1],d.greenhouseRoofVertices[i+2]);vertices.Add(v);uv.Add(new Vector2(v.x,v.z)*.25f);}
                var mesh=HillMesh("Park source-clipped gabled glazing roof",vertices,d.greenhouseRoofTriangles.ToList(),uv,Mat("Park original illustrated roof glazing",Color.white,PixelArt.ParkGlass(0)),false);mesh.AddComponent<OcclusionPart>();
                for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;Limb("Park projecting greenhouse eave",new Vector3(p[i],4.4f,p[i+1]),new Vector3(p[j],4.4f,p[j+1]),.18f,ParkCream,root);}
                // Roof triangle edges are the actual clipped gable panels, never a rectangular cap.
                for(int i=0;i<d.greenhouseRoofLines.Length;i+=6)Limb("Park regular clipped glazing rafters and purlins",new Vector3(d.greenhouseRoofLines[i],d.greenhouseRoofLines[i+1]+.04f,d.greenhouseRoofLines[i+2]),new Vector3(d.greenhouseRoofLines[i+3],d.greenhouseRoofLines[i+4]+.04f,d.greenhouseRoofLines[i+5]),.14f,ParkCream,root);
                for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;var a=new Vector3(p[i],4.4f,p[i+1]);var b=new Vector3(p[j],4.4f,p[j+1]);var points=new List<Vector3>{a};float ay=StryiskyiParkMap.RoofY(a.x,a.z),by=StryiskyiParkMap.RoofY(b.x,b.z);var basis=d.greenhouseRoofBasis;float az=-(a.x-basis[0])*basis[3]+(a.z-basis[1])*basis[2]-basis[4],bz=-(b.x-basis[0])*basis[3]+(b.z-basis[1])*basis[2]-basis[4];if(az*bz<0)points.Add(Vector3.Lerp(a,b,az/(az-bz)));points.Add(b);
                    for(int k=0;k<points.Count-1;k++){var c=points[k];var e=points[k+1];var ct=new Vector3(c.x,StryiskyiParkMap.RoofY(c.x,c.z),c.z);var et=new Vector3(e.x,StryiskyiParkMap.RoofY(e.x,e.z),e.z);if(Mathf.Max(ct.y,et.y)<4.43f)continue;var vv=new List<Vector3>{c,e,et,ct,c,e,et,ct};HillMesh("Park filled gable glazing",vv,new List<int>{0,1,2,0,2,3,6,5,4,7,6,4},new List<Vector2>{Vector2.zero,Vector2.right,Vector2.one,Vector2.up,Vector2.zero,Vector2.right,Vector2.one,Vector2.up},ParkGlass,false);Limb("Park gable edge framing",ct,et,.14f,ParkCream,root);}
                }

            });
        }
        static void ParkShoreline()
        {
            int seed=0;var geo=activeGeography;
            foreach(var ring in StryiskyiParkMap.Details.pond.outer)for(int i=0;i<ring.points.Length;i+=2){int j=(i+2)%ring.points.Length;var a=new Vector3(ring.points[i],0,ring.points[i+1]);var b=new Vector3(ring.points[j],0,ring.points[j+1]);var delta=b-a;int count=Mathf.CeilToInt(delta.magnitude/3);
                for(int n=0;n<count;n++){var p=Vector3.Lerp(a,b,(n+.5f)/count);var normal=new Vector3(-delta.z,0,delta.x).normalized;if(StryiskyiParkMap.InPond(p.x+normal.x,p.z+normal.z))normal=-normal;seed++;
                    Carved("Original irregular park shore stone",p+normal*.27f+Vector3.up*.12f,new Vector3(.55f+(seed%3)*.15f,.24f,.38f+(seed%2)*.1f),C2Stone,root);
                    var plant=p+normal*1.65f;if(n%3!=0||!C2Clear(plant,1)||StryiskyiParkMap.InPond(plant.x,plant.z)||geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(k=>FolkSegmentDistance(plant,new Vector3(r.points[k*2],0,r.points[k*2+1]),new Vector3(r.points[k*2+2],0,r.points[k*2+3]))<r.width/2+1.2f)))continue;ParkPlant(plant,seed%2==0?2:7,.75f);
                }
            }
        }
        static Transform ParkPond()
        {
            return C2Group("Source-shaped pond, original coping and decorative birds",Vector3.zero,()=>{
            var d=StryiskyiParkMap.Details;var water=Mat("Park original pixel-painted pond water",Color.white,PixelArt.ParkWater());
            foreach(var surface in d.pondSurfaces){var vertices=new List<Vector3>();var uv=new List<Vector2>();for(int i=0;i<surface.roofVertices.Length;i+=2){var v=new Vector3(surface.roofVertices[i],.09f,surface.roofVertices[i+1]);vertices.Add(v);uv.Add(new Vector2(v.x,v.z)*.1f);}HillMesh("OSM decorative pond9422966",vertices,surface.roofTriangles.ToList(),uv,water,false);}
            foreach(var ring in d.pond.outer)for(int i=0;i<ring.points.Length;i+=2){int j=(i+2)%ring.points.Length;var a=new Vector3(ring.points[i],0,ring.points[i+1]);var b=new Vector3(ring.points[j],0,ring.points[j+1]);var delta=b-a;var g=FolkBox("Park worn source-shore coping",(a+b)/2+Vector3.up*.18f,new Vector3(delta.magnitude+.3f,.36f,.5f),ParkPink);g.transform.localRotation=Quaternion.LookRotation(new Vector3(-delta.z,0,delta.x));var barrier=g.AddComponent<BoxCollider>();barrier.size=new Vector3(1,4,1);barrier.center=new Vector3(0,1.5f,0);}
            for(int i=0;i<30;i++){float x=-189+(i*13%60),z=-1713+(i*7%40);if(!StryiskyiParkMap.InPond(x,z))continue;var g=Cube("Park restrained pixel water glint",new Vector3(x,.12f,z),new Vector3(1.2f+i%3,.025f,.15f),Mat("Park muted water glint",PixelArt.Hex("8b9e94")),false);g.AddComponent<ParkWaterGlint>();}
            ParkShoreline();
            foreach(var p in StryiskyiParkMap.SwanPositions)C2Group("Original decorative pond swan",p,()=>{
                var white=Mat("Park swan warm ivory",PixelArt.Hex("ded8bd"));Carved("Park swan folded body",new Vector3(0,.32f,0),new Vector3(1.3f,.56f,.67f),white,root);Limb("Park swan neck lower",new Vector3(.44f,.4f,0),new Vector3(.66f,.82f,0),.18f,white,root);Limb("Park swan neck curve",new Vector3(.66f,.82f,0),new Vector3(.55f,1.16f,0),.15f,white,root);Carved("Park swan small head",new Vector3(.55f,1.15f,0),new Vector3(.34f,.27f,.25f),white,root);Cube("Park swan ochre beak",new Vector3(.79f,1.1f,0),new Vector3(.22f,.12f,.13f),C2Brass,false);Cube("Park swan dark eye",new Vector3(.61f,1.19f,-.13f),new Vector3(.07f,.07f,.04f),C2Dark,false);
            },25);
            });
        }
        static void C2StryiskyiPark()
        {
            var geo=ChapterTwoMap.Geography(StryiskyiParkMap.Scene);var d=StryiskyiParkMap.Details;activeGeography=geo;paving=PixelArt.Paving();var b=geo.bounds;
            FolkBox("Park quiet broad-cluster ground",new Vector3((b[0]+b[1])/2,-.13f,(b[2]+b[3])/2),new Vector3(b[1]-b[0]+20,.26f,b[3]-b[2]+20),Mat("Park quiet moss ground",Color.white,PixelArt.HillGrass()),true);
            foreach(var road in geo.roads){bool parkPath=(road.highway=="footway"||road.highway=="path"||road.highway=="steps")&&Enumerable.Range(0,road.points.Length/2).Any(i=>StryiskyiParkMap.Contains(d.parkBoundary,road.points[i*2],road.points[i*2+1]));if(parkPath)HillRoad(road.points,road.width,"Park mapped compacted footpath "+road.id,Mat("Park quiet compacted paths",Color.white,PixelArt.HillPath()),true,.05f);else CreateRoad(road);}ChapterTwoAreas(geo);foreach(var building in geo.buildings)if(building.id!="186460865")CreateBuilding(building,building.styleIndex);
            FolkBox("Park authored clear corner path apron",new Vector3(-198.6f,.035f,-1696.5f),new Vector3(3,.07f,3.8f),Mat("Park quiet compacted paths",Color.white,PixelArt.HillPath()),true);
            var arcade=ParkArcade();var greenhouse=ParkGreenhouse();var pond=ParkPond();
            var beds=StryiskyiParkMap.Specimens;
            bool PlantClear(Vector3 p,float margin)=>C2Clear(p,margin)&&!beds.Any(display=>Vector3.Distance(p,display)<9)&&!StryiskyiParkMap.InPond(p.x,p.z)&&!geo.roads.Any(r=>Enumerable.Range(0,r.points.Length/2-1).Any(i=>FolkSegmentDistance(p,new Vector3(r.points[i*2],0,r.points[i*2+1]),new Vector3(r.points[i*2+2],0,r.points[i*2+3]))<r.width/2+margin));
            int tree=0;foreach(var t in geo.treeAnchors??Array.Empty<SvobodyTree>()){var p=new Vector3(t.x,0,t.z);if(PlantClear(p,2.5f))ParkTree(p,tree++,1.35f);}
            for(int x=-395;x<-55;x+=10)for(int z=-1970;z<-1580;z+=10){var p=new Vector3(x+(z%3)*2,0,z);if(!StryiskyiParkMap.Contains(d.parkBoundary,p.x,p.z)||!PlantClear(p,1.8f)||Vector3.Distance(p,d.gate.Position)<7)continue;ParkTree(p,tree++,1.2f+(tree%5)*.08f);}

            for(int i=0;i<10;i++){var p=beds[i];FolkBox("Park fictional specimen display earth",p+Vector3.up*.04f,new Vector3(2.8f,.08f,2.2f),Mat("Park quiet planted soil",PixelArt.Hex("7b7255")));ParkPlant(p,i,1.65f);C2Inspect("map.park.plant."+i,StryiskyiParkMap.Location,"Навчальний зразок "+(i+1),"Стилізований ігровий зразок. Контур листка та форма куща допомагають розрізняти ці вигадані рослини без назв ботанічних видів.",p+new Vector3(0,0,-1.7f),2.8f);}
            foreach(var p in new[]{new Vector3(-109,0,-1669),new Vector3(-205,0,-1738),new Vector3(-244,0,-1680)})C2StreetBench(p,30);
            C2Npc("map.park.gardener",StryiskyiParkMap.Location,WorldDisplayNames.ParkGardener+" · садівник",new Vector3(-98,0,-1665),2,"Подивись на форму листків. Три зразки біля доріжки допоможуть знайти потрібний малюнок.");
            var entrance=C2Inspect("map.park.arcade",StryiskyiParkMap.Location,"Стрийський парк · аркада","Три високі арки, два бічні проходи й світлі колони утворюють характерний вхід. Ігрова модель та її висота — авторська інтерпретація; положення входу спирається на публічну доріжку OpenStreetMap.",d.arrival.Position+Vector3.right*4,3.5f).GetComponent<MapInspection>();entrance.viewTarget=arcade;entrance.viewYawOffset=-20;
            var glass=C2Inspect("map.park.greenhouse",StryiskyiParkMap.Location,"Оранжерея","Контур споруди взято з локальної мапи. Світлі рами, скляні площини та дах змодельовано для гри за матеріальними й архітектурними ознаками, без копіювання фотографій.",new Vector3(-197,0,-1709),3.5f).GetComponent<MapInspection>();glass.viewTarget=greenhouse;glass.viewYawOffset=-115;
            var pondInspection=C2Inspect("map.park.pond",StryiskyiParkMap.Location,"Ставок і паркові алеї","Положення й контур водойми спираються на локальні дані OpenStreetMap. Птахи, рослини, берегове оздоблення й освітлення — авторська ігрова інтерпретація.",new Vector3(-118,0,-1683),3.5f).GetComponent<MapInspection>();pondInspection.viewTarget=pond;pondInspection.viewYawOffset=-110;pondInspection.viewButtonTitle="ОГЛЯНУТИ СТАВОК";
            Portal("ch2.park.return",ActionKind.DoorOut,"Перейти до Старого міста",d.outside.Position,"OldTown","ch2.park.return",4);C2Wayfinding(d.outside.Position+Vector3.right*4);C2StryiMissions();
        }
    }
    public sealed class ParkWaterGlint:MonoBehaviour
    {
        Vector3 origin;void Start()=>origin=transform.localPosition;
        void Update(){if(!GameState.Current.fountainWater)return;var p=origin;p.z+=Mathf.Sin(Time.time*.35f+origin.x)*.12f;transform.localPosition=p;}
    }
}
