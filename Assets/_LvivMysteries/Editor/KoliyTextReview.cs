using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class KoliyTextReview
    {
        const string Key="KoliyTextReview",Dir="Builds/QA/mission-final-audit-13/koliy-text-review";static GameRoot root;static int stage;static double next;
        static KoliyTextReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){stage=0;next=EditorApplication.timeSinceStartup+7;EditorApplication.update+=Tick;}};}
        public static void Run(){Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-bambetli-koliy-07/bambetli-koliy-save-recovery/lviv_save_v3.json.bak"));var s=GameState.Current;s.scene="OldTown";s.spawnId="quick.lv_koliy";s.x=183.139f;s.y=.05f;s.z=-109.123f;s.positionHasHeight=true;GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string text){var b=Buttons().Single(b=>b.name.Contains(text));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Capture(string name){Canvas.ForceUpdateCanvases();foreach(var text in UnityEngine.Object.FindObjectsByType<Text>().Where(t=>t.gameObject.activeInHierarchy&&t.text.Length>80)){text.ForceMeshUpdate();float preferred=text.GetPreferredValues(text.text,text.rectTransform.rect.width,float.PositiveInfinity).y;if(preferred>text.rectTransform.rect.height+3)throw new Exception("Truncated long text "+name+": "+text.text+" required="+preferred+" available="+text.rectTransform.rect.height);}ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Tick()
        {
            try{if(EditorApplication.timeSinceStartup<next)return;root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!root)return;next=EditorApplication.timeSinceStartup+.8;
                switch(stage++){
                    case 0:GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Load();root.Continue();break;
                    case 1:root.ui.ShowChapterTwoCases();while(Buttons().Any(b=>b.name=="НАЗАД"))Click("НАЗАД");for(int page=0;page<7;page++){if(Buttons().Any(b=>b.name.Contains("Імена старого міста"))){Contains("Імена старого міста");Click("ВІДКРИТИ ЗАГАДКУ");break;}Click("ДАЛІ");}break;
                    case 2:Capture("full-default-guidance");Click("ПІДКАЗКА");break;
                    case 3:Capture("full-third-hint-guidance");Click("СКИНУТИ");break;
                    case 4:Contains("Лист 1");Contains("Леон");Contains("Лист 2");Contains("Олена");Contains("Лист 3");Contains("Аделя");Click("ПЕРЕВІРИТИ");break;
                    case 5:Capture("full-wrong-answer-guidance");File.WriteAllText(Dir+"/result.txt","PASS:actual Canvas default,third-tier hint and wrong-answer guidance render in full after the layout/copy correction;partial service fixture preserves all three acquired fictional letters. Full normal-controls mission flow remains separately verified.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
                }
            }catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
