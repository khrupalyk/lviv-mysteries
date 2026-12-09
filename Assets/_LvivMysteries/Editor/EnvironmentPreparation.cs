using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static partial class EnvironmentPreparation
    {
        public const string Folder="Assets/_LvivMysteries/Resources/Exploration/Prepared";
        public static string ReportFolder=>Environment.GetEnvironmentVariable("LVIV_WORLD_REPORTS")??"Builds/QA/camera-upgrade-v070/cam07a";
        const string Key="LvivPreparedOldTown";static int phase,frame;static Transform world;static OverviewBatch overview;
        static MonoBehaviour[] scripts;static bool[] enabledScripts;static string inputHash;static PreparedOcclusionData visibility;
        static readonly HashSet<Object> visited=new();static PreparedEnvironmentPool pool,meshPool;static int assets;
        static int meshCount,textureCount,nonReadableRenderMeshes,cpuRetainedMeshes,staticBatchRenderers,renderMeshesBefore,renderMeshesAfter;static long meshVertices,meshIndices,meshBytes,texturePixels;static readonly Dictionary<string,int> dependencyTypes=new();
        [Serializable] sealed class ExportReport{public bool pass;public string sourceHash;public int objects,renderers,colliders,actions,chunks,assets,visibilityGroups,materialSets,maxChunkObjects,meshAssets,textureAssets,duplicateMeshesRemoved,nonReadableRenderMeshes,cpuRetainedMeshes,staticBatchRenderers,renderMeshesBefore,renderMeshesAfter;public long meshVertices,meshIndices,meshRuntimeBytes,texturePixels;public string[] componentTypes,privateConfigurationWarnings,dependencyTypes;}
        [Serializable] sealed class MeshPoolReport{public string path;public int meshes;public long bytes;}
        [Serializable] sealed class MeshPoolManifest{public long sharedBytes;public MeshPoolReport[] pools;}
        static EnvironmentPreparation()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
                phase=0;frame=Time.frameCount+2;GameState.TestDirectory=Path.GetFullPath(ReportFolder+"/isolated-saves");GameState.Current=new SaveData();
                Application.logMessageReceived+=Log;EditorApplication.update+=Tick;
            };
        }
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Preparation requires an isolated Edit Mode session");
            Directory.CreateDirectory(ReportFolder);SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)Fail(message+"\n"+stack);}
        static void Fail(string error){SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;File.WriteAllText(ReportFolder+"/preparation-failure.txt",error);EditorApplication.Exit(1);}
        static void Tick()
        {
            if(Time.frameCount<frame)return;
            try
            {
                if(phase==0)
                {
                    inputHash=InputHash();world=new GameObject("Old Town World").transform;EnvironmentConstruction.Build(world,SceneKind.OldTown,true);ChapterInteractionAdapter.BindScene();
                    scripts=world.GetComponentsInChildren<MonoBehaviour>(true);enabledScripts=scripts.Select(s=>s.enabled).ToArray();foreach(var s in scripts)s.enabled=false;
                    phase++;frame=Time.frameCount+2;return;
                }
                if(phase==1)
                {
                    RynokLightingBake090.Apply(world);OcclusionOwnership.PrepareSemantics(world);overview=world.gameObject.AddComponent<OverviewBatch>();overview.Capture(world);WorldOptimization.Combine(world);overview.Build(world);
                    phase++;frame=Time.frameCount+2;return;
                }
                if(phase==2)
                {
                    // Largest vertical size at the narrowest supported aspect, with
                    // widest horizontal coverage. Runtime remains38/45 and fits HUD.
                    var rotation=Quaternion.Euler(38,45,0);var right=rotation*Vector3.right;var up=rotation*Vector3.up;var points=new List<Vector3>();
                    var hall=world.GetComponentInChildren<TownHallLandmark>();foreach(var r in hall.GetComponentsInChildren<Renderer>())if(r.enabled){var b=r.bounds;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));}
                    foreach(var action in world.GetComponentsInChildren<WorldAction>())if(action.kind==ActionKind.Fountain){points.Add(action.transform.position+Vector3.one*3);points.Add(action.transform.position-Vector3.one*3);}
                    float minX=points.Min(p=>Vector3.Dot(p,right)),maxX=points.Max(p=>Vector3.Dot(p,right)),minY=points.Min(p=>Vector3.Dot(p,up)),maxY=points.Max(p=>Vector3.Dot(p,up));
                    float size=Mathf.Max((maxY-minY)/2/.64f,(maxX-minX)/2/(480f/360)/.92f);var focus=right*((minX+maxX)/2)+up*((minY+maxY)/2)-up*size*.06f;
                    var camera=new GameObject("Preparation framing only").AddComponent<Camera>();camera.enabled=false;camera.aspect=960f/360;camera.transform.rotation=rotation;overview.PrepareEnvelope(camera,focus,size);Object.Destroy(camera.gameObject);
                    phase++;frame=Time.frameCount+2;return;
                }
                if(phase==3)
                {
                    var manager=world.gameObject.AddComponent<CameraOcclusionManager>();manager.Initialize(world);visibility=manager.ExportPrepared(world,inputHash);Object.Destroy(manager);
                    // Capture has already produced the final overview. These
                    // builder-only LOD references would retain unused source meshes.
                    foreach(var lod in world.GetComponentsInChildren<FacadeLod>(true))Object.Destroy(lod);
                    phase++;frame=Time.frameCount+2;return;
                }
                Export();SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;EditorApplication.Exit(0);
            }
            catch(Exception e){Fail(e.ToString());}
        }
        static void Export()
        {
            var data=world.gameObject.AddComponent<PreparedEnvironment>();data.sourceHash=inputHash;data.overview=overview;data.visibility=visibility;
            // Builders/compaction can defer destruction until a later Play frame.
            // Restore only components that survived; preserve matching enable flags.
            var surviving=Enumerable.Range(0,scripts.Length).Where(i=>scripts[i]).ToArray();
            data.behaviours=surviving.Select(i=>scripts[i]).ToArray();data.behaviourEnabled=surviving.Select(i=>enabledScripts[i]).ToArray();
            data.sourceObjects=world.GetComponentsInChildren<Transform>(true).Length;data.sourceRenderers=world.GetComponentsInChildren<Renderer>(true).Length;data.sourceColliders=world.GetComponentsInChildren<Collider>(true).Length;data.sourceActions=world.GetComponentsInChildren<WorldAction>(true).Length;
            var chunks=RuntimeChunks(data);
            PrepareStaticMeshBuffers(chunks);
            var warnings=new List<string>();
            foreach(var s in scripts)
            {
                if(!s)continue;
                foreach(var f in s.GetType().GetFields(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
                {
                    if(f.IsStatic||f.IsDefined(typeof(SerializeField),true))continue;var value=f.GetValue(s);
                    if(value is Object reference&&reference&&(reference is GameObject||reference is Component)&&!EditorUtility.IsPersistent(reference))warnings.Add(s.GetType().Name+"."+f.Name+" on "+s.name);
                }
            }
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            // Only generated output paths are replaced. Authored inputs stay outside.
            AssetDatabase.DeleteAsset(Folder+"/OldTownWorld.prefab");AssetDatabase.DeleteAsset(Folder+"/OldTownAssets.asset");
            pool=ScriptableObject.CreateInstance<PreparedEnvironmentPool>();AssetDatabase.CreateAsset(pool,Folder+"/OldTownAssets.asset");visited.Clear();assets=0;meshCount=textureCount=0;meshVertices=meshIndices=meshBytes=texturePixels=0;dependencyTypes.Clear();PreparedMeshDeduplication.Reset();
            string meshDirectory=Folder+"/MeshPools";AssetDatabase.DeleteAsset(meshDirectory);Directory.CreateDirectory(meshDirectory);AssetDatabase.Refresh();
            var poolReports=new List<MeshPoolReport>();
            for(int i=0;i<chunks.Count;i++)
            {
                string meshPath=meshDirectory+"/OldTownMesh-"+i.ToString("D3")+".asset";meshPool=ScriptableObject.CreateInstance<PreparedEnvironmentPool>();AssetDatabase.CreateAsset(meshPool,meshPath);int before=meshCount;
                foreach(var component in chunks[i].GetComponentsInChildren<Component>(true))if(component)References(component);
                meshPool.assetCount=meshCount-before;AssetDatabase.SetMainObject(meshPool,meshPath);EditorUtility.SetDirty(meshPool);AssetDatabase.SaveAssetIfDirty(meshPool);
                poolReports.Add(new MeshPoolReport{path=meshPath,meshes=meshPool.assetCount,bytes=new FileInfo(meshPath).Length});
            }
            ConfigureMeshReadability(chunks);
            // Save the flag policy after all references have been canonicalized;
            // a later collider must never inherit a render-only policy by dedup.
            foreach(var entry in poolReports){var main=AssetDatabase.LoadMainAssetAtPath(entry.path);EditorUtility.SetDirty(main);AssetDatabase.SaveAssetIfDirty(main);entry.bytes=new FileInfo(entry.path).Length;}
            pool.assetCount=assets-meshCount;AssetDatabase.SetMainObject(pool,Folder+"/OldTownAssets.asset");EditorUtility.SetDirty(pool);AssetDatabase.SaveAssetIfDirty(pool);
            File.WriteAllText(ReportFolder+"/mesh-pool-manifest.json",JsonUtility.ToJson(new MeshPoolManifest{sharedBytes=new FileInfo(Folder+"/OldTownAssets.asset").Length,pools=poolReports.ToArray()},true));
            var chunkResources=SaveRuntimeChunks(chunks);
            Directory.CreateDirectory(DiagnosticFolder);AssetDatabase.Refresh();
            var prefab=PrefabUtility.SaveAsPrefabAsset(world.gameObject,DiagnosticFolder+"/OldTownWorld.prefab");if(!prefab)throw new InvalidOperationException("Prepared OldTown diagnostic prefab save failed");
            var path=Folder+"/OldTown.asset";var catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(path);if(!catalog){catalog=ScriptableObject.CreateInstance<PreparedEnvironmentCatalog>();AssetDatabase.CreateAsset(catalog,path);}
            catalog.schema=2;catalog.scene=SceneKind.OldTown;catalog.unityVersion=Application.unityVersion;catalog.sourceHash=inputHash;catalog.prefabResource="";catalog.chunkResources=chunkResources;catalog.bundleFile="";catalog.bundleSourceHash="";catalog.bundleAssets=Array.Empty<string>();catalog.bundleCrc=0;catalog.chunks=chunks.Count;catalog.objects=data.sourceObjects;catalog.renderers=data.sourceRenderers;catalog.colliders=data.sourceColliders;catalog.actions=data.sourceActions;catalog.assets=assets;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            var report=new ExportReport{pass=true,sourceHash=inputHash,objects=catalog.objects,renderers=catalog.renderers,colliders=catalog.colliders,actions=catalog.actions,chunks=catalog.chunks,assets=assets,visibilityGroups=visibility.groups.Length,materialSets=visibility.library.materialSets.Length,maxChunkObjects=chunks.Max(c=>c.GetComponentsInChildren<Transform>(true).Length),componentTypes=scripts.Where(s=>s).Select(s=>s.GetType().FullName).Distinct().OrderBy(x=>x).ToArray(),privateConfigurationWarnings=warnings.ToArray(),meshAssets=meshCount,textureAssets=textureCount,duplicateMeshesRemoved=PreparedMeshDeduplication.DuplicateMeshes,nonReadableRenderMeshes=nonReadableRenderMeshes,cpuRetainedMeshes=cpuRetainedMeshes,staticBatchRenderers=staticBatchRenderers,renderMeshesBefore=renderMeshesBefore,renderMeshesAfter=renderMeshesAfter,meshVertices=meshVertices,meshIndices=meshIndices,meshRuntimeBytes=meshBytes,texturePixels=texturePixels,dependencyTypes=dependencyTypes.OrderBy(p=>p.Key).Select(p=>p.Key+":"+p.Value).ToArray()};File.WriteAllText(ReportFolder+"/preparation-result.json",JsonUtility.ToJson(report,true));
            Debug.Log("LVIV_PREPARED_ENVIRONMENT objects="+catalog.objects+" chunks="+catalog.chunks+" assets="+assets+" actions="+catalog.actions+" warnings="+warnings.Count);
        }
        static void PrepareStaticMeshBuffers(List<Transform> chunks)
        {
            var beforeMeshes=new HashSet<Mesh>();var afterMeshes=new HashSet<Mesh>();staticBatchRenderers=0;
            foreach(var chunk in chunks)
            {
                var candidates=chunk.GetComponentsInChildren<MeshFilter>(true).Where(f=>
                {
                    var r=f.GetComponent<MeshRenderer>();return r&&r.enabled&&f.sharedMesh&&!f.GetComponentInParent<TMPro.TMP_Text>()&&!f.GetComponentInParent<WaterMotion>()&&!f.GetComponentInParent<SteamMotion>()&&!f.GetComponentInParent<ChapterBillboard>()&&!f.GetComponentInParent<ChapterVisual>()&&!f.GetComponentInParent<ChocolateVisual>()&&!f.GetComponentInParent<ChapterTwoRewardVisual>()&&!f.GetComponentInParent<BambetliBenchVisual>()&&!f.GetComponentInParent<ArsenalBoardVisual>()&&!f.GetComponentInParent<CityGimmickVisual>();
                }).ToArray();
                var renderers=candidates.Select(f=>f.GetComponent<MeshRenderer>()).ToArray();var materials=renderers.Select(r=>r.sharedMaterials).ToArray();
                var originals=candidates.Select(f=>f.sharedMesh).ToArray();var matrices=candidates.Select(f=>f.transform.localToWorldMatrix).ToArray();
                foreach(var filter in candidates)beforeMeshes.Add(filter.sharedMesh);
                StaticBatchingUtility.Combine(candidates.Select(f=>f.gameObject).ToArray(),chunk.gameObject);
                var vertices=new Dictionary<Mesh,Vector3[]>();
                Vector3[] Points(Mesh mesh)
                {
                    if(!vertices.TryGetValue(mesh,out var points))using(var data=MeshUtility.AcquireReadOnlyMeshData(mesh))using(var buffer=new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount,Unity.Collections.Allocator.Temp))
                    {data[0].GetVertices(buffer);vertices.Add(mesh,points=buffer.ToArray());}
                    return points;
                }
                for(int i=0;i<candidates.Length;i++)
                {
                    var renderer=renderers[i];if(!renderer.sharedMaterials.SequenceEqual(materials[i]))throw new InvalidOperationException("Static preparation changed material ownership: "+renderer.name);
                    // Static batching can tighten rotated AABBs. Verify actual
                    // world-space triangle streams rather than requiring the old
                    // looser mesh-bounds transform to remain byte-identical.
                    var source=originals[i];var target=candidates[i].sharedMesh;var a=Points(source);var b=Points(target);var matrix=renderer.isPartOfStaticBatch?chunk.localToWorldMatrix:candidates[i].transform.localToWorldMatrix;
                    int first=renderer.isPartOfStaticBatch?renderer.subMeshStartIndex:0;
                    for(int sub=0;sub<source.subMeshCount;sub++)
                    {
                        var ia=ReadPreparedIndices(source,sub);var ib=ReadPreparedIndices(target,first+sub);if(ia.Length!=ib.Length)throw new InvalidOperationException("Static preparation changed triangle count: "+renderer.name);
                        for(int index=0;index<ia.Length;index++)if(Vector3.Distance(matrices[i].MultiplyPoint3x4(a[ia[index]]),matrix.MultiplyPoint3x4(b[ib[index]]))>.001f)throw new InvalidOperationException("Static preparation changed world geometry: "+renderer.name);
                    }
                    if(renderer.isPartOfStaticBatch)staticBatchRenderers++;afterMeshes.Add(candidates[i].sharedMesh);
                }
            }
            renderMeshesBefore=beforeMeshes.Count;renderMeshesAfter=afterMeshes.Count;
            if(staticBatchRenderers==0||renderMeshesAfter>=renderMeshesBefore)throw new InvalidOperationException("Static mesh buffer preparation did not reduce mesh assets");
            Debug.Log($"LVIV_PREPARED_STATIC_BUFFERS renderers={staticBatchRenderers} meshes_before={renderMeshesBefore} meshes_after={renderMeshesAfter}");
        }
        static int[] ReadPreparedIndices(Mesh mesh,int submesh)
        {
            using(var data=MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                var source=data[0];var sub=source.GetSubMesh(submesh);var result=new int[sub.indexCount];
                if(source.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16){var indices=source.GetIndexData<ushort>();for(int i=0;i<result.Length;i++)result[i]=indices[sub.indexStart+i]+sub.baseVertex;}
                else{var indices=source.GetIndexData<int>();for(int i=0;i<result.Length;i++)result[i]=indices[sub.indexStart+i]+sub.baseVertex;}
                return result;
            }
        }
        static void ConfigureMeshReadability(List<Transform> chunks)
        {
            var cpu=new HashSet<Mesh>();var rendered=new HashSet<Mesh>();
            foreach(var chunk in chunks)
            {
                foreach(var collider in chunk.GetComponentsInChildren<MeshCollider>(true))if(collider.sharedMesh)cpu.Add(collider.sharedMesh);
                foreach(var filter in chunk.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh)
                {
                    if(filter.GetComponentInParent<TMPro.TMP_Text>())cpu.Add(filter.sharedMesh);
                    else rendered.Add(filter.sharedMesh);
                }
                foreach(var text in chunk.GetComponentsInChildren<TMPro.TMP_Text>(true))if(text.mesh)cpu.Add(text.mesh);
            }
            nonReadableRenderMeshes=cpuRetainedMeshes=0;
            foreach(var mesh in visited.OfType<Mesh>())
            {
                if(cpu.Contains(mesh)||!rendered.Contains(mesh)){cpuRetainedMeshes++;continue;}
                // This changes only generated asset metadata, retaining the exact
                // vertex/index payload. It allows build-time separation into .resS
                // and drops unnecessary CPU copies in the player. Collider/query
                // and TMP meshes remain readable. Procedural inputs are untouched.
                var serialized=new SerializedObject(mesh);var flag=serialized.FindProperty("m_IsReadable");
                if(flag==null)throw new InvalidOperationException("Mesh readability metadata unavailable: "+mesh.name);
                flag.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(mesh);
                if(mesh.isReadable)throw new InvalidOperationException("Render-only mesh remained CPU-readable: "+mesh.name);
                nonReadableRenderMeshes++;
            }
            foreach(var mesh in cpu)if(!mesh.isReadable)throw new InvalidOperationException("CPU-required prepared mesh is not readable: "+mesh.name);
            Debug.Log($"LVIV_PREPARED_MESH_POLICY render_only={nonReadableRenderMeshes} cpu_retained={cpuRetainedMeshes}");
        }
        static void References(Object obj)
        {
            if(!visited.Add(obj))return;var serialized=new SerializedObject(obj);var it=serialized.GetIterator();
            while(it.Next(true))if(it.propertyType==SerializedPropertyType.ObjectReference)
            {
                var reference=it.objectReferenceValue;if(!reference||EditorUtility.IsPersistent(reference))continue;
                if(reference is Mesh original)
                {
                    var replacement=PreparedMeshDeduplication.Resolve(original);
                    if(replacement!=original){it.objectReferenceValue=replacement;serialized.ApplyModifiedPropertiesWithoutUndo();reference=replacement;}
                    if(EditorUtility.IsPersistent(reference))continue;
                }
                if(reference is GameObject go){if(go.transform!=world&&!go.transform.IsChildOf(world))throw new InvalidOperationException("External scene reference in prepared environment: "+go.name);continue;}
                if(reference is Component component){if(component.transform!=world&&!component.transform.IsChildOf(world))throw new InvalidOperationException("External component reference: "+component.name);continue;}
                if(!(reference is Mesh||reference is Material||reference is Texture2D||reference is Sprite||reference is ScriptableObject))throw new InvalidOperationException("Unsupported generated dependency "+reference.GetType()+"/"+reference.name);
                References(reference);reference.hideFlags=HideFlags.None;
                string type=reference.GetType().Name;dependencyTypes.TryGetValue(type,out int existing);dependencyTypes[type]=existing+1;
                if(reference is Mesh mesh){meshCount++;meshVertices+=mesh.vertexCount;for(int i=0;i<mesh.subMeshCount;i++)meshIndices+=(long)mesh.GetIndexCount(i);meshBytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);}
                if(reference is Texture2D texture){textureCount++;texturePixels+=(long)texture.width*texture.height;}
                AssetDatabase.AddObjectToAsset(reference,reference is Mesh?meshPool:pool);assets++;
            }
        }
        public static string InputHash()
        {
            string navigation=NavigationPreparation.InputHash();using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(navigation+";collisionPrebake:"+PlayerSettings.bakeCollisionMeshes+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/EnvironmentPreparation.cs")+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/EnvironmentChunkPreparation.cs")+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/PreparedMeshDeduplication.cs")+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/PreparedBundlePreparation.cs")+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/PreparedMeshPackaging.cs")+"\n"+File.ReadAllText("Assets/_LvivMysteries/Editor/RynokLightingBake090.cs")))).Replace("-","").ToLowerInvariant();
        }
        public static void Validate()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(Folder+"/OldTown.asset");
            if(!catalog||!catalog.Valid||catalog.sourceHash!=InputHash())throw new BuildFailedException("Prepared OldTown missing/stale; run EnvironmentPreparation.Run");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(DiagnosticFolder+"/OldTownWorld.prefab");var data=prefab?prefab.GetComponent<PreparedEnvironment>():null;
            if(!data||data.sourceHash!=catalog.sourceHash||!data.overview||!data.overview.IsPrepared||data.chunks?.Length!=catalog.chunks||data.chunks.Any(c=>!c)||data.behaviours?.Length!=data.behaviourEnabled?.Length||data.behaviours.Any(b=>!b))throw new BuildFailedException("Prepared OldTown prefab references missing/stale");
            if(!data.visibility||!data.visibility.Valid||data.visibility.sourceHash!=catalog.sourceHash)throw new BuildFailedException("Prepared visibility missing/stale");
            for(int i=0;i<catalog.chunkResources.Length;i++)
            {
                var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_LvivMysteries/Resources/"+catalog.chunkResources[i]+".prefab");var chunk=root?root.GetComponent<PreparedEnvironmentChunk>():null;
                if(!chunk||root.activeSelf||chunk.sourceHash!=catalog.sourceHash||chunk.ordinal!=i||chunk.behaviours==null||chunk.behaviourEnabled==null||chunk.behaviours.Length!=chunk.behaviourEnabled.Length||chunk.behaviours.Any(b=>!b))throw new BuildFailedException("Prepared runtime chunk missing/stale "+i);
                if(chunk.visibility&&(!chunk.visibility.Valid||chunk.visibility.sourceHash!=catalog.sourceHash))throw new BuildFailedException("Prepared chunk visibility missing/stale "+i);
                foreach(var target in root.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(target.gameObject)>0)throw new BuildFailedException("Missing script in runtime chunk "+i);
            }
            foreach(var t in prefab.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new BuildFailedException("Prepared OldTown missing script: "+t.name);
            var cpu=new HashSet<Mesh>();var rendered=new HashSet<Mesh>();
            foreach(var collider in prefab.GetComponentsInChildren<MeshCollider>(true))if(collider.sharedMesh)cpu.Add(collider.sharedMesh);
            foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh)
            {
                if(filter.GetComponentInParent<TMPro.TMP_Text>())cpu.Add(filter.sharedMesh);else rendered.Add(filter.sharedMesh);
            }
            foreach(var text in prefab.GetComponentsInChildren<TMPro.TMP_Text>(true))if(text.mesh)cpu.Add(text.mesh);
            foreach(var mesh in cpu)if(!mesh.isReadable)throw new BuildFailedException("CPU-required prepared mesh is not readable: "+mesh.name);
            int gpuOnly=0;foreach(var mesh in rendered)if(!cpu.Contains(mesh)&&AssetDatabase.GetAssetPath(mesh).StartsWith(Folder+"/MeshPools/",StringComparison.Ordinal))
            {
                if(mesh.isReadable)throw new BuildFailedException("Render-only prepared mesh still CPU-readable: "+mesh.name);gpuOnly++;
            }
            if(gpuOnly==0)throw new BuildFailedException("Prepared render-only mesh upload policy missing");
            Debug.Log($"LVIV_PREPARED_MESH_VALIDATED render_only={gpuOnly} cpu_required={cpu.Count}");
        }
    }
    public sealed class EnvironmentBuildValidation:IPreprocessBuildWithReport
    {
        public int callbackOrder=>1;
        public void OnPreprocessBuild(BuildReport report){if(ExplorationConfiguration.Load().preparedOldTownEnabled)EnvironmentPreparation.Validate();}
    }
}
