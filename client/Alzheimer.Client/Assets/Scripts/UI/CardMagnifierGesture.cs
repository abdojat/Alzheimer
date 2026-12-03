using UnityEngine;
using UnityEngine.EventSystems;

namespace Alzheimer.Client.UI
{
    public sealed class CardMagnifierGesture : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private CardView _card;
        private RoundTableLayout _table;
        private float _pressedAt;
        private bool _pressed;
        private bool _shown;
        public void Initialize(CardView card, RoundTableLayout table) { _card = card; _table = table; }
        public void OnPointerDown(PointerEventData data)
        {
            _card.SuppressNextTap = false;
            _pressed = true; _shown = false; _pressedAt = Time.unscaledTime;
        }
        private void Update()
        {
            if (!_pressed || _shown || Time.unscaledTime - _pressedAt < .45f) return;
            _shown = true; _card.SuppressNextTap = true; _table.ShowMagnifier(_card);
        }
        public void OnPointerUp(PointerEventData data) { Dismiss(); }
        public void OnPointerExit(PointerEventData data) { Dismiss(); }
        private void OnDisable() { Dismiss(); }
        private void Dismiss() { _pressed = false; _table?.DismissMagnifier(); }
    }
}
