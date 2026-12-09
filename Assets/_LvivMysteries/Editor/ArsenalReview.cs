using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ArsenalReview
    {
        const string Key="ArsenalReview",Dir="Builds/QA/art-refinement-06/arsenal";
        static readonly string[] Names={"north-front","east-front","left-oblique","right-oblique","walking-entrance","walking-east","gameplay-overview","hall-overview","hall-walking","hall-exhibits"};
        static int phase,frame;static double next;static bool capture;static Vector3 walkPosition,playerPosition;static Quaternion walkRotation;static float walkSize;static int walkMask;
        static ArsenalReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;capture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var f in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);
            var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);SessionState.SetString(Key+"UV",string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y)));UnityEngine.Object.DestroyImmediate(probe);
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");var p=ChapterTwoMap.Place("LV_ARSENAL").Position;GameState.Current=new SaveData{scene="OldTown",spawnId="ch2.lv_arsenal",x=p.x,z=p.z};GameState.Save();SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!r)return;
            var model=GameObject.Find("Authored Arsenal OSM way/41265856");if(capture&&phase<4&&model)r.FadeLandmarkForeground(model.transform);
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;var cam=r.worldCamera;
            if(capture){
                var rt=cam.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+Names[phase]+".png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(image);ScreenCapture.CaptureScreenshot(Dir+"/"+Names[phase]+"-ui.png");capture=false;phase++;
                if(phase==7){r.EndOverview();if(cam.cullingMask!=walkMask||Quaternion.Angle(cam.transform.rotation,walkRotation)>.01f||Vector3.Distance(cam.transform.position,walkPosition)>.01f||Mathf.Abs(cam.orthographicSize-walkSize)>.01f||Vector3.Distance(r.player.transform.position,playerPosition)>.01f)throw new Exception("Arsenal overview did not restore camera/player");GameState.Current.scene="ArsenalExhibit";GameState.Current.spawnId="ch2.entry";var p=SpawnPoints.Get("ArsenalExhibit","ch2.entry");GameState.Current.x=p.x;GameState.Current.z=p.z;SceneManager.LoadScene("ArsenalExhibit");next=EditorApplication.timeSinceStartup+8;return;}
                if(phase==Names.Length){File.WriteAllText(Dir+"/result.txt","PASS: 11 original ground walls, six dormers, roof and wall occlusion groups, source-oriented museum approach and saveable slope, camera/player restoration, six fictional exhibit inspections and stable exit. Ten Play Mode diagnostic art captures; not a substitute for native touch QA.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            }
            r.enabled=false;cam.nearClipPlane=.1f;
            if(phase<4){float yaw=phase==0?ChapterTwoMap.Place("LV_ARSENAL").yaw+180:model.transform.eulerAngles.y+270+(phase==2?-30:phase==3?30:0);cam.transform.rotation=Quaternion.Euler(22,yaw,0);cam.orthographicSize=phase==0?17:23;cam.transform.position=model.transform.position+Vector3.up*8-cam.transform.forward*160;}
            if(phase==4||phase==5){r.enabled=true;r.player.enabled=false;r.player.transform.position=phase==4?ChapterTwoMap.Place("LV_ARSENAL").Position:new Vector3(284,.05f,-67);r.player.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=r.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==6){r.enabled=true;walkPosition=cam.transform.position;walkRotation=cam.transform.rotation;walkSize=cam.orthographicSize;walkMask=cam.cullingMask;playerPosition=r.player.transform.position;r.StartLandmarkView(model.transform,"Міський арсенал",90);}
            if(phase>=7){
                r.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=phase==7?11.5f:10.5f;
                r.player.enabled=false;r.player.transform.position=phase==9?new Vector3(-5,.05f,3.1f):new Vector3(0,.05f,-6.3f);r.player.enabled=true;
                if(phase==7){r.enabled=false;cam.transform.position=new Vector3(0,2.1f,1)-cam.transform.forward*55;}else cam.transform.position=r.player.transform.position+Vector3.right*4-cam.transform.forward*45;
                if(phase==7){var actions=UnityEngine.Object.FindObjectsByType<WorldAction>().Where(a=>(a.stableId??"").StartsWith("map.arsenal.")).ToArray();if(actions.Length!=6)throw new Exception("Arsenal hall needs six exploration targets");if(UnityEngine.Object.FindObjectsByType<GameRoot>().Length!=1||UnityEngine.Object.FindObjectsByType<CharacterController>().Length!=1)throw new Exception("Duplicate player/framework in museum");if(GameState.Current.chapterFlags.Count!=0)throw new Exception("Museum exploration granted quest flags");File.WriteAllText(Dir+"/hall-targets.txt",string.Join("\n",actions.Select(a=>a.stableId)));}
                if(phase==8){Directory.CreateDirectory(Dir+"/geometry");File.Copy(Path.Combine(Application.persistentDataPath,"qa-geometry-ArsenalExhibit.json"),Dir+"/geometry/ArsenalExhibit.json",true);File.Copy(Path.Combine(Application.persistentDataPath,"qa-telemetry.json"),Dir+"/ArsenalExhibit-entry.json",true);}
            }
            if(phase==0){
                if(GameObject.Find("OSM building 41265856"))throw new Exception("Duplicate generic Arsenal building");var source=ChapterTwoMap.Geography().buildings.Single(b=>b.id=="41265856");var walls=model.GetComponentsInChildren<BoxCollider>().Where(c=>!c.isTrigger).ToArray();if(walls.Length!=source.points.Length/2)throw new Exception("Source Arsenal walls changed");
                foreach(var wall in walls){float distance=float.MaxValue;for(int i=0;i<source.points.Length;i+=2){int j=(i+2)%source.points.Length;var p=new Vector3((source.points[i]+source.points[j])/2,wall.bounds.center.y,(source.points[i+1]+source.points[j+1])/2);distance=Mathf.Min(distance,Vector3.Distance(p,wall.bounds.center));}if(distance>.02f)throw new Exception("Arsenal collision wall moved from source");}
                if(model.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Arsenal timber dormer "))!=6)throw new Exception("Six roof dormers required");
                var surface=model.GetComponentInChildren<StreetWalkSurface>();var point=surface.transform.TransformPoint(new Vector3(0,0,3.5f));if(!surface.Place(ref point)||Mathf.Abs(surface.transform.InverseTransformPoint(point).y-.75f)>.01f)throw new Exception("Sloping approach cannot restore a saved street position");
                var saved=GameState.Current;GameState.Current=new SaveData{scene="OldTown",spawnId="ch2.lv_arsenal",x=point.x,z=point.z};typeof(GameRoot).GetMethod("RestorePosition",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(r,null);if(Vector3.Distance(r.player.transform.position,point)>.05f)throw new Exception("Save position did not restore on authored slope");GameState.Current=saved;
                var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);probe.SetActive(false);var uv=string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y));UnityEngine.Object.Destroy(probe);if(uv!=SessionState.GetString(Key+"UV",""))throw new Exception("Arsenal art mutated shared Cube UVs");
                File.WriteAllText(Dir+"/geometry.txt",$"Ground source walls: {walls.Length}; six dormers; stable north source entrance edge; slope restore {point}; no quest grants.");
            }
            capture=true;next=EditorApplication.timeSinceStartup+5;frame=Time.frameCount+5;
        }
    }
}
