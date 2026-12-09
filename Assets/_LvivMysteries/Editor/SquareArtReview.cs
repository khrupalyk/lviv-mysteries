using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class SquareArtReview
    {
        const string Key="SquareArtReview";static double next;static int shot;static string label;static readonly string Dir="Builds/QA/square-painted";
        static SquareArtReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){shot=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Budget(){SessionState.SetBool(Key+"Budget",true);Run();}
        public static void Run(){Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Directory.CreateDirectory(GameState.TestDirectory);GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string m,string s,LogType t){if(t==LogType.Exception||t==LogType.Error){File.WriteAllText(Dir+"/failure.txt",m+"\n"+s);EditorApplication.Exit(1);}}
        static void Tick(){if(EditorApplication.timeSinceStartup<next)return;var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            if(SessionState.GetBool(Key+"Budget",false)){
                r.StartOverview();var totals=new System.Collections.Generic.Dictionary<string,long>();foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){if(f.name.StartsWith("Batched ")||f.sharedMesh==null)continue;string n=f.name;if(!totals.ContainsKey(n))totals[n]=0;totals[n]+=f.sharedMesh.triangles.Length/3;}File.WriteAllLines(Dir+"/mesh-budget.txt",totals.OrderByDescending(x=>x.Value).Select(x=>x.Key+" = "+x.Value));SessionState.SetBool(Key+"Budget",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            if(shot>0){var rt=r.worldCamera.targetTexture;var prev=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+label+"-native.png",t.EncodeToPNG());RenderTexture.active=prev;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+label+".png");}
            if(shot==8){File.WriteAllText(Dir+"/result.txt","PASS: eight runtime views rendered without exceptions. Art diagnostic camera; not a gameplay completion test.");SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.delayCall+=()=>EditorApplication.Exit(0);return;}
            r.enabled=false;var camera=r.worldCamera;camera.nearClipPlane=.1f;camera.transform.rotation=Quaternion.Euler(38,45,0);
            Vector3 target;float size;
            if(shot==0){label="rynok-overview";target=new Vector3(0,24,0);size=62;}
            else if(shot==1){label="ratusha-wings";target=new Vector3(7,7,-25);size=19;}
            else if(shot==2){label="square-facades";target=new Vector3(88,6,12);size=21;}
            else if(shot==7){label="ratusha-entry";target=new Vector3(10,1.8f,-27);size=6;}
            else{var pois=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("rynok_world").text).pois.Where(p=>p.id.StartsWith("fountain.")).ToArray();var p=pois[shot-3];label=p.id;target=new Vector3(p.x,1.8f,p.z);size=5;}
            camera.transform.position=target-camera.transform.forward*160;camera.orthographicSize=size;shot++;next=EditorApplication.timeSinceStartup+3;
        }
    }
}
