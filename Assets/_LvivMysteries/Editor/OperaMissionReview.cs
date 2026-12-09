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
    [InitializeOnLoad] public static class OperaMissionReview
    {
        const string Key="OperaMissionReview",Dir="Builds/QA/mission-final-audit-13/opera-playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<Action> steps;static WorldAction goal;static List<Vector3> path;static int at;static VirtualStick stick;static int routeCount;
        static ChapterTwoQuestService Quest=>new(GameState.Current);
        static OperaMissionReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;goal=null;routeCount=0;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){try{Application.runInBackground=true;Directory.CreateDirectory(Dir);ChapterTwoQuestCatalog.Validate();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-dzyga-03/dzyga-emulator/final-save.json"));var state=GameState.Current;state.scene="OperaPlaza";state.spawnId="quick.lv_opera";state.x=-329.94f;state.y=.05f;state.z=193.93f;state.fountainWater=false;state.positionHasHeight=true;state.trackChocolate=false;state.mapDestination="LV_OPERA";GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OperaPlaza.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries")){File.AppendAllText(Dir+"/editor-service-warnings.txt",text+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string text){var b=Buttons().Single(b=>b.name==text);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string text){var b=Buttons().Single(b=>b.GetComponentInChildren<Text>() is Text label&&label.text.Contains(text));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Year(int row,string year){var b=Buttons().Where(b=>b.name==year).OrderByDescending(b=>b.transform.position.y).ElementAt(row);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Rotate(int panel,int quarters=1){var b=Buttons().Where(b=>b.name==(quarters>0?"+90°":"−90°")).OrderBy(b=>b.transform.position.x).ElementAt(panel);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Shot(string name){var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",tex.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(tex);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Reload(){GameState.Save();Require(GameState.Load(),"Mission fixture failed to load");SceneManager.LoadScene(GameState.Current.scene);next=EditorApplication.timeSinceStartup+7;}
        static void Add(Action action)=>steps.Enqueue(action);
        static void Move(string id){goal=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId==id);path=Route(goal);at=0;stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));deadline=EditorApplication.timeSinceStartup+80;routeCount++;File.WriteAllText(Dir+"/route-"+routeCount+".json",JsonUtility.ToJson(new RouteRecord{points=path.Select(p=>new DistrictPoint{x=p.x,y=p.y,z=p.z}).ToArray()}));}
        [Serializable] class RouteRecord{public DistrictPoint[] points;}
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=42,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static List<Vector3> Route(WorldAction target)
        {
            var center=Vector3.zero;var all=UnityEngine.Object.FindObjectsByType<WorldAction>();var cache=new Dictionary<Vector2Int,bool>();
            bool Free(Vector2Int p){if(cache.TryGetValue(p,out bool value))return value;var pos=new Vector3(p.x,0,p.y);if(pos.x< -649||pos.x> -171||pos.z<141||pos.z>569)return false;bool free=!Physics.OverlapCapsule(pos+Vector3.up*.9f,pos+Vector3.up*1.8f,.6f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.enabled&&c is not CharacterController);cache[p]=free;return free;}
            bool IsGoal(Vector2Int p){var pos=new Vector3(p.x,0,p.y);float d=Vector3.Distance(pos,target.transform.position);return d<target.range-.8f&&!all.Any(a=>a!=target&&Vector3.Distance(pos,a.transform.position)<Mathf.Min(a.range,d+.25f));}
            var start=new Vector2Int(Mathf.RoundToInt(game.player.transform.position.x),Mathf.RoundToInt(game.player.transform.position.z));var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};var came=new Dictionary<Vector2Int,Vector2Int>();var neighbors=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            int visited=0;while(open.Count>0&&visited++<15000){int best=0;float score=float.MaxValue;for(int i=0;i<open.Count;i++){var p=open[i];float f=cost[p]+Vector2.Distance(p,new Vector2(target.transform.position.x,target.transform.position.z));if(f<score){score=f;best=i;}}var node=open[best];open.RemoveAt(best);if(IsGoal(node)){var result=new List<Vector3>();for(var p=node;;p=came[p]){result.Add(new Vector3(p.x,.075f,p.y));if(p==start)break;}result.Reverse();return result;}
                foreach(var delta in neighbors){var p=node+delta;if(!Free(p))continue;float c=cost[node]+1;if(cost.TryGetValue(p,out float old)&&old<=c)continue;cost[p]=c;came[p]=node;if(!open.Contains(p))open.Add(p);}}
            throw new Exception("No real physics route to market target "+target.stableId+" from "+start);
        }
        static void Walk()
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Opera joystick blocked en route to "+goal.stableId+" at "+game.player.transform.position);
            if(game.CurrentAction==goal&&Vector3.Distance(game.player.transform.position,goal.transform.position)<goal.range-.3f){stick.OnPointerUp(Pointer(Vector2.zero));goal=null;next=EditorApplication.timeSinceStartup+.5f;return;}
            if(at>=path.Count)throw new Exception("Opera route ended without correct context");var delta=path[at]-game.player.transform.position;delta.y=0;if(delta.magnitude<.45f){at++;return;}delta.Normalize();var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,forward))));
        }
        static void OpenCase(){game.ui.ShowChapterTwoCases();Contains("Код Оперного фонтану");Click(Quest.Done("CH2_MAIN_04")?"ОГЛЯНУТИ РЕЗУЛЬТАТ":"ВІДКРИТИ ЗАГАДКУ");}
        static void LetterFits(){Canvas.ForceUpdateCanvases();var text=UnityEngine.Object.FindObjectsByType<Text>().Single(t=>t.text.StartsWith("«Три сторінки зберегли"));Require(text.GetPreferredValues(text.text,text.rectTransform.rect.width,float.PositiveInfinity).y<=text.rectTransform.rect.height+.5f,"Opera letter clipped");}
        static void Scenario()
        {
            steps=new();Add(()=>{Require(!GameState.Current.fountainWater,"Opera review must be dry");Shot("opera-dry-arrival");});Add(()=>Move("map.opera"));Add(()=>Click("Оглянути"));Add(()=>Shot("source-backed-history-four-original-themes"));Add(()=>Click("✕"));
            Add(()=>Move("CH2_OBSERVE_STRAND_3"));Add(()=>Click("Оглянути"));Add(()=>Shot("love-theme-dry-static-card"));Add(()=>Click("✕"));Add(()=>Click("Оглянути"));Add(()=>Click("✕"));Add(()=>{Require(Quest.Progress("CH2_MAIN_04").actions.Count==2,"Repeated third strand counted another");});Add(Reload);Add(()=>{Require(Quest.Recorded("CH2_OBSERVE_STRAND_3")&&!Quest.Recorded("CH2_OBSERVE_STRAND_2"),"Partial physical observations lost");Shot("partial-distinct-observations-restored");});
            foreach(int index in new[]{1,4,2}){int i=index;Add(()=>Move("CH2_OBSERVE_STRAND_"+i));Add(()=>Click("Оглянути"));Add(()=>Shot("original-theme-card-"+i));Add(()=>Click("✕"));}
            Add(OpenCase);Add(()=>Contains("Кохання"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Recorded("CH2_SELECT_LITERATURE")&&!Quest.Has("CH2_BOOK_COMPLETE"),"Wrong theme granted finale");Shot("wrong-theme-retains-all-four-strands");});Add(Reload);Add(OpenCase);Add(()=>{Require(Quest.Puzzle("CH2_SELECT_LITERATURE").values.SequenceEqual(new[]{"love"}),"Partial selected theme lost");Shot("selected-theme-restored");});Add(()=>Click("ПІДКАЗКА"));Add(()=>Click("ПІДКАЗКА"));Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("third-hint-readable"));Add(()=>Click("СКИНУТИ"));Add(()=>Contains("Література"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Recorded("CH2_SELECT_LITERATURE")&&!Quest.Has("CH2_BOOK_COMPLETE"),"Theme selection bypassed separate final note");LetterFits();Shot("fictional-note-awaiting-confirmation");});Add(Reload);Add(OpenCase);Add(()=>{Require(Quest.Ready("CH2_FINAL_NOTE")&&!Quest.Done("CH2_MAIN_04"),"Pending note did not restore");Shot("pending-note-restored");});Add(()=>Click("ЗБЕРЕГТИ ЛИСТ"));Add(()=>{Require(Quest.Done("CH2_MAIN_04")&&Quest.Has("CH2_BOOK_COMPLETE")&&Quest.Has("CH2_FREE_ROAM_BADGE"),"Atomic finale badges missing");Shot("chapter-two-main-story-ending");});Add(()=>Click("ДО ВІЛЬНОЇ ПРОГУЛЯНКИ"));Add(()=>Move("CH2_OBSERVE_STRAND_1"));Add(()=>{Require(!game.ui.ModalOpen&&game.sceneKind==SceneKind.OperaPlaza,"Finale failed to return to outdoor free roam");Shot("free-roam-after-finale");});Add(Reload);Add(OpenCase);Add(()=>{Require(GameState.Current.chapterTwo.rewards.Count>=12&&GameState.Current.chapterTwo.quests.Count(p=>p.completed)>=8,"Expected at least eight completed cases/twelve rewards");Require(GameState.Current.mapDestination==""&&!GameState.Current.fountainWater,"Finale did not retain dry mode/clear completed destination");Shot("completed-ending-restored");});Add(()=>Click("ПРОЧИТАТИ ЛИСТ"));Add(()=>{LetterFits();Require(!Buttons().Any(b=>b.name=="ЗБЕРЕГТИ ЛИСТ"),"Completed letter must be read only");Shot("completed-full-letter-readable");});Add(()=>Click("ДО ПРОГУЛЯНКИ"));Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS:actual Canvas joystick reached plaque and all four distinct static theme targets with water off;repeat target does not count another;wrong/partial theme and pending-note reload;three hints/reset;separate final-note confirmation;atomic badges;outdoor free roam;completed ending and full read-only letter restored;text-fit checks passed;all previous seven cases retained. ExactAPK acceptance pending.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"PlayMode fixture missing");game.Continue();Scenario();}if(goal){Walk();return;}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.75f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
