using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material RynokMat(string name,string color,int tile=-1,bool vertices=false)
        {
            // Identical pixels/tints share a material even when the authored
            // detail has a different semantic name. Protection stays on each
            // renderer, so door and wall visibility remain independent.
            string key="Rynok090 material "+color.ToLowerInvariant()+"/"+tile+"/"+vertices;
            if(mats.TryGetValue(key,out var old)&&old)return old;
            var shader=Resources.Load<Shader>("RynokArt/Architecture");if(!shader)throw new InvalidOperationException("Painted architecture shader missing");
            var m=new Material(shader){name="Rynok090 "+name+(vertices?" shaded":""),color=PixelArt.Hex(color),enableInstancing=true};
            if(tile>=0)m.mainTexture=PixelArt.RynokSurface(tile);
            m.SetFloat("_RynokVertexColors",vertices?1:0);m.SetFloat("_Cutoff",1);mats[key]=m;return m;
        }
        static void RynokVisibility(Transform parent,OcclusionSurface surface)
        {
            if(!parent.GetComponent<OcclusionPart>())parent.gameObject.AddComponent<OcclusionPart>();
            var semantic=parent.GetComponent<OcclusionSemantic>();if(!semantic)semantic=parent.gameObject.AddComponent<OcclusionSemantic>();
            semantic.surface=surface;semantic.localizedCutaway=true;
        }
        sealed class RynokSurfaceMesh
        {
            public readonly List<Vector3> vertices=new();public readonly List<Vector2> uv=new();public readonly List<Color> colors=new();public readonly List<int> triangles=new();
            public void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector2 ua,Vector2 ub,Vector2 uc,float ca=1,float cb=1,float cc=1)
            {
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<.0000001f)return;
                if(Vector3.Cross(b-a,c-a).y<0){(b,c)=(c,b);(ub,uc)=(uc,ub);(cb,cc)=(cc,cb);}
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);uv.Add(ua);uv.Add(ub);uv.Add(uc);colors.Add(new Color(ca,ca,ca,1));colors.Add(new Color(cb,cb,cb,1));colors.Add(new Color(cc,cc,cc,1));triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            }
            public GameObject Finish(string name,Material material,Transform parent)
            {
                if(vertices.Count==0)return null;
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;return go;
            }
        }
        static float Cross2(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static List<Vector2> RynokClip(List<Vector2> input,Vector2 a,Vector2 b,bool inside=true)
        {
            var output=new List<Vector2>();if(input.Count==0)return output;
            float Side(Vector2 p)=>Cross2(b-a,p-a)*(inside?1:-1);
            var prior=input[^1];float dp=Side(prior);
            foreach(var current in input){float dc=Side(current);if((dp>=-.00001f)!=(dc>=-.00001f))output.Add(Vector2.LerpUnclamped(prior,current,dp/(dp-dc)));if(dc>=-.00001f)output.Add(current);prior=current;dp=dc;}return output;
        }
        static bool RynokRoof(GeoBuilding b,float y,Material legacy,Transform parent)
        {
            var art=RynokArtCatalog.Find(b.id);if(art==null)return false;
            if(b.holes.Length>0)return RynokCourtyardRoof(b,y,parent,art);
            int count=b.points.Length/2,edge=art.frontEdge,next=(edge+1)%count;
            var origin=new Vector2(b.points[edge*2],b.points[edge*2+1]);
            var end=new Vector2(b.points[next*2],b.points[next*2+1]);
            if(art.style=="ratusha-east-sample")end=new Vector2(b.points[4],b.points[5]);
            Vector2 along=(end-origin).normalized;float signed=0;
            for(int i=0;i<count;i++)signed+=Cross2(new Vector2(b.points[i*2],b.points[i*2+1]),new Vector2(b.points[(i+1)%count*2],b.points[(i+1)%count*2+1]));
            Vector2 inward=(signed>0?new Vector2(-along.y,along.x):new Vector2(along.y,-along.x));
            Vector2 Local(Vector2 p)=>new(Vector2.Dot(p-origin,along),Vector2.Dot(p-origin,inward));
            Vector3 World(Vector3 p){var v=origin+along*p.x+inward*p.z;return new Vector3(v.x,y+p.y,v.y);}
            float x0=0,x1=Vector2.Distance(origin,end),z0=0,z1=art.roofDepth;
            if(z1<=0)for(int i=0;i<count;i++){var p=Local(new Vector2(b.points[i*2],b.points[i*2+1]));x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);z0=Mathf.Min(z0,p.y);z1=Mathf.Max(z1,p.y);}
            float width=x1-x0,depth=z1-z0,h=art.roofRise;
            var rectangle=new[]{new Vector2(x0,z0),new Vector2(x1,z0),new Vector2(x1,z1),new Vector2(x0,z1)};
            var faces=new List<Vector3[]>();var a=new Vector3(x0,0,z0);var c=new Vector3(x1,0,z1);var frontRight=new Vector3(x1,0,z0);var d=new Vector3(x0,0,z1);
            Vector3 r0,r1;
            if(depth>=width)
            {
                float inset=Mathf.Min(width*.5f,depth*.35f);r0=new Vector3((x0+x1)/2,h,z0+inset);r1=new Vector3((x0+x1)/2,h,z1-inset);
                faces.Add(new[]{a,frontRight,r0});faces.Add(new[]{frontRight,c,r1,r0});faces.Add(new[]{c,d,r1});faces.Add(new[]{d,a,r0,r1});
            }
            else
            {
                float inset=Mathf.Min(depth*.5f,width*.35f);r0=new Vector3(x0+inset,h,(z0+z1)/2);r1=new Vector3(x1-inset,h,(z0+z1)/2);
                faces.Add(new[]{a,frontRight,r1,r0});faces.Add(new[]{frontRight,c,r1});faces.Add(new[]{c,d,r0,r1});faces.Add(new[]{d,a,r0});
            }
            var roof=new GameObject("Authored roof "+b.id).transform;roof.SetParent(parent,false);RynokVisibility(roof,OcclusionSurface.Roof);
            var mesh=new RynokSurfaceMesh();var remainder=new RynokSurfaceMesh();
            float LegacyHeight(Vector2 p)
            {
                var wp=World(new Vector3(p.x,0,p.y));float dist=1000;
                void Ring(float[] ring){for(int k=0;k<ring.Length;k+=2){int j=(k+2)%ring.Length;var aa=new Vector2(ring[k],ring[k+1]);var zz=new Vector2(ring[j],ring[j+1]);var line=zz-aa;float t=Mathf.Clamp01(Vector2.Dot(new Vector2(wp.x,wp.z)-aa,line)/line.sqrMagnitude);dist=Mathf.Min(dist,Vector2.Distance(new Vector2(wp.x,wp.z),aa+line*t));}}
                Ring(b.points);foreach(var hole in b.holes)Ring(hole.points);return Mathf.Min(3,dist*.55f);
            }

            for(int tri=0;tri<b.roofTriangles.Length;tri+=3)
            {
                var footprint=new List<Vector2>();for(int j=0;j<3;j++){int at=b.roofTriangles[tri+j]*2;footprint.Add(Local(new Vector2(b.roofVertices[at],b.roofVertices[at+1])));}
                if(Cross2(footprint[1]-footprint[0],footprint[2]-footprint[0])<0)footprint.Reverse();
                foreach(var face in faces)
                {
                    var poly=new List<Vector2>();foreach(var v in face)poly.Add(new Vector2(v.x,v.z));
                    for(int i=0;i<3;i++)poly=RynokClip(poly,footprint[i],footprint[(i+1)%3]);
                    if(poly.Count<3)continue;
                    var n=Vector3.Cross(face[1]-face[0],face[2]-face[0]);
                    Vector3 OnPlane(Vector2 p)
                    {
                        float high=face[0].y-(n.x*(p.x-face[0].x)+n.z*(p.y-face[0].z))/n.y;
                        if(art.style=="ratusha-east-sample")high=Mathf.Lerp(high,LegacyHeight(p),Mathf.Clamp01((p.y-(z1-3))/3));
                        return new Vector3(p.x,high,p.y);
                    }
                    Vector3 eave=(World(face[1])-World(face[0])).normalized;var worldNormal=Vector3.Cross(World(face[1])-World(face[0]),World(face[2])-World(face[0])).normalized;if(worldNormal.y<0)worldNormal=-worldNormal;
                    var slope=Vector3.Cross(eave,worldNormal);if(slope.y<0)slope=-slope;
                    Vector2 UV(Vector3 p)=>new(Vector3.Dot(p,eave)/3.2f,Vector3.Dot(p,slope)/3.2f);
                    float Shade(Vector3 p)=>Mathf.Lerp(.82f,1,Mathf.Clamp01(p.y/Mathf.Max(.1f,h)));
                    for(int i=1;i+1<poly.Count;i++){var la=OnPlane(poly[0]);var lb=OnPlane(poly[i]);var lc=OnPlane(poly[i+1]);var wa=World(la);var wb=World(lb);var wc=World(lc);mesh.Triangle(wa,wb,wc,UV(wa),UV(wb),UV(wc),Shade(la),Shade(lb),Shade(lc));}
                }
                if(art.style=="ratusha-east-sample")
                {
                    // Preserve the original eight-way edge subdivision in the
                    // untouched wings; clipping a single large triangle flattens them.
                    void LegacyTriangle(Vector2 a0,Vector2 b0,Vector2 c0,int level)
                    {
                    if(level>0){var ab=(a0+b0)/2;var bc=(b0+c0)/2;var ca=(c0+a0)/2;LegacyTriangle(a0,ab,ca,level-1);LegacyTriangle(ab,b0,bc,level-1);LegacyTriangle(ca,bc,c0,level-1);LegacyTriangle(ab,bc,ca,level-1);return;}
                    var remaining=new List<Vector2>{a0,b0,c0};
                    for(int side=0;side<4;side++)
                    {
                        var outside=RynokClip(remaining,rectangle[side],rectangle[(side+1)%4],false);
                        Vector3 Original(Vector2 p)
                        {
                            return World(new Vector3(p.x,LegacyHeight(p),p.y));
                        }
                        for(int i=1;i+1<outside.Count;i++){var wa=Original(outside[0]);var wb=Original(outside[i]);var wc=Original(outside[i+1]);remainder.Triangle(wa,wb,wc,new Vector2(wa.x,wa.z)*.15f,new Vector2(wb.x,wb.z)*.15f,new Vector2(wc.x,wc.z)*.15f);}
                        remaining=RynokClip(remaining,rectangle[side],rectangle[(side+1)%4]);
                    }
                    }
                    LegacyTriangle(footprint[0],footprint[1],footprint[2],3);
                }
            }
            // Close exposed roof sections at concave footprint edges. The roof
            // remains clipped to the imported polygon, including courtyard holes.
            if(art.style!="ratusha-east-sample")
            {
                var gables=new RynokSurfaceMesh();
                float High(Vector2 p)
                {
                    foreach(var face in faces)
                    {
                        bool hit=true;for(int i=0;i<face.Length;i++){var a2=new Vector2(face[i].x,face[i].z);var b2=new Vector2(face[(i+1)%face.Length].x,face[(i+1)%face.Length].z);if(Cross2(b2-a2,p-a2)<-.001f){hit=false;break;}}
                        if(!hit)continue;var n=Vector3.Cross(face[1]-face[0],face[2]-face[0]);return Mathf.Max(0,face[0].y-(n.x*(p.x-face[0].x)+n.z*(p.y-face[0].z))/n.y);
                    }
                    return 0;
                }
                for(int i=0;i<count;i++)
                {
                    var p=Local(new Vector2(b.points[i*2],b.points[i*2+1]));var q=Local(new Vector2(b.points[(i+1)%count*2],b.points[(i+1)%count*2+1]));int steps=Mathf.CeilToInt(Vector2.Distance(p,q)/1.5f);
                    for(int j=0;j<steps;j++){var aa=Vector2.Lerp(p,q,j/(float)steps);var bb=Vector2.Lerp(p,q,(j+1)/(float)steps);var a0=World(new Vector3(aa.x,-.02f,aa.y));var b0=World(new Vector3(bb.x,-.02f,bb.y));var a1=World(new Vector3(aa.x,High(aa),aa.y));var b1=World(new Vector3(bb.x,High(bb),bb.y));if(Mathf.Max(a1.y-a0.y,b1.y-b0.y)<.05f)continue;gables.Triangle(a0,b1,b0,Vector2.zero,new Vector2(1,1),Vector2.right);gables.Triangle(a0,a1,b1,Vector2.zero,Vector2.up,Vector2.one);gables.Triangle(a0,b0,b1,Vector2.zero,Vector2.right,Vector2.one);gables.Triangle(a0,b1,a1,Vector2.zero,Vector2.one,Vector2.up);}
                }
                gables.Finish("Plastered roof return walls "+b.id,RynokMat("roof return plaster "+art.plaster,art.plaster,4,true),roof);
            }
            int tile=art.roofMaterial=="slate"?0:art.roofMaterial=="clay"?1:2;
            mesh.Finish("Slope-aligned painted roof "+b.id,RynokMat("roof "+tile,"ffffff",tile,true),roof);
            if(remainder.vertices.Count>0){var oldRoot=new GameObject("Unchanged Ratusha roof wings").transform;oldRoot.SetParent(parent,false);oldRoot.gameObject.AddComponent<OcclusionPart>();remainder.Finish("Original west roof sample boundary",legacy,oldRoot);}
            using(var detail=new FacadeGeometry(roof))
            {
                var ridge=RynokMat("roof ridge "+tile,tile==1?"aa7055":"687374",-1,true);
                void Beam(string name,Vector3 from,Vector3 to,float w,float high,Material m)
                {
                    var cuts=new List<float>{0,1};var a2=new Vector2(from.x,from.z);var b2=new Vector2(to.x,to.z);var delta=b2-a2;
                    foreach(var ring in new[]{b.points})for(int i=0;i<ring.Length;i+=2){int j=(i+2)%ring.Length;var aa=Local(new Vector2(ring[i],ring[i+1]));var bb=Local(new Vector2(ring[j],ring[j+1]));float den=Cross2(delta,bb-aa);if(Mathf.Abs(den)<.00001f)continue;float t=Cross2(aa-a2,bb-aa)/den;float u=Cross2(aa-a2,delta)/den;if(t>0&&t<1&&u>=0&&u<=1)cuts.Add(t);}
                    cuts.Sort();
                    bool Inside(Vector2 at){bool hit=false;for(int i=0,j=count-1;i<count;j=i++){var aa=Local(new Vector2(b.points[i*2],b.points[i*2+1]));var bb=Local(new Vector2(b.points[j*2],b.points[j*2+1]));if((aa.y>at.y)!=(bb.y>at.y)&&at.x<(bb.x-aa.x)*(at.y-aa.y)/(bb.y-aa.y)+aa.x)hit=!hit;}return hit;}
                    for(int i=0;i+1<cuts.Count;i++){float lo=cuts[i],hi=cuts[i+1];if(name!="thick roof eave"&&!Inside(a2+delta*((lo+hi)/2)))continue;var p=World(Vector3.Lerp(from,to,lo));var q=World(Vector3.Lerp(from,to,hi));if((q-p).sqrMagnitude<.00001f)continue;detail.Box(name,(p+q)*.5f,new Vector3(w,high,(q-p).magnitude),m,Quaternion.LookRotation(q-p),.92f);}
                }
                Beam("roof ridge cap",r0+Vector3.up*.08f,r1+Vector3.up*.08f,.25f,.14f,ridge);
                foreach(var pair in depth>=width?new[]{(a,r0),(frontRight,r0),(c,r1),(d,r1)}:new[]{(a,r0),(d,r0),(frontRight,r1),(c,r1)})Beam("roof hip seam",pair.Item1,pair.Item2,.12f,.09f,ridge);
                for(int i=0;i<count;i++)
                {
                    var p=Local(new Vector2(b.points[i*2],b.points[i*2+1]));var t=Local(new Vector2(b.points[(i+1)%count*2],b.points[(i+1)%count*2+1]));
                    if(art.style=="ratusha-east-sample"&&i!=0&&i!=1)continue;
                    Beam("thick roof eave",new Vector3(p.x,-.12f,p.y),new Vector3(t.x,-.12f,t.y),.33f,.22f,RynokMat("eave timber","5a554c",-1,true));
                }
                // Tall chimney stacks sit on the authored ridge. No new movement collider.
                for(int i=0;i<2;i++)
                {
                    var cp=Vector3.Lerp(r0,r1,.25f+i*.5f);var pos=World(cp);
                    bool inside=false;for(int j=0,k=count-1;j<count;k=j++){var aa=new Vector2(b.points[j*2],b.points[j*2+1]);var bb=new Vector2(b.points[k*2],b.points[k*2+1]);if((aa.y>pos.z)!=(bb.y>pos.z)&&pos.x<(bb.x-aa.x)*(pos.z-aa.y)/(bb.y-aa.y)+aa.x)inside=!inside;}if(!inside)continue;var stone=RynokMat("chimney limestone","c9bda4",3,true);var cap=RynokMat("chimney caps","6a6660",-1,true);
                    var turn=Quaternion.Euler(0,-Mathf.Atan2(along.y,along.x)*Mathf.Rad2Deg,0);
                    detail.Box("clustered chimney",pos+Vector3.up*.9f,new Vector3(.75f,2.2f,1.15f),stone,turn);
                    detail.Box("chimney crown",pos+Vector3.up*2.05f,new Vector3(1.05f,.22f,1.4f),cap,turn);
                    for(int pot=0;pot<2;pot++)detail.Box("chimney pot",pos+turn*new Vector3(0,2.35f,(pot-.5f)*.5f),new Vector3(.27f,.45f,.27f),cap,turn);
                }
            }
            return true;
        }
    }
}
