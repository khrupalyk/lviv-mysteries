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
    [InitializeOnLoad] public static class ChocolatePlayReview
    {
        const string KeyName="LvivChocolatePlayReview";
        const string Folder="Builds/QA/v0.4/playmode";
        [Serializable] class Step {public string kind,value;public float seconds;public Step(string kind,string value="",float seconds=.4f){this.kind=kind;this.value=value;this.seconds=seconds;}}
        static Vector3 viewPosition;static Quaternion viewRotation;static float viewSize;static bool viewRemembered;
        static List<Step> steps;static int index;static double started,next;static Keyboard keyboard;static List<Vector3> path;static int waypoint;static WorldAction action;static bool pressed;static readonly List<string> log=new();
        static ChocolatePlayReview(){EditorApplication.playModeStateChanged+=Mode;}
        public static void PortalReview(){SessionState.SetBool(KeyName+"Portal",true);Gallery();}
        public static void BearingGallery(){SessionState.SetBool(KeyName+"Bearing",true);Gallery();}
        public static void Gallery(){SessionState.SetBool(KeyName+"Gallery",true);Run();}
        public static void Run()
        {
            ChocolateBuild.Prepare();Directory.CreateDirectory(Folder);SessionState.SetBool(KeyName,true);
            EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);
            var view=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));view.position=new Rect(20,40,1600,950);view.Show();view.Focus();EditorApplication.isPlaying=true;
        }
        static void Mode(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(KeyName,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                GameState.TestDirectory=Path.GetFullPath(Folder+"/saves");Directory.CreateDirectory(GameState.TestDirectory);
                bool gallery=SessionState.GetBool(KeyName+"Gallery",false);SessionState.SetBool(KeyName+"Gallery",false);
                GameState.Current=new SaveData{scene="OldTown",spawnId="town.chocolate",x=104,z=-74};GameState.Save();SceneManager.LoadScene("OldTown");
                keyboard=InputSystem.AddDevice<Keyboard>("Chocolate QA Keyboard");
                steps=gallery?new List<Step>{new("wait","",5),new("capture","CW-A01-street",1),new("go","CW_HERITAGE_KEY"),new("interact","CW_HERITAGE_KEY"),new("button","ОГЛЯНУТИ ФАСАД"),new("wait","",3),new("capture","CW-A02-facade",1),new("button","ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ"),new("interact","CW_HERITAGE_KEY"),new("button","ОГЛЯНУТИ КЛЮЧ"),new("wait","",3),new("capture","CW-A03-key",1),new("button","ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ"),new("go","town.chocolate"),new("interact","town.chocolate"),new("wait","",4),new("capture","CW-I01-shop",1),new("go","CW_SHOP_DISPLAY"),new("interact","CW_SHOP_DISPLAY"),new("button","ОГЛЯНУТИ ВІТРИНУ"),new("wait","",3),new("capture","CW-I03-display",1),new("button","ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ"),new("go","CW_STAIRCASE"),new("interact","CW_STAIRCASE"),new("button","ОГЛЯНУТИ СХОДИ"),new("wait","",3),new("capture","CW-I02-stairs",1),new("button","ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ")}:Script();
                if(gallery){void A(string id){steps.Add(new("go",id));steps.Add(new("interact",id));}void B(string name)=>steps.Add(new("button",name));void C(string name)=>steps.Add(new("capture",name,1));A("chocolate.shop.up");steps.Add(new("wait","",2));C("CW-workshop-final");A("CW_WRAPPER");B("✕");A("CW_RECIPE_NOTE");B("✕");A("CW_CHOCOLATE_TABLE");B("Темперувати");C("CW-recipe-immediate-reset");B("Розтопити");C("CW-recipe-melt");B("Темперувати");C("CW-recipe-temper");B("Відлити у форму");C("CW-recipe-mould");B("ПЕРЕВІРИТИ");C("CW-recipe-complete-final");B("✕");A("chocolate.workshop.up");steps.Add(new("wait","",2));C("CW-cafe-final");A("chocolate.cafe.up");steps.Add(new("wait","",3));C("CW-terrace-final");}
                if(SessionState.GetBool(KeyName+"Bearing",false)){SessionState.SetBool(KeyName+"Bearing",false);steps=new List<Step>{new("scene","ChocolateCafe",3),new("go","CW_CAFE_PHOTO"),new("interact","CW_CAFE_PHOTO"),new("capture","CW-postcard-bearing-final",1),new("button","✕"),new("go","chocolate.cafe.up"),new("interact","chocolate.cafe.up"),new("wait","",3),new("capture","CW-terrace-final",1)};}
                if(SessionState.GetBool(KeyName+"Portal",false)){SessionState.SetBool(KeyName+"Portal",false);steps=new List<Step>{new("geo"),new("go","CW_HERITAGE_KEY"),new("interact","CW_HERITAGE_KEY"),new("button","✕"),new("go","town.chocolate"),new("interact","town.chocolate"),new("wait","",3),new("capture","CW-shop-portal-verified",1),new("go","chocolate.shop.exit"),new("interact","chocolate.shop.exit"),new("wait","",2),new("capture","CW-street-return-verified",1)};}
                index=0;started=next=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;
                Application.logMessageReceived+=OnLog;
            }
        }
        static void OnLog(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Fail(message+"\n"+stack);}
        static List<Step> Script()
        {
            var s=new List<Step>();void B(string text)=>s.Add(new("button",text));void C(string n)=>s.Add(new("capture",n,1));void A(string id){s.Add(new("go",id));s.Add(new("interact",id));}void X()=>B("✕");void W()=>s.Add(new("wait","",2));
            C("01-street");A("CW_HERITAGE_KEY");X();A("town.chocolate");W();C("02-shop");A("CW_CHOCOLATIER");X();A("CW_SHOP_DISPLAY");X();A("CW_STAIRCASE");X();A("chocolate.shop.up");W();C("03-workshop");
            A("CW_CHOCOLATE_TABLE");B("ПЕРЕВІРИТИ");C("recipe-no-evidence");X();A("CW_WRAPPER");C("wrapper");X();A("CW_RECIPE_NOTE");C("recipe-note");X();A("CW_CHOCOLATE_TABLE");B("Відлити у форму");B("ПЕРЕВІРИТИ");C("recipe-wrong");B("Розтопити");s.Add(new("restart","partial"));A("CW_CHOCOLATE_TABLE");B("Темперувати");B("Відлити у форму");B("ПЕРЕВІРИТИ");C("recipe-complete");X();s.Add(new("restart","RECIPE_COMPLETED"));A("chocolate.workshop.up");W();C("04-cafe");A("CW_BARISTA");X();A("chocolate.cafe.up");W();A("CW_TERRACE_VIEW");C("view-no-postcard");X();A("CW_SECRET_NOTE");X();A("chocolate.terrace.down");W();A("CW_CAFE_PHOTO");C("postcard");X();A("chocolate.cafe.up");W();C("05-terrace");A("CW_TERRACE_VIEW");X();A("CW_SECRET_NOTE");C("06-story-complete");X();s.Add(new("restart","CHOCOLATE_WORKSHOP_DISCOVERED"));A("CW_SECRET_NOTE");X();A("chocolate.terrace.down");W();A("chocolate.cafe.down");W();A("chocolate.workshop.down");W();A("chocolate.shop.exit");W();C("07-return-street");B("НОТАТНИК");B("МІСЬКІ ІСТОРІЇ");C("08-journal");File.WriteAllText("Builds/QA/v0.4/control-script.json",JsonUtility.ToJson(new ScriptFile{steps=s.ToArray()},true));return s;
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
                if(index>=steps.Count){File.WriteAllLines(Folder+"/control-playthrough.txt",log);Debug.Log("CHOCOLATE_PLAYMODE_PASS "+index+" control steps");SessionState.SetBool(KeyName,false);EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;EditorApplication.Exit(0);return;}
                var step=steps[index];var root=Root;if(root==null)return;
                if(EditorApplication.timeSinceStartup-started>180)throw new Exception("Timed out "+step.kind+" "+step.value);
                if(step.kind=="geo")
                {
                    root.player.enabled=false;Physics.SyncTransforms();try{var wall=new Vector3(108.936f,.05f,-71.573f);var spawn=SpawnPoints.Get("OldTown","town.chocolate");var portal=new Vector3(107.4f,.05f,-73.3f);bool Blocked(Vector3 p)=>Physics.CheckCapsule(p+Vector3.up*.6f,p+Vector3.up*1.6f,.5f,~0,QueryTriggerInteraction.Ignore);if(!Blocked(wall)||Blocked(spawn)||Blocked(portal))throw new Exception("Authored frontage collision or threshold clearance failed");log.Add("PASS authored facade blocks walking; portal and return spawn have capsule clearance");}finally{root.player.enabled=true;}
                }
                if(step.kind=="go")
                {
                    if(action==null){action=UnityEngine.Object.FindObjectsByType<WorldAction>(FindObjectsSortMode.None).FirstOrDefault(a=>a.stableId==step.value||ChapterInteractionAdapter.Id(a)==step.value);if(action==null)throw new Exception("Missing action "+step.value);path=Route(root,action);waypoint=0;log.Add("ROUTE "+step.value+" waypoints="+path.Count);}
                    if(root.CurrentAction==action&&Vector3.Distance(root.player.transform.position,action.transform.position)<action.range-.35f){MoveStick(Vector2.zero);Finish(step);return;}
                    if(waypoint>=path.Count){MoveStick(Vector2.zero);path=Route(root,action);waypoint=0;next=EditorApplication.timeSinceStartup+.3;return;}
                    var d=path[waypoint]-root.player.transform.position;d.y=0;if(d.magnitude<.18f){waypoint++;return;}
                    var forward=root.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=root.worldCamera.transform.right;right.y=0;right.Normalize();float x=Vector3.Dot(d.normalized,right),y=Vector3.Dot(d.normalized,forward);MoveStick(new Vector2(x,y));return;
                }
                if(step.kind=="interact")
                {MoveStick(Vector2.zero);if(root.CurrentAction==null||(ChapterInteractionAdapter.Id(root.CurrentAction)??root.CurrentAction.stableId)!=step.value)throw new Exception("Interaction focus changed before click "+step.value);
                    var interact=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b=>b.name=="Оглянути"&&b.IsInteractable());ExecuteEvents.Execute(interact.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);Finish(step);return;}
                if(step.kind=="button")
                {
                    var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.gameObject.activeInHierarchy&&b.name==step.value&&b.IsInteractable());
                    if(button==null){if(EditorApplication.timeSinceStartup-started<3)return;throw new Exception("Unavailable button "+step.value+". Active: "+string.Join(" | ",UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.IsInteractable()).Select(b=>b.name)));}
                    bool enterView=step.value.StartsWith("ОГЛЯНУТИ ");bool exitView=root.overview&&(step.value=="ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ"||step.value=="✕");
                    if(enterView){viewPosition=root.player.transform.position;viewRotation=root.worldCamera.transform.rotation;viewSize=root.worldCamera.orthographicSize;viewRemembered=true;}
                    var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(button.gameObject,e,ExecuteEvents.pointerClickHandler);
                    if(enterView&&(!root.overview||root.player.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled)))throw new Exception("Inspection must block movement and hide player art");
                    if(exitView&&viewRemembered){if(root.overview||Vector3.Distance(root.player.transform.position,viewPosition)>.001f||Quaternion.Angle(root.worldCamera.transform.rotation,viewRotation)>.01f||Mathf.Abs(root.worldCamera.orthographicSize-viewSize)>.01f||!root.player.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled))throw new Exception("Inspection did not restore walking state");log.Add("PASS inspection restores position/camera/art: "+step.value);viewRemembered=false;}
                }
                if(step.kind=="capture"){
                    if(root.sceneKind==SceneKind.ChocolateTerrace){var details=new List<string>();foreach(var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){var name=r.transform.parent?.name+"/"+r.name;if(name.Contains("Umbrella")||name.Contains("Bench")||name.Contains("Lights"))details.Add(name+" enabled="+r.enabled+" material="+r.sharedMaterial?.name+" bounds="+r.bounds+" viewport="+root.worldCamera.WorldToViewportPoint(r.bounds.center)+" cameraNear="+root.worldCamera.nearClipPlane); }File.WriteAllLines(Folder+"/terrace-runtime-renderers.txt",details);}

                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder+"/"+step.value+".png"));
                    var prior=RenderTexture.active;var rt=root.worldCamera.targetTexture;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Folder+"/"+step.value+"-world-native.png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);RenderTexture.active=prior;
                }
                if(step.kind=="scene") {GameState.Current.scene=step.value;GameState.Current.spawnId=SpawnPoints.Entry(step.value);var spawn=SpawnPoints.Get(step.value,GameState.Current.spawnId);GameState.Current.x=spawn.x;GameState.Current.z=spawn.z;SceneManager.LoadScene(step.value);log.Add("VISUAL FIXTURE ONLY: scene entrance state; no rewards granted");}
                if(step.kind=="restart")
                {
                    root.SavePosition();string state=JsonUtility.ToJson(GameState.Current);File.WriteAllText(Folder+"/save-"+step.value+".json",state);GameState.Current=null;if(!GameState.Load()||(step.value=="partial"?GameState.Current.chocolateSequence.Count!=1:!new ChocolateQuest(GameState.Current).Has(step.value)))throw new Exception("Reload lost "+step.value);SceneManager.LoadScene(GameState.Current.scene);
                }
                Finish(step);
            }
            catch(Exception e){Fail(e.ToString());}
        }
        static void Finish(Step s){log.Add("PASS "+index+" "+s.kind+" "+s.value);Debug.Log(log[^1]);index++;action=null;path=null;pressed=false;started=EditorApplication.timeSinceStartup;next=started+s.seconds;}
        static void Fail(string message){SessionState.SetBool(KeyName,false);EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;log.Add("FAIL "+message);Directory.CreateDirectory(Folder);File.WriteAllLines(Folder+"/control-playthrough.txt",log);Debug.LogError("CHOCOLATE_PLAYMODE_FAIL "+message);EditorApplication.Exit(1);}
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
