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
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ChocolateReturnReview
    {
        const string Key="ChocolateReturnReview",Dir="Builds/QA/mission-final-audit-13/chocolate-return-playmode";static GameRoot game;static bool begun;static double next;static Queue<(Action action,float delay)> steps;static readonly List<string> results=new();
        static ChocolateReturnReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            try{Directory.CreateDirectory(Dir);MapQuickTravelChecks.RunAll();foreach(string name in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="ChocolateTerrace",spawnId="chocolate.terrace.stairs",x=0,y=.05f,z=2.8f,positionHasHeight=true};GameState.Current.chocolateFlags.AddRange(new[]{"WRAPPER","RECIPE_NOTE"});GameState.Current.chocolateSequence.Add("MELT");GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/ChocolateTerrace.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Log(string message,string stack,LogType type){if(message.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries"))return;if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static void Check(bool value,string message){if(!value)throw new Exception("CHOCOLATE RETURN REVIEW: "+message);results.Add("PASS "+message);File.WriteAllLines(Dir+"/checks.txt",results);}
        static void Add(Action action,float delay=.8f)=>steps.Enqueue((action,delay));
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Shot(string name){ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");var prior=RenderTexture.active;var rt=game.worldCamera.targetTexture;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",t.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.Destroy(t);}
        static void State(string scene,string spawn)
        {
            var s=GameState.Current;Check(game.sceneKind.ToString()==scene&&s.scene==scene&&s.spawnId==spawn,"matching saved return "+scene);Check(s.chocolateFlags.SequenceEqual(new[]{"WRAPPER","RECIPE_NOTE"})&&s.chocolateSequence.SequenceEqual(new[]{"MELT"})&&s.chapterFlags.Count==0&&s.chapterTwo.rewards.Count==0,"partial recipe/evidence retained;no rewards "+scene);Check(!game.overview&&!game.ui.ModalOpen&&game.player.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled),"walking camera/art/input restored "+scene);Check(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"one root/player "+scene);Shot("return-"+scene);
        }
        static void Begin()
        {
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Check(GameState.Load(),"fixture load");game.Continue();steps=new();results.Clear();Add(()=>{Check(Vector3.Distance(game.player.transform.position,new Vector3(0,.05f,-5.3f))>7,"return available far from terrace stair trigger");Shot("terrace-clear-return-button");});Add(()=>Click("ДО КАВ’ЯРНІ"),6);Add(()=>State("ChocolateCafe","chocolate.cafe.up"));Add(()=>{GameState.Save();Check(GameState.Load(),"interrupted return fixture reload");SceneManager.LoadScene(GameState.Current.scene);},6);Add(()=>State("ChocolateCafe","chocolate.cafe.up"));Add(()=>Click("ДО МАЙСТЕРНІ"),6);Add(()=>State("ChocolateWorkshop","chocolate.workshop.up"));Add(()=>Click("ДО КРАМНИЦІ"),6);Add(()=>State("ChocolateShop","chocolate.shop.stairs"));Add(()=>Click("ВИЙТИ НА ВУЛИЦЮ"),6);Add(()=>State("OldTown","town.chocolate"));
            // Exercise the production inspection API as a view-state fixture, then actual Canvas return.
            Add(()=>game.Travel("ChocolateTerrace","chocolate.terrace.stairs"),6);Add(()=>game.StartChocolateView("terrace"),1);Add(()=>{Check(game.overview&&game.ui.ModalOpen,"terrace view fixture active");Shot("terrace-view-direct-return");});Add(()=>Click("ДО КАВ’ЯРНІ"),6);Add(()=>State("ChocolateCafe","chocolate.cafe.up"));Add(()=>game.Travel("ChocolateWorkshop","chocolate.workshop.up"),6);Add(()=>game.ui.ChocolateAction("CW_CHOCOLATE_TABLE"),1);Add(()=>{Check(game.overview&&game.ui.ModalOpen,"recipe view active");Shot("recipe-view-return-without-overlap");});Add(()=>Click("ДО КРАМНИЦІ"),6);Add(()=>State("ChocolateShop","chocolate.shop.stairs"));Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS: explicit Canvas return works from8m away on terrace,through all four floors and matching spawns;partial recipe/evidence/no rewards preserved;scene reload and terrace/recipe view exits restore walking camera/art/input. View entry APIs are Editor fixtures;exact APK native tests remain separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(game==null||game.player==null){next=EditorApplication.timeSinceStartup+.5;return;}if(!begun){begun=true;Begin();}if(steps.Count==0)return;var step=steps.Dequeue();step.action();next=EditorApplication.timeSinceStartup+step.delay;}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
