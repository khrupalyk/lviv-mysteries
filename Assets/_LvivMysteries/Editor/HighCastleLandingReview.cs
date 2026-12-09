using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class HighCastleLandingReview
    {
        const string Key="HighCastleLandingReview",Dir="Builds/QA/art-refinement-10/landing";
        static GameRoot game;static VirtualStick stick;static int phase;static double next,deadline;static bool begun;
        static HighCastleLandingReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;begun=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            HighCastleChecks.Validate();Directory.CreateDirectory(Dir);foreach(var file in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+file))File.Delete(Dir+"/"+file);
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=HighCastleMap.At(475);GameState.Current=new SaveData{scene=HighCastleMap.Scene,spawnId="ch2.entry",x=p.x,y=p.y,z=p.z,positionHasHeight=true};GameState.Save();
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/HighCastleViewpoint.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=43,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static void Snapshot(string name)
        {
            var rt=game.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);RenderTexture.active=previous;ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;
            if(!begun){begun=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var start=HighCastleMap.At(475);GameState.Current=new SaveData{scene=HighCastleMap.Scene,spawnId="ch2.entry",x=start.x,y=start.y,z=start.z,positionHasHeight=true};GameState.Save();game.player.enabled=false;game.player.transform.position=start;game.player.enabled=true;typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));deadline=EditorApplication.timeSinceStartup+25;}
            var p=game.player.transform.position;var sample=HighCastleMap.Nearest(p.x,p.z);
            if(phase==2){File.WriteAllText(Dir+"/result.txt","PASS: real Canvas joystick descent along475→430m and ascent430→475m across the formerly blocked steps/footway junction. Initial fixture only; no direct CharacterController.Move or runtime save commands. Native exact-APK regression remains required.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            bool reached=phase==0?sample.along<=430:sample.along>=475;
            if(reached){stick.OnPointerUp(Pointer(Vector2.zero));Snapshot(phase==0?"descent-cleared":"ascent-cleared");phase++;next=EditorApplication.timeSinceStartup+2;deadline=EditorApplication.timeSinceStartup+27;if(phase==1)stick.OnPointerDown(Pointer(Vector2.zero));return;}
            if(EditorApplication.timeSinceStartup>deadline||sample.distance>2.8f)throw new Exception("Landing touch traversal blocked at "+p+" along="+sample.along+" direction="+phase);
            float at=Mathf.Clamp(sample.along+(phase==0?-1.5f:1.5f),429.5f,475.5f);var direction=HighCastleMap.At(at)-p;direction.y=0;direction.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var rgt=game.worldCamera.transform.right;rgt.y=0;rgt.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(direction,rgt),Vector3.Dot(direction,f))));
        }
    }
}
