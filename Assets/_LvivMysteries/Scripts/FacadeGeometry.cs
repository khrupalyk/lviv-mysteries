using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    // Paired static representations; no Update, player, interaction or persistence logic.

    public static partial class WorldBuilder
    {
        sealed class FacadeGeometry:IDisposable
        {
            sealed class Data
            {
                public bool useColors;
                public readonly List<Vector3> vertices=new(),normals=new();public readonly List<Vector2> uv=new();public readonly List<int> triangles=new();public readonly List<Color> colors=new();
                public void Append(Vector3[] v,Vector3[] n,Vector2[] u,int[] t,Matrix4x4 matrix,float ambient=1)
                {int offset=vertices.Count;var normalMatrix=matrix.inverse.transpose;for(int i=0;i<v.Length;i++){vertices.Add(matrix.MultiplyPoint3x4(v[i]));normals.Add(normalMatrix.MultiplyVector(n[i]).normalized);uv.Add(u[i]);float shade=ambient*(n[i].y<-.5f?.75f:1);if(useColors)colors.Add(new Color(shade,shade,shade,1));}foreach(int index in t)triangles.Add(offset+index);}
                public Mesh Make(string name){if(vertices.Count==0)return null;var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);if(useColors)mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;}
            }
            sealed class Pair {public readonly Data walk=new(),overview=new();}
            static Vector3[] cubeVertices,cubeNormals;static Vector2[] cubeUV;static int[] cubeTriangles;
            static readonly Vector3[] quadVertices={new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0)};
            static readonly Vector3[] quadNormals={Vector3.forward,Vector3.forward,Vector3.forward,Vector3.forward};
            static readonly Vector2[] quadUV={Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            static readonly int[] panelTriangles={0,2,1,0,3,2,0,1,2,0,2,3},overviewTriangles={0,1,2,0,2,3,2,1,0,3,2,0};
            readonly Transform owner;readonly Dictionary<(Material material,bool protectedDetail),Pair> groups=new();
#if UNITY_EDITOR
            readonly bool legacy=Environment.GetEnvironmentVariable("LVIV_REVIEW_LEGACY_MESH")=="1";
#endif
            public FacadeGeometry(Transform section)
            {
                owner=section;
                if(cubeVertices!=null)return;
                var probe=GameObject.CreatePrimitive(PrimitiveType.Cube);probe.SetActive(false);var mesh=probe.GetComponent<MeshFilter>().sharedMesh;cubeVertices=mesh.vertices;cubeNormals=mesh.normals;cubeUV=mesh.uv;cubeTriangles=mesh.triangles;UnityEngine.Object.Destroy(probe);
            }
            Pair For(Material material,string name)
            {
                bool authored=material.HasProperty("_RynokVertexColors");
                bool protect=authored&&(name.Contains("entrance")||name.Contains("portal")||name.Contains("original coffee"));
                var key=(material,protect);
                if(!groups.TryGetValue(key,out var pair)){groups[key]=pair=new Pair();pair.walk.useColors=pair.overview.useColors=authored&&material.GetFloat("_RynokVertexColors")>.5f;}return pair;
            }
            Matrix4x4 Matrix(Vector3 position,Quaternion rotation,Vector3 scale)=>owner.worldToLocalMatrix*Matrix4x4.TRS(position,rotation,scale);
            public void Box(string name,Vector3 position,Vector3 scale,Material material,Quaternion rotation=default,float ambient=1)
            {
                // Quaternion's == compares angular similarity, so a zero quaternion
                // is not equal to itself. Optional rotations need a component check.
                if(rotation.Equals(default(Quaternion)))rotation=Quaternion.identity;
#if UNITY_EDITOR
                if(legacy){var g=Cube(name,position,scale,material,false,owner);g.transform.rotation=rotation;return;}
#endif
                var matrix=Matrix(position,rotation,scale);var pair=For(material,name);var uv=cubeUV;
                if(material.mainTexture&&(name=="plaster wall"||name=="stone masonry"||name=="painted rusticated ground storey"||name.StartsWith("OSM road"))){uv=(Vector2[])cubeUV.Clone();for(int i=0;i<uv.Length;i++){var n=cubeNormals[i];var repeat=Mathf.Abs(n.y)>.9f?new Vector2(scale.x/3,scale.z/3):Mathf.Abs(n.x)>.9f?new Vector2(scale.z/3,scale.y/3):new Vector2(scale.x/3,scale.y/3);uv[i]=Vector2.Scale(uv[i],repeat);}}
                pair.walk.Append(cubeVertices,cubeNormals,uv,cubeTriangles,matrix,ambient);
                if(!OverviewBatch.KeepDetail(name))return;
                if(name.Contains("window")||name=="blue glass")pair.overview.Append(quadVertices,quadNormals,quadUV,overviewTriangles,matrix,ambient);else pair.overview.Append(cubeVertices,cubeNormals,uv,cubeTriangles,matrix,ambient);
            }
            public void Panel(string name,Vector3 position,Quaternion rotation,Vector2 size,Texture2D texture)
            {
#if UNITY_EDITOR
                if(legacy){PaintedPanel(name,position,rotation,size,texture,owner);return;}
#endif
                var material=Mat("painted facade "+texture.name,Color.white,texture);if(material.HasProperty("_SpecColor"))material.SetColor("_SpecColor",Color.black);
                var matrix=Matrix(position,rotation,new Vector3(size.x,size.y,1));var pair=For(material,name);pair.walk.Append(quadVertices,quadNormals,quadUV,panelTriangles,matrix);
                if(OverviewBatch.KeepDetail(name))pair.overview.Append(quadVertices,quadNormals,quadUV,name.Contains("window")?overviewTriangles:panelTriangles,matrix);
            }
            public void Dispose()
            {
                foreach(var entry in groups){var walk=entry.Value.walk.Make("Direct facade "+entry.Key.material.name+(entry.Key.protectedDetail?" protected entrance":""));if(!walk)continue;var g=new GameObject(walk.name,typeof(MeshFilter),typeof(MeshRenderer),typeof(FacadeLod));g.transform.SetParent(owner,false);g.GetComponent<MeshFilter>().sharedMesh=walk;g.GetComponent<MeshRenderer>().sharedMaterial=entry.Key.material;g.GetComponent<FacadeLod>().overview=entry.Value.overview.Make("Facade overview "+entry.Key.material.name);if(entry.Key.protectedDetail)g.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;}
            }
        }
    }
}
