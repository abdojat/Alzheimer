import { useEffect, useState } from "react";
import { useGameStore } from "@/store/gameStore";
import { Action, EventType } from "@/types/protocol";
import { seatPositions } from "@/lib/game/presentation";
import { feedback } from "@/lib/game/feedback";
import { useReducedMotion } from "framer-motion";
import { usePreferencesStore } from "@/store/preferencesStore";
interface Point {
    x: number;
    y: number;
}
interface MotionCard {
    key: string;
    from: Point;
    to: Point;
    duration: number;
}
export function useGameAnimations() {
    const sequence = useGameStore((s) => s.motionSequence);
    const [cards, setCards] = useState<MotionCard[]>([]);
    const systemReduced = useReducedMotion();
    const reduced =
        usePreferencesStore((s) => s.reducedAnimations) || systemReduced;
    useEffect(() => {
        const s = useGameStore.getState();
        const v = s.publicView;
        const p = s.presentation;
        if (!v) return;
        const positions = seatPositions(
            v.players.length,
            v.players.findIndex((p) => p.playerId === s.localPlayerId),
        );
        const seat = (id: string) =>
            positions[v.players.findIndex((p) => p.playerId === id)] ?? {
                x: 50,
                y: 50,
            };
        const draw = { x: 46, y: 48 };
        const discard = { x: 54, y: 48 };
        const motions: MotionCard[] = [];
        const move = (from: Point, to: Point, duration = 0.3) =>
            motions.push({
                key: `${sequence}-${motions.length}`,
                from,
                to,
                duration,
            });
        if (p) {
            const owner = seat(p.playerId);
            if (p.action === Action.DrawCard) move(draw, owner);
            if (
                [
                    Action.DiscardDrawnCard,
                    Action.ResolveJackAbility,
                    Action.ResolveQueenAbility,
                ].includes(p.action)
            )
                move(owner, discard);
            if (p.action === Action.ReplaceHandCard) {
                move(owner, discard);
                move(draw, owner);
            }
            if (p.action === Action.ResolveKingAbility && p.targetPlayerId) {
                move(owner, seat(p.targetPlayerId), 0.45);
                move(seat(p.targetPlayerId), owner, 0.45);
            }
            if (p.action === Action.ThrowReactionCard) {
                move(owner, discard);
                if (
                    s.lastEvents.some(
                        (e) => e.type === EventType.IncorrectReactionThrow,
                    )
                ) {
                    move(discard, owner);
                    if (
                        v.players.find(
                            (player) => player.playerId === p.playerId,
                        )?.roundPenaltyPoints === 0
                    )
                        move(draw, owner);
                }
            }
        } else if (
            s.lastEvents.some((e) => e.type === EventType.RoundStarted) ||
            sequence === 1
        )
            positions.forEach((pos) => move(draw, pos, 0.4));
        setCards(reduced ? [] : motions);
        if (motions.length)
            feedback(
                s.lastEvents.some(
                    (e) => e.type === EventType.IncorrectReactionThrow,
                ),
            );
        const timer = setTimeout(() => setCards([]), 550);
        return () => clearTimeout(timer);
    }, [sequence, reduced]);
    return cards;
}
