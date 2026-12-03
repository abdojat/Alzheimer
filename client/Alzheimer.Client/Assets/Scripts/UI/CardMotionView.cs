using UnityEngine;
using UnityEngine.UI;

namespace Alzheimer.Client.UI
{
    // Temporary artwork: caller may supply only a public discard string, otherwise always opaque.
    public sealed class CardMotionView : MonoBehaviour
    {
        public RectTransform Rect { get; private set; }
        private PlayingCardArtwork _artwork;
        private Vector2 _from, _to;
        private float _start, _duration, _arc;
        public bool IsRunning { get; private set; }
        public void Initialize()
        {
            Rect = (RectTransform)transform;
            Rect.anchorMin = Rect.anchorMax = new Vector2(.5f, .5f);
            Rect.sizeDelta = new Vector2(70, 100);
            var image = gameObject.AddComponent<Image>(); image.raycastTarget = false;
            _artwork = new PlayingCardArtwork(transform);
        }
        public void Begin(Vector2 from, Vector2 to, float duration, float arc, float delay, string publicFace)
        {
            _from = from; _to = to; _duration = duration; _arc = arc;
            _start = Time.unscaledTime + delay;
            IsRunning = true;
            if (publicFace == null) _artwork.Hide(); else _artwork.Reveal(publicFace);
            GetComponent<Image>().color = publicFace == null ? new Color(.07f,.13f,.21f) : new Color(.98f,.96f,.9f);
            Rect.anchoredPosition = from;
            gameObject.SetActive(false);
        }
        public bool Tick(float now)
        {
            if (!IsRunning) return false;
            if (now < _start) return true;
            gameObject.SetActive(true);
            var t = Mathf.Clamp01((now - _start) / _duration);
            var eased = TablePresentationSettings.Ease(t);
            var direction = _to - _from;
            var normal = direction.sqrMagnitude > .01f ? new Vector2(-direction.y, direction.x).normalized : Vector2.up;
            Rect.anchoredPosition = Vector2.Lerp(_from, _to, eased) + normal * (_arc * Mathf.Sin(t * Mathf.PI));
            Rect.localScale = Vector3.one * (1f + .12f * Mathf.Sin(t * Mathf.PI));
            Rect.localRotation = Quaternion.Euler(0, 0, 8f * Mathf.Sin(t * Mathf.PI));
            if (t >= 1f) { Rect.anchoredPosition = _to; Stop(); }
            return IsRunning;
        }
        public void Stop()
        {
            IsRunning = false; gameObject.SetActive(false);
            Rect.localScale = Vector3.one; Rect.localRotation = Quaternion.identity;
        }
    }
}
