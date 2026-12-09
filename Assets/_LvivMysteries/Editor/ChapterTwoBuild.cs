using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
    public static class ChapterTwoBuild
    {
        public static void Prepare()
        {
            foreach(SceneKind kind in Enum.GetValues(typeof(SceneKind))){if(!ChapterTwoMap.IsScene(kind.ToString()))continue;string path="Assets/_LvivMysteries/Scenes/"+kind+".unity";if(File.Exists(path))continue;var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("GameRoot").AddComponent<GameRoot>().sceneKind=kind;EditorSceneManager.SaveScene(scene,path);}
            LvivBuild.SetProductionCatalog();AssetDatabase.SaveAssets();
            var qa=Environment.GetEnvironmentVariable("LVIV_MAP_QA")??"Builds/QA/art-refinement-13";Directory.CreateDirectory(qa);File.WriteAllLines(qa+"/scene-manifest.txt",LvivBuild.ProductionPaths());
            ChapterChecks.Run();ChocolateChecks.Run();MapChecks();
        }
        public static void MapChecks()
        {
            var places=ChapterTwoMap.Locations;if(places.Length!=19||places.Select(p=>p.id).Distinct().Count()!=19)throw new Exception("Location contract mismatch");
            if(places.Count(p=>p.enabled)!=19)throw new Exception("Map scope mismatch");
            foreach(var p in places.Where(p=>p.enabled)){
                if(string.IsNullOrEmpty(p.osmId)||!float.IsFinite(p.x)||!float.IsFinite(p.z))throw new Exception("Invalid POI "+p.id);
                if(p.scene!="OldTown"&&!File.Exists("Assets/_LvivMysteries/Scenes/"+p.scene+".unity"))throw new Exception("Missing scene "+p.scene);
                if(!SpawnPoints.InBounds(p.area,p.x,p.z))throw new Exception("Unreachable district bound "+p.id);
            }
            foreach(var scene in new[]{"VirmenkaCafe","ItalianCourtyard","DzygaGallery","NaBambetli","OperaPlaza","ArsenalExhibit","WesternCenter","ScientistsHall","PotockiGallery"}){
                var d=GameState.Decode("{\"saveVersion\":3,\"scene\":\""+scene+"\",\"spawnId\":\"bad\",\"x\":99999,\"z\":99999}");if(d==null||d.spawnId!="ch2.entry"||!SpawnPoints.InBounds(scene,d.x,d.z))throw new Exception("Expansion save recovery "+scene);
            }
            var legacy=GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"chapterFlags\":[\"BOOK_COMPLETE\"],\"chocolateFlags\":[\"RECIPE_COMPLETED\"]}");
            if(!legacy.chapterFlags.Contains("BOOK_COMPLETE")||!legacy.chocolateFlags.Contains("RECIPE_COMPLETED"))throw new Exception("Legacy flags lost");
            var wrongArea=GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"spawnId\":\"ch2.lv_opera\",\"x\":-365,\"z\":254}");
            if(!SpawnPoints.InBounds("OldTown",wrongArea.x,wrongArea.z)||wrongArea.spawnId=="ch2.lv_opera")throw new Exception("Cross-area invalid spawn not recovered");
            var fresh=new SaveData();foreach(SceneKind kind in Enum.GetValues(typeof(SceneKind)))if(ChapterTwoMap.IsScene(kind.ToString())&&!new ChapterQuest(fresh).CanEnter(kind))throw new Exception("Early exploration blocked "+kind);
            if(fresh.chapterFlags.Count!=0)throw new Exception("Exploration granted a chapter reward");
            fresh.mapDestination="LV_DZYGA";fresh.mapArea="OperaPlaza";var roundTrip=GameState.Decode(JsonUtility.ToJson(fresh));
            if(roundTrip.mapDestination!="LV_DZYGA"||roundTrip.mapArea!="OperaPlaza")throw new Exception("Map navigation state lost");
            fresh.mapDestination="oldtown.return";if(GameState.Decode(JsonUtility.ToJson(fresh)).mapDestination!="oldtown.return")throw new Exception("Return route target lost");
            if(LayerMask.NameToLayer("WorldDetail")!=8)throw new Exception("Overview detail layer changed");
            var movedGate=GameState.Decode("{\"saveVersion\":3,\"chapterTwoMapVersion\":1,\"scene\":\"OperaPlaza\",\"spawnId\":\"ch2.entry\",\"x\":-245,\"z\":202,\"chapterFlags\":[\"BOOK_COMPLETE\"]}");
            if(Mathf.Abs(movedGate.x-ChapterTwoMap.OperaTownGate.x)>.01f||Mathf.Abs(movedGate.z-ChapterTwoMap.OperaTownGate.z)>.01f||!movedGate.chapterFlags.Contains("BOOK_COMPLETE"))throw new Exception("Boulevard gate migration lost position or rewards");
            if(GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\"}").fountainWater||!GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"fountainWater\":true}").fountainWater)throw new Exception("Optional fountain preference compatibility");
            Debug.Log("CHAPTER_TWO_MAP_CONTRACT_PASS 19 locations; 19 active; scene and cross-area recovery; early exploration; navigation persistence; legacy rewards preserved; no mission grants");
        }
    }
    [InitializeOnLoad] public static class ChapterTwoReview
    {
        const string Key="ChapterTwoReview",Dir="Builds/QA/v0.5/playmode";static int phase,nextFrame;static double next;static string name;static bool waiting;
        static readonly string[] Scenes={"OldTown","VirmenkaCafe","ItalianCourtyard","DzygaGallery","NaBambetli","OldTown","OldTown","OperaPlaza"};
        static readonly string[] Names={"fedorov-market","virmenka","italian-courtyard","dzyga","na-bambetli","diana-cafe","mytna","opera"};
        static ChapterTwoReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;waiting=false;next=EditorApplication.timeSinceStartup+8;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){Application.runInBackground=true;ChapterTwoBuild.Prepare();Directory.CreateDirectory(Dir);foreach(var file in Directory.GetFiles(Dir,"*.png"))File.Delete(file);foreach(var file in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+file))File.Delete(Dir+"/"+file);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            if(waiting&&phase!=7){var rr=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(rr!=null){var cc=rr.worldCamera;foreach(var hit in Physics.SphereCastAll(cc.transform.position,.65f,cc.transform.forward,phase==7?150:56)){var part=hit.collider.GetComponentInParent<OcclusionPart>();if(part!=null)part.Obstruct();}}}
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<nextFrame)return;
            if(phase==Scenes.Length){foreach(var view in Names)if(!File.Exists(Dir+"/"+view+".png")||!File.Exists(Dir+"/"+view+"-native.png"))throw new Exception("Missing completed capture "+view);File.WriteAllText(Dir+"/result.txt","PASS: eight diagnostic environment views rendered. These are art-review captures, not normal-control gameplay acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            if(waiting){
                var rt=r.worldCamera.targetTexture;var prev=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",t.EncodeToPNG());RenderTexture.active=prev;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");waiting=false;phase++;
                if(phase==Scenes.Length){next=EditorApplication.timeSinceStartup+2;nextFrame=Time.frameCount+3;return;}
            }
            if(r.sceneKind.ToString()!=Scenes[phase]){GameState.Current.scene=Scenes[phase];GameState.Current.spawnId="ch2.entry";var pos=SpawnPoints.Get(Scenes[phase],SpawnPoints.Entry(Scenes[phase]));GameState.Current.x=pos.x;GameState.Current.z=pos.z;SceneManager.LoadScene(Scenes[phase]);next=EditorApplication.timeSinceStartup+6;return;}
            r.enabled=false;var cam=r.worldCamera;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.nearClipPlane=.1f;Vector3 target=new Vector3(0,3,1);float size=10.5f;
            if(phase==0){target=ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position+Vector3.up*2;size=16;}
            if(phase==2){target=new Vector3(0,7.5f,1);size=18.5f;}
            if(phase==5){target=ChapterTwoMap.Place("LV_DIANA_CAFE").Position+new Vector3(7,2,-4);size=11;}
            if(phase==6){target=ChapterTwoMap.Place("LV_MYTNA").Position+Vector3.up*1.5f;size=13;}
            if(phase==7){target=ChapterTwoMap.Place("LV_OPERA").Position+new Vector3(0,15,-22);size=51;}
            cam.transform.position=target-cam.transform.forward*(phase==7?160:60);cam.orthographicSize=size;name=Names[phase];waiting=true;next=EditorApplication.timeSinceStartup+4;nextFrame=Time.frameCount+5;
        }
    }
}
