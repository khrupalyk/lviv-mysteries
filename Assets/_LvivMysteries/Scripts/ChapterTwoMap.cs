using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class ChapterTwoLocation
    {
        public string id,title,address,osmId,entranceOsmId,scene,area,spawnId,buildingId,fiction,sourceDate;
        public int[] facadeEdges;public bool enabled;public float x,z,wallX,wallZ,doorX,doorZ,yaw,width;public int edge;
        public Vector3 Position=>new Vector3(x,.05f,z);
        public Vector3 Wall=>new Vector3(wallX,0,wallZ);
    }
    [Serializable] public class ChapterTwoLocations {public ChapterTwoLocation[] locations;}

    public static class ChapterTwoMap
    {
        static ChapterTwoLocation[] locations;static GeoWorld town,opera,western,hill,museum,park,lychakiv,circus,overviewMap;
        public static Vector3 CircusCenter=>CircusAreaDefinition.Current.Origin;
        public static Vector3 CircusArrival=>CircusAreaDefinition.Current.Arrival;
        public static ChapterTwoLocation[] Locations=>locations??=JsonUtility.FromJson<ChapterTwoLocations>(Resources.Load<TextAsset>("ChapterTwo/locations").text).locations;
        public static ChapterTwoLocation Place(string id)=>Array.Find(Locations,p=>p.id==id);
        public static GeoWorld Geography(bool operaArea=false)
        {
            if(operaArea)return opera??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/opera_world").text);
            return town??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/oldtown_world").text);
        }
        public static GeoWorld OverviewGeography()=>overviewMap??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/city_overview").text);
        public static GeoWorld Geography(string area)=>area=="CircusPlaza"?circus??=CircusAreaDefinition.Current.CreateMap():area==LychakivArchiveMap.Area?lychakiv??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/lychakiv_approach_world").text):area==StryiskyiParkMap.Scene?park??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/stryiskyi_world").text):area==FolkMuseumMap.Area?museum??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/museum_approach_world").text):area==HighCastleMap.Scene?hill??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/high_castle_world").text):area=="WesternCenter"?western??=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/western_world").text):Geography(area=="OperaPlaza");
        public static bool IsScene(string scene)=>scene=="CircusPlaza"||scene=="VirmenkaCafe"||scene=="ItalianCourtyard"||scene=="DzygaGallery"||scene=="NaBambetli"||scene=="OperaPlaza"||scene=="ArsenalExhibit"||scene=="WesternCenter"||scene=="ScientistsHall"||scene=="PotockiGallery"||scene=="BookForumFestival"||scene==HighCastleMap.Scene||scene==FolkMuseumMap.Area||scene==FolkMuseumMap.Scene||scene==StryiskyiParkMap.Scene||scene==LychakivArchiveMap.Area||scene==LychakivArchiveMap.Scene;
        public static bool Outdoor(SceneKind kind)=>kind==SceneKind.CircusPlaza||kind==SceneKind.OldTown||kind==SceneKind.OperaPlaza||kind==SceneKind.WesternCenter||kind==SceneKind.HighCastleViewpoint||kind==SceneKind.MuseumApproach||kind==SceneKind.FolkMuseum||kind==SceneKind.StryiskyiPark||kind==SceneKind.LychakivApproach;
        public static string Area(string scene)=>scene==LychakivArchiveMap.Area?scene:scene=="CircusPlaza"||scene=="WesternCenter"||scene=="OperaPlaza"||scene==HighCastleMap.Scene||scene==FolkMuseumMap.Area||scene==StryiskyiParkMap.Scene?scene:ForScene(scene)?.area??"OldTown";
        public static ChapterTwoLocation ForScene(string scene)=>Array.Find(Locations,p=>p.enabled&&p.scene==scene&&IsScene(scene));
        public static ChapterTwoLocation Frontage(string building,int edge)=>Array.Find(Locations,p=>p.enabled&&p.buildingId==building&&(p.edge==edge||Array.IndexOf(p.facadeEdges??Array.Empty<int>(),edge)>=0));
        public static string DestinationTitle(string id)
        {
            if(string.IsNullOrEmpty(id))return "Місце на мапі";
            var legacy=WorldDisplayNames.Legacy(id);if(legacy!=null)return legacy;
            var place=Place(id);if(place!=null)return WorldDisplayNames.Location(id,place.title);
            return id switch
            {
                "korniakt.tower"=>"Вежа Корнякта", "shevchenko.monument"=>"Пам’ятник Тарасові Шевченку",
                "western.route"=>"До Будинку вчених · перехід",
                "oldtown.return" or "western.oldtown.return" or "highcastle.oldtown.return" or "park.oldtown.return" or "museum.oldtown.return" or "lychakiv.oldtown.return"=>"До Старого міста",
                "townhall"=>"Ратуша", _=>"Місце на мапі"
            };
        }
        public static bool KnownDestination(string id)=>id=="lychakiv.oldtown.return"||id=="oldtown.return"||id=="western.route"||id=="western.oldtown.return"||id=="highcastle.oldtown.return"||id=="park.oldtown.return"||id=="museum.oldtown.return"||Locations.Any(p=>p.enabled&&p.id==id)||Geography().pois.Any(p=>p.id==id);
        public static Vector3 DistrictPosition(SaveData s)
        {
            if(s.scene=="OldTown"||s.scene=="OperaPlaza"||s.scene=="WesternCenter"||s.scene=="CircusPlaza"||s.scene==HighCastleMap.Scene||s.scene==FolkMuseumMap.Area||s.scene==StryiskyiParkMap.Scene||s.scene==LychakivArchiveMap.Area)return new Vector3(s.x,0,s.z);
            var location=ForScene(s.scene);if(location!=null)return location.Position;
            return SpawnPoints.Get("OldTown",ChocolateQuest.IsScene(s.scene)?"town.chocolate":s.scene=="Pharmacy"?"town.pharmacy":s.scene=="GasLamp"?"town.gaslamp":s.scene=="DragonArchive"?"town.archive":"town.coffee");
        }
        public static readonly Vector3 TownOperaGate=new Vector3(-329,.05f,139);
        public static readonly Vector3 OperaTownGate=new Vector3(-329,.05f,151);
        public static readonly Vector3 TownWestGate=new Vector3(-432,.05f,-8.4f);
        public static readonly Vector3 WestTownGate=new Vector3(-452,.05f,-1.2f);
        public static Vector3[] Gates(string area)=>area=="CircusPlaza"?Array.Empty<Vector3>():area==LychakivArchiveMap.Area?new[]{LychakivArchiveMap.Details.arrival.Position}:area=="OldTown"?new[]{TownOperaGate,TownWestGate,HighCastleMap.Details.townGate.Position,FolkMuseumMap.Details.townGate.Position,StryiskyiParkMap.Details.townGate.Position,LychakivArchiveMap.Details.townGate.Position}:area==StryiskyiParkMap.Scene?new[]{StryiskyiParkMap.Details.outside.Position}:area=="WesternCenter"?new[]{WestTownGate}:area==HighCastleMap.Scene?new[]{HighCastleMap.Details.townGate.Position}:area==FolkMuseumMap.Area?new[]{FolkMuseumMap.Details.arrival.Position}:new[]{OperaTownGate};
        public static Vector3 Spawn(string scene,string id)
        {
            if(scene=="CircusPlaza")return CircusArrival;
            if(scene==LychakivArchiveMap.Area)return id=="ch2.entry"?LychakivArchiveMap.Details.arrival.Position:LychakivArchiveMap.Details.outside.Position;
            if(scene==LychakivArchiveMap.Scene)return new Vector3(0,.075f,-7.5f);
            if(scene==StryiskyiParkMap.Scene)return StryiskyiParkMap.Details.arrival.Position;
            if(scene==FolkMuseumMap.Area)return id=="ch2.entry"?FolkMuseumMap.Details.arrival.Position:FolkMuseumMap.Details.outside.Position;
            if(scene==FolkMuseumMap.Scene)return new Vector3(0,.075f,-43);
            if(scene=="OldTown")return id=="ch2.lychakiv.return"?LychakivArchiveMap.Details.townReturn.Position:id=="ch2.park.return"?StryiskyiParkMap.Details.townReturn.Position:id=="ch2.museum.return"?FolkMuseumMap.Details.townReturn.Position:id=="ch2.opera.return"?TownOperaGate:id=="ch2.west.return"?TownWestGate:id=="ch2.highcastle.return"?HighCastleMap.Details.townReturn.Position:Locations.First(p=>p.enabled&&p.area==scene&&p.spawnId==id).Position;
            if(scene==HighCastleMap.Scene)return HighCastleMap.Details.entry.Position;
            if(scene=="WesternCenter")return id=="ch2.entry"?WestTownGate:Locations.First(p=>p.enabled&&p.area==scene&&p.spawnId==id).Position;
            return scene=="OperaPlaza"?OperaTownGate:new Vector3(0,.05f,scene=="ScientistsHall"||scene=="PotockiGallery"||scene=="BookForumFestival"?-7.1f:scene=="ArsenalExhibit"?-6.3f:-5.2f);
        }
        public static bool ValidSpawn(string scene,string id)=>scene=="CircusPlaza"?id=="ch2.entry":scene==LychakivArchiveMap.Area?(id=="ch2.entry"||id=="ch2.lv_lychakiv"):scene=="OldTown"?(id=="ch2.lychakiv.return"||id=="ch2.park.return"||id=="ch2.opera.return"||id=="ch2.west.return"||id=="ch2.highcastle.return"||id=="ch2.museum.return"||Locations.Any(p=>p.enabled&&p.area==scene&&p.scene!="OperaPlaza"&&p.spawnId==id)):scene=="WesternCenter"?(id=="ch2.entry"||Locations.Any(p=>p.enabled&&p.area==scene&&p.spawnId==id)):scene==FolkMuseumMap.Area?(id=="ch2.entry"||id=="ch2.lv_shevchenkivskyi"):IsScene(scene)&&id=="ch2.entry";
        public static bool InBounds(string scene,float x,float z)
        {
            if(scene=="CircusPlaza")return CircusAreaDefinition.Current.Contains(x,z);
            if(scene==LychakivArchiveMap.Scene)return Mathf.Abs(x)<11.5f&&Mathf.Abs(z)<9.5f;
            if(scene==FolkMuseumMap.Scene)return Mathf.Abs(x)<43&&z>-52&&z<57;
            if(scene=="OldTown"||scene=="OperaPlaza"||scene=="WesternCenter"||scene==HighCastleMap.Scene||scene==FolkMuseumMap.Area||scene==StryiskyiParkMap.Scene||scene==LychakivArchiveMap.Area){var b=Geography(scene).bounds;return x>=b[0]&&x<=b[1]&&z>=b[2]&&z<=b[3];}
            float w=scene=="PotockiGallery"||scene=="BookForumFestival"?11.5f:scene=="ScientistsHall"?10.5f:scene=="ArsenalExhibit"?10.5f:scene=="ItalianCourtyard"?11.5f:scene=="NaBambetli"?7.5f:9.5f;
            float d=scene=="PotockiGallery"||scene=="BookForumFestival"?8.5f:scene=="ScientistsHall"?8.5f:scene=="ArsenalExhibit"?7.5f:scene=="ItalianCourtyard"?9.5f:6.5f;return Mathf.Abs(x)<w&&Mathf.Abs(z)<d;
        }
        public static float HeightLimit(string scene)=>scene==HighCastleMap.Scene?HighCastleMap.HeightLimit:scene=="ScientistsHall"?6:3;
        public static void Normalize(SaveData s)
        {
            if(s.chapterTwoMapVersion<2){
                if(s.scene=="OperaPlaza"&&Vector2.Distance(new Vector2(s.x,s.z),new Vector2(-245,202))<12){s.x=OperaTownGate.x;s.z=OperaTownGate.z;s.spawnId="ch2.entry";}
                if(s.scene=="OldTown"&&s.spawnId=="ch2.opera.return"&&Vector2.Distance(new Vector2(s.x,s.z),new Vector2(-238,200))<12){s.x=TownOperaGate.x;s.z=TownOperaGate.z;}
            }
            if(s.chapterTwoMapVersion<3&&s.scene=="OldTown"&&s.x>252&&s.x<263&&s.z>-47&&s.z<-38){
                var remnant=Geography().buildings.FirstOrDefault(b=>b.id=="987794107");bool inside=false;
                if(remnant!=null){var p=remnant.points;for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;if((p[i+1]>s.z)!=(p[j+1]>s.z)&&s.x<(p[j]-p[i])*(s.z-p[i+1])/(p[j+1]-p[i+1])+p[i])inside=!inside;}}
                if(inside){var entry=Place("LV_ARSENAL");s.x=entry.x;s.z=entry.z;s.y=.05f;s.positionHasHeight=true;s.spawnId=entry.spawnId;}
            }
            LychakivArchiveMap.RecoverApproach(s);FolkMuseumMap.RecoverApproach(s);StryiskyiParkMap.RecoverWater(s);
            s.chapterTwoMapVersion=3;
            if(s.discoveries.Contains("chocolate.venue"))s.Discover("LV_CHOCOLATE");
            if(s.mapArea!="OldTown"&&s.mapArea!="OperaPlaza"&&s.mapArea!="WesternCenter"&&s.mapArea!="CircusPlaza"&&s.mapArea!="AllLviv"&&s.mapArea!=HighCastleMap.Scene&&s.mapArea!=FolkMuseumMap.Area&&s.mapArea!=StryiskyiParkMap.Scene&&s.mapArea!=LychakivArchiveMap.Area)s.mapArea="OldTown";
            if(!KnownDestination(s.mapDestination))s.mapDestination="";
        }
    }
}
