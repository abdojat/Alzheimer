using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    public sealed class RoundResultsPanel : MonoBehaviour
    {
        public GameObject Panel { get; private set; }
        public Transform Content { get; private set; }
        public static void AddScoreRow(Transform parent, string player, string basis, string round, string total, bool header = false, bool winner = false)
        {
            var row = new GameObject(header ? "ScoreHeader" : "ScoreRow", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<Image>().color = header || winner ? GameTheme.Reward : GameTheme.Surface;
            GameTheme.Rounded(row.GetComponent<Image>());
            row.GetComponent<LayoutElement>().preferredHeight = 54f;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 4, 4); layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            var values = new[] { player, basis, round, total };
            for (var i = 0; i < values.Length; i++)
            {
                var label = RoundTableLayout.Label(row.transform, "Column" + i, 23);
                label.color = GameTheme.Ink;
                GameTheme.StyleText(label, true, header || i > 0 ? TypographyWeight.Bold : TypographyWeight.Medium);
                label.text = values[i];
                label.fontStyle = FontStyle.Normal;
                label.alignment = i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = i == 0 ? 2f : 1f;
                label.GetComponent<LayoutElement>().minWidth = 0;
                label.GetComponent<LayoutElement>().preferredWidth = 0;
            }
        }

        public static void AddHand(Transform parent, string player, Alzheimer.Client.Networking.CardViewV1[] cards,
            System.Func<Alzheimer.Client.Networking.CardViewV1, string> format)
        {
            var title = RoundTableLayout.Label(parent, "RevealedHandPlayer", 24);
            GameTheme.StyleText(title, true, TypographyWeight.Medium);
            title.text = player + (cards == null ? " ? not provided" : cards.Length == 0 ? " ? empty hand" : "");
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            if (cards == null) return;
            if (cards.Length > 0)
            {
                var viewport = new GameObject("RevealedHandViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(LayoutElement));
                viewport.transform.SetParent(parent, false);
                viewport.GetComponent<Image>().color = Color.clear;
                viewport.GetComponent<LayoutElement>().preferredHeight = SeatLayoutCalculator.PileCardSize.y + 10f;
                var row = new GameObject("RevealedHandCards", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(viewport.transform, false);
                var rowRect = (RectTransform)row.transform;
                rowRect.anchorMin = new Vector2(0, .5f); rowRect.anchorMax = new Vector2(0, .5f);
                rowRect.pivot = new Vector2(0, .5f);
                rowRect.sizeDelta = new Vector2(cards.Length * SeatLayoutCalculator.PileCardSize.x + (cards.Length - 1) * 10f, SeatLayoutCalculator.PileCardSize.y);
                var scroll = viewport.GetComponent<ScrollRect>();
                scroll.horizontal = true; scroll.vertical = false;
                scroll.content = rowRect; scroll.viewport = (RectTransform)viewport.transform;
                var layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 10; layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                for (var i = 0; i < cards.Length; i++)
                {
                    var go = new GameObject("RevealedCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                    go.transform.SetParent(row.transform, false);
                    var size = go.GetComponent<LayoutElement>();
                    size.preferredWidth = SeatLayoutCalculator.PileCardSize.x;
                    size.preferredHeight = SeatLayoutCalculator.PileCardSize.y;
                    var card = go.AddComponent<CardView>(); card.Initialize(i);
                    card.Reveal(format(cards[i])); card.SetInteractable(false);
                }
            }
        }

        public void Initialize(Transform parent)
        {
            Panel = new GameObject("RoundResultsOverlay", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            Panel.transform.SetParent(parent, false);
            var rect = (RectTransform)Panel.transform;
            rect.anchorMin = new Vector2(.10f, .13f); rect.anchorMax = new Vector2(.90f, .86f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            GameTheme.PaperPanel(Panel.GetComponent<Image>(), GameTheme.DeepSurface);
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
