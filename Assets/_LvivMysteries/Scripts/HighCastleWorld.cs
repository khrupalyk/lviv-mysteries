using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static Texture2D hillGrass,hillPath,ruinMasonry,hillLitter;static Sprite autumnCrown,hillPanorama;
        public static Texture2D HillGrass()
        {
            if(hillGrass)return hillGrass;const int n=128;var p=new Color32[n*n];string[] colors={"7d8054","83865a","8a8c60","787c51"};
            for(int i=0;i<p.Length;i++)p[i]=Hex("80845a");
            foreach(var patch in new[]{new Vector2Int(18,25),new Vector2Int(72,56),new Vector2Int(38,101),new Vector2Int(110,94)}){
                Box(p,n,n,patch.x,patch.y,13,5,Hex("85895e"));Box(p,n,n,patch.x+3,patch.y-3,8,10,Hex("85895e"));Box(p,n,n,patch.x+8,patch.y+3,9,4,Hex("7d8257"));
            }
            hillGrass=Texture(n,n,p);hillGrass.name="Original broad clustered park grass";return hillGrass;
        }
        public static Texture2D HillPath()
        {
            if(hillPath)return hillPath;const int n=64;var p=new Color32[n*n];for(int i=0;i<p.Length;i++)p[i]=Hex("ad9d7f");
            foreach(var q in new[]{new Vector2Int(5,10),new Vector2Int(35,26),new Vector2Int(17,49),new Vector2Int(48,52)}){Box(p,n,n,q.x,q.y,9,5,Hex("91866e"));Box(p,n,n,q.x+1,q.y+3,7,2,Hex("bfb18e"));}
            hillPath=Texture(n,n,p);hillPath.name="Original quiet park path stones";return hillPath;
        }
        public static Texture2D HillLitter()
        {
            if(hillLitter)return hillLitter;const int w=32,h=16;var pixels=new Color32[w*h];for(int i=0;i<pixels.Length;i++)pixels[i]=Hex("80845a");
            foreach(var p in new[]{new Vector2Int(2,4),new Vector2Int(14,2),new Vector2Int(7,11),new Vector2Int(24,9),new Vector2Int(19,6)}){Box(pixels,w,h,p.x,p.y,3,2,Hex("a18a50"));Box(pixels,w,h,p.x+1,p.y+1,2,1,Hex("b39a5b"));}
            hillLitter=Texture(w,h,pixels);hillLitter.name="Original broad autumn leaf clusters";return hillLitter;
        }
        public static Texture2D RuinMasonry()
        {
            if(ruinMasonry)return ruinMasonry;ruinMasonry=SampleArchitecture("ChapterTwo/highcastle-masonry-v1",new Rect(0,0,1,1),64,32);ruinMasonry.wrapMode=TextureWrapMode.Repeat;return ruinMasonry;
        }
        public static Sprite AutumnCrown()
        {
            if(autumnCrown)return autumnCrown;var t=SampleArchitecture("ChapterTwo/highcastle-canopy-v1",new Rect(0,0,1,1),192,160,true);autumnCrown=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,24);return autumnCrown;
        }
        public static Sprite HillPanorama()
        {
            if(hillPanorama)return hillPanorama;var t=SampleArchitecture("ChapterTwo/highcastle-panorama-v1",new Rect(0,0,1,1),1024,512);hillPanorama=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,10.24f);return hillPanorama;
        }
    }
    public static partial class WorldBuilder
    {
        static Material HillStone=>Mat("HighCastle original weathered limestone",PixelArt.Hex("c3b48e"),PixelArt.CarvedLimestone());
        static GameObject HillMesh(string name,List<Vector3> vertices,List<int> triangles,List<Vector2> uv,Material material,bool collision)
        {
            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65500?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=material;if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;
        }
        static void HillTerrain(GeoWorld geo)
        {
            var b=geo.bounds;int nx=Mathf.CeilToInt((b[1]-b[0])/3),nz=Mathf.CeilToInt((b[3]-b[2])/3);var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
                float px=Mathf.Lerp(b[0],b[1],(float)x/nx),pz=Mathf.Lerp(b[2],b[3],(float)z/nz);float y=HighCastleMap.Height(px,pz);
                v.Add(new Vector3(px,y,pz));uv.Add(new Vector2(px,pz)*.10f);
            }
            var forest=new List<int>();var covers=(geo.groundCovers??Array.Empty<GeoGroundCover>()).Where(c=>c.kind=="wood").Select(c=>(cover:c,minX:c.points.Where((_,i)=>i%2==0).Min(),maxX:c.points.Where((_,i)=>i%2==0).Max(),minZ:c.points.Where((_,i)=>i%2==1).Min(),maxZ:c.points.Where((_,i)=>i%2==1).Max())).ToArray();
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){int i=z*(nx+1)+x;float px=(v[i].x+v[i+nx+2].x)*.5f,pz=(v[i].z+v[i+nx+2].z)*.5f;bool wooded=covers.Any(c=>px>=c.minX&&px<=c.maxX&&pz>=c.minZ&&pz<=c.maxZ&&C2Inside(px,pz,c.cover.points));(wooded?forest:t).AddRange(new[]{i,i+nx+1,i+1,i+1,i+nx+1,i+nx+2});}
            var terrain=HillMesh("HighCastle authored relief over source XZ geography",v,t,uv,Mat("HighCastle autumn ground",Color.white,PixelArt.HillGrass()),false);var mesh=terrain.GetComponent<MeshFilter>().sharedMesh;mesh.subMeshCount=2;mesh.SetTriangles(forest,1);terrain.GetComponent<MeshRenderer>().sharedMaterials=new[]{Mat("HighCastle autumn ground",Color.white,PixelArt.HillGrass()),Mat("HighCastle source woodland floor",new Color(.83f,.86f,.79f),PixelArt.HillGrass())};terrain.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        static void HillRoad(float[] points,float width,string name,Material material,bool collision,float heightOffset=.035f)
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();float along=0;
            for(int i=0;i<points.Length-2;i+=2){
                var a=new Vector3(points[i],0,points[i+1]);var b=new Vector3(points[i+2],0,points[i+3]);float length=(b-a).magnitude;if(length<.02f)continue;var side=Vector3.Cross(Vector3.up,(b-a).normalized)*width/2;int pieces=Mathf.Max(1,Mathf.CeilToInt(length/2));
                for(int piece=0;piece<pieces;piece++){
                    var p=Vector3.Lerp(a,b,(float)piece/pieces);var q=Vector3.Lerp(a,b,(float)(piece+1)/pieces);float py=HighCastleMap.Height(p.x,p.z)+heightOffset,qy=HighCastleMap.Height(q.x,q.z)+heightOffset;int n=v.Count;
                    foreach(var r in new[]{p-side,q-side,q+side,p+side})v.Add(new Vector3(r.x,(v.Count-n==0||v.Count-n==3)?py:qy,r.z));
                    uv.AddRange(new[]{new Vector2(0,along*.3f),new Vector2(0,(along+length/pieces)*.3f),new Vector2(width*.3f,(along+length/pieces)*.3f),new Vector2(width*.3f,along*.3f)});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});along+=length/pieces;
                }
            }HillMesh(name,v,t,uv,material,collision);
        }
        static float HillRoadDistance(Vector3 p,GeoWorld geo)
        {
            float best=float.MaxValue;
            foreach(var road in geo.roads)for(int i=0;i<road.points.Length-2;i+=2){var a=new Vector2(road.points[i],road.points[i+1]);var b=new Vector2(road.points[i+2],road.points[i+3]);var d=b-a;float u=Mathf.Clamp01(Vector2.Dot(new Vector2(p.x,p.z)-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));best=Mathf.Min(best,Vector2.Distance(new Vector2(p.x,p.z),a+d*u)-road.width*.5f);}return best;
        }
        static void HillTree(Vector3 p,int seed,float scale)
        {
            int child=root.childCount;C2Tree(p,seed,scale,false,true);var tree=root.GetChild(child);var crown=tree.GetComponentsInChildren<SpriteRenderer>().First(r=>r.name=="Painted linden canopy");
            if(seed%4!=0){crown.sprite=PixelArt.AutumnCrown();crown.flipX=seed%2==0;crown.color=seed%3==0?new Color(.9f,.78f,.67f):Color.white;}
        }
        static void HillFoliage(GeoWorld geo)
        {
            var planted=new List<Vector3>();var peak=HighCastleMap.Details.peak.Position;
            bool Plant(Vector3 p,int seed,float scale){if(C2Inside(p.x,p.z,HighCastleMap.Details.ruinPoints)||!C2Clear(p,1.2f)||HillRoadDistance(p,geo)<2.1f||HighCastleMap.Nearest(p.x,p.z).distance<4||Vector2.Distance(new Vector2(p.x,p.z),new Vector2(peak.x,peak.z))<15||planted.Any(a=>Vector3.Distance(a,p)<5))return false;p.y=HighCastleMap.Height(p.x,p.z);planted.Add(p);HillTree(p,seed,scale);return true;}
            int serial=0;foreach(var anchor in geo.treeAnchors??Array.Empty<SvobodyTree>())Plant(new Vector3(anchor.x,0,anchor.z),serial++,.94f);
            var route=HighCastleMap.Details.route;float end=route[^1].distance;
            for(float at=350;at<end-12;at+=10){var p=HighCastleMap.At(at);var direction=(HighCastleMap.At(Mathf.Min(at+1,end))-p);direction.y=0;var side=Vector3.Cross(Vector3.up,direction.normalized);
                foreach(int sign in new[]{-1,1}){float offset=5.6f+(serial%4)*1.3f;var q=p+side*sign*offset;Plant(q,serial++,.83f+(serial%4)*.08f);}
            }
            // A second planted layer gives the woodland depth while preserving the
            // exact imported paths and keeping the lookout silhouette clear.
            for(float at=330;at<end-25;at+=17){var p=HighCastleMap.At(at);var d=HighCastleMap.At(at+1)-p;d.y=0;var side=Vector3.Cross(Vector3.up,d.normalized);foreach(int sign in new[]{-1,1}){var q=p+side*sign*(15+serial%9);Plant(q,serial++,.9f+(serial%4)*.08f);}}
            var leaves=Mat("HighCastle original quiet autumn verges",Color.white,PixelArt.HillLitter());
            for(float at=340;at<end-15;at+=24){var p=HighCastleMap.At(at);var d=HighCastleMap.At(at+2)-p;d.y=0;d.Normalize();var side=Vector3.Cross(Vector3.up,d);foreach(int sign in new[]{-1,1}){var q=p+side*sign*3.2f;if(HillRoadDistance(q,geo)<.5f)continue;var a=q-d*2.5f;var b=q+d*2.5f;HillRoad(new[]{a.x,a.z,b.x,b.z},1.2f,"HighCastle sparse autumn leaf verge",leaves,false,.045f);}}
            Debug.Log("HIGH_CASTLE_TREES "+planted.Count+" original crowns; source trees plus authored route-edge foliage, clear walking paths");
        }
        static void HillStairs()
        {
            var points=HighCastleMap.Details.route;var rail=Mat("HighCastle warm timber rail",PixelArt.Hex("68503a"),PixelArt.CarvedWalnut());
            for(int i=0;i<points.Length-1;i++){
                var a=points[i];var b=points[i+1];if(a.kind!="steps")continue;var midpoint=(a.Position+b.Position)*.5f;var peak=HighCastleMap.Details.peak.Position;if(Vector2.Distance(new Vector2(midpoint.x,midpoint.z),new Vector2(peak.x,peak.z))<10)continue;var delta=b.Position-a.Position;var flat=new Vector3(delta.x,0,delta.z);float length=flat.magnitude;if(length<.1f)continue;var side=Vector3.Cross(Vector3.up,flat.normalized);var rotation=Quaternion.LookRotation(flat);int count=Mathf.Max(1,Mathf.CeilToInt(length/1.2f));
                int first=i,last=i+1;while(first>0&&points[first-1].kind=="steps")first--;while(last<points.Length-1&&points[last].kind=="steps")last++;
                // Leave open turning aprons at both ends of each continuous stair
                // flight. Side walls must not cut across an adjoining footway.
                float railStart=points[first].distance+1.8f,railEnd=points[last].distance-1.8f;
                for(int j=0;j<count;j++){
                    var p=Vector3.Lerp(a.Position,b.Position,(j+.5f)/count);p.y=HighCastleMap.Height(p.x,p.z);var step=Cube("HighCastle broad worn stone tread",p+Vector3.up*.11f,new Vector3(3.8f,.18f,length/count+.05f),HillStone,false);step.transform.rotation=rotation;
                    float at=Mathf.Lerp(a.distance,b.distance,(j+.5f)/count);if(at<railStart||at>railEnd)continue;
                    foreach(int sign in new[]{-1,1}){var q=p+side*sign*2.1f;var wall=Cube("HighCastle low retaining stone block",q+Vector3.up*.25f,new Vector3(.45f,1f,length/count+.03f),HillStone,true);wall.transform.rotation=rotation;if(j%3==0){Cube("HighCastle robust timber rail post",q+Vector3.up*.85f,new Vector3(.16f,1.2f,.16f),rail,false);}}
                }
                float start=Mathf.Max(a.distance,railStart),end=Mathf.Min(b.distance,railEnd);if(end<=start)continue;
                foreach(int sign in new[]{-1,1}){var p=Vector3.Lerp(a.Position,b.Position,Mathf.InverseLerp(a.distance,b.distance,start))+side*sign*2.1f;var q=Vector3.Lerp(a.Position,b.Position,Mathf.InverseLerp(a.distance,b.distance,end))+side*sign*2.1f;p.y=HighCastleMap.Height(p.x,p.z)+1.15f;q.y=HighCastleMap.Height(q.x,q.z)+1.15f;Limb("HighCastle continuous readable handrail",p,q,.14f,rail,root);}
            }
        }
        static void HillWaymark(HillPoint mark,int index)
        {
            var p=mark.Position;var trail=HighCastleMap.Nearest(p.x,p.z);var route=HighCastleMap.Details.route;var a=route[trail.segment];var b=route[trail.segment+1];var dir=(b.Position-a.Position);dir.y=0;var side=Vector3.Cross(Vector3.up,dir.normalized);p+=side*4.4f;p.y=HighCastleMap.Height(p.x,p.z);
            C2Group("HighCastle original resting corner "+index,p,()=>{C2StreetBench(Vector3.zero,index%2==0?45:225);C2Wayfinding(new Vector3(2.3f,0,.7f));foreach(int sign in new[]{-1,1})Carved("HighCastle broad mossy verge stone",new Vector3(sign*1.8f,.25f,-1.3f),new Vector3(1.1f,.5f,.7f),HillStone,root);});
            var inspect=p-side*.8f;inspect.y=HighCastleMap.Ground(inspect.x,inspect.z);C2Inspect("map.highcastle.route."+index,HighCastleMap.Location,"Стежка до огляду","Кам’яні сходи ведуть угору. Лавки, поручні та деталі цієї ігрової стежки стилізовані. Панораму можна оглянути на вершині.",inspect,2.8f);
        }
        static void HillRubbleUV(GameObject block)
        {
            var filter=block.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var uv=mesh.uv;var normals=mesh.normals;var scale=block.transform.localScale;
            // A material tile represents8x4metres on every face; segment width does
            // not squeeze a whole detailed wall painting into each small block.
            var primitive=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if(primitive&&primitive.uv.Length==uv.Length)uv=primitive.uv;
            else {for(int i=0;i<uv.Length;i++){var n=normals[i];var old=Mathf.Abs(n.y)>.9f?new Vector2(scale.x/3,scale.z/3):Mathf.Abs(n.x)>.9f?new Vector2(scale.z/3,scale.y/3):new Vector2(scale.x/3,scale.y/3);if(block.name=="stone masonry")uv[i]=new Vector2(uv[i].x/old.x,uv[i].y/old.y);}}
            for(int i=0;i<uv.Length;i++){var n=normals[i];var tile=Mathf.Abs(n.y)>.9f?new Vector2(scale.x/8,scale.z/4):Mathf.Abs(n.x)>.9f?new Vector2(scale.z/8,scale.y/4):new Vector2(scale.x/8,scale.y/4);uv[i]=Vector2.Scale(uv[i],tile);}mesh.uv=uv;filter.sharedMesh=mesh;
        }
        static void HillRuin()
        {
            var p=HighCastleMap.Details.ruinPoints;float baseY=HighCastleMap.Height(514,651);
            var rubble=Mat("HighCastle original rough limestone and sparse brick",Color.white,PixelArt.RuinMasonry());
            C2Group("HighCastle low surviving-wall interpretation way987799314",Vector3.up*baseY,()=>{
                RingWalls(p,1.3f,rubble,root,false);foreach(var wall in root.GetComponentsInChildren<MeshFilter>())if(wall.name=="stone masonry")HillRubbleUV(wall.gameObject);
                // Broken masonry follows the long surviving northern face; no gateway,
                // towers or reconstructed castle. Lower rubble fills the thick footprint.
                var cap=HighCastleMap.Details;var vertices=new List<Vector3>();var uv=new List<Vector2>();
                for(int i=0;i<cap.ruinVertices.Length;i+=2){float x=cap.ruinVertices[i],z=cap.ruinVertices[i+1];vertices.Add(new Vector3(x,1.3f,z));uv.Add(new Vector2(x/8,z/4));}
                HillMesh("HighCastle lower rubble cap",vertices,new List<int>(cap.ruinTriangles),uv,rubble,false);
                for(int edge=0;edge<2;edge++){
                    var a=new Vector3(p[edge*2],0,p[edge*2+1]);var b=new Vector3(p[(edge+1)*2],0,p[(edge+1)*2+1]);var delta=b-a;var normal=Vector3.Cross(Vector3.up,delta).normalized;int count=Mathf.CeilToInt(delta.magnitude/1.6f);
                    for(int i=0;i<count;i++){
                        var q=Vector3.Lerp(a,b,(i+.5f)/count)-normal*.75f;float height=2.2f+Mathf.Sin(i*.73f+edge)*.32f+Mathf.Sin(i*1.9f)*.13f;
                        var block=Cube("HighCastle broken rough stone mass",q+Vector3.up*(1.3f+height/2),new Vector3(delta.magnitude/count+.03f,height,2.8f),rubble,true);block.transform.rotation=Quaternion.LookRotation(normal);HillRubbleUV(block);
                        if(i%4==1)Carved("HighCastle sparse original moss pocket",q+normal*1.48f+Vector3.up*1.7f,new Vector3(.7f,.5f,.14f),Mat("HighCastle muted moss",PixelArt.Hex("69704c")),root);
                    }
                }
                for(int i=0;i<11;i++){var q=Vector3.Lerp(new Vector3(p[12],0,p[13]),new Vector3(p[6],0,p[7]),(i+.5f)/11);Carved("HighCastle broad fallen rubble block",q+new Vector3(0,.35f,-1),new Vector3(.9f+(i%3)*.3f,.7f,1.1f),rubble,root);}
            }).gameObject.AddComponent<OcclusionPart>();
            var near=HighCastleMap.At(HighCastleMap.Nearest(514,651).along);C2Inspect("map.highcastle.ruin",HighCastleMap.Location,"Фрагмент замкового муру","На горі зберігся фрагмент давнього оборонного муру. Камінь і цегла нагадують про укріплення, від яких походить назва місця. Висоти та вигляд кладки у грі стилізовані за джерелами.",near,3.2f);
        }
        static void HillLookout()
        {
            var previous=root;var landmark=new GameObject("HighCastle authored lookout architecture").transform;landmark.SetParent(root,false);root=landmark;
            var peak=HighCastleMap.Details.peak.Position;var route=HighCastleMap.Details.route;var last=route.Reverse().First(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(peak.x,peak.z))>8).Position;float entryAngle=Mathf.Atan2(last.z-peak.z,last.x-peak.x);var stone=HillStone;
            var v=new List<Vector3>{peak+Vector3.up*.16f};var uv=new List<Vector2>{new(.5f,.5f)};var triangles=new List<int>();
            for(int i=0;i<=40;i++){float angle=i*Mathf.PI*2/40;v.Add(peak+new Vector3(Mathf.Cos(angle)*8,.16f,Mathf.Sin(angle)*8));uv.Add(new Vector2(Mathf.Cos(angle)*2+.5f,Mathf.Sin(angle)*2+.5f));if(i>0)triangles.AddRange(new[]{0,i+1,i});}
            HillMesh("HighCastle original flat viewing terrace",v,triangles,uv,Mat("HighCastle pale terrace setts",PixelArt.Hex("d7c6a4"),PixelArt.Paving()),true);
            var rail=Mat("HighCastle dark lookout rail",PixelArt.Hex("4b463f"));
            for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32,b=(i+1)*Mathf.PI*2/32;if(Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,entryAngle*Mathf.Rad2Deg))<31)continue;var p=peak+new Vector3(Mathf.Cos(a)*7.65f,0,Mathf.Sin(a)*7.65f);var q=peak+new Vector3(Mathf.Cos(b)*7.65f,0,Mathf.Sin(b)*7.65f);Cube("HighCastle substantial lookout post",p+Vector3.up*.6f,new Vector3(.18f,1.2f,.18f),rail,true);Limb("HighCastle continuous lookout coping",p+Vector3.up*1.1f,q+Vector3.up*1.1f,.15f,rail,root);Limb("HighCastle lower lookout rail",p+Vector3.up*.4f,q+Vector3.up*.4f,.1f,rail,root);}
            Limb("HighCastle source peak flagpole node285906072",peak,peak+Vector3.up*7,.14f,rail,root);
            foreach(int half in new[]{0,1})Cube("HighCastle original blue-yellow cloth",peak+new Vector3(1.3f,6.5f-half*.65f,0),new Vector3(2.5f,.65f,.035f),Mat(half==0?"HighCastle flag blue":"HighCastle flag yellow",PixelArt.Hex(half==0?"367daf":"dfbd4c")),false);
            C2StreetBench(peak+new Vector3(-2,0,-1.8f),0);C2StreetBench(peak+new Vector3(2,0,-1.8f),0);
            var board=peak+new Vector3(-2,0,2);C2Group("HighCastle original history board",board,()=>{Cube("HighCastle history stand",new Vector3(0,1.15f,0),new Vector3(2.2f,2.3f,.2f),C2Wood,true);Cube("HighCastle original illustrated history page",new Vector3(0,1.35f,-.15f),new Vector3(1.75f,1.6f,.05f),Mat("HighCastle history paper",PixelArt.Paper),false);var points=HighCastleMap.Details.route;float minX=points.Min(p=>p.x),maxX=points.Max(p=>p.x),minZ=points.Min(p=>p.z),maxZ=points.Max(p=>p.z);
                for(int i=0;i<points.Length-1;i++){Vector3 Map(HillPoint p)=>new Vector3(Mathf.InverseLerp(minX,maxX,p.x)*1.4f-.7f,.7f+Mathf.InverseLerp(minZ,maxZ,p.z)*1.25f,-.2f);Limb("HighCastle original etched trail diagram",Map(points[i]),Map(points[i+1]),.035f,C2Dark,root);}
                foreach(int side in new[]{-1,1})Cube("HighCastle inset map frame",new Vector3(side*.94f,1.35f,-.18f),new Vector3(.12f,1.9f,.15f),C2Wood,false);},45);
            C2Inspect("map.highcastle.history",HighCastleMap.Location,"Гора й оглядовий насип","Парк має нижню та верхню тераси. Оглядовий насип почали споруджувати у 1869 році. Сучасний краєвид та оригінальна ігрова ілюстрація — окремі способи роздивитися місто.",board+new Vector3(-1,0,-1),2.5f);
            var view=C2Inspect("map.highcastle.panorama",HighCastleMap.Location,"Мальована панорама","Оригінальна мальована панорама Львова: Ратуша, дахи й церковні силуети. Це художня композиція для гри. Оглянь її, а тоді повернися до стежки.",peak+new Vector3(3,0,3),2.5f).GetComponent<MapInspection>();view.viewTarget=landmark;view.illustration=PixelArt.HillPanorama();view.viewButtonTitle="ОГЛЯНУТИ ПАНОРАМУ";
            var overview=C2Inspect("map.highcastle.lookout",HighCastleMap.Location,"Оглядовий майданчик","Звідси відкривається простір над містом. Стежки й оглядовий майданчик у грі стилізовані за географічними джерелами.",peak+new Vector3(0,0,-4),2.6f).GetComponent<MapInspection>();overview.viewTarget=landmark;overview.viewYawOffset=25;
            root=previous;
        }
        static void C2HighCastleWorld()
        {
            var geo=ChapterTwoMap.Geography(HighCastleMap.Scene);activeGeography=geo;paving=PixelArt.Paving();HillTerrain(geo);
            foreach(var road in geo.roads)HillRoad(road.points,road.width,"HighCastle source path "+road.id,road.width>=4?Mat("HighCastle source paved streets",Color.white,PixelArt.Paving()):Mat("HighCastle source earth paths",Color.white,PixelArt.HillPath()),false);
            var route=HighCastleMap.Details.route;HillRoad(route.SelectMany(p=>new[]{p.x,p.z}).ToArray(),3.8f,"HighCastle continuous principal walk surface",Mat("HighCastle principal path",Color.white,PixelArt.HillPath()),true,.12f);
            for(int i=0;i<geo.buildings.Length;i++){
                var b=geo.buildings[i];float x=0,z=0;for(int j=0;j<b.points.Length;j+=2){x+=b.points[j];z+=b.points[j+1];}x/=b.points.Length/2;z/=b.points.Length/2;int style=i;
                C2Group("HighCastle source building placement "+b.id,Vector3.up*HighCastleMap.Height(x,z),()=>CreateBuilding(b,style));
            }
            HillStairs();HillFoliage(geo);for(int i=0;i<HighCastleMap.Details.waymarks.Length;i++)HillWaymark(HighCastleMap.Details.waymarks[i],i);HillRuin();HillLookout();C2CastleMissions();
            var gate=HighCastleMap.Details.townGate.Position;gate.y=HighCastleMap.Ground(gate.x,gate.z);Portal("ch2.highcastle.return",ActionKind.DoorOut,"Повернутися до Старого міста",gate,"OldTown","ch2.highcastle.return",4);C2Wayfinding(gate+Vector3.right*3);
        }
    }
}
