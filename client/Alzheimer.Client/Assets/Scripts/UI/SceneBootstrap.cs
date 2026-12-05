using Alzheimer.Client.Game;
using Alzheimer.Client.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;

namespace Alzheimer.Client.UI
{
    public static class SceneBootstrap
    {
        private static EventSystem _persistentEventSystem;
        private static bool _sceneLoadedSubscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (_sceneLoadedSubscribed)
                SceneManager.sceneLoaded -= HandleSceneLoaded;

            _sceneLoadedSubscribed = false;
            _persistentEventSystem = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (!_sceneLoadedSubscribed)
            {
                SceneManager.sceneLoaded += HandleSceneLoaded;
                _sceneLoadedSubscribed = true;
            }

            InitializeCurrentScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            InitializeCurrentScene();
        }

        private static void InitializeCurrentScene()
        {
            EnsureCamera();
            EnsureEventSystem();
            EnsureManagers();
            BuildForScene(SceneManager.GetActiveScene().name);
        }

        private static void EnsureManagers()
        {
            // Inactive scene components may never have run Awake and are not valid singletons.
            if (GameManager.Instance == null)
            {
                var gameManager = new GameObject("GameManager");
                gameManager.AddComponent<GameManager>();
            }
            GameManager.Instance.gameObject.SetActive(true);
            GameManager.Instance.enabled = true;
            if (GameManager.Instance.GetComponent<ReactionTimerController>() == null)
                GameManager.Instance.gameObject.AddComponent<ReactionTimerController>();
            foreach (var manager in Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include))
                if (manager != GameManager.Instance) { manager.gameObject.SetActive(false); Object.Destroy(manager.gameObject); }

            if (NetworkManager.Instance == null)
            {
                var networkManager = new GameObject("NetworkManager");
                networkManager.AddComponent<NetworkManager>();
            }
            NetworkManager.Instance.gameObject.SetActive(true);
            NetworkManager.Instance.enabled = true;
            foreach (var manager in Object.FindObjectsByType<NetworkManager>(FindObjectsInactive.Include))
                if (manager != NetworkManager.Instance) { manager.gameObject.SetActive(false); Object.Destroy(manager.gameObject); }
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = GameTheme.Background;
                if (Object.FindAnyObjectByType<AudioListener>() == null) Camera.main.gameObject.AddComponent<AudioListener>();
                return;
            }
            var cameraObject = new GameObject("UICamera");
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GameTheme.Background;
            camera.orthographic = true;
        }

        private static void EnsureEventSystem()
        {
            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            EventSystem primary = _persistentEventSystem;
            if (primary == null)
                primary = eventSystems.Length > 0 ? eventSystems[0] : null;

            foreach (var eventSystem in eventSystems)
            {
                if (eventSystem != null && eventSystem != primary)
                    { eventSystem.gameObject.SetActive(false); Object.Destroy(eventSystem.gameObject); }
            }

            if (primary == null)
            {
                var eventSystemObject = new GameObject("EventSystem");
                primary = eventSystemObject.AddComponent<EventSystem>();
            }

            _persistentEventSystem = primary;
            Object.DontDestroyOnLoad(primary.gameObject);

            var inputModules = primary.GetComponents<BaseInputModule>();
            InputSystemUIInputModule inputModule = null;
            foreach (var module in inputModules)
            {
                if (module is InputSystemUIInputModule inputSystemModule)
                {
                    if (inputModule == null)
                        inputModule = inputSystemModule;
                    else
                        Object.Destroy(inputSystemModule);
                }
                else
                {
                    Object.Destroy(module);
                }
            }

            if (inputModule == null)
                primary.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        private static void BuildForScene(string sceneName)
        {
            if (sceneName != "MainMenu" && sceneName != "GameTable")
                return;

            var existingUi = Object.FindObjectsByType<RuntimeSceneUi>(FindObjectsInactive.Include);
            GameObject canvasObject;
            if (existingUi.Length > 0)
            {
                canvasObject = existingUi[0].gameObject;
                canvasObject.SetActive(false);
                for (var i = canvasObject.transform.childCount - 1; i >= 0; i--)
                    Object.Destroy(canvasObject.transform.GetChild(i).gameObject);
            }
            else
            {
                canvasObject = new GameObject(sceneName + "UI");
                canvasObject.AddComponent<RuntimeSceneUi>();
            }

            for (var i = 1; i < existingUi.Length; i++)
                Object.Destroy(existingUi[i].gameObject);

            canvasObject.name = sceneName + "UI";
            var canvas = canvasObject.GetComponent<Canvas>();
            if (canvas == null)
                canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (canvasObject.GetComponent<GraphicRaycaster>() == null)
                canvasObject.AddComponent<GraphicRaycaster>();

            var safeAreaObject = new GameObject("SafeArea");
            safeAreaObject.transform.SetParent(canvasObject.transform, false);
            var safeRect = safeAreaObject.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeAreaObject.AddComponent<SafeArea>();

            if (sceneName == "MainMenu")
                safeAreaObject.AddComponent<MainMenuScreen>().Initialize(safeAreaObject);
            else if (sceneName == "GameTable")
                safeAreaObject.AddComponent<GameTableScreen>().Initialize(safeAreaObject);

            canvasObject.SetActive(true);
        }
    }
}
