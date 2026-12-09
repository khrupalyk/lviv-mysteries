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
    [InitializeOnLoad] public static class HighCastleReview
    {
        const string Key="HighCastleReview",Dir="Builds/QA/art-refinement-10/highcastle";
        static GameRoot game;static int phase,frame;static bool seeded,capture,walking,walked,afterCapture;static double next,walkDeadline;static float walkStartY;static Vector3 savedPlayer,savedCamera,walkPrevious;static float savedSize;static Quaternion savedRotation;static VirtualStick stick;
        static readonly string[] Names={"entry-walking","rest-corner","stone-stairs","raised-save-reload","ruin-front","ruin-oblique","lookout-walking","lookout-overview","lookout-restored","original-panorama","panorama-restored","park-map","oldtown-return"};
        static HighCastleReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;seeded=capture=walking=walked=afterCapture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;HighCastleChecks.Run();Directory.CreateDirectory(Dir);foreach(string name in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);Seed();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/HighCastleViewpoint.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Seed(){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=HighCastleMap.Details.entry;GameState.Current=new SaveData{scene=HighCastleMap.Scene,spawnId="ch2.entry",x=p.x,y=p.y,z=p.z,positionHasHeight=true};}
        static void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Warp(Vector3 p){game.player.enabled=false;game.player.transform.position=p;game.player.enabled=true;game.SavePosition();}
        static void Snapshot(string name){var rt=game.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static void Click(string name){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name==name&&b.IsInteractable()&&b.gameObject.activeInHierarchy);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static PointerEventData Pointer(Vector2 offset){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=35,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+offset))};}
        static void Remember(){savedPlayer=game.player.transform.position;savedCamera=game.worldCamera.transform.position;savedSize=game.worldCamera.orthographicSize;savedRotation=game.worldCamera.transform.rotation;}
        static void CheckRestore(){if(Vector3.Distance(game.player.transform.position,savedPlayer)>.01f||Vector3.Distance(game.worldCamera.transform.position,savedCamera)>.01f||Quaternion.Angle(game.worldCamera.transform.rotation,savedRotation)>.01f||Mathf.Abs(game.worldCamera.orthographicSize-savedSize)>.01f)throw new Exception("Hill view did not restore exact walking state");}
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game)return;
            if(!seeded){seeded=true;Seed();if(game.sceneKind!=SceneKind.HighCastleViewpoint){SceneManager.LoadScene(HighCastleMap.Scene);next=EditorApplication.timeSinceStartup+8;return;}typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            if(walking){
                var p=game.player.transform.position;var sample=HighCastleMap.Nearest(p.x,p.z);
                if(sample.along>=HighCastleMap.Details.route[^1].distance-2){stick.OnPointerUp(Pointer(Vector2.zero));walking=false;walked=true;float rise=p.y-walkStartY;if(rise<2f)throw new Exception("Stair movement failed to raise the real player: "+rise);game.SavePosition();File.WriteAllText(Dir+"/actual-stair-movement.txt",$"Actual Canvas joystick movement from along880m to{sample.along:F2}m. Rise={rise:F3}m, position={p}. No CharacterController.Move calls in this review; initial diagnostic fixture only.");GameState.Current=null;if(!GameState.Load())throw new Exception("Raised hill save-file reload failed");savedPlayer=new Vector3(GameState.Current.x,GameState.Current.y,GameState.Current.z);SceneManager.LoadScene(HighCastleMap.Scene);next=EditorApplication.timeSinceStartup+8;return;}
                if(EditorApplication.timeSinceStartup>walkDeadline||sample.distance>3)throw new Exception("Stair touch simulation blocked/off route at "+p+" along="+sample.along+" distance="+sample.distance);
                var target=HighCastleMap.At(Mathf.Min(HighCastleMap.Details.route[^1].distance-1.5f,sample.along+2));var direction=target-p;direction.y=0;direction.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var r=game.worldCamera.transform.right;r.y=0;r.Normalize();var value=new Vector2(Vector3.Dot(direction,r),Vector3.Dot(direction,f));stick.OnDrag(Pointer(value*stick.TravelRadius));return;
            }
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            if(capture){Snapshot(Names[phase]);capture=false;phase++;afterCapture=true;next=EditorApplication.timeSinceStartup+2;frame=Time.frameCount+4;return;}
            if(afterCapture){afterCapture=false;
                if(phase==3){Warp(HighCastleMap.At(880));stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));walking=true;walkStartY=game.player.transform.position.y;walkDeadline=EditorApplication.timeSinceStartup+75;return;}
                if(phase==8||phase==10){game.EndOverview();CheckRestore();return;}
                if(phase==12){Click("ДО МІСТА");game.Travel("OldTown","ch2.highcastle.return");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==Names.Length){File.WriteAllText(Dir+"/result.txt","PASS: diagnostic walking/rest/stairs/ruin/lookout views; actual Canvas joystick stair ascent and raised-position real save-file scene reload; lookout/panorama exact camera/player restoration; panorama active only during its explicit view; correct outdoor player map/area; matching OldTown return; one player/framework and no quest rewards. Editor setup; full native touch hike remains separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);}return;
            }
            var cam=game.worldCamera;var peak=HighCastleMap.Details.peak.Position;
            if(phase==1)Warp(HighCastleMap.At(HighCastleMap.Details.waymarks[1].distance));
            if(phase==2)Warp(HighCastleMap.At(895));
            if(phase==3){if(!walked||game.sceneKind!=SceneKind.HighCastleViewpoint)return;if(Vector3.Distance(game.player.transform.position,savedPlayer)>.25f)throw new Exception("Raised save did not recover the actual position/height");}
            if(phase==4||phase==5){game.enabled=false;cam.transform.rotation=Quaternion.Euler(25,phase==4?0:35,0);cam.orthographicSize=15;cam.transform.position=new Vector3(513,HighCastleMap.Height(513,650)+2,651)-cam.transform.forward*80;}
            if(phase==6){game.enabled=true;Warp(peak+new Vector3(0,.235f,-4));cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=game.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==7){Remember();var target=GameObject.Find("HighCastle authored lookout architecture");game.StartLandmarkView(target.transform,"Високий Замок · оглядовий майданчик",25);}
            if(phase==9){Remember();var inspect=UnityEngine.Object.FindObjectsByType<MapInspection>().Single(a=>a.gameObject.name=="map.highcastle.panorama");game.StartInspectionView(inspect);if(!game.overview||game.worldCamera.cullingMask!=0||!UnityEngine.Object.FindObjectsByType<RawImage>().Any(r=>r.name=="Original labelled panorama artwork"&&r.texture==inspect.illustration.texture))throw new Exception("Original panorama is not actually presented in the native Canvas");}
            if(phase==10&&game.worldCamera.cullingMask==0)throw new Exception("Panorama culling mask not restored");
            if(phase==10&&UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Any(r=>r.name=="Original stylized Lviv panorama"&&r.gameObject.activeInHierarchy))throw new Exception("Panorama leaked into walking view");
            if(phase==11){Click("МАПА");Click("ЗАМОК");Canvas.ForceUpdateCanvases();var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(!map.PlayerVisible||GameState.Current.mapArea!=HighCastleMap.Scene)throw new Exception("Hill map failed to show actual outdoor position");}
            if(phase==12){if(game.sceneKind!=SceneKind.OldTown)return;var p=HighCastleMap.Details.townReturn.Position;if(Vector2.Distance(new Vector2(game.player.transform.position.x,game.player.transform.position.z),new Vector2(p.x,p.z))>.3f||GameState.Current.chapterFlags.Count!=0||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Matching OldTown return, framework or reward contract");}
            capture=true;next=EditorApplication.timeSinceStartup+2;frame=Time.frameCount+4;
        }
    }
}
