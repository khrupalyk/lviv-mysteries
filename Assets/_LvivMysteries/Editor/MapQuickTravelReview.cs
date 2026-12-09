using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class MapQuickTravelReview
    {
        const string Key="MapQuickTravelReview",Dir="Builds/QA/naming-scenario-061/quick-travel-playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<(Action action,float delay)> steps;static readonly List<string> results=new();
        static MapQuickTravelReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;next=EditorApplication.timeSinceStartup+7;deadline=next+900;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            try{Application.runInBackground=true;Directory.CreateDirectory(Dir);MapQuickTravelChecks.RunAll();foreach(string name in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Require(bool valid,string name){if(!valid)throw new Exception("QUICK TRAVEL PLAYMODE: "+name);}
        static void Log(string message,string stack,LogType type){if(message.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries")){File.AppendAllText(Dir+"/editor-service-warnings.txt",message+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy).ToArray();
        static void Click(string name){var b=Buttons().Single(b=>b.name==name&&b.IsInteractable());ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Add(Action action,float delay=.7f)=>steps.Enqueue((action,delay));
        static void Shot(string name)
        {
            var rt=game.worldCamera.targetTexture;var prior=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",tex.EncodeToPNG());RenderTexture.active=prior;UnityEngine.Object.Destroy(tex);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");
        }
        static void PickPin(string id)
        {
            var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();Require(map!=null,"map visible");Canvas.ForceUpdateCanvases();var p=ChapterTwoMap.Place(id);var local=map.Project(p.x,p.z);Require(map.rectTransform.rect.Contains(local),"location visible in whole-city view "+id);var screen=RectTransformUtility.WorldToScreenPoint(null,map.rectTransform.TransformPoint(local));ExecuteEvents.Execute(map.gameObject,new PointerEventData(EventSystem.current){position=screen},ExecuteEvents.pointerClickHandler);Require(GameState.Current.mapDestination==id,"actual pin click selects "+id);
        }
        static void CheckArrival(string id)
        {
            Require(MapQuickTravel.TryResolve(id,out var target),"known target "+id);var s=GameState.Current;var p=game.player.transform.position;Require(SceneManager.GetActiveScene().name==target.scene&&s.scene==target.scene&&s.spawnId==target.spawn,"matching scene/spawn "+id);Require(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(target.position.x,target.position.z))<.8f,"arrival retained "+id+" actual="+p+" expected="+target.position);
            foreach(var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
            {
                var action=component.GetType().GetField("actionId");
                Require(action==null||action.GetValue(component)?.ToString()!="BRIDGE_CASE","no bridge action in production "+id);
            }
            var collisions=Physics.OverlapCapsule(p+Vector3.up*.75f,p+Vector3.up*1.55f,.36f,~0,QueryTriggerInteraction.Ignore).Where(c=>c.enabled&&c is not CharacterController).ToArray();Require(collisions.Length==0,"clear arrival capsule "+id+" "+string.Join(",",collisions.Select(c=>c.name)));
            Require(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"one runtime player/root "+id);Require(s.chapterFlags.Count==0&&s.chapterTwo.rewards.Count==0&&!s.fictionalBookForumEvent,"jump gives no mission rewards/event opt-in "+id);Require(s.discoveries.Contains(id),"discovery saved "+id);var saved=GameState.Decode(File.ReadAllText(GameState.PathName));Require(saved.scene==target.scene&&saved.spawnId==target.spawn,"atomic destination save "+id);results.Add("PASS "+id+" -> "+target.scene+" / "+target.spawn+";safe physics;no quest rewards");File.WriteAllLines(Dir+"/arrivals.txt",results);Shot(id+"-arrival");Debug.Log("MAP_JUMP_REVIEW_ARRIVED "+id);
        }
        static void Begin()
        {
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"test fixture available after play-mode domain setup");game.ui.ShowMenu();steps=new();results.Clear();Add(()=>Click("ПРОДОВЖИТИ"),3);Add(()=>Click("МАПА"));Add(()=>{Require(!Buttons().Single(b=>b.name=="ПЕРЕЙТИ СЮДИ").IsInteractable(),"jump disabled until selected");Shot("choose-location-first");Click("ДО МІСТА");});
            foreach(var place in ChapterTwoMap.Locations.Where(p=>p.enabled)){
                string id=place.id;Add(()=>Click("МАПА"));Add(()=>{PickPin(id);Shot(id+"-selected");});Add(()=>Click("ПЕРЕЙТИ СЮДИ"),6);Add(()=>CheckArrival(id));
                if(id=="LV_HIGH_CASTLE"||id=="LV_VIRMENKA"||id=="LV_OPERA"){Add(()=>{GameState.Save();Require(GameState.Load(),"restart fixture load");SceneManager.LoadScene(GameState.Current.scene);},6);Add(()=>{if(Buttons().Any(b=>b.name=="ПРОДОВЖИТИ"&&b.IsInteractable()))Click("ПРОДОВЖИТИ");},2);Add(()=>{CheckArrival(id);results.Add("PASS reload "+id);File.WriteAllLines(Dir+"/arrivals.txt",results);});}
            }
            Add(()=>{Require(results.Count(r=>r.StartsWith("PASS LV_"))==23,"twenty destinations plus three interrupted-scene restorations");File.WriteAllText(Dir+"/result.txt","PASS: actual whole-city marker clicks and explicit jump button reached all20 locations;clear physics,stable scene/spawn,atomic saves,no mission rewards,BookForum opt-in preserved,three scene reloads,one player/root. Exact APK emulator acceptance remains separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            try{Require(EditorApplication.timeSinceStartup<deadline,"review deadline");game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(game==null||game.player==null){next=EditorApplication.timeSinceStartup+.5;return;}if(!begun){begun=true;Begin();}if(steps.Count==0)return;var step=steps.Dequeue();step.action();next=EditorApplication.timeSinceStartup+step.delay;}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
