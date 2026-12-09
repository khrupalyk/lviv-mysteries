using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class FolkMuseumChecks
    {
        static int count;static void Check(bool valid,string message){count++;if(!valid)throw new Exception(message);}
        public static void Run(){ChapterTwoBuild.Prepare();HighCastleChecks.Validate();Validate();}
        public static void Validate()
        {
            count=0;Check((int)SceneKind.HighCastleViewpoint==20&&(int)SceneKind.MuseumApproach==21&&(int)SceneKind.FolkMuseum==22,"Scene values reordered");
            var loc=ChapterTwoMap.Place(FolkMuseumMap.Location);var d=FolkMuseumMap.Details;Check(loc.enabled&&loc.scene==FolkMuseumMap.Scene&&loc.area==FolkMuseumMap.Area&&loc.osmId=="node/4931671023"&&loc.entranceOsmId=="node/3682847580","Museum identity or source entrance lost");
            Check(d.transferLengthMetres>1800&&d.sourceGate==loc.entranceOsmId&&d.sourceBoundary=="relation/18986322","Source transfer/threshold contract");
            Check(ChapterTwoMap.Outdoor(SceneKind.FolkMuseum)&&ChapterTwoMap.Outdoor(SceneKind.MuseumApproach),"Open-air scenes have an interior camera/lighting classification");
            Check(SpawnPoints.ValidId(FolkMuseumMap.Area,"ch2.lv_shevchenkivskyi")&&SpawnPoints.Get(FolkMuseumMap.Area,"ch2.lv_shevchenkivskyi")==d.outside.Position,"Wrong museum return");
            Check(SpawnPoints.ValidId("OldTown","ch2.museum.return")&&SpawnPoints.InBounds("OldTown",d.townGate.x,d.townGate.z)&&SpawnPoints.InBounds("OldTown",d.townReturn.x,d.townReturn.z),"City travel gate/return invalid");
            Check(SpawnPoints.InBounds(FolkMuseumMap.Area,d.arrival.x,d.arrival.z)&&SpawnPoints.InBounds(FolkMuseumMap.Area,d.outside.x,d.outside.z),"Museum approach clipped");
            Check(Vector3.Distance(d.gate.Position,d.outside.Position)>4&&Vector3.Distance(d.arrival.Position,d.gate.Position)>70,"Unsafe entry overlap");
            Check(FolkMuseumMap.Houses.Length==5&&FolkMuseumMap.Regions.Distinct().Count()==5&&FolkMuseumMap.Houses.All(p=>SpawnPoints.InBounds(FolkMuseumMap.Scene,p.x,p.z)),"Five distinct sample placements missing");
            var s=new SaveData{scene=FolkMuseumMap.Scene,spawnId="ch2.entry",x=0,y=.075f,z=12,positionHasHeight=true,mapArea=FolkMuseumMap.Area,pageFound=true,keyFound=true,caseComplete=true};var copy=GameState.Decode(JsonUtility.ToJson(s));
            Check(copy!=null&&copy.scene==s.scene&&copy.z==12&&copy.mapArea==s.mapArea&&copy.chapterFlags.Contains("COFFEE_CASE_COMPLETE"),"Museum save lost position/legacy progress");
            Check(ChapterTwoMap.DistrictPosition(copy)==loc.Position,"Fictional exhibit coordinates presented as surveyed map positions");
            s.x=99999;copy=GameState.Decode(JsonUtility.ToJson(s));Check(copy!=null&&copy.x==0&&copy.z==-43&&copy.pageFound&&copy.keyFound,"Invalid exhibit spawn recovery lost evidence");
            foreach(int version in new[]{1,2,3}){var old=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"CoffeeMine\",\"pageFound\":true,\"keyFound\":true}");Check(old!=null&&old.pageFound&&old.keyFound&&!old.chapterFlags.Contains("FOLK_LETTER")&&!old.discoveries.Contains(FolkMuseumMap.Location),"Old save granted a museum quest/discovery");}
            var inside=new SaveData{scene=FolkMuseumMap.Area,spawnId="ch2.entry",x=2300,z=90,pageFound=true,keyFound=true};Check(FolkMuseumMap.InsideMuseum(inside.x,inside.z),"Museum recovery fixture not inside source boundary");copy=GameState.Decode(JsonUtility.ToJson(inside));Check(copy.x==d.outside.x&&copy.z==d.outside.z&&copy.pageFound&&copy.keyFound,"Unrendered real exhibit area not recovered at game threshold");
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.FolkMuseum)&&new ChapterQuest(fresh).CanEnter(SceneKind.MuseumApproach)&&fresh.chapterFlags.Count==0,"Early exploration blocked or rewards fabricated");
            for(int i=0;i<6;i++)Check(PixelArt.FolkTile(i).filterMode==FilterMode.Point&&PixelArt.FolkTile(i).wrapMode==TextureWrapMode.Repeat,"Original material sampling/tiling "+i);
            for(int i=0;i<4;i++){var p=PixelArt.FolkGarden(i).texture.GetPixels32();Check(p.Any(c=>c.a<20)&&p.Any(c=>c.a>240),"Garden sprite transparency lost "+i);}
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/folk-checks.txt","PASS "+count+": stable source/scene IDs, connected transfer metadata, safe spawns, five sample placements, map entrance anchoring, legacy save retention and invalid recovery, no mission grants, original point-filtered materials. Art and normal-control traversal acceptance separate.");Debug.Log("FOLK_MUSEUM_CHECKS_PASS "+count);
        }
    }
}
