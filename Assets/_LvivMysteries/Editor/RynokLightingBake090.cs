using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor.Build;
using UnityEngine;

namespace LvivMysteries.Editor
{
    // Precompute exactly the existing fixed diffuse light, only where every
    // triangle has a constant normal. Curved statues retain per-pixel lighting.
    // This does not generate lightmaps or alter the authored geometry/AO.
    public static class RynokLightingBake090
    {
        [Serializable] sealed class Profile
        {
            public string colorSpace,lightingSourceSha256;
            public Vector4 mainLightPosition,mainLightColor;
            public Vector4[] shaderSH;public Color[] axisAmbient;
        }
        static Profile profile;
        static Color Ambient(Vector3 n)
        {
            var a=new Vector4(n.x,n.y,n.z,1);var b=new Vector4(n.x*n.y,n.y*n.z,n.z*n.z,n.z*n.x);float c=n.x*n.x-n.y*n.y;var sh=profile.shaderSH;
            return new Color(Mathf.Max(0,Vector4.Dot(sh[0],a)+Vector4.Dot(sh[3],b)+sh[6].x*c),Mathf.Max(0,Vector4.Dot(sh[1],a)+Vector4.Dot(sh[4],b)+sh[6].y*c),Mathf.Max(0,Vector4.Dot(sh[2],a)+Vector4.Dot(sh[5],b)+sh[6].z*c),1);
        }
        static bool Flat(Mesh mesh)
        {
            if(!mesh||mesh.subMeshCount!=1||mesh.normals.Length!=mesh.vertexCount)return false;
            var n=mesh.normals;var t=mesh.triangles;
            for(int i=0;i<t.Length;i+=3)if((n[t[i]]-n[t[i+1]]).sqrMagnitude>.00000001f||(n[t[i]]-n[t[i+2]]).sqrMagnitude>.00000001f)return false;
            return true;
        }
        static Mesh BakeMesh(Mesh source,Matrix4x4 transform,bool ao)
        {
            if(!source)return null;var result=UnityEngine.Object.Instantiate(source);result.name=source.name+" · static afternoon light";
            var normals=source.normals;var colors=source.colors;var normalMatrix=transform.inverse.transpose;
            if(!ao||colors.Length!=normals.Length){colors=new Color[normals.Length];for(int i=0;i<colors.Length;i++)colors[i]=Color.white;}
            var sun=profile.mainLightColor;Vector3 direction=profile.mainLightPosition;
            for(int i=0;i<normals.Length;i++)
            {
                var n=normalMatrix.MultiplyVector(normals[i]).normalized;var light=Ambient(n);float lambert=Mathf.Clamp01(Vector3.Dot(n,direction));
                light.r+=sun.x*lambert;light.g+=sun.y*lambert;light.b+=sun.z*lambert;colors[i]*=light;
            }
            result.SetColors(colors);return result;
        }
        public static void Apply(Transform world)
        {
            profile=JsonUtility.FromJson<Profile>(Resources.Load<TextAsset>("RynokArt/AfternoonLighting").text);
            var source=File.ReadAllText("Assets/_LvivMysteries/Scripts/GameRoot.cs");int start=source.IndexOf("        void BuildLighting()",StringComparison.Ordinal),end=source.IndexOf("        static Sprite GetSprite",StringComparison.Ordinal);
            string hash=BitConverter.ToString(SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(source.Substring(start,end-start)))).Replace("-","").ToLowerInvariant();
            if(hash!=profile.lightingSourceSha256||profile.colorSpace!="Linear"||QualitySettings.activeColorSpace!=ColorSpace.Linear)throw new BuildFailedException("Re-capture Rynok's fixed lighting before preparation");
            var axes=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            for(int i=0;i<axes.Length;i++){var actual=Ambient(axes[i]);var expected=profile.axisAmbient[i];if(Mathf.Max(Mathf.Abs(actual.r-expected.r),Mathf.Abs(actual.g-expected.g),Mathf.Abs(actual.b-expected.b))>.00001f)throw new BuildFailedException("Static-light SH reconstruction differs from rendered probe");}
            var materials=new Dictionary<Material,Material>();int baked=0,curved=0;
            foreach(var filter in world.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();if(!renderer||renderer.sharedMaterials.Length!=1)continue;
                var material=renderer.sharedMaterial;if(!material||material.shader.name!="Lviv Mysteries/Painted Architecture")continue;
                var lod=filter.GetComponent<FacadeLod>();
                if(!Flat(filter.sharedMesh)||(lod&&lod.overview&&!Flat(lod.overview))){curved++;continue;}
                bool ao=material.GetFloat("_RynokVertexColors")>.5f;var matrix=filter.transform.localToWorldMatrix;
                filter.sharedMesh=BakeMesh(filter.sharedMesh,matrix,ao);if(lod&&lod.overview)lod.overview=BakeMesh(lod.overview,matrix,ao);
                if(!materials.TryGetValue(material,out var lit))
                {
                    lit=new Material(material){name=material.name+" · static afternoon light"};lit.SetFloat("_RynokVertexColors",1);lit.SetFloat("_RynokBakedLight",1);lit.EnableKeyword("RYNOK_BAKED_LIGHT");materials.Add(material,lit);
                }
                renderer.sharedMaterial=lit;baked++;
            }
            if(baked<100)throw new BuildFailedException("Unexpectedly few flat Rynok meshes baked");
            Debug.Log($"LVIV_RYNOK_STATIC_LIGHT flat_renderers={baked} curved_retained={curved} materials={materials.Count} source={hash}");
        }
    }
}
