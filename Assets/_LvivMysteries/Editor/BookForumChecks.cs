using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class BookForumChecks
    {
        public static void Run(){ChapterTwoBuild.Prepare();WesternChecks.ValidateExisting();PalaceChecks.Validate();Validate();}
        public static void Validate()
        {
            int count=0;void Check(bool ok,string name){count++;if(!ok)throw new Exception(name);}
            Check((int)SceneKind.PotockiGallery==18&&(int)SceneKind.BookForumFestival==19,"Scene enum compatibility");
            var place=ChapterTwoMap.Place(BookForumEvent.LocationId);
            Check(place.enabled&&place.scene==BookForumEvent.Scene&&place.area=="WesternCenter"&&place.osmId=="way/160741190"&&place.edge==17,"Arts Palace source entrance binding");
            Check(!BookForumEvent.CanEnter(new SaveData()),"Fictional event starts active");
            var legacy=GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"pageFound\":true,\"keyFound\":true,\"caseComplete\":true,\"chocolateFlags\":[\"RECIPE_COMPLETED\"]}");
            Check(legacy!=null&&!legacy.fictionalBookForumEvent&&legacy.chapterFlags.Contains("COFFEE_CASE_COMPLETE")&&legacy.chocolateFlags.Contains("RECIPE_COMPLETED"),"Missing event flag altered legacy progress");
            foreach(int version in new[]{1,2,3}){
                var old=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"CoffeeMine\",\"pageFound\":true,\"keyFound\":true}");
                Check(old!=null&&!old.fictionalBookForumEvent&&old.pageFound&&old.keyFound&&old.chapterFlags.Contains("PAGE_02"),"Old save event initialization "+version);
            }
            var active=new SaveData{scene=BookForumEvent.Scene,spawnId="ch2.entry",x=3,z=-2,y=.075f,positionHasHeight=true,fictionalBookForumEvent=true,mapArea="WesternCenter",mapDestination=BookForumEvent.LocationId};
            var copy=GameState.Decode(JsonUtility.ToJson(active));
            Check(copy!=null&&copy.scene==active.scene&&copy.x==active.x&&BookForumEvent.CanEnter(copy)&&copy.chapterFlags.Count==0,"Event preference/position roundtrip or undeserved mission rewards");
            Check(ChapterTwoMap.DistrictPosition(copy)==place.Position&&ChapterTwoMap.Area(copy.scene)=="WesternCenter","Event hall map position");
            active.fictionalBookForumEvent=false;active.chapterFlags.Add("BOOK_COMPLETE");active.chocolateFlags.Add("RECIPE_COMPLETED");
            copy=GameState.Decode(JsonUtility.ToJson(active));
            Check(copy.scene=="WesternCenter"&&copy.spawnId==place.spawnId&&Mathf.Abs(copy.x-place.x)<.001f&&copy.chapterFlags.Contains("BOOK_COMPLETE")&&copy.chocolateFlags.Contains("RECIPE_COMPLETED"),"Closed event did not recover at its matching street entrance");
            active.fictionalBookForumEvent=true;active.x=99999;active.z=99999;active.spawnId="invalid";
            copy=GameState.Decode(JsonUtility.ToJson(active));
            Check(copy.scene==BookForumEvent.Scene&&copy.spawnId=="ch2.entry"&&SpawnPoints.InBounds(copy.scene,copy.x,copy.z),"Active event invalid-position recovery");
            Check(SpawnPoints.ValidId("WesternCenter",place.spawnId)&&!SpawnPoints.ValidId("OldTown",place.spawnId),"Festival exits into wrong district");
            Check(Enumerable.Range(0,9).Select(i=>PixelArt.ForumTile(i).name).Distinct().Count()==9,"Cover/banner material cache collision");
            Check(Enumerable.Range(0,6).All(i=>PixelArt.ForumTile(i).height==176)&&Enumerable.Range(6,3).All(i=>PixelArt.ForumTile(i).height==240),"Unequal source rows cropped as equal tiles");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/bookforum-checks.txt",$"PASS {count}: appended scene, source entrance, default-off event, v1/v2/v3 compatibility, active/closed reloads, valid recovery and matching returns, no quest rewards, nine distinct original artwork regions. Play Mode/touch acceptance separate.");Debug.Log("BOOKFORUM_CHECKS_PASS "+count);
        }
    }
}
