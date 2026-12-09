using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AI;

namespace LvivMysteries.Editor
{
    // Existing builders use deferred Destroy and runtime bindings. Prepare inside
    // isolated Editor Play Mode, without a GameRoot, actor, camera, HUD or live save.
    [InitializeOnLoad] public static class NavigationPreparation
    {
        public const string AssetsFolder="Assets/_LvivMysteries/Resources/Exploration/Navigation";
        public static string ReportFolder=>Environment.GetEnvironmentVariable("LVIV_NAV_REPORTS")??"Builds/QA/camera-upgrade-v070/cam05";
        const string Key="LvivNavigationPreparation";
        static SceneKind[] scenes;static int index,phase,frame;static double next;
        static Transform world;static string sourceHash;static PreparedNavigationCatalog catalog;
        static readonly List<SceneReport> reports=new();
        [Serializable] sealed class SceneReport
        {
            public string scene,geometryHash;public int sources,excludedColliders,travelExclusions,triangles;public float radius,height,step,slope,voxel;public double buildSeconds;
            public Vector3 entry,nearestEntry;public bool entryOnMesh;public Bounds bounds;
        }
        [Serializable] sealed class Report{public string unity,package,sourceHash;public bool allScenesPrepared;public SceneReport[] scenes;}
        [Serializable] sealed class SourceFile{public string path,sha256;}
        [Serializable] sealed class SourceManifest{public string hash;public SourceFile[] files;}
        static NavigationPreparation()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
                try
                {
                    scenes=SelectedScenes();sourceHash=InputHash(true);index=phase=0;reports.Clear();
                    Directory.CreateDirectory(AssetsFolder);AssetDatabase.Refresh();
                    catalog=AssetDatabase.LoadAssetAtPath<PreparedNavigationCatalog>(AssetsFolder+"/Catalog.asset");
                    if(!catalog){catalog=ScriptableObject.CreateInstance<PreparedNavigationCatalog>();AssetDatabase.CreateAsset(catalog,AssetsFolder+"/Catalog.asset");}
                    catalog.schema=1;catalog.sourceHash=sourceHash;catalog.unityVersion=Application.unityVersion;catalog.packageVersion="2.0.16";
                    GameState.TestDirectory=Path.GetFullPath(ReportFolder+"/isolated-preparation-saves");GameState.Current=new SaveData();
                    next=EditorApplication.timeSinceStartup+.2;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
                }
                catch(Exception e){Fail(e.ToString());}
            };
        }
        [MenuItem("Tools/Lviv Mysteries/Camera Upgrade/Prepare Navigation (all scenes)")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Prepare navigation from Edit Mode.");
            Directory.CreateDirectory(ReportFolder);SessionState.SetBool(Key,true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
        }
        static SceneKind[] SelectedScenes()
        {
            var filter=Environment.GetEnvironmentVariable("LVIV_NAV_SCENES");
            return string.IsNullOrWhiteSpace(filter)?Enum.GetValues(typeof(SceneKind)).Cast<SceneKind>().ToArray():filter.Split(',').Select(x=>Enum.Parse<SceneKind>(x.Trim())).Distinct().ToArray();
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)Fail(message+"\n"+stack);}
        static void Fail(string message)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            Directory.CreateDirectory(ReportFolder);File.WriteAllText(ReportFolder+"/preparation-failure.txt",message);Debug.LogError(message);EditorApplication.Exit(1);
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next||Time.frameCount<frame)return;
            try
            {
                if(index==scenes.Length){Finish();return;}
                if(phase==0)
                {
                    GameState.Current=new SaveData{scene=scenes[index].ToString()};
                    world=new GameObject("Navigation preparation · "+scenes[index]).transform;
                    EnvironmentConstruction.Build(world,scenes[index],true);
                    // Deferred destruction of visual-only primitive colliders must settle.
                    phase=1;frame=Time.frameCount+2;next=EditorApplication.timeSinceStartup+.05;return;
                }
                Prepare(scenes[index]);UnityEngine.Object.Destroy(world.gameObject);world=null;phase=0;index++;frame=Time.frameCount+2;
                next=EditorApplication.timeSinceStartup+.05;
                if(index%4==0){Resources.UnloadUnusedAssets();GC.Collect();}
            }
            catch(Exception e){Fail(e.ToString());}
        }
        static bool Exclude(Collider collider,SceneKind scene)
        {
            if(!collider.enabled||collider.isTrigger||collider.gameObject.layer==CameraOcclusionManager.QueryLayer)return true;
            for(var t=collider.transform;t&&t!=world;t=t.parent)
            {
                string name=t.name.ToLowerInvariant();
                if(name.Contains("roof")||name.Contains("ceiling")||name.Contains("overview"))return true;
                if(scene==SceneKind.ItalianCourtyard&&name.Contains("upper occlusion"))return true;
            }
            return false;
        }
        static Bounds SceneBounds(SceneKind scene)
        {
            if(ChapterTwoMap.Outdoor(scene))
            {
                var b=ChapterTwoMap.Geography(scene.ToString()).bounds;
                return new Bounds(new Vector3((b[0]+b[1])/2,scene==SceneKind.HighCastleViewpoint?35:10,(b[2]+b[3])/2),new Vector3(b[1]-b[0],scene==SceneKind.HighCastleViewpoint?100:40,b[3]-b[2]));
            }
            var definition=world.GetComponentInChildren<InteriorOrbitDefinition>();
            if(scene==SceneKind.CoffeeMine)return new Bounds(new Vector3(0,4,17),new Vector3(25,12,48));
            if(!definition)throw new Exception("No interior dimensions for "+scene);
            return new Bounds(Vector3.up*definition.height/2,new Vector3(definition.size.x,definition.height+4,definition.size.y));
        }
        static void Prepare(SceneKind scene)
        {
            double started=EditorApplication.timeSinceStartup;Physics.SyncTransforms();
            var markups=new List<NavMeshBuildMarkup>();int excluded=0;
            foreach(var collider in world.GetComponentsInChildren<Collider>())if(Exclude(collider,scene)){markups.Add(new NavMeshBuildMarkup{root=collider.transform,ignoreFromBuild=true});excluded++;}
            var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(world,~CameraOcclusionManager.QueryMask,NavMeshCollectGeometry.PhysicsColliders,0,markups,sources);
            if(sources.Count==0)throw new Exception("No navigation geometry: "+scene);
            var bounds=SceneBounds(scene);int travelExclusions=AppendTravelExclusions(sources,scene,bounds);
            var settings=NavMesh.GetSettingsByID(0);if(settings.agentTypeID<0)throw new Exception("Default navigation agent settings unavailable");
            // Read the same motor defaults as GameRoot, without changing global settings.
            var motorObject=new GameObject("Preparation motor settings only");var motor=motorObject.AddComponent<CharacterController>();motor.enabled=false;motor.height=1.8f;motor.radius=.45f;
            settings.agentRadius=motor.radius;settings.agentHeight=motor.height;settings.agentClimb=motor.stepOffset;settings.agentSlope=motor.slopeLimit;UnityEngine.Object.Destroy(motorObject);
            settings.overrideVoxelSize=true;settings.voxelSize=.15f;settings.overrideTileSize=true;settings.tileSize=256;settings.minRegionArea=.2f;
            string geometry=GeometryHash(sources);
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(!data)throw new Exception("NavMesh build failed: "+scene);
            data.name=scene+" prepared navigation r0.45 h1.8";
            string path=AssetsFolder+"/"+scene+".asset";var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(existing){EditorUtility.CopySerialized(data,existing);UnityEngine.Object.Destroy(data);data=existing;EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);}
            else AssetDatabase.CreateAsset(data,path);
            var instance=NavMesh.AddNavMeshData(data);var triangulation=NavMesh.CalculateTriangulation();
            var entry=SpawnPoints.Get(scene.ToString(),SpawnPoints.Entry(scene.ToString()));
            bool valid=NavMesh.SamplePosition(entry,out var hit,2,NavMesh.AllAreas)&&Mathf.Abs(hit.position.y-entry.y)<1.5f;
            instance.Remove();
            if(triangulation.indices.Length==0)throw new Exception("Empty NavMesh triangles: "+scene);
            var item=new PreparedNavigationEntry{scene=scene,data=data,sourceHash=sourceHash,geometryHash=geometry,bounds=bounds,sources=sources.Count,triangles=triangulation.indices.Length/3,radius=settings.agentRadius,height=settings.agentHeight,step=settings.agentClimb,slope=settings.agentSlope};
            var entries=new List<PreparedNavigationEntry>(catalog.entries??Array.Empty<PreparedNavigationEntry>());entries.RemoveAll(x=>x.scene==scene);entries.Add(item);catalog.entries=entries.OrderBy(x=>x.scene).ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            reports.Add(new SceneReport{scene=scene.ToString(),geometryHash=geometry,sources=sources.Count,excludedColliders=excluded,travelExclusions=travelExclusions,triangles=item.triangles,radius=item.radius,height=item.height,step=item.step,slope=item.slope,voxel=settings.voxelSize,bounds=bounds,entry=entry,nearestEntry=hit.position,entryOnMesh=valid,buildSeconds=EditorApplication.timeSinceStartup-started});
            File.WriteAllText(ReportFolder+"/preparation-progress.json",JsonUtility.ToJson(new Report{unity=Application.unityVersion,package="2.0.16",sourceHash=sourceHash,allScenesPrepared=false,scenes=reports.ToArray()},true));
            Debug.Log("LVIV_NAV_PREPARED "+scene+" sources="+sources.Count+" triangles="+item.triangles+" entry="+valid+" seconds="+(EditorApplication.timeSinceStartup-started).ToString("F3",CultureInfo.InvariantCulture));
        }
        static void Finish()
        {
            bool complete=Enum.GetValues(typeof(SceneKind)).Cast<SceneKind>().All(s=>catalog.Valid(catalog.Find(s)));
            File.WriteAllText(ReportFolder+"/preparation-result.json",JsonUtility.ToJson(new Report{unity=Application.unityVersion,package="2.0.16",sourceHash=sourceHash,allScenesPrepared=complete,scenes=reports.ToArray()},true));
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;EditorApplication.Exit(0);
        }
        public static string InputHash(bool writeManifest=false)
        {
            string package=UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Unity.AI.Navigation.NavMeshSurface).Assembly)?.version;
            if(package!="2.0.16")throw new BuildFailedException("Expected AI Navigation 2.0.16, found "+package);
            var paths=Directory.GetFiles("Assets/_LvivMysteries/Scripts","*.cs",SearchOption.AllDirectories)
                // Public store contact/policy text has no geometry or navigation data.
                // A release may embed its hosted policy URL without rebuilding meshes.
                .Concat(Directory.GetFiles("Assets/_LvivMysteries/Resources","*",SearchOption.AllDirectories).Where(p=>!p.EndsWith(".meta")&&!p.Replace('\\','/').Contains("/Exploration/Navigation/")&&!p.Replace('\\','/').Contains("/Exploration/Prepared/")&&!p.Replace('\\','/').Contains("/Resources/Store/")))
                .Concat(new[]{"Assets/_LvivMysteries/Editor/NavigationPreparation.cs","Packages/manifest.json","Packages/packages-lock.json","ProjectSettings/NavMeshAreas.asset","ProjectSettings/PhysicsManager.asset","ProjectSettings/TagManager.asset"}.Where(File.Exists)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            var files=paths.Select(p=>new SourceFile{path=p.Replace('\\','/'),sha256=Hex(Hash(File.ReadAllBytes(p)))}).ToArray();
            string hash=Hex(Hash(Encoding.UTF8.GetBytes(string.Join("\n",files.Select(x=>x.path+":"+x.sha256))+"\nUnity:"+Application.unityVersion+";Navigation:2.0.16;surfaces:true;r:.45;h:1.8;voxel:.15;tile:256")));
            if(writeManifest){Directory.CreateDirectory(ReportFolder);File.WriteAllText(ReportFolder+"/source-manifest.json",JsonUtility.ToJson(new SourceManifest{hash=hash,files=files},true));}
            return hash;
        }
        static int AppendTravelExclusions(List<NavMeshBuildSource> sources,SceneKind scene,Bounds bounds)
        {
            int count=0,area=NavMesh.GetAreaFromName("Not Walkable");
            void Box(float minX,float maxX,float minZ,float maxZ)
            {
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,area=area,transform=Matrix4x4.TRS(new Vector3((minX+maxX)/2,3,(minZ+maxZ)/2),Quaternion.identity,Vector3.one),size=new Vector3(maxX-minX,12,maxZ-minZ)});count++;
            }
            // Navigation-only exclusions mirror the existing automatic travel tests.
            // They are not new physical barriers and never change manual traversal.
            if(scene==SceneKind.OldTown){Box(-410,-280,147,bounds.max.z+2);Box(bounds.min.x-2,-441,-17,10);}
            if(scene==SceneKind.OperaPlaza)Box(-410,-280,bounds.min.z-2,145);
            if(scene==SceneKind.WesternCenter)Box(-441,bounds.max.x+2,-17,10);
            if(scene==SceneKind.MuseumApproach)
            {
                var q=Quaternion.Euler(0,FolkMuseumMap.Details.yaw,0);var center=FolkMuseumMap.Details.gate.Position+q*new Vector3(0,3,-5.25f);
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,area=area,transform=Matrix4x4.TRS(center,q,Vector3.one),size=new Vector3(5.2f,12,9.5f)});count++;
            }
            return count;
        }
        static string GeometryHash(List<NavMeshBuildSource> sources)
        {
            var text=new StringBuilder();var meshHashes=new Dictionary<Mesh,string>();
            foreach(var source in sources)
            {
                text.Append((int)source.shape).Append(':').Append(source.area).Append(':');
                for(int i=0;i<16;i++)text.Append(source.transform[i].ToString("R",CultureInfo.InvariantCulture)).Append(',');
                text.Append(source.size.ToString("F6"));
                if(source.sourceObject is Mesh mesh)
                {
                    if(!meshHashes.TryGetValue(mesh,out string hash))
                    {
                        var geometry=new StringBuilder();foreach(var v in mesh.vertices)geometry.Append(v.x.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(v.y.ToString("R",CultureInfo.InvariantCulture)).Append(',').Append(v.z.ToString("R",CultureInfo.InvariantCulture)).Append(';');
                        foreach(int triangle in mesh.triangles)geometry.Append(triangle).Append(',');hash=Hex(Hash(Encoding.UTF8.GetBytes(geometry.ToString())));meshHashes[mesh]=hash;
                    }
                    text.Append(hash);
                }
                text.Append('\n');
            }
            return Hex(Hash(Encoding.UTF8.GetBytes(text.ToString())));
        }
        static byte[] Hash(byte[] bytes){using(var sha=SHA256.Create())return sha.ComputeHash(bytes);}
        static string Hex(byte[] bytes)=>BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
        [MenuItem("Tools/Lviv Mysteries/Camera Upgrade/Validate Prepared Navigation")]
        public static void Validate()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PreparedNavigationCatalog>(AssetsFolder+"/Catalog.asset");
            if(!catalog||catalog.sourceHash!=InputHash()||catalog.unityVersion!=Application.unityVersion||catalog.packageVersion!="2.0.16")throw new BuildFailedException("Prepared navigation missing/stale. Run NavigationPreparation.Run.");
            foreach(SceneKind scene in Enum.GetValues(typeof(SceneKind)))if(!catalog.Valid(catalog.Find(scene)))throw new BuildFailedException("Prepared navigation missing/stale for "+scene);
            Debug.Log("LVIV_NAVIGATION_VALIDATED 27 scenes, radius0.45 height1.8");
        }
    }
    public sealed class NavigationBuildValidation:IPreprocessBuildWithReport
    {
        public int callbackOrder=>0;
        public void OnPreprocessBuild(BuildReport report){if(ExplorationConfiguration.Load().navigationEnabled)NavigationPreparation.Validate();}
    }
}
