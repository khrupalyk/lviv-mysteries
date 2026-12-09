using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class HillPoint {public float x,y,z,distance;public string kind,way,node;public Vector3 Position=>new(x,y,z);}
    [Serializable] public class HillDetails {public HillPoint[] route,waymarks;public HillPoint townGate,townReturn,entry,peak;public float[] ruinPoints,ruinVertices;public int[] ruinTriangles;public bool authoredHeight;public float maximumGameHeight;public string fiction;}
    public static class HighCastleMap
    {
        public const string Scene="HighCastleViewpoint",Location="LV_HIGH_CASTLE";
        static HillDetails details;
        public static HillDetails Details=>details??=JsonUtility.FromJson<HillDetails>(Resources.Load<TextAsset>("ChapterTwo/high_castle_details").text);
        public static float HeightLimit=>32;
        public struct TrailSample {public float distance,height,along;public int segment;}
        public static TrailSample Nearest(float x,float z)
        {
            var points=Details.route;var best=new TrailSample{distance=float.MaxValue};
            for(int i=0;i<points.Length-1;i++){
                var a=points[i];var b=points[i+1];float dx=b.x-a.x,dz=b.z-a.z,length2=dx*dx+dz*dz;
                float t=Mathf.Clamp01(((x-a.x)*dx+(z-a.z)*dz)/Mathf.Max(.0001f,length2));float d=Mathf.Sqrt(Mathf.Pow(x-a.x-t*dx,2)+Mathf.Pow(z-a.z-t*dz,2));
                if(d>=best.distance)continue;best=new TrailSample{distance=d,height=Mathf.Lerp(a.y,b.y,t),along=Mathf.Lerp(a.distance,b.distance,t),segment=i};
            }return best;
        }
        public static float Height(float x,float z)
        {
            var peak=Details.peak;float r=Vector2.Distance(new Vector2(x,z),new Vector2(peak.x,peak.z));
            // Continuous authored relief avoids Voronoi ridges between neighbouring
            // spiral paths. Source XZ lines are unchanged; their Y samples follow it.
            float mound=Mathf.Clamp01((150-r)/142);float dx=x-250,dz=z-620;
            float lowerTerrace=3*Mathf.Exp(-(dx*dx+dz*dz)/(2*100*100));
            return Mathf.Lerp(lowerTerrace,26,mound);
        }
        public static float Ground(float x,float z)=>Height(x,z)+.195f;
        public static Vector3 At(float distance)
        {
            var p=Details.route;for(int i=0;i<p.Length-1;i++)if(distance<=p[i+1].distance){float t=Mathf.InverseLerp(p[i].distance,p[i+1].distance,distance);var result=Vector3.Lerp(p[i].Position,p[i+1].Position,t);result.y=Ground(result.x,result.z);return result;}return p[^1].Position+Vector3.up*.075f;
        }
    }
}
