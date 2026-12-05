using UnityEngine;
using UnityEngine.EventSystems;

namespace Alzheimer.Client.UI
{
    public sealed class CardMagnifierGesture : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private CardView _card;
        private RoundTableLayout _table;
        private float _pressedAt;
        private bool _pressed;
        private bool _shown;
        private RectTransform _dragPreview;
        private int _pointerId;
        private int _dragRevision;
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.pointerId != _pointerId) return;
            if (_card == null || _table == null || _dragPreview != null) return;
            Dismiss();
            _card.SuppressNextTap = true;
            if (_table?.CanDragReaction?.Invoke(_card) != true) return;
            _pointerId = data.pointerId;
            _dragRevision = _table.RenderRevision;
            var go = new GameObject("ReactionDragPreview", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(_table.transform, false);
            _dragPreview = (RectTransform)go.transform;
            _dragPreview.sizeDelta = ((RectTransform)_card.transform).rect.size;
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = false;
            image.color = GameTheme.Accent;
            GameTheme.Rounded(image);
            new PlayingCardArtwork(go.transform).Hide();
            OnDrag(data);
        }
        public void OnDrag(PointerEventData data)
        {
            if (_dragPreview == null || data.pointerId != _pointerId) return;
            if (!DragStillValid()) { CancelDrag(); return; }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_table.transform,
                data.position, data.pressEventCamera, out var point))
                _dragPreview.anchoredPosition = point;
        }
        public void OnEndDrag(PointerEventData data)
        {
            if (_dragPreview == null || data.pointerId != _pointerId) return;
            var submit = DragStillValid() && _table.ReactionDropTarget != null
                && RectTransformUtility.RectangleContainsScreenPoint(_table.ReactionDropTarget, data.position, data.pressEventCamera);
            CancelDrag();
            if (submit) _table.ReactionDropped?.Invoke(_card);
        }
        private bool DragStillValid() => _table != null && _table.RenderRevision == _dragRevision
            && _table.CanDragReaction?.Invoke(_card) == true;
        private void CancelDrag()
        {
            if (_dragPreview != null) { _dragPreview.gameObject.SetActive(false); Destroy(_dragPreview.gameObject); }
            _dragPreview = null;
        }
        public void Initialize(CardView card, RoundTableLayout table) { _card = card; _table = table; }
        public void OnPointerDown(PointerEventData data)
        {
            if (_card == null || _table == null || _pressed || _dragPreview != null) return;
            _pointerId = data.pointerId;
            _dragRevision = _table.RenderRevision;
            _card.SuppressNextTap = false;
            _pressed = true; _shown = false; _pressedAt = Time.unscaledTime;
        }
        private void Update()
        {
            if (_dragPreview != null && !DragStillValid()) CancelDrag();
            if (_pressed && (_table == null || _table.RenderRevision != _dragRevision)) Dismiss();
            if (!_pressed || _shown || Time.unscaledTime - _pressedAt < .45f) return;
            _shown = true; _card.SuppressNextTap = true; _table.ShowMagnifier(_card);
        }
        public void OnPointerUp(PointerEventData data) { if (data.pointerId == _pointerId) Dismiss(); }
        public void OnPointerExit(PointerEventData data) { if (data.pointerId == _pointerId) Dismiss(); }
        private void OnApplicationPause(bool paused) { if (paused) { Dismiss(); CancelDrag(); } }
        private void OnDisable() { Dismiss(); CancelDrag(); }
        private void Dismiss() { _pressed = false; _table?.DismissMagnifier(); }
    }
}
