using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
 public static partial class CircusUpgradeReview091
 {
  static int walkEnd,artIndex;static double walkStart;static Vector3 contactStart;static int observed;
  static void RequestFrames(string id){File.WriteAllText(Out+"/saves/qa-frame-request.json",JsonUtility.ToJson(new RawFrameCapture.Request{id=id,scene="CircusPlaza",warmupSeconds=20,durationSeconds=30,samples=3}));}
  static bool FramesComplete(string id){var p=Out+"/saves/qa-frame-status.json";if(!File.Exists(p))return false;var s=JsonUtility.FromJson<RawFrameCapture.Status>(File.ReadAllText(p));if(s.id!=id)return false;if(s.phase=="aborted")throw new Exception(s.message);return s.phase=="complete";}
  static void InputTowards(Vector3 world,float amount=1){var delta=world-game.player.transform.position;delta.y=0;delta.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var r=game.worldCamera.transform.right;r.y=0;r.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,r),Vector3.Dot(delta,f))*amount));}
  static void AcceptanceTick()
  {
   var d=CircusAreaDefinition.Current;
   switch(phase)
   {
    case 200:
     Place(new Vector3(0,0,-15),45,38,14);stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();walkEnd=0;walkStart=EditorApplication.timeSinceStartup;RequestFrames("circus-walking");stick.OnPointerDown(Pointer(Vector2.zero));phase++;break;
    case 201:
     var target=d.Origin+new Vector3(walkEnd==0?-10:10,0,-15);if(Vector3.Distance(game.player.transform.position,target)<1)walkEnd=1-walkEnd;InputTowards(target);
     if(FramesComplete("circus-walking")){stick.OnPointerUp(Pointer(Vector2.zero));Check(EditorApplication.timeSinceStartup-walkStart>110,"Capture-free walking measurements");Place(new Vector3(0,0,-10),45,38,14);phase++;next=EditorApplication.timeSinceStartup+.6;}break;
    case 202:
     game.Interact();Check(game.IsRiding,"Repeated entry after restart");contactStart=game.player.transform.position;stick.OnPointerDown(Pointer(Vector2.zero));phase++;next=EditorApplication.timeSinceStartup+.2;break;
    case 203:
     InputTowards(d.Origin+new Vector3(0,0,-100));if(game.player.transform.position.z-d.origin[1]<-26&&game.Ride.Speed<.3f){stick.OnPointerUp(Pointer(Vector2.zero));Check(d.Driveable(game.player.transform.position,1.3f),"Boundary contact stays on driving ground");Capture("car-boundary-stop");phase++;next=EditorApplication.timeSinceStartup+.5;}break;
    case 204:
     game.SendMessage("OnApplicationPause",true);Check(game.Ride.Speed==0,"Application pause stops drive");game.SendMessage("OnApplicationPause",false);game.Ride.Tick(Vector2.up,1);Check(game.Ride.Speed==0,"Held input blocked after pause");game.Ride.Tick(Vector2.zero,.03f);
     game.ui.ShowNotice("ПЕРЕВІРКА ПАУЗИ","Рух зупинено");Check(game.Ride.Speed==0,"Modal stops drive");Click("ДОБРЕ");game.FinishCircusRide();Check(!game.IsRiding,"Repeated exit works");artIndex=0;phase=210;break;
    case 210:
     if(artIndex<d.buildings.Length*2){int index=artIndex/2;var b=d.buildings[index];var offset=Quaternion.Euler(0,b.yaw,0)*new Vector3(artIndex%2==0?-10:10,0,-13);Place(b.Position+offset,b.yaw+(artIndex%2==0?35:-35),38,14);phase++;next=EditorApplication.timeSinceStartup+1.5;break;}
     if(artIndex==16)Place(new Vector3(-55,0,-10),25,45,17);
     else if(artIndex==17)Place(new Vector3(52,0,13),5,38,14);
     else if(artIndex==18)Place(new Vector3(36,0,-32),0,38,14);
     else if(artIndex==19)Place(new Vector3(0,0,54),180,38,22);
     else if(artIndex==20)Place(new Vector3(0,0,54),0,38,18);
     else{GameState.Current.scene="CircusPlaza";GameState.Current.spawnId="ch2.entry";GameState.Current.x=d.origin[0]+10;GameState.Current.z=d.origin[1]-10;GameState.Current.y=.05f;GameState.Save();GameState.Load();SceneManager.LoadScene("CircusPlaza");phase=220;next=EditorApplication.timeSinceStartup+5;break;}
     phase++;next=EditorApplication.timeSinceStartup+1.5;break;
    case 211:Capture(artIndex<16?"facade-"+(artIndex/2+1)+"-"+(artIndex%2==0?"left":"right"):new[]{"pond-garden","pergola","park-cafe","circus-rear","circus-cutaway"}[artIndex-16]);artIndex++;phase=210;break;
    case 220:
     Check(!game.IsRiding&&d.Contains(game.player.transform.position.x,game.player.transform.position.z),"Legacy Circus save position remains usable");Check(game.Navigation&&game.Navigation.Ready,"Prepared walking navigation ready");
     Click("ДО ЦЕНТРУ");phase++;next=EditorApplication.timeSinceStartup+3;break;
    case 221:
     if(game.sceneKind!=SceneKind.OldTown||!game.WorldReady)return;Check(!game.IsRiding,"Return to centre on foot");Capture("return-rynok");File.WriteAllText(Out+"/acceptance-result.json","{\"pass\":true,\"pixel8Accessed\":false}");Finish();break;
   }
  }
 }
}
