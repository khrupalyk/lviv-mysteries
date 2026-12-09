using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace LvivMysteries.Editor
{
    // Editor-only normal-control acceptance: Canvas joystick, interaction button and puzzle button events.
    // Never grants clues, writes production saves, teleports, or ships in the Android player.
    [InitializeOnLoad] public static class ChapterPlayReview
    {
        const string KeyName="LvivChapterPlayReview";
        static string Folder=>SessionState.GetString(KeyName+"Folder","Builds/QA/v0.3/playmode");
        public static void RegressionV04(){SessionState.SetString(KeyName+"Folder","Builds/QA/v0.4/chapter-regression");Run();}
        [Serializable] class Step {public string kind,value;public float seconds;public Step(string kind,string value="",float seconds=.4f){this.kind=kind;this.value=value;this.seconds=seconds;}}
        static List<Step> steps;static int index;static double started,next;static Keyboard keyboard;static List<Vector3> path;static int waypoint;static WorldAction action;static bool pressed;static readonly List<string> log=new();
        static ChapterPlayReview(){EditorApplication.playModeStateChanged+=Mode;}
        public static void Gallery(){SessionState.SetBool(KeyName+"Gallery",true);SessionState.SetString(KeyName+"Resume","BOOK_COMPLETE");Run();}
        public static void ResumeM01(){SessionState.SetString(KeyName+"Resume","Q01_FOUNTAIN_SEQUENCE_SOLVED");Run();}
        public static void ResumeM02(){SessionState.SetString(KeyName+"Resume","COFFEE_CASE_COMPLETE");Run();}
        public static void ResumeM03(){SessionState.SetString(KeyName+"Resume","PAGE_03");Run();}
        public static void ResumeM04(){SessionState.SetString(KeyName+"Resume","PAGE_04");Run();}
        public static void ResumeFinal(){SessionState.SetString(KeyName+"Resume","BOOK_COMPLETE");Run();}
        public static void Run()
        {
            ChapterBuild.Prepare();Directory.CreateDirectory(Folder);SessionState.SetBool(KeyName,true);
            EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);
            var view=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));view.position=new Rect(20,40,1600,950);view.Show();view.Focus();EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(KeyName,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                GameState.TestDirectory=Path.GetFullPath(Folder+"/saves");Directory.CreateDirectory(GameState.TestDirectory);
                string resume=SessionState.GetString(KeyName+"Resume","");
                if(resume==""){foreach(var file in Directory.GetFiles(GameState.TestDirectory,"*.json*"))File.Delete(file);GameState.Current=null;}
                else {GameState.Current=GameState.Decode(File.ReadAllText(Folder+"/save-"+resume+".json"));GameState.Save();SceneManager.LoadScene(GameState.Current.scene);log.Add("RESUME existing earned save "+resume);}
                keyboard=InputSystem.AddDevice<Keyboard>("Chapter QA Keyboard");bool gallery=SessionState.GetBool(KeyName+"Gallery",false);SessionState.SetBool(KeyName+"Gallery",false);
                steps=gallery?new List<Step>{new("scene","Pharmacy",3),new("capture","final-pharmacy",1),new("scene","GasLamp",3),new("capture","final-gaslamp",1),new("scene","DragonArchive",3),new("capture","final-archive",1)}:Script();index=gallery?0:resume==""?0:steps.FindIndex(s=>s.kind=="restart"&&s.value==resume)+1;SessionState.SetString(KeyName+"Resume","");started=next=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;
                Application.logMessageReceived+=OnLog;
            }
        }
        static void OnLog(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Fail(message+"\n"+stack);}
        static List<Step> Script()
        {
            var s=new List<Step>();void B(string text)=>s.Add(new("button",text));void C(string name)=>s.Add(new("capture",name,1));void A(string id){s.Add(new("go",id));if(id.StartsWith("F_")||id.StartsWith("town.")||id=="FORMER_SITE")s.Add(new("capture","approach-"+id,1));s.Add(new("interact",id));}void X()=>B("✕");void W(float time)=>s.Add(new("wait","",time));
            B("НОВА ГРА");W(5);B("ДАЛІ");C("01-square-walking");A("town.overview");W(3);C("02-ratusha-overview");B("ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ");
            A("LEVKO");X();A("ORYSIA");X();
            foreach(var n in new[]{"Diana","Adonis","Amphitrite","Neptune"}){A("F_"+n);C("fountain-"+n);X();}
            B("НОТАТНИК");B("СПРАВИ ТА МАПА");B("○ 1 · Чотири фонтани");B("ПЕРЕВІРИТИ");C("m01-wrong");foreach(var n in new[]{"Діана","Нептун","Адоніс","Амфітріта"})B(n);B("ПЕРЕВІРИТИ");C("m01-complete");X();s.Add(new("restart","Q01_FOUNTAIN_SEQUENCE_SOLVED"));
            A("town.coffee");W(2);C("03-coffee-cafe");A("cafe.receipt");X();A("cafe.roaster");B("ПРОЯВИТИ ЧЕК");C("heat-wrong");for(int i=0;i<6;i++)B("+");B("ПРОЯВИТИ ЧЕК");W(1.5f);C("heat-revealed");X();A("cafe.stairs");W(2);C("04-coffee-mine");A("Coffee ledger");X();A("Coffee carts");B("ПЕРЕВІРИТИ");C("carts-wrong");
            foreach(var n in new[]{"Пагін","Жар","Чашка"}){B("Вагонетка: "+n);B("Плита "+(n=="Пагін"?1:n=="Жар"?2:3));}B("ПЕРЕВІРИТИ");X();A("Marta's note");X();A("mine.exit");W(1);A("cafe.exit");W(1);C("m02-complete");X();s.Add(new("restart","COFFEE_CASE_COMPLETE"));
            A("town.pharmacy");W(2);C("05-pharmacy");A("HALYNA");X();foreach(var id in new[]{"SIGN","REGISTER","MUSEUM_LABEL"}){A(id);X();}A("SECRET_CABINET");B("1735");C("pharmacy-wrong");B("1775");C("pharmacy-unlocked");X();A("SECRET_CABINET");C("m03-complete");X();s.Add(new("restart","PAGE_03"));A("pharmacy.exit");W(1);
            A("town.gaslamp");W(2);C("06-gaslamp");A("LAMP_KEEPER");X();A("HISTORY_PANEL");X();A("PROJECTION");B("ПРОЄКЦІЯ");C("projection-wrong");B("Лампа\n0° ↻");B("Дзеркало\n0° ↻");B("Дзеркало\n90° ↻");B("Трафарет\n0° ↻");B("Трафарет\n90° ↻");B("Трафарет\n180° ↻");B("ПРОЄКЦІЯ");C("m04-complete");X();C("gaslamp-restored-projection");s.Add(new("restart","PAGE_04"));A("gaslamp.exit");W(1);
            A("FORMER_SITE");X();A("DRAGON_KEEPER");X();foreach(var id in ChapterQuest.PhotoOrder){A("PHOTO_"+id);C("archive-illustration-"+id);X();}B("НОТАТНИК");B("СПРАВИ ТА МАПА");B("○ 5 · Архів міста");B("ПЕРЕВІРИТИ");foreach(var n in new[]{"Фасад","Дах","Сажотрус","Дракон"})B(n);B("ПЕРЕВІРИТИ");C("m05-photos");X();A("town.archive");W(2);C("07-dragon-archive");A("BOOK_ARCHIVE");C("08-chapter-ending");B("ПРОДОВЖИТИ ПРОГУЛЯНКУ");s.Add(new("restart","BOOK_COMPLETE"));A("archive.exit");W(2);B("НОТАТНИК");B("СПРАВИ ТА МАПА");B("МАПА РАЙОНУ");C("09-offline-map");File.WriteAllText(Folder.Contains("v0.4")?Folder+"/control-script.json":"Builds/QA/v0.3/control-script.json",JsonUtility.ToJson(new ScriptFile{steps=s.ToArray()},true));return s;
        }
        [Serializable] class ScriptFile {public Step[] steps;}
        static GameRoot Root=>UnityEngine.Object.FindAnyObjectByType<GameRoot>();
        static void SetKeys(params Key[] keys){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        static void MoveStick(Vector2 value)
        {
            var stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();if(stick==null)return;
            var e=new PointerEventData(EventSystem.current);
            if(value==Vector2.zero){ExecuteEvents.Execute(stick.gameObject,e,ExecuteEvents.pointerUpHandler);InputSystem.ResetDevice(keyboard);}
            else {e.position=RectTransformUtility.WorldToScreenPoint(null,stick.transform.TransformPoint(new Vector3(value.x*75,value.y*75,0)));ExecuteEvents.Execute(stick.gameObject,e,ExecuteEvents.pointerDownHandler);}
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
            try
            {
                if(index>=steps.Count){File.WriteAllLines(Folder+"/control-playthrough.txt",log);Debug.Log("CHAPTER_PLAYMODE_PASS "+index+" control steps");SessionState.SetBool(KeyName,false);EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;EditorApplication.Exit(0);return;}
                var step=steps[index];var root=Root;if(root==null)return;
                if(EditorApplication.timeSinceStartup-started>180)throw new Exception("Timed out "+step.kind+" "+step.value);
                if(step.kind=="go")
                {
                    if(action==null){action=UnityEngine.Object.FindObjectsByType<WorldAction>(FindObjectsSortMode.None).FirstOrDefault(a=>a.stableId==step.value||ChapterInteractionAdapter.Id(a)==step.value);if(action==null)throw new Exception("Missing action "+step.value);path=Route(root,action);waypoint=0;log.Add("ROUTE "+step.value+" waypoints="+path.Count);}
                    if(root.CurrentAction==action&&Vector3.Distance(root.player.transform.position,action.transform.position)<action.range-.35f){MoveStick(Vector2.zero);Finish(step);return;}
                    if(waypoint>=path.Count){MoveStick(Vector2.zero);throw new Exception("Route ended but target not nearest: "+step.value+" nearest="+root.CurrentAction?.stableId);}
                    var d=path[waypoint]-root.player.transform.position;d.y=0;if(d.magnitude<.4f){waypoint++;return;}
                    var forward=root.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=root.worldCamera.transform.right;right.y=0;right.Normalize();float x=Vector3.Dot(d.normalized,right),y=Vector3.Dot(d.normalized,forward);MoveStick(new Vector2(x,y));return;
                }
                if(step.kind=="interact")
                {MoveStick(Vector2.zero);if(root.CurrentAction==null||(ChapterInteractionAdapter.Id(root.CurrentAction)??root.CurrentAction.stableId)!=step.value)throw new Exception("Interaction focus changed before click "+step.value);
                    var interact=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.name=="Оглянути"&&b.IsInteractable());ExecuteEvents.Execute(interact.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);Finish(step);return;}
                if(step.kind=="button")
                {
                    var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.gameObject.activeInHierarchy&&b.name==step.value&&b.IsInteractable());
                    if(button==null){if(EditorApplication.timeSinceStartup-started<3)return;throw new Exception("Unavailable button "+step.value+". Active: "+string.Join(" | ",UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.IsInteractable()).Select(b=>b.name)));}
                    var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
                }
                if(step.kind=="capture"){
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder+"/"+step.value+".png"));
                    var prior=RenderTexture.active;var rt=root.worldCamera.targetTexture;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Folder+"/"+step.value+"-world-native.png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prior;
                }
                if(step.kind=="scene") {GameState.Current.scene=step.value;GameState.Current.spawnId=SpawnPoints.Entry(step.value);var spawn=SpawnPoints.Get(step.value,GameState.Current.spawnId);GameState.Current.x=spawn.x;GameState.Current.z=spawn.z;SceneManager.LoadScene(step.value);log.Add("VISUAL FIXTURE ONLY: previously earned chapter state, entrance spawn");}
                if(step.kind=="restart")
                {
                    root.SavePosition();string state=JsonUtility.ToJson(GameState.Current);File.WriteAllText(Folder+"/save-"+step.value+".json",state);GameState.Current=null;if(!GameState.Load()||!new ChapterQuest(GameState.Current).Has(step.value))throw new Exception("Reload lost "+step.value);SceneManager.LoadScene(GameState.Current.scene);
                }
                Finish(step);
            }
            catch(Exception e){Fail(e.ToString());}
        }
        static void Finish(Step s){log.Add("PASS "+index+" "+s.kind+" "+s.value);Debug.Log(log[^1]);index++;action=null;path=null;pressed=false;started=EditorApplication.timeSinceStartup;next=started+s.seconds;}
        static void Fail(string message){SessionState.SetBool(KeyName,false);EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;log.Add("FAIL "+message);Directory.CreateDirectory(Folder);File.WriteAllLines(Folder+"/control-playthrough.txt",log);Debug.LogError("CHAPTER_PLAYMODE_FAIL "+message);EditorApplication.Exit(1);}
        class Node:IComparable<Node>{public Vector2Int p;public float f;public int serial;public int CompareTo(Node b){int n=f.CompareTo(b.f);return n!=0?n:serial.CompareTo(b.serial);}}
        static List<Vector3> Route(GameRoot root,WorldAction target)
        {
            var start=Vector2Int.RoundToInt(new Vector2(root.player.transform.position.x,root.player.transform.position.z));var t=target.transform.position;var dest=new Vector2(t.x,t.z);var actions=UnityEngine.Object.FindObjectsByType<WorldAction>(FindObjectsSortMode.None);var free=new Dictionary<Vector2Int,bool>();
            root.player.enabled=false;
            try
            {
                bool Free(Vector2Int p){if(free.TryGetValue(p,out bool f))return f;bool bounds=SpawnPoints.InBounds(root.sceneKind.ToString(),p.x,p.y);var v=new Vector3(p.x,.05f,p.y);f=bounds&&!Physics.CheckCapsule(v+Vector3.up*.6f,v+Vector3.up*1.6f,.55f,~0,QueryTriggerInteraction.Ignore);free[p]=f;return f;}
                bool Goal(Vector2Int p){float d=Vector2.Distance(p,dest);if(d>target.range-.8f)return false;return !actions.Any(a=>a!=target&&a.kind!=ActionKind.Reward&&Vector2.Distance(p,new Vector2(a.transform.position.x,a.transform.position.z))<Mathf.Min(a.range,d+.9f));}
                var open=new SortedSet<Node>();int seq=0;open.Add(new Node{p=start,f=0,serial=seq++});var cost=new Dictionary<Vector2Int,float>{{start,0}};var previous=new Dictionary<Vector2Int,Vector2Int>();int visits=0;
                while(open.Count>0&&visits++<50000)
                {
                    var node=open.Min;open.Remove(node);var p=node.p;
                    if(Goal(p)){var list=new List<Vector3>();while(p!=start){list.Add(new Vector3(p.x,.05f,p.y));p=previous[p];}list.Reverse();return list;}
                    foreach(var offset in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){var n=p+offset;if(!Free(n))continue;float c=cost[p]+1;if(cost.TryGetValue(n,out var old)&&old<=c)continue;cost[n]=c;previous[n]=p;open.Add(new Node{p=n,f=c+Vector2.Distance(n,dest),serial=seq++});}
                }
                throw new Exception("No collision-safe route to "+target.stableId+" visited="+visits);
            }
            finally{root.player.enabled=true;}
        }
    }
}
