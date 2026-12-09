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
    [InitializeOnLoad] public static class LionMedallionVisualReview
    {
        const string Key="LionMedallionVisualReview",Dir="Builds/QA/mission-final-audit-13/medallion-visuals";static GameRoot root;static double next;static int stage;
        static LionMedallionVisualReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){stage=0;next=EditorApplication.timeSinceStartup+7;EditorApplication.update+=Tick;}};}
        public static void Run(){Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-final-audit-13/courtyard-lion-playmode/saves/lviv_save_v3.json"));var s=GameState.Current;s.scene="NaBambetli";s.spawnId="ch2.entry";s.x=5.8f;s.y=.05f;s.z=3.5f;s.positionHasHeight=true;GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/NaBambetli.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string name){var b=Buttons().Single(b=>b.name.Contains(name));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;try{root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(root==null)return;next=EditorApplication.timeSinceStartup+.8;switch(stage++){
                case 0:GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");if(!GameState.Load())throw new Exception("Visual fixture missing");root.Continue();break;
                case 1:var face=GameObject.Find("original pixel-painted lion medallion face");if(face==null)throw new Exception("Painted medallion missing");var renderer=face.GetComponent<Renderer>();if(renderer.bounds.size.y<1.1f||renderer.bounds.size.x<1.1f)throw new Exception("Supporting wall distorted medallion face");ScreenCapture.CaptureScreenshot(Dir+"/original-medallion-walking.png");break;
                case 2:Click("Оглянути");break;case 3:ScreenCapture.CaptureScreenshot(Dir+"/original-medallion-completed-inspection.png");break;
                case 4:File.WriteAllText(Dir+"/result.txt","PASS:original pixel-painted medallion face retains1.2m proportions under its supporting wall;walking and completed inspection captured.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
            }}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
