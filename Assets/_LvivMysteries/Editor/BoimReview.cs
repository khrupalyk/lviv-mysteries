using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class BoimReview
    {
        const string Key="BoimReview",Dir="Builds/QA/art-refinement-04/boim";
        static int phase,frame;static double next;static bool capture;static Vector3 walkPosition,playerPosition;static Quaternion walkRotation;static float walkSize;static int walkMask;
        static readonly string[] Names={"front","left-oblique","right-oblique","walking-west","walking-north","walking-east","gameplay-overview"};
        static BoimReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;capture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run()
        {
            Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var f in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);
            var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);SessionState.SetString(Key+"UV",string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y)));UnityEngine.Object.DestroyImmediate(probe);
            GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="OldTown",spawnId="ch2.lv_boim",x=-42,z=-123.4f};GameState.Save();SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);EditorApplication.Exit(1);}}
        static Vector3[] Corners(Bounds b){var p=new System.Collections.Generic.List<Vector3>();for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)p.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));return p.ToArray();}
        static void Tick()
        {
            if(capture&&phase<3){var active=UnityEngine.Object.FindAnyObjectByType<GameRoot>();var model=GameObject.Find("Authored Boim Chapel OSM way/40793097");if(active&&model)active.FadeLandmarkForeground(model.transform);}
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!r)return;var tower=GameObject.Find("Authored Boim Chapel OSM way/40793097").transform;var cam=r.worldCamera;
            if(capture){var rt=cam.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Dir+"/"+Names[phase]+".png",image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.Destroy(image);capture=false;phase++;
                if(phase==Names.Length){r.EndOverview();if(cam.cullingMask!=walkMask||Quaternion.Angle(cam.transform.rotation,walkRotation)>.01f||Vector3.Distance(cam.transform.position,walkPosition)>.01f||Mathf.Abs(cam.orthographicSize-walkSize)>.01f||Vector3.Distance(r.player.transform.position,playerPosition)>.01f)throw new Exception("Boim view failed walking camera/player restoration");File.WriteAllText(Dir+"/result.txt","PASS: original exterior rendered front/oblique/walking/overview; five stable inspections exist outside footprints; source wall yaw and ground walls retained; no duplicate generic building; shared Cube UV unchanged; camera/player restore. Diagnostic setup, not normal-touch acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            }
            r.enabled=false;cam.nearClipPlane=.3f;
            if(phase<3){cam.transform.rotation=Quaternion.Euler(23,tower.eulerAngles.y+180+(phase==1?-35:phase==2?35:0),0);cam.orthographicSize=17;cam.transform.position=tower.position+Vector3.up*10-cam.transform.forward*160;}
            if(phase>=3&&phase<6){r.enabled=true;string suffix=phase==3?"portal":phase==4?"dome":"portraits";var action=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId=="map.boim."+suffix);r.player.enabled=false;r.player.transform.position=action.transform.position;r.player.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=r.player.transform.position+Vector3.right*4-cam.transform.forward*45;}
            if(phase==6){r.enabled=true;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.orthographicSize=14;cam.transform.position=r.player.transform.position+Vector3.right*4-cam.transform.forward*45;walkPosition=cam.transform.position;walkRotation=cam.transform.rotation;walkSize=cam.orthographicSize;walkMask=cam.cullingMask;playerPosition=r.player.transform.position;r.StartLandmarkView(tower,"Каплиця Боїмів");}
            if(phase==0){
                var actions=UnityEngine.Object.FindObjectsByType<WorldAction>().Where(a=>(a.stableId??"").StartsWith("map.boim.")).ToArray();if(actions.Length!=5||actions.Select(a=>a.stableId).Distinct().Count()!=5)throw new Exception("Five Boim inspection IDs required");
                foreach(var action in actions)foreach(var b in ChapterTwoMap.Geography().buildings)if(Inside(action.transform.position,b.points)&&!(b.holes??Array.Empty<GeoRing>()).Any(h=>Inside(action.transform.position,h.points)))throw new Exception("Boim inspection inside building: "+action.stableId+" "+b.id);
                if(GameObject.Find("OSM building 40793097"))throw new Exception("Duplicate generic Boim building");
                if(Mathf.Abs(Mathf.DeltaAngle(tower.eulerAngles.y,ChapterTwoMap.Place("LV_BOIM").yaw))>.01f)throw new Exception("Boim facade does not follow source wall edge");
                var solid=tower.GetComponentsInChildren<BoxCollider>().Where(c=>!c.isTrigger).ToArray();if(solid.Length!=4)throw new Exception("Boim original ground walls missing");
                var source=ChapterTwoMap.Geography().buildings.Single(b=>b.id=="40793097");foreach(var wall in solid){var expected=source.points;float distance=float.MaxValue;for(int i=0;i<expected.Length;i+=2){int j=(i+2)%expected.Length;var middle=new Vector3((expected[i]+expected[j])/2,wall.bounds.center.y,(expected[i+1]+expected[j+1])/2);distance=Mathf.Min(distance,Vector3.Distance(middle,wall.bounds.center));}if(distance>.02f)throw new Exception("Boim collision wall moved from OSM footprint");}
                var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);probe.SetActive(false);var uv=string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y));UnityEngine.Object.Destroy(probe);if(uv!=SessionState.GetString(Key+"UV",""))throw new Exception("Boim authoring mutated shared Cube UV");
                var bounds=new Bounds(tower.position,Vector3.zero);foreach(var render in tower.GetComponentsInChildren<Renderer>())if(render.enabled)bounds.Encapsulate(render.bounds);if(bounds.max.y<20||bounds.max.y>23)throw new Exception("Boim crown proportions outside authored reference range");
                if(GameState.Current.chapterFlags.Count>0)throw new Exception("Exterior exploration granted mission flags");
                File.WriteAllText(Dir+"/geometry.txt",$"Bounds {bounds}; authored height {bounds.max.y}; facade yaw {tower.eulerAngles.y}; ground walls {solid.Length}; five source-based inspection IDs; no interior portal.");
            }
            capture=true;next=EditorApplication.timeSinceStartup+5;frame=Time.frameCount+5;
        }
        static bool Inside(Vector3 p,float[] ring){bool inside=false;for(int i=0;i<ring.Length;i+=2){int j=(i+2)%ring.Length;if((ring[i+1]>p.z)!=(ring[j+1]>p.z)&&p.x<(ring[j]-ring[i])*(p.z-ring[i+1])/(ring[j+1]-ring[i+1])+ring[i])inside=!inside;}return inside;}
    }
}
