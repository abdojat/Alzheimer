import { create } from "zustand";
import { persist } from "zustand/middleware";
interface Preferences {
    name: string;
    sound: boolean;
    volume: number;
    reducedAnimations: boolean;
    vibration: boolean;
    locale: "en" | "ar";
    update: (values: Partial<Omit<Preferences, "update">>) => void;
}
export const usePreferencesStore = create<Preferences>()(
    persist(
        (set) => ({
            name: "",
            sound: false,
            volume: 0.4,
            reducedAnimations: false,
            vibration: false,
            locale: "en",
            update: (values) =>
                set({
                    ...values,
                    ...(values.volume === undefined
                        ? {}
                        : { volume: Math.max(0, Math.min(1, values.volume)) }),
                }),
        }),
        { name: "alzheimer-preferences" },
    ),
);
