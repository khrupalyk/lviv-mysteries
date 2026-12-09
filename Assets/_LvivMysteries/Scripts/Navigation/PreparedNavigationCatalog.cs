using System;
using UnityEngine;
using UnityEngine.AI;
namespace LvivMysteries
{
    [Serializable] public sealed class PreparedNavigationEntry
    {
        public SceneKind scene;public NavMeshData data;public string sourceHash,geometryHash;
        public Bounds bounds;public int sources,triangles;public float radius=.45f,height=1.8f,step=.3f,slope=45;
    }
    public sealed class PreparedNavigationCatalog:ScriptableObject
    {
        public int schema=1;public string sourceHash,unityVersion,packageVersion;public PreparedNavigationEntry[] entries;
        public PreparedNavigationEntry Find(SceneKind scene)=>entries==null?null:Array.Find(entries,e=>e.scene==scene);
        public bool Valid(PreparedNavigationEntry entry)=>schema==1&&unityVersion==Application.unityVersion&&packageVersion=="2.0.16"&&!string.IsNullOrEmpty(sourceHash)&&entry!=null&&entry.data&&entry.sourceHash==sourceHash&&!string.IsNullOrEmpty(entry.geometryHash)&&entry.sources>0&&entry.triangles>0&&Mathf.Abs(entry.radius-.45f)<.001f&&Mathf.Abs(entry.height-1.8f)<.001f;
        public static PreparedNavigationCatalog Load()=>Resources.Load<PreparedNavigationCatalog>("Exploration/Navigation/Catalog");
    }
    public static class NavigationTravelLimits
    {
        // Match existing manual walking transitions, but never cross one implicitly on a path.
        public static bool Contains(SceneKind scene,Vector3 p)
        {
            if(!SpawnPoints.InBounds(scene.ToString(),p.x,p.z))return false;
            if(scene==SceneKind.OldTown&&((p.x>-410&&p.x<-280&&p.z>147)||(p.x< -441&&p.z> -17&&p.z<10)))return false;
            if(scene==SceneKind.OperaPlaza&&p.x>-410&&p.x<-280&&p.z<145)return false;
            if(scene==SceneKind.WesternCenter&&p.x> -441&&p.z> -17&&p.z<10)return false;
            if(scene==SceneKind.MuseumApproach){var local=Quaternion.Inverse(Quaternion.Euler(0,FolkMuseumMap.Details.yaw,0))*(p-FolkMuseumMap.Details.gate.Position);if(Mathf.Abs(local.x)<2.6f&&local.z<-.5f&&local.z> -10)return false;}
            return true;
        }
        public static bool Segment(SceneKind scene,Vector3 a,Vector3 b)
        {int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.3f));for(int i=0;i<=count;i++)if(!Contains(scene,Vector3.Lerp(a,b,i/(float)count)))return false;return true;}
    }
}
