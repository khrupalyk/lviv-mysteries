#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    // Read-only development diagnostics for black-box touch QA. No commands or clue grants.
    public class ReviewTelemetry:MonoBehaviour
    {
        [Serializable] public class ButtonInfo {public string text;public float x,y;public bool enabled;}
        [Serializable] public class MapPinInfo {public string id;public float x,y;}
        [Serializable] public class ActionInfo {public string id,objectId;public float x,y,z,range;}
        [Serializable] public class TramInfo {public int direction,service;public string phase;public float distance,speed,doors,x,y,z;public bool held;}
        [Serializable] public class Snapshot {public bool circusRiding;public float circusSpeed,circusHeading;public int circusCheckpoint;public bool gestureEnhanced,gestureInputEnabled,gestureInputAllowed,gestureActive,gestureUIBlocked;public int gestureScreen,gestureContacts;public int[] gestureContactScreens;public bool trafficPaused;public float trafficSeconds,trafficNextDue;public int trafficActive,trafficDepartures,trafficRetirements,trafficBells,trafficPassengers,trafficReservations;public TramInfo[] trams;public string version,scene,nearest,nearestObjectId,runId;public float x,y,z,stickX,stickY,stickCenterX,stickCenterY,stickRadius,mapZoom,mapPlayerOffset,allocatedMb,reservedMb,managedMb;public int width,height,mytnaPhase,mytnaConfirmedSteps;public float mytnaElapsed,wallCell,wallOriginX,wallOriginY;public int wallSelected,wallPlaced;public bool wallEditable,castleEditable,castleGuides;public int castleAlignment;public float castleDragX,castleDragY,castleDragStep;public float[] wallModelPoses;public bool titleOnly,worldReady,preparedEnvironment;public float[] cameraPosition;public int worldRenderers;public bool modal,overview,playerArtVisible,mapPlayerVisible;public int mapPins,mapHelperLabels;public bool mapHelpersFit;public float cameraSize,benchSeatAngle,benchLeftSlide,benchRightSlide;public float[] cameraRotation;public int[] chocolateVisualStages;public ButtonInfo[] buttons;public ActionInfo[] actions;public MapPinInfo[] mapTargets;public string[] flags,chocolateFlags,chocolateSequence;}
        [Serializable] public class Shape {public float[] polygon;public float x,z,radius,minY,maxY;}
        [Serializable] public class Geometry {public string scene,version,runId;public Shape[] blockers;}
        static readonly string RunId=Guid.NewGuid().ToString("N");
        GameRoot root;float next;bool geometryWritten,worldCached;
        ChocolateVisual[] chocolateVisuals=Array.Empty<ChocolateVisual>();
        BambetliBenchVisual bench;ArsenalBoardVisual wallModel;
        void Start(){root=GetComponent<GameRoot>();}
        void CacheWorld()
        {
            if(worldCached||!root.WorldReady)return;
            // Immutable scene-owned visual references are resolved once after
            // construction; dynamic puzzle graphics remain scoped to the UI.
            if(root.chocolate)chocolateVisuals=FindObjectsByType<ChocolateVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            if(root.sceneKind==SceneKind.NaBambetli)bench=FindObjectsByType<BambetliBenchVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault();
            if(root.sceneKind==SceneKind.ArsenalExhibit)wallModel=FindObjectsByType<ArsenalBoardVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault();
            worldCached=true;
        }
        void LateUpdate()
        {
            if(root==null||root.player==null||root.ui==null||Time.unscaledTime<next)return;next=Time.unscaledTime+.5f;
            try
            {
                CacheWorld();var uiRoot=root.ui.TelemetryCanvasRoot;if(!uiRoot)return;
                var buttons=new List<ButtonInfo>();foreach(var b in uiRoot.GetComponentsInChildren<Button>())if(b.gameObject.activeInHierarchy)
                {var rect=b.GetComponent<RectTransform>();var pos=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));buttons.Add(new ButtonInfo{text=b.name,x=pos.x,y=Screen.height-pos.y,enabled=b.IsInteractable()});}
                var actions=new List<ActionInfo>();foreach(var a in root.TelemetryActions)if(a&&a.gameObject.activeInHierarchy)actions.Add(new ActionInfo{id=ChapterInteractionAdapter.Id(a)??a.stableId,objectId=a.stableId,x=a.transform.position.x,y=a.transform.position.y,z=a.transform.position.z,range=a.range});
                var p=root.player.transform.position;var map=uiRoot.GetComponentInChildren<DistrictMapGraphic>();var stick=root.ui.TelemetryStick;var stickRect=stick?(RectTransform)stick.transform:null;var stickCenter=stick?RectTransformUtility.WorldToScreenPoint(null,stickRect.TransformPoint(stickRect.rect.center)):Vector2.zero;float stickRadius=stick?Vector2.Distance(stickCenter,RectTransformUtility.WorldToScreenPoint(null,stickRect.TransformPoint(stickRect.rect.center+Vector2.right*stick.TravelRadius))):0;var mapPosition=GameState.Current==null?Vector3.zero:ChapterTwoMap.DistrictPosition(GameState.Current);var s=new Snapshot{worldReady=root.WorldReady,preparedEnvironment=root.UsesPreparedEnvironment,cameraPosition=new[]{root.worldCamera.transform.position.x,root.worldCamera.transform.position.y,root.worldCamera.transform.position.z},titleOnly=root.TitleOnly,worldRenderers=root.BuiltWorldRenderers,runId=RunId,version=Application.version,scene=root.sceneKind.ToString(),allocatedMb=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f,reservedMb=UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()/1048576f,managedMb=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()/1048576f,stickCenterX=stickCenter.x,stickCenterY=Screen.height-stickCenter.y,stickRadius=stickRadius,mapPins=map?map.VisibleLocationCount:0,mapPlayerVisible=map&&map.PlayerVisible,mapZoom=map?map.ViewZoom:0,mapPlayerOffset=map?Vector2.Distance(map.Project(mapPosition.x,mapPosition.z),map.rectTransform.rect.center):0,stickX=root.ui.Joystick.x,stickY=root.ui.Joystick.y,nearestObjectId=root.CurrentAction==null?"":root.CurrentAction.stableId,nearest=root.CurrentAction==null?"":ChapterInteractionAdapter.Id(root.CurrentAction)??root.CurrentAction.stableId,x=p.x,y=p.y,z=p.z,width=Screen.width,height=Screen.height,modal=root.ui.ModalOpen,overview=root.overview,playerArtVisible=root.player.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled),cameraSize=root.worldCamera.orthographicSize,cameraRotation=new[]{root.worldCamera.transform.eulerAngles.x,root.worldCamera.transform.eulerAngles.y,root.worldCamera.transform.eulerAngles.z},chocolateVisualStages=chocolateVisuals.Where(v=>v&&v.gameObject.activeInHierarchy&&v.GetComponentsInChildren<Renderer>().Any(r=>r.enabled)).Select(v=>v.stage).OrderBy(x=>x).ToArray(),buttons=buttons.ToArray(),actions=actions.ToArray(),flags=GameState.Current?.chapterFlags.ToArray()??Array.Empty<string>(),chocolateFlags=GameState.Current?.chocolateFlags.ToArray()??Array.Empty<string>(),chocolateSequence=GameState.Current?.chocolateSequence.ToArray()??Array.Empty<string>()};
                if(root.Ride){s.circusRiding=root.IsRiding;s.circusSpeed=root.Ride.Speed;s.circusCheckpoint=root.Ride.Checkpoint;s.circusHeading=root.Ride.Station.car.eulerAngles.y;}
                s.gestureEnhanced=UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.enabled;s.gestureInputEnabled=root.InputRouter&&root.InputRouter.isActiveAndEnabled&&root.CameraController.PublicControlsEnabled;s.gestureInputAllowed=root.ExplorationInputAllowed;s.gestureActive=root.InputRouter&&root.InputRouter.GestureActive;s.gestureScreen=UnityEngine.InputSystem.Touchscreen.current?.deviceId??-1;if(s.gestureEnhanced){s.gestureContacts=UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count;s.gestureContactScreens=UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Select(t=>t.screen.deviceId).Distinct().ToArray();}else s.gestureContactScreens=Array.Empty<int>();s.gestureUIBlocked=root.ui.PointerOverUI(new Vector2(Screen.width*.7f,Screen.height*.5f));
                if(root.Trams){var t=root.Trams;s.trafficPaused=t.Suspended;s.trafficSeconds=t.ActiveSeconds;s.trafficNextDue=t.NextDue;s.trafficActive=t.ActiveCount;s.trafficDepartures=t.Departures;s.trafficRetirements=t.Retirements;s.trafficBells=t.Bells;s.trafficPassengers=t.PassengerCount;s.trafficReservations=t.ReservationCount;s.trams=Enumerable.Range(0,2).Select(i=>{var v=t.VehicleTransform(i).position;return new TramInfo{direction=i,service=t.VehicleService(i),phase=t.Phase(i).ToString(),distance=t.VehicleDistance(i),speed=t.VehicleSpeed(i),doors=t.DoorBlend(i),x=v.x,y=v.y,z=v.z,held=t.VehicleHeld(i)};}).ToArray();}
                if(bench&&bench.gameObject.activeInHierarchy){s.benchSeatAngle=bench.LidAngle;s.benchLeftSlide=bench.LeftSlide;s.benchRightSlide=bench.RightSlide;}
                var mytna=GameState.Current?.chapterTwo?.quests?.FirstOrDefault(q=>q.id=="SIDE_MYTNA_001");if(mytna!=null){s.mytnaPhase=mytna.activityPhase;s.mytnaElapsed=mytna.activityElapsed;s.mytnaConfirmedSteps=new ChapterTwoQuestService(GameState.Current).MytnaSteps;}
                var wall=uiRoot.GetComponentInChildren<ArsenalBoardGraphic>();if(wall){var a=RectTransformUtility.WorldToScreenPoint(null,wall.rectTransform.TransformPoint(wall.CellPoint(0,0)));var b=RectTransformUtility.WorldToScreenPoint(null,wall.rectTransform.TransformPoint(wall.CellPoint(1,0)));s.wallOriginX=a.x;s.wallOriginY=Screen.height-a.y;s.wallCell=Vector2.Distance(a,b);s.wallSelected=wall.selected;s.wallEditable=wall.editable;}
                var castle=uiRoot.GetComponentInChildren<CastleAlignmentGraphic>();if(castle){var center=RectTransformUtility.WorldToScreenPoint(null,castle.rectTransform.TransformPoint(castle.PictureRect.center));var step=RectTransformUtility.WorldToScreenPoint(null,castle.rectTransform.TransformPoint(castle.PictureRect.center+Vector2.right*castle.PictureRect.width*CastleFolkEvidence.Data.step));s.castleAlignment=castle.offset;s.castleEditable=castle.editable;s.castleGuides=castle.guides;s.castleDragX=center.x;s.castleDragY=Screen.height-center.y;s.castleDragStep=Vector2.Distance(center,step);}
                var wallProgress=GameState.Current?.chapterTwo?.quests?.FirstOrDefault(q=>q.id=="ARSENAL_WALLS")?.puzzles?.FirstOrDefault(p=>p.id=="ARSENAL_FIT_WALLS");s.wallPlaced=Enumerable.Range(0,5).Count(i=>ArsenalBoimEvidence.Pose(wallProgress,i).placed);if(wallModel&&wallModel.gameObject.activeInHierarchy&&wallModel.pieces?.Length==5)s.wallModelPoses=wallModel.pieces.SelectMany(t=>new[]{t.localPosition.x,t.localPosition.z,t.localEulerAngles.y}).ToArray();
                if(map){s.mapTargets=ChapterTwoMap.Locations.Where(p=>p.enabled&&DistrictMapGraphic.InArea(p,GameState.Current.mapArea)&&map.rectTransform.rect.Contains(map.Project(p.x,p.z))).Select(p=>{var point=RectTransformUtility.WorldToScreenPoint(null,map.rectTransform.TransformPoint(map.Project(p.x,p.z)));return new MapPinInfo{id=p.id,x=point.x,y=Screen.height-point.y};}).ToArray();var helpers=uiRoot.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Where(t=>t.name=="Map selection legend"||t.name=="Map instructions").ToArray();s.mapHelperLabels=helpers.Length;s.mapHelpersFit=helpers.Length==2&&helpers.All(t=>t.textInfo.characterCount>0&&t.GetPreferredValues(t.text,t.rectTransform.rect.width,float.PositiveInfinity).y<=t.rectTransform.rect.height+.5f);}
                Write("qa-telemetry.json",JsonUtility.ToJson(s));
                if(!geometryWritten&&root.WorldReady){Physics.SyncTransforms();var shapes=new List<Shape>();foreach(var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
                    {
                        if(!c.enabled||c.isTrigger||c is CharacterController||(root.sceneKind!=SceneKind.HighCastleViewpoint&&(c.bounds.min.y>2||c.bounds.max.y<.3f)))continue;
                        if(c is BoxCollider box){var points=new List<float>();foreach(var v in new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),new Vector3(-.5f,0,.5f)}){var w=box.transform.TransformPoint(box.center+Vector3.Scale(v,box.size));points.Add(w.x);points.Add(w.z);}shapes.Add(new Shape{polygon=points.ToArray(),minY=c.bounds.min.y,maxY=c.bounds.max.y});}
                        else if(c is SphereCollider sphere){var w=sphere.transform.TransformPoint(sphere.center);shapes.Add(new Shape{x=w.x,z=w.z,radius=sphere.radius*Mathf.Max(sphere.transform.lossyScale.x,sphere.transform.lossyScale.z),minY=c.bounds.min.y,maxY=c.bounds.max.y});}
                    }
                    Write("qa-geometry-"+root.sceneKind+".json",JsonUtility.ToJson(new Geometry{scene=root.sceneKind.ToString(),version=Application.version,runId=RunId,blockers=shapes.ToArray()}));geometryWritten=true;
                }
            }
            catch(Exception e){Debug.LogWarning("Read-only QA telemetry unavailable: "+e.Message);enabled=false;}
        }
        static void Write(string name,string json){var path=Path.Combine(Application.persistentDataPath,name);File.WriteAllText(path+".tmp",json);if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);}
    }
}
#endif
