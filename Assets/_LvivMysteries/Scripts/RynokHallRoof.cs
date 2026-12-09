using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        // Eight authored planar slopes around the court. Clipping retains every
        // imported notch; small court annexes and the east projection have lower roofs.
        static bool RynokHallRoof(GeoBuilding b,float y,Transform parent,RynokBuildingArt art)
        {
            var origin=new Vector2(b.points[0],b.points[1]);var axis=(new Vector2(b.points[4],b.points[5])-origin).normalized;var inward=new Vector2(axis.y,-axis.x);
            Vector2 Local(Vector2 p)=>new(Vector2.Dot(p-origin,axis),Vector2.Dot(p-origin,inward));
            Vector3 World(Vector3 p){var w=origin+axis*p.x+inward*p.z;return new Vector3(w.x,y+p.y,w.y);}
            Vector3 V(float x,float z,float h=0)=>new(x,h,z);
            var outer=new[]{V(0,0),V(60.33f,0),V(60.33f,78.44f),V(0,78.44f)};
            var ridge=new[]{V(6.62f,10.03f,art.roofRise),V(53.46f,10.03f,art.roofRise),V(53.46f,67.87f,art.roofRise),V(6.62f,67.87f,art.roofRise)};
            var court=new[]{V(13.25f,20.05f),V(46.6f,20.05f),V(46.6f,57.3f),V(13.25f,57.3f)};
            var faces=new List<Vector3[]>();for(int i=0;i<4;i++){int j=(i+1)%4;faces.Add(new[]{outer[i],outer[j],ridge[j],ridge[i]});faces.Add(new[]{ridge[i],ridge[j],court[j],court[i]});}
            float CrossArea(Vector3[] f){float a=0;for(int i=0;i<f.Length;i++){var p=f[i];var q=f[(i+1)%f.Length];a+=p.x*q.z-q.x*p.z;}return a;}
            foreach(var f in faces)if(CrossArea(f)<0)System.Array.Reverse(f);
            Vector2 P(Vector3 p)=>new(p.x,p.z);
            List<Vector2> Clip(List<Vector2> input,Vector2 a,Vector2 c,bool inside=true)
            {
                var output=new List<Vector2>();if(input.Count==0)return output;
                double Side(Vector2 p)=>(((double)c.x-a.x)*((double)p.y-a.y)-((double)c.y-a.y)*((double)p.x-a.x))*(inside?1:-1);
                var prior=input[input.Count-1];double dp=Side(prior);
                foreach(var current in input){double dc=Side(current);if((dp>=0)!=(dc>=0))output.Add(Vector2.LerpUnclamped(prior,current,(float)(dp/(dp-dc))));if(dc>=0)output.Add(current);prior=current;dp=dc;}return output;
            }
            List<Vector2> Intersection(List<Vector2> p,Vector3[] f){var result=p;for(int i=0;i<f.Length;i++)result=Clip(result,P(f[i]),P(f[(i+1)%f.Length]));return result;}
            List<List<Vector2>> Difference(List<Vector2> p,Vector3[] f){var result=new List<List<Vector2>>();var remaining=p;for(int i=0;i<f.Length;i++){var outside=Clip(remaining,P(f[i]),P(f[(i+1)%f.Length]),false);if(outside.Count>=3)result.Add(outside);remaining=Clip(remaining,P(f[i]),P(f[(i+1)%f.Length]));if(remaining.Count<3)break;}return result;}
            float High(Vector2 p,Vector3[] f){var n=Vector3.Cross(f[1]-f[0],f[2]-f[0]);return f[0].y-(n.x*(p.x-f[0].x)+n.z*(p.y-f[0].z))/n.y;}
            var owner=new GameObject("Authored roof "+b.id).transform;owner.SetParent(parent,false);RynokVisibility(owner,OcclusionSurface.Roof);var mesh=new RynokSurfaceMesh();
            void Emit(List<Vector2> poly,Vector3[] face)
            {
                if(poly.Count<3)return;var direction=face==null?new Vector3(axis.x,0,axis.y):(World(face[1])-World(face[0])).normalized;
                var normal=face==null?Vector3.up:Vector3.Cross(World(face[1])-World(face[0]),World(face[2])-World(face[0])).normalized;if(normal.y<0)normal=-normal;var slope=Vector3.Cross(direction,normal);
                Vector3 At(Vector2 p)=>World(V(p.x,p.y,face==null?.12f:Mathf.Max(0,High(p,face))));Vector2 UV(Vector3 p)=>new(Vector3.Dot(p,direction)/3.2f,Vector3.Dot(p,slope)/3.2f);
                for(int i=1;i+1<poly.Count;i++){var a=At(poly[0]);var c=At(poly[i]);var d=At(poly[i+1]);float Shade(Vector3 p)=>Mathf.Lerp(.84f,1,Mathf.Clamp01((p.y-y)/art.roofRise));mesh.Triangle(a,c,d,UV(a),UV(c),UV(d),Shade(a),Shade(c),Shade(d));}
            }
            for(int i=0;i<b.roofTriangles.Length;i+=3)
            {
                var triangle=new List<Vector2>();for(int j=0;j<3;j++){int index=b.roofTriangles[i+j]*2;triangle.Add(Local(new Vector2(b.roofVertices[index],b.roofVertices[index+1])));}if(Cross2(triangle[1]-triangle[0],triangle[2]-triangle[0])<0)triangle.Reverse();
                var remaining=new List<List<Vector2>>{triangle};
                foreach(var face in faces){var next=new List<List<Vector2>>();foreach(var piece in remaining){Emit(Intersection(piece,face),face);next.AddRange(Difference(piece,face));}remaining=next;}
                foreach(var piece in remaining)Emit(piece,null);
            }
            mesh.Finish("Slope-aligned painted roof "+b.id,RynokMat("roof 2","ffffff",2,true),owner);
            using var draw=new FacadeGeometry(owner);var metal=RynokMat("roof ridge 2","687374",-1,true);
            void Beam(string name,Vector3 a,Vector3 c,float w,float h){var d=c-a;draw.Box(name,(a+c)/2,new Vector3(w,h,d.magnitude),metal,Quaternion.LookRotation(d));}
            for(int i=0;i<4;i++){int j=(i+1)%4;Beam("straight Ratusha ridge cap",World(ridge[i]+Vector3.up*.08f),World(ridge[j]+Vector3.up*.08f),.24f,.14f);Beam("Ratusha hip seam",World(outer[i]),World(ridge[i]),.14f,.09f);Beam("Ratusha courtyard valley",World(court[i]),World(ridge[i]),.14f,.09f);}
            float RoofHeight(Vector2 p){foreach(var f in faces){bool hit=true;for(int i=0;i<f.Length;i++)if(Cross2(P(f[(i+1)%f.Length])-P(f[i]),p-P(f[i]))<-.0001f){hit=false;break;}if(hit)return Mathf.Max(0,High(p,f));}return .12f;}
            void Close(float[] ring)
            {
                for(int i=0;i<ring.Length;i+=2)
                {
                    int j=(i+2)%ring.Length;var a=Local(new Vector2(ring[i],ring[i+1]));var c=Local(new Vector2(ring[j],ring[j+1]));int count=Mathf.CeilToInt(Vector2.Distance(a,c)/.5f);
                    Beam("Ratusha roof gutter",World(V(a.x,a.y,-.08f)),World(V(c.x,c.y,-.08f)),.27f,.19f);
                    for(int k=0;k<count;k++){var p=Vector2.Lerp(a,c,k/(float)count);var q=Vector2.Lerp(a,c,(k+1)/(float)count);float height=(RoofHeight(p)+RoofHeight(q))/2;if(height<.08f)continue;var from=World(V(p.x,p.y,height/2));var to=World(V(q.x,q.y,height/2));draw.Box("Ratusha roof return fascia",(from+to)/2,new Vector3(.09f,height,(to-from).magnitude),RynokMat("roof return limestone","b3aa90",-1,true),Quaternion.LookRotation(to-from));}
                }
            }
            Close(b.points);foreach(var hole in b.holes)Close(hole.points);
            return true;
        }
    }
}
