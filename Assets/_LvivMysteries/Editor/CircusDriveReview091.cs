using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LvivMysteries.Editor
{
    public static partial class CircusUpgradeReview091
    {
        static readonly List<Vector3> route=new();static int waypoint,notices;static VirtualStick stick;static Vector3 priorPosition,stuckPosition;
        static int lastLoggedFrame;static double stuckSince,driveStarted;static float driven,maximumSpeed;static CameraStateSnapshot walkingCamera;static string cameraPrefs;
        static PointerEventData Pointer(Vector2 input)
        {
            var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=194,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+input*stick.TravelRadius))};
        }
        static void Click(string name)
        {
            var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()&&b.name==name);
            ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
        }
        static void DriveTick()
        {
            var d=CircusAreaDefinition.Current;
            switch(phase)
            {
                case 100:
                    Place(new Vector3(0,0,-10),45,38,14);game.CameraController.FlushPreferences();walkingCamera=game.CameraController.Capture();cameraPrefs=JsonUtility.ToJson(game.CameraController.Preferences);
                    stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();Check(stick,"Public joystick found");phase++;next=EditorApplication.timeSinceStartup+.5;break;
                case 101:
                    game.Interact();Check(game.IsRiding,"World interaction boards car");Check(Mathf.Abs(game.player.radius-1.3f)<.001f,"Vehicle collision footprint enabled");
                    route.Clear();var main=d.paths[0];var avenue=d.paths[1];var garden=d.paths[2];route.Add(new Vector3(0,0,-15));
                    for(int i=avenue.Count-1;i>=0;i--)if(avenue.Point(i).x<0)route.Add(avenue.Point(i));
                    int Nearest(Vector3 p)=>Enumerable.Range(0,main.Count-1).OrderBy(i=>(main.Point(i)-p).sqrMagnitude).First();
                    int west=Nearest(new Vector3(-74,0,-15));
                    for(int lap=0;lap<3;lap++)for(int j=0;j<main.Count-1;j++)route.Add(main.Point((west+j)%(main.Count-1)));
                    route.Add(main.Point(west));for(int i=0;i<avenue.Count;i++)route.Add(avenue.Point(i));for(int i=avenue.Count-1;i>=0;i--)route.Add(avenue.Point(i));
                    int join=Nearest(garden.Point(0));for(int i=west;i!=join;i=(i+1)%(main.Count-1))route.Add(main.Point(i));route.Add(main.Point(join));
                    for(int i=0;i<garden.Count;i++)route.Add(garden.Point(i));int exit=Nearest(garden.Point(garden.Count-1));
                    for(int i=exit;i!=west;i=(i+1)%(main.Count-1))route.Add(main.Point(i));route.Add(main.Point(west));
                    for(int i=0;i<avenue.Count;i++)if(avenue.Point(i).x<=0)route.Add(avenue.Point(i));
                    waypoint=notices=0;driven=maximumSpeed=0;priorPosition=stuckPosition=game.player.transform.position;driveStarted=stuckSince=EditorApplication.timeSinceStartup;
                    stick.OnPointerDown(Pointer(Vector2.zero));phase++;break;
                case 102:
                    if(game.ui.ModalOpen){stick.OnPointerUp(Pointer(Vector2.zero));Click("ДОБРЕ");notices++;next=EditorApplication.timeSinceStartup+.3;phase=103;break;}
                    var position=game.player.transform.position;driven+=Vector3.Distance(position,priorPosition);priorPosition=position;maximumSpeed=Mathf.Max(maximumSpeed,game.Ride.Speed);
                    while(waypoint<route.Count&&Vector2.Distance(new Vector2(position.x,position.z),new Vector2(d.Origin.x+route[waypoint].x,d.Origin.z+route[waypoint].z))<3.2f)waypoint++;
                    if(waypoint==route.Count)
                    {stick.OnPointerUp(Pointer(Vector2.zero));Check(driven>1500,"Multiple laps and both connecting routes driven");Check(maximumSpeed>15.8f,"Reached new top speed");phase=104;next=EditorApplication.timeSinceStartup+1;break;}
                    var delta=d.Origin+route[waypoint]-position;delta.y=0;var direction=delta.normalized;
                    var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();
                    float angle=Vector3.Angle(game.Ride.Station.car.forward,direction);float strength=angle>45?.55f:1;stick.OnDrag(Pointer(new Vector2(Vector3.Dot(direction,right),Vector3.Dot(direction,forward))*strength));
                    if(Vector3.Distance(position,stuckPosition)>1){stuckPosition=position;stuckSince=EditorApplication.timeSinceStartup;}
                    if(EditorApplication.timeSinceStartup-stuckSince>7)throw new Exception("Nearby colliders: "+string.Join(" | ",Physics.OverlapSphere(position+Vector3.up,3,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore).Where(c=>c!=game.player).Select(c=>c.name+" "+c.bounds))+"\n"+$"Drive stuck at waypoint {waypoint}/{route.Count}, local {position-d.Origin}, target {route[waypoint]}, speed {game.Ride.Speed}");
                    if(Time.frameCount%90==0&&lastLoggedFrame!=Time.frameCount){lastLoggedFrame=Time.frameCount;File.AppendAllText(Out+"/drive-positions.txt",$"{EditorApplication.timeSinceStartup-driveStarted:F2} waypoint={waypoint}/{route.Count} position={position-d.Origin} speed={game.Ride.Speed:F2} metres={driven:F1}\n");}
                    break;
                case 103:if(notices==1)RequestFrames("circus-driving");stick.OnPointerDown(Pointer(Vector2.zero));phase=102;stuckSince=EditorApplication.timeSinceStartup;break;
                case 104:
                    Check(FramesComplete("circus-driving"),"Three warm driving measurements finished");Check(game.Ride.Speed<.001f,"Release brakes to rest");Check(notices==1&&GameState.Current.evidence.Count(e=>e=="circus.ride.postcard")==1,"One postcard after repeated laps");
                    Capture("driving-loop-complete");game.CameraController.Orbit(new Vector2(70,12));game.Ride.StopForInterruption();Check(game.Ride.Speed==0,"Modal interruption stops speed");
                    Click("Оглянути");Check(!game.IsRiding&&Mathf.Abs(game.player.radius-.45f)<.001f&&Mathf.Abs(game.player.height-1.8f)<.001f,"Exit restores walking motor");
                    Check(Vector3.Distance(game.player.transform.position,d.Arrival)<.2f,"Exit returns to rental arrival");Check(Mathf.Abs(Mathf.DeltaAngle(game.CameraController.Yaw,walkingCamera.yaw))<.01f&&Mathf.Abs(game.CameraController.Zoom-walkingCamera.targetSize)<.01f,"Walking camera restored");
                    Check(JsonUtility.ToJson(game.CameraController.Preferences)==cameraPrefs,"Temporary driving camera does not change preferences");
                    Place(new Vector3(0,0,-10),45,38,14);phase++;next=EditorApplication.timeSinceStartup+.5;break;
                case 105:
                    game.Interact();Check(game.IsRiding&&game.Ride.Station.markers.All(t=>t.gameObject.activeSelf),"Repeat ride resets markers");game.SavePosition();
                    Check(Vector3.Distance(new Vector3(GameState.Current.x,GameState.Current.y,GameState.Current.z),d.Arrival)<.1f,"Interrupted ride saves safe walking spawn");
                    Check(GameState.Load(),"Saved ride reloads");SceneManager.LoadScene("CircusPlaza");phase++;next=EditorApplication.timeSinceStartup+6;break;
                case 106:
                    Check(!game.IsRiding&&Vector3.Distance(game.player.transform.position,d.Arrival)<.25f,"Reload recovers on foot");Check(GameState.Current.evidence.Count(e=>e=="circus.ride.postcard")==1,"Postcard persists once");Capture("restart-safe-arrival");
                    File.WriteAllText(Out+"/drive-result.json",JsonUtility.ToJson(new DriveResult{pass=true,metres=driven,maxSpeed=maximumSpeed,waypoints=route.Count,notices=notices,seconds=(float)(EditorApplication.timeSinceStartup-driveStarted)},true));phase=200;break;
            }
        }
        [Serializable] sealed class DriveResult{public bool pass;public float metres,maxSpeed,seconds;public int waypoints,notices;}
    }
}
