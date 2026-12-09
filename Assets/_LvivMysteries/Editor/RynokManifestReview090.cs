using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class RynokManifestReview090
    {
        const string Key="LvivRynok090FullManifest";const string Folder="Builds/QA/rynok-v090/authored-manifest";
        static RynokManifestReview090(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))EditorApplication.delayCall+=Check;};}
        public static void Run(){Directory.CreateDirectory(Folder);SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;}
        [Serializable] sealed class Item{public string id,sha256;public int meshes,vertices,indices;}
        [Serializable] sealed class Result{public string inputHash;public bool pass,pixel8Accessed;public Item[] items;}
        static Item Hash(string id,Transform target)
        {
            var record=new Item{id=id};using var stream=new MemoryStream();using var writer=new BinaryWriter(stream);
            void V(Vector3 v){writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);}void C(Color c){writer.Write(c.r);writer.Write(c.g);writer.Write(c.b);writer.Write(c.a);}
            foreach(var filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<MeshRenderer>();if(!renderer||!filter.sharedMesh)continue;var mesh=filter.sharedMesh;record.meshes++;record.vertices+=mesh.vertexCount;
                writer.Write(filter.name);for(int i=0;i<16;i++)writer.Write(filter.transform.localToWorldMatrix[i]);writer.Write(mesh.vertexCount);
                foreach(var v in mesh.vertices)V(v);foreach(var v in mesh.normals)V(v);foreach(var uv in mesh.uv){writer.Write(uv.x);writer.Write(uv.y);}foreach(var c in mesh.colors)C(c);
                writer.Write(mesh.subMeshCount);for(int sub=0;sub<mesh.subMeshCount;sub++){var indices=mesh.GetIndices(sub);record.indices+=indices.Length;writer.Write(indices.Length);foreach(int index in indices)writer.Write(index);}
                foreach(var material in renderer.sharedMaterials){writer.Write(material.name);writer.Write(material.shader.name);if(material.HasProperty("_BaseColor"))C(material.GetColor("_BaseColor"));writer.Write(material.mainTexture?material.mainTexture.name:"");}
            }
            writer.Flush();record.sha256=BitConverter.ToString(SHA256.Create().ComputeHash(stream.ToArray())).Replace("-","").ToLowerInvariant();return record;
        }
        static void Check()
        {
            try
            {
                GameState.TestDirectory=Path.GetFullPath(Folder+"/isolated-saves");GameState.Current=new SaveData();var world=new GameObject("Rynok authored manifest").transform;EnvironmentConstruction.Build(world,SceneKind.OldTown,true);
                var objects=world.GetComponentsInChildren<Transform>();var results=RynokArtCatalog.Manifest.buildings.Where(b=>b.enabled).Select(b=>Hash(b.osmId,b.osmId=="relation/3578153"?world.GetComponentInChildren<TownHallLandmark>().transform:objects.Single(t=>t.name=="OSM building "+b.osmId))).ToList();
                foreach(var name in new[]{"fountain.diana","fountain.neptune","fountain.adonis","fountain.amphitrite"})results.Add(Hash(name,objects.Single(t=>t.name==name&&t.GetComponentsInChildren<MeshFilter>().Length>0)));
                if(results.Count!=48||results.Any(r=>r.meshes==0))throw new Exception("Missing authored landmark meshes");
                File.WriteAllText(Folder+"/result.json",JsonUtility.ToJson(new Result{pass=true,inputHash=EnvironmentPreparation.InputHash(),items=results.ToArray()},true));SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }
            catch(Exception error){File.WriteAllText(Folder+"/failure.txt",error.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
