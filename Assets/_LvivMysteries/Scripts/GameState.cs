using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LvivMysteries
{
    public enum SceneKind { OldTown, CoffeeCafe, CoffeeMine, Pharmacy, GasLamp, DragonArchive, ChocolateShop, ChocolateWorkshop, ChocolateCafe, ChocolateTerrace, VirmenkaCafe, ItalianCourtyard, DzygaGallery, NaBambetli, OperaPlaza, ArsenalExhibit, WesternCenter, ScientistsHall, PotockiGallery, BookForumFestival, HighCastleViewpoint, MuseumApproach, FolkMuseum, StryiskyiPark, LychakivApproach, LychakivArchive, CircusPlaza }
    public static class SpawnPoints
    {
        public static Vector3 Get(string scene,string id)
        {
            if(MapQuickTravel.ExtraSpawn(scene,id,out var quickPosition))return quickPosition;
            if(ChapterTwoMap.IsScene(scene)||(scene=="OldTown"&&ChapterTwoMap.ValidSpawn(scene,id)))return ChapterTwoMap.Spawn(scene,id);
            if(ChocolateQuest.IsScene(scene))return ChocolateQuest.Spawn(scene,id);
            if(id=="town.chocolate")return new Vector3(106.8f,.05f,-73.7f);
            if(scene=="CoffeeCafe") return id=="cafe.stairs"?new Vector3(7,.05f,-2):new Vector3(-8,.05f,-3);
            if(scene=="CoffeeMine") return new Vector3(0,.05f,0);
            if(scene=="Pharmacy"||scene=="GasLamp"||scene=="DragonArchive")return new Vector3(0,.05f,-5);
            if(id=="town.pharmacy")return new Vector3(68,.05f,90);
            if(id=="town.gaslamp")return new Vector3(13,.05f,156);
            if(id=="town.archive")return new Vector3(210,.05f,-82);
            return id=="town.coffee"?new Vector3(84,.05f,-10):new Vector3(55,.05f,-28);
        }
        public static string Entry(string scene)=>ChapterTwoMap.IsScene(scene)?"ch2.entry":ChocolateQuest.IsScene(scene)?ChocolateQuest.Entry(scene):scene=="Pharmacy"?"pharmacy.entry":scene=="GasLamp"?"gaslamp.entry":scene=="DragonArchive"?"archive.entry":scene=="CoffeeCafe"?"cafe.entry":scene=="CoffeeMine"?"mine.entry":"town.start";
        public static bool ValidId(string scene,string id)=>MapQuickTravel.ExtraSpawn(scene,id,out _)||ChapterTwoMap.ValidSpawn(scene,id)||(ChocolateQuest.IsScene(scene)?ChocolateQuest.ValidSpawn(scene,id):scene=="OldTown"?Array.Exists(new[]{"town.start","town.coffee","town.pharmacy","town.gaslamp","town.archive","town.chocolate"},x=>x==id):scene=="CoffeeCafe"?id=="cafe.entry"||id=="cafe.stairs":id==Entry(scene));
        public static bool InBounds(string scene,float x,float z)=>!float.IsNaN(x)&&!float.IsNaN(z)&&!float.IsInfinity(x)&&!float.IsInfinity(z)&&
            ((ChapterTwoMap.IsScene(scene)||scene=="OldTown")?ChapterTwoMap.InBounds(scene,x,z):ChocolateQuest.IsScene(scene)?Mathf.Abs(x)<7.7f&&z>-5.7f&&z<5.7f:scene=="CoffeeCafe"?x>=-10&&x<=10&&z>=-7&&z<=7:scene=="CoffeeMine"?x>=-11&&x<=11&&z>=-5&&z<=40:scene!="OldTown"?Mathf.Abs(x)<9&&z>-6&&z<6:Mathf.Abs(x)<330&&Mathf.Abs(z)<290);
    }
    [Serializable] public class SaveData
    {
        public int saveVersion=3;
        public int chapterTwoMapVersion=3;
        public ChapterTwoSave chapterTwo=new();
        public string mapArea="OldTown",mapDestination="";
        public bool legacyCoffeeAccess,fountainWater;
        public bool fictionalBookForumEvent;
        public int chocolateDataVersion=1,chocolateHintTier;
        public bool trackChocolate;
        public List<string> chocolateFlags=new(),chocolateSequence=new();
        public List<string> chapterFlags=new(), fountainOrder=new(), photoOrder=new();
        public int lampRotation,mirrorRotation,stencilRotation,selectedYear;
        public int[] chapterHints=new int[6];
        public string scene="OldTown", spawnId="town.start";
        public float x=55,z=-28,y=.05f,facing;
        public bool positionHasHeight;
        public bool talkedLevko,talkedTaras,ledgerRead,cartsSolved,pageFound,keyFound,caseComplete;
        public bool fountainFound,coffeeOreFound,portraitFound,receiptFound,roasterSolved,talkedOrysia;
        public int hintTier,heatHintTier;
        public CoffeePuzzleDraft coffeeDraft=new();
        public List<string> discoveries=new(),evidence=new();
        public bool Discover(string id){if(discoveries.Contains(id))return false;discoveries.Add(id);return true;}
        public void Evidence(string id){if(!evidence.Contains(id))evidence.Add(id);}
        public int FountainCount=>discoveries.FindAll(x=>x.StartsWith("fountain.")).Count;
    }
    [Serializable] public sealed class CoffeePuzzleDraft
    {
        public const float InitialPressure=35;
        public float pressure=InitialPressure;
        public int selectedCart=-1;
        public int[] cartAssignments={-1,-1,-1};

        public void ResetCarts()
        {
            selectedCart=-1;
            Array.Fill(cartAssignments,-1);
        }

        internal void Normalize()
        {
            pressure=float.IsFinite(pressure)?Mathf.Clamp(pressure,0,100):InitialPressure;
            if(cartAssignments==null||cartAssignments.Length!=3)cartAssignments=new[]{-1,-1,-1};
            if(selectedCart<0||selectedCart>=cartAssignments.Length)selectedCart=-1;
            for(int index=0;index<cartAssignments.Length;index++)
            {
                int cart=cartAssignments[index];
                if(cart<0||cart>=cartAssignments.Length||Array.IndexOf(cartAssignments,cart,0,index)>=0)cartAssignments[index]=-1;
            }
        }
    }
    public static class GameState
    {
        public static SaveData Current;
        #if UNITY_EDITOR
        public static string TestDirectory;
#endif
        static string Storage {
            get {
#if UNITY_EDITOR
                if(TestDirectory!=null)return TestDirectory;
#endif
                return Application.persistentDataPath;
            }
        }
        public static string PathName=>Path.Combine(Storage,"lviv_save_v3.json");
        static string Previous=>Path.Combine(Storage,"lviv_save_v2.json");
        static string Legacy=>Path.Combine(Storage,"lviv_save_v1.json");
        public static bool HasSave=>File.Exists(PathName)||File.Exists(PathName+".bak")||File.Exists(Previous)||File.Exists(Previous+".bak")||File.Exists(Legacy)||File.Exists(Legacy+".bak");
        public static void NewGame(){Current=new SaveData();Save();}
        public static SaveData Decode(string json)
        {
            if(string.IsNullOrWhiteSpace(json)||!json.Contains("\"saveVersion\"")||!json.Contains("\"scene\""))return null;
            var d=JsonUtility.FromJson<SaveData>(json);
            if(d==null||(d.saveVersion!=1&&d.saveVersion!=2&&d.saveVersion!=3)||!Enum.TryParse<SceneKind>(d.scene,out var kind)||!Enum.IsDefined(typeof(SceneKind),kind))return null;
            d.discoveries??=new List<string>();d.evidence??=new List<string>();
            if(d.saveVersion==1)
            {
                d.receiptFound=d.roasterSolved=d.scene=="CoffeeMine"||d.pageFound||d.caseComplete;
                if(d.fountainFound)d.Discover("fountain.neptune");
                d.spawnId=SpawnPoints.Entry(d.scene);d.saveVersion=2;
            }
            d.chapterFlags??=new List<string>();d.fountainOrder??=new List<string>();d.photoOrder??=new List<string>();
            if(d.chapterHints==null||d.chapterHints.Length!=6)d.chapterHints=new int[6];
            if(d.saveVersion<3){if(d.scene=="CoffeeMine"||d.pageFound||d.caseComplete)d.receiptFound=d.roasterSolved=true;d.legacyCoffeeAccess=d.talkedLevko||d.talkedTaras||d.scene=="CoffeeCafe"||d.scene=="CoffeeMine"||d.receiptFound||d.roasterSolved||d.ledgerRead||d.cartsSolved||d.pageFound||d.keyFound||d.caseComplete;d.saveVersion=3;}
            d.coffeeDraft??=new CoffeePuzzleDraft();
            d.coffeeDraft.Normalize();
            ChapterQuest.ReconcileCoffee(d);
            ChocolateQuest.Normalize(d);
            ChapterTwoMap.Normalize(d);
            BookForumEvent.Normalize(d);
            ChapterTwoQuestService.Normalize(d);
            d.lampRotation=Mathf.Clamp(d.lampRotation,0,3);d.mirrorRotation=Mathf.Clamp(d.mirrorRotation,0,3);d.stencilRotation=Mathf.Clamp(d.stencilRotation,0,3);
            if(d.chapterFlags.Contains("P4_PROJECTION_SOLVED")){d.lampRotation=1;d.mirrorRotation=2;d.stencilRotation=3;}
            d.fountainOrder.RemoveAll(n=>!Array.Exists(ChapterQuest.FountainOrder,x=>x==n));d.photoOrder.RemoveAll(n=>!Array.Exists(ChapterQuest.PhotoOrder,x=>x==n));
            if(d.fountainOrder.Count>4)d.fountainOrder.Clear();if(d.photoOrder.Count>4)d.photoOrder.Clear();
            if(d.receiptFound)d.Evidence("cafe.receipt");if(d.roasterSolved)d.Evidence("cafe.imprint");
            if(d.ledgerRead)d.Evidence("mine.ledger");if(d.pageFound)d.Evidence("marta.page");if(d.keyFound)d.Evidence("marta.key");
            if(!SpawnPoints.ValidId(d.scene,d.spawnId))d.spawnId=SpawnPoints.Entry(d.scene);
            if(!SpawnPoints.InBounds(d.scene,d.x,d.z)||(d.positionHasHeight&&(!float.IsFinite(d.y)||d.y<-.5f||d.y>ChapterTwoMap.HeightLimit(d.scene)||(d.scene==HighCastleMap.Scene&&Mathf.Abs(d.y-HighCastleMap.Ground(d.x,d.z))>1)))){var p=SpawnPoints.Get(d.scene,d.spawnId);d.x=p.x;d.y=p.y;d.z=p.z;d.positionHasHeight=true;}
            return d;
        }
        public static bool Load()
        {
            foreach(var path in new[]{PathName,PathName+".bak",Previous,Previous+".bak",Legacy,Legacy+".bak"})
                try{if(File.Exists(path)){var d=Decode(File.ReadAllText(path));if(d!=null){Current=d;return true;}}}
                catch(Exception e){Debug.LogWarning("Save recovery: "+e.Message);}
            return false;
        }
        public static void Save()
        {
            if(Current==null)return;
            try
            {
                ChapterQuest.ReconcileCoffee(Current);Current.saveVersion=3;
                Directory.CreateDirectory(Storage);
                string tmp=PathName+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(Current,true));
                // Never replace a valid backup with a damaged primary.
                if(File.Exists(PathName))
                {
                    bool valid=false;try{valid=Decode(File.ReadAllText(PathName))!=null;}catch{}
                    if(valid)File.Copy(PathName,PathName+".bak",true);
                    File.Replace(tmp,PathName,null);
                    return;
                }
                File.Move(tmp,PathName);
            }
            catch(Exception e){Debug.LogError("Save failed: "+e);}
        }
    }
    public static class HeatReveal
    {
        public static bool Valid(float pressure)=>pressure>=60&&pressure<=70;
        public static bool Solve(SaveData s,float pressure)
        {
            if(!s.receiptFound||s.roasterSolved||!Valid(pressure))return false;
            s.roasterSolved=true;s.Evidence("cafe.imprint");return true;
        }
    }
    [Serializable] public class GeoWorld
    {
        public string source,sourceDate,projection;public int schemaVersion;
        public float originLatitude,originLongitude;public float[] bounds;public GeoBuilding[] buildings;public GeoRoad[] roads,passages;public GeoArea[] areas;public GeoPoi[] pois;public GeoGroundCover[] groundCovers;public SvobodyTree[] treeAnchors;
    }
    [Serializable] public class GeoGroundCover:GeoArea {public string kind;public GeoRing[] holes;}
    [Serializable] public class GeoArea{public string id;public float[] points,roofVertices;public int[] roofTriangles;}
    [Serializable] public class GeoRing{public float[] points;}
    [Serializable] public class GeoBuilding{public string id;public float[] points,roofVertices;public int[] roofTriangles;public GeoRing[] holes;public float height;public bool hero;public int styleIndex=-1;}
    [Serializable] public class GeoRoad{public string id,highway,name,oneway,widthSource;public int lanes;public float[] points;public float width;}
    [Serializable] public class GeoPoi{public string id,osmId;public double latitude,longitude;public float x,z;}
}
