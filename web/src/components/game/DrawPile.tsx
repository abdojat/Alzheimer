"use client";
import { useTranslations } from "next-intl";
import { PlayingCard } from "./PlayingCard";
export function DrawPile({
    count,
    enabled,
    onDraw,
}: {
    count: number;
    enabled: boolean;
    onDraw: () => void;
}) {
    const t = useTranslations();
    return (
        <div className="pile draw-pile">
            <span>{t("drawPile")}</span>
            <PlayingCard
                disabled={!enabled}
                onClick={onDraw}
                label={t("draw")}
            />
            <small>{t("cardsLeft", { count })}</small>
        </div>
    );
}
