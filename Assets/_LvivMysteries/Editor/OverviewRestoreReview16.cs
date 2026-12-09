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
    [InitializeOnLoad] public static class OverviewRestoreReview16
    {
        const string Key="OverviewRestoreReview16",Dir="Builds/QA/overview-restore-16/playmode";
        static GameRoot game;static Queue<Action> steps;static double next;static bool begun;static string chapter;static Vector3 position,player;static Quaternion rotation;static float size,near;static int mask;static readonly List<string> checks=new();
        static OverviewRestoreReview16(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;next=EditorApplication.timeSinceStartup+6;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/final-acceptance-15/rynok-profile/final-save.json"));GameState.Save();GameState.Current=null;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect."))return;if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Add(Action action)=>steps.Enqueue(action);static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static void Click(string name){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()&&b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Remember(){var c=game.worldCamera;position=c.transform.position;rotation=c.transform.rotation;size=c.orthographicSize;near=c.nearClipPlane;mask=c.cullingMask;player=game.player.transform.position;}
        static void AssertRestored(string label){var c=game.worldCamera;if(game.overview||game.ui.ModalOpen||Vector3.Distance(position,c.transform.position)>.001f||Quaternion.Angle(rotation,c.transform.rotation)>.001f||Mathf.Abs(size-c.orthographicSize)>.001f||Mathf.Abs(near-c.nearClipPlane)>.001f||mask!=c.cullingMask||Vector3.Distance(player,game.player.transform.position)>.001f)throw new Exception("Synchronous overview restore failed "+label);if(JsonUtility.ToJson(GameState.Current.chapterTwo)!=chapter)throw new Exception("Overview changed earned state");checks.Add("PASS immediate camera/player/mask/near-plane/modal restore "+label);}
        static void Cycle(string label){Add(()=>{Remember();game.StartOverview();Wait(3);});Add(()=>ScreenCapture.CaptureScreenshot(Dir+"/"+label+"-overview.png"));Add(()=>{Click("ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ");AssertRestored(label);});Add(()=>ScreenCapture.CaptureScreenshot(Dir+"/"+label+"-returned.png"));}
        static void Scenario(){steps=new();Add(()=>{GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");if(!GameState.Load())throw new Exception("Earned fixture missing");chapter=JsonUtility.ToJson(GameState.Current.chapterTwo);game.Continue();Wait(7);});Cycle("oldtown-first");Cycle("oldtown-repeat");Add(()=>{game.JumpToMapLocation("LV_OPERA");Wait(7);});Cycle("opera-first");Cycle("opera-repeat");Add(()=>{File.WriteAllLines(Dir+"/checks.txt",checks);File.WriteAllText(Dir+"/result.txt","PASS: actual return button synchronously restores camera pose/size/mask/near-plane, player and input for OldTown and Opera before another frame; first/repeat cycles retain all earned chapter state. Exact cold Android exit timing is a separate required gate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});}
        static void Tick(){try{if(EditorApplication.timeSinceStartup<next)return;game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;if(!begun){begun=true;Scenario();}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+1;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}
