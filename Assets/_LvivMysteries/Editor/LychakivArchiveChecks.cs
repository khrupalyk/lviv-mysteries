using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class LychakivArchiveChecks
    {
        static int count;static void Check(bool pass,string name){count++;if(!pass)throw new Exception("Lychakiv: "+name);}
        public static void Run(){ChapterTwoBuild.Prepare();Validate();}
        public static void Validate()
        {
            count=0;var d=LychakivArchiveMap.Details;var p=ChapterTwoMap.Place(LychakivArchiveMap.Location);
            Check((int)SceneKind.StryiskyiPark==23&&(int)SceneKind.LychakivApproach==24&&(int)SceneKind.LychakivArchive==25,"append-only scene values");
            Check(p.enabled&&p.osmId=="relation/1768173"&&p.entranceOsmId=="node/1630255425"&&p.scene==LychakivArchiveMap.Scene&&p.area==LychakivArchiveMap.Area,"source identity and entrance");
            Check(d.sourceGate==p.entranceOsmId&&d.sourceBoundary==p.osmId&&d.transferLengthMetres>1300&&d.transferLengthMetres<1500,"connected public transfer metadata");
            Check(d.cemeteryRings.Length==1&&d.cemeteryHoles.Length==1,"source boundary and courtyard exclusion retained");
            Check(!LychakivArchiveMap.InsideCemetery(d.outside.x,d.outside.z)&&!LychakivArchiveMap.InsideCemetery(d.arrival.x,d.arrival.z),"public-side threshold and arrival");
            Check(ChapterTwoMap.Outdoor(SceneKind.LychakivApproach)&&!ChapterTwoMap.Outdoor(SceneKind.LychakivArchive),"outdoor/interior camera classification");
            Check(SpawnPoints.ValidId("OldTown","ch2.lychakiv.return")&&SpawnPoints.Get("OldTown","ch2.lychakiv.return")==d.townReturn.Position,"matching city return");
            Check(SpawnPoints.ValidId(LychakivArchiveMap.Area,"ch2.lv_lychakiv")&&SpawnPoints.Get(LychakivArchiveMap.Area,"ch2.lv_lychakiv")==d.outside.Position,"matching source-gate return");
            foreach(var point in new[]{d.arrival,d.outside})Check(SpawnPoints.InBounds(LychakivArchiveMap.Area,point.x,point.z),"approach spawn bounds");
            foreach(var point in new[]{d.townGate,d.townReturn})Check(SpawnPoints.InBounds("OldTown",point.x,point.z),"OldTown travel bounds");
            Check(Vector3.Distance(d.gate.Position,d.outside.Position)>5&&Vector3.Distance(d.gate.Position,d.arrival.Position)>60,"no immediate transition loops");
            var saved=new SaveData{scene=LychakivArchiveMap.Scene,spawnId="ch2.entry",x=4,y=.075f,z=2,positionHasHeight=true,mapArea=LychakivArchiveMap.Area,mapDestination=LychakivArchiveMap.Location,pageFound=true,keyFound=true,caseComplete=true};
            var copy=GameState.Decode(JsonUtility.ToJson(saved));Check(copy!=null&&copy.x==4&&copy.z==2&&copy.scene==saved.scene&&copy.mapArea==saved.mapArea&&copy.mapDestination==saved.mapDestination,"archive pose and map persistence");
            Check(copy.chapterFlags.Contains("COFFEE_CASE_COMPLETE")&&copy.pageFound&&copy.keyFound,"coffee migration retained");
            Check(ChapterTwoMap.DistrictPosition(copy)==p.Position,"fictional archive maps to source entrance");
            saved.x=99999;copy=GameState.Decode(JsonUtility.ToJson(saved));Check(copy!=null&&copy.x==0&&copy.z==-7.5f&&copy.pageFound&&copy.keyFound,"invalid interior position recovery");
            var inside=new SaveData{scene=LychakivArchiveMap.Area,spawnId="ch2.entry",x=d.gate.x+30,z=d.gate.z-30,pageFound=true,keyFound=true};
            Check(LychakivArchiveMap.InsideCemetery(inside.x,inside.z),"inside-boundary recovery fixture");copy=GameState.Decode(JsonUtility.ToJson(inside));Check(copy.x==d.outside.x&&copy.z==d.outside.z&&copy.pageFound&&copy.keyFound,"cemetery save recovers to public threshold without reward loss");
            foreach(int version in new[]{1,2,3}){var old=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"CoffeeMine\",\"pageFound\":true,\"keyFound\":true}");Check(old!=null&&old.pageFound&&old.keyFound&&!old.chapterFlags.Contains("LYCHAKIV_LETTERS")&&!old.discoveries.Contains(LychakivArchiveMap.Location),"old save does not fabricate archive progress");}
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.LychakivArchive)&&new ChapterQuest(fresh).CanEnter(SceneKind.LychakivApproach)&&fresh.chapterFlags.Count==0,"early exploration without mission activation");
            for(int i=0;i<6;i++)Check(PixelArt.ArchiveTile(i).filterMode==FilterMode.Point&&PixelArt.ArchiveTile(i).wrapMode==TextureWrapMode.Repeat,"original crisp material "+i);
            for(int i=0;i<4;i++)Check(PixelArt.ArchiveIllustration(i).filterMode==FilterMode.Point&&PixelArt.ArchiveIllustration(i).width==160,"four original inspected illustrations "+i);
            Check(LychakivArchiveMap.Displays.Length==4&&LychakivArchiveMap.Titles.Distinct().Count()==4&&LychakivArchiveMap.Displays.All(v=>SpawnPoints.InBounds(LychakivArchiveMap.Scene,v.x,v.z)),"four distinct display positions");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/lychakiv-checks.txt","PASS "+count+": append-only scenes, source public approach and boundary hole, matched travel, position/map/legacy saves, cemetery recovery, original point-filtered materials and illustrations, exploration without mission rewards. Visual and actual-control acceptance separate.");Debug.Log("LYCHAKIV_ARCHIVE_CHECKS_PASS "+count);
        }
    }
}
