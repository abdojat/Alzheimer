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
        public const string LegacyPackageId = "com.yourstudio.alzheimer";
        public const string PlayPackageId = "com.abdojat.alzheimer";
        private const int LegacyVersionCode = 9;
        private const string VersionName = "1.6.2";

        private enum Mode { Development, Release, Play }

        private static readonly string[] SigningVariables =
        {
            "ALZHEIMER_KEYSTORE_PATH",
            "ALZHEIMER_KEY_ALIAS",
            "ALZHEIMER_KEYSTORE_PASSWORD",
            "ALZHEIMER_KEY_PASSWORD"
        };

        private static Mode ParseMode(string value)
        {
            if (value == null || string.Equals(value, "Development", StringComparison.OrdinalIgnoreCase))
                return Mode.Development;
            if (string.Equals(value, "Release", StringComparison.OrdinalIgnoreCase))
                return Mode.Release;
            if (string.Equals(value, "Play", StringComparison.OrdinalIgnoreCase))
                return Mode.Play;
            throw new ArgumentException("Invalid Android build mode.");
        }

        private static int ValidateRequest(Mode mode, string output, string code)
        {
            if (string.IsNullOrWhiteSpace(output)
                || !string.Equals(Path.GetExtension(output), mode == Mode.Play ? ".aab" : ".apk",
                    StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Android output extension must match the build mode.");

            if (mode != Mode.Play)
            {
                if (code != null)
                    throw new ArgumentException("-playVersionCode is only supported for Play.");
                return LegacyVersionCode;
            }

            if (!int.TryParse(code, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out var versionCode)
                || versionCode < 10 || versionCode > 2100000000)
                throw new ArgumentException("Play requires an explicit -playVersionCode between 10 and 2100000000.");
            return versionCode;
        }

        private static string[] ReadSigning(Func<string, string> read)
        {
            var values = new string[SigningVariables.Length];
            for (var i = 0; i < SigningVariables.Length; i++)
            {
                values[i] = read(SigningVariables[i]);
                if (string.IsNullOrWhiteSpace(values[i]))
                    throw new InvalidOperationException("Missing Play signing variable: " + SigningVariables[i]);
            }
            return values;
        }

        private static bool IsAutomatedCi() =>
            string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            || Environment.GetEnvironmentVariable("CI") == "1";

        private static string[] ReadPlaySigning()
        {
            string[] values;
            try
            {
                if (IsAutomatedCi())
                    throw new InvalidOperationException("Play signing is restricted to a trusted local workstation.");
                values = ReadSigning(Environment.GetEnvironmentVariable);
            }
            finally
            {
                // Gradle and other child processes need not inherit these environment values.
                foreach (var name in SigningVariables)
                    Environment.SetEnvironmentVariable(name, null);
            }

            var path = values[0];
            var repo = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", ".."))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!Path.IsPathRooted(path) || !File.Exists(path)
                || Path.GetFullPath(path).StartsWith(repo, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Play requires an existing upload keystore outside the checkout.");
            if (string.Equals(values[1], "androiddebugkey", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The Android debug key is not a Play upload key.");
            return values;
        }

        private static void ClearSigning()
        {
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystorePass = string.Empty;
            PlayerSettings.Android.keyaliasPass = string.Empty;
            PlayerSettings.Android.keystoreName = string.Empty;
            PlayerSettings.Android.keyaliasName = string.Empty;
        }

        public static void Build()
        {
            var mode = ParseMode(GetArgument("-buildMode"));
            var output = GetArgument("-output");
            var versionCode = ValidateRequest(mode, output, GetArgument("-playVersionCode"));
            var isPlay = mode == Mode.Play;
            var signing = isPlay ? ReadPlaySigning() : null;

            // Restore the ordinary APK project configuration, even if a Play build fails.
            var oldPackage = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            var oldVersionName = PlayerSettings.bundleVersion;
            var oldCode = PlayerSettings.Android.bundleVersionCode;
            var oldSdk = PlayerSettings.Android.targetSdkVersion;
            var oldBundle = EditorUserBuildSettings.buildAppBundle;
            var oldExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            var oldDevelopment = EditorUserBuildSettings.development;
            var oldBuildType = EditorUserBuildSettings.androidBuildType;

            try
            {
                ClearSigning();
                ConfigureAndroid(mode, versionCode);
                AndroidLauncherIcons.Validate();

                var outputDirectory = Path.GetDirectoryName(output);
                if (!string.IsNullOrEmpty(outputDirectory))
                    Directory.CreateDirectory(outputDirectory);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameTable.unity" },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = mode == Mode.Development ? BuildOptions.Development : BuildOptions.None
                };

                // Only apply upload-key settings after ordinary configuration and asset saves.
                if (isPlay)
                {
                    PlayerSettings.Android.useCustomKeystore = true;
                    PlayerSettings.Android.keystoreName = signing[0];
                    PlayerSettings.Android.keyaliasName = signing[1];
                    PlayerSettings.Android.keystorePass = signing[2];
                    PlayerSettings.Android.keyaliasPass = signing[3];
                    Array.Clear(signing, 0, signing.Length);
                }

                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("Android build failed: " + report.summary.result);
            }
            finally
            {
                if (signing != null)
                    Array.Clear(signing, 0, signing.Length);
                ClearSigning();
                if (isPlay)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, oldPackage);
                    PlayerSettings.bundleVersion = oldVersionName;
                    PlayerSettings.Android.bundleVersionCode = oldCode;
                    PlayerSettings.Android.targetSdkVersion = oldSdk;
                    EditorUserBuildSettings.buildAppBundle = oldBundle;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject = oldExport;
                    EditorUserBuildSettings.development = oldDevelopment;
                    EditorUserBuildSettings.androidBuildType = oldBuildType;
                    AssetDatabase.SaveAssets();
                }
            }

            UnityEngine.Debug.Log("ALZHEIMER_ANDROID_BUILD_SUCCEEDED: " + output);
        }

        private static void ConfigureAndroid(Mode mode, int versionCode)
        {
            var isRelease = mode != Mode.Development;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android,
                mode == Mode.Play ? PlayPackageId : LegacyPackageId);
            PlayerSettings.productName = "Alzheimer";
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.Android.targetSdkVersion = mode == Mode.Play
                ? AndroidSdkVersions.AndroidApiLevel36 : AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.buildAppBundle = mode == Mode.Play;
            ConfigureLandscapeOrientation();
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.development = !isRelease;
            EditorUserBuildSettings.androidBuildType = isRelease ? AndroidBuildType.Release : AndroidBuildType.Debug;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Debugging;
            PlayerSettings.Android.forceInternetPermission = true;
            var endpoint = GetArgument("-serverUrl") ?? "https://alzheimer-server.onrender.com";
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
                || (uri.Scheme != "https" && (isRelease || uri.Scheme != "http")))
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

        // No real keys, Unity player build or asset changes are needed for these checks.
        public static void ValidateBuildProfiles()
        {
            void Check(bool condition)
            {
                if (!condition)
                    throw new InvalidOperationException("Android build profile regression.");
            }

            void Reject(Action action)
            {
                try { action(); }
                catch (ArgumentException) { return; }
                catch (InvalidOperationException) { return; }
                throw new InvalidOperationException("Invalid Android build request was accepted.");
            }

            Check(ParseMode(null) == Mode.Development);
            Check(ParseMode("release") == Mode.Release);
            Check(ParseMode("Play") == Mode.Play);
            Check(ValidateRequest(Mode.Development, "dev.apk", null) == LegacyVersionCode);
            Check(ValidateRequest(Mode.Release, "release.apk", null) == LegacyVersionCode);
            Check(ValidateRequest(Mode.Play, "play.aab", "10") == 10);
            Check(ValidateRequest(Mode.Play, "play.aab", "2100000000") == 2100000000);
            Reject(() => ParseMode("invalid"));
            Reject(() => ParseMode("2"));
            Reject(() => ValidateRequest(Mode.Play, "play.apk", "10"));
            Reject(() => ValidateRequest(Mode.Development, "dev.aab", null));
            Reject(() => ValidateRequest(Mode.Release, "release.apk", "10"));
            Reject(() => ValidateRequest(Mode.Play, "play.aab", null));
            Reject(() => ValidateRequest(Mode.Play, "play.aab", "9"));
            Reject(() => ValidateRequest(Mode.Play, "play.aab", "2147483648"));
            foreach (var missing in SigningVariables)
                Reject(() => ReadSigning(name => name == missing ? null : "fixture"));
            Check(ReadSigning(_ => "fixture").Length == SigningVariables.Length);
            UnityEngine.Debug.Log("ALZHEIMER_ANDROID_PROFILE_CHECKS_PASSED");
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
