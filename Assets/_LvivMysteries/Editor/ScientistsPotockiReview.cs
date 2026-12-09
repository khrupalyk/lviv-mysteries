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
    [InitializeOnLoad] public static class ScientistsPotockiReview
    {
        const string Key="ScientistsPotockiReview",Dir="Builds/QA/mission-final-audit-13/scientists-potocki-playmode";
        static GameRoot game;static bool begun;static double next,deadline;static Queue<Action> steps;static WorldAction goal;static List<Vector3> path;static int at;static VirtualStick stick;static int routeCount;
        static ChapterTwoQuestService Quest=>new(GameState.Current);
        static ScientistsPotockiReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=false;goal=null;routeCount=0;next=EditorApplication.timeSinceStartup+7;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run()
        {
            try{Application.runInBackground=true;Directory.CreateDirectory(Dir);ChapterTwoQuestCatalog.Validate();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/mission-mytna-forum-08/mytna-chocolate-forum-emulator/final-save.json"));GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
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
        static string CaseId(string title)=>title=="Сходи аристократів"?"SCIENTISTS_WITNESS":"POTOCKI_PROVENANCE";
        static void OpenCase(string title,bool open=true)
        {
            game.ui.ShowChapterTwoCases();while(Buttons().Any(b=>b.name=="НАЗАД"))Click("НАЗАД");for(int i=0;i<10;i++){if(Buttons().Any(b=>b.name.Contains(title))){Contains(title);if(open)Click(Quest.Done(CaseId(title))?"ОГЛЯНУТИ РЕЗУЛЬТАТ":"ВІДКРИТИ ЗАГАДКУ");return;}Click("ДАЛІ");}throw new Exception("Case missing "+title);
        }
        static void Jump(string id)
        {
            string title=ChapterTwoMap.Place(id).title;Click("МАПА");for(int i=0;i<10;i++){if(Buttons().Any(b=>b.name.Contains(title))){Contains(title);Click("ПЕРЕЙТИ СЮДИ");next=EditorApplication.timeSinceStartup+7;return;}Click("›");}throw new Exception("Map place missing "+id);
        }
        static void Wait(float seconds)=>next=EditorApplication.timeSinceStartup+seconds;
        static void Scenario()
        {
            steps=new();
            Add(()=>{Require(GameState.Current.chapterTwo.quests.Count(q=>q.completed)==17&&GameState.Current.chapterTwo.rewards.Count==21,"Expected legitimate17case starting fixture");OpenCase("Сходи аристократів",false);});Add(()=>Click("ПОКАЗАТИ МІСЦЕ"));Add(()=>{Require(GameState.Current.mapArea=="WesternCenter","Case destination did not select source registry area");Shot("source-area-selected-by-case-map");});Add(()=>Click("✕"));Add(()=>Jump("LV_SCIENTISTS"));Add(()=>Move("exit.LV_SCIENTISTS"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>Move("entry.LV_SCIENTISTS"));Add(()=>Shot("scientists-frontage-approach"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.ScientistsHall,"Scientists entry failed");Shot("carved-hall-walking-view");});
            Add(()=>OpenCase("Сходи аристократів"));Add(()=>{Require(!Buttons().Any(b=>b.name=="РАКУРС →")&&Quest.DistinctTargets("SCIENTISTS_TALK_3")==0,"Remote notebook acquired physical evidence");Shot("physical-testimonies-and-mirror-required");});Add(()=>Click("✕"));Add(()=>Move("map.scientists.host"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-lidiya-testimony"));Add(()=>Click("✕"));Add(()=>Click("Оглянути"));Add(()=>{Require(Quest.DistinctTargets("SCIENTISTS_TALK_3")==1,"Repeated host counted twice");});Add(()=>Click("✕"));Add(()=>Move("map.scientists.mirror"));Add(()=>Click("Оглянути"));Add(()=>Shot("mirror-inspected-still-needs-upper-testimonies"));Add(()=>Click("✕"));Add(()=>Move("map.scientists.witness.1"));Add(()=>{Require(game.player.transform.position.y>2,"Landing witness reached without climbing first flight");Shot("actual-first-flight-landing-witness");});Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-myroslav-testimony"));Add(()=>Click("✕"));Add(Reload);Add(()=>{Require(Quest.DistinctTargets("SCIENTISTS_TALK_3")==2&&game.player.transform.position.y>2,"Landing height or two testimonies lost after reload");Shot("two-testimonies-and-landing-height-restored");});Add(()=>Move("map.scientists.witness.2"));Add(()=>{Require(game.player.transform.position.y>4.4f,"Upper witness reached without climbing second flight");Shot("actual-second-flight-upper-gallery-witness");});Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-danylo-testimony"));Add(()=>Click("ОГЛЯДОВА СХЕМА"));Add(()=>Shot("native-paper-marker-perspective-zero"));Add(()=>Click("РАКУРС →"));Add(()=>Wait(.3f));Add(()=>Shot("native-perspective-quarter-turn"));Add(()=>Click("РАКУРС →"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("SCIENTISTS_REFLECTION_CLUE"),"Wrong perspective rewarded");Shot("wrong-perspective-preserves-testimonies");});Add(Reload);Add(()=>OpenCase("Сходи аристократів"));Add(()=>{Require(Quest.Puzzle("SCIENTISTS_ALIGN_PERSPECTIVE").values.SequenceEqual(new[]{"180"})&&game.player.transform.position.y>4.4f,"Partial perspective or upper height lost");Shot("partial-perspective-and-upper-gallery-restored");});
            for(int i=0;i<3;i++){Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("scientists-hint-"+Quest.Progress("SCIENTISTS_WITNESS").hints));Add(()=>Click("ПОВЕРНУТИСЯ"));}
            Add(()=>Click("СКИНУТИ"));Add(()=>Click("РАКУРС ←"));Add(()=>Shot("native-perspective-left-wrap"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("SCIENTISTS_REFLECTION_CLUE")&&Quest.DistinctTargets("SCIENTISTS_TALK_3")==3,"Wrong wrap lost evidence or granted reward");});Add(()=>Click("РАКУРС →"));Add(()=>Click("РАКУРС →"));Add(()=>Shot("all-three-marker-relationships-aligned"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Done("SCIENTISTS_WITNESS")&&GameState.Current.chapterTwo.rewards.Count==22,"Scientists not completed exactly once");Require(Quaternion.Angle(game.worldCamera.transform.rotation,Quaternion.Euler(38,45,0))<.1f,"Inspection moved walking camera");Shot("scientists-completed-inspection");});Add(Reload);Add(()=>OpenCase("Сходи аристократів"));Add(()=>Shot("scientists-completed-inspection-restored"));Add(()=>Click("✕"));Add(()=>Move("exit."+ChapterTwoMap.ForScene(game.sceneKind.ToString()).id));Add(()=>{Require(game.player.transform.position.y<.25f,"Did not descend both stair flights");Shot("descended-both-flights-exit");});Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.WesternCenter,"Scientists matching exterior return failed");Shot("scientists-matching-public-return");});
            Add(()=>Jump("LV_POTOCKI"));Add(()=>Move("exit.LV_POTOCKI"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>Move("entry.LV_POTOCKI"));Add(()=>Shot("palace-frontage-approach"));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.PotockiGallery,"Palace gallery entry failed");Shot("original-gallery-and-three-catalog-stands");});Add(()=>OpenCase("Картина без підпису"));Add(()=>{Require(Quest.DistinctTargets("POTOCKI_INSPECT_CATALOGS")==0&&!Buttons().Any(b=>b.name=="ПЕРЕВІРИТИ"),"Remote notebook acquired catalog evidence");Shot("physical-curator-painting-catalogs-required");});Add(()=>Click("✕"));
            Add(()=>Move("map.potocki.art.0"));Add(()=>Click("Оглянути"));Add(()=>Shot("original-game-painting-and-native-brush-study"));Add(()=>Click("✕"));Add(()=>Move("map.potocki.catalog.0"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-catalog-round-dabs"));Add(()=>Click("✕"));Add(()=>Click("Оглянути"));Add(()=>{Require(Quest.DistinctTargets("POTOCKI_INSPECT_CATALOGS")==1,"Repeated catalog counted twice");});Add(()=>Click("✕"));Add(()=>Move("map.potocki.catalog.2"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-catalog-curved-strokes"));Add(()=>Click("✕"));Add(Reload);Add(()=>{Require(Quest.DistinctTargets("POTOCKI_INSPECT_CATALOGS")==2&&Quest.Recorded("POTOCKI_INSPECT_PAINTING"),"Two catalogs/painting lost");});Add(()=>OpenCase("Картина без підпису"));Add(()=>Shot("partial-catalogs-restored-still-locked"));Add(()=>Click("✕"));Add(()=>Move("map.potocki.curator"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-curator-provenance-brief"));Add(()=>Click("✕"));Add(()=>Move("map.potocki.catalog.1"));Add(()=>Click("Оглянути"));Add(()=>Shot("fictional-catalog-diagonal-brushwork"));Add(()=>Click("ЗІСТАВИТИ"));Add(()=>Contains("Марта Ясна"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(!Quest.Has("POTOCKI_PROVENANCE_ENTRY"),"Wrong provenance rewarded");Shot("wrong-provenance-preserves-three-catalogs");});Add(Reload);Add(()=>OpenCase("Картина без підпису"));Add(()=>{Require(Quest.Puzzle("POTOCKI_MATCH_ARTIST").values.SequenceEqual(new[]{"artist.marta"}),"Partial artist choice lost");Shot("partial-artist-choice-restored");});
            for(int i=0;i<3;i++){Add(()=>Click("ПІДКАЗКА"));Add(()=>Shot("potocki-hint-"+Quest.Progress("POTOCKI_PROVENANCE").hints));Add(()=>Click("ПОВЕРНУТИСЯ"));}
            Add(()=>Click("СКИНУТИ"));Add(()=>Contains("Орина Листова"));Add(()=>Shot("authored-matching-number-and-brushwork-selected"));Add(()=>Click("ПЕРЕВІРИТИ"));Add(()=>{Require(Quest.Done("POTOCKI_PROVENANCE")&&GameState.Current.chapterTwo.rewards.Count==23&&GameState.Current.chapterTwo.quests.Count(q=>q.completed)==19,"Expected19completed cases/23unique rewards");Shot("fictional-provenance-completed");});Add(Reload);Add(()=>OpenCase("Картина без підпису"));Add(()=>Shot("completed-provenance-restored"));Add(()=>Click("КАРТИНА"));Add(()=>Shot("completed-original-painting-inspection"));Add(()=>Click("✕"));Add(()=>Move("exit."+ChapterTwoMap.ForScene(game.sceneKind.ToString()).id));Add(()=>Click("Оглянути"));Add(()=>Wait(7));Add(()=>{Require(game.sceneKind==SceneKind.WesternCenter,"Palace matching exterior return failed");Shot("palace-matching-public-return");});
            Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS:actual Canvas/joystick travel from legitimate17case fixture;case map selects sourced WesternCenter area;three distinct fictional Scientists testimonies on ground,landing and gallery;both real flights climbed/descended;mirror gate,all four native diagram stops,wrong/reset/three hints,partial and completed save reload with height;fixed walking camera preserved;Potocki three distinct physical catalog stands,original painting/native brushwork study,curator,wrong/partial/reset/three hints/authored artist;completed inspection and both matching exterior returns;19cumulative cases/23unique rewards.Native exactAPK acceptance pending.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            try{game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;if(!begun){begun=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"PlayMode fixture missing");game.Continue();Scenario();}if(goal){Walk();return;}if(steps.Count==0)return;next=EditorApplication.timeSinceStartup+.8f;steps.Dequeue()();}catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
