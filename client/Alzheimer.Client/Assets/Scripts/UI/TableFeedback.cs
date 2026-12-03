using System.Collections.Generic;
using Alzheimer.Client.Networking;
using UnityEngine;

namespace Alzheimer.Client.UI
{
    public sealed class TableFeedback : MonoBehaviour
    {
        private AudioSource _audio;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private float _lastSound, _lastVibration;
        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false; _audio.spatialBlend = 0;
            foreach (var name in new[] { "draw", "place", "discard", "flip", "reaction", "invalid", "ability", "swap", "call", "complete" })
                _clips[name] = Resources.Load<AudioClip>("TableAudio/" + name);
        }
        public void Play(string name)
        {
            if (!TablePresentationSettings.Sound || Time.unscaledTime - _lastSound < .06f) return;
            _lastSound = Time.unscaledTime;
            if (_clips.TryGetValue(name, out var clip) && clip != null)
                _audio.PlayOneShot(clip, TablePresentationSettings.Volume);
        }
        public void Apply(GamePublicUpdateV1 update)
        {
            var sound = "place";
            if (update.Presentation != null)
                switch (update.Presentation.Action)
                {
                    case GameplayActionV1.DrawCard: sound = "draw"; break;
                    case GameplayActionV1.DiscardDrawnCard: sound = "discard"; break;
                    case GameplayActionV1.ActivateDrawnAbility: sound = "ability"; break;
                    case GameplayActionV1.ResolveKingAbility: sound = "swap"; break;
                    case GameplayActionV1.ResolveJackAbility: sound = "flip"; break;
                }
            var haptic = false;
            if (update.Events != null)
                foreach (var ev in update.Events)
                {
                    if (ev.Type == GameEventTypeV1.ReactionCardThrown) sound = "reaction";
                    if (ev.Type == GameEventTypeV1.IncorrectReactionThrow) { sound = "invalid"; haptic = true; }
                    if (ev.Type == GameEventTypeV1.AlzheimerCalled) { sound = "call"; haptic = true; }
                    if (ev.Type == GameEventTypeV1.RoundCompleted) sound = "complete";
                }
            Play(sound);
            if (haptic) Vibrate();
        }
        private void Vibrate()
        {
            if (!TablePresentationSettings.Vibration || Time.unscaledTime - _lastVibration < 1f) return;
            _lastVibration = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", 12L, 40))
                        vibrator.Call("vibrate", effect);
                }
            }
            catch (System.Exception) { /* Optional feedback never interrupts play. */ }
#endif
        }
    }
}
