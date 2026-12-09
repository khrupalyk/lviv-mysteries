using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class FedorovArrivalReview
    {
        const string Key="FedorovArrivalReview",Dir="Builds/QA/mission-final-audit-13/fedorov-arrival-playmode";static GameRoot root;static double next;static int stage;
        static FedorovArrivalReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){stage=0;next=EditorApplication.timeSinceStartup+7;EditorApplication.update+=Tick;}};}
        public static void Run(){Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-courtyard-05/courtyard-lion-playmode-attempt02-fedorov-arrival/saves/lviv_save_v3.json"));var s=GameState.Current;s.scene="OldTown";s.spawnId="ch2.lv_fedorov_market";s.x=237.905f;s.y=.05f;s.z=84.016f;s.positionHasHeight=true;GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string name){var b=Buttons().Single(b=>b.name.Contains(name));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;try{root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(root==null)return;next=EditorApplication.timeSinceStartup+.8;switch(stage++){
                case 0:GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");if(!GameState.Load())throw new Exception("Legacy Fedorov fixture missing");root.Continue();break;
                case 1:var p=root.player.transform.position;if(Vector3.Distance(p,new Vector3(237.905f,.05f,79.616f))>.2f)throw new Exception("Legacy blocked Fedorov save failed clear approach recovery");if(Physics.OverlapCapsule(p+Vector3.up*.6f,p+Vector3.up*1.6f,.4f).Any(c=>c.enabled&&c is not CharacterController))throw new Exception("Recovered Fedorov arrival intersects actual recovery capsule");ScreenCapture.CaptureScreenshot(Dir+"/legacy-monument-save-clear-approach.png");root.SavePosition();GameState.Save();UnityEngine.SceneManagement.SceneManager.LoadScene("OldTown");next=EditorApplication.timeSinceStartup+7;break;
                case 2:GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Load();root.Continue();break;
                case 3:var pos=root.player.transform.position;if(Physics.OverlapCapsule(pos+Vector3.up*.6f,pos+Vector3.up*1.6f,.4f).Any(c=>c.enabled&&c is not CharacterController))throw new Exception("Recovered arrival reload intersects collider");ScreenCapture.CaptureScreenshot(Dir+"/clear-approach-after-reload.png");File.WriteAllText(Dir+"/result.txt","PASS:actual previously blocked old-alias Fedorov save recovers from monument center to clear south approach;actual RestorePosition collision capsule clear;reload retains safe arrival. Full Canvas review separately walked from the new quick arrival to bookend.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
            }}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
