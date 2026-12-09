using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class CameraAngleBuild081
    {
        public static void Build()
        {
            if(Application.unityVersion!="6000.6.7f1"||LvivBuild.ProductionPaths().Length!=27)throw new BuildFailedException("Unexpected editor or scene catalog");
            if(PlayerSettings.bundleVersion!="0.8.1"||PlayerSettings.Android.bundleVersionCode!=14)throw new BuildFailedException("Expected0.8.1/code14");
            var config=ExplorationConfiguration.Load();if(!config.cameraControlsReleased||!config.navigationEnabled||!config.preparedOldTownEnabled||!config.completeInteriorSurfaces||!LvivMysteries.Trams.TramTrafficSettings.Load().productionEnabled)throw new BuildFailedException("Production features disabled");
            foreach(SceneKind scene in Enum.GetValues(typeof(SceneKind))){var p=CameraProfile.Load(scene);if(p.minPitch!=15||p.maxPitch!=85)throw new BuildFailedException("Stale camera range: "+scene);}
            NavigationPreparation.Validate();EnvironmentPreparation.Validate();PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.lvivmysteries.quest");PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new BuildFailedException("Android unavailable");
            string path=Path.GetFullPath("Builds/LvivMysteries-v0.8.1-dev.apk");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});
            Directory.CreateDirectory("Builds/QA/camera-angle-081");File.WriteAllText("Builds/QA/camera-angle-081/build-result.json",JsonUtility.ToJson(new Result{status=report.summary.result.ToString(),apk=path,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,seconds=report.summary.totalTime.TotalSeconds},true));
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Android build failed");
        }
        [Serializable] sealed class Result{public string status,apk;public int errors,warnings;public double seconds;}
    }
}
