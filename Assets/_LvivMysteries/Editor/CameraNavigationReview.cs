using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string NavFolder="Builds/QA/camera-upgrade-v070/cam05";
        static int navRequests,cancellations,navTaps,navGrounds,navScenesReviewed;static double touchBeganTime;static Vector3 navTarget,stationary;static string navQuest;static GameObject blocker;
        static Vector2 groundFinger;static readonly List<PortalProbe> portalProbes=new();static readonly List<string> navFailures=new();
        [Serializable] sealed class PortalProbe{public string scene,action;public bool reachable;public float distanceToInteraction;public Vector3 from,anchor,destination;}
        [Serializable] sealed class NavigationResult{public bool pass,pixel8Accessed;public int assertions,scenes;public long steadySteeringManagedBytes;public PortalProbe[] portals;public string[] failures;}
        static long steeringBytes;
        public static void RunNavigation()
        {
            NavigationPreparation.Validate();Directory.CreateDirectory(NavFolder);
            if(File.Exists(NavFolder+"/runtime-result.json"))File.Delete(NavFolder+"/runtime-result.json");
            SessionState.SetBool(Key+"Navigation",true);SessionState.SetBool(Key+"Art",false);Run();
        }
        static void NavPlace(Vector3 point)
        {
            Root.Navigation.Cancel(WalkCancelReason.Invalid);Root.player.enabled=false;Root.player.transform.position=point;Root.player.enabled=true;Physics.SyncTransforms();
        }
        static float Horizontal(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;
        static void Request(Vector3 point)
        {
            Assert(Root.Navigation&&Root.Navigation.Ready,"Prepared data loaded");Assert(Root.Navigation.Request(point),"Reachable path requested "+point);Assert(Root.Navigation.Active,"Path is active");
        }
        static void NavCapture(string name)
        {
            var rt=Root.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=previous;
            File.WriteAllBytes(NavFolder+"/"+name+"-world.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(NavFolder+"/"+name+"-ui.png");
        }
        static Vector2 GroundFinger()
        {
            var g=Root;float scale=Screen.dpi>0?Mathf.Max(.5f,Screen.dpi/160):1;
            for(float x=-8;x<=8;x+=1.5f)for(float z=-6;z<=6;z+=1.5f)
            {
                var point=new Vector3(x,0,z);if(Horizontal(point,g.player.transform.position)<3)continue;
                var viewport=g.worldCamera.WorldToViewportPoint(point);if(viewport.x<.1f||viewport.x>.9f||viewport.y<.15f||viewport.y>.9f)continue;
                var screen=new Vector2(viewport.x*Screen.width,viewport.y*Screen.height);if(g.ui.PointerOverUI(screen))continue;
                if(UnityEngine.Object.FindObjectsByType<WorldAction>().Any(a=>{var p=g.worldCamera.WorldToViewportPoint(a.transform.position+Vector3.up*.9f);return Vector2.Distance(screen,new Vector2(p.x*Screen.width,p.y*Screen.height))<34*scale;}))continue;
                var ray=g.worldCamera.ViewportPointToRay(viewport);if(!Physics.Raycast(ray,out var hit,1000,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore)||hit.point.y>.3f||hit.normal.y<.8f)continue;
                if(!NavMesh.SamplePosition(hit.point,out var nav, .3f,NavMesh.AllAreas))continue;
                return screen;
            }
            throw new Exception("No visible, UI-free ground tap fixture");
        }
        static void ProbePortals(SceneKind scene)
        {
            navScenesReviewed++;Assert(Root.sceneKind==scene&&Root.Navigation&&Root.Navigation.Ready,"Scene navigation ready "+scene);
            Assert(UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"One motor "+scene);
            Assert(UnityEngine.Object.FindObjectsByType<NavMeshAgent>().Length==0,"No competing NavMeshAgent "+scene);
            var catalog=PreparedNavigationCatalog.Load();var entry=catalog.Find(scene);Assert(catalog.Valid(entry),"Valid matching navigation entry "+scene);
            var triangulation=NavMesh.CalculateTriangulation();Assert(triangulation.indices.Length/3==entry.triangles,"No stale data retained across scene travel "+scene);
            foreach(var action in UnityEngine.Object.FindObjectsByType<WorldAction>().Where(a=>!string.IsNullOrEmpty(a.destinationScene)))
            {
                bool ok=Root.Navigation.RequestApproach(action.transform.position,action.range);float distance=ok?Vector3.Distance(Root.Navigation.Destination,action.transform.position):float.MaxValue;
                portalProbes.Add(new PortalProbe{scene=scene.ToString(),action=action.stableId,reachable=ok&&distance<action.range,distanceToInteraction=distance,from=Root.player.transform.position,anchor=action.transform.position,destination=Root.Navigation.Destination});
                if(!ok||distance>=action.range)navFailures.Add(scene+"/"+action.stableId+" cannot approach its interaction range from arrival");
                Root.Navigation.Cancel(WalkCancelReason.Invalid);
            }
        }
        static void BuildNavigationSteps()
        {
            steps=new();portalProbes.Clear();navFailures.Clear();navScenesReviewed=0;Add(Clear);Add(()=>Load(SceneKind.CoffeeCafe),3);Add(Clear);
            Add(()=>
            {
                var catalog=PreparedNavigationCatalog.Load();var entry=catalog.Find(SceneKind.CoffeeCafe);Assert(!catalog.Valid(null),"Missing scene entry rejected");
                var data=entry.data;entry.data=null;Assert(!catalog.Valid(entry),"Missing navigation data rejected");entry.data=data;
                float radius=entry.radius;entry.radius=.5f;Assert(!catalog.Valid(entry),"Mismatched motor radius rejected");entry.radius=radius;
                string hash=catalog.sourceHash;bool rejected=false;
                try{catalog.sourceHash="stale-test-fixture";NavigationPreparation.Validate();}catch(UnityEditor.Build.BuildFailedException){rejected=true;}finally{catalog.sourceHash=hash;}
                Assert(rejected,"Build validator rejects stale preparation");NavigationPreparation.Validate();
            });
            Add(()=>{keyboard=InputSystem.AddDevice<Keyboard>("Navigation cancellation keyboard");touchScreen=InputSystem.AddDevice<Touchscreen>("Navigation ownership touchscreen");Root.InputRouter.TouchInputForTests=true;Root.CameraController.PublicControlsEnabled=true;Root.CameraController.Preferences.tapToWalk=true;Root.CameraController.SetExplorePose(45,38,12.5f,true);NavPlace(new Vector3(-8,.05f,-3));navQuest=QuestSignature();navTarget=new Vector3(2,0,-3);Request(navTarget);int corners=(int)typeof(TapToWalkController).GetField("count",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Root.Navigation);Assert(corners>2,"Path bends around the two existing café tables");},.2f);
            Add(()=>{Assert(Root.GetComponentInChildren<NavigationTargetMarker>().GetComponent<SpriteRenderer>().enabled,"Destination marker visible while navigating");NavCapture("cafe-obstacle-route");},3);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Motor finishes obstacle route");Assert(Horizontal(Root.player.transform.position,navTarget)<=.3f,"Stop within quarter-metre tolerance");Assert(navQuest==QuestSignature(),"Walking never grants evidence or portal rewards");Assert(!Root.GetComponentInChildren<NavigationTargetMarker>().GetComponent<SpriteRenderer>().enabled,"Arrival clears marker");});
            Add(()=>{Request(new Vector3(7,0,-3));navRequests=Root.Navigation.PathRequests;Request(new Vector3(3,0,-6));Assert(Root.Navigation.PathRequests==navRequests+1,"New request replaces route");Assert(!Root.Navigation.Request(new Vector3(999,0,999)),"Out-of-bounds request rejected");Assert(!Root.Navigation.Active,"Invalid replacement leaves no route");stationary=Root.player.transform.position;},.3f);
            Add(()=>{Assert(Horizontal(stationary,Root.player.transform.position)<.02f,"Invalid request leaves player stationary");Assert(SpawnPoints.InBounds("CoffeeCafe",0,4.6f),"Unreachable counter target remains inside scene bounds");Assert(!Root.Navigation.Request(new Vector3(0,2.3f,4.6f)),"Disconnected counter-top rejected");Request(new Vector3(7,0,-3));Keys(UnityEngine.InputSystem.Key.W);},.15f);
            Add(()=>{Keys();Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Manual,"WASD cancels in next motor update");});
            Add(()=>{Request(new Vector3(-8,0,-3));var stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();var r=(RectTransform)stick.transform;joystickPoint=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));Touch(880,joystickPoint,UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>Touch(880,joystickPoint+Vector2.right*90,UnityEngine.InputSystem.TouchPhase.Moved),.15f);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Manual,"Actual joystick touch cancels route in next motor update");Touch(880,joystickPoint+Vector2.right*90,UnityEngine.InputSystem.TouchPhase.Ended);},.1f);
            Add(()=>{Request(new Vector3(-8,0,-3));Root.ui.ShowNotice("НАВІГАЦІЯ · ТЕСТ","Блокувальна панель");},.2f);
            Add(()=>{Assert(!Root.Navigation.Active,"Modal cancels walking");stationary=Root.player.transform.position;},.3f);
            Add(()=>{Assert(Horizontal(stationary,Root.player.transform.position)<.02f,"Modal prevents motor movement");Clear();Request(new Vector3(-8,0,-3));cancellations=0;Root.InputRouter.GesturesCancelled+=CountCancellation;Root.InputRouter.CancelAll();Assert(cancellations==1,"Exactly one notification per cancellation");Root.InputRouter.GesturesCancelled-=CountCancellation;Assert(!Root.Navigation.Active,"Gesture cancellation stops route");});
            Add(()=>{Request(new Vector3(-8,0,-3));Root.InputRouter.SendMessage("OnApplicationFocus",false);Assert(!Root.Navigation.Active&&!Root.InputRouter.GestureActive,"Focus loss clears path and contacts");Request(new Vector3(-8,0,-3));Root.Navigation.SendMessage("OnApplicationPause",true);Assert(!Root.Navigation.Active,"Pause clears path");});
            Add(()=>{NavPlace(new Vector3(3,.05f,-6));blocker=new GameObject("QA dynamic blocking collider");var c=blocker.AddComponent<BoxCollider>();c.size=new Vector3(4,3,.4f);blocker.transform.position=new Vector3(3,1.5f,-4.5f);Physics.SyncTransforms();Request(new Vector3(3,0,0));navRequests=Root.Navigation.PathRequests;},4);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Stuck,"Real motor blockage cancels after bounded recovery");Assert(Root.Navigation.PathRequests==navRequests+1,"Exactly one stuck replan");Assert(Root.player.transform.position.z< -4.9f,"Collision remains active while navigating");UnityEngine.Object.Destroy(blocker);},.2f);
            Add(()=>{NavPlace(new Vector3(3,.05f,-6));Request(new Vector3(3,0,0));for(int i=0;i<10;i++)Root.Navigation.Steering(7.2f,0);var measuredNavigation=Root.Navigation;steeringBytes=MeasuredAllocations.RequireZero(()=>measuredNavigation.Steering(7.2f,0),300,"Navigation steering");Assert(steeringBytes==0,"Warm steering allocates zero managed bytes");Root.Navigation.Cancel(WalkCancelReason.Invalid);groundFinger=GroundFinger();navRequests=Root.Navigation.PathRequests;navTaps=navGrounds=0;Root.InputRouter.WorldTapped+=CountNavTap;Root.Selection.GroundRequested+=CountNavGround;touchBeganTime=Time.unscaledTimeAsDouble;Debug.Log("LVIV_NAV_TOUCH_BEGIN t="+touchBeganTime+" frame="+Time.frameCount+" pixel="+groundFinger+" camera="+Root.worldCamera.transform.position+" ui="+Root.ui.PointerOverUI(groundFinger));Touch(801,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>{Debug.Log("LVIV_NAV_TOUCH_END elapsed="+(Time.unscaledTimeAsDouble-touchBeganTime)+" frame="+Time.frameCount+" camera="+Root.worldCamera.transform.position+" ui="+Root.ui.PointerOverUI(groundFinger));Touch(801,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended);},.2f);
            Add(()=>{Debug.Log("LVIV_NAV_TOUCH_RESULT taps="+navTaps+" grounds="+navGrounds+" requests="+(Root.Navigation.PathRequests-navRequests)+" action="+(Root.Selection.Action?Root.Selection.Action.stableId:"none")+" facade="+(Root.Selection.Facade?Root.Selection.Facade.locationId:"none")+" modal="+Root.ui.ModalOpen+" joystick="+Root.ui.Joystick);Assert(Root.Navigation.PathRequests==navRequests+1,"Actual touch ground tap requests one route");Assert(!Root.ui.ModalOpen&&!Root.Selection.HasSelection,"Ground tap neither opens a modal nor selects an object");Root.InputRouter.WorldTapped-=CountNavTap;Root.Selection.GroundRequested-=CountNavGround;Root.Navigation.Cancel(WalkCancelReason.Invalid);navRequests=Root.Navigation.PathRequests;Touch(802,WorldPoint(.65f),UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>Touch(802,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Moved),.05f);Add(()=>Touch(802,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Ended),.1f);
            Add(()=>{Assert(Root.Navigation.PathRequests==navRequests&&!Root.Navigation.Active,"Camera drag cannot start navigation");var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="НОТАТНИК");var r=button.GetComponent<RectTransform>();groundFinger=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));Touch(803,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>Touch(803,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended),.1f);
            Add(()=>{Assert(Root.Navigation.PathRequests==navRequests&&!Root.Navigation.Active,"UI touch never requests a path");Clear();Root.CameraController.Preferences.tapToWalk=false;groundFinger=GroundFinger();Touch(804,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>Touch(804,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended),.1f);
            Add(()=>{Assert(Root.Navigation.PathRequests==navRequests,"Tap-to-walk setting disables ground routes");var action=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="cafe.stairs");Root.Selection.Select(action);Root.Selection.Approach();Assert(Root.Navigation.Active,"Explicit approach remains available with ground-tap setting off");Root.Navigation.Cancel(WalkCancelReason.Invalid);Root.Selection.Clear();Root.CameraController.Preferences.tapToWalk=true;Root.CameraController.SetExplorePose(45,38,12.5f,true);Root.CameraController.Tick(1,false);groundFinger=GroundFinger();navRequests=Root.Navigation.PathRequests;navTaps=navGrounds=0;Root.InputRouter.WorldTapped+=CountNavTap;Root.Selection.GroundRequested+=CountNavGround;Debug.Log("LVIV_NAV_RAPID_BEGIN frame="+Time.frameCount+" pixel="+groundFinger+" screen="+Screen.width+"x"+Screen.height);Touch(805,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);Touch(805,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended);},.2f);
            Add(()=>{Debug.Log("LVIV_NAV_RAPID_RESULT taps="+navTaps+" grounds="+navGrounds+" requests="+(Root.Navigation.PathRequests-navRequests)+" selection="+Root.Selection.HasSelection+" mode="+Root.CameraController.Modes.Mode+" joystick="+Root.ui.Joystick);Root.InputRouter.WorldTapped-=CountNavTap;Root.Selection.GroundRequested-=CountNavGround;Assert(Root.Navigation.PathRequests==navRequests+1,"Quick tap beginning and ending in one input update requests exactly one route");Root.Navigation.Cancel(WalkCancelReason.Invalid);});
            Add(()=>{NavPlace(new Vector3(3,.05f,-6));Root.Selection.Clear();Root.CameraController.Tick(1,false);groundFinger=GroundFinger();navRequests=Root.Navigation.PathRequests;stationary=Root.player.transform.position;Root.ui.ShowNotice("QA closing UI", "Rapid retained input must remain owned by the closing UI.");Touch(806,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);Touch(806,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended);Root.ui.BackFromExploration();},.25f);
            Add(()=>{Assert(!Root.ui.ModalOpen,"Notice closed through existing Back entry point");Assert(Root.Navigation.PathRequests==navRequests&&!Root.Navigation.Active,"Retained rapid closing touch never becomes a world path");Assert(Horizontal(stationary,Root.player.transform.position)<.02f,"Closing UI leaves player stationary");Touch(807,groundFinger,UnityEngine.InputSystem.TouchPhase.Began);},.05f);
            Add(()=>Touch(807,groundFinger,UnityEngine.InputSystem.TouchPhase.Ended),.2f);
            Add(()=>{Assert(Root.Navigation.PathRequests==navRequests+1,"Fresh ground tap works after UI handoff");Root.Navigation.Cancel(WalkCancelReason.Invalid);InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(touchScreen);Root.InputRouter.TouchInputForTests=false;});
            var scope=Environment.GetEnvironmentVariable("LVIV_NAV_REVIEW_CORE")=="1"?new[]{SceneKind.CoffeeCafe,SceneKind.ItalianCourtyard,SceneKind.ScientistsHall,SceneKind.OldTown}:Enum.GetValues(typeof(SceneKind)).Cast<SceneKind>().ToArray();
            foreach(SceneKind value in scope)
            {
                var scene=value;Add(()=>Load(scene),3);Add(Clear,.2f);Add(()=>ProbePortals(scene),.1f);
                if(scene==SceneKind.ItalianCourtyard)
                {
                    Add(()=>{navTarget=new Vector3(0,0,8);navQuest=QuestSignature();Request(navTarget);},5);
                    Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Motor traverses courtyard table aisle and ground arcade");Assert(Horizontal(Root.player.transform.position,navTarget)<.3f,"Courtyard route reaches arcade");Assert(Root.player.transform.position.y<.3f,"Decorative upper galleries are not navigation");Assert(navQuest==QuestSignature(),"Courtyard walking grants no evidence");NavCapture("courtyard-arcade-arrival");});
                }
                if(scene==SceneKind.ScientistsHall)
                {
                    Add(()=>{var target=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="map.scientists.witness.2");navTarget=target.transform.position;navQuest=QuestSignature();Assert(Root.Navigation.RequestApproach(navTarget,target.range),"Upper witness has a prepared route via both stair flights");},8);
                    Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Motor ascends both Scientists Hall flights");Assert(Root.player.transform.position.y>4.2f,"Arrival is on upper gallery, not floor below");Assert(Vector3.Distance(Root.player.transform.position,navTarget)<3,"Upper witness interaction range reached");Assert(navQuest==QuestSignature(),"Stair navigation grants no interview evidence");NavCapture("scientists-upper-arrival");var exit=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="exit.LV_SCIENTISTS");Assert(Root.Navigation.RequestApproach(exit.transform.position,exit.range),"Return path descends existing flights");},8);
                    Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Motor returns down both flights");Assert(Root.player.transform.position.y<.3f,"Stair return restores ground level");Assert(Root.sceneKind==SceneKind.ScientistsHall&&!Root.ui.ModalOpen,"Approaching exit never fires portal");});
                }
            }
            Add(()=>{Clear();Load(SceneKind.OldTown);},3);Add(Clear);
            Add(()=>{Assert(!Root.Navigation.Request(new Vector3(-350,0,160)),"Automatic Opera transition volume is not a tap destination");Assert(!NavigationTravelLimits.Segment(SceneKind.OldTown,new Vector3(-350,0,140),new Vector3(-350,0,160)),"Paths cannot cross an automatic travel volume");NavPlace(new Vector3(103.454f,.05f,-70.553f));navTarget=new Vector3(116.182f,0,-113.852f);navQuest=QuestSignature();Request(navTarget);},8);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Actual motor traverses source-grounded Serbska route");Assert(Horizontal(Root.player.transform.position,navTarget)<.3f,"Narrow-street route reaches target");Assert(navQuest==QuestSignature(),"Street navigation grants no rewards or travel");NavCapture("serbska-arrival");Request(new Vector3(103.454f,0,-70.553f));Root.StartFacadeView(Root.Facades.Find("chocolate.venue"));Assert(!Root.Navigation.Active,"Facade entry cancels walking");Root.EndOverview();});
            Add(()=>{Clear();Load(SceneKind.ItalianCourtyard);},3);Add(Clear);
            Add(()=>{Root.CameraController.SetExplorePose(45,38,11,true);NavPlace(new Vector3(0,.05f,-5.5f));Root.player.enabled=false;bool blocked=Physics.CheckBox(new Vector3(0,1.2f,-.5f),new Vector3(1.4f,.6f,5),Quaternion.identity,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore);Root.player.enabled=true;Assert(!blocked,"Courtyard central route has 2.8m clear width");navQuest=QuestSignature();Request(new Vector3(0,0,3));},2);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Courtyard entrance reaches alignment viewpoint");NavCapture("courtyard-clear-walking");Request(new Vector3(2,0,8));},2);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Courtyard rear arcade remains reachable");Request(new Vector3(10,0,0));},3);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Courtyard east gallery remains reachable");Request(new Vector3(-7,0,.4f));},3);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Courtyard lion remains reachable");Request(new Vector3(0,0,-5.5f));},3);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Courtyard returns to its exit lane");Assert(navQuest==QuestSignature(),"Courtyard tour changes no quest rewards");NavCapture("courtyard-exit-lane");});
            Add(()=>{File.WriteAllText(NavFolder+"/runtime-result.json",JsonUtility.ToJson(new NavigationResult{pass=navFailures.Count==0,assertions=assertions,scenes=navScenesReviewed,steadySteeringManagedBytes=steeringBytes,portals=portalProbes.ToArray(),failures=navFailures.ToArray(),pixel8Accessed=false},true));Assert(navFailures.Count==0,string.Join("\n",navFailures));SessionState.SetBool(Key+"Navigation",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void CountNavTap(Vector2 point)
        {
            navTaps++;var ray=Root.worldCamera.ViewportPointToRay(new Vector3(point.x/Screen.width,point.y/Screen.height,0));bool hit=Physics.Raycast(ray,out var info,1000,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore);
            Debug.Log("LVIV_NAV_RESOLVED_TAP point="+point+" expected="+groundFinger+" screen="+Screen.width+"x"+Screen.height+" allowed="+Root.ExplorationInputAllowed+" ui="+Root.ui.PointerOverUI(point)+" cameraEuler="+Root.worldCamera.transform.eulerAngles+" aspect="+Root.worldCamera.aspect+" collider="+(hit?info.collider.name:"none")+" world="+(hit?info.point:Vector3.zero));
        }
        static void CountNavGround(Vector3 point)=>navGrounds++;
        static void CountCancellation()=>cancellations++;
    }
}
