using System.IO;
using Alzheimer.Client.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Alzheimer.Client.Editor
{
    // Offscreen visual QA. Preview scenes are temporary; no serialized scenes are rewritten.
    public static class PartyDesignPreview
    {
        [MenuItem("Alzheimer/Design/Export Landscape Previews")]
        public static void Export()
        {
            ExportScreen("menu", false);
            ExportScreen("table", true);
            AndroidLauncherIcons.Validate();
            Debug.Log("ALZHEIMER_PARTY_PREVIEWS_EXPORTED");
        }

        [MenuItem("Alzheimer/Design/Export Arabic RTL Previews")]
        public static void ExportArabic()
        {
            var previousLanguage = PlayerPrefs.GetString("Alzheimer.Language", "");
            try
            {
                PlayerPrefs.SetString("Alzheimer.Language", "ar");
                ExportScreen("menu", false, true);
                ExportScreen("table", true);
                AndroidLauncherIcons.Validate();
                Debug.Log("ALZHEIMER_PARTY_ARABIC_PREVIEWS_EXPORTED");
            }
            finally
            {
                if (previousLanguage == "") PlayerPrefs.DeleteKey("Alzheimer.Language");
                else PlayerPrefs.SetString("Alzheimer.Language", previousLanguage);
                PlayerPrefs.Save();
            }
        }

        private static void ExportScreen(string name, bool table, bool showRangePlaceholders = false)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            Texture2D pixels = null;
            try
            {
                var cameraObject = new GameObject("PreviewCamera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = GameTheme.Background;
                camera.orthographic = true; camera.orthographicSize = 540;
                camera.transform.position = new Vector3(0, 0, -100);
                target = new RenderTexture(1920, 1080, 24);
                camera.targetTexture = target;
                var root = new GameObject("PreviewCanvas", typeof(Canvas), typeof(CanvasScaler));
                SceneManager.MoveGameObjectToScene(root, scene);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
                var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                if (table) root.AddComponent<GameTableScreen>().Initialize(root);
                else
                {
                    root.AddComponent<MainMenuScreen>().Initialize(root);
                    if (showRangePlaceholders)
                        foreach (var input in root.GetComponentsInChildren<InputField>(true))
                            if (input.name == "DeckCount" || input.name == "MaxPlayers")
                                input.text = "";
                }
                // Preview scenes do not run the runtime label colour synchronizer.
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                {
                    if (button.colors.disabledColor != GameTheme.Disabled) continue;
                    var label = button.GetComponentInChildren<Text>();
                    if (label != null) label.color = !button.IsInteractable() ? GameTheme.DisabledText
                        : button.colors.normalColor == GameTheme.Background ? GameTheme.Card : GameTheme.Ink;
                }
                Canvas.ForceUpdateCanvases();
                camera.Render();
                var previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    pixels = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    pixels.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); pixels.Apply();
                    var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../builds/design"));
                    Directory.CreateDirectory(directory);
                    File.WriteAllBytes(Path.Combine(directory, "unity-" + name + ".png"), pixels.EncodeToPNG());
                }
                finally { RenderTexture.active = previous; }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                if (pixels != null) Object.DestroyImmediate(pixels);
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
            }
        }
    }
}
