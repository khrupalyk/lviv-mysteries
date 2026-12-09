using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        // Continuous ring roof: every source triangle stays within the imported
        // courtyard boundary. Authored ridge paths are separate silhouette trim.
        static bool RynokCourtyardRoof(GeoBuilding b,float baseY,Transform parent,RynokBuildingArt art)
        {
            if(b.id=="relation/3578153")return RynokHallRoof(b,baseY,parent,art);
            var owner=new GameObject("Authored roof "+b.id).transform;owner.SetParent(parent,false);RynokVisibility(owner,OcclusionSurface.Roof);
            var surface=new RynokSurfaceMesh();
            float Distance(Vector2 p,float[] ring,out Vector2 edge)
            {
                float nearest=float.MaxValue;edge=Vector2.right;
                for(int i=0;i<ring.Length;i+=2){int j=(i+2)%ring.Length;var a=new Vector2(ring[i],ring[i+1]);var d=new Vector2(ring[j],ring[j+1])-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);float distance=(p-a-d*t).magnitude;if(distance<nearest){nearest=distance;edge=d.normalized;}}
                return nearest;
            }
            float High(Vector2 p,out Vector2 axis)
            {
                float outside=Distance(p,b.points,out axis),inside=float.MaxValue;var innerAxis=axis;
                foreach(var hole in b.holes){float d=Distance(p,hole.points,out var edge);if(d<inside){inside=d;innerAxis=edge;}}
                if(inside<outside)axis=innerAxis;
                return art.roofRise*2*Mathf.Min(inside,outside)/Mathf.Max(.001f,inside+outside);
            }
            Vector3 Point(Vector2 p)=>new(p.x,baseY+High(p,out _),p.y);
            void Tri(Vector2 a,Vector2 c,Vector2 d,int level)
            {
                if(level>0){var ac=(a+c)/2;var cd=(c+d)/2;var da=(d+a)/2;Tri(a,ac,da,level-1);Tri(ac,c,cd,level-1);Tri(da,cd,d,level-1);Tri(ac,cd,da,level-1);return;}
                High((a+c+d)/3,out var e);var along=new Vector3(e.x,0,e.y);var pa=Point(a);var pc=Point(c);var pd=Point(d);var normal=Vector3.Cross(pc-pa,pd-pa).normalized;if(normal.y<0)normal=-normal;var slope=Vector3.Cross(along,normal);
                Vector2 UV(Vector3 p)=>new(Vector3.Dot(p,along)/3.2f,Vector3.Dot(p,slope)/3.2f);
                float Shade(Vector3 p)=>Mathf.Lerp(.8f,1,(p.y-baseY)/art.roofRise);
                surface.Triangle(pa,pc,pd,UV(pa),UV(pc),UV(pd),Shade(pa),Shade(pc),Shade(pd));
            }
            for(int i=0;i<b.roofTriangles.Length;i+=3){Vector2 P(int at)=>new(b.roofVertices[at*2],b.roofVertices[at*2+1]);Tri(P(b.roofTriangles[i]),P(b.roofTriangles[i+1]),P(b.roofTriangles[i+2]),4);}
            int tile=art.roofMaterial=="slate"?0:art.roofMaterial=="clay"?1:2;
            surface.Finish("Slope-aligned painted roof "+b.id,RynokMat("roof "+tile,"ffffff",tile,true),owner);
            using var draw=new FacadeGeometry(owner);var cap=RynokMat("roof ridge "+tile,"687374",-1,true);
            void Beam(string name,Vector3 a,Vector3 c,float width,float high){if((a-c).sqrMagnitude<.0001f)return;draw.Box(name,(a+c)/2,new Vector3(width,high,(c-a).magnitude),cap,Quaternion.LookRotation(c-a));}
            void Eaves(float[] ring){for(int i=0;i<ring.Length;i+=2){int j=(i+2)%ring.Length;Beam("courtyard roof gutter",new Vector3(ring[i],baseY-.06f,ring[i+1]),new Vector3(ring[j],baseY-.06f,ring[j+1]),.25f,.18f);}}
            Eaves(b.points);foreach(var h in b.holes)Eaves(h.points);
            if(art.roofRidges!=null)
            {
                var origin=new Vector2(b.points[0],b.points[1]);var axis=(new Vector2(b.points[4],b.points[5])-origin).normalized;var inward=new Vector2(axis.y,-axis.x);
                Vector2 World(int i)=>origin+axis*art.roofRidges[i]+inward*art.roofRidges[i+1];
                for(int i=0;i+3<art.roofRidges.Length;i+=2){var a=World(i);var c=World(i+2);int count=Mathf.CeilToInt(Vector2.Distance(a,c));for(int k=0;k<count;k++)Beam("Ratusha authored ridge cap",Point(Vector2.Lerp(a,c,k/(float)count))+Vector3.up*.06f,Point(Vector2.Lerp(a,c,(k+1)/(float)count))+Vector3.up*.06f,.22f,.12f);}
            }
            return true;
        }
    }
}
