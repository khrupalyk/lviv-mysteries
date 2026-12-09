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
    [InitializeOnLoad] public static class LychakivArchiveReview
    {
        const string Key="LychakivArchiveReview",Dir="Builds/QA/art-refinement-13/archive";
        static GameRoot game;static VirtualStick stick;static bool begun,touring,capture,after,tourDone;static int phase,index,noticePhase;static double next,deadline;static Vector3 beforeView;
        static readonly string[] Names={"archive-arrival-walking","carved-counter-walking","cabinet-and-window-corner","reading-lamps","fictional-archive-overview","archive-source-entrance-map","source-approach-walking","gateway-front","gateway-left-oblique","gateway-right-oblique","gate-walking","matching-oldtown-return"};
        static readonly Vector3[] Tour={new(0,0,-6.5f),new(-6,0,-5.2f),new(-3.85f,0,-5.2f),new(-3.85f,0,0),new(-3.85f,0,2.3f),new(-7,0,2.3f),new(-3.85f,0,2.3f),new(-3.85f,0,5.8f),new(0,0,5.8f),new(3.85f,0,5.8f),new(3.85f,0,2.3f),new(7,0,2.3f),new(3.85f,0,2.3f),new(3.85f,0,-1),new(3.85f,0,-5.2f),new(6,0,-5.2f),new(0,0,-6.5f)};
        static LychakivArchiveReview(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=touring=capture=after=tourDone=false;phase=index=noticePhase=0;next=EditorApplication.timeSinceStartup+7;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            try{Application.runInBackground=true;Directory.CreateDirectory(Dir);LychakivArchiveChecks.Run();foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);Seed();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/LychakivArchive.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Seed(){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene=LychakivArchiveMap.Scene,spawnId="ch2.entry",x=0,y=.075f,z=-7.5f,positionHasHeight=true};}
        static void Log(string text,string stack,LogType type){if(text.StartsWith("UnityConnectWebRequestException:")&&stack.Contains("UnityEditor.Connect.")&&!stack.Contains("LvivMysteries")){File.AppendAllText(Dir+"/editor-service-warnings.txt",text+"\n"+stack+"\n");return;}if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Click(string name){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(x=>x.name==name&&x.IsInteractable()&&x.gameObject.activeInHierarchy);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Shot(string name)
        {
            var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",texture.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");
        }
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=41,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static void StartTour()
        {
            var previous=game.player.transform.position;previous.y=0;foreach(var target in Tour){int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(previous,target)*2));for(int i=0;i<=count;i++){var p=Vector3.Lerp(previous,target,(float)i/count);var hit=Physics.OverlapCapsule(p+Vector3.up*.9f,p+Vector3.up*1.8f,.7f,~0,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>c.enabled&&c is not CharacterController);if(hit)throw new Exception("Archive1.4m route blocked by "+hit.name+" at "+p);}previous=target;}
            File.WriteAllText(Dir+"/route-clearance.txt","PASS:1.4m capsule sampled each0.5m along entry, both display lanes, four illustration branches, counter bypass and archivist approach.");stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));touring=true;deadline=EditorApplication.timeSinceStartup+160;
        }
        static void TourTick()
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Archive joystick tour stuck at "+game.player.transform.position+" waypoint "+index);
            if(noticePhase==1){Shot("illustration-"+DisplayIndex()+"-notice");Click("ОГЛЯНУТИ ІЛЮСТРАЦІЮ");if(!game.overview)throw new Exception("Interior illustration view did not open");beforeView=game.player.transform.position;stick.OnPointerDown(Pointer(Vector2.one));noticePhase=2;next=EditorApplication.timeSinceStartup+1;return;}
            if(noticePhase==2){stick.OnPointerUp(Pointer(Vector2.zero));if(Vector3.Distance(beforeView,game.player.transform.position)>.05f)throw new Exception("Illustration view allowed player movement");Shot("illustration-"+DisplayIndex()+"-view");Click("ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ");if(game.overview||!game.player.GetComponentInChildren<SpriteRenderer>().enabled)throw new Exception("Interior illustration did not restore walking/player");noticePhase=0;index++;stick.OnPointerDown(Pointer(Vector2.zero));next=EditorApplication.timeSinceStartup+.5f;return;}
            if(noticePhase==3){Click("ДОБРЕ");noticePhase=0;index++;stick.OnPointerDown(Pointer(Vector2.zero));return;}
            if(index==Tour.Length){stick.OnPointerUp(Pointer(Vector2.zero));touring=false;tourDone=true;File.WriteAllText(Dir+"/actual-joystick-tour.txt","PASS: real Canvas joystick traversed both reading-display lanes, all four distinct contextual illustration inspections/views, archivist and counter bypass. Modal joystick input blocked and walking/player restored. No pose/controller writes during this tour.");next=EditorApplication.timeSinceStartup+2;return;}
            var delta=Tour[index]-game.player.transform.position;delta.y=0;if(delta.magnitude<.45f){int display=DisplayIndex();bool npc=index==8;if(display>=0||npc){stick.OnPointerUp(Pointer(Vector2.zero));string expected=npc?"map.lychakiv.archivist":"map.lychakiv.illustration."+display;if(!game.CurrentAction||game.CurrentAction.stableId!=expected)throw new Exception("Wrong contextual action at waypoint "+index+": "+(game.CurrentAction?game.CurrentAction.stableId:"none"));Click("Оглянути");noticePhase=npc?3:1;next=EditorApplication.timeSinceStartup+.7f;return;}index++;return;}
            delta.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,right),Vector3.Dot(delta,f))));
        }
        static int DisplayIndex()=>index==1?0:index==5?2:index==11?3:index==15?1:-1;
        static void Warp(Vector3 p){game.player.enabled=false;game.player.transform.position=p;game.player.enabled=true;game.SavePosition();}
        static void Camera(Vector3 target,float size,float yaw,float pitch=32){game.enabled=false;var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(pitch,yaw,0);c.orthographicSize=size;c.transform.position=target-c.transform.forward*180;}
        static void Tick()
        {
            try{
                game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(game&&phase>=7&&phase<=9){var gate=GameObject.Find("Original Lychakiv game gateway at source foot gate1630255425");if(gate)game.FadeLandmarkForeground(gate.transform);}if(!game||EditorApplication.timeSinceStartup<next)return;
                if(!begun){begun=true;Seed();typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
                if(touring){TourTick();return;}
                if(capture){Shot(Names[phase]);capture=false;after=true;phase++;next=EditorApplication.timeSinceStartup+1.5f;return;}
                if(after){after=false;if(phase==1&&!tourDone){StartTour();return;}if(phase==6){Click("ДО МІСТА");game.Travel(LychakivArchiveMap.Area,"ch2.entry");next=EditorApplication.timeSinceStartup+6;return;}if(phase==11){game.Travel("OldTown","ch2.lychakiv.return");next=EditorApplication.timeSinceStartup+7;return;}if(phase==Names.Length){if(GameState.Current.chapterFlags.Count!=0||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Duplicate framework or premature mission rewards");File.WriteAllText(Dir+"/result.txt","PASS: Canvas joystick route and four contextual illustrated inspections;1.4m lane clearance; modal blocking and view restore; original archive native-pixel detail and source gate front/both oblique views; city-map entrance anchor and matching OldTown return. Exact-APK native acceptance remains separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}}
                if(phase==1){game.enabled=true;Warp(new Vector3(0,.075f,-.8f));}
                if(phase==2)Camera(new Vector3(5.7f,3.3f,6),9,45,30);
                if(phase==3)Camera(new Vector3(-5.9f,1.5f,-3.1f),5,25,35);
                if(phase==4)Camera(new Vector3(0,2,1),16,45,40);
                if(phase==5){game.enabled=true;Click("МАПА");Click("ЛИЧАКІВ");Canvas.ForceUpdateCanvases();var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(!map.PlayerVisible||ChapterTwoMap.DistrictPosition(GameState.Current)!=ChapterTwoMap.Place(LychakivArchiveMap.Location).Position)throw new Exception("Fictional archive not anchored at source entrance on map");}
                if(phase==6){if(game.sceneKind!=SceneKind.LychakivApproach)return;game.enabled=true;Warp(LychakivArchiveMap.Details.arrival.Position);}
                if(phase>=7&&phase<=9){var d=LychakivArchiveMap.Details;Camera(d.gate.Position+Vector3.up*4.5f,10,d.yaw+180+(phase==7?0:phase==8?-35:35),24);}
                if(phase==10){game.enabled=true;Warp(LychakivArchiveMap.Details.outside.Position);var c=game.worldCamera;c.transform.rotation=Quaternion.Euler(38,45,0);c.orthographicSize=14;c.transform.position=game.player.transform.position+Vector3.right*4-c.transform.forward*45;}
                if(phase==11){game.enabled=true;if(game.sceneKind!=SceneKind.OldTown)return;if(Vector3.Distance(game.player.transform.position,LychakivArchiveMap.Details.townReturn.Position)>.4f)throw new Exception("Wrong OldTown return position");}
                capture=true;next=EditorApplication.timeSinceStartup+2;
            }catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
