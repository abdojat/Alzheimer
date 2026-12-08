"use client";
import { Crown } from "lucide-react";
import { useTranslations } from "next-intl";
import { motion } from "framer-motion";
import { PlayingCard } from "./PlayingCard";
import type { Card, PublicPlayer } from "@/types/protocol";
export interface Target {
    playerId: string;
    handIndex: number;
}
export function PlayerSeat({
    player,
    local,
    active,
    host,
    done,
    caller,
    position,
    selected,
    target,
    visible,
    selectable,
    onSelect,
    onExpand,
    onDrop,
    onDragStart,
    onDragMove,
    onDragCancel,
}: {
    player: PublicPlayer;
    local: boolean;
    active: boolean;
    host: boolean;
    done: boolean;
    caller: boolean;
    position: { x: number; y: number };
    selected: number[];
    target: Target | null;
    visible: (index: number) => Card | undefined;
    selectable: boolean;
    onSelect: (index: number) => void;
    onExpand: () => void;
    onDrop: (index: number, x: number, y: number) => void;
    onDragStart: (index: number, x: number, y: number) => void;
    onDragMove: (x: number, y: number) => void;
    onDragCancel: () => void;
}) {
    const t = useTranslations();
    return (
        <section
            className={`player-seat ${local ? "local" : ""} ${active ? "active" : ""} ${caller ? "caller" : ""}`}
            style={{ left: `${position.x}%`, top: `${position.y}%` }}
            data-player-id={player.playerId}
            data-local={local}
            aria-label={player.displayName}
        >
            <div className="seat-name">
                {host && <Crown size={13} aria-label={t("host")} />}
                {!local && selectable ? (
                    <button
                        className="seat-expand"
                        onClick={onExpand}
                        title={player.displayName}
                    >
                        <bdi>{player.displayName}</bdi>
                    </button>
                ) : (
                    <strong title={player.displayName}>
                        <bdi>{player.displayName}</bdi>
                    </strong>
                )}
                {local && <small>{t("you")}</small>}
                {active && (
                    <motion.b
                        className="turn-badge"
                        initial={{ opacity: 0.5 }}
                        animate={{ opacity: 1 }}
                    >
                        {t("turn")}
                    </motion.b>
                )}
            </div>
            <div
                className={`hand-cards ${player.handCount > 5 ? "long-hand" : ""}`}
                dir="ltr"
            >
                {Array.from({ length: player.handCount }, (_, index) => (
                    <PlayingCard
                        key={index}
                        index={index}
                        card={local ? visible(index) : undefined}
                        selected={
                            local
                                ? selected.includes(index)
                                : target?.playerId === player.playerId &&
                                  target.handIndex === index
                        }
                        disabled={!selectable}
                        label={t("selectCard", {
                            name: player.displayName,
                            index: index + 1,
                        })}
                        onClick={() => onSelect(index)}
                        onPointerDown={(event) => {
                            if (local) {
                                event.currentTarget.setPointerCapture(
                                    event.pointerId,
                                );
                                onDragStart(
                                    index,
                                    event.clientX,
                                    event.clientY,
                                );
                            }
                        }}
                        onPointerMove={(event) => {
                            if (local) onDragMove(event.clientX, event.clientY);
                        }}
                        onPointerCancel={onDragCancel}
                        onPointerUp={(event) => {
                            if (local)
                                onDrop(index, event.clientX, event.clientY);
                        }}
                    />
                ))}
            </div>
            <div className="seat-stats">
                <span>{player.handCount} ▰</span>
                <span>
                    {t("score")} {player.cumulativeScore}
                </span>
                {player.roundPenaltyPoints > 0 && (
                    <span className="penalty">
                        +{player.roundPenaltyPoints} {t("penalty")}
                    </span>
                )}
                {done && <b>{t("done")}</b>}
            </div>
        </section>
    );
}
