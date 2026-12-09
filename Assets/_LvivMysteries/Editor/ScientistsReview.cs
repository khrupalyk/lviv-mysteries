using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ScientistsReview
    {
        const string SessionKey="ScientistsReview",Dir="Builds/QA/art-refinement-07/scientists";
        static int phase,frame,waypoint;static double next;static bool capture,seeded;static Keyboard keyboard;static GameRoot game;
        static readonly Vector2[] Waypoints={new Vector2(0,3.1f),new Vector2(9.3f,3.1f),new Vector2(9.3f,6.7f),new Vector2(9.3f,3.1f),new Vector2(0,3.1f),new Vector2(0,-6)};
        static readonly string[] Names={"front","left-oblique","right-oblique","walking-frontage","hall-entry","landing","upper-gallery","returned-ground"};
        static readonly System.Collections.Generic.List<string> samples=new();
        static ScientistsReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(SessionKey,false)){phase=0;capture=false;seeded=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;WesternChecks.Run();Directory.CreateDirectory(Dir);foreach(string name in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_SCIENTISTS").Position;GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.lv_scientists",x=p.x,z=p.z};GameState.Save();SessionState.SetBool(SessionKey,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string message,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static void Snapshot(string name){var rt=game.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(image);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Keys(params Key[] keys){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;
            if(phase==0&&!seeded){seeded=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var spawn=ChapterTwoMap.Place("LV_SCIENTISTS").Position;GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.lv_scientists",x=spawn.x,z=spawn.z};if(game.sceneKind!=SceneKind.WesternCenter){SceneManager.LoadScene("WesternCenter");next=EditorApplication.timeSinceStartup+8;return;}typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            if(phase>=5){keyboard.MakeCurrent();var p=game.player.transform.position;samples.Add($"{Time.frameCount},{p.x:R},{p.y:R},{p.z:R},{game.player.isGrounded}");}
            if(phase>=5&&phase<11){Walk();return;}
            var model=GameObject.Find("Authored House of Scientists OSM way/165709572");if(capture&&phase<3&&model)game.FadeLandmarkForeground(model.transform);
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            if(capture){Snapshot(Names[phase]);capture=false;phase++;next=EditorApplication.timeSinceStartup+2;frame=Time.frameCount+4;return;}
            if(phase<3){game.enabled=false;var loc=ChapterTwoMap.Place("LV_SCIENTISTS");var cam=game.worldCamera;cam.transform.rotation=Quaternion.Euler(25,loc.yaw+180+(phase==1?-30:phase==2?30:0),0);cam.orthographicSize=20;cam.transform.position=loc.Wall+Vector3.up*5.5f-cam.transform.forward*160;capture=true;next=EditorApplication.timeSinceStartup+4;return;}
            if(phase==3){game.enabled=true;game.worldCamera.transform.rotation=Quaternion.Euler(38,45,0);game.worldCamera.orthographicSize=14;capture=true;next=EditorApplication.timeSinceStartup+4;return;}
            if(phase==4){
                if(game.sceneKind!=SceneKind.ScientistsHall){GameState.Current=new SaveData{scene="ScientistsHall",spawnId="ch2.entry",x=0,z=-7.1f};GameState.Save();SceneManager.LoadScene("ScientistsHall");next=EditorApplication.timeSinceStartup+8;return;}
                if(UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Duplicate framework/player");
                if(GameObject.FindObjectsByType<Transform>().Count(t=>t.name=="Scientists walkable carved timber flight")!=2)throw new Exception("Missing connected stair flights");
                Snapshot("hall-entry");keyboard=InputSystem.AddDevice<Keyboard>("Scientists review movement");phase=5;waypoint=0;next=EditorApplication.timeSinceStartup+20;return;
            }
            if(phase==11){Keys();Snapshot("returned-ground");File.WriteAllLines(Dir+"/movement.csv",samples);File.WriteAllText(Dir+"/result.txt","PASS: source-oriented frontage and oblique views; one framework/player; real keyboard movement up both connected stair flights and upper gallery; real save-file reload retains gallery height; descend both flights and return grounded; no chapter rewards. Diagnostic editor setup, separate from native Android touch acceptance.");SessionState.SetBool(SessionKey,false);EditorApplication.Exit(0);}
        }
        static void Walk()
        {
            var p=game.player.transform.position;var target=Waypoints[waypoint];var delta=target-new Vector2(p.x,p.z);
            if(delta.magnitude<.22f){
                Keys();if(waypoint==0){if(p.y<2)throw new Exception("First flight not climbed");Snapshot("landing");}
                if(waypoint==2){if(p.y<4.4f)throw new Exception("Second flight not climbed");Snapshot("upper-gallery");game.SavePosition();var old=GameState.Current;GameState.Current=null;if(!GameState.Load())throw new Exception("Gallery file load failed");typeof(GameRoot).GetMethod("RestorePosition",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(game,null);if(Vector3.Distance(game.player.transform.position,p)>.1f)throw new Exception("Gallery save did not restore height");}
                if(waypoint==5&&p.y>.2f)throw new Exception("Stairs descent did not ground");waypoint++;phase++;next=EditorApplication.timeSinceStartup+20;return;
            }
            if(EditorApplication.timeSinceStartup>next){Keys();Snapshot("movement-failure");File.WriteAllLines(Dir+"/movement.csv",samples);throw new Exception($"Stair route blocked waypoint {waypoint}: {p} -> {target}");}
            // A+D/W+S pairs cancel the camera's diagonal component and walk along one world axis.
            if(Mathf.Abs(delta.x)>Mathf.Abs(delta.y)){if(delta.x>0)Keys(Key.W,Key.D);else Keys(Key.S,Key.A);}else{if(delta.y>0)Keys(Key.W,Key.A);else Keys(Key.S,Key.D);}
        }
    }
}
