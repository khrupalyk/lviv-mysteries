using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LvivMysteries.Editor
{
    // Separate from historical development APK builders. Never regenerates the world.
    public static class PlayStoreBuild
    {
        public const string Output = "Builds/PlayStore";
        const string PrivacyPath = "Assets/_LvivMysteries/Resources/Store/privacy.json";
        const string IconFolder = "Assets/_LvivMysteries/Store/";
        static readonly NamedBuildTarget Android = NamedBuildTarget.Android;

        [MenuItem("Tools/Lviv Mysteries/Google Play/Validate release inputs")]
        public static void Check()
        {
            if (Application.unityVersion != "6000.6.7f1") throw new BuildFailedException("Use Unity 6000.6.7f1.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support, SDK, NDK and OpenJDK.");
            var paths = LvivBuild.ProductionPaths();
            if (paths.Length != 27 || paths.Any(p => !File.Exists(p))) throw new BuildFailedException("Production scene catalog is incomplete.");
            var config = ExplorationConfiguration.Load();
            if (!config.cameraControlsReleased || !config.navigationEnabled || !config.preparedOldTownEnabled ||
                !config.completeInteriorSurfaces || !Trams.TramTrafficSettings.Load().productionEnabled)
                throw new BuildFailedException("Production exploration features are disabled.");
            ChapterTwoQuestCatalog.Validate();
            NavigationPreparation.Validate();
            EnvironmentPreparation.Validate();
            var privacy = StorePrivacySettings.Load();
            if (privacy == null || string.IsNullOrWhiteSpace(privacy.developerName) || string.IsNullOrWhiteSpace(privacy.supportEmail))
                throw new BuildFailedException("Public developer contact is required.");
            foreach (var name in new[] { "icon-foreground.png", "icon-background.png" })
                if (!AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + name)) throw new BuildFailedException("Missing store icon: " + name);
            Directory.CreateDirectory(Output);
            File.WriteAllLines(Output + "/scenes.txt", paths);
            Debug.Log("Google Play release inputs passed. Public policy URL, signing and final device testing are separate release gates.");
        }

        [MenuItem("Tools/Lviv Mysteries/Google Play/Build unsigned review bundle")]
        public static void Candidate() => Build(false);

        [MenuItem("Tools/Lviv Mysteries/Google Play/Build unsigned upload payload")]
        public static void Release() => Build(true);

        static void ConfigureIcons()
        {
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "icon-foreground.png");
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "icon-background.png");
            var icons = PlayerSettings.GetPlatformIcons(Android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in icons) icon.SetTextures(new[] { background, foreground });
            PlayerSettings.SetPlatformIcons(Android, AndroidPlatformIconKind.Adaptive, icons);
        }

        static void Build(bool forUpload)
        {
            Check();
            // The wrapper signs after Unity exits, so the key and passwords never
            // reach Unity settings, Gradle scripts or build logs.
            var originalPrivacy = File.ReadAllText(PrivacyPath);
            var privacy = JsonUtility.FromJson<StorePrivacySettings>(originalPrivacy);
            var policyUrl = Environment.GetEnvironmentVariable("LVIV_PRIVACY_POLICY_URL");
            if (!string.IsNullOrWhiteSpace(policyUrl)) privacy.privacyPolicyUrl = policyUrl;
            if (forUpload && (!Uri.TryCreate(privacy.privacyPolicyUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.IsLoopback))
                throw new BuildFailedException("Set LVIV_PRIVACY_POLICY_URL to the published HTTPS policy page.");
            string version = Environment.GetEnvironmentVariable("LVIV_RELEASE_VERSION") ?? "1.0.0";
            string codeText = Environment.GetEnvironmentVariable("LVIV_RELEASE_CODE") ?? "17";
            if (!int.TryParse(codeText, out int code) || code < 17 || code > 2100000000)
                throw new BuildFailedException("Release version code must be 17..2100000000 and exceed every prior Play upload.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(version, @"\A[0-9]+\.[0-9]+\.[0-9]+\z"))
                throw new BuildFailedException("Release version must be major.minor.patch.");
            string oldVersion = PlayerSettings.bundleVersion;
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            bool oldCustom = PlayerSettings.Android.useCustomKeystore;
            bool oldDevelopment = EditorUserBuildSettings.development, oldAllowDebugging = EditorUserBuildSettings.allowDebugging;
            bool oldConnectProfiler = EditorUserBuildSettings.connectProfiler, oldBundle = EditorUserBuildSettings.buildAppBundle;
            bool oldExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var oldSymbols = EditorUserBuildSettings.androidCreateSymbols;
            bool privacyOverride = !string.IsNullOrWhiteSpace(policyUrl);
            string path = Path.GetFullPath($"{Output}/LvivMysteries-{version}-{code}-{(forUpload ? "unsigned-upload" : "unsigned-review")}.aab");
            if (File.Exists(path)) throw new BuildFailedException("Output exists; archive it or use a new version code: " + path);
            try
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)) throw new BuildFailedException("Android target unavailable.");
                PlayerSettings.SetApplicationIdentifier(Android, "com.lvivmysteries.quest");
                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.stripEngineCode = true;
                PlayerSettings.Android.forceInternetPermission = false;
                PlayerSettings.Android.forceSDCardPermission = false;
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.development = false;
                EditorUserBuildSettings.allowDebugging = false;
                EditorUserBuildSettings.connectProfiler = false;
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
                ConfigureIcons();
                if (privacyOverride)
                {
                    File.WriteAllText(PrivacyPath, JsonUtility.ToJson(privacy, true) + "\n");
                    AssetDatabase.ImportAsset(PrivacyPath, ImportAssetOptions.ForceSynchronousImport);
                }
                AssetDatabase.SaveAssets();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = LvivBuild.ProductionPaths(), locationPathName = path,
                    target = BuildTarget.Android, options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Release build failed; see Unity log.");
                // Strip Unity's fallback debug signature before external upload signing.
                using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
                    foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase) &&
                        (e.FullName.EndsWith(".RSA", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".SF", StringComparison.OrdinalIgnoreCase) ||
                         e.FullName.EndsWith(".DSA", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".EC", StringComparison.OrdinalIgnoreCase) ||
                         e.FullName.Equals("META-INF/MANIFEST.MF", StringComparison.OrdinalIgnoreCase))).ToArray()) entry.Delete();
                string hash;
                using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                File.WriteAllText(path + ".sha256", hash + "  " + Path.GetFileName(path) + "\n");
                File.WriteAllText(path + ".json", JsonUtility.ToJson(new Result {
                    status = "Succeeded", artifact = Path.GetFileName(path), sha256 = hash, version = version,
                    versionCode = code, signedForUpload = false, targetSdk = 36, minSdk = 26,
                    development = false, scenes = LvivBuild.ProductionPaths().Length, bytes = new FileInfo(path).Length,
                    errors = report.summary.totalErrors, warnings = report.summary.totalWarnings,
                    seconds = report.summary.totalTime.TotalSeconds, privacyPolicyUrl = privacy.privacyPolicyUrl
                }, true));
                Debug.Log("Google Play artifact: " + path);
            }
            finally
            {
                PlayerSettings.bundleVersion = oldVersion;
                PlayerSettings.Android.bundleVersionCode = oldCode;
                PlayerSettings.Android.useCustomKeystore = oldCustom;
                EditorUserBuildSettings.development = oldDevelopment;
                EditorUserBuildSettings.allowDebugging = oldAllowDebugging;
                EditorUserBuildSettings.connectProfiler = oldConnectProfiler;
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = oldExport;
                EditorUserBuildSettings.androidCreateSymbols = oldSymbols;
                if (privacyOverride)
                {
                    File.WriteAllText(PrivacyPath, originalPrivacy);
                    AssetDatabase.ImportAsset(PrivacyPath, ImportAssetOptions.ForceSynchronousImport);
                }
                AssetDatabase.SaveAssets();
            }
        }

        [Serializable] sealed class Result
        {
            public string status, artifact, sha256, version, privacyPolicyUrl;
            public int versionCode, targetSdk, minSdk, scenes, errors, warnings;
            public bool signedForUpload, development;
            public long bytes;
            public double seconds;
        }
    }

    // Enforce the offline promise in the merged Android manifest. Covers both
    // review and signed non-development builds, including manual Editor builds.
    public sealed class OfflineAndroidManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1000;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (EditorUserBuildSettings.development) return;
            const string android = "http://schemas.android.com/apk/res/android";
            const string tools = "http://schemas.android.com/tools";
            var file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var doc = new XmlDocument(); doc.Load(file);
            var manifest = doc.DocumentElement;
            manifest.SetAttribute("xmlns:tools", tools);
            foreach (var name in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE", "com.google.android.gms.permission.AD_ID" })
            {
                foreach (XmlElement existing in doc.SelectNodes("/manifest/uses-permission").Cast<XmlNode>().ToArray())
                    if (existing.GetAttribute("name", android) == name) manifest.RemoveChild(existing);
                var element = doc.CreateElement("uses-permission");
                element.SetAttribute("name", android, name);
                element.SetAttribute("node", tools, "remove"); manifest.AppendChild(element);
            }
            var app = (XmlElement)doc.SelectSingleNode("/manifest/application");
            app.SetAttribute("allowBackup", android, "false");
            app.SetAttribute("fullBackupContent", android, "false");
            app.SetAttribute("dataExtractionRules", android, "@xml/lviv_data_extraction_rules");
            app.SetAttribute("usesCleartextTraffic", android, "false");
            doc.Save(file);
            var resource = Path.Combine(path, "src/main/res/xml"); Directory.CreateDirectory(resource);
            const string excludes = "<exclude domain=\"root\" path=\".\"/><exclude domain=\"file\" path=\".\"/><exclude domain=\"database\" path=\".\"/><exclude domain=\"sharedpref\" path=\".\"/><exclude domain=\"external\" path=\".\"/><exclude domain=\"device_root\" path=\".\"/><exclude domain=\"device_file\" path=\".\"/><exclude domain=\"device_database\" path=\".\"/><exclude domain=\"device_sharedpref\" path=\".\"/>";
            File.WriteAllText(Path.Combine(resource, "lviv_data_extraction_rules.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><data-extraction-rules><cloud-backup>" + excludes +
                "</cloud-backup><device-transfer>" + excludes + "</device-transfer></data-extraction-rules>");
        }
    }
}
