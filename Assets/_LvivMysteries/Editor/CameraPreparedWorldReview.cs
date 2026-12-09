using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string PreparedFolder="Builds/QA/camera-upgrade-v070/cam07a";
        static string preparedCollision,preparedActions,preparedFlags;static int preparedGroups,preparedFacadeCount,preparedLockedFrames;static float preparedDeadline;
        static int preparedPreviousUploadSlice,preparedPreviousUploadBuffer;
        [Serializable] sealed class PreparedResult{public string status,sourceHash;public int assertions,lockedFrames,actions,occlusionGroups,facades,chunks;public bool geometryMatchesProcedural,questStatePreserved,pixel8Accessed;}
        [Serializable] sealed class StaticBufferExpectation{public string sourceHash;public int staticBatchRenderers;}
        public static void RunPreparedLoader(){SessionState.SetBool(Key+"Prepared",true);Run();}
        public static void RunPreparedTiming(){SessionState.SetBool(Key+"PreparedTiming",true);RunPreparedLoader();}
        static void ConfigurePreparedReview()
        {
            if(!SessionState.GetBool(Key+"Prepared",false))return;
            preparedPreviousUploadSlice=QualitySettings.asyncUploadTimeSlice;preparedPreviousUploadBuffer=QualitySettings.asyncUploadBufferSize;
            var configuration=ExplorationConfiguration.Load();configuration.preparedOldTownEnabled=true;configuration.completeInteriorSurfaces=true;configuration.navigationEnabled=true;
            Directory.CreateDirectory(PreparedFolder);preparedLockedFrames=0;preparedFlags=PreparedQuestSignature();preparedDeadline=Time.realtimeSinceStartup+180;
            if(SessionState.GetBool(Key+"PreparedTiming",false))return;
            EditorApplication.update-=ObservePreparedLoad;EditorApplication.update+=ObservePreparedLoad;
        }
        static string PreparedQuestSignature()=>string.Join("|",GameState.Current.chapterFlags.OrderBy(x=>x))+";"+JsonUtility.ToJson(GameState.Current.chapterTwo)+";"+string.Join("|",GameState.Current.chocolateFlags.OrderBy(x=>x));
        static void ObservePreparedLoad()
        {
            if(!SessionState.GetBool(Key+"Prepared",false)){EditorApplication.update-=ObservePreparedLoad;return;}
            try
            {
                if(!Root||Root.TitleOnly)return;if(Root.WorldReady){if(preparedLockedFrames>0)EditorApplication.update-=ObservePreparedLoad;return;}
                if(Time.realtimeSinceStartup>preparedDeadline)throw new Exception("Prepared OldTown loading timeout");
                Assert(!Root.ExplorationInputAllowed&&!Root.player.enabled,"Loading blocks motor and exploration input");Assert(Root.ui.ModalOpen&&Root.worldCamera.cullingMask==0,"Native loading UI hides unfinished world");
                var state=JsonUtility.ToJson(GameState.Current);Root.SavePosition();Root.StartOverview();Root.StartChocolateView("facade");Root.Travel("CoffeeCafe","cafe.entry");
                Assert(state==JsonUtility.ToJson(GameState.Current)&&!Root.overview,"Loading blocks position saves, views and travel");preparedLockedFrames++;
            }
            catch(Exception error){Fail(error.ToString());}
        }
        static string CollisionSignature()
        {
            string V(Vector3 value)=>value.x.ToString("F3",CultureInfo.InvariantCulture)+","+value.y.ToString("F3",CultureInfo.InvariantCulture)+","+value.z.ToString("F3",CultureInfo.InvariantCulture);
            var rows=new List<string>();foreach(var collider in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if(!collider.enabled||collider.isTrigger||collider is CharacterController||collider.gameObject.layer==CameraOcclusionManager.QueryLayer)continue;
                var row=collider.GetType().Name+"|"+collider.name+"|"+V(collider.bounds.center)+"|"+V(collider.bounds.size);
                if(collider is MeshCollider mesh)row+="|"+mesh.sharedMesh.vertexCount+"|"+mesh.sharedMesh.GetIndexCount(0);
                rows.Add(row);
            }
            rows.Sort(StringComparer.Ordinal);return string.Join("\n",rows);
        }
        static string ActionSignature()=>string.Join("\n",Object.FindObjectsByType<WorldAction>(FindObjectsSortMode.None).OrderBy(a=>a.stableId).Select(a=>a.stableId+"|"+a.kind+"|"+a.destinationScene+"|"+a.destinationSpawn+"|"+a.transform.position.ToString("F3")+"|"+a.range));
        static void PreparedShot(string name)
        {
            var rt=Root.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=previous;File.WriteAllBytes(PreparedFolder+"/"+name+"-world.png",texture.EncodeToPNG());Object.Destroy(texture);ScreenCapture.CaptureScreenshot(PreparedFolder+"/"+name+"-ui.png");
        }
        static void BuildPreparedSteps()
        {
            if(SessionState.GetBool(Key+"PreparedTiming",false))
            {
                steps=new();Add(()=>{PreparedEnvironmentOptions.ForceProcedural=true;Load(SceneKind.OldTown);},3);
                Add(()=>{PreparedEnvironmentOptions.ForceProcedural=false;Load(SceneKind.OldTown);},.1f);
                Add(()=>{File.WriteAllText(PreparedFolder+"/editor-stage-smoke.txt","Completed capture-free Editor loading stages. Read LVIV_LOADING_STAGE/SCENE_READY in the matching log; this is not same-APK Android acceptance.\n");SessionState.SetBool(Key+"PreparedTiming",false);SessionState.SetBool(Key+"Prepared",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});return;
            }
            steps=new();Add(Clear);Add(Baseline);
            Add(PreparedVisibilityChecks);
            Add(()=>
            {
                var prepared=Object.FindAnyObjectByType<PreparedEnvironment>();Assert(prepared&&prepared.overview.IsPrepared,"Prepared world and cached overview loaded");
                var expected=JsonUtility.FromJson<StaticBufferExpectation>(File.ReadAllText(PreparedFolder+"/preparation-result.json"));
                Assert(expected.sourceHash==prepared.sourceHash&&expected.staticBatchRenderers>0&&prepared.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.isPartOfStaticBatch)==expected.staticBatchRenderers,"Every prepared static renderer range survives prefab instantiation");
                Assert(preparedLockedFrames>0,"Readiness locks observed in real asynchronous loading");Assert(Root.Navigation&&Root.Navigation.Ready,"Prepared navigation bound before play");Assert(Root.OcclusionManager&&Root.OcclusionManager.GroupCount>0,"Visibility initialized before play");Assert(Root.StreetAssistance,"Street assistance bound after world");
                var bound=(WorldAction[])typeof(GameRoot).GetField("actions",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(Root);
                Assert(bound.Length==prepared.sourceActions&&bound.All(a=>a),"All prepared actions bound to live interaction routing");
                foreach(var actor in bound.Where(a=>a.kind==ActionKind.Levko||a.kind==ActionKind.Taras||a.kind==ActionKind.Orysia))Assert(actor.GetComponent<SpriteRenderer>()&&actor.GetComponent<SpriteRenderer>().sprite,"Prepared actor sprite initialized: "+actor.stableId);
                Assert(QualitySettings.asyncUploadTimeSlice==preparedPreviousUploadSlice,"Loading restores previous upload time slice");Assert(QualitySettings.asyncUploadBufferSize==preparedPreviousUploadBuffer,"Loading restores previous upload buffer size");
                foreach(var t in prepared.GetComponentsInChildren<Transform>(true))Assert(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,"No missing prefab scripts: "+t.name);
                foreach(var f in prepared.GetComponentsInChildren<MeshFilter>(true))Assert(f.sharedMesh,"Persistent mesh reference: "+f.name);
                Assert(prepared.chunks.All(c=>c.gameObject.activeSelf),"All prepared chunks active before play");Assert(PreparedQuestSignature()==preparedFlags,"Prepared load preserves quest rewards");
                preparedCollision=CollisionSignature();preparedActions=ActionSignature();preparedGroups=Root.OcclusionManager.GroupCount;preparedFacadeCount=Root.Facades.Targets.Count;
                File.WriteAllText(PreparedFolder+"/prepared-collision.txt",preparedCollision);File.WriteAllText(PreparedFolder+"/prepared-actions.txt",preparedActions);PreparedShot("prepared-walking");
            });
            Add(()=>Root.StartOverview(),1);Add(()=>{Assert(Root.overview,"Prepared overview enters");PreparedShot("prepared-overview");Root.EndOverview();});
            foreach(var id in new[]{"chocolate.venue","coffee.venue","pharmacy.venue","LV_VIRMENKA","LV_DZYGA"}){var target=id;Add(()=>EnterRestore(()=>Root.StartFacadeView(Root.Facades.Find(target)),"Prepared façade "+target));}
            Add(()=>{PreparedEnvironmentOptions.ForceProcedural=true;Load(SceneKind.OldTown);},6);Add(Clear);Add(Baseline);
            Add(()=>
            {
                Assert(!Object.FindAnyObjectByType<PreparedEnvironment>(),"Procedural reference path remains available in same build");var collision=CollisionSignature();File.WriteAllText(PreparedFolder+"/procedural-collision.txt",collision);var actions=ActionSignature();File.WriteAllText(PreparedFolder+"/procedural-actions.txt",actions);
                Assert(collision==preparedCollision,"Prepared/procedural physical collision matches");Assert(actions==preparedActions,"Prepared/procedural IDs, ranges, locations and portals match");Assert(Root.OcclusionManager.GroupCount==preparedGroups,"Prepared/procedural occlusion group count matches");Assert(Root.Facades.Targets.Count==preparedFacadeCount,"Prepared/procedural façade count matches");Assert(PreparedQuestSignature()==preparedFlags,"Both paths preserve earned quest state");PreparedShot("procedural-walking");
            });Add(()=>Root.StartOverview(),1);Add(()=>{PreparedShot("procedural-overview");Root.EndOverview();});
            Add(()=>{var catalog=Resources.Load<PreparedEnvironmentCatalog>("Exploration/Prepared/OldTown");File.WriteAllText(PreparedFolder+"/editor-result.json",JsonUtility.ToJson(new PreparedResult{status="PASS",sourceHash=catalog.sourceHash,assertions=assertions,lockedFrames=preparedLockedFrames,actions=Object.FindObjectsByType<WorldAction>().Length,occlusionGroups=preparedGroups,facades=preparedFacadeCount,chunks=catalog.chunks,geometryMatchesProcedural=true,questStatePreserved=true,pixel8Accessed=false},true));SessionState.SetBool(Key+"Prepared",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void PreparedVisibilityChecks()
        {
            var prepared=Object.FindAnyObjectByType<PreparedEnvironment>();var manager=Root.OcclusionManager;var camera=Root.worldCamera;var motor=Root.player;
            int staticBefore=prepared.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.isPartOfStaticBatch);
            Assert(prepared.visibilityChunks.Length>0,"Chunk visibility records present");int variants=manager.MaterialVariantCount;
            foreach(var data in prepared.visibilityChunks)Assert(data.Valid&&data.library,"Shared prepared material library bound");
            for(int i=0;i<manager.GroupCount;i++)manager.Request(i);manager.Tick(1);
            foreach(var data in prepared.visibilityChunks)foreach(var group in data.groups)
            {
                for(int r=0;r<group.renderers.Length;r++)Assert(group.renderers[r].sharedMaterials.SequenceEqual(data.library.materialSets[group.materialSets[r]].levels[8].materials),"Prepared coverage material row");
                for(int c=0;c<group.canopies.Length;c++)Near(group.canopies[c].color.a,group.canopyColors[c].a*.25f,"Prepared canopy quarter coverage");
            }
            manager.RestoreAll();
            Assert(prepared.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.isPartOfStaticBatch)==staticBefore,"Fade/restore preserves static mesh subranges");
            foreach(var data in prepared.visibilityChunks)foreach(var group in data.groups)
            {
                for(int r=0;r<group.renderers.Length;r++)Assert(group.renderers[r].sharedMaterials.SequenceEqual(data.library.materialSets[group.materialSets[r]].levels[0].materials),"Prepared original material restoration");
                for(int c=0;c<group.canopies.Length;c++)Near(group.canopies[c].color.a,group.canopyColors[c].a,"Prepared canopy tint restoration");
            }
            Physics.SyncTransforms();manager.Explore(camera,motor,1/30f);
            long allocated=MeasuredAllocations.RequireZero(()=>manager.Explore(camera,motor,1/30f),300,"Prepared visibility");
            Assert(allocated==0,"Prepared visibility has zero steady managed allocations");Assert(manager.MaterialVariantCount==variants,"Prepared updates create no material variants");manager.RestoreAll();
            foreach(var chunk in prepared.GetComponentsInChildren<PreparedEnvironmentChunk>(true))foreach(var link in chunk.inspectionLinks)Assert(link.source&&link.source.viewTarget,"Cross-chunk inspection target rebound");
        }
    }
}
