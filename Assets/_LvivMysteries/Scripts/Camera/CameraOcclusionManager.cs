using System;
using System.Collections.Generic;
using System.Collections;
#if UNITY_EDITOR
using System.Linq;
#endif
using UnityEngine;

namespace LvivMysteries
{
    // Scene-owned registry. All renderer/material discovery and proxy construction is
    // performed before gameplay. Tick performs no allocating queries/material reads.
    public sealed partial class CameraOcclusionManager:MonoBehaviour
    {
        public const int QueryLayer=9,QueryMask=1<<QueryLayer;
        public int GroupCount=>groups.Length;
        public int OverflowCount{get;private set;}
        public int MaterialVariantCount=>preparedLibrary?preparedLibrary.variantCount:(variants.Count+localizedVariants.Count)*8;
        bool roofOnly;
        public bool RoofOnlyFallback{get=>roofOnly;set{if(value==roofOnly)return;RestoreAll();roofOnly=value;}}
        public float MinimumCoverage=.25f;
        public int LastRequestedGroups{get;private set;}
        #if UNITY_EDITOR
        public string ReviewRequestedNames()=>string.Join(" | ",Array.FindAll(groups,g=>g.fade>.1f||g.requestedFrame>=Time.frameCount-1).Select(g=>g.owner?g.owner.name:"destroyed"));
#endif
        public bool Faded(int index)=>index>=0&&index<groups.Length&&!groups[index].protectedView&&(groups[index].fade>.1f||groups[index].hidden);
        sealed class Group
        {
            public OcclusionPart owner;public Renderer[] renderers;public Material[][] originals;public Material[][][] levels;
            public Bounds bounds;public bool roof,protectedView,localized;public int requestedFrame=-10,level;public float until,fade;
            public Bounds room;public bool roomCeiling,hideByRoom,hidden;public float roomUntil;public Vector3 foregroundNormal;
            public SpriteRenderer[] canopies;public Color[] canopyColors;
            public Transform proxies;public bool dead,scheduled;
            public PreparedOcclusionGroup prepared;
        }
        Group[] groups=Array.Empty<Group>();
        readonly Dictionary<Material,Material[]> variants=new();
        readonly Dictionary<EntityId,int> queryGroups=new();
        readonly List<int> roomGroups=new();
        readonly List<int> activeGroups=new();bool shuttingDown;
        public int QueryBindingCount=>queryGroups.Count;
        readonly RaycastHit[] small=new RaycastHit[64],medium=new RaycastHit[256],large=new RaycastHit[1024];
        static int layerUsers;static readonly bool[] previousCollisionRules=new bool[32];bool layerAcquired;
        Transform proxyRoot,protectedTarget;Shader dither;bool available;float nextInspection;
        PreparedOcclusionLibrary preparedLibrary;bool exportedMaterials;
        void RegisterQuery(CameraOcclusionProxy proxy,int group)
        {
            var collider=proxy.GetComponent<Collider>();if(!collider)throw new InvalidOperationException("Visibility proxy has no collider");
            queryGroups.Add(collider.GetEntityId(),group);
        }
        void AcquireLayer()
        {
            if(layerAcquired)return;
            if(layerUsers++==0)for(int layer=0;layer<32;layer++){previousCollisionRules[layer]=Physics.GetIgnoreLayerCollision(QueryLayer,layer);Physics.IgnoreLayerCollision(QueryLayer,layer,true);}layerAcquired=true;
        }
        public IEnumerator BindPrepared(PreparedOcclusionData data,float budgetMilliseconds=12)
        {return BindPrepared(new[]{data},budgetMilliseconds);}
        public IEnumerator BindPrepared(IReadOnlyList<PreparedOcclusionData> chunks,float budgetMilliseconds=12)
        {
            if(chunks==null||chunks.Count==0)throw new InvalidOperationException("Prepared visibility chunks missing");int total=0;
            foreach(var data in chunks){if(!data||!data.Valid||Mathf.Abs(data.minimumCoverage-MinimumCoverage)>.0001f)throw new InvalidOperationException("Prepared visibility data missing or incompatible");if(preparedLibrary&&preparedLibrary!=data.library)throw new InvalidOperationException("Prepared visibility library mismatch");preparedLibrary=data.library;total+=data.groups.Length;}
            dither=Resources.Load<Shader>("Exploration/WorldDither");available=dither&&dither.isSupported;RoofOnlyFallback=!available;AcquireLayer();
            groups=new Group[total];queryGroups.Clear();roomGroups.Clear();activeGroups.Clear();activeGroups.Capacity=Mathf.Max(activeGroups.Capacity,total);double start=Time.realtimeSinceStartupAsDouble;int i=0;
            foreach(var data in chunks)foreach(var source in data.groups)
            {
                if(source==null||!source.owner||source.renderers==null||source.materialSets==null||source.renderers.Length!=source.materialSets.Length||!source.queryRoot||source.queries==null)throw new InvalidOperationException("Invalid prepared visibility group "+i);
                var g=new Group{owner=source.owner,renderers=source.renderers,prepared=source,bounds=source.bounds,room=source.room,foregroundNormal=source.foregroundNormal,roof=source.roof,roomCeiling=source.roomCeiling,canopies=source.canopies,canopyColors=source.canopyColors,proxies=source.queryRoot,localized=source.localizedCutaway};groups[i]=g;
                foreach(int set in source.materialSets)if(set<0||set>=preparedLibrary.materialSets.Length)throw new InvalidOperationException("Prepared visibility material index out of range");
                foreach(var query in source.queries){if(!query)throw new InvalidOperationException("Missing prepared visibility proxy");query.manager=this;query.group=i;RegisterQuery(query,i);}
                if(g.roomCeiling)roomGroups.Add(i);
                source.owner.AttachManager(this,i);
                i++;
                if((Time.realtimeSinceStartupAsDouble-start)*1000>=budgetMilliseconds){yield return null;start=Time.realtimeSinceStartupAsDouble;}
            }
        }
        public void Initialize(Transform world)
        {
            var steps=InitializeSteps(world,float.MaxValue);while(steps.MoveNext()){}
        }
        public IEnumerator InitializeSteps(Transform world,float budgetMilliseconds=6)
        {
            queryGroups.Clear();roomGroups.Clear();
            double batchStart=Time.realtimeSinceStartupAsDouble;
            dither=Resources.Load<Shader>("Exploration/WorldDither");available=dither&&dither.isSupported;RoofOnlyFallback=!available;
            var owners=new Dictionary<OcclusionPart,List<Renderer>>();
            var crowns=new Dictionary<OcclusionPart,List<SpriteRenderer>>();
            foreach(var part in world.GetComponentsInChildren<OcclusionPart>())
            {var owner=OcclusionOwnership.Owner(part);if(!owners.ContainsKey(owner)){owners.Add(owner,new List<Renderer>());crowns.Add(owner,new List<SpriteRenderer>());}if((Time.realtimeSinceStartupAsDouble-batchStart)*1000>=budgetMilliseconds){yield return null;batchStart=Time.realtimeSinceStartupAsDouble;}}
            foreach(var r in world.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled||!(r is MeshRenderer)||OcclusionOwnership.Protected(r.transform))continue;
                var part=r.GetComponentInParent<OcclusionPart>();if(!part)continue;
                owners[OcclusionOwnership.Owner(part)].Add(r);
                if((Time.realtimeSinceStartupAsDouble-batchStart)*1000>=budgetMilliseconds){yield return null;batchStart=Time.realtimeSinceStartupAsDouble;}
            }
            foreach(var r in world.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!r.enabled||r.name!="Painted linden canopy"||OcclusionOwnership.Protected(r.transform))continue;
                var part=r.GetComponentInParent<OcclusionPart>();if(part)crowns[OcclusionOwnership.Owner(part)].Add(r);
            }
            var empty=new List<OcclusionPart>();foreach(var pair in owners)if(pair.Value.Count==0&&crowns[pair.Key].Count==0)empty.Add(pair.Key);
            foreach(var owner in empty){owners.Remove(owner);crowns.Remove(owner);}
            proxyRoot=new GameObject("Camera query proxies · non-physical layer9").transform;proxyRoot.SetParent(world,false);
            // Queries explicitly include layer9; physical bodies never collide with it.
            AcquireLayer();
            groups=new Group[owners.Count];activeGroups.Clear();activeGroups.Capacity=Mathf.Max(activeGroups.Capacity,groups.Length);int index=0;
            foreach(var pair in owners)
            {
                var g=new Group{owner=pair.Key,renderers=pair.Value.ToArray(),canopies=crowns[pair.Key].ToArray()};groups[index]=g;
                g.proxies=new GameObject("Query group "+index).transform;g.proxies.SetParent(proxyRoot,false);
                g.canopyColors=new Color[g.canopies.Length];
                string name=pair.Key.name.ToLowerInvariant();var role=pair.Key.GetComponent<OcclusionSemantic>();
                g.localized=role&&role.localizedCutaway;
                g.roof=role?role.surface==OcclusionSurface.Roof:name.Contains("roof")||name.Contains("ceiling")||name.Contains("vault underside");
                if(pair.Key.TryGetComponent<RoomCeilingVisibility>(out var room)){g.roomCeiling=true;g.room=room.worldRoom;g.foregroundNormal=room.foregroundNormal;roomGroups.Add(index);}
                g.originals=new Material[g.renderers.Length][];g.levels=new Material[g.renderers.Length][][];
                for(int r=0;r<g.renderers.Length;r++)
                {
                    var renderer=g.renderers[r];if(r==0)g.bounds=renderer.bounds;else g.bounds.Encapsulate(renderer.bounds);
                    g.originals[r]=renderer.sharedMaterials;g.levels[r]=new Material[9][];g.levels[r][0]=g.originals[r];
                    for(int level=1;level<=8;level++)
                    {
                        var row=new Material[g.originals[r].Length];g.levels[r][level]=row;
                        for(int slot=0;slot<row.Length;slot++)row[slot]=g.localized?LocalizedVariant(g.originals[r][slot],level):Variant(g.originals[r][slot],level);
                    }
                    var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    // Mesh proxies preserve holes/openings; no enclosing AABB collider.
                    var proxy=new GameObject("View query "+index);proxy.layer=QueryLayer;proxy.transform.SetParent(g.proxies,false);
                    proxy.transform.SetPositionAndRotation(renderer.transform.position,renderer.transform.rotation);proxy.transform.localScale=renderer.transform.lossyScale;
                    var shape=proxy.AddComponent<MeshCollider>();shape.sharedMesh=filter.sharedMesh;shape.convex=false;
                    var binding=proxy.AddComponent<CameraOcclusionProxy>();binding.group=index;binding.manager=this;RegisterQuery(binding,index);
                }
                for(int c=0;c<g.canopies.Length;c++)
                {
                    var crown=g.canopies[c];g.canopyColors[c]=crown.color;
                    // A conservative sphere remains valid while ChapterBillboard rotates
                    // the original foliage sprite. It cannot block physical movement.
                    float radius=crown.bounds.extents.magnitude;var bounds=new Bounds(crown.bounds.center,Vector3.one*radius*2);
                    if(g.renderers.Length==0&&c==0)g.bounds=bounds;else g.bounds.Encapsulate(bounds);
                    var proxy=new GameObject("Canopy view query "+index);proxy.layer=QueryLayer;proxy.transform.SetParent(g.proxies,false);proxy.transform.position=bounds.center;
                    var sphere=proxy.AddComponent<SphereCollider>();sphere.radius=radius;sphere.isTrigger=true;
                    var binding=proxy.AddComponent<CameraOcclusionProxy>();binding.group=index;binding.manager=this;RegisterQuery(binding,index);
                }
                pair.Key.AttachManager(this,index);index++;
                if((Time.realtimeSinceStartupAsDouble-batchStart)*1000>=budgetMilliseconds){yield return null;batchStart=Time.realtimeSinceStartupAsDouble;}
            }
        }
        Material Variant(Material source,int level)
        {
            if(!source||!available)return source;
            if(!variants.TryGetValue(source,out var set))
            {
                set=new Material[8];variants.Add(source,set);
                for(int i=0;i<8;i++)
                {
                    var m=new Material(dither){name=source.name+" · dither "+(i+1),hideFlags=HideFlags.DontSave};
                    m.CopyPropertiesFromMaterial(source);m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.SetColor("_BaseColor",source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);
                    m.SetTexture("_BaseMap",source.mainTexture);m.SetTextureScale("_BaseMap",source.mainTextureScale);m.SetTextureOffset("_BaseMap",source.mainTextureOffset);
                    m.SetFloat("_Cutoff",1-(i+1)/8f*(1-MinimumCoverage));set[i]=m;
                }
            }
            return set[level-1];
        }
        public void Protect(Transform target)
        {
            if(ReferenceEquals(protectedTarget,target))return;protectedTarget=target;nextInspection=0;
            foreach(var g in groups)
            {
                g.protectedView=false;if(!target)continue;
                if(!g.owner)continue;
                if(g.owner.transform==target||g.owner.transform.IsChildOf(target))g.protectedView=true;
                else foreach(var r in g.renderers)if(r&&(r.transform==target||r.transform.IsChildOf(target))){g.protectedView=true;break;}
                if(!g.protectedView)foreach(var r in g.canopies)if(r&&(r.transform==target||r.transform.IsChildOf(target))){g.protectedView=true;break;}
                if(g.protectedView)Apply(g,0);
            }
        }
        public void Request(int index)
        {
            if(index<0||index>=groups.Length)return;var g=groups[index];if(g.protectedView||g.dead)return;
            if(!g.scheduled){g.scheduled=true;activeGroups.Add(index);}
            g.requestedFrame=Time.frameCount;g.until=Time.unscaledTime+.18f;
        }
        public void OwnerDestroyed(int index)
        {
            if(shuttingDown||index<0||index>=groups.Length)return;var g=groups[index];if(g.dead)return;
            g.dead=true;if(g.proxies)g.proxies.gameObject.SetActive(false);g.fade=0;Apply(g,0);
        }
        public void Explore(Camera camera,CharacterController motor,float dt)
        {
            CutawayFrame();CutawayTarget(motor.transform.position+Vector3.up*1.1f,new Vector2(2.5f,3.0f));PublishCutaway(camera);
            Protect(null);Vector3 origin=motor.transform.position;float baseY=motor.center.y-motor.height*.5f;
            foreach(int i in roomGroups)
            {
                var g=groups[i];var towardCamera=-camera.transform.forward;towardCamera.y=0;towardCamera.Normalize();
                // Direction hysteresis prevents wings flashing at diagonal boundaries.
                bool foreground=g.foregroundNormal.sqrMagnitude<.001f||Vector3.Dot(towardCamera,g.foregroundNormal)>(g.hideByRoom?.08f:.18f);
                if(foreground&&g.room.Contains(origin+motor.center))g.roomUntil=Time.unscaledTime+.18f;
                g.hideByRoom=Time.unscaledTime<g.roomUntil;if(g.hideByRoom)Request(i);
            }
            Probe(origin+Vector3.up*(baseY+.15f),camera.transform.forward);
            Probe(origin+Vector3.up*(baseY+motor.height*.50f),camera.transform.forward);
            Probe(origin+Vector3.up*(baseY+motor.height-.1f),camera.transform.forward);Tick(dt);
        }
        public void RequestMovingVisibility(Camera camera,Vector3 position)
        {
            CutawayFrame();CutawayTarget(position+Vector3.up*1.9f,new Vector2(3.8f,3.1f));
            // Same cached non-allocating ownership queries and hysteresis as the
            // player. Live tram renderers themselves never join these groups.
            Probe(position+Vector3.up*1.2f,camera.transform.forward);
            Probe(position+Vector3.up*3.3f,camera.transform.forward);
        }
        void Probe(Vector3 point,Vector3 forward)
        {
            const float reach=150;Vector3 start=point-forward*reach;
            var hits=small;int count=Physics.SphereCastNonAlloc(start,.18f,forward,hits,reach,QueryMask,QueryTriggerInteraction.Collide);
            if(count==hits.Length){hits=medium;count=Physics.SphereCastNonAlloc(start,.18f,forward,hits,reach,QueryMask,QueryTriggerInteraction.Collide);}
            if(count==hits.Length){hits=large;count=Physics.SphereCastNonAlloc(start,.18f,forward,hits,reach,QueryMask,QueryTriggerInteraction.Collide);}
            if(count==hits.Length)
            {
                OverflowCount++;var ray=new Ray(start,forward);
                // Explicit conservative overflow path, bounded by the cached group registry.
                for(int i=0;i<groups.Length;i++){var b=groups[i].bounds;b.Expand(.36f);if(b.IntersectRay(ray,out float distance)&&distance<=reach)Request(i);}
                return;
            }
            for(int i=0;i<count;i++)if(queryGroups.TryGetValue(hits[i].colliderEntityId,out int group))Request(group);
        }
        public void Inspect(Camera camera,Transform target,Bounds bounds,float dt)
        {
            CutawayFrame();CutawayTarget(bounds.center,new Vector2(Span(bounds,camera.transform.right)+.7f,Span(bounds,camera.transform.up)+.7f));PublishCutaway(camera);
            foreach(int i in roomGroups)if(groups[i].foregroundNormal.sqrMagnitude>.001f){groups[i].hideByRoom=false;groups[i].roomUntil=0;}
            Protect(target);
            // Bounded updates over cached bounds; no FindObjects/material discovery on rotation.
            if(Time.unscaledTime>=nextInspection)
            {
                nextInspection=Time.unscaledTime+.05f;var right=camera.transform.right;var up=camera.transform.up;var forward=camera.transform.forward;
                float x=Span(bounds,right),y=Span(bounds,up),depth=Vector3.Dot(bounds.center,forward);
                for(int i=0;i<groups.Length;i++)
                {
                    var g=groups[i];if(!g.owner||g.protectedView||Vector3.Dot(g.bounds.center,forward)>=depth)continue;
                    var delta=g.bounds.center-bounds.center;
                    if(Mathf.Abs(Vector3.Dot(delta,right))<x+Span(g.bounds,right)&&Mathf.Abs(Vector3.Dot(delta,up))<y+Span(g.bounds,up))Request(i);
                }
            }
            Tick(dt);
        }
        static float Span(Bounds b,Vector3 axis)=>Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.y+Mathf.Abs(axis.z)*b.extents.z;
        public void Tick(float dt)
        {
            LastRequestedGroups=0;
            for(int at=activeGroups.Count-1;at>=0;at--)
            {
                int index=activeGroups[at];var g=groups[index];
                if(!g.owner)OwnerDestroyed(index);
                if(g.dead){g.scheduled=false;activeGroups[at]=activeGroups[activeGroups.Count-1];activeGroups.RemoveAt(activeGroups.Count-1);continue;}
                bool obstructed=!g.protectedView&&(Time.unscaledTime<g.until||Time.frameCount-g.requestedFrame<=1);
                if(obstructed)LastRequestedGroups++;
                g.fade=g.protectedView?0:Mathf.MoveTowards(g.fade,obstructed?1:0,Mathf.Max(0,dt)*4);
                Apply(g,Mathf.RoundToInt(g.fade*8));
                if(!obstructed&&g.fade<=0&&!g.hidden){g.scheduled=false;activeGroups[at]=activeGroups[activeGroups.Count-1];activeGroups.RemoveAt(activeGroups.Count-1);}
            }
        }
        void Apply(Group g,int level)
        {
            bool hidden=!g.protectedView&&(g.hideByRoom&&g.fade>=.99f||RoofOnlyFallback&&g.roof&&level>=4);
            if(hidden!=g.hidden){foreach(var r in g.renderers)if(r)r.enabled=!hidden;foreach(var r in g.canopies)if(r)r.enabled=!hidden;g.hidden=hidden;}
            if(RoofOnlyFallback)
            {
                level=g.roof?level:0;
            }
            else
            {
                if(g.level==level)return;
                for(int i=0;i<g.renderers.Length;i++)if(g.renderers[i])g.renderers[i].sharedMaterials=g.prepared!=null?preparedLibrary.materialSets[g.prepared.materialSets[i]].levels[level].materials:g.levels[i][level];
            }
            if(g.level!=level)for(int i=0;i<g.canopies.Length;i++)if(g.canopies[i]){var color=g.canopyColors[i];color.a*=1-level/8f*(1-MinimumCoverage);g.canopies[i].color=color;}
            g.level=level;
        }
        public void RestoreAll()
        {
            cutawayCount=0;Shader.SetGlobalFloat(CutawayCountId,0);
            Protect(null);foreach(var g in groups){if(g==null)continue;g.until=g.roomUntil=0;g.hideByRoom=false;g.requestedFrame=-10;g.fade=0;g.scheduled=false;Apply(g,0);}activeGroups.Clear();LastRequestedGroups=0;
        }
        void OnDestroy()
        {
            shuttingDown=true;RestoreAll();if(!exportedMaterials)foreach(var set in variants.Values)foreach(var material in set)if(material)Destroy(material);
            if(!exportedMaterials)foreach(var set in localizedVariants.Values)foreach(var material in set)if(material)Destroy(material);
            if(layerAcquired&&--layerUsers==0)for(int layer=0;layer<32;layer++)Physics.IgnoreLayerCollision(QueryLayer,layer,previousCollisionRules[layer]);
        }
