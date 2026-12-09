using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ArtOperaReview
    {
        const string Key="ArtOperaReview",Dir="Builds/QA/art-refinement-04/opera-facade";
        static int shot,nextFrame,walkingMask;static double next;static bool capture;static Vector3 walkingPosition,playerPosition;static Quaternion walkingRotation;static float walkingSize;
        static readonly string[] Names={"front","left-oblique","right-oblique","facade-close"};
        static ArtOperaReview(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){shot=0;capture=false;next=EditorApplication.timeSinceStartup+8;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);SessionState.SetString(Key+"CubeUV",string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y)));UnityEngine.Object.DestroyImmediate(probe);Application.runInBackground=true;Directory.CreateDirectory(Dir);foreach(var f in Directory.GetFiles(Dir,"*.png"))File.Delete(f);foreach(var f in new[]{"result.txt","failure.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="OperaPlaza",spawnId="ch2.entry"};GameState.Save();SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths().Single(p=>p.EndsWith("/OperaPlaza.unity")));EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Show();EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<nextFrame)return;
            var r=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(r==null)return;
            var portico=GameObject.Find("Opera portico and pediment").transform;var cam=r.worldCamera;
            if(capture){var rt=cam.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+(shot<4?Names[shot]:"gameplay-overview")+".png",t.EncodeToPNG());RenderTexture.active=old;UnityEngine.Object.Destroy(t);capture=false;shot++;
                if(shot==5){r.EndOverview();if(cam.cullingMask!=walkingMask||Quaternion.Angle(cam.transform.rotation,walkingRotation)>.01f||Vector3.Distance(cam.transform.position,walkingPosition)>.01f||Mathf.Abs(cam.orthographicSize-walkingSize)>.01f||Vector3.Distance(r.player.transform.position,playerPosition)>.01f)throw new Exception("Opera walking camera or player failed restoration");for(int i=0;i<2;i++){r.StartOverview();r.EndOverview();if(cam.cullingMask!=walkingMask)throw new Exception("Repeated overview corrupted culling mask");}File.WriteAllText(Dir+"/result.txt","PASS: front, both oblique elevations and actual overview rendered. Shared primitive UVs remain unchanged. Walking camera, mask and player position restore; repeated overview remains safe. Diagnostic setup, not touch gameplay acceptance.");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
            }
            if(shot==4){r.enabled=true;r.player.transform.position=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId=="map.opera.overview").transform.position;cam.transform.rotation=Quaternion.Euler(38,45,0);cam.nearClipPlane=.3f;cam.orthographicSize=14;cam.transform.position=r.player.transform.position+Vector3.right*4-cam.transform.forward*45;walkingMask=cam.cullingMask;walkingPosition=cam.transform.position;walkingRotation=cam.transform.rotation;walkingSize=cam.orthographicSize;playerPosition=r.player.transform.position;r.StartOverview();next=EditorApplication.timeSinceStartup+5;nextFrame=Time.frameCount+5;capture=true;return;}
            r.enabled=false;cam.transform.rotation=Quaternion.Euler(25,portico.eulerAngles.y+180+(shot==1?-35:shot==2?35:0),0);
            var landmark=UnityEngine.Object.FindAnyObjectByType<ChapterTwoLandmark>();var points=landmark.GetComponentsInChildren<Renderer>().Where(x=>x.enabled).SelectMany(x=>Corners(x.bounds)).ToArray();
            float minX=points.Min(p=>Vector3.Dot(p,cam.transform.right)),maxX=points.Max(p=>Vector3.Dot(p,cam.transform.right)),minY=points.Min(p=>Vector3.Dot(p,cam.transform.up)),maxY=points.Max(p=>Vector3.Dot(p,cam.transform.up));
            var focus=cam.transform.right*((minX+maxX)*.5f)+cam.transform.up*((minY+maxY)*.5f)+cam.transform.forward*Vector3.Dot(portico.position,cam.transform.forward);
            cam.orthographicSize=Mathf.Max((maxY-minY)/1.84f,(maxX-minX)/1.84f/cam.aspect);cam.transform.position=focus-cam.transform.forward*160;
            if(shot==3){cam.transform.rotation=Quaternion.Euler(18,portico.eulerAngles.y+180,0);cam.orthographicSize=20.5f;cam.transform.position=portico.position+Vector3.up*17.5f-cam.transform.forward*160;}
            cam.nearClipPlane=Mathf.Max(.1f,points.Min(p=>Vector3.Dot(p-cam.transform.position,cam.transform.forward))-3);
            if(shot==0){var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);probe.SetActive(false);var current=string.Join(";",probe.GetComponent<MeshFilter>().sharedMesh.uv.Select(p=>p.x+","+p.y));UnityEngine.Object.Destroy(probe);if(current!=SessionState.GetString(Key+"CubeUV",""))throw new Exception("Opera authoring changed shared primitive UVs");var pediment=GameObject.Find("Opera triangular pediment").GetComponent<Renderer>();var figures=portico.GetComponentsInChildren<Transform>().Where(t=>t.name=="Opera allegorical sculpture").ToArray();if(figures.Length!=3)throw new Exception("Opera sculptural accents missing");File.WriteAllText(Dir+"/geometry.txt",$"Front {portico.position}; yaw {portico.eulerAngles.y}; pediment bounds {pediment.bounds}; allegory positions {string.Join(", ",figures.Select(t=>t.position.ToString()))}");}
            next=EditorApplication.timeSinceStartup+4;nextFrame=Time.frameCount+5;capture=true;
        }
        static Vector3[] Corners(Bounds b){var points=new System.Collections.Generic.List<Vector3>();for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));return points.ToArray();}
    }
}
