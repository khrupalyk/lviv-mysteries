using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class PalaceRouteProbe
    {
        const string SessionKey="PalaceRouteProbe",Dir="Builds/QA/art-refinement-08/route-probe";static double next;static bool seeded;
        static PalaceRouteProbe(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(SessionKey,false)){next=EditorApplication.timeSinceStartup+8;seeded=false;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Application.runInBackground=true;Directory.CreateDirectory(Dir);GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.entry",x=-441.9104f,z=-14.4824f,y=.075f,positionHasHeight=true};SessionState.SetBool(SessionKey,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/WesternCenter.unity");EditorApplication.isPlaying=true;}
        static void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",text+"\n"+stack);EditorApplication.Exit(1);}}
        static void Tick()
        {
            var root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!root)return;if(!seeded){seeded=true;GameState.TestDirectory=Path.GetFullPath(Dir+"/saves");GameState.Current=new SaveData{scene="WesternCenter",spawnId="ch2.entry",x=-441.9104f,z=-14.4824f,y=.075f,positionHasHeight=true};if(root.sceneKind!=SceneKind.WesternCenter){UnityEngine.SceneManagement.SceneManager.LoadScene("WesternCenter");next=EditorApplication.timeSinceStartup+8;return;}}
            if(EditorApplication.timeSinceStartup<next)return;Physics.SyncTransforms();var from=new Vector3(-441.9104f,.075f,-14.4824f);var to=new Vector3(-440,.075f,-17);var direction=(to-from).normalized;
            var lines=new List<string>();foreach(var hit in Physics.CapsuleCastAll(from+Vector3.up*.6f,from+Vector3.up*1.6f,.4f,direction,5).Where(h=>!(h.collider is CharacterController)).OrderBy(h=>h.distance))lines.Add($"{hit.distance:R} {hit.collider.GetType().Name} {hit.collider.name} parent={hit.collider.transform.parent?.name} point={hit.point} normal={hit.normal} bounds={hit.collider.bounds}");
            File.WriteAllLines(Dir+"/cast-hits.txt",lines);var shapes=new List<ReviewTelemetry.Shape>();var owners=new List<string>();
            foreach(var collider in UnityEngine.Object.FindObjectsByType<MeshCollider>()){
                if(!collider.enabled||collider.isTrigger||collider.bounds.min.y>1.6f||collider.bounds.max.y<.4f||!collider.sharedMesh)continue;var mesh=collider.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3){var v=new[]{collider.transform.TransformPoint(vertices[triangles[i]]),collider.transform.TransformPoint(vertices[triangles[i+1]]),collider.transform.TransformPoint(vertices[triangles[i+2]])};var normal=Vector3.Cross(v[1]-v[0],v[2]-v[0]).normalized;if(Mathf.Abs(normal.y)>.65f)continue;
                    var points=new List<Vector3>();for(int edge=0;edge<3;edge++){var a=v[edge];var b=v[(edge+1)%3];if((a.y>.9f)==(b.y>.9f)||Mathf.Abs(a.y-b.y)<.00001f)continue;points.Add(Vector3.Lerp(a,b,(.9f-a.y)/(b.y-a.y)));}
                    if(points.Count!=2||(points[1]-points[0]).sqrMagnitude<.0025f)continue;var side=Vector3.Cross(Vector3.up,points[1]-points[0]).normalized*.06f;var polygon=new List<float>();foreach(var p in new[]{points[0]-side,points[1]-side,points[1]+side,points[0]+side}){polygon.Add(p.x);polygon.Add(p.z);}shapes.Add(new ReviewTelemetry.Shape{polygon=polygon.ToArray()});owners.Add(collider.name+" / "+collider.transform.parent?.name);
                }
            }
            File.WriteAllText(Dir+"/mesh-wall-navigation.json",JsonUtility.ToJson(new ReviewTelemetry.Geometry{scene="WesternCenter",version=Application.version,runId="editor-source-mesh-slice-only",blockers=shapes.ToArray()}));File.WriteAllLines(Dir+"/mesh-wall-owners.txt",owners);File.WriteAllText(Dir+"/result.txt","Diagnostic only: capsule cast and source-derived vertical mesh-wall slices at 0.9m; walkable sloped triangles excluded. No game-state rewards or native position writes.");SessionState.SetBool(SessionKey,false);EditorApplication.Exit(0);
        }
    }
}
