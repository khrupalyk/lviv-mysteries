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
    [InitializeOnLoad] public static class DzygaVisualReview
    {
        const string Key="DzygaVisualReview",Dir="Builds/QA/mission-final-audit-13/completed-visuals";static GameRoot root;static double next;static int stage;
        static DzygaVisualReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){stage=0;next=EditorApplication.timeSinceStartup+7;EditorApplication.update+=Tick;}};}
        public static void Run(){Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-final-audit-13/dzyga-playmode/saves/lviv_save_v3.json"));var s=GameState.Current;s.scene="DzygaGallery";s.spawnId="ch2.entry";s.x=0;s.y=.05f;s.z=-5.2f;s.positionHasHeight=true;GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/DzygaGallery.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string name){var b=Buttons().Single(b=>b.name.Contains(name));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;try{root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(root==null)return;next=EditorApplication.timeSinceStartup+.8;switch(stage++){
                case 0:GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");if(!GameState.Load())throw new Exception("Completed visual fixture missing");root.Continue();root.ui.ShowChapterTwoCases();break;
                case 1:Click("НАЗАД");break;case 2:Contains("Порожня рама");break;case 3:Click("ОГЛЯНУТИ РЕЗУЛЬТАТ");break;
                case 4:Canvas.ForceUpdateCanvases();var text=UnityEngine.Object.FindObjectsByType<Text>().Single(t=>t.text.StartsWith("Три шари показали"));if(text.GetPreferredValues(text.text,text.rectTransform.rect.width,float.PositiveInfinity).y>text.rectTransform.rect.height+.5f)throw new Exception("Completed collage copy still clipped");ScreenCapture.CaptureScreenshot(Dir+"/completed-collage-readable.png");File.WriteAllText(Dir+"/text-fit.txt","PASS:completed collage copy fits its native Canvas rectangle at tested GameView aspect/font size.");break;
                case 5:Click("✕");root.ui.ShowChapterTwoCases();break;case 6:Contains("Зникла картина");break;case 7:Click("ОГЛЯНУТИ РЕЗУЛЬТАТ");break;
                case 8:ScreenCapture.CaptureScreenshot(Dir+"/completed-original-painting.png");break;case 9:File.WriteAllText(Dir+"/result.txt","PASS:both completed inspection panels captured;collage body text fits after visual refinement;underlying seven-case flow separately passed.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
            }}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
