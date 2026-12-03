"use client";
import { useTranslations } from "next-intl";
import { PlayingCard } from "./PlayingCard";
import type { Card } from "@/types/protocol";
export function DiscardPile({ card }: { card?: Card }) {
    const t = useTranslations();
    return (
        <div className="pile discard-pile" data-discard-target>
            <span>{t("discardPile")}</span>
            {card ? (
                <PlayingCard key={card.physicalCardId} card={card} disabled />
            ) : (
                <div className="empty-pile">✦</div>
            )}
        </div>
    );
}
