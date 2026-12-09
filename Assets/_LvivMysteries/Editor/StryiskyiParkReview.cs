using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class StryiskyiParkReview
    {
        const string Key="StryiskyiParkReview",Dir="Builds/QA/art-refinement-12/park";
        static bool begun,capture,after,touring,tourDone;static int tourIndex;static double tourDeadline;static VirtualStick stick;static Vector3[] tour;
        [Serializable] class ReviewRoute{public DistrictPoint[] points;}static int phase;static double next;static GameRoot game;
        static readonly string[] Names={"arrival-walking","arcade-front","arcade-oblique","pond-walking","greenhouse-front","greenhouse-oblique","broad-leaf-plant","feathery-plant","palmate-plant","park-player-map","park-overview","matching-oldtown-return"};
        static StryiskyiParkReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=capture=after=touring=tourDone=false;tourIndex=0;phase=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){try{Application.runInBackground=true;StryiskyiParkChecks.Run();Directory.CreateDirectory(Dir);Seed();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/StryiskyiPark.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        static void Seed(){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=StryiskyiParkMap.Details.arrival;GameState.Current=new SaveData{scene=StryiskyiParkMap.Scene,spawnId="ch2.entry",x=p.x,y=.075f,z=p.z,positionHasHeight=true};}
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries")){File.AppendAllText(Dir+"/editor-service-warnings.txt",text+"\n"+stack+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Warp(Vector3 p){game.player.enabled=false;game.player.transform.position=p;game.player.enabled=true;game.SavePosition();}
        static void Click(string name){var button=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name==name&&b.IsInteractable()&&b.gameObject.activeInHierarchy);ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Shot(){var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+Names[phase]+"-native.png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+Names[phase]+".png");}
        static void Camera(Vector3 target,float size,float yaw,float pitch=28){game.enabled=false;var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(pitch,yaw,0);c.orthographicSize=size;c.transform.position=target-c.transform.forward*180;}
        static void Walking(Vector3 point){game.enabled=true;Warp(point);var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(38,45,0);c.orthographicSize=14;c.transform.position=point+Vector3.right*4-c.transform.forward*45;}
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=40,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static void StartTour()
        {
            var source=JsonUtility.FromJson<ReviewRoute>(File.ReadAllText("Reference/ArtWorking/StryiskyiPark/joystick-route-v1.json"));tour=source.points.Select(p=>p.Position).ToArray();var previous=game.player.transform.position;previous.y=0;
            foreach(var target in tour){int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(previous,target)*2));for(int i=0;i<=count;i++){var p=Vector3.Lerp(previous,target,(float)i/count);var hit=Physics.OverlapCapsule(p+Vector3.up*.9f,p+Vector3.up*1.8f,.7f,~0,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>c.enabled&&c is not CharacterController);if(hit)throw new Exception("Park principal1.4m route obstructed by "+hit.name+" at "+p);}previous=target;}
            File.WriteAllText(Dir+"/route-clearance.txt","PASS:1.4m physics capsule along actual source entrance crossing and principal public-footway loop at0.5m intervals.");stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));touring=true;tourDeadline=EditorApplication.timeSinceStartup+240;
        }
        static void TourTick()
        {
            if(EditorApplication.timeSinceStartup>tourDeadline)throw new Exception("Park normal joystick tour stuck "+game.player.transform.position+" waypoint "+tourIndex);
            if(tourIndex==tour.Length){stick.OnPointerUp(Pointer(Vector2.zero));touring=false;tourDone=true;File.WriteAllText(Dir+"/actual-joystick-tour.txt","PASS: real Canvas joystick crossed the source entrance arcade both directions and traversed the mapped principal footway loop. No actor pose or controller movement writes during this tour.");next=EditorApplication.timeSinceStartup+2;return;}
            var delta=tour[tourIndex]-game.player.transform.position;delta.y=0;if(delta.magnitude<.55f){tourIndex++;return;}delta.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,f))));
        }
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;
            if(!begun){begun=true;Seed();typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            if(touring){TourTick();return;}
            if(capture){Shot();capture=false;after=true;phase++;next=EditorApplication.timeSinceStartup+2;return;}
            if(after){after=false;if(phase==1&&!tourDone){StartTour();return;}if(phase==11){game.Travel("OldTown","ch2.park.return");next=EditorApplication.timeSinceStartup+7;return;}if(phase==Names.Length){if(GameState.Current.chapterFlags.Count!=0||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Duplicate framework or park quest reward");File.WriteAllText(Dir+"/result.txt","PASS: actual joystick principal source-path/arcade tour and1.4m corridor, diagnostic native-pixel arcade/greenhouse/pond/plant/map artwork, matching OldTown return, one framework and no mission rewards. Source controls/routes and exact APK acceptance remain separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}}
            var d=StryiskyiParkMap.Details;
            if(phase==0)Walking(d.arrival.Position);
            if(phase==1)Camera(d.gate.Position+Vector3.up*2.7f,11,d.yaw+180);
            if(phase==2)Camera(d.gate.Position+Vector3.up*2.7f,12,d.yaw+215);
            if(phase==3)Walking(new Vector3(-118,.075f,-1683));
            if(phase==4)Camera(new Vector3(-208,2.5f,-1690),15,305);
            if(phase==5)Camera(new Vector3(-208,2.5f,-1690),15,350);
            if(phase==6)Walking(new Vector3(-104,.075f,-1693));
            if(phase==7)Walking(new Vector3(-116,.075f,-1743));
            if(phase==8)Walking(new Vector3(-230,.075f,-1783));
            if(phase==9){game.enabled=true;Click("МАПА");Click("ПАРК");Canvas.ForceUpdateCanvases();var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(!map.PlayerVisible)throw new Exception("Park player missing from source district map");}
            if(phase==10){Click("ДО МІСТА");Camera(new Vector3(-170,0,-1700),110,20,48);}
            if(phase==11){if(game.sceneKind!=SceneKind.OldTown)return;if(Vector3.Distance(game.player.transform.position,d.townReturn.Position)>.3f)throw new Exception("Wrong park return");}
            capture=true;next=EditorApplication.timeSinceStartup+3;
        }
    }
}
