using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class TramUpgradeBuild080
    {
        public static void Build()
        {
            if(Application.unityVersion!="6000.6.7f1"||LvivBuild.ProductionPaths().Length!=27)throw new BuildFailedException("Unexpected editor or scene catalog");
            if(PlayerSettings.bundleVersion!="0.8.0"||PlayerSettings.Android.bundleVersionCode!=13)throw new BuildFailedException("Expected0.8.0/code13 settings");
            var config=ExplorationConfiguration.Load();
            if(!config.cameraControlsReleased||!config.navigationEnabled||!config.preparedOldTownEnabled||!config.completeInteriorSurfaces)throw new BuildFailedException("Release configuration incomplete");
            if(!LvivMysteries.Trams.TramTrafficSettings.Load().productionEnabled)throw new BuildFailedException("Tram production gates not enabled");
            NavigationPreparation.Validate();EnvironmentPreparation.Validate();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.lvivmysteries.quest");
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new BuildFailedException("Android unavailable");
            var path=Path.GetFullPath("Builds/LvivMysteries-v0.8.0-dev.apk");
            Directory.CreateDirectory("Builds/QA/trams-v080/TRAM-07");File.WriteAllLines("Builds/QA/trams-v080/TRAM-07/production-scenes.txt",LvivBuild.ProductionPaths());
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});
            Directory.CreateDirectory("Builds/QA/trams-v080/TRAM-07");File.WriteAllText("Builds/QA/trams-v080/TRAM-07/build-result.json",JsonUtility.ToJson(new Result{status=report.summary.result.ToString(),apk=path,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,seconds=report.summary.totalTime.TotalSeconds},true));
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Android build failed");
        }
        [Serializable] sealed class Result{public string status,apk;public int errors,warnings;public double seconds;}
    }
}
