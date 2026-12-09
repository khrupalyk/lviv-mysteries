using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class ArtPreviewBuild
    {
        public static void PrepareMissionBuild()
        {
            PlayerSettings.bundleVersion="0.6.0";PlayerSettings.Android.bundleVersionCode=9;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;LvivBuild.SetProductionCatalog();AssetDatabase.SaveAssets();System.IO.Directory.CreateDirectory("Builds/QA/mission-final-audit-13");System.IO.File.WriteAllLines("Builds/QA/mission-final-audit-13/scene-manifest.txt",LvivBuild.ProductionPaths());
        }
        public static void Android()
        {
            PrepareMissionBuild();FinalGuidanceChecks.RunAll();WesternChecks.ValidateExisting();PalaceChecks.Validate();BookForumChecks.Validate();HighCastleChecks.Validate();FolkMuseumChecks.Validate();StryiskyiParkChecks.Validate();LychakivArchiveChecks.Validate();LvivBuild.SetProductionCatalog();
            // Resources retention keeps the runtime-created lantern emission variant in Android.
            const string materialPath="Assets/_LvivMysteries/Resources/ArtEmissive.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!m){m=new Material(Resources.Load<Material>("WorldLit"));m.name="ArtEmissive";AssetDatabase.CreateAsset(m,materialPath);}
            m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(.55f,.31f,.11f));EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();
            PlayerSettings.bundleVersion="0.6.0";PlayerSettings.Android.bundleVersionCode=9;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new Exception("Android target unavailable");
            var path=Path.GetFullPath(Environment.GetEnvironmentVariable("LVIV_ART_APK")??"Builds/LvivMysteries-v0.6.0-mission-preview-13-dev.apk");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});
            Debug.Log("ART_ANDROID_BUILD "+report.summary.result+" "+path);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Art preview Android build failed");
        }
    }
}
