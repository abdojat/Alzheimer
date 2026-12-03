using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class RoundResultsPanel : MonoBehaviour
    {
        public GameObject Panel { get; private set; }
        public Transform Content { get; private set; }
        public void Initialize(Transform parent)
        {
            Panel = new GameObject("RoundResultsOverlay", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            Panel.transform.SetParent(parent, false);
            var rect = (RectTransform)Panel.transform;
            rect.anchorMin = new Vector2(.10f, .13f); rect.anchorMax = new Vector2(.73f, .86f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Panel.GetComponent<Image>().color = new Color(.025f,.10f,.13f,.98f);
            Panel.AddComponent<RectMask2D>();
            var content = new GameObject("ResultsContent", typeof(RectTransform)); content.transform.SetParent(Panel.transform, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0,1); contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(.5f,1); contentRect.sizeDelta = Vector2.zero;
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(25,25,25,25); layout.spacing = 20;
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = Panel.GetComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.content = contentRect; scroll.viewport = rect;
            Content = content.transform;
            Panel.SetActive(false);
        }
    }
}
