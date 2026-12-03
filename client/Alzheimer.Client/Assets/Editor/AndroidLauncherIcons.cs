using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Alzheimer.Client.Editor
{
    public static class AndroidLauncherIcons
    {
        private const string Root = "Assets/Art/Icons/";
        private const string Original = Root + "AlzheimerAppIcon.png";
        private const string Foreground = Root + "AlzheimerAdaptiveForeground.png";
        private const string Background = Root + "AlzheimerAdaptiveBackground.png";

        [MenuItem("Alzheimer/Android/Configure Launcher Icons")]
        public static void Configure()
        {
            var identifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            var source = Import(Original, true);
            if (source.width != source.height || source.width < 512)
                throw new InvalidOperationException("Launcher source must be square and at least 512 pixels.");
            // Fill Android's central 72/108 viewport. The card hands and center
            // cards remain central; launcher masks trim only peripheral corners.
            WriteCanvas(source, Foreground, 2f / 3f, Color.clear);
            // Extend the wooden rim behind the launcher mask without a white frame.
            var wood = source.GetPixel(source.width / 2, source.height * 97 / 100);
            wood.a = 1;
            WriteCanvas(source, Background, 0, wood);
            Import(Original, false);
            Assign(AndroidPlatformIconKind.Adaptive, Import(Background, false), Import(Foreground, false));
            AssetDatabase.SaveAssets();
            Validate();
            if (identifier != PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android))
                throw new InvalidOperationException("Application identifier changed.");
        }

        [MenuItem("Alzheimer/Android/Validate Launcher Icons")]
        public static void Validate()
        {
            Check(AndroidPlatformIconKind.Adaptive, Background, Foreground);
            Debug.Log("ALZHEIMER_ANDROID_ICONS_VALIDATED");
        }

        private static Texture2D Import(string path, bool readable)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Missing launcher PNG", path);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.isReadable = readable;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void WriteCanvas(Texture2D source, string path, float fraction, Color background, int size = 1024)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            int extent = Mathf.RoundToInt(size * fraction), offset = (size - extent) / 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = extent > 0 && x >= offset && x < offset + extent && y >= offset && y < offset + extent
                        ? source.GetPixelBilinear((x - offset + .5f) / extent, (y - offset + .5f) / extent)
                        : background;
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        // Unity 6.6 removed legacy Player Settings slots. Supply the pre-v26
        // fallback resource through the supported Gradle generation callback instead.
        public sealed class LegacyLauncherResources : IPostGenerateGradleAndroidProject
        {
            public int callbackOrder => 100;

            public void OnPostGenerateGradleAndroidProject(string path)
            {
                Validate();
                var res = Path.GetFullPath(Path.Combine(path, "..", "launcher", "src", "main", "res"));
                if (!Directory.Exists(res)) throw new DirectoryNotFoundException(res);
                var source = new Texture2D(2, 2);
                try
                {
                    if (!source.LoadImage(File.ReadAllBytes(Original)))
                        throw new InvalidDataException("Invalid launcher PNG.");
                    var densities = new[] { "ldpi", "mdpi", "hdpi", "xhdpi", "xxhdpi", "xxxhdpi" };
                    var sizes = new[] { 36, 48, 72, 96, 144, 192 };
                    for (int i = 0; i < sizes.Length; i++)
                    {
                        var directory = Path.Combine(res, "mipmap-" + densities[i]);
                        Directory.CreateDirectory(directory);
                        WriteCanvas(source, Path.Combine(directory, "app_icon.png"), 1, Color.clear, sizes[i]);
                    }
                    Debug.Log("ALZHEIMER_LEGACY_ICON_RESOURCES_GENERATED: 36,48,72,96,144,192");
                }
                finally { UnityEngine.Object.DestroyImmediate(source); }
            }
        }

        private static void Assign(PlatformIconKind kind, params Texture2D[] textures)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (icons.Length == 0) throw new InvalidOperationException("Android icon slots unavailable: " + kind);
            foreach (var icon in icons) icon.SetTextures(textures);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        private static void Check(PlatformIconKind kind, params string[] paths)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (icons.Length == 0) throw new InvalidOperationException("Missing icon slots: " + kind);
            foreach (var icon in icons)
            {
                for (int layer = 0; layer < paths.Length; layer++)
                    if (icon.GetTexture(layer) == null || AssetDatabase.GetAssetPath(icon.GetTexture(layer)) != paths[layer])
                        throw new InvalidOperationException("Incorrect icon assignment: " + kind + " layer " + layer);
                Debug.Log($"ANDROID_ICON: {kind} {icon.width}x{icon.height}, {paths.Length} layers");
            }
        }
    }
}

