using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ArtRefinementReview
    {
        const string Key="ArtRefinementReview",Dir="Builds/QA/art-refinement-04/playmode";static int phase,nextFrame;static double next;static string name;static bool waiting;
        static readonly string[] Scenes={"OldTown","VirmenkaCafe","ItalianCourtyard","DzygaGallery","NaBambetli","OldTown","OldTown","OperaPlaza","OldTown","OldTown"};
        static readonly string[] Names={"fedorov-market","virmenka","italian-courtyard","dzyga","na-bambetli","diana-cafe","mytna","opera","svobody-monument","svobody-avenue"};
        static ArtRefinementReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;waiting=false;next=EditorApplication.timeSinceStartup+8;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var result in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+result))File.Delete(Dir+"/"+result);ChapterTwoBuild.Prepare();foreach(var file in Directory.GetFiles(Dir,"*.png"))File.Delete(file);foreach(var file in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+file))File.Delete(Dir+"/"+file);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            if(waiting&&phase!=7){var rr=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(rr!=null){var cc=rr.worldCamera;foreach(var hit in Physics.SphereCastAll(cc.transform.position,.65f,cc.transform.forward,phase==7?150:56)){var part=hit.collider.GetComponentInParent<OcclusionPart>();if(part!=null)part.Obstruct();}}}
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<nextFrame)return;
            if(phase==Scenes.Length){foreach(var view in Names)if(!File.Exists(Dir+"/"+view+".png")||!File.Exists(Dir+"/"+view+"-native.png"))throw new Exception("Missing completed capture "+view);File.WriteAllText(Dir+"/result.txt","PASS: ten diagnostic environment views rendered. These are art-review captures, not normal-control gameplay acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            if(waiting){
                var rt=r.worldCamera.targetTexture;var prev=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+"-native.png",t.EncodeToPNG());RenderTexture.active=prev;UnityEngine.Object.Destroy(t);ScreenCapture.CaptureScreenshot(Dir+"/"+name+".png");Directory.CreateDirectory(Dir+"/geometry");File.Copy(Path.Combine(Application.persistentDataPath,"qa-geometry-"+r.sceneKind+".json"),Dir+"/geometry/"+r.sceneKind+".json",true);File.Copy(Path.Combine(Application.persistentDataPath,"qa-telemetry.json"),Dir+"/"+r.sceneKind+"-entry.json",true);waiting=false;phase++;
                if(phase==Scenes.Length){next=EditorApplication.timeSinceStartup+2;nextFrame=Time.frameCount+3;return;}
            }
            if(r.sceneKind.ToString()!=Scenes[phase]){GameState.Current.scene=Scenes[phase];GameState.Current.spawnId="ch2.entry";var pos=SpawnPoints.Get(Scenes[phase],SpawnPoints.Entry(Scenes[phase]));GameState.Current.x=pos.x;GameState.Current.z=pos.z;SceneManager.LoadScene(Scenes[phase]);next=EditorApplication.timeSinceStartup+6;return;}
            r.enabled=false;var cam=r.worldCamera;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.nearClipPlane=.1f;Vector3 target=new Vector3(0,3,1);float size=10.5f;
            if(phase==0){target=ChapterTwoMap.Place("LV_FEDOROV_MARKET").Position+Vector3.up*2;size=16;}
            if(phase==2){target=new Vector3(0,7.5f,1);size=18.5f;}
            if(phase==5){target=ChapterTwoMap.Place("LV_DIANA_CAFE").Position+new Vector3(7,2,-4);size=11;}
            if(phase==6){target=ChapterTwoMap.Place("LV_MYTNA").Position+Vector3.up*1.5f;size=13;}
            if(phase==7){target=ChapterTwoMap.Place("LV_OPERA").Position+new Vector3(0,15,-22);size=51;}
            if(phase==8){target=new Vector3(-235,5,-79);size=24;}
            if(phase==9){target=new Vector3(-285,6,20);size=90;}
            cam.transform.position=target-cam.transform.forward*((phase==7||phase==9)?250:60);cam.orthographicSize=size;name=Names[phase];waiting=true;next=EditorApplication.timeSinceStartup+4;nextFrame=Time.frameCount+5;
        }
    }
}
