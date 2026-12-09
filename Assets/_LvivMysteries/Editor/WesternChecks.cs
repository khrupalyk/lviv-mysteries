using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace LvivMysteries.Editor
{
    public static class WesternChecks
    {
        public static void Run()
        {
            const string prefabPath="Assets/_LvivMysteries/Resources/ChapterTwo/ScientistsStairFlight.prefab";
            if(!File.Exists(prefabPath)){var root=new GameObject("ScientistsStairFlight");root.SetActive(false);root.AddComponent<ScientistsStairModule>();PrefabUtility.SaveAsPrefabAsset(root,prefabPath);UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();}
            ChapterTwoBuild.Prepare();ValidateExisting();
        }
        public static void ValidateExisting()
        {
            if(!File.Exists("Assets/_LvivMysteries/Resources/ChapterTwo/ScientistsStairFlight.prefab"))throw new Exception("Authored Scientists stair prefab missing");
            ElevationMapChecks.Run();int checks=0;
            void Check(bool ok,string name){checks++;if(!ok)throw new Exception(name);}
            Check((int)SceneKind.ArsenalExhibit==15&&(int)SceneKind.WesternCenter==16&&(int)SceneKind.ScientistsHall==17,"Existing enum values reordered");
            var loc=ChapterTwoMap.Place("LV_SCIENTISTS");Check(loc.enabled&&loc.area=="WesternCenter"&&loc.scene=="ScientistsHall"&&loc.osmId=="way/165709572"&&loc.edge==7,"Scientists source binding");
            Check(SpawnPoints.ValidId("WesternCenter",loc.spawnId)&&!SpawnPoints.ValidId("OldTown",loc.spawnId),"Cross-district return spawn");
            var p=SpawnPoints.Get("WesternCenter",loc.spawnId);Check(Vector3.Distance(p,loc.Position)<.001f,"Matching street return");
            Check(SpawnPoints.InBounds("WesternCenter",ChapterTwoMap.WestTownGate.x,ChapterTwoMap.WestTownGate.z)&&SpawnPoints.InBounds("OldTown",ChapterTwoMap.TownWestGate.x,ChapterTwoMap.TownWestGate.z),"District crossing outside bounds");
            foreach(string scene in new[]{"WesternCenter","ScientistsHall"}){var save=GameState.Decode("{\"saveVersion\":3,\"scene\":\""+scene+"\",\"spawnId\":\"bad\",\"x\":999999,\"z\":999999,\"chapterFlags\":[\"BOOK_COMPLETE\"],\"chocolateFlags\":[\"RECIPE_COMPLETED\"]}");Check(save!=null&&SpawnPoints.InBounds(scene,save.x,save.z)&&save.chapterFlags.Contains("BOOK_COMPLETE")&&save.chocolateFlags.Contains("RECIPE_COMPLETED"),"New scene recovery lost legacy progress "+scene);}
            var raised=new SaveData{scene="ScientistsHall",spawnId="ch2.entry",x=9.3f,y=4.675f,z=6.7f,positionHasHeight=true,mapArea="WesternCenter",mapDestination="LV_SCIENTISTS"};var reload=GameState.Decode(JsonUtility.ToJson(raised));Check(Mathf.Abs(reload.y-raised.y)<.001f&&reload.mapArea==raised.mapArea&&reload.mapDestination==raised.mapDestination,"Upper-gallery height or map selection lost");
            Check(ChapterTwoMap.Area("ScientistsHall")=="WesternCenter"&&ChapterTwoMap.DistrictPosition(raised)==loc.Position,"Interior map position/area");
            var fresh=new SaveData();Check(new ChapterQuest(fresh).CanEnter(SceneKind.ScientistsHall)&&new ChapterQuest(fresh).CanEnter(SceneKind.WesternCenter)&&fresh.chapterFlags.Count==0,"Exploration granted or required mission flags");
            var alpha=PixelArt.ScientistsTile(2).GetPixels32();Check(alpha.Any(c=>c.a<20)&&alpha.Any(c=>c.a>240),"Pierced carved railing lost transparency");
            Check(Enumerable.Range(0,4).Select(i=>PixelArt.ScientistsTile(i).name).Distinct().Count()==4,"Atlas regions share a cached material name");
            Check(ChapterTwoMap.OverviewGeography().roads.Length>6000,"Connecting overview source roads missing");
            Directory.CreateDirectory("Builds/QA/mission-final-audit-13");File.WriteAllText("Builds/QA/mission-final-audit-13/western-checks.txt",$"PASS {checks}: appended enums, source facade, district crossing/returns, invalid save recovery, upper-gallery height, interior map position, early exploration, railing alpha, connected overview vectors. Geometry/logic checks, not a runtime walkthrough.");Debug.Log("WESTERN_CHECKS_PASS "+checks);
        }
    }
}
