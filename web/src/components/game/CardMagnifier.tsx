"use client";
import type { Card } from "@/types/protocol";
import { PlayingCard } from "./PlayingCard";
// Only accepts an already-authorized visible card. No slot or knowledge lookup.
export function CardMagnifier({ card, label }: { card: Card; label: string }) {
    return (
        <div className="magnifier">
            <span>{label}</span>
            <PlayingCard card={card} disabled />
        </div>
    );
}
