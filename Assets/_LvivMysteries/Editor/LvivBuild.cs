using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LvivMysteries.Editor
{
    public static class LvivBuild
    {
        const string SceneFolder="Assets/_LvivMysteries/Scenes";
        const string Output="Builds/LvivMysteries-v0.5.0-map-preview-dev.apk";

        [MenuItem("Lviv Mysteries/Generate Playable Scenes")]
        public static void GenerateScenes()
        {
            Directory.CreateDirectory(SceneFolder);
            EnsureWorldMaterial();
            foreach(SceneKind kind in Enum.GetValues(typeof(SceneKind)))
                if(!File.Exists(SceneFolder+"/"+kind+".unity"))MakeScene(kind.ToString(),kind);
            SetProductionCatalog();
            PlayerSettings.companyName="Lviv Mysteries";
            PlayerSettings.productName="Львівські таємниці";
            PlayerSettings.bundleVersion="0.5.0";
            PlayerSettings.Android.bundleVersionCode=8;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.lvivmysteries.quest");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            var title=AssetImporter.GetAtPath("Assets/_LvivMysteries/Resources/title_lviv.png") as TextureImporter;
            if(title!=null)
            {
                title.textureType=TextureImporterType.Default;
                title.filterMode=FilterMode.Point;
                title.mipmapEnabled=false;
                title.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Lviv Mysteries scenes generated.");
        }

        public static string[] ProductionPaths()=>Array.ConvertAll((SceneKind[])Enum.GetValues(typeof(SceneKind)),kind=>SceneFolder+"/"+kind+".unity");
        public static void SetProductionCatalog()
        {
            var paths=ProductionPaths();foreach(var path in paths)if(!File.Exists(path))throw new Exception("Missing production scene: "+path);
            EditorBuildSettings.scenes=Array.ConvertAll(paths,p=>new EditorBuildSettingsScene(p,true));
        }

        static void EnsureWorldMaterial()
        {
            const string path="Assets/_LvivMysteries/Resources/WorldLit.mat";
            var shader=Shader.Find("Universal Render Pipeline/Simple Lit");
            if(shader==null) throw new Exception("URP/Lit shader is unavailable in the Editor");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null) AssetDatabase.CreateAsset(new Material(shader){name="WorldLit"},path);
            else if(mat.shader!=shader){mat.shader=shader;EditorUtility.SetDirty(mat);}
            // Retain the transparent shader variant used by runtime foreground cutaways.
            const string fadePath="Assets/_LvivMysteries/Resources/WorldFade.mat";
            var fade=AssetDatabase.LoadAssetAtPath<Material>(fadePath);
            if(fade==null){fade=new Material(shader){name="WorldFade"};AssetDatabase.CreateAsset(fade,fadePath);}
            fade.shader=shader;fade.SetFloat("_BlendModePreserveSpecular",0);fade.DisableKeyword("_ALPHAPREMULTIPLY_ON");fade.SetFloat("_Surface",1);fade.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);fade.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);fade.SetInt("_SrcBlendAlpha",(int)UnityEngine.Rendering.BlendMode.One);fade.SetInt("_DstBlendAlpha",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);fade.SetInt("_ZWrite",0);fade.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");fade.renderQueue=3000;EditorUtility.SetDirty(fade);
        }

        static void MakeScene(string name,SceneKind kind)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("GameRoot");
            root.AddComponent<GameRoot>().sceneKind=kind;
            EditorSceneManager.SaveScene(scene,SceneFolder+"/"+name+".unity");
        }

        [MenuItem("Lviv Mysteries/Build Android Development APK")]
        public static void GenerateAndBuildAndroid()
        {
            ChapterChecks.Run();ChocolateChecks.Run();ChapterTwoBuild.MapChecks();
            SetProductionCatalog();
            PlayerSettings.bundleVersion="0.5.0";PlayerSettings.Android.bundleVersionCode=8;
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new Exception("Unity does not recognize Android Build Support. Restart the Editor after module installation.");
            string outputPath=Path.GetFullPath(Path.Combine(Application.dataPath,"..",Output));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
                throw new Exception("Could not activate Android build target");
            var options=new BuildPlayerOptions
            {
                scenes=ProductionPaths(),
                locationPathName=outputPath,
                target=BuildTarget.Android,
                options=BuildOptions.Development|BuildOptions.AllowDebugging
            };
            BuildReport report=BuildPipeline.BuildPlayer(options);
            Debug.Log("Android build: "+report.summary.result+" at "+report.summary.outputPath);
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Android build failed: "+report.summary.result);
            if(!File.Exists(outputPath)) throw new Exception("Unity reported success but no APK exists at "+outputPath);
        }
    }
}
