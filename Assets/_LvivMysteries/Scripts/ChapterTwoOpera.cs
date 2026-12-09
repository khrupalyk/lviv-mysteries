using System;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void C2Allegory(Vector3 p,float scale)
        {
            var bronze=Mat("Opera allegory patinated bronze",PixelArt.Hex("718477"));
            C2Group("Opera allegorical sculpture",p,()=>{
                var body=Profile("draped allegory",Vector3.zero,new[]{new Vector2(.55f,0),new Vector2(.42f,.8f),new Vector2(.3f,1.5f),new Vector2(.45f,2.2f),new Vector2(.2f,2.45f)},bronze,root,8);
                Carved("allegory head",new Vector3(0,2.8f,0),new Vector3(.48f,.65f,.5f),bronze,root);
                foreach(int s in new[]{-1,1}){Limb("raised allegory arm",new Vector3(s*.3f,2.15f,0),new Vector3(s*.9f,3.1f,.15f),.22f,bronze,root);for(int i=0;i<4;i++)Limb("sculpted wing feather",new Vector3(s*.2f,1.8f,.25f),new Vector3(s*(1.6f-i*.25f),2.7f+i*.16f,.4f),.18f,bronze,root);}
            }).localScale=Vector3.one*scale;
        }
        static void C2OperaSideArchitecture(GeoBuilding footprint,Material ivory)
        {
            var p=footprint.points;
            for(int edge=0;edge<p.Length/2;edge++){
                int j=(edge+1)%(p.Length/2);var a=new Vector3(p[edge*2],0,p[edge*2+1]);var b=new Vector3(p[j*2],0,p[j*2+1]);var d=b-a;float length=d.magnitude;
                if(length<4||(edge>=13&&edge<=26))continue;
                var forward=Vector3.Cross(Vector3.up,d).normalized;float yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                C2Group("Opera authored side elevation "+edge,(a+b)*.5f,()=>{
                    foreach(float y in new[]{.4f,2.1f,6.5f,14.8f,21.7f,23.2f})Cube("Opera continuous stone course",new Vector3(0,y,.2f),new Vector3(length,.25f,.5f),C2Stone,false);
                    int bays=Mathf.Max(1,Mathf.FloorToInt(length/5.3f));
                    for(int bay=0;bay<bays;bay++){
                        float x=(bay+.5f)*length/bays-length*.5f;
                        foreach(float y in new[]{4.1f,10.4f,18f}){
                            Cube("Opera side carved surround",new Vector3(x,y,.22f),new Vector3(2.65f,3.7f,.3f),C2Stone,false);
                            PaintedPanel("Opera side window",new Vector3(x,y,.41f),Quaternion.identity,new Vector2(2.18f,3.2f),PixelArt.Painted(6),root);
                            Cube("Opera window cornice",new Vector3(x,y+2.05f,.38f),new Vector3(3.1f,.28f,.65f),C2Stone,false);
                            Cube("Opera projecting sill",new Vector3(x,y-1.9f,.38f),new Vector3(2.9f,.23f,.65f),C2Stone,false);
                            if(y>8)C2Arch(new Vector3(x,0,.43f),1.35f,y+1.85f,.3f,root,C2Stone);
                        }
                        float pier=x-length/bays*.5f+.35f;
                        Cube("Opera side pilaster",new Vector3(pier,13.3f,.28f),new Vector3(.65f,15.2f,.6f),ivory,false);
                        foreach(float y in new[]{6,14.8f,20.8f})Cube("Opera pilaster capital",new Vector3(pier,y,.4f),new Vector3(1,.4f,.85f),C2Stone,false);
                    }
                    for(int k=0;k<Mathf.FloorToInt(length/1.5f);k++)Cube("Opera side dentil",new Vector3(-length/2+.7f+k*1.5f,22.5f,.42f),new Vector3(.35f,.55f,.35f),C2Stone,false);
                },yaw);
            }
        }
        static void C2OperaWorld()
        {
            var geo=ChapterTwoMap.Geography(true);activeGeography=geo;paving=PixelArt.Paving();
            var ground=Cube("Opera district ground",new Vector3(-410,-.13f,355),new Vector3(700,.25f,650),Mat("Opera plaza paving",Color.white,paving));var mesh=ground.GetComponent<MeshFilter>().mesh;var uv=mesh.uv;var v=mesh.vertices;for(int i=0;i<uv.Length;i++){var p=ground.transform.TransformPoint(v[i]);uv[i]=new Vector2(p.x,p.z)*PavingUvPerMeter;}mesh.uv=uv;
            foreach(var road in geo.roads)CreateRoad(road);ChapterTwoAreas(geo);C2StreetEdges(geo);
            for(int i=0;i<geo.buildings.Length;i++)CreateBuilding(geo.buildings[i],i);
            var footprint=Array.Find(geo.buildings,b=>b.id=="459807007");if(footprint==null)throw new Exception("Opera footprint missing");
            var opera=new GameObject("Opera OSM459807007 authored landmark").transform;opera.SetParent(root);opera.gameObject.AddComponent<ChapterTwoLandmark>();var oldRoot=root;root=opera;
            var ivory=Mat("Opera pale masonry",PixelArt.Hex("e5d4b6"),PixelArt.Painted(0));RingWalls(footprint.points,23,ivory,root,false);
            RoofMesh("Opera slate roof",footprint.roofVertices,footprint.roofTriangles,24,Mat("Opera slate",Color.white,PixelArt.Painted(3)),root,footprint);
            // Front axis comes from the two central OSM south-facing frontage edges.
            var a=new Vector3(footprint.points[38],0,footprint.points[39]);var b=new Vector3(footprint.points[42],0,footprint.points[43]);var front=(a+b)*.5f;var direction=Vector3.Cross(Vector3.up,b-a).normalized;float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
            var operaPortico=C2Group("Opera portico and pediment",front,()=>{
                C2Group("Original painted elevation depth",Vector3.forward,C2PaintedOperaFront);
                Profile("Opera ribbed dome",new Vector3(0,25,-38),new[]{new Vector2(13,0),new Vector2(13,1),new Vector2(12,4),new Vector2(10,7),new Vector2(6,10),new Vector2(1.8f,12),new Vector2(1.8f,12.5f)},Mat("Opera copper dome",PixelArt.Hex("466263")),root,24);
                var ribProfile=new[]{new Vector2(13.16f,26),new Vector2(12.16f,29),new Vector2(10.16f,32),new Vector2(6.16f,35),new Vector2(1.66f,37)};
                var seam=Mat("Opera oxidised raised seams",PixelArt.Hex("91a58e"));
                for(int i=0;i<20;i++){float angle=i*Mathf.PI/10;for(int k=0;k<ribProfile.Length-1;k++){var aa=ribProfile[k];var bb=ribProfile[k+1];Limb("dome raised curved rib",new Vector3(Mathf.Cos(angle)*aa.x,aa.y,-38+Mathf.Sin(angle)*aa.x),new Vector3(Mathf.Cos(angle)*bb.x,bb.y,-38+Mathf.Sin(angle)*bb.x),.2f,seam,root);}}
                C2OperaLantern();
                Profile("dome drum cornice",new Vector3(0,24.8f,-38),new[]{new Vector2(13.4f,0),new Vector2(13.4f,.35f),new Vector2(13,.6f)},C2Stone,root,24);
            },yaw);C2OperaSideArchitecture(footprint,ivory);root=oldRoot;
            C2Group("Opera dry fountain and light strands",front,()=>{
                Cube("fountain flush paving",new Vector3(0,.11f,45),new Vector3(14,.08f,23),Mat("Opera fountain blue stone",PixelArt.Hex("7d8585")),false);
                for(int x=0;x<6;x++)for(int z=0;z<12;z++){
                    Profile("Opera dry nozzle",new Vector3(-5+x*2,.16f,34+z*2),new[]{new Vector2(.15f,0),new Vector2(0,0)},C2Brass,root,8);
                    var jet=new GameObject("Original pixel fountain jet");jet.transform.SetParent(root,false);jet.transform.localPosition=new Vector3(-5+x*2,.2f,34+z*2);jet.transform.localScale=Vector3.one*(.75f+(z%3)*.3f);jet.AddComponent<OperaWaterJet>().phase=x+z;
                }
                for(int line=0;line<4;line++)for(int i=0;i<22;i++)Cube("fictional interpretive light strand",new Vector3(-6+line*4,.17f,34+i),new Vector3(.23f,.06f,i%3==0?1.5f:.5f),Mat("Opera warm illuminated strips",PixelArt.Hex("f2d99c")),false);
                foreach(int side in new[]{-1,1})for(int i=0;i<4;i++){var p=new Vector3(side*25,0,15+i*14);C2StreetBench(p,side*90,1.3f);CWModel("FlowerPlanter",p+Vector3.forward*4,0,1.6f);StreetLight(p+Vector3.right*side*2);}
            },yaw);
            var q=Quaternion.Euler(0,yaw,0);
            foreach(int side in new[]{-1,1})for(int i=0;i<5;i++){var p=front+q*new Vector3(side*31,0,18+i*13);if(C2Clear(p,2))C2Tree(p,20+i+(side+1)*5,1.1f,true);}
var display=front+q*new Vector3(-14,0,35);
            C2Inspect("map.opera","LV_OPERA","Фонтан перед Львівською оперою","Декоративне освітлення фонтану пов’язане з азбукою Морзе. На окремій табличці — історична довідка. Воду й анімацію можна вимкнути в паузі; загадка лишиться доступною.",display,4);
            Action("map.opera.overview",ActionKind.Overview,"Оглянути Львівську оперу",front+q*new Vector3(14,0,42),4);
            var facadeInspection=C2Inspect("map.opera.facade","LV_OPERA","Львівська опера","Колони, аркові портали, карниз і скульптурні силуети завершують фасад. Оглянь його зблизька; підказки справи розташовані окремо на площі.",front+q*new Vector3(0,0,18),4).GetComponent<MapInspection>();
            facadeInspection.viewTarget=operaPortico.Find("Original painted elevation depth");facadeInspection.viewButtonTitle="ОГЛЯНУТИ ФАСАД";
            C2OperaMissions(front,q);
            C2OperaMiniature(front,q);
            Portal("ch2.opera.return",ActionKind.DoorOut,"Повернутися до Старого міста",ChapterTwoMap.OperaTownGate,"OldTown","ch2.opera.return",4);
            C2Wayfinding(ChapterTwoMap.OperaTownGate+Vector3.right*2.8f);C2Boulevard(true);
        }
    }
}
