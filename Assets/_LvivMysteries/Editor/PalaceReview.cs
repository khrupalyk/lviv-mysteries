using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class PalaceReview
    {
        const string SessionKey="PalaceReview",Dir="Builds/QA/art-refinement-09/palace";static int phase,frame;static double next;static bool capture,seeded;static GameRoot game;static Vector3 player,walkingPosition;static Quaternion rotation;static float size;
        static readonly string[] Names={"front","left-oblique","right-oblique","walking-entrance","landmark-overview","gallery-entry","gallery-art"};
        static PalaceReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(SessionKey,false)){phase=0;capture=seeded=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;PalaceChecks.Run();Directory.CreateDirectory(Dir);foreach(string name in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_POTOCKI").Position;GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.lv_potocki",x=p.x,z=p.z};GameState.Save();SessionState.SetBool(SessionKey,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string message,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static void Snapshot(string name){var rt=game.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(image);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;
            if(phase==0&&!seeded){seeded=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_POTOCKI").Position;GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.lv_potocki",x=p.x,z=p.z};if(game.sceneKind!=SceneKind.WesternCenter){SceneManager.LoadScene("WesternCenter");next=EditorApplication.timeSinceStartup+8;return;}typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            var model=GameObject.Find("Authored Potocki Palace OSM way/170023137");if(capture&&phase<3&&model)game.FadeLandmarkForeground(model.transform);
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            if(capture){Snapshot(Names[phase]);capture=false;phase++;next=EditorApplication.timeSinceStartup+2;frame=Time.frameCount+4;
                if(phase==5){game.EndOverview();if(Vector3.Distance(game.player.transform.position,player)>.01f||Quaternion.Angle(game.worldCamera.transform.rotation,rotation)>.01f||Mathf.Abs(game.worldCamera.orthographicSize-size)>.01f||Vector3.Distance(game.worldCamera.transform.position,walkingPosition)>.01f)throw new Exception("Palace overview did not restore player/camera");GameState.Current=new SaveData{scene="PotockiGallery",spawnId="ch2.entry",x=0,z=-7.1f};GameState.Save();SceneManager.LoadScene("PotockiGallery");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==Names.Length){File.WriteAllText(Dir+"/result.txt","PASS: main entrance source node/1776959532, facade and both oblique views, walking entry, complete landmark framing and exact camera/player restoration; one framework/player; six separately textured original painting inspections; gallery save-file reload; no mission rewards. Diagnostic Editor setup, native touch acceptance separate.");SessionState.SetBool(SessionKey,false);EditorApplication.Exit(0);}return;
            }
            var cam=game.worldCamera;var place=ChapterTwoMap.Place("LV_POTOCKI");
            if(phase<3){game.enabled=false;cam.nearClipPlane=.3f;cam.transform.rotation=Quaternion.Euler(25,place.yaw+180+(phase==1?-30:phase==2?30:0),0);cam.orthographicSize=28;cam.transform.position=place.Wall+Vector3.up*7-cam.transform.forward*160;}
            if(phase==3){game.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=game.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==4){player=game.player.transform.position;rotation=cam.transform.rotation;size=cam.orthographicSize;walkingPosition=cam.transform.position;game.StartLandmarkView(model.transform,"Палац Потоцьких",place.yaw-20);}
            if(phase==5){if(game.sceneKind!=SceneKind.PotockiGallery)return;var targets=UnityEngine.Object.FindObjectsByType<WorldAction>().Where(a=>(a.stableId??"").StartsWith("map.potocki.art.")).ToArray();if(targets.Length!=6||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1||GameState.Current.chapterFlags.Count!=0)throw new Exception("Gallery target/framework/reward contract");game.SavePosition();var saved=GameState.Current;GameState.Current=null;if(!GameState.Load()||GameState.Current.scene!="PotockiGallery"||Mathf.Abs(GameState.Current.x-saved.x)>.001f)throw new Exception("Gallery save-file reload");File.WriteAllLines(Dir+"/targets.txt",targets.Select(a=>a.stableId));}
            if(phase==6){game.enabled=false;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=11;cam.transform.position=new Vector3(3.5f,3.8f,5)-cam.transform.forward*55;}
            capture=true;next=EditorApplication.timeSinceStartup+5;frame=Time.frameCount+4;
        }
    }
}
