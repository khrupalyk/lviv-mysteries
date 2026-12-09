using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class EnvironmentPreviewBuild14
    {
        const string Dir="Builds/QA/environment-finish-14";
        public static void Prepare()
        {
            PlayerSettings.bundleVersion="0.6.0";PlayerSettings.Android.bundleVersionCode=9;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;LvivBuild.SetProductionCatalog();AssetDatabase.SaveAssets();Directory.CreateDirectory(Dir);File.WriteAllLines(Dir+"/scene-manifest.txt",LvivBuild.ProductionPaths());
        }
        public static void Android()
        {
            ChapterTwoQuestCatalog.Validate();if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new Exception("Android target unavailable");
            var path=Path.GetFullPath(Environment.GetEnvironmentVariable("LVIV_ART_APK")??"Builds/LvivMysteries-v0.6.0-environment-preview-14-candidate.apk");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});File.WriteAllText(Dir+"/unity-build-result.txt",$"{report.summary.result}\n{path}\nBytes: {report.summary.totalSize}\nTime: {report.summary.totalTime}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Environment14 Android build failed");
        }
    }
}
