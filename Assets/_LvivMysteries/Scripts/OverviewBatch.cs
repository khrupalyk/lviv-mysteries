using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    public class OverviewBatch:MonoBehaviour
    {
        [SerializeField] List<MeshRenderer> combined=new();
        struct Source {public Mesh mesh;public Material material;public Matrix4x4 transform;public Bounds bounds;}
        readonly List<Source> sources=new();
        Transform sourceWorld;[SerializeField] bool prepared;[SerializeField] int detailLayer;[SerializeField] Quaternion preparedRotation;int savedMask;Camera activeCamera;
        [SerializeField] Rect preparedEnvelope;
        [SerializeField] float preparedAspect;
        public bool IsPrepared=>prepared&&combined.Count>0;
        public void CopyPreparedFrom(OverviewBatch source)
        {
            if(!source.IsPrepared)throw new System.InvalidOperationException("Overview not prepared");
            combined=new List<MeshRenderer>(source.combined);detailLayer=source.detailLayer;preparedRotation=source.preparedRotation;
            preparedEnvelope=source.preparedEnvelope;preparedAspect=source.preparedAspect;prepared=true;
        }
        // Editor preparation supplies a conservative framing covering supported
        // aspect ratios; the runtime reuses these meshes without Capture/Prepare.
        public void PrepareEnvelope(Camera camera,Vector3 focus,float size){if(!prepared)Prepare(camera,focus,size,trimEnvelope:true);}
        static void Mask(Camera camera,int mask)
        {
            var controller=camera.GetComponent<ExplorationCameraController>();
            if(controller)controller.SetRenderingMask(mask);else camera.cullingMask=mask;
        }
        static Mesh FlatDetail()
        {
            var m=new Mesh();m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
            m.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};m.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};m.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward,Vector3.forward};m.colors=new[]{Color.white,Color.white,Color.white,Color.white};return m;
        }
        public static bool KeepDetail(string name)=>!(name=="cornice shadow line"||name=="rain gutter"||name=="shop fascia"||name=="shopfront glazing"||name=="striped canvas awning"||name=="awning valance"||name.Contains("lintel")||name.Contains("quoin")||name.Contains("cornice bracket")||name.Contains("window hood")||name=="lintel shadow"||name=="pane reflected sky"||name=="broken triangular pediment"||name.StartsWith("wall lantern")||name=="rainwater downpipe"||name.Contains("mullion")||name.Contains("transom")||name.Contains("sill")||name.Contains("flower")||name.Contains("geranium")||name.Contains("shutter")||name.Contains("rusticated")||name.Contains("balcony"));
        // Snapshot transforms and LOD meshes before redundant source renderers are released.
        // The walking batches retain the full geometry and independently fading sections.
        public void Capture(Transform world)
        {
            var quad=FlatDetail();
            foreach(var f in world.GetComponentsInChildren<MeshFilter>())
            {
                string name=f.name;var r=f.GetComponent<MeshRenderer>();
                if(r==null||!r.enabled||f.GetComponentInParent<TMPro.TMP_Text>()||f.GetComponentInParent<WaterMotion>()||f.GetComponentInParent<SteamMotion>()||f.GetComponentInParent<ChapterVisual>()||f.GetComponentInParent<ChocolateVisual>()||f.GetComponentInParent<CityGimmickVisual>()||name=="brass hatch")continue;
                var paired=f.GetComponent<FacadeLod>();if(paired){if(paired.overview)sources.Add(new Source{mesh=paired.overview,material=r.sharedMaterial,transform=f.transform.localToWorldMatrix,bounds=r.bounds});continue;}
                if(!KeepDetail(name))continue;
                bool prelit=r.sharedMaterial.HasProperty("_RynokBakedLight")&&r.sharedMaterial.GetFloat("_RynokBakedLight")>.5f;
                sources.Add(new Source{mesh=!prelit&&(name.Contains("window")||name=="blue glass")?quad:f.sharedMesh,material=r.sharedMaterial,transform=f.transform.localToWorldMatrix,bounds=r.bounds});
            }
        }
        public void Build(Transform world)
        {
            sourceWorld=world;detailLayer=LayerMask.NameToLayer("WorldDetail");if(detailLayer<0)throw new System.InvalidOperationException("WorldDetail layer missing");
            // One camera-mask change replaces thousands of renderer visibility mutations.
            // Physics continues to use the same colliders and its existing all-layer queries.
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>())if(r.enabled&&r.GetComponentInParent<WaterMotion>()==null&&r.GetComponentInParent<SteamMotion>()==null)r.gameObject.layer=detailLayer;
        }
        void Prepare(Camera camera,Vector3 focus,float size,bool trimEnvelope=false)
        {
            var world=sourceWorld;var groups=new Dictionary<(Material material,Vector2Int cell),List<CombineInstance>>();int triangles=0;
            // Cull source bounds before combining: one city-wide mesh otherwise defeats frustum culling.
            float margin=size*1.08f;var position=focus-camera.transform.forward*150;
            var view=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(position,camera.transform.rotation,Vector3.one).inverse;
            var planes=GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Ortho(-margin*camera.aspect,margin*camera.aspect,-margin,margin,.3f,1000f)*view);
            // Overview uses the same shells and silhouettes, with flat windows and no subpixel trim.
            foreach(var source in sources)
            {
                if(!GeometryUtility.TestPlanesAABB(planes,source.bounds))continue;
                // Spatial batches keep local uplights from being assigned to an entire city-wide mesh.
                // The overview covers the square, not a street-size window.
                // The locked overview sees an entire block at once. Larger
                // cells reduce tiny submissions without changing its artwork.
                var key=(source.material,new Vector2Int(Mathf.FloorToInt(source.bounds.center.x/120),Mathf.FloorToInt(source.bounds.center.z/120)));
                if(!groups.ContainsKey(key))groups[key]=new();
                groups[key].Add(new CombineInstance{mesh=source.mesh,transform=source.transform});triangles+=(int)source.mesh.GetIndexCount(0)/3;
            }
            var parent=new GameObject("Overview static batches").transform;parent.SetParent(world);
            int backFaces=0,outsideView=0,removedVertices=0;foreach(var group in groups)
            {
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray(),true,true);
                int before=mesh.vertexCount;
                var removed=OverviewGeometry.RemoveInvisibleTriangles(mesh,group.Key.material,camera.transform.forward,trimEnvelope?planes:null);
                backFaces+=removed.backFaces;outsideView+=removed.outsideView;removedVertices+=before-mesh.vertexCount;
                if(mesh.GetIndexCount(0)==0){Destroy(mesh);continue;}
                var g=new GameObject(group.Key.material.name+" "+group.Key.cell,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent);g.GetComponent<MeshFilter>().sharedMesh=mesh;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=group.Key.material;r.enabled=false;combined.Add(r);
            }
            if(trimEnvelope)
            {
                preparedAspect=camera.aspect;
                var center=new Vector2(Vector3.Dot(focus,camera.transform.right),Vector3.Dot(focus,camera.transform.up));
                var extents=new Vector2(margin*preparedAspect,margin);
                preparedEnvelope=Rect.MinMaxRect(center.x-extents.x,center.y-extents.y,center.x+extents.x,center.y+extents.y);
            }
            preparedRotation=camera.transform.rotation;prepared=true;
            Debug.Log($"LVIV_OVERVIEW_ART batches={combined.Count} triangles={triangles-backFaces-outsideView} already_culled_triangles_removed={backFaces} outside_view_triangles_removed={outsideView} unused_vertices_removed={removedVertices}");
        }
        bool FitsPreparedEnvelope(Camera camera,Vector3 focus,float size)
        {
            if(preparedAspect<=0)return true;
            if(camera.aspect>preparedAspect+.0001f||camera.orthographicSize>size)return false;
            // The overview expands its lens while the camera recenters faster than it zooms.
            // Both end frames fit at the widest aspect, including a resize during the transition.
            return ContainsView(camera.transform,camera.transform.position,camera.orthographicSize)&&ContainsView(camera.transform,focus,size);
        }
        bool ContainsView(Transform axes,Vector3 center,float halfHeight)
        {
            float x=Vector3.Dot(center,axes.right),y=Vector3.Dot(center,axes.up),halfWidth=halfHeight*preparedAspect;
            return x-halfWidth>=preparedEnvelope.xMin&&x+halfWidth<=preparedEnvelope.xMax&&
                y-halfHeight>=preparedEnvelope.yMin&&y+halfHeight<=preparedEnvelope.yMax;
        }
        public void Show(bool visible,Camera camera=null,Vector3 focus=default,float size=0)
        {
            if(visible)
            {
                if(!prepared)Prepare(camera,focus,size);
                // A future camera profile may choose a different overview.
                // Fall back to complete walking meshes, never expose a culled back.
                visible=Quaternion.Angle(preparedRotation,camera.transform.rotation)<.01f&&FitsPreparedEnvelope(camera,focus,size);
                if(visible){activeCamera=camera;savedMask=camera.cullingMask;Mask(camera,savedMask&~(1<<detailLayer));}
            }
            else if(activeCamera!=null){Mask(activeCamera,savedMask);activeCamera=null;}
            foreach(var r in combined)r.enabled=visible;
        }
    }
}
