using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class ElevationMapChecks
    {
        public static void Run()
        {
            ChapterChecks.Run();ChocolateChecks.Run();ChapterTwoBuild.MapChecks();int checks=0;
            void Check(bool pass,string name){checks++;if(!pass)throw new Exception(name);}
            foreach(int version in new[]{1,2,3}){var old=GameState.Decode("{\"saveVersion\":"+version+",\"scene\":\"OldTown\",\"x\":55,\"z\":-28,\"ledgerRead\":true,\"pageFound\":true}");Check(old!=null&&old.ledgerRead&&old.pageFound&&!old.positionHasHeight,"Legacy save height or coffee progress lost v"+version);}
            var entry=ChapterTwoMap.Place("LV_ARSENAL");
            var raised=new SaveData{scene="OldTown",spawnId=entry.spawnId,x=entry.x+.5f,z=entry.z-2,y=.75f,positionHasHeight=true,ledgerRead=true,pageFound=true};var copy=GameState.Decode(JsonUtility.ToJson(raised));Check(copy.positionHasHeight&&Mathf.Abs(copy.y-.75f)<.001f&&copy.pageFound&&copy.ledgerRead,"Raised position or coffee evidence did not round trip");
            raised.y=999;copy=GameState.Decode(JsonUtility.ToJson(raised));Check(Mathf.Abs(copy.y-.05f)<.001f&&Vector2.Distance(new Vector2(copy.x,copy.z),new Vector2(entry.x,entry.z))<.01f,"Invalid height did not recover at the matching entrance");
            var trapped=GameState.Decode("{\"saveVersion\":3,\"chapterTwoMapVersion\":2,\"scene\":\"OldTown\",\"spawnId\":\"ch2.lv_arsenal\",\"x\":256.59,\"z\":-41.25,\"pageFound\":true}");Check(Vector2.Distance(new Vector2(trapped.x,trapped.z),new Vector2(entry.x,entry.z))<.01f&&trapped.pageFound,"Old bastion approach migration failed");
            var city=ChapterTwoMap.OverviewGeography();Check(ChapterTwoMap.Locations.Length==19&&ChapterTwoMap.Locations.All(p=>!string.IsNullOrEmpty(p.osmId)&&float.IsFinite(p.x)&&float.IsFinite(p.z)),"Full map has missing or unsourced locations");
            foreach(var place in ChapterTwoMap.Locations)Check(place.x>=city.bounds[0]&&place.x<=city.bounds[1]&&place.z>=city.bounds[2]&&place.z<=city.bounds[3],"Overview misses "+place.id);
            Check(ChapterTwoMap.Place("LV_HIGH_CASTLE").osmId=="node/4716033089","Castle map pin used a restaurant");Check(ChapterTwoMap.Place("LV_LYCHAKIV").osmId=="relation/1768173","Cemetery map pin used a tram stop");
            var mapSave=new SaveData{scene="OldTown",mapArea="AllLviv",mapDestination="LV_ARSENAL"};copy=GameState.Decode(JsonUtility.ToJson(mapSave));Check(copy.mapArea=="AllLviv"&&copy.mapDestination=="LV_ARSENAL","Full overview selection did not persist");
            Check(ChapterTwoMap.Locations.All(p=>p.enabled)&&ChapterTwoMap.Locations.Where(p=>p.scene!="OldTown").All(p=>File.Exists("Assets/_LvivMysteries/Scenes/"+p.scene+".unity")),"19-location scene connections incomplete");Check(File.Exists("Assets/_LvivMysteries/Scenes/LychakivApproach.unity")&&(int)SceneKind.LychakivArchive==25,"Lychakiv append-only scene pair missing");Check((int)SceneKind.ArsenalExhibit==15,"Existing scene enum values changed");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/elevation-map-checks.txt",$"PASS {checks}: height round trips, v1/v2/v3 coffee retention, invalid height and old approach recovery; full 19-location sourced bounds; correct castle/cemetery identities; overview save; all19 scene connections present; old scene indices retained.");Debug.Log("ELEVATION_MAP_CHECKS_PASS "+checks);
        }
    }
}
