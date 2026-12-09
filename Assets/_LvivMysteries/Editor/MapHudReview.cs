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
    [InitializeOnLoad] public static class MapHudReview
    {
        const string Key="MapHudReview",Dir="Builds/QA/art-refinement-12/map-hud";static int phase;static double next;static Vector3 start;static VirtualStick stick;static int pointer=42;
        static MapHudReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);if(File.Exists(Dir+"/failure.txt"))File.Delete(Dir+"/failure.txt");GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Click(string name){var button=UnityEngine.Object.FindObjectsByType<Button>().First(b=>b.name==name&&b.IsInteractable()&&b.gameObject.activeInHierarchy);ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Snapshot(string name){ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");}
        static PointerEventData Pointer(Vector2 offset,int id=42){var rect=(RectTransform)stick.transform;var screen=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center+offset));return new PointerEventData(EventSystem.current){pointerId=id,position=screen};}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;var root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!root)return;
            if(phase==0){GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();typeof(GameRoot).GetMethod("BeginPlay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(root,null);stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();
                var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(Pointer(Vector2.zero),hits);if(!hits.Any(h=>h.gameObject.GetComponentInParent<VirtualStick>()==stick))throw new Exception("Circular movement control cannot receive native Canvas raycasts");
                stick.OnPointerDown(Pointer(Vector2.zero));if(stick.Value!=Vector2.zero)throw new Exception("Joystick center moved the player");var rect=(RectTransform)stick.transform;float radius=Mathf.Min(rect.rect.width,rect.rect.height)*.38f;stick.OnDrag(Pointer(Vector2.up*radius));if(stick.Value.y<.99f)throw new Exception("Joystick did not reach full travel");stick.OnPointerDown(Pointer(Vector2.down*radius,43));stick.OnPointerUp(Pointer(Vector2.zero,43));if(stick.Value.y<.99f)throw new Exception("Second pointer stole movement");start=root.player.transform.position;phase=1;next=EditorApplication.timeSinceStartup+1;return;}
            if(phase==1){stick.OnPointerUp(Pointer(Vector2.zero));if(stick.Value!=Vector2.zero)throw new Exception("Joystick release failed");float distance=Vector2.Distance(new Vector2(start.x,start.z),new Vector2(root.player.transform.position.x,root.player.transform.position.z));if(distance<4||distance>10)throw new Exception("Actual movement did not follow joystick: "+distance);File.WriteAllText(Dir+"/movement.txt",$"Canvas raycast, centered deadzone, full travel, second-finger isolation and release pass. Actual 1s movement: {distance:F2}m.");Click("МАПА");phase=2;next=EditorApplication.timeSinceStartup+3;return;}
            if(phase==2){foreach(var text in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>().Where(t=>t.text.StartsWith("Золота стрілка")||t.text.StartsWith("Потягни мапу"))){var need=text.GetPreferredValues(text.text,text.rectTransform.rect.width,float.PositiveInfinity);if(need.y>text.rectTransform.rect.height+.5f)throw new Exception("Map helper text clips: "+text.text+" needs "+need.y+" but has "+text.rectTransform.rect.height);}var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(GameState.Current.mapArea!="AllLviv"||map.VisibleLocationCount!=19||!map.PlayerVisible)throw new Exception($"Full map omitted locations or player: {map.VisibleLocationCount}, {map.PlayerVisible}");Snapshot("all-locations");phase=3;next=EditorApplication.timeSinceStartup+1;return;}
            if(phase==3){UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>().ZoomBy(1.55f);phase=4;next=EditorApplication.timeSinceStartup+2;return;}
            if(phase==4){Click("Я ТУТ");phase=5;next=EditorApplication.timeSinceStartup+2;return;}
            if(phase==5){var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();var position=ChapterTwoMap.DistrictPosition(GameState.Current);if(!map.PlayerVisible||Vector2.Distance(map.Project(position.x,position.z),map.rectTransform.rect.center)>1)throw new Exception("Find me did not center the player");Snapshot("player-centered");phase=6;next=EditorApplication.timeSinceStartup+1;return;}
            if(phase==6){Click("ВСЯ МАПА");phase=7;next=EditorApplication.timeSinceStartup+2;return;}
            if(phase==7){var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();if(map.VisibleLocationCount!=19)throw new Exception("Fit failed to restore all locations");var before=GameState.Current.mapDestination;map.Pick("LV_SHEVCHENKIVSKYI");if(GameState.Current.mapDestination!=before||GameState.Current.chapterFlags.Count!=0)throw new Exception("Future location became an active destination or granted a reward");phase=8;next=EditorApplication.timeSinceStartup+2;return;}
            if(phase==8){Snapshot("future-location-reference");phase=9;next=EditorApplication.timeSinceStartup+1;return;}
            if(phase==9){Click("ДО МІСТА");phase=10;next=EditorApplication.timeSinceStartup+2;return;}
            if(phase==10){Snapshot("walking-circular-stick");phase=11;next=EditorApplication.timeSinceStartup+2;return;}
            File.WriteAllText(Dir+"/result.txt","PASS: native Canvas raycast and movement; deadzone, multi-touch isolation, release; one-tap full map; 19 sourced location pins plus player; zoom/find-me/fit; future pin does not unlock a destination; no mission flags. Editor setup, separate from Android acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
        }
    }
}
