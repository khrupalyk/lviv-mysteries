using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using InputKey=UnityEngine.InputSystem.Key;
using UnityEngine.EventSystems;

namespace LvivMysteries.Editor
{
    // Permanent Editor acceptance harness; never included in the Android player.
    [InitializeOnLoad] public static partial class CameraUpgradeReview
    {
        public const string Folder="Builds/QA/camera-upgrade-v070/cam01";
        const string Key="LvivCameraUpgradeCAM01";
        static bool IsTramReview=>new[]{"TramArt","TramGeometry","TramBehavior","TramScheduling","TramControls","TramPerformance","TramSoak"}.Any(flag=>SessionState.GetBool(Key+flag,false));
        static string ReviewSaveFolder=>SessionState.GetBool(Key+"PlotInformation",false)?PlotFolder+"/isolated-saves":SessionState.GetBool(Key+"RynokArt",false)?RynokFolder+"/isolated-saves":SessionState.GetBool(Key+"WideAngles",false)?"Builds/QA/camera-angle-081/editor-saves":IsTramReview?TramFolder+"/editor-saves":Folder+"/saves";
        static Queue<(Action action,float delay)> steps;static double next,deadline;
        static int assertions;static readonly List<string> evidence=new();
        static GameRoot Root=>UnityEngine.Object.FindAnyObjectByType<GameRoot>();
        static CameraStateSnapshot before;
        static Transform temporary;
        static Keyboard keyboard;static Mouse mouse;static Touchscreen touchScreen;static Vector2 joystickPoint;static int taps;static float yawBefore;static Vector3 playerBefore;
        static CameraUpgradeReview(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;GameState.TestDirectory=Path.GetFullPath(ReviewSaveFolder);GameState.Load();ConfigurePreparedReview();ConfigureTramReview();if(SessionState.GetBool(Key+"Art",false))ExplorationConfiguration.Load().completeInteriorSurfaces=true;if(SessionState.GetBool(Key+"Navigation",false))ExplorationConfiguration.Load().navigationEnabled=true;SceneManager.LoadScene("OldTown");next=EditorApplication.timeSinceStartup+6;deadline=next+600;steps=null;CameraReviewPlayLoop.Install();Application.logMessageReceived+=Log;}};}
        static void Assert(bool ok,string message){if(!ok)throw new Exception(message);assertions++;}
        static void Near(float a,float b,string name,float tolerance=.001f)=>Assert(Mathf.Abs(a-b)<=tolerance,name+": "+a+" != "+b);
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)Fail(message+"\n"+stack);}
        static void Fail(string message){Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/failure.txt",message);SessionState.SetBool(Key,false);ExitQaReview(1);}
        [MenuItem("Tools/Lviv Mysteries/Camera Upgrade/Prepare Camera Profiles")]
        public static void Profiles()
        {
            const string directory="Assets/_LvivMysteries/Resources/Exploration/CameraProfiles";Directory.CreateDirectory(directory);
            foreach(SceneKind scene in Enum.GetValues(typeof(SceneKind)))
            {
                string path=directory+"/"+scene+".asset";if(AssetDatabase.LoadAssetAtPath<CameraProfile>(path))continue;
                var profile=ScriptableObject.CreateInstance<CameraProfile>();profile.SetDefaults(scene);AssetDatabase.CreateAsset(profile,path);AssetDatabase.SaveAssetIfDirty(profile);
            }
            const string config="Assets/_LvivMysteries/Resources/Exploration/Settings.asset";
            if(!AssetDatabase.LoadAssetAtPath<ExplorationConfiguration>(config))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ExplorationConfiguration>(),config);
            AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<ExplorationConfiguration>(config));
        }
        public static void Run()
        {
            Profiles();Directory.CreateDirectory(Folder);assertions=0;evidence.Clear();MathChecks();
            GameState.TestDirectory=Path.GetFullPath(ReviewSaveFolder);
            Directory.CreateDirectory(GameState.TestDirectory);
            foreach(var name in new[]{"qa-frame-request.json","qa-frame-status.json"}){string path=Path.Combine(GameState.TestDirectory,name);if(File.Exists(path))File.Delete(path);}
            foreach(var file in Directory.GetFiles(GameState.TestDirectory,"lviv_camera_preferences_v1.json*"))File.Delete(file);
            GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/naming-scenario-061/native/extras/final-save.json"));
            Assert(GameState.Current!=null,"Earned save fixture must decode");Pose("OldTown");GameState.Save();GameState.Current=null;
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Show();UseFixedQaViewport();EditorApplication.isPlaying=true;
        }
        public static void RunInput(){SessionState.SetBool(Key+"Input",true);Run();}
        static void Pose(string scene)
        {
            var s=GameState.Current;s.scene=scene;s.spawnId=SpawnPoints.Entry(scene);var p=SpawnPoints.Get(scene,s.spawnId);s.x=p.x;s.y=p.y;s.z=p.z;s.positionHasHeight=true;
        }
        static void Load(SceneKind scene){Pose(scene.ToString());SceneManager.LoadScene(scene.ToString());}
        static void MathChecks()
        {
            var decode=typeof(CameraPreferences).GetMethod("Decode",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            var oldPreferences=(CameraPreferenceData)decode.Invoke(null,new object[]{"{\"version\":1,\"scenes\":[{\"scene\":\"ItalianCourtyard\",\"yaw\":120,\"pitch\":50,\"size\":18.5}]}"});
            Assert(oldPreferences.version==2,"Legacy camera preferences migrate separately from quest saves");Near(oldPreferences.scenes[0].size,11,"Legacy wide courtyard preference gains walking framing");Near(oldPreferences.scenes[0].yaw,120,"Preference migration preserves hand rotation");
            Near(CameraMath.Wrap(-1),359,"negative yaw wraps");Near(CameraMath.Wrap(1085),5,"multiple turns wrap");
            foreach(SceneKind scene in Enum.GetValues(typeof(SceneKind)))
            {
                var p=CameraProfile.Load(scene);Assert(p.scene==scene,"Profile scene identity "+scene);Near(p.pitch,38,"Legacy pitch");Near(p.yaw,45,"Legacy yaw");Assert(p.size>=p.minSize&&p.size<=p.maxSize,"Profile size fits zoom range "+scene);Assert(p.minSize<=p.size*.4f&&p.minSize>=3,"Expanded close zoom limit "+scene);Near(p.maxSize,p.size*1.6f,"Expanded far limit");Near(p.minPitch,15,"Pitch min");Near(p.maxPitch,85,"Pitch max");
            }
            for(int i=0;i<8;i++)Assert(CameraMath.SpriteDirection(i*45,45)==i,"Legacy sprite direction preserved "+i);
            for(int view=0;view<8;view++)for(int heading=0;heading<8;heading++)
            {
                Assert(CameraMath.SpriteDirection(heading*45,45+view*45)==((heading-view)&7),"Camera-relative sprite mapping");
                var input=new Vector2(Mathf.Sin(heading*Mathf.PI/4),Mathf.Cos(heading*Mathf.PI/4));Near(CameraMath.GroundDirection(Quaternion.Euler(38,view*45,0),input).magnitude,1,"Normalized motor direction");
            }
            var pointer=new WorldPointerGesture();pointer.Begin(3,Vector2.zero,0,false,true);Assert(pointer.End(new Vector2(2,1),.15,8,.25f,false),"Short world tap");
            pointer.Begin(3,Vector2.zero,0,false,true);pointer.Move(new Vector2(40,0),8);Assert(!pointer.End(Vector2.zero,.2,8,.25f,false),"Drag never returns to tap after moving back");
            pointer.Begin(3,Vector2.zero,0,true,true);Assert(!pointer.End(Vector2.zero,.1,8,.25f,false),"UI ownership retained after leaving UI");
            pointer.Begin(3,Vector2.zero,0,false,true);pointer.suppressed=true;Assert(!pointer.End(Vector2.zero,.1,8,.25f,false),"Pinch suppresses release tap");
            pointer.Begin(3,Vector2.zero,0,false,true);Assert(!pointer.End(Vector2.zero,.8,8,.25f,false),"Long press is not a tap");
            pointer.Begin(3,Vector2.zero,0,false,true);Assert(!pointer.End(Vector2.zero,.1,8,.25f,true),"UI at release consumes world tap");
        }
        static void Add(Action action,float delay=.5f)=>steps.Enqueue((action,delay));
        static void Clear(){if(Root.overview)Root.EndOverview();typeof(GameUI).GetMethod("ClearModal",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(Root.ui,null);}
        static void Baseline()
        {
            var g=Root;var camera=g.worldCamera;Assert(g.CameraController!=null,"One bound controller");Assert(g.CameraController.PublicControlsEnabled==(ExplorationConfiguration.Load().cameraControlsReleased||PreparedEnvironmentOptions.UpgradeQA),"Public controls match configuration");Assert(UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"One motor");
            var cameras=UnityEngine.Object.FindObjectsByType<Camera>();Assert(cameras.Count(c=>c.cullingMask!=0)==1,"One world-rendering camera");Assert(cameras.Count(c=>c.name=="Display backing camera"&&c.cullingMask==0)==1,"Backing camera has no world responsibility");
            Assert(camera.targetTexture&&camera.targetTexture.height==360&&camera.targetTexture.filterMode==FilterMode.Point,"Point-filtered360 world");Assert(!camera.allowHDR&&!camera.allowMSAA&&!camera.allowDynamicResolution,"Pixel rendering flags");Near(camera.transform.eulerAngles.x,38,"Scene pitch");Near(camera.transform.eulerAngles.y,45,"Scene yaw");Near(camera.orthographicSize,g.CameraController.Profile.size,"Scene-specific size",.03f);
            evidence.Add("SCENE "+g.sceneKind+" size="+camera.orthographicSize+" world="+camera.targetTexture.width+"x360");
        }
        static void Remember()
        {
            Clear();Root.CameraController.SetClipping(.61f,777);before=Root.CameraController.Capture();
        }
        static void Restored(string name)
        {
            var state=Root.CameraController.Capture();Assert(!Root.overview&&!Root.CameraController.Modes.HasView,name+" exited");
            Assert(Vector3.Distance(state.position,before.position)<.001f,name+" exact position");Assert(Quaternion.Angle(state.rotation,before.rotation)<.001f,name+" exact orientation");Near(state.size,before.size,name+" lens");Near(state.nearClip,before.nearClip,name+" arbitrary near clip");Near(state.farClip,before.farClip,name+" far clip");Assert(state.cullingMask==before.cullingMask,name+" complete mask");Assert(Vector3.Distance(state.worldOffset,before.worldOffset)<.001f,name+" offset");Assert(state.focusPolicy==before.focusPolicy,name+" focus policy");Near(state.yaw,before.yaw,name+" yaw target");Near(state.pitch,before.pitch,name+" pitch target");Near(state.targetSize,before.targetSize,name+" zoom target");Near(state.assistPitch,before.assistPitch,name+" assist pitch");Near(state.assistZoomMultiplier,before.assistZoomMultiplier,name+" assist lens multiplier");Near(state.assistWeight,before.assistWeight,name+" assist weight");Assert(state.lastManualInputTime==before.lastManualInputTime,name+" manual cooldown timestamp");evidence.Add("RESTORE "+name);
        }
        static void EnterRestore(Action enter,string name)
        {
            Remember();enter();Assert(Root.overview&&Root.CameraController.Modes.HasView,name+" entered");Root.EndOverview();Restored(name);
        }
        static void Controls()
        {
            var c=Root.CameraController;c.SetExplorePose(377,-100,100,true);Near(c.Yaw,17,"Orbit wrap");Near(c.Pitch,15,"Pitch lower clamp");Near(c.Zoom,c.MaxZoom,"Zoom upper clamp");
            c.Orbit(new Vector2(1000,200));Near(c.Yaw,297,"Orbit wraps repeatedly");Near(c.Pitch,85,"Pitch upper clamp");c.ZoomBy(.0001f);Near(c.Zoom,c.MinZoom,"Zoom lower clamp");c.ZoomBy(float.NaN);Near(c.Zoom,c.MinZoom,"Ignore invalid lens input");
            for(int i=0;i<4;i++){c.ResetExplore();c.Tick(.5f,false);Near(c.Output.transform.eulerAngles.x,38,"Reset pitch");Near(c.Output.transform.eulerAngles.y,45,"Reset yaw");Near(c.Output.orthographicSize,c.Profile.size,"Reset size");}
            c.FlushPreferences();var saved=CameraPreferences.Read().scenes.Find(p=>p.scene==Root.sceneKind.ToString());Assert(saved!=null,"Independent camera preferences persisted");Near(saved.yaw,45,"Persist reset preference");Assert(GameState.Current.saveVersion==3,"Quest save schema unchanged");
        }
        static void BuildSteps()
        {
            if(SessionState.GetBool(Key+"PlotInformation",false)){BuildPlotInformationSteps();return;}
            if(SessionState.GetBool(Key+"RynokArt",false)){BuildRynokArtSteps();return;}
            if(SessionState.GetBool(Key+"WideAngles",false)){BuildWideAngleSteps();return;}
            if(SessionState.GetBool(Key+"FramePerformance",false)){BuildFramePerformanceSteps();return;}
            if(SessionState.GetBool(Key+"FrameCapture",false)){BuildFrameCaptureSteps();return;}
            if(SessionState.GetBool(Key+"Prepared",false)){BuildPreparedSteps();return;}
            if(SessionState.GetBool(Key+"StreetViews",false)){BuildStreetViewSteps();return;}
            if(SessionState.GetBool(Key+"Street",false)){BuildStreetSteps();return;}
            if(SessionState.GetBool(Key+"Navigation",false)){BuildNavigationSteps();return;}
            if(SessionState.GetBool(Key+"TramControls",false)){BuildTramControlsSteps();return;}
            if(SessionState.GetBool(Key+"TramPerformance",false)){BuildTramPerformanceSteps();return;}
            if(SessionState.GetBool(Key+"TramSoak",false)){BuildTramSoakSteps();return;}
            if(SessionState.GetBool(Key+"TramScheduling",false)){BuildTramSchedulingSteps();return;}
            if(SessionState.GetBool(Key+"TramBehavior",false)){BuildTramBehaviorSteps();return;}
            if(SessionState.GetBool(Key+"TramGeometry",false)){BuildTramGeometrySteps();return;}
            if(SessionState.GetBool(Key+"TramArt",false)){BuildTramArtSteps();return;}
            if(SessionState.GetBool(Key+"ModestPinch",false)){BuildModestPinchSteps();return;}
            if(SessionState.GetBool(Key+"FadeMaterials",false)){BuildFadeMaterialProbe();return;}
            if(SessionState.GetBool(Key+"Facade",false)){BuildFacadeSteps();return;}
            if(SessionState.GetBool(Key+"Probe",false)){BuildVisibilityProbe();return;}
            if(SessionState.GetBool(Key+"Readability",false)){BuildReadabilitySteps();return;}
            if(SessionState.GetBool(Key+"Art",false)){BuildArtSteps();return;}
            if(SessionState.GetBool(Key+"Input",false)){BuildInputSteps();return;}
            steps=new();Add(Clear);Add(Baseline);Add(Controls);
            Add(()=>EnterRestore(()=>Root.StartOverview(),"Rynok area overview"));
            Add(()=>EnterRestore(()=>Root.StartChocolateView("facade"),"Chocolate facade"));
            Add(()=>EnterRestore(()=>Root.StartChocolateView("key"),"Chocolate key"));
            Add(()=>EnterRestore(()=>Root.StartLandmarkView(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,"РАТУША"),"Ratusha landmark"));
            Add(()=>{Remember();Root.StartOverview();var snapshot=Root.CameraController.Modes.Previous;Root.StartChocolateView("facade");Assert(Root.CameraController.Modes.Previous.position==snapshot.position,"Nested view does not replace return state");Root.EndOverview();Restored("Nested request");});
            Add(()=>{temporary=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;temporary.name="CAM01 temporary target";temporary.position=Root.player.transform.position+Vector3.up*2;temporary.gameObject.SetActive(false);var data=new GameObject("CAM01 inspection metadata").AddComponent<MapInspection>();data.viewTarget=temporary;data.activateViewTarget=true;data.title="TEST";EnterRestore(()=>Root.StartInspectionView(data),"Inactive target");Assert(!temporary.gameObject.activeSelf,"Originally inactive target restored");temporary.gameObject.SetActive(true);EnterRestore(()=>Root.StartInspectionView(data),"Active target");Assert(temporary.gameObject.activeSelf,"Originally active target retained");UnityEngine.Object.Destroy(data.gameObject);});
            Add(()=>{Remember();Root.StartLandmarkView(temporary,"DESTRUCTION TEST");UnityEngine.Object.Destroy(temporary.gameObject);},1);
            Add(()=>{Assert(!Root.overview&&!Root.CameraController.Modes.HasView,"Destroyed inspection target returns to Explore");Near(Root.worldCamera.nearClipPlane,before.nearClip,"Destroyed target restores clipping");});
            foreach(SceneKind scene in Enum.GetValues(typeof(SceneKind)))
            {
                if(scene==SceneKind.OldTown)continue;var kind=scene;Add(()=>Load(kind),4);Add(Clear);Add(Baseline);
                if(ChocolateQuest.IsScene(scene.ToString()))Add(()=>EnterRestore(()=>Root.StartChocolateView("recipe"),kind+" recipe/detail"));
                if(scene==SceneKind.OperaPlaza)
                {
                    Add(()=>EnterRestore(()=>Root.StartOverview(),"Opera area overview"));
                    Add(()=>{var a=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="opera.miniature");EnterRestore(()=>Root.StartLandmarkView(a.GetComponent<OperaMiniatureStation>().model,"ОПЕРА НА ДОЛОНІ",-200),"Opera miniature");});
                }
                if(scene==SceneKind.LychakivArchive)Add(()=>{var data=UnityEngine.Object.FindObjectsByType<MapInspection>().First(p=>p.illustration);Remember();Root.StartInspectionView(data);Assert(Root.worldCamera.cullingMask==0,"Illustrated view hides world");Root.EndOverview();Restored("Illustrated view");});
            }
            Add(()=>{File.WriteAllLines(Folder+"/evidence.txt",evidence);File.WriteAllText(Folder+"/result.json",JsonUtility.ToJson(new Result{status="PASS",assertions=assertions,scenes=27,questSaveVersion=GameState.Current.saveVersion,publicControlsReleased=ExplorationConfiguration.Load().cameraControlsReleased,pixel8Accessed=false},true));SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Keys(params InputKey[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        static void Pointer(Vector2 position,ushort buttons=0,Vector2 delta=default,Vector2 scroll=default)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=buttons,delta=delta,scroll=scroll});
        static Vector2 WorldPoint(float x)=>new Vector2(Screen.width*x,Screen.height*.5f);
        static void Touch(int id,Vector2 position,UnityEngine.InputSystem.TouchPhase phase)=>InputSystem.QueueStateEvent(touchScreen,new TouchState{touchId=id,position=position,phase=phase});
        static void BuildInputSteps()
        {
            steps=new();Add(Clear);Add(Baseline);
            Add(()=>{keyboard=InputSystem.AddDevice<Keyboard>("Exploration QA Keyboard");mouse=InputSystem.AddDevice<Mouse>("Exploration QA Mouse");Root.CameraController.PublicControlsEnabled=true;Root.CameraController.SetExplorePose(45,38,14,true);Root.InputRouter.WorldTapped+=_=>taps++;taps=0;});
            Add(()=>Keys(InputKey.Z),.2f);Add(()=>{Keys();Near(Root.CameraController.Yaw,45,"Z no longer step-rotates");});
            Add(()=>Keys(InputKey.C),.2f);Add(()=>{Keys();Near(Root.CameraController.Yaw,45,"C no longer step-rotates");Assert(!UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Any(b=>b.name.Contains("45°")||b.name=="СКИНУТИ"),"Camera rotation and reset buttons removed from native HUD");});
            Add(()=>{yawBefore=Root.CameraController.Yaw;Keys(InputKey.E);},.3f);Add(()=>{Keys();Near(Root.CameraController.Yaw,yawBefore,"E never rotates camera");Assert(Root.ui.ModalOpen,"E still interacts with Levko at original spawn");Clear();});
            Add(()=>Root.CameraController.SetExplorePose(188,70,6,true));Add(()=>Keys(InputKey.R),.7f);Add(()=>{Keys();Near(Root.CameraController.Yaw,188,"R no longer changes camera pose");Root.CameraController.SetExplorePose(45,38,14,true);});
            Add(()=>{var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="НОТАТНИК");var rt=button.GetComponent<RectTransform>();var point=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));Assert(Root.ui.PointerOverUI(point),"HUD detected by cached UI raycast");yawBefore=Root.CameraController.Yaw;Pointer(point,2);},.1f);
            Add(()=>Pointer(new Vector2(1300,500),2,new Vector2(300,-100)),.15f);Add(()=>{Pointer(new Vector2(1300,500));Near(Root.CameraController.Yaw,yawBefore,"UI-owned right drag never rotates");});
            Add(()=>Pointer(new Vector2(1300,500),2),.1f);Add(()=>Pointer(new Vector2(1400,500),2,new Vector2(100,0)),.1f);Add(()=>{Pointer(new Vector2(1400,500));Assert(Mathf.Abs(Mathf.DeltaAngle(yawBefore,Root.CameraController.Yaw))>1,"World right drag rotates");});
            Add(()=>Pointer(new Vector2(1300,500),1),.05f);Add(()=>Pointer(new Vector2(1300,500)),.1f);Add(()=>Assert(taps==1,"One world click produces one tap"));
            Add(()=>Pointer(new Vector2(1300,500),1),.05f);Add(()=>Pointer(new Vector2(1450,500),1,new Vector2(150,0)),.05f);Add(()=>Pointer(new Vector2(1450,500)),.1f);Add(()=>Assert(taps==1,"Mouse drag does not walk/interact"));
            Add(()=>{yawBefore=Root.CameraController.Yaw;Root.ui.ShowNotice("INPUT TEST","Blocking modal");Pointer(new Vector2(1300,500),2);},.1f);Add(()=>Pointer(new Vector2(1400,550),2,new Vector2(100,50)),.1f);Add(()=>{Pointer(new Vector2(1400,550));Near(Root.CameraController.Yaw,yawBefore,"Modal blocks camera");Clear();});
            Add(()=>Pointer(new Vector2(1300,500),2),.1f);Add(()=>{Root.InputRouter.CancelAll();yawBefore=Root.CameraController.Yaw;Pointer(new Vector2(1400,500),2,new Vector2(100,0));},.1f);Add(()=>{Pointer(new Vector2(1400,500));Near(Root.CameraController.Yaw,yawBefore,"Canceled drag cannot reclaim held pointer");});
            Add(()=>Root.Selection.Clear(),.15f);
            Add(()=>{Root.CameraController.SetExplorePose(45,38,14,true);Root.player.enabled=false;Root.player.transform.position=new Vector3(-43,.05f,5);Root.player.enabled=true;playerBefore=Root.player.transform.position;Keys(InputKey.W);Pointer(new Vector2(1300,500),2);},.1f);
            Add(()=>Pointer(new Vector2(1450,500),2,new Vector2(150,0)),.4f);Add(()=>{Keys();Pointer(new Vector2(1450,500));Assert(Vector3.Distance(playerBefore,Root.player.transform.position)>.2f,"Movement and camera rotation operate simultaneously");Assert(Mathf.Abs(Mathf.DeltaAngle(45,Root.CameraController.Yaw))>1,"Simultaneous camera input retained");});
            Add(()=>{touchScreen=InputSystem.AddDevice<Touchscreen>("Exploration QA Touchscreen");Root.InputRouter.TouchInputForTests=true;yawBefore=Root.CameraController.Yaw;Touch(101,WorldPoint(.65f),UnityEngine.InputSystem.TouchPhase.Began);},.1f);
            Add(()=>Touch(101,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Moved),.1f);Add(()=>Touch(101,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Ended),.1f);Add(()=>{Assert(Mathf.Abs(Mathf.DeltaAngle(yawBefore,Root.CameraController.Yaw))>1,"Real Touchscreen right drag rotates");Assert(taps==1,"Touch drag never releases a world tap");});
            Add(()=>{yawBefore=Root.CameraController.Yaw;var b=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="НОТАТНИК");var r=b.GetComponent<RectTransform>();Touch(102,RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),UnityEngine.InputSystem.TouchPhase.Began);},.1f);
            Add(()=>Touch(102,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Moved),.1f);Add(()=>Touch(102,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Ended),.1f);Add(()=>{Near(Root.CameraController.Yaw,yawBefore,"UI finger cannot become camera finger");Assert(taps==1,"UI finger cannot become ground tap");Clear();});
            Add(()=>{Root.Selection.Clear();Debug.Log("COMFORT_PINCH_START frame="+Time.frameCount+" modal="+Root.ui.ModalOpen+" left_ui="+Root.ui.PointerOverUI(WorldPoint(.65f))+" right_ui="+Root.ui.PointerOverUI(WorldPoint(.75f)));Root.CameraController.SetExplorePose(45,38,14,true);yawBefore=45;Touch(201,WorldPoint(.65f),UnityEngine.InputSystem.TouchPhase.Began);Touch(202,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Began);},.1f);
            Add(()=>{Touch(201,WorldPoint(.60f),UnityEngine.InputSystem.TouchPhase.Moved);Touch(202,WorldPoint(.80f),UnityEngine.InputSystem.TouchPhase.Moved);},.1f);
            Add(()=>{Touch(201,WorldPoint(.60f),UnityEngine.InputSystem.TouchPhase.Ended);Touch(202,WorldPoint(.80f),UnityEngine.InputSystem.TouchPhase.Ended);},.1f);
            Add(()=>{Near(Root.CameraController.Yaw,yawBefore,"Pinch never rotates");Near(Root.CameraController.Zoom,7,"Two eligible world fingers halve the lens");Assert(taps==1,"Pinch release never walks/interacts");});
            Add(()=>{var stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();var r=(RectTransform)stick.transform;joystickPoint=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));Assert(Root.ui.PointerOverUI(joystickPoint),"Joystick finger recognized as UI owner");Root.CameraController.SetExplorePose(45,38,14,true);playerBefore=Root.player.transform.position;Touch(301,joystickPoint,UnityEngine.InputSystem.TouchPhase.Began);Touch(302,WorldPoint(.65f),UnityEngine.InputSystem.TouchPhase.Began);},.1f);
            Add(()=>{Touch(301,joystickPoint+Vector2.right*90,UnityEngine.InputSystem.TouchPhase.Moved);Touch(302,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Moved);},.4f);
            Add(()=>{Touch(301,joystickPoint+Vector2.right*90,UnityEngine.InputSystem.TouchPhase.Ended);Touch(302,WorldPoint(.75f),UnityEngine.InputSystem.TouchPhase.Ended);},.1f);
            Add(()=>{Assert(Vector3.Distance(playerBefore,Root.player.transform.position)>.1f,"Real joystick touch moves while camera finger rotates");Assert(Mathf.Abs(Mathf.DeltaAngle(45,Root.CameraController.Yaw))>1,"Camera finger retained alongside UI finger");Near(Root.CameraController.Zoom,14,"Joystick finger excluded from pinch");Assert(taps==1,"Simultaneous touches never tap ground");Root.InputRouter.SendMessage("OnApplicationFocus",false);Assert(Root.ui.Joystick==Vector2.zero&&!Root.InputRouter.GestureActive,"Focus loss resets movement and gestures");});
            Add(()=>{Root.InputRouter.TouchInputForTests=false;Root.Selection.Clear();Root.CameraController.SetExplorePose(0,38,14,true);Root.player.enabled=false;Root.player.transform.position=new Vector3(-43,.05f,-15);Root.player.enabled=true;playerBefore=Root.player.transform.position;Keys(InputKey.W);},1);
            Add(()=>{Keys();float travelled=Vector2.Distance(new Vector2(playerBefore.x,playerBefore.z),new Vector2(Root.player.transform.position.x,Root.player.transform.position.z));Assert(travelled>9.5f&&travelled<12.5f,"Faster real keyboard walking covers about10.8m per second: "+travelled);evidence.Add("PLAYER_COMFORT keyboard_one_second_metres="+travelled+" speed="+GameRoot.WalkSpeed);});
            Add(()=>{InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(touchScreen);Root.CameraController.PublicControlsEnabled=false;File.WriteAllText(Folder+"/input-result.json",JsonUtility.ToJson(new Result{status="PASS",assertions=assertions,scenes=1,questSaveVersion=GameState.Current.saveVersion,publicControlsReleased=false,pixel8Accessed=false},true));SessionState.SetBool(Key,false);SessionState.SetBool(Key+"Input",false);EditorApplication.Exit(0);});
        }
        [Serializable] class Result {public string status;public int assertions,scenes,questSaveVersion;public bool publicControlsReleased,pixel8Accessed;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            try{if(EditorApplication.timeSinceStartup>deadline)throw new Exception("CAM01 review deadline");if(!Root||Root.TitleOnly||!Root.WorldReady)return;if(steps==null)BuildSteps();if(steps.Count==0)return;var step=steps.Dequeue();step.action();next=EditorApplication.timeSinceStartup+step.delay;}
            catch(Exception e){Fail(e.ToString());}
        }
    }
}
