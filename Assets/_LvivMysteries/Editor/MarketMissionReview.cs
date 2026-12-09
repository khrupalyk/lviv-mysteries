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
    [InitializeOnLoad] public static class MarketMissionReview
    {
        const string Key="MarketMissionReview",Dir="Builds/QA/mission-final-audit-13/playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<Action> steps;static WorldAction goal;static List<Vector3> path;static int at;static VirtualStick stick;static int routeCount;
        static ChapterTwoQuestService Quest=>new(GameState.Current);
        static MarketMissionReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;goal=null;routeCount=0;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){try{Application.runInBackground=true;Directory.CreateDirectory(Dir);ChapterTwoMissionChecks.Run();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position+Vector3.back*5;GameState.Current=new SaveData{scene="OldTown",spawnId="town.start",x=p.x,y=.075f,z=p.z,positionHasHeight=true,pageFound=true,keyFound=true,caseComplete=true};GameState.Current.chapterFlags.Add("BOOK_COMPLETE");GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries")){File.AppendAllText(Dir+"/editor-service-warnings.txt",text+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
        static Button[] Buttons()=>UnityEngine.Object.FindObjectsByType<Button>().Where(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()).ToArray();
        static void Click(string text){var b=Buttons().Single(b=>b.name==text);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Contains(string text){var b=Buttons().Single(b=>b.GetComponentInChildren<Text>() is Text label&&label.text.Contains(text));ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Year(int row,string year){var b=Buttons().Where(b=>b.name==year).OrderByDescending(b=>b.transform.position.y).ElementAt(row);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Shot(string name){var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",tex.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(tex);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Reload(){GameState.Save();Require(GameState.Load(),"Mission fixture failed to load");SceneManager.LoadScene("OldTown");next=EditorApplication.timeSinceStartup+7;}
        static void Add(Action action)=>steps.Enqueue(action);
        static void Move(string id){goal=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId==id);path=Route(goal);at=0;stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));deadline=EditorApplication.timeSinceStartup+80;routeCount++;File.WriteAllText(Dir+"/route-"+routeCount+".json",JsonUtility.ToJson(new RouteRecord{points=path.Select(p=>new DistrictPoint{x=p.x,y=p.y,z=p.z}).ToArray()}));}
        [Serializable] class RouteRecord{public DistrictPoint[] points;}
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=42,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static List<Vector3> Route(WorldAction target)
        {
            var center=ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position;var all=UnityEngine.Object.FindObjectsByType<WorldAction>();var cache=new Dictionary<Vector2Int,bool>();
            bool Free(Vector2Int p){if(cache.TryGetValue(p,out bool value))return value;var pos=new Vector3(p.x,0,p.y);if(Mathf.Abs(pos.x-center.x)>55||Mathf.Abs(pos.z-center.z)>50)return false;bool free=!Physics.OverlapCapsule(pos+Vector3.up*.9f,pos+Vector3.up*1.8f,.6f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.enabled&&c is not CharacterController);cache[p]=free;return free;}
            bool IsGoal(Vector2Int p){var pos=new Vector3(p.x,0,p.y);float d=Vector3.Distance(pos,target.transform.position);return d<target.range-.8f&&!all.Any(a=>a!=target&&Vector3.Distance(pos,a.transform.position)<Mathf.Min(a.range,d+.25f));}
            var start=new Vector2Int(Mathf.RoundToInt(game.player.transform.position.x),Mathf.RoundToInt(game.player.transform.position.z));var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};var came=new Dictionary<Vector2Int,Vector2Int>();var neighbors=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            int visited=0;while(open.Count>0&&visited++<15000){int best=0;float score=float.MaxValue;for(int i=0;i<open.Count;i++){var p=open[i];float f=cost[p]+Vector2.Distance(p,new Vector2(target.transform.position.x,target.transform.position.z));if(f<score){score=f;best=i;}}var node=open[best];open.RemoveAt(best);if(IsGoal(node)){var result=new List<Vector3>();for(var p=node;;p=came[p]){result.Add(new Vector3(p.x,.075f,p.y));if(p==start)break;}result.Reverse();return result;}
                foreach(var delta in neighbors){var p=node+delta;if(!Free(p))continue;float c=cost[node]+1;if(cost.TryGetValue(p,out float old)&&old<=c)continue;cost[p]=c;came[p]=node;if(!open.Contains(p))open.Add(p);}}
            throw new Exception("No real physics route to market target "+target.stableId+" from "+start);
        }
        static void Walk()
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Market joystick blocked en route to "+goal.stableId+" at "+game.player.transform.position);
            if(game.CurrentAction==goal&&Vector3.Distance(game.player.transform.position,goal.transform.position)<goal.range-.3f){stick.OnPointerUp(Pointer(Vector2.zero));goal=null;next=EditorApplication.timeSinceStartup+.5f;return;}
            if(at>=path.Count)throw new Exception("Market route ended without correct context");var delta=path[at]-game.player.transform.position;delta.y=0;if(delta.magnitude<.45f){at++;return;}delta.Normalize();var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,forward))));
        }
        static void Scenario()
        {
            steps=new();Add(()=>Shot("market-walking"));Add(()=>Move("map.bookseller.0"));Add(()=>Click("Оглянути"));Add(()=>Shot("bookseller-main-lead"));Add(()=>Click("✕"));
            for(int i=0;i<3;i++){int k=i;Add(()=>Move(new[]{"CH2_INSPECT_COVER_A","CH2_INSPECT_COVER_B","CH2_INSPECT_COVER_C"}[k]));Add(()=>Click("Оглянути"));Add(()=>Shot("original-cover-"+k));Add(()=>Click("✕"));if(i==0)Add(Reload);}
            Add(()=>{game.ui.ShowChapterTwoCases();});Add(()=>Contains("Загублені сторінки"));Add(()=>Click("ВІДКРИТИ ЗАГАДКУ"));foreach(var fragment in new[]{"19","СЬКА","ВІРМЕН"}){string f=fragment;Add(()=>Click(f));}Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("CH2_PAGE_A"),"Wrong manuscript granted page");Shot("wrong-manuscript-evidence-retained");});Add(()=>Click("СКИНУТИ"));Add(()=>Click("ВІРМЕН"));Add(Reload);Add(()=>{game.ui.ShowChapterTwoCases();});Add(()=>Contains("Загублені сторінки"));Add(()=>Click("ВІДКРИТИ ЗАГАДКУ"));Add(()=>{Require(Quest.Puzzle("CH2_BOOK_RECONSTRUCT").values[0]=="edition.a","Partial manuscript lost on scene reload");Shot("partial-manuscript-restored");});Add(()=>Click("СЬКА"));Add(()=>Click("19"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Has("CH2_PAGE_A")&&Quest.Has("CH2_LEAD_VIRMENKA"),"Main reward missing");Shot("market-main-complete");});Add(()=>Click("✕"));
            Add(()=>{game.ui.ShowChapterTwoCases();});Add(()=>Contains("Книга, якої не існує"));Add(()=>Click("ВІДКРИТИ ЗАГАДКУ"));for(int i=0;i<3;i++){int row=i;Add(()=>Year(row,"1848"));}Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Recorded("BOOK_MATCH_DATES"),"Wrong dates accepted");Shot("wrong-edition-comparison");});for(int i=0;i<3;i++){int row=i;Add(()=>Year(row,row==0?"1848":"1912"));}Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>Contains("Дахи над містом"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>Require(!Quest.Has("DISCOVERY_FEDOROV"),"Wrong composite book accepted"));Add(()=>Contains("Міст у кільці"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Has("DISCOVERY_FEDOROV"),"Book discovery missing");Shot("book-side-complete");});Add(()=>Click("✕"));
            Add(()=>Move("map.bookseller.2"));Add(()=>Click("Оглянути"));Add(()=>Shot("explicit-fictional-photo-price"));Add(()=>Click("НЕ ЗАРАЗ"));Add(()=>Require(!Quest.Recorded("PHOTO_AGREE_PRICE"),"Declining price still recorded consent"));Add(()=>Click("Оглянути"));Add(()=>Click("ПОГОДЖУЮСЬ · 30 ГРН"));Add(()=>Click("Аркада"));Add(Reload);Add(()=>Move("map.bookseller.2"));Add(()=>Click("Оглянути"));Add(()=>{Require(Quest.Puzzle("PHOTO_PICK_BACKGROUND").values.Single()=="arcades","Chosen background lost");Shot("photo-choice-restored");});Add(()=>Click("ЗРОБИТИ СУВЕНІР"));Add(()=>{Require(Quest.Has("NEWSPAPER_SOUVENIR"),"Photo reward missing");Shot("original-newspaper-souvenir");});Add(()=>Click("✕"));
            Add(()=>{Require(GameState.Current.chapterTwo.rewards.Count==4&&GameState.Current.chapterTwo.quests.Count(p=>p.completed)==3,"Market reward counts incorrect");Require(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1&&UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"Duplicate gameplay framework");File.WriteAllText(Dir+"/result.txt","PASS: real Canvas joystick navigated marketplace physics routes; three distinct book covers; wrong/correct manuscript and both edition checks; partial evidence/order/photo selection scene reloads; explicit price consent/decline and original newspaper; three idempotent completed cases. Exact-APK native acceptance remains separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);Scenario();}if(goal){Walk();return;}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.75f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
