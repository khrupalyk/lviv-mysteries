using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace LvivMysteries.Editor
{
    // Local offline transport experiment. Resources remains a diagnostic path
    // until exact-build measurements justify replacing its packaged copies.
    public static class PreparedBundlePreparation
    {
        const string Output="Builds/QA/camera-upgrade-v070/cam07a/bundles";
        const string Destination="Assets/StreamingAssets/Exploration";
        const string Name="oldtown.bundle";
        [Serializable] sealed class Manifest{public string sourceHash,unityVersion,platform,sha256;public long bytes;public uint crc;public string[] assets;public bool diagnosticResourceDuplicates;}
        public static void Run()
        {
            EnvironmentPreparation.Validate();Directory.CreateDirectory(Output);Directory.CreateDirectory(Destination);
            var catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(EnvironmentPreparation.Folder+"/OldTown.asset");string sourceHash=catalog.sourceHash;
            var paths=catalog.chunkResources.Select(p=>"Assets/_LvivMysteries/Resources/"+p+".prefab").ToArray();
            var build=BuildPipeline.BuildAssetBundles(Output,new[]{new AssetBundleBuild{assetBundleName=Name,assetNames=paths}},BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.Android);
            if(!build||!File.Exists(Output+"/"+Name))throw new BuildFailedException("Prepared local bundle build failed");
            if(!BuildPipeline.GetCRCForAssetBundle(Output+"/"+Name,out uint crc))throw new BuildFailedException("Prepared bundle CRC unavailable");
            File.Copy(Output+"/"+Name,Destination+"/"+Name,true);AssetDatabase.ImportAsset(Destination+"/"+Name,ImportAssetOptions.ForceSynchronousImport);
            // Bundle building/refresh can unload Editor asset instances.
            catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(EnvironmentPreparation.Folder+"/OldTown.asset");
            if(!catalog||catalog.sourceHash!=sourceHash)throw new BuildFailedException("Prepared catalog changed during bundle build");
            catalog.bundleFile="Exploration/"+Name;catalog.bundleSourceHash=catalog.sourceHash;catalog.bundleAssets=paths.Select(p=>p.ToLowerInvariant()).ToArray();catalog.bundleCrc=crc;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
            var manifest=new Manifest{sourceHash=catalog.sourceHash,unityVersion=Application.unityVersion,platform="Android",sha256=Hash(Destination+"/"+Name),bytes=new FileInfo(Destination+"/"+Name).Length,crc=crc,assets=catalog.bundleAssets,diagnosticResourceDuplicates=true};
            File.WriteAllText(Output+"/manifest.json",JsonUtility.ToJson(manifest,true));Debug.Log($"LVIV_PREPARED_BUNDLE bytes={manifest.bytes} sha256={manifest.sha256} chunks={paths.Length}");
        }
        public static void Validate()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(EnvironmentPreparation.Folder+"/OldTown.asset");
            if(!catalog||!catalog.BundleValid||!File.Exists(Output+"/manifest.json")||!File.Exists(Destination+"/"+Name))throw new BuildFailedException("Prepared local bundle missing/stale");
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Output+"/manifest.json"));
            if(manifest.sourceHash!=catalog.sourceHash||manifest.unityVersion!=Application.unityVersion||manifest.platform!="Android"||manifest.crc!=catalog.bundleCrc||!manifest.assets.SequenceEqual(catalog.bundleAssets)||manifest.sha256!=Hash(Destination+"/"+Name))throw new BuildFailedException("Prepared local bundle manifest mismatch");
        }
        static string Hash(string path){using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
    }
}
