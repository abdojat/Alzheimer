"use client";
import { useTranslations } from "next-intl";
import { useNow } from "@/hooks/useNow";
export function GameTimer({ deadline }: { deadline: string | null }) {
    const t = useTranslations();
    const now = useNow();
    if (!deadline) return null;
    const seconds = Math.max(0, Math.ceil((Date.parse(deadline) - now) / 1000));
    return (
        <span
            role="timer"
            aria-label={t("deadline")}
            className={`game-timer ${seconds <= 5 ? "urgent" : ""}`}
        >
            {seconds ? t("seconds", { seconds }) : t("awaitServer")}
        </span>
    );
}
