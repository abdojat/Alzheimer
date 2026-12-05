using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class TableSettingsPanel : MonoBehaviour
    {
        private GameObject _panel;
        public void Initialize(Transform parent)
        {
            _panel = new GameObject("LocalSettings", typeof(RectTransform), typeof(Image));
            _panel.transform.SetParent(parent, false);
            var rect = (RectTransform)_panel.transform;
            rect.anchorMin = new Vector2(.23f, .14f); rect.anchorMax = new Vector2(.77f, .86f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            GameTheme.PaperPanel(_panel.GetComponent<Image>(), GameTheme.DeepSurface);
            var layout = _panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(25,25,20,20); layout.spacing = 12;
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            var title = RoundTableLayout.Label(_panel.transform, "Heading", 28); title.text = "YOUR SETTINGS";
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
            Toggle("Sound", () => TablePresentationSettings.Sound, value => TablePresentationSettings.Sound = value);
            Toggle("Vibration", () => TablePresentationSettings.Vibration, value => TablePresentationSettings.Vibration = value);
            Toggle("Reduced motion", () => TablePresentationSettings.ReducedMotion, value => TablePresentationSettings.ReducedMotion = value);
            var volume = RoundTableLayout.Label(_panel.transform, "Volume", 24);
            volume.text = "Sound volume"; volume.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
            var sliderObject = new GameObject("SoundVolume", typeof(RectTransform), typeof(Image), typeof(Slider));
            sliderObject.transform.SetParent(_panel.transform, false);
            sliderObject.GetComponent<Image>().color = GameTheme.Surface;
            GameTheme.Rounded(sliderObject.GetComponent<Image>(), true);
            sliderObject.AddComponent<LayoutElement>().preferredHeight = 42;
            var slider = sliderObject.GetComponent<Slider>();
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(sliderObject.transform, false);
            handle.GetComponent<Image>().color = GameTheme.Reward;
            GameTheme.Rounded(handle.GetComponent<Image>(), true);
            ((RectTransform)handle.transform).sizeDelta = new Vector2(30, 42);
            slider.handleRect = (RectTransform)handle.transform; slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = TablePresentationSettings.Volume;
            slider.onValueChanged.AddListener(value => TablePresentationSettings.Volume = value);
            Button("English / \u0627\u0644\u0639\u0631\u0628\u064a\u0629", ClientLanguage.Toggle);
            Button("Export diagnostics", () =>
            {
                try { InformationPopup.Show(transform, "Diagnostics saved", Alzheimer.Client.Networking.ClientDiagnostics.Export()); }
                catch (System.IO.IOException) { InformationPopup.Show(transform, "Diagnostics", "Unable to save diagnostics."); }
                catch (System.UnauthorizedAccessException) { InformationPopup.Show(transform, "Diagnostics", "Unable to save diagnostics."); }
            });
            Button("CLOSE", () => _panel.SetActive(false));
            _panel.SetActive(false);
        }
        private void Toggle(string label, System.Func<bool> get, System.Action<bool> set)
        {
            UnityEngine.UI.Button button = null;
            button = Button(label + (get() ? " · ON" : " · OFF"), () =>
            {
                set(!get()); button.GetComponentInChildren<Text>().text = label + (get() ? " · ON" : " · OFF");
            });
        }
        private Button Button(string label, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_panel.transform, false);
            go.GetComponent<Image>().color = GameTheme.Pressed;
            go.AddComponent<LayoutElement>().preferredHeight = 54;
            var text = RoundTableLayout.Label(go.transform, "Label", 24); text.text = label; text.color = GameTheme.Background;
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            var button = go.GetComponent<Button>(); ButtonAppearance.Apply(button); button.onClick.AddListener(action); return button;
        }
        public void Show() { _panel.SetActive(true); _panel.transform.SetAsLastSibling(); }
    }
}
