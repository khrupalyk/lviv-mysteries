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
    [InitializeOnLoad] public static class FolkMuseumReview
    {
        const string Key="FolkMuseumReview",Dir="Builds/QA/art-refinement-12/folk";static GameRoot game;static bool begun,capture,after,touring,noticePending,tourFinished;static int tourIndex;static double tourDeadline;static VirtualStick stick;static int phase;static double next;static Vector3 saved;static readonly string[] Names={"arrival-walking","boyko-front","boyko-oblique","hutsul-walking","lemko-walking","pokuttia-walking","polissia-walking","five-house-overview","entrance-on-map","source-approach","source-gate","oldtown-return"};
        static FolkMuseumReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){begun=capture=after=touring=noticePending=tourFinished=false;tourIndex=0;phase=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;FolkMuseumChecks.Run();Directory.CreateDirectory(Dir);foreach(var file in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+file))File.Delete(Dir+"/"+file);Seed();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/FolkMuseum.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Seed(){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene=FolkMuseumMap.Scene,spawnId="ch2.entry",x=0,y=.075f,z=-43,positionHasHeight=true};}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Warp(Vector3 p){game.player.enabled=false;game.player.transform.position=p;game.player.enabled=true;game.SavePosition();}
        static void Click(string name){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name==name&&b.IsInteractable()&&b.gameObject.activeInHierarchy);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Snapshot(){var rt=game.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+Names[phase]+"-native.png",t.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+Names[phase]+".png");}
        static void CheckRouteWidth()
        {
            for(int i=0;i<Tour.Length-1;i++){var a=Tour[i];var b=Tour[i+1];int steps=Mathf.CeilToInt(Vector3.Distance(a,b)*2);for(int j=0;j<=steps;j++){var p=Vector3.Lerp(a,b,(float)j/steps);var hit=Physics.OverlapCapsule(p+Vector3.up*.9f,p+Vector3.up*1.8f,.7f,~0,QueryTriggerInteraction.Ignore).FirstOrDefault(c=>c.enabled&&c is not CharacterController);if(hit)throw new Exception("Principal1.4m route obstructed by "+hit.name+" at "+p);}}
            File.WriteAllText(Dir+"/route-clearance.txt","PASS:1.4m-wide physics capsule sampled every0.5m along the principal spine and all five display branches; ground and player excluded by height/type.");
        }
        static readonly Vector3[] Tour={new(0,0,-30),new(0,0,-25.4f),new(-19,0,-25.4f),new(0,0,-25.4f),new(19,0,-25.4f),new(0,0,-25.4f),new(0,0,6),new(-19,0,6),new(0,0,6),new(19,0,6),new(0,0,6),new(0,0,31),new(0,0,-30)};
        static PointerEventData Pointer(Vector2 value){var r=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=39,position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+value*stick.TravelRadius))};}
        static void TourTick()
        {
            if(noticePending){noticePending=false;Click("ДОБРЕ");tourIndex++;stick.OnPointerDown(Pointer(Vector2.zero));return;}
            if(EditorApplication.timeSinceStartup>tourDeadline)throw new Exception("Normal joystick museum tour blocked at "+game.player.transform.position+" waypoint="+tourIndex);
            if(tourIndex==Tour.Length){stick.OnPointerUp(Pointer(Vector2.zero));touring=false;tourFinished=true;File.WriteAllText(Dir+"/actual-joystick-tour.txt","PASS: real Canvas joystick traversed the central lane and all five display branches; each distinct map.folk.house.0..4 opened and closed through the contextual Canvas button. No direct controller movement or pose changes in this tour.");next=EditorApplication.timeSinceStartup+2;return;}
            var delta=Tour[tourIndex]-game.player.transform.position;delta.y=0;if(delta.magnitude<.7f){
                int house=tourIndex==2?0:tourIndex==4?1:tourIndex==7?2:tourIndex==9?3:tourIndex==11?4:-1;
                if(house>=0){stick.OnPointerUp(Pointer(Vector2.zero));string id=game.CurrentAction?ChapterInteractionAdapter.Id(game.CurrentAction)??game.CurrentAction.stableId:"";if(id!="map.folk.house."+house)throw new Exception("Wrong/missing display interaction at "+tourIndex+": "+id);Click("Оглянути");if(!game.ui.ModalOpen)throw new Exception("House notice did not open");noticePending=true;next=EditorApplication.timeSinceStartup+1.5f;return;}tourIndex++;return;
            }
            delta.Normalize();var f=game.worldCamera.transform.forward;f.y=0;f.Normalize();var rgt=game.worldCamera.transform.right;rgt.y=0;rgt.Normalize();stick.OnDrag(Pointer(new Vector2(Vector3.Dot(delta,rgt),Vector3.Dot(delta,f))));
        }
        static void Tick()
        {
            game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||EditorApplication.timeSinceStartup<next)return;
            if(!begun){begun=true;Seed();typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);}
            if(touring){TourTick();return;}
            if(capture){Snapshot();capture=false;after=true;phase++;next=EditorApplication.timeSinceStartup+2;return;}
            if(after){after=false;if(phase==1&&!tourFinished){CheckRouteWidth();stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();stick.OnPointerDown(Pointer(Vector2.zero));touring=true;tourDeadline=EditorApplication.timeSinceStartup+100;return;}if(phase==9){Click("ДО МІСТА");game.Travel(FolkMuseumMap.Area,"ch2.lv_shevchenkivskyi");next=EditorApplication.timeSinceStartup+6;return;}if(phase==11){game.Travel("OldTown","ch2.museum.return");next=EditorApplication.timeSinceStartup+7;return;}if(phase==Names.Length){if(GameState.Current.chapterFlags.Count!=0||UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Duplicate framework or museum mission grants");File.WriteAllText(Dir+"/result.txt","PASS: real Canvas joystick lane/branch tour and five contextual inspections; diagnostic native-pixel five-house/approach/gate views, fictional-layout city-map entrance, matching travel returns and one framework/no mission rewards. These fixtures are art review; exact-APK native touch acceptance remains separate.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}}
            var cam=game.worldCamera;
            if(phase==1||phase==2){game.enabled=false;cam.transform.rotation=Quaternion.Euler(25,phase==1?0:35,0);cam.orthographicSize=11;cam.transform.position=FolkMuseumMap.Houses[0]+Vector3.up*3-cam.transform.forward*70;}
            if(phase>=3&&phase<=6){game.enabled=true;Warp(FolkMuseumMap.Houses[phase-2]+new Vector3(0,.075f,-8));cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=game.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==7){game.enabled=false;cam.transform.rotation=Quaternion.Euler(48,0,0);cam.orthographicSize=58;cam.transform.position=new Vector3(0,1,3)-cam.transform.forward*150;}
            if(phase==8){game.enabled=true;Click("МАПА");Click("ГАЙ");Canvas.ForceUpdateCanvases();var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(!map.PlayerVisible||Vector3.Distance(ChapterTwoMap.DistrictPosition(GameState.Current),ChapterTwoMap.Place(FolkMuseumMap.Location).Position)>.01f)throw new Exception("Exhibit map failed to anchor at source gate");}
            if(phase==9){if(game.sceneKind!=SceneKind.MuseumApproach)return;game.enabled=true;Warp(FolkMuseumMap.Details.arrival.Position);}
            if(phase==10){Warp(FolkMuseumMap.Details.outside.Position);cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=game.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==11){if(game.sceneKind!=SceneKind.OldTown)return;if(Vector3.Distance(game.player.transform.position,FolkMuseumMap.Details.townReturn.Position)>.3f)throw new Exception("Wrong OldTown return");}
            capture=true;next=EditorApplication.timeSinceStartup+3;
        }
    }
}
