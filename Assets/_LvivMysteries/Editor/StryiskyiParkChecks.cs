using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class StryiskyiParkChecks
    {
        static int checks;
        static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
        public static void Run(){ChapterTwoBuild.Prepare();FolkMuseumChecks.Validate();Validate();}
        public static void Validate()
        {
            checks=0;var d=StryiskyiParkMap.Details;var place=ChapterTwoMap.Place(StryiskyiParkMap.Location);
            Check((int)SceneKind.StryiskyiPark==23&&(int)SceneKind.FolkMuseum==22,"Scene values reordered");
            Check(place.enabled&&place.osmId=="relation/5423208"&&place.entranceOsmId=="node/5029521924","Park source IDs lost");
            Check(d.transferLengthMetres>1500&&d.transferLengthMetres<1700,"Public source transfer missing");
            Check(ChapterTwoMap.Outdoor(SceneKind.StryiskyiPark)&&ChapterTwoMap.Area(StryiskyiParkMap.Scene)==StryiskyiParkMap.Scene,"Park scene classification wrong");
            Check(SpawnPoints.ValidId(StryiskyiParkMap.Scene,"ch2.entry")&&SpawnPoints.InBounds(StryiskyiParkMap.Scene,d.arrival.x,d.arrival.z),"Park entry invalid");
            Check(SpawnPoints.ValidId("OldTown","ch2.park.return")&&SpawnPoints.InBounds("OldTown",d.townReturn.x,d.townReturn.z),"Matching OldTown return invalid");
            Check(Vector3.Distance(d.arrival.Position,d.outside.Position)>15,"Arrival inside return trigger");
            Check(StryiskyiParkMap.InPond(-160,-1690)&&!StryiskyiParkMap.InPond(d.arrival.x,d.arrival.z),"Pond polygon lookup wrong");
            Check(d.greenhouse.id=="186460865"&&d.greenhouse.points.Length==16&&d.greenhouseRoofVertices.Length>30,"Irregular greenhouse footprint/roof missing");
            Check(d.pondSurfaces.Length==1&&d.pondSurfaces[0].roofTriangles.Length>=3,"Source pond surface missing");
            for(int i=0;i<d.greenhouseRoofTriangles.Length;i+=3){Vector3 V(int index){int k=index*3;return new Vector3(d.greenhouseRoofVertices[k],d.greenhouseRoofVertices[k+1],d.greenhouseRoofVertices[k+2]);}var a=V(d.greenhouseRoofTriangles[i]);var b=V(d.greenhouseRoofTriangles[i+1]);var c=V(d.greenhouseRoofTriangles[i+2]);Check(Vector3.Cross(b-a,c-a).y>0,"Roof slope faces downward");}
            for(int version=1;version<=3;version++){
                var save=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"StryiskyiPark\",\"spawnId\":\"ch2.entry\",\"x\":-160,\"z\":-1690,\"chapterFlags\":[\"BRASS_KEY\"],\"pageFound\":true,\"keyFound\":true,\"receiptFound\":true}");
                Check(!StryiskyiParkMap.InPond(save.x,save.z)&&Vector2.Distance(new Vector2(save.x,save.z),new Vector2(d.arrival.x,d.arrival.z))<.1f&&save.pageFound&&save.keyFound&&save.receiptFound&&save.chapterFlags.Contains("BRASS_KEY"),"Water save recovery lost progress v"+version);
            }
            var current=new SaveData{scene=StryiskyiParkMap.Scene,spawnId="ch2.entry",x=-112,y=.075f,z=-1735,positionHasHeight=true,mapArea=StryiskyiParkMap.Scene,mapDestination=StryiskyiParkMap.Location};var round=GameState.Decode(JsonUtility.ToJson(current));
            Check(round.mapArea==StryiskyiParkMap.Scene&&round.mapDestination==StryiskyiParkMap.Location&&Mathf.Abs(round.x-current.x)<.01f,"Park partial exploration/map lost");
            Check(Vector2.Distance(new Vector2(ChapterTwoMap.DistrictPosition(current).x,ChapterTwoMap.DistrictPosition(current).z),new Vector2(current.x,current.z))<.01f,"Park player marker collapsed to entrance");
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.StryiskyiPark)&&fresh.chapterFlags.Count==0,"Early exploration blocked or rewards fabricated");
            Check(d.arcadeWidthScale>.8f&&d.arcadeWidthScale<.9f,"Arcade does not match source entrance boundary span");
            foreach(var pos in StryiskyiParkMap.SwanPositions)Check(StryiskyiParkMap.InPond(pos.x,pos.z),"Decorative bird placed outside water");
            var geography=ChapterTwoMap.Geography(StryiskyiParkMap.Scene);
            foreach(var pos in StryiskyiParkMap.Specimens)Check(StryiskyiParkMap.Contains(d.parkBoundary,pos.x,pos.z)&&!StryiskyiParkMap.InPond(pos.x,pos.z)&&!geography.buildings.Any(b=>StryiskyiParkMap.Contains(new[]{new GeoRing{points=b.points}},pos.x,pos.z)&&!StryiskyiParkMap.Contains(b.holes,pos.x,pos.z)),"Plant display outside clear public park "+pos);
            for(int i=0;i<10;i++){var sprite=PixelArt.ParkPlant(i);var tex=sprite.texture;var colors=tex.GetPixels32();Check(tex.filterMode==FilterMode.Point&&colors.Any(c=>c.a==0)&&colors.Any(c=>c.a>240),"Original plant alpha/filter invalid "+i);}
            string output="Builds/QA/mission-final-audit-13";Directory.CreateDirectory(output);File.WriteAllText(output+"/stryiskyi-checks.txt","PASS "+checks+" park scene/source IDs, clipped roof normals, save/map/recovery and original plant alpha checks. Runtime art/controls require separate Play Mode/native acceptance.");Debug.Log("STRYISKYI_CHECKS_PASS "+checks);
        }
    }
}
