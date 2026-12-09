using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class WesternDetails {public GeoRoad approach;}
    public static partial class WorldBuilder
    {
        static void C2WesternWorld()
        {
            var geo=ChapterTwoMap.Geography("WesternCenter");activeGeography=geo;paving=PixelArt.Paving();var bounds=geo.bounds;
            var ground=Cube("Western district source ground",new Vector3((bounds[0]+bounds[1])/2,-.13f,(bounds[2]+bounds[3])/2),new Vector3(bounds[1]-bounds[0]+100,.25f,bounds[3]-bounds[2]+100),Mat("Western district original paving",Color.white,paving));
            var mesh=ground.GetComponent<MeshFilter>().mesh;var uv=mesh.uv;var vertices=mesh.vertices;for(int i=0;i<uv.Length;i++){var p=ground.transform.TransformPoint(vertices[i]);uv[i]=new Vector2(p.x,p.z)*PavingUvPerMeter;}mesh.uv=uv;
            foreach(var cover in geo.groundCovers??Array.Empty<GeoGroundCover>()){
                var v=new Vector3[cover.roofVertices.Length/2];for(int i=0;i<v.Length;i++)v[i]=new Vector3(cover.roofVertices[i*2],.025f,cover.roofVertices[i*2+1]);
                var m=new Mesh{name="OSM western planted area "+cover.id};m.vertices=v;m.triangles=cover.roofTriangles;m.RecalculateNormals();var g=new GameObject(m.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=m;g.GetComponent<Renderer>().sharedMaterial=Mat("Western muted garden ground",PixelArt.Hex("81815b"));
            }
            foreach(var road in geo.roads)CreateRoad(road);ChapterTwoAreas(geo);C2StreetEdges(geo);
            var details=JsonUtility.FromJson<WesternDetails>(Resources.Load<TextAsset>("ChapterTwo/western_details").text);CreateRoad(details.approach);
            for(int i=0;i<geo.buildings.Length;i++)CreateBuilding(geo.buildings[i],i);
            var planted=new List<Vector3>();foreach(var tree in geo.treeAnchors??Array.Empty<SvobodyTree>()){
                var p=new Vector3(tree.x,0,tree.z);if(!C2Clear(p,.5f)||planted.Any(t=>Vector3.Distance(t,p)<4.5f))continue;planted.Add(p);C2Tree(p,(int)(long.Parse(tree.id.Substring(5))%97),.94f);
            }
            var place=ChapterTwoMap.Place("LV_SCIENTISTS");var q=Quaternion.Euler(0,place.yaw,0);
            foreach(var door in ChapterTwoMap.Locations.Where(p=>p.enabled&&p.area=="WesternCenter"&&ChapterTwoMap.IsScene(p.scene))){
                var entry=Action("entry."+door.id,ActionKind.DoorIn,"Увійти: "+door.title,new Vector3(door.doorX,.05f,door.doorZ),3.5f);entry.destinationScene=door.scene;entry.destinationSpawn="ch2.entry";
                if(door.id==BookForumEvent.LocationId)entry.gameObject.AddComponent<BookForumVenue>();
            }
            foreach(int side in new[]{-1,1}){var p=place.Position+q*new Vector3(side*6,0,2);if(C2Clear(p,1))C2StreetBench(p,place.yaw);}
            Portal("ch2.west.return",ActionKind.DoorOut,"Повернутися до Старого міста",ChapterTwoMap.WestTownGate,"OldTown","ch2.west.return",4);C2Wayfinding(ChapterTwoMap.WestTownGate+Vector3.forward*3);
        }
        static void ScientistsAtlasFigure(Vector3 p,int side)
        {
            C2Group("Scientists original supporting atlas silhouette",p,()=>{
                var stone=Mat("Scientists warm sculpted limestone",PixelArt.Hex("dfc8a0"),PixelArt.CarvedLimestone());
                foreach(int leg in new[]{-1,1}){Limb("Scientists sculpted lower leg",new Vector3(leg*.2f,.35f,0),new Vector3(leg*.28f,1.05f,.12f),.3f,stone,root);Limb("Scientists bent supporting leg",new Vector3(leg*.28f,1.05f,.12f),new Vector3(leg*.18f,1.8f,0),.34f,stone,root);}
                Carved("Scientists draped supporting torso",new Vector3(0,2.15f,0),new Vector3(.85f,1.25f,.65f),stone,root);Carved("Scientists bowed head",new Vector3(0,2.95f,.12f),new Vector3(.5f,.6f,.5f),stone,root);
                foreach(int arm in new[]{-1,1}){Limb("Scientists lifted sculptural arm",new Vector3(arm*.4f,2.4f,0),new Vector3(arm*.5f,3.2f,.12f),.24f,stone,root);Limb("Scientists sculptural supporting forearm",new Vector3(arm*.5f,3.2f,.12f),new Vector3(arm*.26f,3.55f,0),.22f,stone,root);}
                Cube("Scientists sculptural support capital",new Vector3(0,3.72f,0),new Vector3(.9f,.3f,.85f),stone,false);
            },side*7);
        }
        static void ScientistsArchedOpening(Vector3 p,float radius,float spring,Material material)
        {
            var outline=new List<Vector3>{p+new Vector3(-radius,0,0),p+new Vector3(radius,0,0)};
            for(int i=0;i<=14;i++){float angle=i*Mathf.PI/14;outline.Add(p+new Vector3(Mathf.Cos(angle)*radius,spring+Mathf.Sin(angle)*radius,0));}
            var v=new List<Vector3>{p+Vector3.up*spring*.5f};v.AddRange(outline);var t=new List<int>();var uv=new List<Vector2>();foreach(var a in v)uv.Add(new Vector2((a.x-p.x)/radius*.5f+.5f,(a.y-p.y)/(spring+radius)));
            for(int i=1;i<v.Count;i++){int j=i+1<v.Count?i+1:1;t.AddRange(new[]{0,i,j,0,j,i});}ArsenalMesh("Scientists deep curved opening",v,t,uv,material);
        }
        static void ScientistsFront(float width)
        {
            var plaster=Mat("Scientists clustered peach limewash",PixelArt.Hex("e0bc98"),PixelArt.SquarePlaster());var stone=Mat("Scientists pale sandstone trim",PixelArt.Hex("e9d5b2"),PixelArt.CarvedLimestone());
            Cube("Scientists rusticated ground storey",new Vector3(0,2.2f,.2f),new Vector3(width,4.4f,.16f),stone,false);
            foreach(float y in new[]{.35f,1,1.65f,2.3f,2.95f,3.6f,4.3f})Cube("Scientists rustication shadow course",new Vector3(0,y,.3f),new Vector3(width,.045f,.08f),Mat("Scientists rustication shadows",PixelArt.Hex("b99e7e")),false);
            foreach(float y in new[]{4.42f,4.65f,4.85f,9.9f,10.15f,10.4f})Cube("Scientists layered projecting cornice",new Vector3(0,y,.35f),new Vector3(width+.25f,y==10.4f?.22f:.14f,y==4.65f||y==10.4f?1.1f:.7f),stone,false);
            float bay=width/7;
            for(int i=0;i<7;i++){
                float x=(i-3)*bay;bool portal=i==0||i==6;
                if(portal){
                    C2Group("Scientists side portal and sculptural balcony",new Vector3(x,0,.2f),()=>{
                        ScientistsArchedOpening(new Vector3(0,.15f,.22f),1.1f,2.15f,C2Dark);Cube("Scientists recessed walnut portal",new Vector3(0,1.65f,.3f),new Vector3(1.85f,3,.1f),C2Wood,false);
                        foreach(int side in new[]{-1,1}){Cube("Scientists raised door panel",new Vector3(side*.44f,1.6f,.39f),new Vector3(.74f,2.55f,.08f),ScientistsWood,false);ScientistsAtlasFigure(new Vector3(side*1.66f,0,.6f),side);}
                        C2Arch(new Vector3(0,.15f,.35f),1.1f,2.15f,.35f,root,stone);Cube("Scientists curved balcony base",new Vector3(0,4.05f,.6f),new Vector3(bay+.5f,.35f,1.8f),stone,false);
                        for(int rail=0;rail<9;rail++)Profile("Scientists balcony turned baluster",new Vector3(-bay/2+rail*bay/8,4.25f,1.4f),new[]{new Vector2(.11f,0),new Vector2(.08f,.22f),new Vector2(.14f,.48f),new Vector2(.075f,.85f),new Vector2(.12f,1)},stone,root,8);
                        Cube("Scientists balcony curved coping",new Vector3(0,5.25f,1.4f),new Vector3(bay+.4f,.2f,.34f),stone,false);
                        ScientistsArchedOpening(new Vector3(0,5.5f,.27f),1.1f,2.6f,C2Dark);C2Arch(new Vector3(0,5.5f,.5f),1.1f,2.6f,.35f,root,stone);
                        foreach(int side in new[]{-1,1})Cube("Scientists upper arched window side trim",new Vector3(side*1.25f,6.8f,.45f),new Vector3(.25f,2.6f,.45f),stone,false);
                        Cube("Scientists upper portal window",new Vector3(0,6.85f,.4f),new Vector3(1.7f,2.6f,.1f),Mat("Scientists muted reflected glass",PixelArt.Hex("63706e")),false);
                        foreach(float y in new[]{6.4f,7.3f})Cube("Scientists upper window transom",new Vector3(0,y,.48f),new Vector3(1.8f,.09f,.1f),stone,false);
                        Carved("Scientists original crowning cartouche",new Vector3(0,9.55f,.55f),new Vector3(.7f,.85f,.4f),stone,root);
                    });
                }else{
                    Cube("Scientists ground window deep recess",new Vector3(x,2.3f,.32f),new Vector3(2.3f,2.5f,.08f),C2Dark,false);Cube("Scientists ground warm reflected panes",new Vector3(x,2.3f,.39f),new Vector3(1.95f,2.2f,.05f),Mat("Scientists old-town window glass",PixelArt.Hex("8c8b75")),false);
                    foreach(int side in new[]{-1,1})Cube("Scientists window stone reveal",new Vector3(x+side*1.2f,2.3f,.42f),new Vector3(.2f,2.7f,.3f),stone,false);for(int bar=-2;bar<=2;bar++)Cube("Scientists ground window ironwork",new Vector3(x+bar*.36f,2.3f,.51f),new Vector3(.06f,2.35f,.06f),C2Dark,false);
                    Cube("Scientists ground window sill",new Vector3(x,.95f,.53f),new Vector3(2.7f,.16f,.6f),stone,false);
                    ScientistsArchedOpening(new Vector3(x,5.3f,.35f),1.35f,2.55f,C2Dark);C2Arch(new Vector3(x,5.3f,.55f),1.35f,2.55f,.4f,root,stone);
                    foreach(int side in new[]{-1,1})Profile("Scientists loggia carved column",new Vector3(x+side*1.5f,5.1f,.65f),new[]{new Vector2(.25f,0),new Vector2(.25f,.2f),new Vector2(.17f,.35f),new Vector2(.14f,2.3f),new Vector2(.3f,2.5f),new Vector2(.3f,2.75f)},stone,root,10);
                    for(int bal=0;bal<7;bal++)Profile("Scientists loggia stone baluster",new Vector3(x-1.15f+bal*.38f,4.95f,.85f),new[]{new Vector2(.11f,0),new Vector2(.07f,.18f),new Vector2(.12f,.4f),new Vector2(.07f,.7f),new Vector2(.12f,.9f)},stone,root,8);
                    Cube("Scientists loggia balustrade coping",new Vector3(x,5.85f,.85f),new Vector3(2.7f,.16f,.35f),stone,false);
                }
                PaintedPanel("Scientists original carved frieze",new Vector3(x,9.65f,.58f),Quaternion.identity,new Vector2(bay,.75f),PixelArt.ScientistsTile(0),root);
                foreach(float y in new[]{.45f,10.7f})Cube("Scientists corner stone block",new Vector3(x,y,.3f),new Vector3(.35f,.45f,.45f),stone,false);
            }
            // Original vases and restrained sculptural accents, no copied coat of arms or venue branding.
            foreach(float x in new[]{-width/2+.4f,-width/2+4.2f,width/2-4.2f,width/2-.4f})Profile("Scientists roofline stone vase",new Vector3(x,10.6f,.3f),new[]{new Vector2(.3f,0),new Vector2(.18f,.2f),new Vector2(.42f,.7f),new Vector2(.3f,1.1f),new Vector2(.4f,1.2f)},stone,root,10);
        }
        static void C2ScientistsExterior(GeoBuilding b)
        {
            var landmark=C2Group("Authored House of Scientists OSM way/165709572",Vector3.zero,()=>{
                var wallsMat=Mat("Scientists source-ring warm masonry",PixelArt.Hex("e0bc98"),PixelArt.SquarePlaster());RingWalls(b.points,10.6f,wallsMat,root,false);var walls=root.GetComponentsInChildren<OcclusionPart>();var place=ChapterTwoMap.Place("LV_SCIENTISTS");
                var face=C2Group("Scientists source-aligned seven-axis frontage",place.Wall,()=>ScientistsFront(place.width),place.yaw);var owner=face.gameObject.AddComponent<OcclusionPart>();walls[place.edge].sharedOwner=owner;walls[place.edge].transform.SetParent(face,true);
                C2Group("Scientists separate fading roof and skylights",Vector3.zero,()=>{
                    RoofMesh("Scientists source-ring slate roof",b.roofVertices,b.roofTriangles,10.8f,Mat("Scientists original slate roof",Color.white,PixelArt.Painted(3)),root);
                    var center=new Vector3(b.points.Where((_,i)=>i%2==0).Average(),0,b.points.Where((_,i)=>i%2==1).Average());
                    Cube("Scientists raised stair-hall skylight",center+Vector3.up*12,new Vector3(7,.7f,5),Mat("Scientists skylight muted glass",PixelArt.Hex("83908a")),false);
                    foreach(float x in new[]{-3f,-1.5f,0,1.5f,3})Cube("Scientists skylight frame",center+new Vector3(x,12.4f,0),new Vector3(.15f,.15f,5.2f),C2Dark,false);
                    var part=root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=center+Vector3.up*12;trigger.size=new Vector3(30,5,30);
                });
            });
            var loc=ChapterTwoMap.Place("LV_SCIENTISTS");var q=Quaternion.Euler(0,loc.yaw,0);var inspection=C2Inspect("map.scientists.frontage","LV_SCIENTISTS","Будинок вчених · колишнє казино","Необароковий фасад має сім осей, дві бічні брами з атлантами та п’ять центральних арок лоджії. Архітектуру стилізовано для гри; внутрішня сходова зала має вигаданий план.",loc.Position+q*new Vector3(7,0,4),3);inspection.GetComponent<MapInspection>().viewTarget=landmark;inspection.GetComponent<MapInspection>().viewYawOffset=loc.yaw-20;
        }
    }
}
