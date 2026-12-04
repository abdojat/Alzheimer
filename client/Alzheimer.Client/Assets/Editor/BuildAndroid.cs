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
                options = BuildOptions.Development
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
            PlayerSettings.bundleVersion = "1.4.0";
            PlayerSettings.Android.bundleVersionCode = 4;
            ConfigureLandscapeOrientation();
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Debug;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameTable.unity", true)
            };
        }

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

                var cleartext = application.Attribute(AndroidNamespace + "usesCleartextTraffic");
                if (EditorUserBuildSettings.development)
                    application.SetAttributeValue(AndroidNamespace + "usesCleartextTraffic", "true");
                else
                    cleartext?.Remove();

                if (!System.Linq.Enumerable.Any(manifest.Root.Elements("uses-permission"),
                    permission => (string)permission.Attribute(AndroidNamespace + "name") == "android.permission.VIBRATE"))
                    manifest.Root.Add(new XElement("uses-permission",
                        new XAttribute(AndroidNamespace + "name", "android.permission.VIBRATE")));
                manifest.Save(manifestPath);
            }
        }
    }
}
