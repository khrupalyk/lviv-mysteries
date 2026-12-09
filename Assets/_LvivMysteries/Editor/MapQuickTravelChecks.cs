using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class MapQuickTravelChecks
    {
        const string Dir="Builds/QA/naming-scenario-061/unit-checks/MapQuickTravelChecks";static readonly List<string> results=new();
        static void Check(bool valid,string name){if(!valid)throw new Exception("MAP QUICK TRAVEL CHECK: "+name);results.Add("PASS "+name);}
        public static void RunAll(){VirmenkaMissionChecks.RunAll();Run();}
        public static void Run()
        {
            results.Clear();Directory.CreateDirectory(Dir);var catalog=LvivBuild.ProductionPaths().Select(p=>Path.GetFileNameWithoutExtension(p)).ToHashSet();
            foreach(var location in ChapterTwoMap.Locations.Where(p=>p.enabled)){
                Check(MapQuickTravel.TryResolve(location.id,out var target),"released location resolves "+location.id);
                Check(catalog.Contains(target.scene)&&SpawnPoints.ValidId(target.scene,target.spawn)&&SpawnPoints.InBounds(target.scene,target.position.x,target.position.z),"catalog and valid stable arrival "+location.id);
                var s=new SaveData{scene=target.scene,spawnId=target.spawn,x=target.position.x,y=target.position.y,z=target.position.z,positionHasHeight=true,mapDestination=location.id};var loaded=GameState.Decode(JsonUtility.ToJson(s));
                Check(loaded.scene==target.scene&&loaded.spawnId==target.spawn&&Mathf.Abs(loaded.x-s.x)<.01f&&Mathf.Abs(loaded.y-s.y)<.01f&&Mathf.Abs(loaded.z-s.z)<.01f,"interrupted transition/restart retains arrival "+location.id);
                Check(loaded.chapterFlags.Count==0&&loaded.chapterTwo.rewards.Count==0&&!loaded.fictionalBookForumEvent,"travel does not invent rewards or event preference "+location.id);
            }
            foreach(string id in new[]{"coffee.venue","pharmacy.venue","gaslamp.venue","archive.venue"})Check(MapQuickTravel.TryResolve(id,out var target)&&target.scene=="OldTown","ChapterOne destination stays outside its progression gate "+id);
            Check(MapQuickTravel.TryResolve(BookForumEvent.LocationId,out var forum)&&forum.scene=="WesternCenter","fictional BookForum remains opt-in at exterior");
            Check(MapQuickTravel.TryResolve("LV_OPERA",out var opera)&&Vector3.Distance(opera.position,ChapterTwoMap.OperaTownGate)>30,"Opera jump reaches plaza rather than distant street transition");
            Check(MapQuickTravel.TryResolve("LV_HIGH_CASTLE",out var hill)&&hill.position.y>25&&Vector3.Distance(hill.position,HighCastleMap.Details.peak.Position)<8,"HighCastle jump reaches reviewed summit platform");
            Check(MapQuickTravel.TryResolve("LV_FEDOROV_MARKET",out var market)&&market.spawn==MapQuickTravel.FedorovSpawn&&Vector3.Distance(market.position,ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position)>4,"Fedorov jump avoids monument POI center");
            Check(MapQuickTravel.ExtraSpawn("OldTown","ch2.lv_fedorov_market",out var oldMarket)&&Vector3.Distance(oldMarket,market.position)<.01f,"older Fedorov spawn alias recovers to clear approach");
            Check(!MapQuickTravel.ExtraSpawn("OperaPlaza",MapQuickTravel.FedorovSpawn,out _),"Fedorov override cannot cross scenes");
            Check(!MapQuickTravel.TryResolve(null,out _)&&!MapQuickTravel.TryResolve("",out _)&&!MapQuickTravel.TryResolve("unreleased.scene",out _),"invalid targets rejected");
            var place=ChapterTwoMap.Place("LV_VIRMENKA");bool enabled=place.enabled;try{place.enabled=false;Check(!MapQuickTravel.TryResolve(place.id,out _),"future disabled location cannot be jumped to");}finally{place.enabled=enabled;}
            Check(!MapQuickTravel.ExtraSpawn("OldTown",MapQuickTravel.CastleSpawn,out _)&&!MapQuickTravel.ExtraSpawn(HighCastleMap.Scene,"arbitrary",out _),"extra spawn IDs cannot cross scenes");
            foreach(string scene in new[]{"ChocolateTerrace","ChocolateCafe","ChocolateWorkshop","ChocolateShop"}){Check(ChocolateQuest.ReturnRoute(scene,out var destination,out var entry,out var label)&&catalog.Contains(destination)&&SpawnPoints.ValidId(destination,entry)&&!string.IsNullOrEmpty(label),"visible chocolate return has a valid matching entry "+scene);}
            Check(!ChocolateQuest.ReturnRoute("OldTown",out _,out _,out _),"chocolate floor button excluded outdoors");
            File.WriteAllLines(Dir+"/quick-travel-tests.txt",results);Debug.Log("MAP_QUICK_TRAVEL_CHECKS_PASS "+results.Count);
        }
    }
}
