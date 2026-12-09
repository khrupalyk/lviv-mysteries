using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    public static class WorldOptimization
    {
        // Keep cutaway sections independently fadeable while batching their stone/window detail.
        public static void Combine(Transform world)
        {
            var groups=new Dictionary<Transform,Dictionary<Material,List<MeshFilter>>>();
            foreach(var f in world.GetComponentsInChildren<MeshFilter>())
            {
                var renderer=f.GetComponent<MeshRenderer>();if(f.GetComponent<TMPro.TMP_Text>()!=null||f.name=="brass hatch"||renderer==null||!renderer.enabled||f.GetComponentInParent<WaterMotion>()||f.GetComponentInParent<SteamMotion>()||f.GetComponentInParent<ChapterVisual>()||f.GetComponentInParent<ChocolateVisual>()||f.GetComponentInParent<ChapterTwoRewardVisual>()||f.GetComponentInParent<BambetliBenchVisual>()||f.GetComponentInParent<ArsenalBoardVisual>()||f.GetComponentInParent<CityGimmickVisual>())continue;
                if(OcclusionOwnership.Protected(f.transform))continue;
                var part=OcclusionOwnership.Owner(f.GetComponentInParent<OcclusionPart>());var owner=part?part.transform:f.transform.parent;
                if(owner==null)continue;if(!groups.ContainsKey(owner))groups[owner]=new();var group=groups[owner];var mat=renderer.sharedMaterial;
                if(!group.ContainsKey(mat))group[mat]=new();group[mat].Add(f);
            }
            var redundant=new List<MeshFilter>();
            foreach(var owner in groups)foreach(var batch in owner.Value)
            {
                if(batch.Value.Count<2)continue;var list=new List<CombineInstance>();
                foreach(var f in batch.Value){list.Add(new CombineInstance{mesh=f.sharedMesh,transform=owner.Key.worldToLocalMatrix*f.transform.localToWorldMatrix});f.GetComponent<MeshRenderer>().enabled=false;redundant.Add(f);}
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(list.ToArray(),true,true);
                var g=new GameObject("Batched "+batch.Key.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(owner.Key,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=batch.Key;
            }
            int removed=0,objects=0;
            foreach(var f in redundant)
            {
                // Named diagnostic geometry and semantic/collision components retain their objects.
                if(f.name=="Opera triangular pediment")continue;
                var go=f.gameObject;bool leaf=f.transform.childCount==0,safe=leaf;
                foreach(var component in go.GetComponents<Component>())
                    if(!(component is Transform||component is MeshFilter||component is MeshRenderer||component is Collider collider&&!collider.enabled)){safe=false;break;}
                if(safe){UnityEngine.Object.Destroy(go);objects++;}
                else{UnityEngine.Object.Destroy(go.GetComponent<MeshRenderer>());UnityEngine.Object.Destroy(f);}
                removed++;
            }
            Debug.Log($"LVIV_STATIC_COMPACTION sources={removed} leaf_objects={objects}");
        }
    }
    public class FrameReview:MonoBehaviour
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        readonly List<float> samples=new();float elapsed,warmup=5;GameRoot root;string mode;readonly FrameTiming[] timings=new FrameTiming[1];double cpu,main,render,gpu;int timingCount,gpuCount;ulong lastTiming;
        void ResetTiming(){cpu=main=render=gpu=0;timingCount=gpuCount=0;}
        void Start(){root=GetComponent<GameRoot>();}
        void Update()
        {
            if(!root||!root.WorldReady){warmup=5;return;}
            if(warmup>0){warmup-=Time.unscaledDeltaTime;return;}
            if(Time.unscaledDeltaTime>.12f&&root.player!=null)Debug.Log($"LVIV_FRAME_SPIKE {root.sceneKind} ms={Time.unscaledDeltaTime*1000:F1} x={root.player.transform.position.x:F1} z={root.player.transform.position.z:F1} modal={root.ui.ModalOpen} overview={root.overview}");
            string current=root.sceneKind+(root.overview?".overview":".walk");if(mode!=current){samples.Clear();elapsed=0;mode=current;ResetTiming();}
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0&&timings[0].frameStartTimestamp!=lastTiming){var t=timings[0];lastTiming=t.frameStartTimestamp;timingCount++;cpu+=t.cpuFrameTime;main+=t.cpuMainThreadFrameTime;render+=t.cpuRenderThreadFrameTime;if(t.gpuFrameTime>0){gpu+=t.gpuFrameTime;gpuCount++;}}
            samples.Add(Time.unscaledDeltaTime*1000);elapsed+=Time.unscaledDeltaTime;
            if(elapsed<10)return;samples.Sort();float sum=0;foreach(float n in samples)sum+=n;
            Debug.Log($"LVIV_FRAME_REVIEW {mode} frames={samples.Count} mean_ms={sum/samples.Count:F1} p95_ms={samples[(int)(samples.Count*.95f)]:F1} max_ms={samples[^1]:F1}");Debug.Log($"LVIV_FRAME_COST {mode} timings={timingCount} gpu_valid={gpuCount} cpu_ms={(timingCount>0?cpu/timingCount:0):F2} main_ms={(timingCount>0?main/timingCount:0):F2} render_ms={(timingCount>0?render/timingCount:0):F2} gpu_ms={(gpuCount>0?gpu/gpuCount:0):F2}");samples.Clear();elapsed=0;ResetTiming();
        }
#endif
    }
}
