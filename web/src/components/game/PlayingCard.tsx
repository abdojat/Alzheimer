"use client";
import { motion } from "framer-motion";
import { useTranslations } from "next-intl";
import type { Card } from "@/types/protocol";
import { rankLabel, suitLabel } from "@/lib/game/presentation";
import { cn } from "@/lib/utils";
export function PlayingCard({
    card,
    selected,
    disabled,
    label,
    onClick,
    onPointerDown,
    onPointerMove,
    onPointerCancel,
    onPointerUp,
    index = 0,
}: {
    card?: Card;
    selected?: boolean;
    disabled?: boolean;
    label?: string;
    onClick?: () => void;
    onPointerDown?: React.PointerEventHandler<HTMLButtonElement>;
    onPointerMove?: React.PointerEventHandler<HTMLButtonElement>;
    onPointerCancel?: React.PointerEventHandler<HTMLButtonElement>;
    onPointerUp?: React.PointerEventHandler<HTMLButtonElement>;
    index?: number;
}) {
    const t = useTranslations();
    return (
        <motion.button
            type="button"
            data-hand-index={index}
            className={cn(
                "playing-card",
                card ? "face" : "back",
                selected && "selected",
                card && (card.suit === 2 || card.suit === 3) && "red",
            )}
            aria-label={
                label ??
                (card
                    ? `${rankLabel(card.rank)}${suitLabel(card.suit)}`
                    : t("cardBack", { index: index + 1 }))
            }
            aria-pressed={selected ?? false}
            disabled={disabled}
            onClick={onClick}
            onPointerDown={onPointerDown}
            onPointerMove={onPointerMove}
            onPointerCancel={onPointerCancel}
            onPointerUp={onPointerUp}
            initial={{ opacity: 0, y: -12 }}
            animate={{
                opacity: 1,
                y: selected ? -10 : 0,
                rotateY: card ? 0 : 180,
            }}
            transition={{ duration: 0.22 }}
            layout
        >
            {card ? (
                <>
                    <span className="card-corner">
                        {rankLabel(card.rank)}
                        <small>{suitLabel(card.suit)}</small>
                    </span>
                    <span className="card-suit">
                        {suitLabel(card.suit) || "★"}
                    </span>
                    <span className="card-corner bottom">
                        {rankLabel(card.rank)}
                        <small>{suitLabel(card.suit)}</small>
                    </span>
                </>
            ) : (
                <span className="card-pattern" aria-hidden="true">
                    {"\u25c6"}<span>✦</span>
                </span>
            )}
        </motion.button>
    );
}
