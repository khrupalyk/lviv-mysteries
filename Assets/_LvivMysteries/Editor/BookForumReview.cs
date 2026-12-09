using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class BookForumReview
    {
        const string Key="BookForumReview",Dir="Builds/QA/art-refinement-09/bookforum";
        static int phase,frame;static double next;static bool seeded,capture;static GameRoot game;static Vector3 player,cameraPosition;static Quaternion rotation;static float size;
        static readonly string[] Names={"front","left-oblique","right-oblique","walking-entrance","landmark-overview","fictional-event-off","festival-entry","publisher-art","active-event-street-return","festival-reentered","event-management","closed-event-street-return","cover-inspection-0","cover-inspection-1","cover-inspection-2"};
        static BookForumReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;seeded=capture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            Application.runInBackground=true;BookForumChecks.Run();Directory.CreateDirectory(Dir);
            foreach(string name in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);
            Seed();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Seed(){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place(BookForumEvent.LocationId);GameState.Current=new SaveData{scene="WesternCenter",spawnId=p.spawnId,x=p.x,z=p.z};}
        static void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Click(string text){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name==text&&b.IsInteractable()&&b.gameObject.activeInHierarchy);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Snapshot(string name)
        {
            var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");
        }
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;
            if(!seeded){seeded=true;Seed();if(game.sceneKind!=SceneKind.WesternCenter){SceneManager.LoadScene("WesternCenter");next=EditorApplication.timeSinceStartup+8;return;}typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            var model=GameObject.Find("Authored Palace of Arts OSM way/160741190");
            if(capture&&phase<3&&model)game.FadeLandmarkForeground(model.transform);
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            if(capture){
                Snapshot(Names[phase]);capture=false;phase++;next=EditorApplication.timeSinceStartup+2;frame=Time.frameCount+4;
                if(phase==5){game.EndOverview();if(Vector3.Distance(game.player.transform.position,player)>.01f||Quaternion.Angle(game.worldCamera.transform.rotation,rotation)>.01f||Mathf.Abs(game.worldCamera.orthographicSize-size)>.01f||Vector3.Distance(game.worldCamera.transform.position,cameraPosition)>.01f)throw new Exception("Arts Palace landmark view failed to restore walking state");return;}
                if(phase==6){Click("ВІДКРИТИ ВИГАДАНУ ПОДІЮ");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==8){game.enabled=true;game.Travel("WesternCenter",ChapterTwoMap.Place(BookForumEvent.LocationId).spawnId);next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==9){game.Travel(BookForumEvent.Scene,"ch2.entry");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==11){Click("ЗАКРИТИ ВИГАДАНУ ПОДІЮ");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==Names.Length){File.WriteAllText(Dir+"/result.txt","PASS: source-aligned facade and both obliques; walking entry; full landmark framing and exact restoration; explicit native Canvas event activation/closure; active event save-file roundtrip; three fictional publisher stalls and three inspections showing six original covers; 1.4m clear central route; matching street returns; no permanent outdoor stalls or quest rewards; all three native Canvas cover inspections show two original images and fit Ukrainian text. Diagnostic Editor setup, not Android touch acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);}return;
            }
            var cam=game.worldCamera;var place=ChapterTwoMap.Place(BookForumEvent.LocationId);
            if(phase<3){game.enabled=false;cam.nearClipPlane=.3f;cam.transform.rotation=Quaternion.Euler(25,place.yaw+180+(phase==1?-30:phase==2?30:0),0);cam.orthographicSize=30;cam.transform.position=place.Wall+Vector3.up*6-cam.transform.forward*160;}
            if(phase==3){game.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=game.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==4){player=game.player.transform.position;rotation=cam.transform.rotation;size=cam.orthographicSize;cameraPosition=cam.transform.position;game.StartLandmarkView(model.transform,"Палац мистецтв",place.yaw-20);}
            if(phase==5){if(GameState.Current.fictionalBookForumEvent)throw new Exception("Event not default off");game.Interact();if(!game.ui.ModalOpen)throw new Exception("Geographic venue door has no Canvas event panel");}
            if(phase==6){
                if(game.sceneKind!=SceneKind.BookForumFestival)return;if(!GameState.Current.fictionalBookForumEvent||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Event state/framework contract");
                if(UnityEngine.Object.FindObjectsByType<WorldAction>().Count(a=>(a.stableId??"").StartsWith("map.bookforum.publisher."))!=3||UnityEngine.Object.FindObjectsByType<WorldAction>().Count(a=>(a.stableId??"").StartsWith("map.bookforum.covers."))!=3)throw new Exception("Publisher/cover targets missing");
                Physics.SyncTransforms();var start=new Vector3(0,.075f,-7.1f);if(Physics.CapsuleCastAll(start+Vector3.up*.8f,start+Vector3.up*1.5f,.7f,Vector3.forward,9.6f).Any(h=>!h.collider.isTrigger&&!(h.collider is CharacterController)))throw new Exception("Principal festival route narrower than 1.4m");
                game.SavePosition();GameState.Current=null;if(!GameState.Load()||!GameState.Current.fictionalBookForumEvent||GameState.Current.scene!=BookForumEvent.Scene||GameState.Current.chapterFlags.Count!=0)throw new Exception("Event save-file reload/rewards");
            }
            if(phase==7){game.enabled=false;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=12;cam.transform.position=new Vector3(0,4,4.5f)-cam.transform.forward*55;}
            if(phase==8){if(game.sceneKind!=SceneKind.WesternCenter)return;if(!GameState.Current.fictionalBookForumEvent||Vector3.Distance(new Vector3(game.player.transform.position.x,.05f,game.player.transform.position.z),place.Position)>.3f||GameObject.Find("BookForum fictional publisher stall 0"))throw new Exception("Active event street return or permanent outdoor fair");}
            if(phase==9){if(game.sceneKind!=SceneKind.BookForumFestival)return;}
            if(phase==10)game.ui.ShowBookForumEvent();
            if(phase==11){if(game.sceneKind!=SceneKind.WesternCenter)return;if(GameState.Current.fictionalBookForumEvent||GameState.Current.chapterFlags.Count!=0||GameState.Current.spawnId!=place.spawnId)throw new Exception("Event closure lost street return or granted a mission");game.SavePosition();if(!GameState.Load()||GameState.Current.fictionalBookForumEvent)throw new Exception("Closed event preference did not persist");}
            if(phase>=12){
                game.ui.ShowBookForumCovers(phase-12);Canvas.ForceUpdateCanvases();
                var paper=GameObject.Find("Scrapbook paper");var pictures=paper.GetComponentsInChildren<Image>().Where(i=>i.name.StartsWith("Original fictional cover ")).ToArray();if(pictures.Length!=2||pictures.Any(i=>!i.sprite))throw new Exception("Original cover inspection lost native UI artwork");
                foreach(var label in paper.GetComponentsInChildren<TMPro.TextMeshProUGUI>()){var need=label.GetPreferredValues(label.text,label.rectTransform.rect.width,float.PositiveInfinity);if(need.y>label.rectTransform.rect.height+.5f)throw new Exception("Book cover inspection text clips: "+label.text);}
            }
            capture=true;next=EditorApplication.timeSinceStartup+5;frame=Time.frameCount+4;
        }
    }
}
