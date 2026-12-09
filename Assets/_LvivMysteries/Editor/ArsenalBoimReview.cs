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
    [InitializeOnLoad] public static class ArsenalBoimReview
    {
        const string Key="ArsenalBoimReview",Dir="Builds/QA/mission-final-audit-13/arsenal-boim-playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<Action> steps;static WorldAction goal;static List<Vector3> path;static int at;static VirtualStick stick;static int routeCount;
        static ChapterTwoQuestService Quest=>new(GameState.Current);
        static ArsenalBoimReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;goal=null;routeCount=0;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            try{Application.runInBackground=true;Directory.CreateDirectory(Dir);ChapterTwoQuestCatalog.Validate();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-scientists-potocki-09/scientists-potocki-emulator/final-save.json"));GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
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
        static void Move(string id){goal=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId==id);path=game.sceneKind==SceneKind.ScientistsHall?ScientistsRoute(goal):Route(goal);at=0;stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));deadline=EditorApplication.timeSinceStartup+80;routeCount++;File.WriteAllText(Dir+"/route-"+routeCount+".json",JsonUtility.ToJson(new RouteRecord{points=path.Select(p=>new DistrictPoint{x=p.x,y=p.y,z=p.z}).ToArray()}));}
        [Serializable] class RouteRecord{public DistrictPoint[] points;}
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=42,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static List<Vector3> Route(WorldAction target)
        {
            var center=Vector3.zero;var all=UnityEngine.Object.FindObjectsByType<WorldAction>();var cache=new Dictionary<Vector2Int,bool>();
            bool Free(Vector2Int p){if(cache.TryGetValue(p,out bool value))return value;var pos=new Vector3(p.x,0,p.y);bool outside=!SpawnPoints.InBounds(game.sceneKind.ToString(),pos.x,pos.z);if(outside)return false;bool free=!Physics.OverlapCapsule(pos+Vector3.up*.9f,pos+Vector3.up*1.8f,.6f,~0,QueryTriggerInteraction.Ignore).Any(c=>c.enabled&&c is not CharacterController);cache[p]=free;return free;}
            bool IsGoal(Vector2Int p){var pos=new Vector3(p.x,0,p.y);float d=Vector3.Distance(pos,target.transform.position);return d<target.range-.8f&&!all.Any(a=>a!=target&&Vector3.Distance(pos,a.transform.position)<Mathf.Min(a.range,d+.7f));}
            var start=new Vector2Int(Mathf.RoundToInt(game.player.transform.position.x),Mathf.RoundToInt(game.player.transform.position.z));var open=new List<Vector2Int>{start};var cost=new Dictionary<Vector2Int,float>{{start,0}};var came=new Dictionary<Vector2Int,Vector2Int>();var neighbors=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            int visited=0;while(open.Count>0&&visited++<15000){int best=0;float score=float.MaxValue;for(int i=0;i<open.Count;i++){var p=open[i];float f=cost[p]+Vector2.Distance(p,new Vector2(target.transform.position.x,target.transform.position.z));if(f<score){score=f;best=i;}}var node=open[best];open.RemoveAt(best);if(IsGoal(node)){var result=new List<Vector3>();for(var p=node;;p=came[p]){result.Add(new Vector3(p.x,.075f,p.y));if(p==start)break;}result.Reverse();return result;}
                foreach(var delta in neighbors){var p=node+delta;if(!Free(p))continue;float c=cost[node]+1;if(cost.TryGetValue(p,out float old)&&old<=c)continue;cost[p]=c;came[p]=node;if(!open.Contains(p))open.Add(p);}}
            throw new Exception("No real physics route to market target "+target.stableId+" from "+start);
        }
        static void Walk()
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Scientists/Potocki joystick blocked en route to "+goal.stableId+" at "+game.player.transform.position);
            if(game.CurrentAction==goal&&Vector3.Distance(game.player.transform.position,goal.transform.position)<goal.range-.3f){stick.OnPointerUp(Pointer(Vector2.zero));goal=null;next=EditorApplication.timeSinceStartup+.5f;return;}
            if(at>=path.Count)throw new Exception("Scientists/Potocki route ended without correct context");var delta=path[at]-game.player.transform.position;delta.y=0;if(delta.magnitude<(at==path.Count-1?.12f:.45f)){at++;return;}delta.Normalize();var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,forward))));
        }
        static List<Vector3> ScientistsRoute(WorldAction target)
        {
            var p=game.player.transform.position;var dest=target.transform.position;var result=new List<Vector3>();
            bool upstairs=dest.y>1,upper=dest.y>3.5f;
            if(p.y>3.5f&&!upper){result.Add(new Vector3(9.3f,4.6f,3.1f));result.Add(new Vector3(0,2.1f,3.1f));}
            else if(p.y<1&&upstairs){result.Add(new Vector3(0,0,-6));result.Add(new Vector3(0,2.1f,3.1f));}
            if(upper)
            {
                if(p.y<3.5f){result.Add(new Vector3(0,2.1f,3.1f));result.Add(new Vector3(9.3f,4.6f,3.1f));}
                result.Add(new Vector3(10.1f,4.6f,4.8f));return result;
            }
            if(upstairs){result.Add(dest);return result;}
            if(p.y>1)result.Add(new Vector3(0,0,-6));
            // Ground destinations are west of the stairs or beside the southern exit.
            if(dest.x< -4){result.Add(new Vector3(-6,0,-5));result.Add(dest);}else result.Add(dest);
            return result;
        }
        static string CaseId(string title)=>title=="Останній вартовий Арсеналу"?"ARSENAL_WALLS":"BOIM_SYMBOLS";
        static void OpenCase(string title,bool open=true)
        {
            game.ui.ShowChapterTwoCases();while(Buttons().Any(b=>b.name=="НАЗАД"))Click("НАЗАД");for(int i=0;i<10;i++){if(Buttons().Any(b=>b.name.Contains(title))){Contains(title);if(open)Click(Quest.Done(CaseId(title))?"ОГЛЯНУТИ РЕЗУЛЬТАТ":"ВІДКРИТИ ЗАГАДКУ");return;}Click("ДАЛІ");}throw new Exception("Case missing "+title);
        }
        static void Jump(string id)
        {
            string title=ChapterTwoMap.Place(id).title;Click("МАПА");for(int i=0;i<10;i++){if(Buttons().Any(b=>b.name.Contains(title))){Contains(title);Click("ПЕРЕЙТИ СЮДИ");next=EditorApplication.timeSinceStartup+7;return;}Click("›");}throw new Exception("Map place missing "+id);
        }
        static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static ArsenalBoardGraphic Board=>UnityEngine.Object.FindAnyObjectByType<ArsenalBoardGraphic>();
        static PointerEventData GridPointer(ArsenalBoardGraphic board,float x,float z)=>new(EventSystem.current){pointerId=41,position=RectTransformUtility.WorldToScreenPoint(null,board.rectTransform.TransformPoint(board.CellPoint(x,z)))};
        static void Place(int piece,float x,float z){Contains((piece+1)+" · "+ArsenalBoimEvidence.Data.pieces[piece].name);var b=Board;ExecuteEvents.Execute(b.gameObject,GridPointer(b,x,z),ExecuteEvents.pointerClickHandler);}
        static void Drag(float fromX,float fromZ,float toX,float toZ)
        {
            var b=Board;ExecuteEvents.Execute(b.gameObject,GridPointer(b,fromX,fromZ),ExecuteEvents.beginDragHandler);ExecuteEvents.Execute(b.gameObject,GridPointer(b,toX,toZ),ExecuteEvents.dragHandler);ExecuteEvents.Execute(b.gameObject,GridPointer(b,toX,toZ),ExecuteEvents.endDragHandler);
        }
        static void AssertModel(int index)
        {
            var pose=Quest.WallPose(index);var piece=UnityEngine.Object.FindAnyObjectByType<ArsenalBoardVisual>().pieces[index];Require(pose.placed&&Mathf.Abs(piece.localPosition.x-(pose.x-6)*.2f)<.02f&&Mathf.Abs(piece.localPosition.z-(pose.z-4)*.14f)<.02f&&Mathf.Abs(Mathf.DeltaAngle(piece.localEulerAngles.y,-pose.rotation))<.1f,"World tabletop failed to restore partial pose "+index);Require(piece.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"Moving model was incorrectly absorbed/hidden by static batching");
        }
        static void AssertGridLayout()
        {
            var labels=UnityEngine.Object.FindObjectsByType<Text>().Where(t=>t.transform.parent&&t.transform.parent.name.StartsWith("Visible grid coordinate ",StringComparison.Ordinal)).ToArray();Require(labels.Length==17&&labels.All(t=>t.textInfo.characterInfo.Take(t.textInfo.characterCount).Any(c=>c.isVisible)&&!t.isTextOverflowing),"Grid coordinates or five anchor labels are invisible/clipped");var help=UnityEngine.Object.FindObjectsByType<Text>().Single(t=>t.text.Contains("90")&&t.text.Contains("Обери"));Require(!help.isTextOverflowing,"Board help sentence is clipped");
        }
        static void MatchRow(int row,int feature){Contains("МАЛЮНОК "+(row+1));Contains(ArsenalBoimEvidence.Data.features[feature].name);}
        static void Scenario()
        {
            steps=new();Add(()=>{Require(GameState.Current.chapterTwo.quests.Count(q=>q.completed)==19&&GameState.Current.chapterTwo.rewards.Count==23,"Expected legitimate19case fixture");});Add(()=>Jump("LV_ARSENAL"));Add(()=>Move("exit.LV_ARSENAL"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>Move("entry.LV_ARSENAL"));Add(()=>Shot("arsenal-public-frontage-and-portal"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.ArsenalExhibit,"Arsenal entry failed");Shot("detailed-hall-and-original-teaching-stands");});Add(()=>OpenCase("Останній вартовий Арсеналу"));Add(()=>{Require(!Board.editable&&Quest.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==0,"Remote board acquired physical clues");Shot("guide-model-five-physical-cards-required");});Add(()=>Click("✕"));Add(()=>Move("map.arsenal.guide"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-andriy-teaching-brief-and-context"));Add(()=>Click("✕"));Add(()=>Move("map.arsenal.plan"));Add(()=>Click("Оглянути"));Add(()=>Shot("inspected-board-still-requires-five-cards"));Add(()=>Click("✕"));
            foreach(int i in new[]{0,3,2,1,4})
            {
                int index=i;string id=i==3?"map.arsenal.relief":"map.arsenal.piece."+i;Add(()=>Move(id));Add(()=>Click("Оглянути"));Add(()=>Shot("original-wall-piece-card-"+index));Add(()=>Click("✕"));if(i==0){Add(()=>Click("Оглянути"));Add(()=>{Require(Quest.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==1,"Repeated wall card counted twice");});Add(()=>Click("✕"));}
            }
            Add(()=>OpenCase("Останній вартовий Арсеналу"));Add(()=>{AssertGridLayout();Shot("native-wall-grid-and-large-controls");});for(int i=0;i<3;i++)Add(()=>Click("↓"));Add(()=>{Require(Quest.WallPose(0).x==6&&Quest.WallPose(0).z==1,"Large arrows did not place gate");Shot("gate-placed-with-large-dpad");});Add(()=>Place(1,10.7f,3.3f));Add(()=>Click("+90°"));Add(()=>Wait(.3f));Add(()=>{Require(Quest.WallPose(1).x==10&&Quest.WallPose(1).z==4&&Quest.WallPose(1).rotation==90,"One-cell native snapping or rotation failed");AssertModel(0);AssertModel(1);Shot("partial-placements-and-tabletop-model");});Add(Reload);Add(()=>{AssertModel(0);AssertModel(1);Require(Quest.WallPose(1).rotation==90,"Partial rotation lost");});Add(()=>OpenCase("Останній вартовий Арсеналу"));Add(()=>Shot("two-piece-arrangement-restored"));foreach(int i in new[]{2,3,4}){int index=i;Add(()=>{var d=ArsenalBoimEvidence.Data.pieces[index];Place(index,d.x,d.z);});}Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("ARSENAL_WALL_PLAN"),"Wrong orientations rewarded");Shot("five-positions-wrong-rotations-safe-retry");});Add(Reload);Add(()=>OpenCase("Останній вартовий Арсеналу"));Add(()=>Shot("five-partial-pieces-restored-without-reward"));for(int i=0;i<3;i++){Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("arsenal-hint-"+Quest.Progress("ARSENAL_WALLS").hints));Add(()=>Click("ПОВЕРНУТИСЯ"));}Add(()=>Click("СКИНУТИ"));Add(()=>{Require(Enumerable.Range(0,5).All(i=>!Quest.WallPose(i).placed)&&Quest.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==5,"Reset lost acquired pieces or left placement");Place(0,2,2);});Add(()=>Drag(2,2,6.75f,1.75f));Add(()=>{Require(Quest.WallPose(0).x==6&&Quest.WallPose(0).z==1,"Actual drag did not snap within one cell");Shot("actual-pointer-drag-and-snap");});
            foreach(int i in new[]{1,2,3,4}){int index=i;Add(()=>{var d=ArsenalBoimEvidence.Data.pieces[index];Place(index,d.x,d.z);});for(int t=0;t<ArsenalBoimEvidence.Data.pieces[i].rotation/90;t++)Add(()=>Click("+90°"));}
            Add(()=>Shot("five-authored-positions-and-rotations"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Done("ARSENAL_WALLS")&&GameState.Current.chapterTwo.rewards.Count==24,"Arsenal not completed exactly once");Shot("wall-plan-case-completed");});Add(Reload);Add(()=>{for(int i=0;i<5;i++)AssertModel(i);Shot("solved-tabletop-model-restored-in-room");});Add(()=>OpenCase("Останній вартовий Арсеналу"));Add(()=>Shot("completed-native-wall-diagram-restored"));Add(()=>Click("✕"));Add(()=>Move("exit.LV_ARSENAL"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.OldTown,"Arsenal matching street return failed");Shot("arsenal-matching-street-return");});Add(()=>Jump("LV_BOIM"));Add(()=>OpenCase("Послання в камені"));Add(()=>{Require(Quest.DistinctTargets("BOIM_INSPECT_3_FEATURES")==0&&!Buttons().Any(b=>b.name=="ПЕРЕВІРИТИ"),"Remote notebook acquired architectural features");Shot("three-ground-features-and-context-required");});Add(()=>Click("✕"));Add(()=>Move("map.boim.portal"));Add(()=>Click("Оглянути"));Add(()=>Shot("sourced-history-separated-from-fictional-notebook"));Add(()=>Click("ОГЛЯНУТИ СПОРУДУ"));Add(()=>Wait(2));Add(()=>Shot("boim-original-facade-landmark-view-preserved"));Add(()=>Click("ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ"));
            foreach(int i in new[]{0,2}){int index=i;Add(()=>Move(ArsenalBoimEvidence.Data.features[index].target));Add(()=>{Require(game.player.transform.position.y<.25f,"Facade clue required leaving ground");});Add(()=>Click("Оглянути"));Add(()=>Shot("ground-feature-and-original-study-"+index));Add(()=>Click("✕"));if(i==0){Add(()=>Click("Оглянути"));Add(()=>{Require(Quest.DistinctTargets("BOIM_INSPECT_3_FEATURES")==1,"Repeated facade feature counted twice");});Add(()=>Click("✕"));}}
            Add(Reload);Add(()=>{Require(Quest.DistinctTargets("BOIM_INSPECT_3_FEATURES")==2&&!Quest.Ready("BOIM_MATCH_SYMBOLS"),"Partial two-feature evidence lost");});Add(()=>Move("map.boim.reliefs"));Add(()=>Click("Оглянути"));Add(()=>Shot("third-ground-foliage-feature"));Add(()=>Click("ЗІСТАВИТИ"));Add(()=>MatchRow(0,0));Add(()=>MatchRow(1,1));Add(()=>MatchRow(2,2));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("BOIM_ARCHITECTURE_ENTRY"),"Wrong architectural match rewarded");Shot("wrong-architectural-match-preserves-evidence");});Add(Reload);Add(()=>OpenCase("Послання в камені"));Add(()=>{Require(Quest.Puzzle("BOIM_MATCH_SYMBOLS").values.SequenceEqual(new[]{"feature.columns","feature.foliage","feature.lantern"}),"Partial architectural match lost");Shot("partial-notebook-match-restored");});for(int i=0;i<3;i++){Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("boim-hint-"+Quest.Progress("BOIM_SYMBOLS").hints));Add(()=>Click("ПОВЕРНУТИСЯ"));}Add(()=>Click("СКИНУТИ"));Add(()=>MatchRow(0,2));Add(()=>MatchRow(1,0));Add(()=>MatchRow(2,1));Add(()=>Shot("authored-silhouettes-matched-without-color-dependence"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Done("BOIM_SYMBOLS")&&GameState.Current.chapterTwo.quests.Count(q=>q.completed)==21&&GameState.Current.chapterTwo.rewards.Count==25,"Expected21cases/25unique rewards");Shot("architectural-journal-entry-completed");});Add(Reload);Add(()=>OpenCase("Послання в камені"));Add(()=>Shot("completed-architectural-inspection-restored"));Add(()=>Click("✕"));
            Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS:actual Canvas/joystick Arsenal public entry/return,guide/model/five distinct physical pieces,large D-pad,tap/quarter-turns,real pointer drag within1cell,sparse/wrong/reset/three hints/partial and solved reload,actual tabletop models restore and remain rendered;Boim ground-only three distinct facade features,sourced history separate from fictional studies,existing landmark overview/return preserved,wrong/partial/hints/reset,authored shape matching/completed journal;21cumulative cases/25unique rewards.Native exactAPK acceptance pending.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"PlayMode fixture missing");game.Continue();Scenario();}if(goal){Walk();return;}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.8f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
