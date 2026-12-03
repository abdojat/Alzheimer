import { usePreferencesStore } from "@/store/preferencesStore";
let audio: AudioContext | undefined;
export function feedback(penalty: boolean) {
    const p = usePreferencesStore.getState();
    if (p.vibration && typeof navigator !== "undefined")
        navigator.vibrate?.(penalty ? [15, 20, 15] : 12);
    if (!p.sound || !p.volume) return;
    try {
        audio ??= new AudioContext();
        if (audio.state !== "running") void audio.resume().catch(() => {});
        const oscillator = audio.createOscillator();
        const gain = audio.createGain();
        oscillator.type = "sine";
        oscillator.frequency.value = penalty ? 180 : 560;
        gain.gain.setValueAtTime(p.volume * 0.08, audio.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.001, audio.currentTime + 0.12);
        oscillator.connect(gain);
        gain.connect(audio.destination);
        oscillator.start();
        oscillator.stop(audio.currentTime + 0.12);
    } catch {
        /* Optional feedback never blocks gameplay. */
    }
}
