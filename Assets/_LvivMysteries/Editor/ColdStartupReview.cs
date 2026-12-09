using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ColdStartupReview
    {
        const string Key="ColdStartupReview",Dir="Builds/QA/mission-final-audit-13/startup-playmode";
        static GameRoot game;static Queue<Action> steps;static double next;static bool begun;static string chapter;static Vector3 beforeMove;static VirtualStick stick;static readonly List<string> checks=new();
        static ColdStartupReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;GameState.TestDirectory=SessionState.GetString(Key+"Directory","");next=EditorApplication.timeSinceStartup+6;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            try{Application.runInBackground=true;Directory.CreateDirectory(Dir);string path=Path.GetFullPath(Dir+"/saved-game");Directory.CreateDirectory(path);GameState.TestDirectory=path;GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-stryi-lychakiv-12/stryi-lychakiv-emulator/final-save.json"));GameState.Save();GameState.Save();GameState.Current=null;SessionState.SetString(Key+"Directory",path);SessionState.SetBool(Key,true);foreach(string name in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")){File.AppendAllText(Dir+"/editor-service-warnings.txt",text+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Require(bool pass,string label){if(!pass)throw new Exception(label);checks.Add("PASS "+label);}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy).ToArray();
        static void Click(string text){var b=Buttons().Single(b=>b.name==text&&b.IsInteractable());ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string text){var b=Buttons().Single(b=>b.IsInteractable()&&b.GetComponentInChildren<Text>().text.Contains(text));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Add(Action action)=>steps.Enqueue(action);
        static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static void Shot(string name)=>ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");
        static void Cold(){GameState.Current=null;SceneManager.LoadScene("OldTown");Wait(6);}
        static void Shell(string label)
        {
            Require(game.TitleOnly&&game.BuiltWorldRenderers==0&&UnityEngine.Object.FindObjectsByType<WorldAction>().Length==0,"cold title defers all production geography/actions "+label);Require(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1&&UnityEngine.Object.FindObjectsByType<GameUI>().Length==1,"single framework on title "+label);var image=GameObject.Find("Lviv title art").GetComponent<RawImage>();Require(image.texture==Resources.Load<Texture2D>("title_lviv"),"existing title artwork retained "+label);Canvas.ForceUpdateCanvases();foreach(var t in GameObject.Find("Main menu").GetComponentsInChildren<Text>()){t.ForceMeshUpdate();Require(!t.isTextOverflowing,"title text fits "+label+"/"+t.text);}Shot(label);
        }
        static void Full(string scene,string label)
        {
            Require(!game.TitleOnly&&game.sceneKind.ToString()==scene&&game.BuiltWorldRenderers>0,"selected fullworld built after Continue "+label);Require(JsonUtility.ToJson(GameState.Current.chapterTwo)==chapter,"all25case state/rewards retained "+label);Require(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1&&UnityEngine.Object.FindObjectsByType<GameUI>().Length==1,"single fullworld framework "+label);Shot(label);
        }
        static void Jump(string id)
        {
            string title=ChapterTwoMap.Place(id).title;Click("МАПА");for(int i=0;i<10;i++){if(Buttons().Any(b=>b.IsInteractable()&&b.name.Contains(title))){Contains(title);Click("ПЕРЕЙТИ СЮДИ");Wait(7);return;}Click("›");}throw new Exception("Map location missing "+id);
        }
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new(EventSystem.current){pointerId=77,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static void Scenario()
        {
            steps=new();Add(()=>{game.ui.ShowMenu();var save=GameState.Decode(File.ReadAllText(GameState.PathName));chapter=JsonUtility.ToJson(save.chapterTwo);Require(save.chapterTwo.quests.Count(q=>q.completed)==25&&save.chapterTwo.rewards.Count==29,"legitimate earned25case source fixture");Shell("cold-title-before-oldtown-continue");});Add(()=>Click("ПРОДОВЖИТИ"));Add(()=>Wait(7));Add(()=>Full("OldTown","oldtown-continue-builds-world-once"));
            Add(()=>Jump("LV_LYCHAKIV"));Add(()=>{Full("LychakivArchive","normal-map-travel-before-cold-interior-restart");game.SavePosition();});Add(Cold);Add(()=>Shell("cold-title-before-interior-continue"));Add(()=>Click("ПРОДОВЖИТИ"));Add(()=>Wait(7));Add(()=>Full("LychakivArchive","interior-continue-skips-unneeded-city"));
            Add(()=>{game.SavePosition();GameState.Save();File.WriteAllText(GameState.PathName,"damaged-primary-fixture");});Add(Cold);Add(()=>Shell("cold-title-before-backup-recovery"));Add(()=>Click("ПРОДОВЖИТИ"));Add(()=>Wait(7));Add(()=>Full("LychakivArchive","backup-recovery-builds-valid-saved-interior"));
            Add(()=>{GameState.TestDirectory=Path.GetFullPath(Dir+"/missing-save");Directory.CreateDirectory(GameState.TestDirectory);foreach(var f in Directory.GetFiles(GameState.TestDirectory))File.Delete(f);});Add(Cold);Add(()=>{Shell("cold-title-missing-save");Require(!Buttons().Single(b=>b.name=="ПРОДОВЖИТИ").IsInteractable(),"missing save disables Continue without building city");});Add(()=>Click("НОВА ГРА"));Add(()=>Wait(8));Add(()=>{Require(!game.TitleOnly&&game.sceneKind==SceneKind.OldTown&&game.BuiltWorldRenderers>0&&!game.overview,"NewGame builds realRynok and completes skippable arrival overview");Require(GameState.Current.chapterTwo.rewards.Count==0&&!GameState.Current.chapterTwo.quests.Any(q=>q.completed)&&!GameState.Current.chapterFlags.Contains("BOOK_COMPLETE"),"NewGame never fabricates previous chapter progress");Shot("newgame-existing-rynok-art-and-walking-view");for(int i=0;i<5&&game.ui.ModalOpen;i++){if(Buttons().Any(b=>b.name=="\u0414\u0410\u041b\u0406"&&b.IsInteractable()))Click("\u0414\u0410\u041b\u0406");else if(Buttons().Any(b=>b.name=="\u0414\u041e\u0411\u0420\u0415"&&b.IsInteractable()))Click("\u0414\u041e\u0411\u0420\u0415");else break;}Require(!game.ui.ModalOpen,"normal arrival dialogue finished before walking");Shot("newgame-after-normal-levko-arrival-dialogue");beforeMove=game.player.transform.position;stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));stick.OnDrag(Pointer(Vector2.right));Wait(1.3f);});Add(()=>{stick.OnPointerUp(Pointer(Vector2.zero));Require(Vector3.Distance(beforeMove,game.player.transform.position)>.3f&&SpawnPoints.InBounds("OldTown",game.player.transform.position.x,game.player.transform.position.z),"NewGame world has usable actual camera-relative touch joystick");Shot("newgame-normal-joystick-movement");});
            Add(()=>{File.WriteAllLines(Dir+"/checks.txt",checks);File.WriteAllText(Dir+"/result.txt","PASS:actualCanvas title shell retains original artwork with0production renderers/actions;normal Continue loads fullOldTown or saved archive exactly once;normal map travel to interior,simulated coldscene reset,damaged-primary actualbackup recovery,missing-save disabledContinue,normal NewGame/arrival/walking joystick all pass in isolated Editor-only fixtures. Legitimate25case/29reward state retained across Continue/recovery;freshNewGame grants none. Native exactAPK,cold memory/performance and priorVulkanrootcause remain unverified.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;GameState.TestDirectory=SessionState.GetString(Key+"Directory","");Scenario();}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.9f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
