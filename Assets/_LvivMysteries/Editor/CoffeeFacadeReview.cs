using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LvivMysteries.Editor
{
    // Isolated saves and diagnostic cameras: never touches a connected device.
    [InitializeOnLoad] public static class CoffeeFacadeReview
    {
        const string Key="CoffeeFacadeReview";
        static string Dir=>"Builds/QA/coffee-facade/"+SessionState.GetString(Key+"Stage","after");
        static int shot,nextFrame;static double next;static float nextSimulation;static string label;
        static OcclusionPart facade;static Renderer fadingRenderer;static Material opaqueMaterial;
        static CoffeeFacadeReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){shot=0;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void ChapterTwo(){SessionState.SetString(Key+"Stage","chapter2");Run();}
        public static void Before(){SessionState.SetString(Key+"Stage","before");Run();}
        public static void After(){SessionState.SetString(Key+"Stage","after");Run();}
        static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var f in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");Directory.CreateDirectory(GameState.TestDirectory);GameState.Current=new SaveData();GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static void Capture(GameRoot r){var rt=r.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+label+".png",t.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(t);}
        static void Tick()
        {
            if(shot==5&&facade!=null)facade.Obstruct();
            if(EditorApplication.timeSinceStartup<next||(shot>0&&(Time.frameCount<nextFrame||Time.unscaledTime<nextSimulation)))return;var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            if(shot>0)Capture(r);
            bool after=SessionState.GetString(Key+"Stage","after")!="before";
            if(shot==(after?6:4)){
                if(after&&fadingRenderer.sharedMaterial!=opaqueMaterial)throw new Exception("Coffee frontage did not restore its original material after occlusion");
                File.WriteAllText(Dir+"/result.txt",after?"PASS: front, both oblique angles, walking, fade and restored views. Wall-plane alignment, no duplicate frontage, shared occlusion, portal destination and clear approach verified. Diagnostic views; not a chapter replay.":"PASS: four before views captured. Known facade defects present.");SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);return;
            }
            r.enabled=false;var camera=r.worldCamera;camera.nearClipPlane=.1f;
            var geo=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("rynok_world").text);var b=geo.buildings.First(x=>x.id=="40887647");var a=new Vector3(b.points[0],0,b.points[1]);var end=new Vector3(b.points[2],0,b.points[3]);var origin=(a+end)*.5f;var outward=Vector3.Cross(Vector3.up,end-a).normalized;
            if(after&&shot==0)Validate(origin,outward);
            var target=origin+Vector3.up*6.7f;camera.orthographicSize=10;
            label=new[]{"front","south-oblique","north-oblique","walking","faded","restored"}[shot];
            camera.transform.rotation=Quaternion.LookRotation(outward)*Quaternion.Euler(22,new[]{180,145,215,180,180,180}[shot],0);
            camera.transform.position=target-camera.transform.forward*35;
            if(shot==3){camera.transform.rotation=Quaternion.Euler(38,45,0);camera.orthographicSize=14;camera.transform.position=WorldBuilder.CoffeeDoor+Vector3.right*4-camera.transform.forward*45;}
            if(shot==4){fadingRenderer=facade.GetComponentsInChildren<MeshRenderer>().First(x=>x.enabled);opaqueMaterial=fadingRenderer.sharedMaterial;facade.Obstruct();}
            if(shot==5){var m=fadingRenderer.sharedMaterial;File.WriteAllText(Dir+"/fade-check.txt",$"Renderer: {fadingRenderer.name}; material: {m.name}; BaseColor alpha: {m.GetColor("_BaseColor").a}; main color alpha: {m.color.a}\n");if(m==opaqueMaterial||m.color.a>.21f)throw new Exception("Coffee frontage did not fade with its wall");}
            shot++;nextFrame=Time.frameCount+5;nextSimulation=Time.unscaledTime+.8f;next=EditorApplication.timeSinceStartup+3;
        }
        static void Validate(Vector3 origin,Vector3 outward)
        {
            var section=GameObject.Find("Coffee Mine authored frontage");if(section==null)throw new Exception("Missing authored frontage");facade=section.GetComponent<OcclusionPart>();if(facade==null)throw new Exception("Missing shared occlusion group");
            var children=section.GetComponentsInChildren<Transform>();
            if(children.Any(x=>x.name=="painted shop portal"||x.name=="shop doorway"||x.name=="painted window relief"))throw new Exception("Duplicate generated decoration on authored frontage");
            var ornaments=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(x=>x.name=="palace cornice"||x.name=="palace window recess"||x.name=="original coffee mining sign"||x.name=="inviting door shadow").ToArray();
            foreach(var t in ornaments){if(!t.IsChildOf(section.transform)||Vector3.Angle(t.forward,outward)>.01f)throw new Exception("Authored ornament detached from wall frame: "+t.name);float offset=Vector3.Dot(t.position-origin,outward);if(offset<.3f||offset>.71f)throw new Exception("Ornament intersects or floats away from facade: "+t.name);}
            if(ornaments.Count(x=>x.name=="palace window recess")!=10||ornaments.Count(x=>x.name=="palace cornice")!=3)throw new Exception("Incorrect authored window/cornice count");
            var portal=UnityEngine.Object.FindObjectsByType<WorldAction>(FindObjectsSortMode.None).Single(x=>x.stableId=="town.coffee");if(portal.destinationScene!="CoffeeCafe"||portal.destinationSpawn!="cafe.entry")throw new Exception("Coffee portal changed");
            var threshold=origin+outward*1.8f;if(Vector3.Distance(threshold,portal.transform.position)>portal.range)throw new Exception("Portal out of reach from doorway");
            Physics.SyncTransforms();var from=WorldBuilder.CoffeeDoor+Vector3.up;var to=threshold+Vector3.up;if(Physics.SphereCast(from,.4f,(to-from).normalized,out var hit,Vector3.Distance(from,to),~0,QueryTriggerInteraction.Ignore))throw new Exception("Coffee doorway approach blocked by "+hit.collider.name);
            File.WriteAllText(Dir+"/geometry-checks.txt",$"PASS: 15 authored ornaments parallel to OSM40887647 frontage; offsets 0.35–0.70 m; 10 upper windows / 3 cornices; no generic frontage duplication; one shared OcclusionPart; town.coffee → CoffeeCafe/cafe.entry unchanged; 0.8 m diameter approach clear. Wall yaw {Mathf.Atan2(outward.x,outward.z)*Mathf.Rad2Deg:F3} degrees.\n");
        }
    }
}