#if UNITY_EDITOR
        sealed class MaterialRowComparer:IEqualityComparer<Material[]>
        {
            public bool Equals(Material[] a,Material[] b){if(ReferenceEquals(a,b))return true;if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
            public int GetHashCode(Material[] row){int hash=17;foreach(var material in row)hash=unchecked(hash*31+(material?material.GetHashCode():0));return hash;}
        }
        public PreparedOcclusionData ExportPrepared(Transform world,string sourceHash)
        {
            if(preparedLibrary)throw new InvalidOperationException("Cannot re-export an already prepared visibility manager");
            var data=world.gameObject.AddComponent<PreparedOcclusionData>();data.sourceHash=sourceHash;data.minimumCoverage=MinimumCoverage;data.groups=new PreparedOcclusionGroup[groups.Length];data.library=ScriptableObject.CreateInstance<PreparedOcclusionLibrary>();data.library.name="Prepared visibility material library";data.library.variantCount=(variants.Count+localizedVariants.Count)*8;
            var sets=new List<PreparedOcclusionMaterials>();var indices=new Dictionary<Material[],int>(new MaterialRowComparer());queryGroups.Clear();
            for(int i=0;i<groups.Length;i++)
            {
                var g=groups[i];var record=new PreparedOcclusionGroup{owner=g.owner,renderers=g.renderers,materialSets=new int[g.renderers.Length],bounds=g.bounds,room=g.room,foregroundNormal=g.foregroundNormal,roof=g.roof,roomCeiling=g.roomCeiling,canopies=g.canopies,canopyColors=g.canopyColors,localizedCutaway=g.localized};data.groups[i]=record;
                var query=new GameObject("Prepared query group "+i);query.layer=QueryLayer;query.transform.SetParent(g.owner.transform,false);var bindings=new List<CameraOcclusionProxy>();
                var instances=new List<CombineInstance>();
                for(int r=0;r<g.renderers.Length;r++)
                {
                    var originals=g.originals[r];
                    if(!indices.TryGetValue(originals,out int set))
                    {
                        set=sets.Count;indices.Add(originals,set);var value=new PreparedOcclusionMaterials{levels=new PreparedOcclusionLevel[9]};
                        for(int level=0;level<9;level++)value.levels[level]=new PreparedOcclusionLevel{materials=g.levels[r][level]};sets.Add(value);
                    }
                    record.materialSets[r]=set;var filter=g.renderers[r].GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;
                    for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)instances.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=g.owner.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                }
                if(instances.Count>0)
                {
                    Mesh mesh;
                    if(g.renderers.Length==1)
                    {
                        // Retain the exact source geometry/transform without a
                        // second asset for the common one-renderer owner.
                        var filter=g.renderers[0].GetComponent<MeshFilter>();mesh=filter.sharedMesh;query.transform.SetParent(filter.transform,false);
                    }
                    else
                    {
                        var combined=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};combined.CombineMeshes(instances.ToArray(),true,true);
                        // Collision-only geometry needs exact positions/triangles,
                        // not copied normals, UVs, colours or tangent buffers.
                        mesh=new Mesh{name="Prepared view geometry "+i,indexFormat=combined.vertexCount<=65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=combined.vertices;mesh.triangles=combined.triangles;Destroy(combined);
                    }
                    var shape=query.AddComponent<MeshCollider>();shape.sharedMesh=mesh;var binding=query.AddComponent<CameraOcclusionProxy>();binding.group=i;bindings.Add(binding);
                }
                for(int c=0;c<g.canopies.Length;c++)
                {
                    var crown=g.canopies[c];var sphere=new GameObject("Prepared canopy query");sphere.layer=QueryLayer;sphere.transform.SetParent(query.transform,false);sphere.transform.position=crown.bounds.center;
                    // Keep the same world-space conservative sphere as the procedural path.
                    sphere.transform.rotation=Quaternion.identity;sphere.transform.localScale=Vector3.one;
                    var collider=sphere.AddComponent<SphereCollider>();collider.radius=crown.bounds.extents.magnitude/Mathf.Max(.0001f,Mathf.Max(sphere.transform.lossyScale.x,Mathf.Max(sphere.transform.lossyScale.y,sphere.transform.lossyScale.z)));collider.isTrigger=true;
                    var binding=sphere.AddComponent<CameraOcclusionProxy>();binding.group=i;bindings.Add(binding);
                }
                record.queryRoot=query.transform;record.queries=bindings.ToArray();g.proxies=query.transform;foreach(var binding in bindings)RegisterQuery(binding,i);
            }
            data.library.materialSets=sets.ToArray();exportedMaterials=true;if(proxyRoot)Destroy(proxyRoot.gameObject);return data;
        }
#endif
    }
}
