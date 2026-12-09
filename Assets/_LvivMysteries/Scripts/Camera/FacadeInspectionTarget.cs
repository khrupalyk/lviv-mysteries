using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public struct FacadeViewAnchor
    {
        public string title;public Vector3 focus;public float yaw,pitch,size;
    }
    // Metadata on existing world objects; no quest state, player or camera framework.
    public sealed class FacadeInspectionTarget:MonoBehaviour
    {
        public string locationId,buildingId,title;public Vector3 normal,entrance;public Bounds facadeBounds;
        public FacadeViewAnchor[] anchors;public Renderer[] protectedRenderers;
        public bool dedicated;public string architecturalHotspot;[NonSerialized]public GeoBuilding footprint;public float facadeHeight;
    }
    public static class FacadeMath
    {
        public static int ClosestEdge(GeoBuilding building,Vector3 point)
        {
            int best=-1;float distance=float.MaxValue;
            for(int i=0;i<building.points.Length/2;i++)
            {GetEdge(building,i,out var a,out var b);var d=b-a;if(d.sqrMagnitude<.01f)continue;float value=(point-(a+d*Mathf.Clamp01(Vector3.Dot(point-a,d)/d.sqrMagnitude))).sqrMagnitude;if(value<distance){distance=value;best=i;}}
            return best;
        }
        public static void GetEdge(GeoBuilding b,int i,out Vector3 a,out Vector3 end)
        {int count=b.points.Length/2,j=(i+1)%count;a=new Vector3(b.points[i*2],0,b.points[i*2+1]);end=new Vector3(b.points[j*2],0,b.points[j*2+1]);}
        public static Vector3 Outward(GeoBuilding b,int edge)
        {
            float area=0;int count=b.points.Length/2;for(int i=0;i<count;i++){int j=(i+1)%count;area+=b.points[i*2]*b.points[j*2+1]-b.points[j*2]*b.points[i*2+1];}
            GetEdge(b,edge,out var a,out var end);var d=end-a;return new Vector3(-d.z,0,d.x).normalized*(area>0?-1:1);
        }
        public static float FrameSize(Bounds bounds,Quaternion rotation,float aspect)
        {var right=rotation*Vector3.right;var up=rotation*Vector3.up;return Mathf.Max(Span(bounds,up)/.65f,Span(bounds,right)/Mathf.Max(.1f,aspect)/.88f);}
        public static float Span(Bounds b,Vector3 axis)=>Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.y+Mathf.Abs(axis.z)*b.extents.z;
    }
}
