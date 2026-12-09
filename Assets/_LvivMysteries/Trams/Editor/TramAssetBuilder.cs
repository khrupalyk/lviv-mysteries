using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using TMPro;
using LvivMysteries.Trams;
namespace LvivMysteries.Editor
{
    // Authored production geometry is separate from the replaceable supplied demo.
    public static class TramAssetBuilder
    {
        const string Folder="Assets/_LvivMysteries/Resources/Trams";
        static Material paint,lamp;static List<string> meshPaths=new();
        sealed class Shape
        {
            readonly List<Vector3> vertices=new(),normals=new();readonly List<Vector2> uv=new();readonly List<int> triangles=new();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tile)
            {
                int k=vertices.Count;var n=Vector3.Cross(b-a,c-a).normalized;vertices.AddRange(new[]{a,b,c,d});for(int i=0;i<4;i++)normals.Add(n);
                float x=tile%4*.25f+.003f,y=(3-tile/4)*.25f+.003f;uv.AddRange(new[]{new Vector2(x,y),new Vector2(x,y+.244f),new Vector2(x+.244f,y+.244f),new Vector2(x+.244f,y)});triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Box(Vector3 p,Vector3 size,int tile,Quaternion q=default)
            {
                if(q==default)q=Quaternion.identity;var h=size*.5f;Vector3 V(float x,float y,float z)=>p+q*new Vector3(x*h.x,y*h.y,z*h.z);
                Quad(V(-1,-1,-1),V(-1,1,-1),V(1,1,-1),V(1,-1,-1),tile);Quad(V(1,-1,1),V(1,1,1),V(-1,1,1),V(-1,-1,1),tile);
                Quad(V(-1,-1,1),V(-1,1,1),V(-1,1,-1),V(-1,-1,-1),tile);Quad(V(1,-1,-1),V(1,1,-1),V(1,1,1),V(1,-1,1),tile);
                Quad(V(-1,1,-1),V(-1,1,1),V(1,1,1),V(1,1,-1),tile);Quad(V(-1,-1,1),V(-1,-1,-1),V(1,-1,-1),V(1,-1,1),tile);
            }
            public void Rod(Vector3 a,Vector3 b,float radius,int tile)=>Box((a+b)*.5f,new Vector3(radius,radius,Vector3.Distance(a,b)),tile,Quaternion.LookRotation(b-a));
            public void Nose(float bottom,float top,int tile,bool leading)
            {
                float sign=leading?1:-1;float[] zs={3.45f,3.85f,4.2f},widths={1.09f,1.01f,.86f};
                for(int i=0;i<2;i++){float z0=zs[i]*sign,z1=zs[i+1]*sign;foreach(int side in new[]{-1,1}){var a=new Vector3(side*widths[i],bottom,z0);var b=new Vector3(side*widths[i],top,z0);var c=new Vector3(side*widths[i+1],top,z1);var d=new Vector3(side*widths[i+1],bottom,z1);if(side*sign>0)Quad(a,b,c,d,tile);else Quad(d,c,b,a,tile);}Quad(new Vector3(-widths[i],top,z0),new Vector3(-widths[i+1],top,z1),new Vector3(widths[i+1],top,z1),new Vector3(widths[i],top,z0),tile);}
                Box(new Vector3(0,(bottom+top)/2,sign*4.2f),new Vector3(1.72f,top-bottom,.025f),tile);
            }
            public Mesh Save(string name)
            {
                var mesh=new Mesh{name=name,indexFormat=vertices.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();string path=Folder+"/Meshes/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);meshPaths.Add(path);return mesh;
            }
        }
        static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material mat)
        {var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;return g;}
        static void BodyCollider(GameObject g,Vector3 center,Vector3 size)
        {g.layer=10;var c=g.AddComponent<BoxCollider>();c.center=center;c.size=size;var rb=g.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.None;}
        static Material Material(string name,Color color,bool emissive=false)
        {
            string path=Folder+"/"+name+".mat";var value=AssetDatabase.LoadAssetAtPath<Material>(path);if(!value){value=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(value,path);}value.SetColor("_BaseColor",color);value.SetFloat("_Smoothness",0);if(!emissive)value.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/tram-atlas-v1.png"));else{value.EnableKeyword("_EMISSION");value.SetColor("_EmissionColor",color*1.4f);}EditorUtility.SetDirty(value);return value;
        }
        static Shape Body(bool leading,int service=1)
        {
            var s=new Shape();s.Box(new Vector3(0,1.18f,-.35f*(leading?1:-1)),new Vector3(2.18f,1.1f,7.7f),0);s.Nose(.63f,1.73f,0,leading);
            s.Box(new Vector3(0,2.37f,-.35f*(leading?1:-1)),new Vector3(2.10f,1.28f,7.7f),1);s.Nose(1.73f,3.01f,1,leading);
            s.Box(new Vector3(0,3.1f,0),new Vector3(2.04f,.2f,8.18f),2);s.Box(new Vector3(0,.62f,0),new Vector3(1.95f,.16f,8.2f),6);
            foreach(int side in new[]{-1,1})
            {
                s.Box(new Vector3(side*1.096f,1.78f,0),new Vector3(.035f,.105f,8.08f),15);
                for(int i=0;i<5;i++)
                {
                    float z=-3.1f+i*1.48f;if(side==1&&(Mathf.Abs(z+2.8f)<.8f||Mathf.Abs(z-2.1f)<.8f))continue;
                    s.Box(new Vector3(side*1.062f,2.42f,z),new Vector3(.035f,.87f,1.29f),14);s.Box(new Vector3(side*1.084f,2.43f,z),new Vector3(.028f,.76f,1.17f),3);
                    // Opaque painted seat-back silhouettes sit behind the raised frame;
                    // this suggests an interior without transparent glass or an enterable car.
                    foreach(float seat in new[]{-.28f,.28f})s.Box(new Vector3(side*1.105f,2.17f,z+seat),new Vector3(.008f,.20f,.23f),4);
                    s.Box(new Vector3(side*1.105f,2.43f,z),new Vector3(.025f,.78f,.035f),1);s.Box(new Vector3(side*1.103f,2.03f,z),new Vector3(.03f,.045f,1.29f),15);
                }
                s.Box(new Vector3(side*1.11f,1.1f,.4f),new Vector3(.025f,.35f,1.05f),9);
                for(int i=0;i<4;i++)s.Box(new Vector3(side*1.114f,.97f+i*.08f,.4f),new Vector3(.025f,.035f,.95f),14);
            }
            foreach(float z in new[]{-2.45f,.05f,2.45f}){s.Box(new Vector3(0,3.28f,z),new Vector3(1.25f,.22f,1.1f),2);s.Box(new Vector3(0,3.405f,z),new Vector3(1.08f,.025f,.86f),9);}
            float end=leading?4.225f:-4.225f;
            s.Box(new Vector3(0,2.39f,end),new Vector3(1.57f,.89f,.03f),14);s.Box(new Vector3(0,2.4f,end+(leading?.018f:-.018f)),new Vector3(1.45f,.77f,.025f),3);s.Box(new Vector3(0,2.4f,end+(leading?.04f:-.04f)),new Vector3(.045f,.8f,.025f),1);
            foreach(int side in new[]{-1,1})s.Rod(new Vector3(side*.05f,2.11f,end+(leading?.05f:-.05f)),new Vector3(side*.46f,2.44f,end+(leading?.05f:-.05f)),.035f,14);
            // Chamfer the windshield's four corners with cream bodywork.
            foreach(int side in new[]{-1,1})foreach(int upper in new[]{-1,1})
            {var corner=new Vector3(side*.785f,2.39f+upper*.445f,end+(leading?.052f:-.052f));var a=corner+Vector3.left*side*.10f;var b=corner+Vector3.down*upper*.10f;if(side*upper*(leading?1:-1)>0)s.Quad(corner,a,b,b,1);else s.Quad(b,a,corner,corner,1);}
            s.Box(new Vector3(0,.77f,end),new Vector3(1.63f,.16f,.18f),6);s.Box(new Vector3(0,.61f,end+(leading?.2f:-.2f)),new Vector3(.42f,.18f,.38f),6);
            if(leading)
            {
                // Five-by-seven painted pixel glyphs on both sides remain readable
                // when the isometric walking view sees little of the cab fascia.
                string[] glyph=service==1?new[]{"00100","01100","00100","00100","00100","00100","01110"}:new[]{"01110","10001","00001","00010","00100","01000","11111"};
                foreach(int side in new[]{-1,1})
                {
                    s.Box(new Vector3(side*1.13f,1.30f,-1.4f),new Vector3(.03f,.92f,.74f),11);
                    for(int row=0;row<7;row++)for(int col=0;col<5;col++)if(glyph[row][col]=='1')s.Box(new Vector3(side*1.15f,1.60f-row*.1f,-1.2f-col*.1f),new Vector3(.018f,.097f,.097f),14);
                }
                s.Box(new Vector3(0,2.99f,4.24f),new Vector3(1.72f,.62f,.03f),11);
                foreach(int side in new[]{-1,1}){s.Rod(new Vector3(side*.63f,3.32f,-.6f),new Vector3(0,4.48f,.1f),.065f,0);s.Rod(new Vector3(0,4.48f,.1f),new Vector3(side*.57f,4.88f,-.2f),.065f,0);}
                s.Box(new Vector3(0,4.9f,-.2f),new Vector3(1.35f,.06f,.1f),6);
            }
            return s;
        }
        static Shape Door()
        {
            var s=new Shape();s.Box(Vector3.zero,new Vector3(.065f,2.17f,.46f),1);s.Box(new Vector3(.041f,.32f,0),new Vector3(.025f,1.04f,.37f),3);s.Box(new Vector3(.045f,-.71f,0),new Vector3(.025f,.54f,.38f),8);s.Box(new Vector3(.05f,0,.205f),new Vector3(.025f,2.1f,.025f),14);s.Box(new Vector3(.07f,-.23f,-.12f),new Vector3(.035f,.06f,.10f),10);return s;
        }
        static Shape Bogie()
        {
            var s=new Shape();s.Box(new Vector3(0,.36f,0),new Vector3(1.38f,.27f,2.15f),6);
            foreach(int side in new[]{-1,1})foreach(float z in new[]{-.72f,.72f})
            {
                for(int i=0;i<12;i++){float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;float x=side*.5375f;var aa=new Vector3(x-.075f,.30f+Mathf.Sin(a)*.274f,z+Mathf.Cos(a)*.274f);var bb=new Vector3(x+.075f,aa.y,aa.z);var cc=new Vector3(x+.075f,.30f+Mathf.Sin(b)*.274f,z+Mathf.Cos(b)*.274f);var dd=new Vector3(x-.075f,cc.y,cc.z);s.Quad(aa,bb,cc,dd,6);}
                s.Box(new Vector3(side*.61f,.3f,z),new Vector3(.035f,.32f,.32f),14);
            }return s;
        }
        static void Rails(TramRouteDefinition route,int index)
        {
            var s=new Shape();int count=Mathf.CeilToInt(route.length/.65f);
            for(int i=0;i<count;i++)
            {
                float d0=route.length*i/count,d1=route.length*(i+1)/count;var a=route.Sample(d0);var b=route.Sample(d1);a.y=b.y=.076f;var ra=Vector3.Cross(Vector3.up,route.Forward(d0));var rb=Vector3.Cross(Vector3.up,route.Forward(d1));
                foreach(int side in new[]{-1,1}){float center=side*.5375f;s.Quad(a+ra*(center-.0375f),b+rb*(center-.0375f),b+rb*(center+.0375f),a+ra*(center+.0375f),6);}
            }
            s.Save("Rail-"+index);
            var wire=new Shape();for(int j=0;j<count;j+=3){var a=route.Sample(route.length*j/count);var b=route.Sample(route.length*Mathf.Min(count,j+3)/count);a.y=b.y=4.95f;wire.Rod(a,b,.035f,14);}wire.Save("Wire-"+index);
        }
        [MenuItem("Tools/Lviv Mysteries/Trams/Prepare production assets and diagnostic demo")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Folder+"/Meshes");Directory.CreateDirectory("Builds/QA/trams-v080/TRAM-00");AssetDatabase.Refresh();meshPaths.Clear();var buildList=EditorBuildSettings.scenes.Select(s=>s.path+":"+s.enabled).ToArray();
            LvivMysteries.Trams.Prototype.Editor.TramDemoBuilder.CreateDemo();if(!buildList.SequenceEqual(EditorBuildSettings.scenes.Select(s=>s.path+":"+s.enabled)))throw new Exception("Prototype changed production scene catalog");
            paint=Material("TramPaint",Color.white);lamp=Material("TramLamp",new Color(1,.74f,.3f),true);
            var setting=AssetDatabase.LoadAssetAtPath<TramTrafficSettings>(Folder+"/TrafficSettings.asset");if(!setting){setting=ScriptableObject.CreateInstance<TramTrafficSettings>();AssetDatabase.CreateAsset(setting,Folder+"/TrafficSettings.asset");}
            var root=new GameObject("Original pixel-painted articulated city tram");var model=root.AddComponent<TramModel>();
            model.front=MeshObject("Cream cab and detailed front body",root.transform,Body(true).Save("KT4-front-v1"),paint).transform;model.rear=MeshObject("Detailed trailing body",root.transform,Body(false).Save("KT4-rear-v1"),paint).transform;
            foreach(var body in new[]{model.front,model.rear})BodyCollider(body.gameObject,new Vector3(0,1.55f,0),new Vector3(2.18f,2.8f,8.4f));
            var accordion=new Shape();for(int i=0;i<9;i++)accordion.Box(new Vector3(0,1.75f,-.36f+i*.09f),new Vector3(i%2==0?1.94f:1.82f,2.34f,.075f),5);model.connector=MeshObject("Flexible accordion",root.transform,accordion.Save("KT4-bellows-v1"),paint).transform;BodyCollider(model.connector.gameObject,new Vector3(0,1.55f,0),new Vector3(1.94f,2.8f,.8f));
            var bogie=Bogie().Save("KT4-bogie-v1");model.frontBogie=MeshObject("Front rail bogie",root.transform,bogie,paint).transform;model.rearBogie=MeshObject("Rear rail bogie",root.transform,bogie,paint).transform;
            var panels=new List<Transform>();var door=Door().Save("KT4-door-leaf-v1");foreach(var body in new[]{model.front,model.rear})foreach(float z in new[]{-2.8f,2.1f})foreach(int side in new[]{-1,1}){var p=MeshObject((body==model.front?"Front":"Rear")+" section · right sliding door · "+(z<0?"rear":"front")+" · "+(side<0?"left leaf":"right leaf"),body,door,paint).transform;p.localPosition=new Vector3(1.112f,1.72f,z+side*.24f);panels.Add(p);}model.doorPanels=panels.ToArray();
            // Headlamps are part of the front renderer as a second shared submesh.
            var lights=new Shape();foreach(int side in new[]{-1,1})lights.Box(new Vector3(side*.61f,1.12f,4.23f),new Vector3(.23f,.22f,.045f),7);var lightmesh=lights.Save("KT4-headlamps-authoring");var frontmesh=model.front.GetComponent<MeshFilter>().sharedMesh;var combined=new Mesh{name="KT4-front-lit-v1"};combined.CombineMeshes(new[]{new CombineInstance{mesh=frontmesh,transform=Matrix4x4.identity},new CombineInstance{mesh=lightmesh,transform=Matrix4x4.identity}},false,true);string litPath=Folder+"/Meshes/KT4-front-lit-v1.asset";var oldLit=AssetDatabase.LoadAssetAtPath<Mesh>(litPath);if(oldLit){EditorUtility.CopySerialized(combined,oldLit);UnityEngine.Object.DestroyImmediate(combined);combined=oldLit;}else AssetDatabase.CreateAsset(combined,litPath);meshPaths.Add(litPath);model.front.GetComponent<MeshFilter>().sharedMesh=combined;model.front.GetComponent<MeshRenderer>().sharedMaterials=new[]{paint,lamp};
            var secondBody=Body(true,2).Save("KT4-front-service2-authoring");var second=new Mesh{name="KT4-front-lit-service2-v1"};second.CombineMeshes(new[]{new CombineInstance{mesh=secondBody,transform=Matrix4x4.identity},new CombineInstance{mesh=lightmesh,transform=Matrix4x4.identity}},false,true);string secondPath=Folder+"/Meshes/KT4-front-lit-service2-v1.asset";var oldSecond=AssetDatabase.LoadAssetAtPath<Mesh>(secondPath);if(oldSecond){EditorUtility.CopySerialized(second,oldSecond);UnityEngine.Object.DestroyImmediate(second);second=oldSecond;}else AssetDatabase.CreateAsset(second,secondPath);meshPaths.Add(secondPath);model.serviceFrontMeshes=new[]{combined,second};
            var sign=new GameObject("Pixel route number and Ukrainian destination",typeof(TextMeshPro));sign.transform.SetParent(model.front,false);sign.transform.localPosition=new Vector3(0,2.99f,4.29f);sign.transform.localRotation=Quaternion.Euler(0,180,0);model.sign=sign.GetComponent<TextMeshPro>();model.sign.font=Resources.Load<TMP_FontAsset>("Fonts/LvivUI");model.sign.fontSharedMaterial=model.sign.font.material;model.sign.fontSize=6.5f;model.sign.color=PixelArt.Ink;model.sign.alignment=TextAlignmentOptions.Center;model.sign.rectTransform.sizeDelta=new Vector2(1.65f,.62f);model.sign.textWrappingMode=TextWrappingModes.NoWrap;model.sign.text="1 <size=28%>ПОГУЛЯНКА</size>";
            var bg=new Shape();bg.Box(new Vector3(0,2.97f,4.23f),new Vector3(1.72f,.48f,.025f),11); // Background already belongs to the nose's cream fascia.
            model.front.localPosition=Vector3.forward*4.6f;model.rear.localPosition=Vector3.back*4.6f;model.frontBogie.localPosition=Vector3.forward*4.6f;model.rearBogie.localPosition=Vector3.back*4.6f;
            int renderers=root.GetComponentsInChildren<MeshRenderer>().Length;if(renderers>14)throw new Exception("Tram renderer budget exceeded: "+renderers);PrefabUtility.SaveAsPrefabAsset(root,Folder+"/KT4Production.prefab");UnityEngine.Object.DestroyImmediate(root);
            var network=TramNetworkCatalog.Load();for(int i=0;i<network.routes.Length;i++)Rails(network.routes[i],i);
            var stop=new Shape();stop.Box(new Vector3(0,1.25f,0),new Vector3(.09f,2.5f,.09f),14);stop.Box(new Vector3(0,2.48f,0),new Vector3(.55f,.6f,.07f),1);stop.Box(new Vector3(0,2.48f,-.04f),new Vector3(.41f,.46f,.02f),0);stop.Save("Mapped-stop-pole-v1");
            AssetDatabase.SaveAssets();File.WriteAllText("Builds/QA/trams-v080/TRAM-00/generation.json",JsonUtility.ToJson(new Result{prototypeCompiled=true,productionScenes=buildList.Length,meshRenderers=renderers,doorGroups=model?model.DoorGroups:4,meshAssets=meshPaths.Distinct().OrderBy(x=>x).ToArray(),productionEnabled=setting.productionEnabled},true));
        }
        [Serializable] sealed class Result {public bool prototypeCompiled,productionEnabled;public int productionScenes,meshRenderers,doorGroups;public string[] meshAssets;}
    }
}
