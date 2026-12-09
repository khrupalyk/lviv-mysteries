using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static Texture2D arsenalStone,arsenalPink;
        public static Texture2D ArsenalStone()
        {
            if(arsenalStone)return arsenalStone;
            const int n=64;var p=new Color32[n*n];var joint=Hex("716d62");for(int i=0;i<p.Length;i++)p[i]=joint;
            string[] tones={"a99e87","b3a58d","97917f","b9ad94","a49d89","b0a58c"};
            for(int row=0;row<5;row++)for(int col=-1;col<5;col++){
                int x=col*17+(row%2)*8,y=row*13;var c=Hex(tones[(row*3+col+12)%6]);
                Box(p,n,n,x+1,y+1,15,11,c);Box(p,n,n,x+2,y+11,13,1,Hex("c5b89c"));Box(p,n,n,x+15,y+2,1,8,Hex("898474"));
                if((row+col)%3==0){Box(p,n,n,x+3,y+3,4,2,Hex("9e9580"));Box(p,n,n,x+10,y+8,3,2,Hex("bcb097"));}
            }
            arsenalStone=Texture(n,n,p);arsenalStone.name="Original clustered Arsenal rubble stone";return arsenalStone;
        }
        public static Texture2D ArsenalPink()
        {
            if(arsenalPink)return arsenalPink;const int n=64;var p=new Color32[n*n];for(int i=0;i<p.Length;i++)p[i]=Hex("c79487");
            // Large quiet limewash patches, with three restrained chipped areas per tile.
            Box(p,n,n,4,8,22,14,Hex("c99788"));Box(p,n,n,28,30,29,17,Hex("c28e83"));Box(p,n,n,0,52,18,9,Hex("ca9889"));
            foreach(var a in new[]{new Vector2Int(8,30),new Vector2Int(42,8),new Vector2Int(52,54)}){Box(p,n,n,a.x,a.y,5,2,Hex("ad7f72"));Box(p,n,n,a.x+2,a.y+2,7,2,Hex("bc8c7b"));}
            arsenalPink=Texture(n,n,p);arsenalPink.name="Original clustered Arsenal pink limewash";return arsenalPink;
        }
    }
    public static partial class WorldBuilder
    {
        static Material ArsenalStone=>Mat("Arsenal original rubble stone",Color.white,PixelArt.ArsenalStone());
        static Material ArsenalPink=>Mat("Arsenal original pink limewash",Color.white,PixelArt.ArsenalPink());
        static void ArsenalWindow(float x,float y,float width,float height,bool slit=false)
        {
            Cube("Arsenal deep window stone reveal",new Vector3(x,y,.30f),new Vector3(width+.3f,height+.3f,.32f),C2Stone,false);
            Cube("Arsenal window dark opening",new Vector3(x,y,.48f),new Vector3(width,height,.06f),C2Dark,false);
            if(!slit){
                for(int s=-1;s<=1;s++)Cube("Arsenal simple iron window bars",new Vector3(x+s*width*.3f,y,.53f),new Vector3(.06f,height,.06f),C2Dark,false);
                Cube("Arsenal worn window sill",new Vector3(x,y-height/2-.14f,.47f),new Vector3(width+.45f,.15f,.48f),C2Stone,false);
            }
        }
        static GameObject ArsenalMesh(string name,List<Vector3> v,List<int> t,List<Vector2> uv,Material mat)
        {
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);
            // Separate triangle vertices keep opposite faces from cancelling each other's normals.
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uvs=new List<Vector2>();var indices=new List<int>();
            for(int i=0;i<t.Count;i+=3){var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];var normal=Vector3.Cross(b-a,c-a);if(normal.sqrMagnitude<.00000001f)continue;normal.Normalize();for(int j=0;j<3;j++){indices.Add(vertices.Count);vertices.Add(v[t[i+j]]);normals.Add(normal);uvs.Add(uv[t[i+j]]);}}
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uvs);mesh.SetNormals(normals);mesh.RecalculateBounds();g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;return g;
        }
        static void ArsenalRoof(GeoBuilding b,Vector3 center,Quaternion rotation,float[] local)
        {
            float min=local.Where((_,i)=>i%2==0).Min(),max=local.Where((_,i)=>i%2==0).Max(),middle=(min+max)/2,half=(max-min)/2;
            float Height(float x){float k=Mathf.Abs(x-middle)/half;return 9.2f+(k<.58f?Mathf.Lerp(6.6f,4.7f,k/.58f):Mathf.Lerp(4.7f,0,(k-.58f)/.42f));}
            var cuts=new[]{min-.01f,middle-half*.58f,middle,middle+half*.58f,max+.01f};var vs=new List<Vector3>();var ts=new List<int>();var uv=new List<Vector2>();
            List<Vector2> Clip(List<Vector2> input,float x,bool left)
            {
                var output=new List<Vector2>();for(int i=0;i<input.Count;i++){var a=input[i];var c=input[(i+1)%input.Count];bool inside=left?a.x>=x:a.x<=x,other=left?c.x>=x:c.x<=x;if(inside)output.Add(a);if(inside!=other)output.Add(Vector2.Lerp(a,c,(x-a.x)/(c.x-a.x)));}return output;
            }
            void Polygon(List<Vector2> poly)
            {
                int offset=vs.Count;foreach(var p in poly){vs.Add(new Vector3(p.x,Height(p.x),p.y));uv.Add(new Vector2(p.x,p.y)*.75f);}for(int j=1;j+1<poly.Count;j++){bool upward=Vector3.Cross(vs[offset+j]-vs[offset],vs[offset+j+1]-vs[offset]).y>=0;ts.Add(offset);ts.Add(offset+(upward?j:j+1));ts.Add(offset+(upward?j+1:j));}
            }
            var coords=b.roofVertices;for(int i=0;i<b.roofTriangles.Length;i+=3){
                var tri=new List<Vector2>();for(int j=0;j<3;j++){int id=b.roofTriangles[i+j]*2;var v=Quaternion.Inverse(rotation)*(new Vector3(coords[id],0,coords[id+1])-center);tri.Add(new Vector2(v.x,v.z));}
                // Split the existing triangulation at each roof fold. Concave source rings remain intact.
                for(int strip=0;strip+1<cuts.Length;strip++){var poly=Clip(Clip(tri,cuts[strip],true),cuts[strip+1],false);if(poly.Count>=3)Polygon(poly);}
            }
            var roof=ArsenalMesh("Arsenal source-ring folded terracotta roof",vs,ts,uv,Mat("Arsenal original terracotta tiles",PixelArt.Hex("d4a082"),PixelArt.Painted(4)));
            // Gable infill follows every source edge, including the irregular southern remnant.
            vs=new();ts=new();uv=new();
            for(int i=0;i<local.Length;i+=2){int j=(i+2)%local.Length;var a=new Vector2(local[i],local[i+1]);var c=new Vector2(local[j],local[j+1]);var fractions=new List<float>{0,1};if(Mathf.Abs(a.x-c.x)>.001f)foreach(float cut in cuts){float f=(cut-a.x)/(c.x-a.x);if(f>0&&f<1)fractions.Add(f);}fractions.Sort();
                for(int k=1;k<fractions.Count;k++){var p=Vector2.Lerp(a,c,fractions[k-1]);var q=Vector2.Lerp(a,c,fractions[k]);int n=vs.Count;vs.AddRange(new[]{new Vector3(p.x,9.15f,p.y),new Vector3(q.x,9.15f,q.y),new Vector3(q.x,Height(q.x),q.y),new Vector3(p.x,Height(p.x),p.y)});uv.AddRange(new[]{new Vector2(0,0),new Vector2((q-p).magnitude/3,0),new Vector2((q-p).magnitude/3,(Height(q.x)-9.15f)/3),new Vector2(0,(Height(p.x)-9.15f)/3)});ts.AddRange(new[]{n,n+1,n+2,n,n+2,n+3,n+2,n+1,n,n+3,n+2,n});}
            }
            ArsenalMesh("Arsenal raised end gables",vs,ts,uv,ArsenalPink);
            float z0=local.Where((_,i)=>i%2==1).Min(),z1=local.Where((_,i)=>i%2==1).Max();
            for(int i=0;i<6;i++){float x=middle+half*.72f,z=Mathf.Lerp(z0+7,z1-7,i/5f);C2Group("Arsenal timber dormer "+i,new Vector3(x,Height(x)-.35f,z),()=>{
                Cube("Arsenal dormer timber cheek",new Vector3(0,.6f,0),new Vector3(1.6f,1.2f,1.1f),C2Wood,false);Cube("Arsenal dormer dark window",new Vector3(0,.63f,.58f),new Vector3(1.0f,.6f,.06f),C2Dark,false);
                Cube("Arsenal dormer center mullion",new Vector3(0,.63f,.64f),new Vector3(.12f,.65f,.1f),C2Wood,false);var hood=Cube("Arsenal dormer tiled hood",new Vector3(0,1.3f,0),new Vector3(2,.16f,1.6f),Mat("Arsenal original terracotta tiles",PixelArt.Hex("d4a082"),PixelArt.Painted(4)),false);hood.transform.localRotation=Quaternion.Euler(-12,0,0);
            },90);}
            var part=root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=new Vector3(middle,12.5f,(z0+z1)/2);trigger.size=new Vector3(max-min+2,7,z1-z0+2);
        }
        static void ArsenalMuseumApproach()
        {
            C2Group("Arsenal fading museum door stonework",Vector3.zero,()=>{
            Cube("Arsenal museum deep portal shadow",new Vector3(0,3.1f,.32f),new Vector3(2.1f,3.5f,.22f),C2Dark,false);
            foreach(int s in new[]{-1,1})Cube("Arsenal museum portal stone jamb",new Vector3(s*1.2f,2.8f,.48f),new Vector3(.35f,2.8f,.65f),C2Stone,false);
            C2Arch(new Vector3(0,1.4f,.48f),1.2f,2.6f,.35f,root,C2Stone);
            Cube("Arsenal museum timber doors",new Vector3(0,2.8f,.51f),new Vector3(1.95f,2.7f,.12f),C2Wood,false);
            Cube("Arsenal original museum plaque",new Vector3(2.15f,2.35f,.43f),new Vector3(.8f,.75f,.12f),C2Brass,false);
            });
            // The real approach rises to the museum. This is an original, accessible game interpretation.
            var v=new List<Vector3>{new(-1.15f,1.4f,.5f),new(1.15f,1.4f,.5f),new(1.15f,0,6.5f),new(-1.15f,0,6.5f)};
            var g=ArsenalMesh("Arsenal museum sloping stone approach",v,new List<int>{0,1,2,0,2,3,2,1,0,3,2,0},new List<Vector2>{new(0,0),new(1,0),new(1,3),new(0,3)},ArsenalStone);var walkMesh=new Mesh{name="Arsenal upward-facing walkable ramp"};walkMesh.SetVertices(v);walkMesh.SetTriangles(new[]{0,2,1,0,3,2},0);walkMesh.RecalculateNormals();walkMesh.RecalculateBounds();g.AddComponent<MeshCollider>().sharedMesh=walkMesh;var surface=g.AddComponent<StreetWalkSurface>();surface.halfWidth=1.15f;surface.near=.5f;surface.far=6.5f;surface.rise=1.4f;
            foreach(int s in new[]{-1,1}){Limb("Arsenal approach handrail",new Vector3(s*1.2f,2.4f,.5f),new Vector3(s*1.2f,1,6.5f),.08f,C2Dark,root);for(int i=0;i<5;i++){float z=.5f+i*1.5f,y=Mathf.Lerp(1.4f,0,i/4f);Cube("Arsenal approach rail upright",new Vector3(s*1.2f,y+.5f,z),new Vector3(.09f,1,.09f),C2Dark,false);}}
        }
        static void C2ArsenalRemnant(GeoBuilding building)
        {
            C2Group("Authored turners tower remnant OSM way/987794107",Vector3.zero,()=>{
                RingWalls(building.points,3.6f,ArsenalStone,root,false);
                // Retain the source ring as a low defensive remnant, rather than inventing a complete tower.
                for(int i=0;i<building.points.Length;i+=2){int j=(i+2)%building.points.Length;var a=new Vector3(building.points[i],0,building.points[i+1]);var b=new Vector3(building.points[j],0,building.points[j+1]);var d=b-a;float length=d.magnitude;var q=Quaternion.LookRotation(new Vector3(-d.z,0,d.x));
                    for(float t=.35f;t<length;t+=.72f){var p=a+d*(t/length)+Vector3.up*(3.65f+((int)(t/.72f)%3==0?.12f:0));var coping=Cube("Arsenal remnant irregular stone coping",p,new Vector3(.65f,.28f,.65f),ArsenalStone,false);coping.transform.rotation=q;}
                }
            });
        }
        static void C2ArsenalExterior(GeoBuilding b)
        {
            var center=new Vector3(b.points.Where((_,i)=>i%2==0).Average(),0,b.points.Where((_,i)=>i%2==1).Average());
            var axis=new Vector3(b.points[16]-b.points[14],0,b.points[17]-b.points[15]).normalized;var rotation=Quaternion.LookRotation(axis);var local=new float[b.points.Length];
            for(int i=0;i<local.Length;i+=2){var v=Quaternion.Inverse(rotation)*(new Vector3(b.points[i],0,b.points[i+1])-center);local[i]=v.x;local[i+1]=v.z;}
            var landmark=C2Group("Authored Arsenal OSM way/41265856",center,()=>{
                RingWalls(local,9.2f,ArsenalStone,root,false);var walls=root.GetComponentsInChildren<OcclusionPart>();var faces=new Transform[local.Length/2];float signed=0;for(int i=0;i<local.Length;i+=2){int j=(i+2)%local.Length;signed+=local[i]*local[j+1]-local[j]*local[i+1];}
                for(int i=0;i<local.Length/2;i++){
                    int edge=i,j=(i+1)*2%local.Length;var a=new Vector3(local[i*2],0,local[i*2+1]);var c=new Vector3(local[j],0,local[j+1]);var d=c-a;var n=new Vector3(d.z,0,-d.x).normalized*Mathf.Sign(signed);float len=d.magnitude;var q=Quaternion.LookRotation(n);
                    var face=C2Group("Arsenal authored wall edge "+i,(a+c)/2,()=>{
                        if(edge!=0)Cube("plaster wall",new Vector3(0,5.6f,.25f),new Vector3(len,7.2f,.12f),ArsenalPink,false);
                        Cube("Arsenal battered stone base coping",new Vector3(0,2.05f,.28f),new Vector3(len,.2f,.62f),ArsenalStone,false);
                        Cube("Arsenal broad timber eave",new Vector3(0,9.12f,.55f),new Vector3(len+.2f,.22f,1.1f),C2Wood,false);
                        for(float x=-len/2+.7f;x<len/2;x+=1.5f){Cube("Arsenal visible timber rafter end",new Vector3(x,8.87f,.48f),new Vector3(.18f,.42f,1.05f),C2Wood,false);}
                        if(edge==7){for(int w=0;w<14;w++){float x=Mathf.Lerp(-len/2+2.1f,len/2-2.1f,w/13f);ArsenalWindow(x,1.15f,.16f,.58f,true);ArsenalWindow(x,3.0f,.65f,.95f);if(w!=7)ArsenalWindow(x,7.05f,.65f,1.2f);else C2Group("Arsenal original upper loading bay",new Vector3(x,0,0),()=>{
                            Cube("Arsenal loading bay shadow",new Vector3(0,7.15f,.32f),new Vector3(1.8f,2.0f,.2f),C2Dark,false);Cube("Arsenal upper loading shutters",new Vector3(0,7.15f,.47f),new Vector3(1.55f,1.8f,.12f),C2Wood,false);
                            foreach(int s in new[]{-1,1})Limb("Arsenal shutter diagonal brace",new Vector3(s*.65f,6.4f,.6f),new Vector3(0,7.8f,.6f),.12f,C2Wood,root);
                            Cube("Arsenal historic timber hoist beam",new Vector3(0,8.8f,1.0f),new Vector3(.3f,.3f,2.0f),C2Wood,false);Limb("Arsenal hoist diagonal timber support",new Vector3(0,7.9f,.4f),new Vector3(0,8.8f,1.8f),.2f,C2Wood,root);
                        });}}
                        else if(edge==0){for(int w=0;w<6;w++)ArsenalWindow(Mathf.Lerp(-len/2+3,len/2-3,w/5f),5.9f,.22f,.85f,true);}
                        else if(len>4&&edge!=ChapterTwoMap.Place("LV_ARSENAL").edge){ArsenalWindow(0,6.3f,.55f,1.0f);}
                        foreach(int s in new[]{-1,1})for(int band=2;band<9;band++)Cube("Arsenal sparse corner stone quoins",new Vector3(s*(len/2-.2f),band+.2f,.35f),new Vector3(.4f,.45f,.25f),C2Stone,false);
                    },q.eulerAngles.y);
                    faces[i]=face;var owner=face.gameObject.AddComponent<OcclusionPart>();walls[i].sharedOwner=owner;walls[i].transform.SetParent(face,true);
                }
                C2Group("Arsenal independent fading roof",Vector3.zero,()=>ArsenalRoof(b,center,rotation,local));
                var place=ChapterTwoMap.Place("LV_ARSENAL");var p=Quaternion.Inverse(rotation)*(place.Wall-center);var doorQ=Quaternion.Inverse(rotation)*Quaternion.Euler(0,place.yaw,0);
                var portal=C2Group("Arsenal north museum portal",p,ArsenalMuseumApproach,doorQ.eulerAngles.y);
                portal.Find("Arsenal fading museum door stonework").SetParent(faces[place.edge],true);
            },rotation.eulerAngles.y);
            var location=ChapterTwoMap.Place("LV_ARSENAL");var front=Quaternion.Euler(0,location.yaw,0);var inspect=C2Inspect("map.arsenal.frontage","LV_ARSENAL","Міський арсенал","Оборонна споруда на Підвальній, 5: кам’яний низ, рожеве тинькування та стрімкий черепичний дах. Музейний вхід — з північного боку. Ігрова виставкова кімната має вигадане планування.",location.Wall+front*new Vector3(-4,0,7),2.8f);inspect.GetComponent<MapInspection>().viewTarget=landmark;inspect.GetComponent<MapInspection>().viewYawOffset=90;
            var east=C2Inspect("map.arsenal.masonry","LV_ARSENAL","Арсенал · камінь і тиньк","Східна стіна має вузькі прорізи, потужний кам’яний цоколь і дерев’яні звиси над рожевим тиньком. Географічне положення взято з OSM; матеріали намальовано для гри.",new Vector3(285,0,-67),2.8f);east.GetComponent<MapInspection>().viewTarget=landmark;east.GetComponent<MapInspection>().viewYawOffset=90;
        }
    }
}
