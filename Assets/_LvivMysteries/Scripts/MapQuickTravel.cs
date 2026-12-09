using System;
using UnityEngine;
namespace LvivMysteries
{
    public readonly struct MapTravelTarget
    {
        public readonly string scene,spawn;public readonly Vector3 position;
        public MapTravelTarget(string area,string entry,Vector3 point){scene=area;spawn=entry;position=point;}
    }
    public static class MapQuickTravel
    {
        public const string OperaSpawn="quick.lv_opera",CastleSpawn="quick.lv_high_castle",FedorovSpawn="quick.lv_fedorov_market";
        // Reviewed walking poses on the unchanged authored map, not invented OSM coordinates.
        public static bool ExtraSpawn(string scene,string spawn,out Vector3 point)
        {
            // The POI denotes the monument itself. Arrive on its clear southern approach.
            // The old alias also recovers older saves whose position intersects its plinth.
            if(scene=="OldTown"&&(spawn==FedorovSpawn||spawn=="ch2.lv_fedorov_market")){point=new Vector3(237.905f,.05f,79.616f);return true;}
            if(scene=="OldTown"&&spawn=="quick.lv_diana_cafe"){point=new Vector3(77.991f,.05f,-17);return true;}
            if(scene=="OldTown"&&spawn=="quick.lv_koliy"){point=new Vector3(183.139f,.05f,-109.123f);return true;}
            if(scene=="OldTown"&&spawn=="quick.lv_mytna"){point=new Vector3(348.003f,.05f,-284.954f);return true;}
            if(scene=="OldTown"&&spawn=="quick.lv_boim"){point=new Vector3(-43.022f,.05f,-123.061f);return true;}
            if(scene=="OperaPlaza"&&spawn==OperaSpawn){point=new Vector3(-329.94f,.05f,193.93f);return true;}
            if(scene==HighCastleMap.Scene&&spawn==CastleSpawn){point=new Vector3(588.993f,26.24f,688.026f);return true;}
            point=default;return false;
        }
        public static bool TryResolve(string id,out MapTravelTarget target)
        {
            target=default;if(string.IsNullOrEmpty(id))return false;var place=ChapterTwoMap.Place(id);string scene,spawn;
            if(place!=null){
                if(!place.enabled)return false;
                scene=place.scene;
                if(id=="LV_DIANA_CAFE"||id=="LV_KOLIY"||id=="LV_MYTNA"||id=="LV_BOIM")spawn="quick."+id.ToLowerInvariant();
                else if(id=="LV_FEDOROV_MARKET")spawn=FedorovSpawn;
                else if(id=="LV_OPERA")spawn=OperaSpawn;
                else if(id=="LV_HIGH_CASTLE")spawn=CastleSpawn;
                else if(id==BookForumEvent.LocationId){scene="WesternCenter";spawn=place.spawnId;}
                else spawn=scene=="OldTown"?place.spawnId:SpawnPoints.Entry(scene);
            }else{
                scene="OldTown";
                switch(id){
                    case "coffee.venue":spawn="town.coffee";break;
                    case "pharmacy.venue":spawn="town.pharmacy";break;
                    case "gaslamp.venue":spawn="town.gaslamp";break;
                    case "archive.venue":spawn="town.archive";break;
                    case "chocolate.venue":spawn="town.chocolate";break;
                    case "townhall":case "oldtown.return":case "western.oldtown.return":case "highcastle.oldtown.return":case "park.oldtown.return":case "museum.oldtown.return":case "lychakiv.oldtown.return":spawn="town.start";break;
                    case "western.route":scene="WesternCenter";spawn="ch2.entry";break;
                    default:return false;
                }
            }
            if(!Enum.TryParse<SceneKind>(scene,out _)||!SpawnPoints.ValidId(scene,spawn))return false;
            var position=SpawnPoints.Get(scene,spawn);if(!SpawnPoints.InBounds(scene,position.x,position.z))return false;
            target=new MapTravelTarget(scene,spawn,position);return true;
        }
    }
}
