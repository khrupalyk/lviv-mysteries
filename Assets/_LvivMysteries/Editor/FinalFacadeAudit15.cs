using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LvivMysteries.Editor
{
    // Editor-only cameras inspect final player geometry; no production controls or rewards are added.
    [InitializeOnLoad] public static class FinalFacadeAudit15
    {
        const string Key="FinalFacadeAudit15",Dir="Builds/QA/final-acceptance-15/opera-facade";
        static Queue<Action> steps;static GameRoot game;static double next;static bool begun;static string chapter;
        static Quaternion walkingRotation;static Vector3 walkingPosition,playerPosition;static float walkingSize;static int walkingMask;
        static FinalFacadeAudit15(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;next=EditorApplication.timeSinceStartup+6;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            Application.runInBackground=true;Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/final-acceptance-15/chocolate-returns-exact14/final-save.json"));var s=GameState.Current;MapQuickTravel.TryResolve("LV_OPERA",out var target);s.scene=target.scene;s.spawnId=target.spawn;s.x=target.position.x;s.y=target.position.y;s.z=target.position.z;s.positionHasHeight=true;GameState.Save();GameState.Current=null;SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OperaPlaza.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect."))return;if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Add(Action action)=>steps.Enqueue(action);
        static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static Vector3[] Corners(Bounds bounds){var points=new List<Vector3>();for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));return points.ToArray();}
        static void SetCamera(float yawOffset,bool close)
        {
            game.enabled=false;var portico=GameObject.Find("Opera portico and pediment").transform;var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(close?18:25,portico.eulerAngles.y+180+yawOffset,0);c.nearClipPlane=.1f;
            var landmark=UnityEngine.Object.FindAnyObjectByType<ChapterTwoLandmark>();var points=landmark.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).SelectMany(r=>Corners(r.bounds)).ToArray();
            float left=points.Min(p=>Vector3.Dot(p,c.transform.right)),right=points.Max(p=>Vector3.Dot(p,c.transform.right)),bottom=points.Min(p=>Vector3.Dot(p,c.transform.up)),top=points.Max(p=>Vector3.Dot(p,c.transform.up));
            var target=c.transform.right*((left+right)/2)+c.transform.up*((bottom+top)/2)+c.transform.forward*Vector3.Dot(portico.position,c.transform.forward);c.orthographicSize=Mathf.Max((top-bottom)/1.84f,(right-left)/1.84f/c.aspect);
            if(close){target=portico.position+Vector3.up*17.5f;c.orthographicSize=20.5f;}
            c.transform.position=target-c.transform.forward*160;c.nearClipPlane=Mathf.Max(.1f,points.Min(p=>Vector3.Dot(p-c.transform.position,c.transform.forward))-3);Wait(2);
        }
        static void Capture(string label)
        {
            if(JsonUtility.ToJson(GameState.Current.chapterTwo)!=chapter)throw new Exception("Art audit changed earned chapter state");var rt=game.worldCamera.targetTexture;if(rt.height!=360)throw new Exception("World render height changed");var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+label+"-world360.png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+label+"-ui.png");
        }
        static void Scenario()
        {
            steps=new();Add(()=>{GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");if(!GameState.Load())throw new Exception("Earned fixture missing");chapter=JsonUtility.ToJson(GameState.Current.chapterTwo);game.Continue();Wait(7);});
            Add(()=>SetCamera(0,false));Add(()=>Capture("front"));Add(()=>SetCamera(-35,false));Add(()=>Capture("left-oblique"));Add(()=>SetCamera(35,false));Add(()=>Capture("right-oblique"));Add(()=>SetCamera(0,true));Add(()=>Capture("facade-close"));
            Add(()=>{game.enabled=true;var c=game.worldCamera;c.nearClipPlane=.3f;c.transform.rotation=Quaternion.Euler(38,45,0);c.orthographicSize=14;game.player.transform.position=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId=="map.opera.overview").transform.position;c.transform.position=game.player.transform.position+Vector3.right*4-c.transform.forward*45;Wait(2);});Add(()=>Capture("walking"));
            Add(()=>{var c=game.worldCamera;walkingPosition=c.transform.position;walkingRotation=c.transform.rotation;walkingSize=c.orthographicSize;walkingMask=c.cullingMask;playerPosition=game.player.transform.position;game.StartOverview();Wait(3);});Add(()=>Capture("actual-overview"));
            Add(()=>{game.EndOverview();var c=game.worldCamera;if(Vector3.Distance(c.transform.position,walkingPosition)>.01f||Quaternion.Angle(c.transform.rotation,walkingRotation)>.01f||Mathf.Abs(c.orthographicSize-walkingSize)>.01f||c.cullingMask!=walkingMask||Vector3.Distance(game.player.transform.position,playerPosition)>.01f)throw new Exception("Overview failed camera/player restoration");File.WriteAllText(Dir+"/result.txt","PASS: current Opera geometry rendered from front, both oblique angles, close facade, walking and actual overview; camera/player state restored and earned chapter state unchanged. Front/oblique/close cameras are Editor diagnostics; final player/runtime inputs remain byte-identical to exact executed APK14. Visual acceptance requires inspecting these images.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick(){try{if(EditorApplication.timeSinceStartup<next)return;game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;if(!begun){begun=true;Scenario();}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+1;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}
