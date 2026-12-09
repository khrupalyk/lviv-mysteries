using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    // Architectural diagnostics, isolated saves. No device or mission-state commands.
    [InitializeOnLoad] public static class ChapterTwoFacadeReview
    {
        const string Key="ChapterTwoFacadeReview",Dir="Builds/QA/v0.5/facades";
        static readonly string[] Ids={"LV_ITALIAN_COURTYARD","LV_VIRMENKA","LV_DZYGA","LV_ANDREOLLI"};
        static int shot,nextFrame;static double next;static float nextSimulation;static string label;static bool capture;static OcclusionPart facade;static Renderer sample;static Material opaque;
        static ChapterTwoFacadeReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){shot=0;capture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);if(File.Exists(Dir+"/failure.txt"))File.Delete(Dir+"/failure.txt");GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            if(capture&&shot%6==4)facade.Obstruct();
            if(EditorApplication.timeSinceStartup<next||(capture&&(Time.frameCount<nextFrame||Time.unscaledTime<nextSimulation)))return;var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            if(capture){
                var rt=r.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+label+".png",t.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(t);
                if(shot%6==4&&(sample.sharedMaterial==opaque||sample.sharedMaterial.color.a>.21f))throw new Exception("Facade did not fade "+label+" renderer="+sample.name+" alpha="+sample.sharedMaterial.color.a+" same="+(sample.sharedMaterial==opaque));
                if(shot%6==5&&sample.sharedMaterial!=opaque)throw new Exception("Facade did not restore "+label);
                capture=false;shot++;
                if(shot==Ids.Length*6){File.WriteAllText(Dir+"/result.txt","PASS: four source-wall orientations, aligned entrances, front/both-oblique/walking captures, shared fading and restoration. Diagnostic cameras; touch journeys are tested separately on emulator.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            }
            int index=shot/6,view=shot%6;var loc=ChapterTwoMap.Place(Ids[index]);facade=GameObject.Find("Authored frontage "+loc.id).GetComponent<OcclusionPart>();
            var wall=facade.transform.Find("plaster wall");var q=Quaternion.Euler(0,loc.yaw,0);
            if(view==0){
                if(Vector3.Angle(wall.forward,q*Vector3.forward)>.03f)throw new Exception("Registry/wall orientation mismatch "+loc.id);
                var portal=facade.GetComponentsInChildren<Transform>().Single(x=>x.name=="deep carved entrance");
                if(Vector3.Angle(portal.forward,wall.forward)>.01f||Mathf.Abs(Vector3.Dot(portal.position-loc.Wall,wall.forward)-.35f)>.01f)throw new Exception("Portal detached from wall "+loc.id);
                sample=facade.GetComponentsInChildren<MeshRenderer>().First(x=>x.enabled);opaque=sample.sharedMaterial;
            }
            r.enabled=false;var cam=r.worldCamera;cam.nearClipPlane=.1f;cam.transform.rotation=q*Quaternion.Euler(22,new[]{180,145,215,180,180,180}[view],0);cam.orthographicSize=10;
            cam.transform.position=loc.Wall+Vector3.up*6.7f-cam.transform.forward*8;
            if(view==3){cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=loc.Position+Vector3.right*4-cam.transform.forward*45;}
            if(view==4)facade.Obstruct();label=loc.id+"-"+new[]{"front","left-oblique","right-oblique","walking","faded","restored"}[view];capture=true;nextFrame=Time.frameCount+5;nextSimulation=Time.unscaledTime+.8f;next=EditorApplication.timeSinceStartup+3;
        }
    }
}
