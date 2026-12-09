using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;
namespace LvivMysteries.Editor
{
    // Reproducible equivalent of the measured ZIP_STORED packaging experiment.
    public sealed class PreparedMeshPackaging:IPostGenerateGradleAndroidProject
    {
        public int callbackOrder=>20;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string folder=EnvironmentPreparation.Folder+"/MeshPools";if(!Directory.Exists(folder))return;
            var guids=Directory.GetFiles(folder,"*.asset").Select(AssetDatabase.AssetPathToGUID).OrderBy(g=>g,StringComparer.Ordinal).ToArray();
            if(guids.Length==0||guids.Any(g=>!Regex.IsMatch(g,"^[a-f0-9]{32}$")))throw new BuildFailedException("Prepared mesh packaging GUID list invalid");
            const string token=" + unityStreamingAssets.tokenize(', ')";
            var files=new[]{Path.Combine(path,"build.gradle"),Path.Combine(Directory.GetParent(path).FullName,"launcher/build.gradle")};
            foreach(var file in files)
            {
                string source=File.ReadAllText(file);source=Regex.Replace(source,@" \+ \['[a-f0-9]{32}'(?:,'[a-f0-9]{32}')*\] // LVIV_MESH_POOL_STORAGE","");
                if(Regex.Matches(source,Regex.Escape(token)).Count!=1)throw new BuildFailedException("Unity Android noCompress integration changed: "+file);
                source=source.Replace(token,token+" + ["+string.Join(",",guids.Select(g=>"'"+g+"'"))+"] // LVIV_MESH_POOL_STORAGE");File.WriteAllText(file,source);
            }
            const string output="Builds/QA/camera-upgrade-v070/cam07a";Directory.CreateDirectory(output);File.WriteAllLines(output+"/stored-mesh-guids.txt",guids);
            Debug.Log("LVIV_ANDROID_MESH_POOLS_STORED count="+guids.Length);
        }
    }
}
