using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class HighCastleChecks
    {
        public static void Run(){ChapterTwoBuild.Prepare();WesternChecks.ValidateExisting();PalaceChecks.Validate();BookForumChecks.Validate();Validate();}
        public static void Validate()
        {
            int count=0;void Check(bool ok,string name){count++;if(!ok)throw new Exception(name);}
            Check((int)SceneKind.BookForumFestival==19&&(int)SceneKind.HighCastleViewpoint==20,"Existing scene indices changed");
            var place=ChapterTwoMap.Place(HighCastleMap.Location);var d=HighCastleMap.Details;
            Check(place.enabled&&place.scene==HighCastleMap.Scene&&place.area==HighCastleMap.Scene&&place.osmId=="node/4716033089","HighCastle location identity/area");
            Check(d.authoredHeight&&d.route.Length==146&&d.route[^1].distance>1000&&d.route.Any(p=>p.kind=="steps"),"Source walking route or declared game relief missing");
            Check(ChapterTwoMap.Outdoor(SceneKind.HighCastleViewpoint)&&ChapterTwoMap.IsScene(HighCastleMap.Scene),"Hill incorrectly treated as an interior");
            Check(SpawnPoints.InBounds("OldTown",d.townGate.x,d.townGate.z)&&SpawnPoints.ValidId("OldTown","ch2.highcastle.return")&&SpawnPoints.Get("OldTown","ch2.highcastle.return")==d.townReturn.Position,"District gate/return outside source area");
            Check(SpawnPoints.Get(HighCastleMap.Scene,"ch2.entry")==d.entry.Position&&SpawnPoints.InBounds(HighCastleMap.Scene,d.entry.x,d.entry.z),"Hill arrival outside scene");
            Check(d.route.All(p=>SpawnPoints.InBounds(HighCastleMap.Scene,p.x,p.z))&&d.route.All(p=>float.IsFinite(HighCastleMap.Height(p.x,p.z))),"Route clipped or invalid relief");
            float maxStep=0;for(float at=22;at<d.route[^1].distance-1;at+=1){var a=HighCastleMap.At(at);var b=HighCastleMap.At(at+1);maxStep=Mathf.Max(maxStep,Mathf.Abs(a.y-b.y));}
            Check(maxStep<.7f,"Authoring introduced a cliff in the principal path: "+maxStep);
            var raised=new SaveData{scene=HighCastleMap.Scene,spawnId="ch2.entry",x=d.peak.x,z=d.peak.z,y=26.235f,positionHasHeight=true,mapArea=HighCastleMap.Scene,mapDestination=HighCastleMap.Location,pageFound=true,keyFound=true,caseComplete=true};
            var copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy!=null&&copy.scene==raised.scene&&copy.y==raised.y&&copy.mapArea==raised.mapArea&&copy.chapterFlags.Contains("COFFEE_CASE_COMPLETE"),"Raised hill save lost height, map or coffee progress");
            Check(ChapterTwoMap.DistrictPosition(copy)==new Vector3(copy.x,0,copy.z),"Outdoor park map pins player at an interior entrance");
            raised.y=99;copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy!=null&&Vector3.Distance(new Vector3(copy.x,copy.y,copy.z),d.entry.Position)<.001f&&copy.pageFound,"Invalid hill height recovery lost correct arrival/evidence");
            raised.y=0;copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy!=null&&Vector3.Distance(new Vector3(copy.x,copy.y,copy.z),d.entry.Position)<.001f&&copy.pageFound,"Finite but underground hill save not recovered at the matching entrance");
            raised.y=29;copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy!=null&&Vector3.Distance(new Vector3(copy.x,copy.y,copy.z),d.entry.Position)<.001f&&copy.keyFound,"Finite but floating hill save not recovered without losing evidence");
            raised.y=26;raised.x=999999;copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy!=null&&SpawnPoints.InBounds(copy.scene,copy.x,copy.z),"Invalid hill position recovery");
            foreach(int version in new[]{1,2,3}){var old=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"CoffeeMine\",\"pageFound\":true,\"keyFound\":true}");Check(old!=null&&old.pageFound&&old.keyFound&&!old.chapterFlags.Contains("CASTLE_PANORAMA")&&!old.discoveries.Contains(HighCastleMap.Location),"Old save was granted hill progress "+version);}
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.HighCastleViewpoint)&&fresh.chapterFlags.Count==0,"Early park exploration grants or requires a quest");
            var alpha=PixelArt.AutumnCrown().texture.GetPixels32();Debug.Log($"HIGH_CASTLE_ALPHA min={alpha.Min(p=>p.a)} max={alpha.Max(p=>p.a)}");Check(alpha.Any(p=>p.a<20)&&alpha.Any(p=>p.a>240),"Original foliage alpha lost");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/highcastle-checks.txt",$"PASS {count}: appended scene, source path, authored relief, bounds/gates, hill height/map roundtrip, invalid recovery, v1/v2/v3 legacy progress, early exploration, original alpha. Maximum1m route height change={maxStep:F3}m. Play Mode walking/art and native touch acceptance separate.");Debug.Log("HIGH_CASTLE_CHECKS_PASS "+count);
        }
    }
}
