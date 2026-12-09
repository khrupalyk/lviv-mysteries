using UnityEngine;
namespace LvivMysteries.Trams
{
    public static class TramStaticWorld
    {
        public static void Build(Transform world)
        {
            var material=Resources.Load<Material>("Trams/TramPaint");if(!material)return;
            var root=new GameObject("Mapped static rails and stop poles").transform;root.SetParent(world,false);root.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;var network=TramNetworkCatalog.Load();
            void Mesh(string name,string resource,Vector3 position)
            {var mesh=Resources.Load<Mesh>(resource);if(!mesh)return;var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.transform.position=position;g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=material;}
            for(int i=0;i<network.routes.Length;i++)
            {
                Mesh("OSM grooved tram rails · "+network.routes[i].id,"Trams/Meshes/Rail-"+i,Vector3.zero);Mesh("Restrained contact wire · "+i,"Trams/Meshes/Wire-"+i,Vector3.zero);
                foreach(var stop in network.routes[i].stops)Mesh("Mapped tram stop · "+stop.osmNodeId,"Trams/Meshes/Mapped-stop-pole-v1",stop.Waiting+new Vector3(.65f,0,.65f));
            }
        }
    }
}
