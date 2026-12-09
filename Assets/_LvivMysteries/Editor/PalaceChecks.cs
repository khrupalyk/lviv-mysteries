using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class PalaceChecks
    {
        public static void Run(){ChapterTwoBuild.Prepare();WesternChecks.ValidateExisting();Validate();}
        public static void Validate()
        {
            int n=0;void Check(bool ok,string name){n++;if(!ok)throw new Exception(name);}
            var p=ChapterTwoMap.Place("LV_POTOCKI");Check(p.enabled&&p.osmId=="way/170023137"&&p.scene=="PotockiGallery"&&p.area=="WesternCenter"&&p.edge==14,"Palace source/scene binding");
            Check((int)SceneKind.ScientistsHall==17&&(int)SceneKind.PotockiGallery==18,"Scene enum order changed");Check(ChapterTwoMap.Geography("WesternCenter").bounds[1]>=-250,"District clips palace footprint");
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.PotockiGallery)&&fresh.chapterFlags.Count==0,"Early gallery exploration gated or rewarded a mission");
            var state=new SaveData{scene="PotockiGallery",spawnId="ch2.entry",x=5,y=.075f,z=2,positionHasHeight=true,mapDestination="LV_POTOCKI",mapArea="WesternCenter",pageFound=true,keyFound=true,caseComplete=true};var copy=GameState.Decode(JsonUtility.ToJson(state));Check(copy!=null&&copy.scene==state.scene&&copy.x==state.x&&copy.mapDestination==state.mapDestination&&copy.chapterFlags.Contains("COFFEE_CASE_COMPLETE"),"Gallery save roundtrip lost legacy coffee progress");
            Check(ChapterTwoMap.DistrictPosition(copy)==p.Position&&ChapterTwoMap.Area(copy.scene)=="WesternCenter","Gallery map position/area incorrect");
            copy=GameState.Decode("{\"saveVersion\":3,\"scene\":\"PotockiGallery\",\"spawnId\":\"bad\",\"x\":999999,\"z\":999999}");Check(copy!=null&&copy.spawnId=="ch2.entry"&&SpawnPoints.InBounds(copy.scene,copy.x,copy.z),"Invalid palace save position recovery");
            Check(SpawnPoints.ValidId("WesternCenter",p.spawnId)&&!SpawnPoints.ValidId("OldTown",p.spawnId)&&SpawnPoints.Get("WesternCenter",p.spawnId)==p.Position,"Palace return uses wrong district");
            Check(Enumerable.Range(0,6).Select(i=>PixelArt.PalacePainting(i).name).Distinct().Count()==6,"Painting atlas material-name collision");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/palace-checks.txt",$"PASS {n}: source entrance, appended enum, complete district bounds, early exploration, save/legacy progress, interior map, invalid recovery, matching return, six original atlas regions. Runtime walk/visual acceptance separate.");Debug.Log("PALACE_CHECKS_PASS "+n);
        }
    }
}
