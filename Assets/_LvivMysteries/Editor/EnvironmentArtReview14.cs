using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LvivMysteries.Editor
{
    // Isolated art diagnostics. Travel uses the production portal API; close-ups use a diagnostic camera.
    [InitializeOnLoad] public static class EnvironmentArtReview14
    {
        const string Key="EnvironmentArtReview14",Dir="Builds/QA/environment-finish-14/representative-playmode-r2";
        static GameRoot game;static Queue<Action> steps;static double next;static bool begun;static string chapter;
        static readonly List<string> results=new();
        static EnvironmentArtReview14(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;next=EditorApplication.timeSinceStartup+6;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            Application.runInBackground=true;Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-final-audit-13/final-map-tour/final-save.json"));GameState.Save();GameState.Current=null;SessionState.SetBool(Key,true);foreach(string f in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect."))return;if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Require(bool pass,string label){if(!pass)throw new Exception(label);results.Add("PASS "+label);}
        static void Add(Action action)=>steps.Enqueue(action);
        static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static void Jump(string id){game.enabled=true;game.JumpToMapLocation(id);Wait(7);}
        static void Capture(string label)
        {
            Require(game.worldCamera.targetTexture.height==360,"point-rendered world remains 360 pixels: "+label);Require(JsonUtility.ToJson(GameState.Current.chapterTwo)==chapter,"art review does not alter completed cases or rewards: "+label);
            var rt=game.worldCamera.targetTexture;var prior=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+label+"-world360.png",t.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+label+"-ui.png");
        }
        static void Camera(Vector3 target,float size,float yaw,float pitch=30)
        {
            game.enabled=false;var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(pitch,yaw,0);c.transform.position=target-c.transform.forward*70;c.nearClipPlane=.1f;c.orthographicSize=size;Wait(2);
        }
        static void Scenario()
        {
            steps=new();Add(()=>{GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"earned completed save loads");chapter=JsonUtility.ToJson(GameState.Current.chapterTwo);game.Continue();Wait(7);});
            Add(()=>Jump("LV_FEDOROV_MARKET"));Add(()=>Capture("01-fedorov-walking"));
            Add(()=>Camera(ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position+Vector3.up*2.9f,4.1f,0,18));Add(()=>Capture("02-fedorov-front-diagnostic"));
            Add(()=>Camera(ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position+Vector3.up*2.9f,5,35,25));Add(()=>Capture("03-fedorov-oblique-diagnostic"));
            Add(()=>Jump("LV_VIRMENKA"));Add(()=>Capture("04-virmenka-walking"));
            Add(()=>Camera(new Vector3(-4.8f,2.3f,4.4f),5.3f,35,32));Add(()=>Capture("05-virmenka-counter-diagnostic"));
            Add(()=>Jump("LV_ITALIAN_COURTYARD"));Add(()=>Capture("06-courtyard-walking"));
            Add(()=>Camera(new Vector3(-1,6.6f,6),11,10,26));Add(()=>Capture("07-courtyard-arcades-diagnostic"));
            Add(()=>Jump("LV_DZYGA"));Add(()=>Capture("08-dzyga-walking"));
            Add(()=>Camera(new Vector3(-3,2.6f,5),7.5f,20,25));Add(()=>Capture("09-dzyga-exhibition-diagnostic"));
            Add(()=>Jump("LV_OPERA"));Add(()=>Capture("10-opera-walking"));
            Add(()=>{game.StartOverview();Wait(3);});Add(()=>Capture("11-opera-gameplay-overview"));
            Add(()=>{
                Require(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<GameUI>().Length==1,"single production framework");var texture=Resources.Load<Texture2D>("ChapterTwoArt/environment14-atlas-v1");Require(texture&&texture.isReadable&&texture.filterMode==FilterMode.Point&&texture.mipmapCount==1,"original atlas imported readable, point-filtered, without mipmaps");
                File.WriteAllLines(Dir+"/checks.txt",results);File.WriteAllText(Dir+"/result.txt","PASS: actual Unity walking views and explicitly labeled diagnostic close-ups captured. Existing completed 25-case state retained. Visual acceptance requires reviewing the captures; this is not an Android performance test.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
        static void Tick()
        {
            try{if(EditorApplication.timeSinceStartup<next)return;game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;if(!begun){begun=true;Scenario();}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+1;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
