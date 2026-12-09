using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class CameraUpgradeBuild070
    {
        const string Folder="Builds/QA/camera-upgrade-v070";
        public static void PrepareCandidate()
        {
            if(Application.unityVersion!="6000.6.7f1")throw new BuildFailedException("Camera upgrade requires Unity6000.6.7f1");
            if(LvivBuild.ProductionPaths().Length!=27||ChapterTwoMap.Locations.Length!=20||ChapterTwoQuestCatalog.Rules.quests.Length!=25)throw new BuildFailedException("Production catalog changed");
            PlayerSettings.bundleVersion="0.7.0";PlayerSettings.Android.bundleVersionCode=11;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.lvivmysteries.quest");
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.bakeCollisionMeshes=true;
            Directory.CreateDirectory(Folder+"/candidates");File.WriteAllText(Folder+"/candidates/preparation.txt","Candidate settings:0.7.0/code11,ARM64,com.lvivmysteries.quest,collision pre-baking enabled. Saved camera/navigation/prepared release flags remain unchanged. Enable lviv_dev_camera_upgrade only in isolated emulator preferences for QA; lviv_dev_procedural_oldtown chooses the construction reference. No quest grants.\n");
        }
        public static void BuildCandidate()
        {Build("loading");}
        public static void BuildSyncCandidate()
        {Build("sync");}
        public static void BuildPooledCandidate()
        {Build("pooled");}
        public static void BuildCompactCandidate()
        {Build("compact");}
        public static void BuildPrefetchCandidate()
        {Build("prefetch");}
        public static void BuildUploadCandidate()
        {Build("upload");}
        public static void BuildBundleCandidate()
        {Build("bundle");}
        public static void BuildBulkBundleCandidate()
        {Build("bulk-bundle");}
        public static void BuildBudgetBundleCandidate()
        {Build("budget-bundle");}
        public static void BuildStaticBufferCandidate()
        {
            // Derived transport prototype retained in QA output, excluded from
            // this Resources-only candidate to avoid packaging duplicate art.
            const string bundle="Assets/StreamingAssets/Exploration/oldtown.bundle";
            if(File.Exists(bundle))AssetDatabase.DeleteAsset(bundle);
            Build("static-buffer");
        }
        public static void BuildReadyCandidate()
        {
            const string bundle="Assets/StreamingAssets/Exploration/oldtown.bundle";
            if(File.Exists(bundle))AssetDatabase.DeleteAsset(bundle);
            Build("ready");
        }
        public static void BuildReadyInteractionsCandidate()
        {
            const string bundle="Assets/StreamingAssets/Exploration/oldtown.bundle";
            if(File.Exists(bundle))AssetDatabase.DeleteAsset(bundle);
            Build("ready-interactions");
        }
        public static void BuildFinal()
        {
            var configuration=ExplorationConfiguration.Load();
            if(!configuration.cameraControlsReleased||!configuration.navigationEnabled||!configuration.preparedOldTownEnabled||!configuration.completeInteriorSurfaces)throw new BuildFailedException("Final camera configuration incomplete");
            if(File.Exists("Assets/StreamingAssets/Exploration/oldtown.bundle"))throw new BuildFailedException("Experimental bundle must not be packaged in final Resources build");
            Build("final",true);
        }
        static void Build(string variant,bool final=false)
        {
            if(PlayerSettings.bundleVersion!="0.7.0"||PlayerSettings.Android.bundleVersionCode!=11||!PlayerSettings.bakeCollisionMeshes)throw new BuildFailedException("Run PrepareCandidate before final data preparation");
            NavigationPreparation.Validate();EnvironmentPreparation.Validate();
            if(variant.EndsWith("bundle",StringComparison.Ordinal))PreparedBundlePreparation.Validate();
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new BuildFailedException("Android target unavailable");
            string path=Path.GetFullPath(final?"Builds/LvivMysteries-v0.7.0-dev.apk":Folder+"/candidates/LvivMysteries-v0.7.0-"+variant+"-candidate.apk");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});
            Directory.CreateDirectory(Folder+"/cam07b");File.WriteAllText(final?Folder+"/cam07b/final-build-result.txt":Folder+"/candidates/"+variant+"-build-result.txt",$"{report.summary.result}\n{path}\nTime:{report.summary.totalTime}\nErrors:{report.summary.totalErrors}\nWarnings:{report.summary.totalWarnings}\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Loading candidate build failed");
        }
    }
}
