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
    [InitializeOnLoad] public static class CourtyardLionReview
    {
        const string Key="CourtyardLionReview",Dir="Builds/QA/mission-final-audit-13/courtyard-lion-playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<Action> steps;static WorldAction goal;static List<Vector3> path;static int at;static VirtualStick stick;static int routeCount;
        static ChapterTwoQuestService Quest=>new(GameState.Current);
        static CourtyardLionReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;goal=null;routeCount=0;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){try{Application.runInBackground=true;Directory.CreateDirectory(Dir);ChapterTwoQuestCatalog.Validate();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-opera-04/opera-note-recovery/final-save.json"));var state=GameState.Current;state.scene="ItalianCourtyard";state.spawnId="ch2.entry";state.x=0;state.y=.05f;state.z=-5.2f;state.positionHasHeight=true;state.trackChocolate=false;state.mapDestination="LV_ITALIAN_COURTYARD";GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/ItalianCourtyard.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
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
            bool Free(Vector2Int p){if(cache.TryGetValue(p,out bool value))return value;var pos=new Vector3(p.x,0,p.y);bool outside=game.sceneKind==SceneKind.ItalianCourtyard?(Mathf.Abs(pos.x)>11.25f||Mathf.Abs(pos.z)>9.25f):game.sceneKind==SceneKind.NaBambetli?(Mathf.Abs(pos.x)>7.25f||Mathf.Abs(pos.z)>6.25f):game.sceneKind==SceneKind.OperaPlaza?(pos.x< -649||pos.x> -171||pos.z<141||pos.z>569):(pos.x< -449||pos.x>499||pos.z< -339||pos.z>299);if(outside)return false;bool free=!Physics.OverlapCapsule(pos+Vector3.up*.9f,pos+Vector3.up*1.8f,.6f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.enabled&&c is not CharacterController);cache[p]=free;return free;}
            bool IsGoal(Vector2Int p){var pos=new Vector3(p.x,0,p.y);float d=Vector3.Distance(pos,target.transform.position);return d<target.range-.8f&&!all.Any(a=>a!=target&&Vector3.Distance(pos,a.transform.position)<Mathf.Min(a.range,d+.25f));}
            var start=new Vector2Int(Mathf.RoundToInt(game.player.transform.position.x),Mathf.RoundToInt(game.player.transform.position.z));var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};var came=new Dictionary<Vector2Int,Vector2Int>();var neighbors=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            int visited=0;while(open.Count>0&&visited++<15000){int best=0;float score=float.MaxValue;for(int i=0;i<open.Count;i++){var p=open[i];float f=cost[p]+Vector2.Distance(p,new Vector2(target.transform.position.x,target.transform.position.z));if(f<score){score=f;best=i;}}var node=open[best];open.RemoveAt(best);if(IsGoal(node)){var result=new List<Vector3>();for(var p=node;;p=came[p]){result.Add(new Vector3(p.x,.075f,p.y));if(p==start)break;}result.Reverse();return result;}
                foreach(var delta in neighbors){var p=node+delta;if(!Free(p))continue;float c=cost[node]+1;if(cost.TryGetValue(p,out float old)&&old<=c)continue;cost[p]=c;came[p]=node;if(!open.Contains(p))open.Add(p);}}
            throw new Exception("No real physics route to market target "+target.stableId+" from "+start);
        }
        static void Walk()
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Courtyard/lion joystick blocked en route to "+goal.stableId+" at "+game.player.transform.position);
            if(game.CurrentAction==goal&&Vector3.Distance(game.player.transform.position,goal.transform.position)<goal.range-.3f){stick.OnPointerUp(Pointer(Vector2.zero));goal=null;next=EditorApplication.timeSinceStartup+.5f;return;}
            if(at>=path.Count)throw new Exception("Courtyard/lion route ended without correct context");var delta=path[at]-game.player.transform.position;delta.y=0;if(delta.magnitude<.45f){at++;return;}delta.Normalize();var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,forward))));
        }
        static void OpenCase(string title)
        {
            game.ui.ShowChapterTwoCases();while(Buttons().Any(b=>b.name=="НАЗАД"))Click("НАЗАД");for(int i=0;i<5;i++){if(Buttons().Any(b=>b.name.Contains(title))){Contains(title);Click(Quest.Done(title=="Три арки"?"SIDE_COURTYARD_001":"SIDE_LIONS_001")?"ОГЛЯНУТИ РЕЗУЛЬТАТ":"ВІДКРИТИ ЗАГАДКУ");return;}Click("ДАЛІ");}throw new Exception("Case not found "+title);
        }
        static void DragOverlay(float delta)
        {
            var g=UnityEngine.Object.FindAnyObjectByType<CourtyardAlignmentGraphic>();Require(g!=null,"Overlay graphic missing");var rect=g.rectTransform;var center=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));float radius=Mathf.Min(rect.rect.width,rect.rect.height)*.25f*rect.lossyScale.x;var start=new PointerEventData(EventSystem.current){pointerId=71,position=center+Vector2.right*radius};ExecuteEvents.Execute(g.gameObject,start,ExecuteEvents.beginDragHandler);float a=delta*Mathf.Deg2Rad;var finish=new PointerEventData(EventSystem.current){pointerId=71,position=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius};ExecuteEvents.Execute(g.gameObject,finish,ExecuteEvents.dragHandler);ExecuteEvents.Execute(g.gameObject,finish,ExecuteEvents.endDragHandler);
        }
        static void Turn(int row){var b=Buttons().Where(b=>b.name=="+90°").OrderByDescending(b=>b.transform.position.y).ElementAt(row);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void PhotoJump(int index)
        {
            string[] names={"Лежачий лев дворика","Вартовий Ратуші","Книжковий лев","Різьблений медальйон","Мідний лев стенда"};OpenCase("Леви Львова");for(int i=0;i<index/2;i++)Click("ДАЛІ");Contains(names[index]);Require(!Buttons().Any(b=>b.name=="ЗБЕРЕГТИ ЗНІМОК"),"Album allowed remote capture");Click("МАПА МІСЦЯ");Click("ПЕРЕЙТИ СЮДИ");next=EditorApplication.timeSinceStartup+7;
        }
        static void Scenario()
        {
            steps=new();Add(()=>Shot("courtyard-three-level-arrival"));Add(()=>Move("map.courtyard"));Add(()=>Click("Оглянути"));Add(()=>Shot("three-layer-fictional-overlay"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("DISCOVERY_COURTYARD"),"Wrong overlay granted postcard");Shot("wrong-alignment-safe-retry");});Add(()=>DragOverlay(45));Add(()=>{Require(Quest.Puzzle("ARC_ALIGN_SHAPES",false)==null||Quest.Puzzle("ARC_ALIGN_SHAPES").values.Count==0,"Unsnapped drag persisted");Shot("drag-outside-snap-tolerance");});Add(()=>DragOverlay(90));Add(()=>{Require(Quest.Puzzle("ARC_ALIGN_SHAPES").values[0]=="90","Valid touch drag did not snap first layer");Shot("touch-quarter-snap");});Add(Reload);Add(()=>OpenCase("Три арки"));Add(()=>{Require(Quest.Puzzle("ARC_ALIGN_SHAPES").values.SequenceEqual(new[]{"90","",""}),"Partial overlay lost");Shot("partial-overlay-restored");});Add(()=>Click("ПІДКАЗКА"));Add(()=>Click("ПІДКАЗКА"));Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("third-hint-overlay"));Add(()=>Click("СКИНУТИ"));Add(()=>Turn(0));for(int i=0;i<2;i++)Add(()=>Turn(1));for(int i=0;i<3;i++)Add(()=>Turn(2));Add(()=>Shot("all-three-layers-aligned"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Recorded("ARC_ALIGN_SHAPES")&&!Quest.Has("DISCOVERY_COURTYARD"),"Alignment auto-granted postcard");Shot("postcard-awaiting-explicit-capture");});Add(Reload);Add(()=>OpenCase("Три арки"));Add(()=>Click("ЗБЕРЕГТИ ЛИСТІВКУ"));Add(()=>{Require(Quest.Has("DISCOVERY_COURTYARD"),"Postcard capture failed");Shot("original-postcard-completed");});Add(()=>Click("✕"));Add(()=>Move("LION_PHOTO_01"));Add(()=>Click("Оглянути"));Add(()=>{Require(!Quest.Recorded("LION_PHOTO_01"),"Physical inspection auto-captured lion");Shot("courtyard-lion-physical-inspection");});Add(()=>Click("ЗБЕРЕГТИ ЗНІМОК"));Add(()=>Shot("first-distinct-lion-captured"));Add(()=>Click("✕"));Add(Reload);Add(()=>{Require(Quest.Recorded("LION_PHOTO_01")&&!Quest.Recorded("LION_PHOTO_02"),"Partial collection lost or fabricated");});
            for(int index=1;index<5;index++){int i=index;Add(()=>PhotoJump(i));Add(()=>Move("LION_PHOTO_"+(i+1).ToString("00")));Add(()=>Shot("lion-"+(i+1)+"-walking"));Add(()=>Click("Оглянути"));Add(()=>Shot("lion-"+(i+1)+"-illustrated-inspection"));Add(()=>Click("ЗБЕРЕГТИ ЗНІМОК"));Add(()=>Shot("lion-"+(i+1)+"-captured"));Add(()=>Click("✕"));}
            Add(Reload);Add(()=>OpenCase("Леви Львова"));Add(()=>{Require(Quest.Done("SIDE_LIONS_001")&&Quest.Has("LION_BADGE")&&GameState.Current.chapterTwo.rewards.Count==14&&GameState.Current.chapterTwo.quests.Count(q=>q.completed)==10,"Expected ten completed cases and fourteen rewards");Shot("five-distinct-lions-badge-restored");});Add(()=>Click("ДАЛІ"));Add(()=>Shot("album-second-page"));Add(()=>Click("ДАЛІ"));Add(()=>Shot("album-final-page"));Add(()=>Click("✕"));Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS:actual Canvas joystick reached physical courtyard viewpoint and five distinct lion motifs across courtyard,OldTown,NaBambetli andOpera;wrong alignment,unsnapped/valid touch drag,partial overlay reload,hints/reset,separate postcard capture,explicit distinct lion captures,album map jumps,partial collection and completed badge reload;ten cases/fourteen rewards. Native exactAPK acceptance pending.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"PlayMode fixture missing");game.Continue();Scenario();}if(goal){Walk();return;}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.75f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
