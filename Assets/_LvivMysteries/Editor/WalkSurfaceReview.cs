using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LvivMysteries.Editor
{
    public sealed class WalkContactProbe:MonoBehaviour
    {
        void OnControllerColliderHit(ControllerColliderHit hit){if(hit.moveDirection.y<-.8f)return;WalkSurfaceReview.Contacts.Add($"frame={Time.frameCount} collider={hit.collider.name} parent={hit.collider.transform.parent?.name} point={hit.point} normal={hit.normal} move={hit.moveDirection}");}
    }
    [InitializeOnLoad] public static class WalkSurfaceReview
    {
        const string Key="WalkSurfaceReview",Dir="Builds/QA/art-refinement-06/walk-surface";
        public static readonly List<string> Contacts=new();
        static int phase;static double next;static Keyboard keyboard;static readonly List<string> samples=new();static float maxHeight;
        static WalkSurfaceReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            Application.runInBackground=true;EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_ARSENAL").Position;GameState.Current=new SaveData{scene="OldTown",spawnId="ch2.lv_arsenal",x=p.x,z=p.z};GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/error.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            var root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!root)return;
            if(phase>0){keyboard.MakeCurrent();var p=root.player.transform.position;maxHeight=Mathf.Max(maxHeight,p.y);samples.Add($"{Time.frameCount},{p.x:R},{p.y:R},{p.z:R},{root.player.isGrounded},{Keyboard.current?.name},{keyboard.wKey.isPressed},{keyboard.sKey.isPressed},{root.ui.ModalOpen},{root.overview}");}
            if(EditorApplication.timeSinceStartup<next)return;
            if(phase==0){keyboard=InputSystem.AddDevice<Keyboard>("WalkSurfaceReview keyboard");var place=ChapterTwoMap.Place("LV_ARSENAL");GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="OldTown",spawnId="ch2.lv_arsenal",x=place.x,z=place.z};typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(root,null);keyboard.MakeCurrent();root.player.gameObject.AddComponent<WalkContactProbe>();root.worldCamera.transform.rotation=Quaternion.Euler(38,place.yaw+180,0);root.player.enabled=false;root.player.transform.position=place.Position;root.player.enabled=true;InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.W));phase=1;next=EditorApplication.timeSinceStartup+1.35;return;}
            if(phase==1){float height=root.player.transform.position.y;root.SavePosition();GameState.Current=null;if(!GameState.Load()||!GameState.Current.positionHasHeight||Mathf.Abs(GameState.Current.y-height)>.01f)throw new Exception("Saved height failed real file reload");typeof(GameRoot).GetMethod("RestorePosition",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(root,null);if(Mathf.Abs(root.player.transform.position.y-height)>.05f)throw new Exception("Reload did not restore player onto slope");InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.S));phase=2;next=EditorApplication.timeSinceStartup+1.65;return;}
            if(phase==2){InputSystem.QueueStateEvent(keyboard,new KeyboardState());phase=3;next=EditorApplication.timeSinceStartup+.3;return;}
            var end=root.player.transform.position;bool pass=maxHeight>1.1f&&Mathf.Abs(end.y-.05f)<.12f;
            File.WriteAllLines(Dir+"/contacts.txt",Contacts);File.WriteAllLines(Dir+"/trajectory.csv",new[]{"frame,x,y,z,grounded,keyboard,w,s,modal,overview"}.ConcatCompat(samples));File.WriteAllText(Dir+"/result.json",$"{{\"status\":\"{(pass?"PASS":"FAIL")}\",\"highestY\":{maxHeight:R},\"endY\":{end.y:R},\"endX\":{end.x:R},\"endZ\":{end.z:R},\"input\":\"Unity InputSystem W/S; actual GameRoot movement\"}}");InputSystem.RemoveDevice(keyboard);SessionState.SetBool(Key,false);EditorApplication.Exit(pass?0:2);
        }
        static IEnumerable<string> ConcatCompat(this string[] head,List<string> tail){foreach(var s in head)yield return s;foreach(var s in tail)yield return s;}
    }
}
