using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LvivMysteries
{
    // Reject triangles the locked orthographic view cannot see.
    public static class OverviewGeometry
    {
        public static (int backFaces,int outsideView) RemoveInvisibleTriangles(Mesh mesh,Material material,Vector3 viewDirection,Plane[] envelope)
        {
            if(!mesh||!material||mesh.subMeshCount!=1||mesh.GetTopology(0)!=MeshTopology.Triangles)return default;
            string shader=material.shader.name;
            bool urpLit=shader=="Universal Render Pipeline/Lit"||shader=="Universal Render Pipeline/Simple Lit";
            bool back=shader=="Lviv Mysteries/Painted Architecture"||urpLit&&material.HasProperty("_Cull")&&material.GetFloat("_Cull")==2;
            bool clip=envelope!=null&&(urpLit||shader=="Lviv Mysteries/Painted Architecture"||
                shader=="Lviv Mysteries/Authored Static Shadow"||shader=="Sprites/Default");
            if(!back&&!clip)return default;
            int backFaces=0,outsideView=0;
            var vertices=mesh.vertices;var indices=mesh.triangles;var kept=new List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
                // Retain grazing faces to avoid numerical edge changes.
                if(back&&Vector3.Dot(Vector3.Cross(b-a,c-a),viewDirection)>.000001f){backFaces++;continue;}
                if(clip&&OutsideEnvelope(a,b,c,envelope)){outsideView++;continue;}
                kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);
            }
            if(kept.Count<indices.Length)
            {
                mesh.SetTriangles(kept,0,false);
                Compact(mesh,kept);
            }
            return (backFaces,outsideView);
        }
        static bool OutsideEnvelope(Vector3 a,Vector3 b,Vector3 c,Plane[] envelope)
        {
            // The first four Unity frustum planes are left, right, bottom and top.
            // Keep every triangle that might intersect, including those crossing an edge.
            const float tolerance=.001f;
            for(int i=0;i<4;i++)
            {
                var plane=envelope[i];
                if(plane.GetDistanceToPoint(a)<-tolerance&&plane.GetDistanceToPoint(b)<-tolerance&&
                    plane.GetDistanceToPoint(c)<-tolerance)return true;
            }
            return false;
        }
        static T[] Remap<T>(T[] source,List<int> used)
        {
            if(source.Length==0)return System.Array.Empty<T>();
            var result=new T[used.Count];for(int i=0;i<used.Count;i++)result[i]=source[used[i]];return result;
        }
        static void Compact(Mesh mesh,List<int> indices)
        {
            // Indexed software renderers may still process a broad vertex
            // range. Drop vertices no surviving triangle references, preserving
            // triangle order and every static vertex channel exactly.
            if(mesh.blendShapeCount!=0)return;
            foreach(var attribute in mesh.GetVertexAttributes())if(attribute.attribute>VertexAttribute.TexCoord7)return;
            var used=new List<int>();var map=new int[mesh.vertexCount];for(int i=0;i<map.Length;i++)map[i]=-1;
            var compactIndices=new int[indices.Count];
            for(int i=0;i<indices.Count;i++){int old=indices[i];if(map[old]<0){map[old]=used.Count;used.Add(old);}compactIndices[i]=map[old];}
            if(used.Count==mesh.vertexCount)return;
            var positions=Remap(mesh.vertices,used);var normals=Remap(mesh.normals,used);var tangents=Remap(mesh.tangents,used);
            bool hasColor=mesh.HasVertexAttribute(VertexAttribute.Color),byteColor=hasColor&&mesh.GetVertexAttributeFormat(VertexAttribute.Color)==VertexAttributeFormat.UNorm8;
            var colors=hasColor&&!byteColor?Remap(mesh.colors,used):null;var colors32=byteColor?Remap(mesh.colors32,used):null;
            var uv=new List<Vector4>[8];var dimensions=new int[8];
            for(int channel=0;channel<8;channel++)
            {
                var attribute=(VertexAttribute)((int)VertexAttribute.TexCoord0+channel);if(!mesh.HasVertexAttribute(attribute))continue;
                dimensions[channel]=mesh.GetVertexAttributeDimension(attribute);var source=new List<Vector4>();mesh.GetUVs(channel,source);uv[channel]=new List<Vector4>(used.Count);foreach(int i in used)uv[channel].Add(source[i]);
            }
            var bounds=mesh.bounds;mesh.Clear(false);mesh.indexFormat=used.Count<=65535?IndexFormat.UInt16:IndexFormat.UInt32;mesh.vertices=positions;
            if(normals.Length>0)mesh.normals=normals;if(tangents.Length>0)mesh.tangents=tangents;if(colors!=null)mesh.colors=colors;if(colors32!=null)mesh.colors32=colors32;
            for(int channel=0;channel<8;channel++)if(uv[channel]!=null)
            {
                if(dimensions[channel]==2){var values=new List<Vector2>(used.Count);foreach(var value in uv[channel])values.Add(new Vector2(value.x,value.y));mesh.SetUVs(channel,values);}
                else if(dimensions[channel]==3){var values=new List<Vector3>(used.Count);foreach(var value in uv[channel])values.Add(new Vector3(value.x,value.y,value.z));mesh.SetUVs(channel,values);}
                else mesh.SetUVs(channel,uv[channel]);
            }
            mesh.SetTriangles(compactIndices,0,false);mesh.bounds=bounds;
        }
    }
}
