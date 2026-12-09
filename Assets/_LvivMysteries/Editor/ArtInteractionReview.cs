using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ArtInteractionReview
    {
        const string Key="ArtInteractionReview",Dir="Builds/QA/art-refinement-04/interaction";
        static int phase;static double next;static OcclusionPart part;static SpriteRenderer canopy;
        static ArtInteractionReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var file in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+file))File.Delete(Dir+"/"+file);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Click(string label){var b=UnityEngine.Object.FindObjectsByType<Button>().Single(x=>x.name==label&&x.gameObject.activeInHierarchy);if(!b.interactable)throw new Exception("Disabled Canvas button "+label);b.onClick.Invoke();}
        static void Assert(bool value,string label){if(!value)throw new Exception(label);}
        static void Tick()
        {
            if(phase==1&&part)part.Obstruct();if(EditorApplication.timeSinceStartup<next)return;
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!r)return;
            if(phase==0){r.enabled=false;Assert(UnityEngine.Object.FindObjectsByType<GameRoot>().Length==1,"Duplicate GameRoot");canopy=UnityEngine.Object.FindObjectsByType<SpriteRenderer>().First(s=>s.name=="Painted linden canopy");part=canopy.GetComponentInParent<OcclusionPart>();Assert(part,"Canopy missing obstruction group");phase=1;next=EditorApplication.timeSinceStartup+1.2;return;}
            if(phase==1){Assert(canopy.color.a<=.26f,"Canopy failed to fade");phase=2;next=EditorApplication.timeSinceStartup+1.2;return;}
            if(phase==2){Assert(canopy.color.a>.99f,"Canopy failed to restore");r.player.enabled=false;r.player.transform.position=new Vector3(-329,.05f,148);r.player.enabled=true;r.enabled=true;phase=3;next=EditorApplication.timeSinceStartup+8;return;}
            if(phase==3){Assert(r.sceneKind==SceneKind.OperaPlaza,"Opera not loaded");Assert(!GameState.Current.fountainWater,"Dry default lost");Click("ПАУЗА");Click("ВОДА ФОНТАНУ: ВИМКНЕНА");Assert(GameState.Current.fountainWater,"Water button failed");var jets=UnityEngine.Object.FindObjectsByType<OperaWaterJet>();Assert(jets.Length==72&&jets.All(j=>j.enabled&&j.GetComponent<SpriteRenderer>().enabled),"Water sprites not enabled");var saved=GameState.Decode(File.ReadAllText(Path.Combine(GameState.TestDirectory,"lviv_save_v3.json")));Assert(saved.fountainWater,"Water preference not saved");Click("ПРОДОВЖИТИ");r.enabled=false;var front=GameObject.Find("Opera portico and pediment").transform;var focus=front.TransformPoint(new Vector3(0,1.2f,45));r.worldCamera.orthographicSize=13;r.worldCamera.transform.position=focus-r.worldCamera.transform.forward*60;phase=4;next=EditorApplication.timeSinceStartup+4;return;}
            if(phase==4){var rt=r.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/fountain-water-native.png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);Click("ПАУЗА");Click("ВОДА ФОНТАНУ: УВІМКНЕНА");Assert(!GameState.Current.fountainWater&&UnityEngine.Object.FindObjectsByType<OperaWaterJet>().All(j=>!j.enabled&&!j.GetComponent<SpriteRenderer>().enabled),"Dry reset failed");Assert(GameState.Current.chapterFlags.Count==0,"Visual settings granted mission rewards");Click("ПРОДОВЖИТИ");r.player.enabled=false;r.player.transform.position=new Vector3(-329,.05f,144);r.player.enabled=true;r.enabled=true;phase=5;next=EditorApplication.timeSinceStartup+8;return;}
            if(phase==5){Assert(r.sceneKind==SceneKind.OldTown&&GameState.Current.spawnId=="ch2.opera.return","Promenade return transition failed");Assert(Vector3.Distance(r.player.transform.position,ChapterTwoMap.TownOperaGate)<1,"Return arrival position failed");File.WriteAllText(Dir+"/result.txt","PASS: single GameRoot; painted canopy fades and restores; native Canvas water toggle enables 72 jets; preference saved in v3; dry reset; both automatic promenade transitions and arrival spawn; no mission rewards. Programmatic spatial and Canvas event checks in Play Mode, not device-touch acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);}
        }
    }
}
