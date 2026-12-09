using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static class NamingScenarioBuild061
    {
        public const string Dir="Builds/QA/naming-scenario-061";
        public static void Prepare()
        {
            Directory.CreateDirectory(Dir);
            PlayerSettings.bundleVersion="0.6.1";
            PlayerSettings.Android.bundleVersionCode=10;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.lvivmysteries.quest");
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            LvivBuild.SetProductionCatalog();
            if(LvivBuild.ProductionPaths().Length!=27)throw new Exception("Expected 27 production scenes");
            ChapterTwoQuestCatalog.Validate();
            if(ChapterTwoMap.Locations.Length!=20||ChapterTwoQuestCatalog.Rules.quests.Length!=25)throw new Exception("Location/case catalog changed");
            foreach(var place in ChapterTwoMap.Locations)
                if(place.title!=WorldDisplayNames.Location(place.id,place.title))throw new Exception("Noncanonical JSON title: "+place.id);
            if(ChapterTwoMap.DestinationTitle("fountain.neptune")!="Фонтан Нептуна")throw new Exception("Legacy fountain display regression");
            AssetDatabase.SaveAssets();
            File.WriteAllLines(Dir+"/scene-manifest.txt",LvivBuild.ProductionPaths());
        }
        public static void Checks()
        {
            Prepare();ChapterChecks.Run();FinalGuidanceChecks.RunAll();Prepare();
            File.WriteAllText(Dir+"/unit-check-result.txt","PASS: Chapter One, v1/v2/v3 save recovery, 25 Chapter Two quest suites, catalog and display aliases. See unit-checks for individual assertions.\n");
        }
        [MenuItem("Tools/Lviv Mysteries/Build v0.6.1 Android (existing scenes)")]
        public static void Android()
        {
            Prepare();
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))throw new Exception("Android target unavailable");
            var path=Path.GetFullPath("Builds/LvivMysteries-v0.6.1-candidate.apk");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=LvivBuild.ProductionPaths(),locationPathName=path,target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AllowDebugging});
            File.WriteAllText(Dir+"/unity-build-result.txt",$"{report.summary.result}\n{path}\nTime: {report.summary.totalTime}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("v0.6.1 Android build failed");
        }
    }
}
