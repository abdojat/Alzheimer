"use client";
import { useTranslations } from "next-intl";
import { usePreferencesStore } from "@/store/preferencesStore";
export default function Settings() {
    const t = useTranslations();
    const p = usePreferencesStore();
    return (
        <main className="settings-page panel">
            <h1>{t("settings")}</h1>
            {(["sound", "reducedAnimations", "vibration"] as const).map(
                (key) => (
                    <label className="setting" key={key}>
                        {t(key)}
                        <input
                            type="checkbox"
                            checked={p[key]}
                            onChange={(e) =>
                                p.update({ [key]: e.target.checked })
                            }
                        />
                    </label>
                ),
            )}
            <label>
                {t("volume")}
                <input
                    type="range"
                    min="0"
                    max="1"
                    step="0.05"
                    value={p.volume}
                    onChange={(e) => p.update({ volume: +e.target.value })}
                />
            </label>
            <p>{t("settingsHint")}</p>
        </main>
    );
}
