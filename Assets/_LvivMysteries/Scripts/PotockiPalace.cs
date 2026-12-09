using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] palacePaintings=new Texture2D[6];
        public static Texture2D PalacePainting(int index)=>palacePaintings[index]?palacePaintings[index]:palacePaintings[index]=SampleArchitecture("ChapterTwo/potocki-paintings-v1",new Rect(index%3/3f,index<3?.5f:0,1f/3,.5f),192,192);
    }
    public static partial class WorldBuilder
    {
        static Material PalaceStone=>Mat("Potocki original pale masonry",PixelArt.Hex("e6dbc2"),PixelArt.SquarePlaster());
        static Material PalaceTrim=>Mat("Potocki restrained carved stone",PixelArt.Hex("e7d7b6"),PixelArt.CarvedLimestone());
        static Material PalaceSlate=>Mat("Potocki original slate",Color.white,PixelArt.Painted(3));
        static void PalaceWindow(float x,float y,float width=1.3f,float height=2.4f,bool pediment=false)
        {
            Cube("Palace recessed window shadow",new Vector3(x,y,.3f),new Vector3(width+.22f,height+.22f,.13f),C2Dark,false);
            Cube("Palace muted tall window panes",new Vector3(x,y,.41f),new Vector3(width,height,.07f),Mat("Palace muted green glass",PixelArt.Hex("66736c")),false);
            foreach(int side in new[]{-1,1})Cube("Palace carved window reveal",new Vector3(x+side*(width/2+.15f),y,.48f),new Vector3(.2f,height+.5f,.4f),PalaceTrim,false);
            foreach(float yy in new[]{y-height/2-.18f,y+height/2+.18f})Cube("Palace window sill and lintel",new Vector3(x,yy,.53f),new Vector3(width+.7f,.18f,.6f),PalaceTrim,false);
            Cube("Palace window vertical mullion",new Vector3(x,y,.5f),new Vector3(.09f,height,.09f),PalaceTrim,false);Cube("Palace tall window transom",new Vector3(x,y+.35f,.5f),new Vector3(width,.09f,.09f),PalaceTrim,false);
            if(pediment){foreach(int side in new[]{-1,1}){var slope=Cube("Palace triangular window pediment",new Vector3(x+side*.48f,y+height/2+.57f,.53f),new Vector3(1.05f,.16f,.5f),PalaceTrim,false);slope.transform.localRotation=Quaternion.Euler(0,0,-side*26);}Carved("Palace original leaf keystone",new Vector3(x,y+height/2+.27f,.6f),new Vector3(.36f,.4f,.3f),PalaceTrim,root);}
        }
        static void PalaceBalustrade(float width,float y,float z)
        {
            Cube("Palace stone balcony base",new Vector3(0,y,z-.3f),new Vector3(width,.2f,1.1f),PalaceTrim,false);
            int count=Mathf.Max(4,Mathf.RoundToInt(width/.48f));for(int i=0;i<=count;i++)Profile("Palace turned stone baluster",new Vector3(Mathf.Lerp(-width/2+.12f,width/2-.12f,(float)i/count),y+.1f,z+.15f),new[]{new Vector2(.12f,0),new Vector2(.075f,.22f),new Vector2(.14f,.48f),new Vector2(.075f,.75f),new Vector2(.12f,.85f)},PalaceTrim,root,8);
            Cube("Palace balustrade coping",new Vector3(0,y+1,z+.15f),new Vector3(width+.16f,.15f,.32f),PalaceTrim,false);
        }
        static void PalaceDormer(Vector3 p,float yaw,float scale=1)
        {
            C2Group("Palace carved dormer",p,()=>{
                Cube("Palace slate dormer cheeks",new Vector3(0,.9f,-.5f),new Vector3(1.8f,1.8f,1.3f),PalaceSlate,false);PalaceWindow(0,.9f,.75f,1.2f,true);
                foreach(int side in new[]{-1,1})Cube("Palace dormer stone pilaster",new Vector3(side*.8f,.9f,.7f),new Vector3(.18f,1.8f,.3f),PalaceTrim,false);
                Cube("Palace dormer cap",new Vector3(0,1.85f,.5f),new Vector3(2.15f,.2f,1),PalaceTrim,false);
            },yaw);
        }
        static void PalaceMansardTower(Vector3 front,float yaw,float width,float depth)
        {
            C2Group("Palace raised source-aligned mansard pavilion",front,()=>{
                Cube("Palace upper pavilion mass",new Vector3(0,12.25f,-depth/2),new Vector3(width,4.1f,depth),PalaceStone,false);PalaceWindow(0,12.2f,1.2f,2.5f,true);
                foreach(float y in new[]{10.35f,14.12f,14.4f})Cube("Palace pavilion entablature",new Vector3(0,y,-depth/2),new Vector3(width+.5f,.19f,depth+.5f),PalaceTrim,false);
                float x=width/2+.3f,z=depth+.25f;var v=new List<Vector3>{new(-x,14.5f,.25f),new(x,14.5f,.25f),new(x,14.5f,-z),new(-x,14.5f,-z),new(-x+.6f,17.2f,-.35f),new(x-.6f,17.2f,-.35f),new(x-.6f,17.2f,-z+.6f),new(-x+.6f,17.2f,-z+.6f)};var uv=v.Select(p=>new Vector2(p.x,p.y)*.5f).ToList();
                ArsenalMesh("Palace steep four-face mansard",v,new List<int>{0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7,4,5,6,4,6,7},uv,PalaceSlate);
                var crown=new List<Vector3>{v[4],v[5],v[6],v[7],new(-.12f,18.15f,-depth/2+1.1f),new(.12f,18.15f,-depth/2+1.1f),new(.12f,18.15f,-depth/2-1.1f),new(-.12f,18.15f,-depth/2-1.1f)};
                ArsenalMesh("Palace upper shallow hipped slate crown",crown,new List<int>{0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7,4,5,6,4,6,7},crown.Select(p=>new Vector2(p.x,p.z)*.4f).ToList(),PalaceSlate);
                Cube("Palace narrow roof ridge cap",new Vector3(0,18.2f,-depth/2),new Vector3(.35f,.1f,2.4f),Mat("Palace dark metal ridge",PixelArt.Hex("6b7375")),false);PalaceDormer(new Vector3(0,14.55f,.45f),0);
                foreach(int side in new[]{-1,1})Profile("Palace original pavilion stone vase",new Vector3(side*(width/2-.1f),14.55f,.4f),new[]{new Vector2(.24f,0),new Vector2(.16f,.2f),new Vector2(.36f,.6f),new Vector2(.22f,1),new Vector2(.32f,1.1f)},PalaceTrim,root,10);
                Limb("Palace slender roof finial",new Vector3(0,17.4f,-depth/2),new Vector3(0,19,-depth/2),.1f,C2Dark,root);
            },yaw);
        }
        static void C2PalaceExterior(GeoBuilding b)
        {
            var place=ChapterTwoMap.Place("LV_POTOCKI");var landmark=C2Group("Authored Potocki Palace OSM way/170023137",Vector3.zero,()=>{
                RingWalls(b.points,10.25f,PalaceStone,root,false);var walls=root.GetComponentsInChildren<OcclusionPart>();float signed=0;for(int i=0;i<b.points.Length;i+=2){int j=(i+2)%b.points.Length;signed+=b.points[i]*b.points[j+1]-b.points[j]*b.points[i+1];}
                for(int i=0;i<b.points.Length/2;i++){
                    int edge=i,j=(i+1)*2%b.points.Length;var a=new Vector3(b.points[i*2],0,b.points[i*2+1]);var c=new Vector3(b.points[j],0,b.points[j+1]);var d=c-a;float length=d.magnitude;var normal=new Vector3(d.z,0,-d.x).normalized*Mathf.Sign(signed);var q=Quaternion.LookRotation(normal);
                    var face=C2Group("Palace authored wall edge "+edge,(a+c)/2,()=>{
                        foreach(float y in new[]{.35f,4.75f,5.05f,9.7f,10.05f})Cube("Palace layered limestone course",new Vector3(0,y,.36f),new Vector3(length,.16f,y==10.05f?.8f:.45f),PalaceTrim,false);
                        for(int row=1;row<14;row++)Cube("Palace restrained rustication joint",new Vector3(0,row*.69f,.25f),new Vector3(length,.035f,.08f),Mat("Palace quiet joint shadow",PixelArt.Hex("bcb39f")),false);
                        if(edge==14||edge==15)return;
                        int count=edge==10||edge==19?1:Mathf.Max(1,Mathf.FloorToInt(length/3.8f));if(length<3)return;
                        for(int w=0;w<count;w++){float x=((w+.5f)/count-.5f)*length;PalaceWindow(x,2.65f);PalaceWindow(x,7.25f,1.3f,2.5f,true);}
                        foreach(int side in new[]{-1,1})for(int row=0;row<14;row++)Cube("Palace projecting corner quoin",new Vector3(side*(length/2-.22f),.45f+row*.68f,.36f),new Vector3(row%2==0?.72f:.46f,.54f,.32f),PalaceTrim,false);
                        if(edge==10||edge==19)PalaceBalustrade(3.5f,4.8f,1.05f);
                        if(edge==12||edge==17)for(int dormer=0;dormer<count;dormer++)PalaceDormer(new Vector3(((dormer+.5f)/count-.5f)*length,10.2f,-.3f),0);
                    },q.eulerAngles.y);var owner=face.gameObject.AddComponent<OcclusionPart>();walls[edge].sharedOwner=owner;walls[edge].transform.SetParent(face,true);
                }
                C2Group("Palace main entrance source node1776959532",place.Wall,()=>{
                    foreach(int side in new[]{-1,1})Cube("Palace monumental portal pier",new Vector3(side*1.55f,2.35f,.55f),new Vector3(.65f,4.7f,1.1f),PalaceTrim,false);
                    ScientistsArchedOpening(new Vector3(0,0,.38f),1.2f,2.6f,C2Dark);C2Arch(new Vector3(0,0,.65f),1.2f,2.6f,.65f,root,PalaceTrim);Cube("Palace original walnut doors",new Vector3(0,1.8f,.52f),new Vector3(2,3.6f,.12f),C2Wood,false);
                    PalaceBalustrade(4.6f,4.8f,1.25f);PalaceWindow(0,7.25f,1.3f,2.6f,true);
                    Carved("Palace original abstract foliate crest",new Vector3(0,4.65f,1.3f),new Vector3(.8f,.7f,.3f),PalaceTrim,root);
                },place.yaw);
                C2Group("Palace independent fading slate roofs",Vector3.zero,()=>{
                    RoofMesh("Palace complete source-ring main roof",b.roofVertices,b.roofTriangles,10.35f,PalaceSlate,root,b);
                    PalaceMansardTower(place.Wall,place.yaw,place.width,5.2f);
                    foreach(int edge in new[]{10,19}){int j=(edge+1)*2%b.points.Length;var a=new Vector3(b.points[edge*2],0,b.points[edge*2+1]);var c=new Vector3(b.points[j],0,b.points[j+1]);PalaceMansardTower((a+c)/2,place.yaw,(c-a).magnitude,7.8f);}
                });
            });
            var rotation=Quaternion.Euler(0,place.yaw,0);var approach=place.Position+rotation*new Vector3(8,0,8);var inspection=C2Inspect("map.potocki.frontage","LV_POTOCKI","Палац Потоцьких","Палацовий силует: світлий камінь, три підняті мансардні павільйони, високі вікна й балюстради. Географію взято з OSM. Ігрова галерея та всі її картини вигадані.",approach,3);inspection.GetComponent<MapInspection>().viewTarget=landmark;inspection.GetComponent<MapInspection>().viewYawOffset=place.yaw-20;
            foreach(int side in new[]{-1,1}){var p=place.Position+rotation*new Vector3(side*9,0,5);if(C2Clear(p,1)){C2StreetBench(p,place.yaw);StreetLight(p+rotation*new Vector3(side*2,0,1));}}
        }
        static void PalacePaintingFrame(Vector3 p,float yaw,int index)
        {
            var q=Quaternion.Euler(0,yaw,0);C2Group("Palace original painting display "+index,p,()=>{
                var gold=Mat("Palace original gilt frame",PixelArt.Hex("bb985b"),PixelArt.CarvedLimestone());Cube("Palace broad carved picture frame",Vector3.zero,new Vector3(3.5f,3.5f,.24f),gold,false);Cube("Palace dark frame recess",new Vector3(0,0,.14f),new Vector3(3.1f,3.1f,.08f),C2Dark,false);
                PaintedPanel("Palace invented painting "+index,new Vector3(0,0,.2f),Quaternion.identity,new Vector2(2.85f,2.85f),PixelArt.PalacePainting(index),root);
                foreach(int side in new[]{-1,1}){Cube("Palace raised gilt inner frame",new Vector3(side*1.5f,0,.24f),new Vector3(.1f,3.15f,.12f),C2Brass,false);Cube("Palace raised gilt horizontal frame",new Vector3(0,side*1.5f,.24f),new Vector3(3.15f,.1f,.12f),C2Brass,false);Carved("Palace original frame corner leaf",new Vector3(side*1.55f,1.55f,.2f),new Vector3(.3f,.4f,.2f),gold,root);}
                Cube("Palace fictional exhibit label",new Vector3(0,-2,.12f),new Vector3(1.4f,.32f,.08f),Mat("Palace label ivory",PixelArt.Paper),false);
            },yaw);
            var foot=p+q*Vector3.forward*1.4f;foot.y=0;string[] titles={"Дахи в сутінках","Верби над водою","Глечик і книга","Портрет у бірюзовому","Портрет із глобусом","Аркада й кипарис"};C2Inspect("map.potocki.art."+index,"LV_POTOCKI",titles[index],"Оригінальна ігрова картина. Ця виставка не відтворює музейну збірку, реальних художників чи історичних персонажів.",foot,2.5f);
        }
        static void C2PalaceGallery()
        {
            C2Floor(24,18,false);var floor=GameObject.Find("patterned tiled floor");floor.GetComponent<Renderer>().sharedMaterial=Mat("Palace original oak-toned parquet",PixelArt.Hex("e4d9c4"),PixelArt.ScientistsParquet());var floorMesh=floor.GetComponent<MeshFilter>().mesh;var floorUv=floorMesh.uv;var floorVertices=floorMesh.vertices;for(int i=0;i<floorUv.Length;i++){var point=floor.transform.TransformPoint(floorVertices[i]);floorUv[i]=new Vector2(point.x,point.z)*.23f;}floorMesh.uv=floorUv;
            var claret=Mat("Palace fictional gallery claret",PixelArt.Hex("77454a"),PixelArt.SquarePlaster());Cube("Palace rear gallery wall",new Vector3(0,3.9f,9),new Vector3(24,7.8f,.4f),claret,true);
            var east=C2Group("Palace fading east gallery",Vector3.zero,()=>{Cube("Palace east gallery wall",new Vector3(12,3.9f,0),new Vector3(.4f,7.8f,18),claret,true);for(int i=0;i<3;i++)PalacePaintingFrame(new Vector3(11.65f,3.6f,-5+i*5),-90,3+i);});east.gameObject.AddComponent<OcclusionPart>();
            for(int i=0;i<3;i++)PalacePaintingFrame(new Vector3(-8+i*8,3.6f,8.65f),180,i);
            foreach(float x in new[]{-11.5f,-4,4,11.5f}){Cube("Palace ivory gallery pilaster",new Vector3(x,3.9f,8.5f),new Vector3(.5f,7.8f,.6f),PalaceTrim,false);foreach(float y in new[]{.25f,6.85f,7.15f})Cube("Palace pilaster moulding",new Vector3(x,y,8.4f),new Vector3(.9f,.25f,.75f),PalaceTrim,false);}
            foreach(float y in new[]{.35f,1.0f,6.9f,7.2f,7.55f}){Cube("Palace rear layered gallery cornice",new Vector3(0,y,8.5f),new Vector3(24,.18f,.65f),PalaceTrim,false);Cube("Palace east layered gallery cornice",new Vector3(11.5f,y,0),new Vector3(.65f,.18f,18),PalaceTrim,false);}
            Cube("Palace southern cutaway skirting",new Vector3(0,.25f,-9),new Vector3(24,.5f,.3f),PalaceTrim,true);Cube("Palace western cutaway skirting",new Vector3(-12,.25f,0),new Vector3(.3f,.5f,18),PalaceTrim,true);
            foreach(int side in new[]{-1,1}){C2Group("Palace original gallery pedestal",new Vector3(side*5,0,.3f),()=>{
                Cube("Palace marble display pedestal",new Vector3(0,.75f,0),new Vector3(1.2f,1.5f,1.2f),PalaceTrim,true);Cube("Palace pedestal cap",new Vector3(0,1.55f,0),new Vector3(1.45f,.18f,1.45f),PalaceTrim,false);Profile("Palace original ceramic study vase",new Vector3(0,1.65f,0),new[]{new Vector2(.25f,0),new Vector2(.48f,.5f),new Vector2(.32f,.85f),new Vector2(.18f,1.1f)},Mat("Palace invented ceramic",PixelArt.Hex("617c77")),root,12);
            });CWModel("UpholsteredBench",new Vector3(side*5,0,-5.6f),0,1.3f,collider:true);}
            ScientistsChandelier(new Vector3(-3.8f,5.3f,2.7f));ScientistsChandelier(new Vector3(5.5f,5.3f,5.5f));
            C2Npc("map.potocki.curator","LV_POTOCKI",WorldDisplayNames.PotockiCurator+" · кураторка",new Vector3(-8.5f,0,-3),3,"Порівняй три каталоги й придивись до мазків на картинах. Підпис може виявитися хибним.");
            C2PotockiMissions();
        }
    }
}
