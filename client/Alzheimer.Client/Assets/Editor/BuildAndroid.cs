using System;
using System.IO;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Alzheimer.Client.Editor
{
    public static class BuildAndroid
    {
        public static void Build()
        {
            ConfigureAndroid();
            AndroidLauncherIcons.Validate();

            var output = GetArgument("-output");
            if (string.IsNullOrWhiteSpace(output))
                throw new ArgumentException("Missing required -output argument.");

            var outputDirectory = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(outputDirectory))
                Directory.CreateDirectory(outputDirectory);

            var scenes = new[]
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/GameTable.unity"
            };
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = IsRelease ? BuildOptions.None : BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Android build failed: " + report.summary.result);
            UnityEngine.Debug.Log("ALZHEIMER_ANDROID_BUILD_SUCCEEDED: " + output);
        }

        private static void ConfigureAndroid()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android,
                "com.yourstudio.alzheimer");
            PlayerSettings.productName = "Alzheimer";
            PlayerSettings.bundleVersion = "1.6.0";
            PlayerSettings.Android.bundleVersionCode = 7;
            ConfigureLandscapeOrientation();
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.development = !IsRelease;
            EditorUserBuildSettings.androidBuildType = IsRelease ? AndroidBuildType.Release : AndroidBuildType.Debug;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Debugging;
            PlayerSettings.Android.forceInternetPermission = true;
            var endpoint = GetArgument("-serverUrl") ?? "https://alzheimer-server.onrender.com";
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
                || (uri.Scheme != "https" && (IsRelease || uri.Scheme != "http")))
                throw new ArgumentException("Release server URL requires HTTPS; development requires HTTP(S).");
            File.WriteAllText("Assets/Resources/client-server.txt", endpoint);
            AssetDatabase.ImportAsset("Assets/Resources/client-server.txt");
            var commit = GetArgument("-buildCommit") ?? "unknown";
            if (!System.Text.RegularExpressions.Regex.IsMatch(commit, "^[A-Za-z0-9-]{1,64}$"))
                throw new ArgumentException("Invalid build commit metadata.");
            File.WriteAllText("Assets/Resources/client-build.txt", commit);
            AssetDatabase.ImportAsset("Assets/Resources/client-build.txt");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameTable.unity", true)
            };
        }

        private static bool IsRelease => string.Equals(GetArgument("-buildMode"), "Release", StringComparison.OrdinalIgnoreCase);

        public static void ConfigureLandscapeOrientation()
        {
            // Unity refuses to disable the last allowed orientation. Enable the new
            // directions before disabling portrait, otherwise portrait remains enabled.
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown
                || !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                throw new InvalidOperationException("Landscape-only orientation configuration failed.");
            AssetDatabase.SaveAssets();
        }

        private static string GetArgument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        public sealed class AndroidCleartextBuildProcessor : IPostGenerateGradleAndroidProject
        {
            private static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

            public int callbackOrder => 0;

            public void OnPostGenerateGradleAndroidProject(string path)
            {
                var manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
                if (!File.Exists(manifestPath))
                    throw new FileNotFoundException("Unity did not generate the Android library manifest.", manifestPath);

                var manifest = XDocument.Load(manifestPath);
                var application = manifest.Root?.Element("application");
                if (application == null)
                    throw new InvalidDataException("Generated Android manifest has no application element.");

                if (EditorUserBuildSettings.development)
                    application.SetAttributeValue(AndroidNamespace + "usesCleartextTraffic", "true");
                else
                    application.SetAttributeValue(AndroidNamespace + "usesCleartextTraffic", "false");

                if (!System.Linq.Enumerable.Any(manifest.Root.Elements("uses-permission"),
                    permission => (string)permission.Attribute(AndroidNamespace + "name") == "android.permission.VIBRATE"))
                    manifest.Root.Add(new XElement("uses-permission",
                        new XAttribute(AndroidNamespace + "name", "android.permission.VIBRATE")));
                manifest.Save(manifestPath);
            }
        }
    }
}
