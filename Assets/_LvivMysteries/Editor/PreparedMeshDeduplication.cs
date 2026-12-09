using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
namespace LvivMysteries.Editor
{
    // Exact buffer/layout equality only. No quantization, simplification, changed
    // UVs, changed bounds or mesh-name-based substitutions.
    public static class PreparedMeshDeduplication
    {
        static readonly Dictionary<Mesh,Mesh> resolved=new();static readonly Dictionary<string,Mesh> canonical=new();
        public static int DuplicateMeshes{get;private set;}
        public static void Reset(){resolved.Clear();canonical.Clear();DuplicateMeshes=0;}
        public static Mesh Resolve(Mesh mesh)
        {
            if(resolved.TryGetValue(mesh,out var previous))return previous;
            if(mesh.blendShapeCount!=0||mesh.bindposes.Length!=0){resolved.Add(mesh,mesh);return mesh;}
            string signature=Signature(mesh);
            if(canonical.TryGetValue(signature,out var existing)){resolved.Add(mesh,existing);DuplicateMeshes++;return existing;}
            canonical.Add(signature,mesh);resolved.Add(mesh,mesh);return mesh;
        }
        static string Signature(Mesh mesh)
        {
            using(var hash=SHA256.Create())using(var data=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh))using(var metadata=new MemoryStream())using(var writer=new BinaryWriter(metadata))
            {
                var source=data[0];writer.Write(source.vertexCount);writer.Write(source.vertexBufferCount);writer.Write((int)source.indexFormat);writer.Write(source.subMeshCount);
                var attributes=mesh.GetVertexAttributes();writer.Write(attributes.Length);foreach(var attribute in attributes){writer.Write((int)attribute.attribute);writer.Write((int)attribute.format);writer.Write(attribute.dimension);writer.Write(attribute.stream);}
                Bounds(writer,mesh.bounds);
                for(int i=0;i<source.subMeshCount;i++){var sub=source.GetSubMesh(i);writer.Write(sub.indexStart);writer.Write(sub.indexCount);writer.Write((int)sub.topology);writer.Write(sub.baseVertex);writer.Write(sub.firstVertex);writer.Write(sub.vertexCount);Bounds(writer,sub.bounds);}
                writer.Flush();Append(hash,metadata.ToArray());
                for(int i=0;i<source.vertexBufferCount;i++)Append(hash,source.GetVertexData<byte>(i).ToArray());
                Append(hash,source.GetIndexData<byte>().ToArray());hash.TransformFinalBlock(Array.Empty<byte>(),0,0);return BitConverter.ToString(hash.Hash);
            }
        }
        static void Append(HashAlgorithm hash,byte[] bytes){if(bytes.Length>0)hash.TransformBlock(bytes,0,bytes.Length,bytes,0);}
        static void Bounds(BinaryWriter writer,Bounds value){Vector(writer,value.center);Vector(writer,value.extents);}
        static void Vector(BinaryWriter writer,Vector3 value){writer.Write(value.x);writer.Write(value.y);writer.Write(value.z);}
    }
}
