using UnityEngine;

namespace Alzheimer.Client.UI
{
    // One modal per screen; the backdrop consumes the dismissing tap.
    public static class InformationPopup
    {
        public static void Show(Transform parent, string title, string message)
        {
            var existing = parent.Find("InformationPopup");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                Object.Destroy(existing.gameObject);
            }
            var overlay = new GameObject("InformationPopup", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            overlay.transform.SetParent(parent, false);
            var rect = (RectTransform)overlay.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            overlay.GetComponent<UnityEngine.UI.Image>().color = GameTheme.Alpha(GameTheme.Background, 0.7f);
            var dismiss = overlay.GetComponent<UnityEngine.UI.Button>();
            dismiss.transition = UnityEngine.UI.Selectable.Transition.None;
            dismiss.onClick.AddListener(() => overlay.SetActive(false));
            var panel = new GameObject("Dialog", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            panel.transform.SetParent(overlay.transform, false);
            var bounds = (RectTransform)panel.transform;
            bounds.anchorMin = new Vector2(.22f, .26f); bounds.anchorMax = new Vector2(.78f, .74f);
            bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = GameTheme.Background;
            panel.GetComponent<UnityEngine.UI.Button>().transition = UnityEngine.UI.Selectable.Transition.None;
            var label = new GameObject("Message", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            label.transform.SetParent(panel.transform, false);
            var text = label.GetComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 30; text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18; text.resizeTextMaxSize = 30;
            text.alignment = TextAnchor.MiddleCenter; text.color = GameTheme.Card;
            text.supportRichText = false; text.raycastTarget = false;
            text.text = title + "\n\n" + message + "\n\nTap outside to close";
            var textRect = (RectTransform)label.transform;
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(28, 20); textRect.offsetMax = new Vector2(-28, -20);
            overlay.transform.SetAsLastSibling();
        }
    }

    public sealed class RuntimeSceneUi : MonoBehaviour
    {
    }
}
