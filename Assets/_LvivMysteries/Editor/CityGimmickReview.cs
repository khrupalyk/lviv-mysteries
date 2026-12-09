using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class CityGimmickReview
    {
        const string Key="CityGimmickReview",Dir="Builds/QA/naming-scenario-061/city-gimmicks";
        static int phase,frames;static double waitUntil,deadline;static GameRoot game;static CircusRideStation station;static VirtualStick stick;
        static Vector3 dock;
        static CityGimmickReview(){EditorApplication.playModeStateChanged+=change=>{if(change==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;frames=0;waitUntil=EditorApplication.timeSinceStartup+5;deadline=EditorApplication.timeSinceStartup+90;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            Application.runInBackground=true;Directory.CreateDirectory(Dir);
            foreach(var name in new[]{"result.txt","failure.txt","drive-positions.txt"})if(File.Exists(Dir+"/"+name))File.Delete(Dir+"/"+name);
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");
            GameState.Current=new SaveData{scene="CircusPlaza",spawnId="ch2.entry",x=ChapterTwoMap.CircusArrival.x,y=.05f,z=ChapterTwoMap.CircusArrival.z,positionHasHeight=true};GameState.Save();
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/CircusPlaza.unity");EditorApplication.isPlaying=true;
        }
        static void Require(bool good,string message){if(!good)throw new Exception(message);}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
        static Button Button(string name)=>UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.gameObject.activeInHierarchy&&b.IsInteractable()&&b.name==name);
        static void Click(string name){var b=Button(name);ExecuteEvents.Execute(b.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);}
        static void Fit(string phrase)
        {
            Canvas.ForceUpdateCanvases();var label=UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Single(t=>t.gameObject.activeInHierarchy&&t.text.Contains(phrase));
            var preferred=label.GetPreferredValues(label.text,label.rectTransform.rect.width,float.PositiveInfinity);
            Require(preferred.y<=label.rectTransform.rect.height+5,"Clipped native text: "+phrase+" preferred="+preferred.y+" available="+label.rectTransform.rect.height);
        }
        static void CaptureWorld(string name)
        {
            var rt=game.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+name+".png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(image);
        }
        static PointerEventData Pointer(Vector2 value){var rect=(RectTransform)stick.transform;return new PointerEventData(EventSystem.current){pointerId=47,position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center+value*stick.TravelRadius))};}
        static void Teleport(Vector3 point){game.player.enabled=false;game.player.transform.position=point;game.player.enabled=true;}
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup<waitUntil)return;
                if(EditorApplication.timeSinceStartup>deadline)throw new Exception("City gimmick play review timed out in phase "+phase);
                game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(game==null)return;
                if(phase==0)
                {
                    GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Require(GameState.Load(),"Circus fixture did not load");game.Continue();
                    Require(game.sceneKind==SceneKind.CircusPlaza&&!game.TitleOnly,"Circus scene failed to start");
                    Require(ChapterTwoMap.Locations.Length==20&&ChapterTwoQuestCatalog.Rules.quests.Length==25,"Map or quest catalog count changed unexpectedly");
                    Require(MapQuickTravel.TryResolve("LV_CIRCUS",out var target)&&target.scene=="CircusPlaza"&&target.spawn=="ch2.entry","Circus map travel failed");
                    CaptureWorld("circus-plaza-native");
                    station=UnityEngine.Object.FindAnyObjectByType<CircusRideStation>();Require(station!=null&&station.car!=null&&station.markers.Length==3,"Ride station or markers missing");dock=station.car.position;
                    Teleport(station.transform.position+new Vector3(0,.05f,-1));phase=1;waitUntil=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==1)
                {
                    game.Interact();Require(game.RideObjective!=null,"Ride did not start from world action");
                    stick=UnityEngine.Object.FindAnyObjectByType<VirtualStick>();Require(stick!=null,"Native joystick missing");stick.OnPointerDown(Pointer(Vector2.zero));
                    phase=2;return;
                }
                if(phase==2)
                {
                    int next=Array.FindIndex(station.markers,m=>m.gameObject.activeSelf);
                    if(next<0)
                    {
                        stick.OnPointerUp(Pointer(Vector2.zero));Require(GameState.Current.evidence.Contains("circus.ride.postcard"),"Ride reward missing");
                        Require(game.ui.ModalOpen,"First lap completion notice missing");Click("ДОБРЕ");
                        game.SavePosition();Require(Vector3.Distance(new Vector3(GameState.Current.x,GameState.Current.y,GameState.Current.z),ChapterTwoMap.CircusArrival)<.1f,"Mid-ride save is not at safe arrival");
                        game.Interact();Require(game.RideObjective==null&&Vector3.Distance(station.car.position,dock)<.1f,"Exit did not restore parked car");
                        Require(Vector3.Distance(game.player.transform.position,ChapterTwoMap.CircusArrival)<.1f,"Exit did not restore walking position");
                        Teleport(station.transform.position+new Vector3(0,.05f,-1));game.SendMessage("UpdateNearest");game.Interact();Require(game.RideObjective!=null&&station.markers.All(m=>m.gameObject.activeSelf),$"Repeat ride did not reset markers; objective={game.RideObjective??"null"}; markers={string.Join(",",station.markers.Select(m=>m.gameObject.activeSelf))}; player={game.player.transform.position}; station={station.transform.position}");
                        game.Interact();Require(game.RideObjective==null&&GameState.Current.evidence.Count(e=>e=="circus.ride.postcard")==1,"Early exit or one-time reward failed on repeat ride");
                        GameState.Save();Require(GameState.Load(),"Ride save did not reload");SceneManager.LoadScene("CircusPlaza");phase=3;waitUntil=EditorApplication.timeSinceStartup+5;return;
                    }
                    var direction=station.markers[next].position-game.player.transform.position;direction.y=0;
                    var forward=game.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=game.worldCamera.transform.right;right.y=0;right.Normalize();
                    var input=new Vector2(Vector3.Dot(direction.normalized,right),Vector3.Dot(direction.normalized,forward));stick.OnDrag(Pointer(input));
                    if(frames++%1500==0)File.AppendAllText(Dir+"/drive-positions.txt",$"marker={next} player={game.player.transform.position} input={input} time={EditorApplication.timeSinceStartup:F1}\n");
                    return;
                }
                if(phase==3)
                {
                    Require(game.sceneKind==SceneKind.CircusPlaza&&game.RideObjective==null,"Reload returned seated");
                    Require(GameState.Current.evidence.Contains("circus.ride.postcard"),"Ride card lost on reload");
                    Require(Vector3.Distance(game.player.transform.position,ChapterTwoMap.CircusArrival)<.2f,"Reload did not use safe arrival");
                    var old=GameState.Decode(File.ReadAllText("Builds/QA/full-fresh-playthrough-16/opera/final-save.json"));Require(old!=null&&new ChapterTwoQuestService(old).Done("CH2_MAIN_04"),"Completed Chapter Two fixture unavailable");
                    old.scene="OperaPlaza";old.spawnId=MapQuickTravel.OperaSpawn;old.x=-329.94f;old.y=.05f;old.z=193.93f;old.positionHasHeight=true;old.fountainWater=false;GameState.Current=old;GameState.Save();
                    SceneManager.LoadScene("OperaPlaza");phase=4;waitUntil=EditorApplication.timeSinceStartup+5;return;
                }
                if(phase==4)
                {
                    Require(game.sceneKind==SceneKind.OperaPlaza&&new ChapterTwoQuestService(GameState.Current).Done("CH2_MAIN_04"),"Completed old save failed to load at Opera");
                    var miniature=UnityEngine.Object.FindAnyObjectByType<OperaMiniatureStation>();Require(miniature!=null&&miniature.model!=null,"Opera miniature missing");
                    Teleport(miniature.transform.position+new Vector3(0,.05f,-.5f));phase=5;waitUntil=EditorApplication.timeSinceStartup+.3;return;
                }
                if(phase==5)
                {
                    game.Interact();Require(game.overview&&Button("КУПОЛ")!=null,"Miniature inspection did not open");
                    phase=6;waitUntil=EditorApplication.timeSinceStartup+.65;return;
                }
                if(phase==6)
                {
                    Fit("Оберни макет");CaptureWorld("opera-miniature-native");
                    var miniature=UnityEngine.Object.FindAnyObjectByType<OperaMiniatureStation>();var rotation=miniature.model.rotation;Click("▶");Require(Quaternion.Angle(rotation,miniature.model.rotation)>40,"Miniature did not rotate");
                    Click("КУПОЛ");Click("АРКИ");Click("СКУЛЬПТУРИ");
                    Require(GameState.Current.evidence.Contains("opera.miniature.card"),"Opera observation not saved");game.EndOverview();Require(!game.overview,"Miniature did not return to walking view");
                    game.ui.ShowCitySouvenirs();Fit("Машинка чекає");Click("ТРИ ГОЛОСИ МІСТА");Fit("На книжковому ринку");Click("ДАЛІ");Fit("У «Вірменці»");Click("ДАЛІ");Fit("У «Дзиґі»");Click("ОСТАННЯ СТОРІНКА");Fit("Книжки, голоси кав’ярні");
                    Require(UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("Книжки, голоси кав’ярні")),"Final three-voices payoff missing");
                    Click("ДО ВІЛЬНОЇ ПРОГУЛЯНКИ");Require(!game.ui.ModalOpen,"Recap did not return to free walk");
                    Require(new ChapterTwoQuestService(GameState.Current).Done("CH2_MAIN_04")&&GameState.Current.chapterTwo.rewards.Contains("CH2_BOOK_COMPLETE"),"Recap changed completion reward");
                    File.WriteAllText(Dir+"/result.txt","PASS: circus map destination and 25-case catalog; world action and native joystick drove all three markers; one-time card, safe mid-ride save, exit and reload; Opera miniature rotated and recorded three details with water off; completed older save opened all recap pages and returned to free walk.\n");
                    SessionState.SetBool(Key,false);EditorApplication.Exit(0);
                }
            }
            catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
