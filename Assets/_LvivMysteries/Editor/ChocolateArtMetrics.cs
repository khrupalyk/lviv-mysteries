using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;
namespace LvivMysteries.Editor
{
    // Editor rendering/asset-budget diagnostics, separate from Android frame-time evidence.
    [InitializeOnLoad] public static class ChocolateArtMetrics
    {
        const string Key="ChocolateArtMetrics";
        static readonly string[] scenes={"ChocolateShop","ChocolateWorkshop","ChocolateCafe","ChocolateTerrace"};
        static int index=-1;static double next;static readonly System.Collections.Generic.List<string> lines=new();
        static ChocolateArtMetrics(){EditorApplication.playModeStateChanged+=Mode;}
        public static void Run(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);var view=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));view.Show();view.Focus();EditorApplication.isPlaying=true;}
        static void Mode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
            GameState.TestDirectory=Path.GetFullPath("Builds/QA/v0.4/art-metrics-saves");Directory.CreateDirectory(GameState.TestDirectory);next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;
            lines.Add("Editor Game View diagnostics. UnityStats includes UI/editor render context; CPU frustum triangle count is an estimate, not Android GPU occlusion/draw-call telemetry.");
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            if(index>=0)
            {
                var root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();var planes=GeometryUtility.CalculateFrustumPlanes(root.worldCamera);long tris=0;int renderers=0;
                foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {var r=f.GetComponent<MeshRenderer>();if(r==null||!r.enabled||f.sharedMesh==null||!GeometryUtility.TestPlanesAABB(planes,r.bounds))continue;renderers++;tris+=f.sharedMesh.triangles.Length/3;}
                lines.Add(scenes[index]+" frustum_mesh_triangles="+tris+" frustum_mesh_renderers="+renderers);
                var stats=typeof(EditorApplication).Assembly.GetType("UnityEditor.UnityStats");
                foreach(var name in new[]{"drawCalls","batches","triangles","vertices","usedTextureMemorySize"})
                {var p=stats?.GetProperty(name,BindingFlags.Public|BindingFlags.Static);var f=stats?.GetField(name,BindingFlags.Public|BindingFlags.Static);lines.Add("  UnityStats."+name+"="+(p?.GetValue(null)??f?.GetValue(null)??"unavailable"));}
            }
            index++;
            if(index>=scenes.Length)
            {
                long bytes=0;foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/_LvivMysteries/Resources/Chocolate"}))
                {var p=AssetDatabase.GUIDToAssetPath(guid);var t=AssetDatabase.LoadAssetAtPath<Texture2D>(p);var n=Profiler.GetRuntimeMemorySizeLong(t);bytes+=n;lines.Add(p+" "+t.width+"x"+t.height+" editor_runtime_bytes="+n);}
                lines.Add("All Chocolate source textures loaded for diagnostic: editor_runtime_bytes="+bytes);lines.Add("ART_METRICS_PASS");
                File.WriteAllLines("Builds/QA/v0.4/art-metrics.txt",lines);EditorApplication.update-=Tick;SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
            }
            var scene=scenes[index];var spawn=SpawnPoints.Entry(scene);var pos=SpawnPoints.Get(scene,spawn);GameState.Current=new SaveData{scene=scene,spawnId=spawn,x=pos.x,z=pos.z};GameState.Save();SceneManager.LoadScene(scene);next=EditorApplication.timeSinceStartup+8;
        }
    }
}
