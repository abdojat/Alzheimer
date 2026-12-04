"use client";
import { useEffect, useRef, useState } from "react";
import { useTranslations } from "next-intl";
import { AnimatePresence, motion } from "framer-motion";
import { Action, EventType, Phase, Rank, type Command } from "@/types/protocol";
import { useGameStore } from "@/store/gameStore";
import { useGameActions } from "@/hooks/useGameActions";
import { useNow } from "@/hooks/useNow";
import {
    canReact,
    seatPositions,
    visibleHandCard,
} from "@/lib/game/presentation";
import { PlayerSeat, type Target } from "./PlayerSeat";
import { DrawPile } from "./DrawPile";
import { DiscardPile } from "./DiscardPile";
import { ActionBar } from "./ActionBar";
import { KingSwapDialog } from "./KingSwapDialog";
import { RoundResults } from "./RoundResults";
import { CardMagnifier } from "./CardMagnifier";
import { PlayingCard } from "./PlayingCard";
import { Modal } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { useGameAnimations } from "@/hooks/useGameAnimations";
export function RoundTable() {
    const t = useTranslations();
    const s = useGameStore();
    const actions = useGameActions();
    const now = useNow();
    const [selected, setSelected] = useState<number[]>([]);
    const [target, setTarget] = useState<Target | null>(null);
    const [swapOpen, setSwapOpen] = useState(false);
    const [expandedPlayer, setExpandedPlayer] = useState<string | null>(null);
    const [dismissedSwap, setDismissedSwap] = useState(-1);
    useEffect(() => {
        const swap = s.lastSwap;
        if (!swap) return;
        const timer = setTimeout(() => {
            if (useGameStore.getState().lastSwap === swap)
                useGameStore.setState({ lastSwap: null });
        }, 5000);
        return () => clearTimeout(timer);
    }, [s.lastSwap]);
    const [dismissedRound, setDismissedRound] = useState(0);
    const [showDrawUntil, setShowDrawUntil] = useState(0);
    const gesture = useRef<{
        index: number;
        x: number;
        y: number;
        sequence: number;
        window: number;
    } | null>(null);
    const [drag, setDrag] = useState<{ x: number; y: number } | null>(null);
    const view = s.publicView;
    const own = s.privateView;
    const id = s.localPlayerId;
    const motionCards = useGameAnimations();
    useEffect(() => {
        setSelected([]);
        setTarget(null);
        setSwapOpen(false);
        setExpandedPlayer(null);
        gesture.current = null;
        setDrag(null);
    }, [s.publicSequence]);
    useEffect(() => {
        if (!view?.lastCompletedRound) {
            setDismissedRound(0);
            setDismissedSwap(-1);
        }
    }, [view?.lastCompletedRound]);
    const drawnId = own?.pendingDrawnCard?.physicalCardId;
    useEffect(() => {
        setShowDrawUntil(drawnId ? Date.now() + 5000 : 0);
    }, [drawnId]);
    if (!view || !id) return null;
    const ready =
        s.privateSequence === s.publicSequence &&
        own?.public.roundNumber === view.roundNumber &&
        !view.matchCompleted;
    const active = view.activePlayerId === id;
    const reacting = canReact(view, id, now);
    const abilityLive =
        !!own?.abilityDeadlineUtc && Date.parse(own.abilityDeadlineUtc) > now;
    const king =
        active &&
        view.phase === Phase.AwaitingAbilityResolution &&
        own?.pendingDrawnCard?.rank === Rank.King &&
        abilityLive;
    const peeking =
        view.phase === Phase.WaitingForInitialPeeks &&
        own?.ownHand.every((slot) => slot.knownCard === null);
    const ownSelectable =
        ready &&
        !s.pending &&
        (peeking ||
            reacting ||
            (active &&
                (view.phase === Phase.AwaitingDrawResolution ||
                    (view.phase === Phase.AwaitingAbilityResolution &&
                        abilityLive))));
    const positions = seatPositions(
        view.players.length,
        view.players.findIndex((p) => p.playerId === id),
    );
    function submit(action: Action, fields: Partial<Command> = {}) {
        void actions.submit(action, fields);
    }
    function select(playerId: string, index: number) {
        if (playerId === id) {
            setSelected((old) =>
                peeking
                    ? old.includes(index)
                        ? old.filter((i) => i !== index)
                        : [...old.slice(-1), index]
                    : [index],
            );
            setTarget(null);
        } else if (king && selected.length === 1) {
            setTarget({ playerId, handIndex: index });
            setSwapOpen(true);
        }
    }
    function drop(index: number, x: number, y: number) {
        const start = gesture.current;
        gesture.current = null;
        setDrag(null);
        if (
            !start ||
            start.index !== index ||
            start.sequence !== s.publicSequence ||
            start.window !== view?.reactionWindowId ||
            Math.hypot(x - start.x, y - start.y) < 15
        )
            return;
        if (!reacting || !ready || s.pending) return;
        const rect = document
            .querySelector("[data-discard-target]")
            ?.getBoundingClientRect();
        if (
            rect &&
            x >= rect.left &&
            x <= rect.right &&
            y >= rect.top &&
            y <= rect.bottom
        )
            submit(Action.ThrowReactionCard, {
                handIndex: index,
                reactionWindowId: view!.reactionWindowId!,
            });
    }
    const name = (playerId: string) =>
        view.players.find((p) => p.playerId === playerId)?.displayName ?? "";
    const swap = s.lastSwap?.presentation;
    const swapText = swap ? t("swapPositions", {
        name: name(swap.playerId), index: (swap.handIndex ?? 0) + 1,
        target: name(swap.targetPlayerId ?? ""), targetIndex: (swap.targetHandIndex ?? 0) + 1,
    }) : "";
    return (
        <>
            {swap && <p className="swap-notice" role="status">{swapText}</p>}
            <Modal open={!!swap && swap.targetPlayerId === id && dismissedSwap !== s.lastSwap?.sequence}
                onOpenChange={(open) => { if (!open) setDismissedSwap(s.lastSwap!.sequence); }}
                title={t("cardSwitched")} description={swapText}>
                <p>{t("swapHidden")}</p>
                <Button onClick={() => setDismissedSwap(s.lastSwap!.sequence)}>{t("confirm")}</Button>
            </Modal>
            {drag && (
                <div
                    className="gesture-preview"
                    style={{ left: drag.x, top: drag.y }}
                    aria-hidden="true"
                >
                    <div className="motion-card-back">✦</div>
                </div>
            )}
            <div className="game-layout">
                <div
                    className={`table-wrap ${view.players.length >= 8 ? "crowded" : ""}`}
                    dir="ltr"
                >
                    <div className="felt-table">
                        <div className="table-stitch" />
                        <div className="felt-wordmark">
                            ALZHEIMER<small>✦ MEMORY & MISCHIEF ✦</small>
                        </div>
                    </div>
                    <div className="center-piles">
                        <DrawPile
                            count={view.drawPileCount}
                            enabled={
                                !!ready &&
                                active &&
                                !s.pending &&
                                (view.phase === Phase.AwaitingDraw ||
                                    view.phase === Phase.FinalPhase)
                            }
                            onDraw={() => submit(Action.DrawCard)}
                        />
                        <DiscardPile card={view.discardPile.at(-1)} />
                    </div>
                    {view.players.map((player, index) => (
                        <PlayerSeat
                            key={player.playerId}
                            player={player}
                            local={player.playerId === id}
                            active={
                                player.playerId === view.activePlayerId &&
                                !view.matchCompleted
                            }
                            host={player.playerId === view.hostPlayerId}
                            done={view.reactionDonePlayerIds.includes(
                                player.playerId,
                            )}
                            caller={player.playerId === view.callerId}
                            position={positions[index]}
                            selected={selected}
                            target={target}
                            visible={(index) =>
                                ready && !king
                                    ? visibleHandCard(own, index, s.reveal, now)
                                    : undefined
                            }
                            selectable={
                                player.playerId === id
                                    ? !!ownSelectable
                                    : !!ready &&
                                      !s.pending &&
                                      king &&
                                      selected.length === 1
                            }
                            onSelect={(index) => select(player.playerId, index)}
                            onExpand={() => setExpandedPlayer(player.playerId)}
                            onDrop={drop}
                            onDragStart={(index, x, y) => {
                                if (reacting && ready && !s.pending)
                                    gesture.current = {
                                        index,
                                        x,
                                        y,
                                        sequence: s.publicSequence,
                                        window: view.reactionWindowId!,
                                    };
                            }}
                            onDragMove={(x, y) => {
                                const start = gesture.current;
                                if (
                                    start &&
                                    start.sequence === s.publicSequence &&
                                    Math.hypot(x - start.x, y - start.y) >= 15
                                )
                                    setDrag({ x, y });
                            }}
                            onDragCancel={() => {
                                gesture.current = null;
                                setDrag(null);
                            }}
                        />
                    ))}
                    <AnimatePresence>
                        {motionCards.map((card) => (
                            <motion.div
                                key={card.key}
                                className="motion-card"
                                initial={{
                                    left: `${card.from.x}%`,
                                    top: `${card.from.y}%`,
                                    opacity: 1,
                                }}
                                animate={{
                                    left: `${card.to.x}%`,
                                    top: `${card.to.y}%`,
                                    opacity: [1, 1, 1, 0],
                                }}
                                exit={{ opacity: 0 }}
                                transition={{ duration: card.duration }}
                            >
                                <div className="motion-card-back">✦</div>
                            </motion.div>
                        ))}
                    </AnimatePresence>
                </div>
                <ActionBar
                    view={view}
                    own={own}
                    id={id}
                    selected={selected}
                    pending={s.pending}
                    ready={!!ready}
                    reacting={reacting}
                    abilityLive={abilityLive}
                    submit={submit}
                />
            </div>
            <div className="below-table">
                {view.players.length >= 8 && own && (
                    <div className="mobile-hand">
                        <strong>{t("yourCards")}</strong>
                        <div className="hand-cards" dir="ltr">
                            {own.ownHand.map((slot) => (
                                <PlayingCard
                                    key={slot.handIndex}
                                    card={
                                        ready && !king
                                            ? visibleHandCard(
                                                  own,
                                                  slot.handIndex,
                                                  s.reveal,
                                                  now,
                                              )
                                            : undefined
                                    }
                                    selected={selected.includes(slot.handIndex)}
                                    disabled={!ownSelectable}
                                    label={t("selectCard", {
                                        name: name(id),
                                        index: slot.handIndex + 1,
                                    })}
                                    onClick={() => select(id, slot.handIndex)}
                                />
                            ))}
                        </div>
                    </div>
                )}
                <AnimatePresence>
                    {view.callerId && (
                        <motion.div
                            className="call-banner"
                            initial={{ opacity: 0, scale: 0.9 }}
                            animate={{ opacity: 1, scale: 1 }}
                        >
                            <strong>
                                {t("caller", { name: name(view.callerId) })}
                            </strong>
                            <p>
                                {t("finalTurns", {
                                    names: view.pendingFinalTurnPlayerIds
                                        .map(name)
                                        .join(" · "),
                                })}
                            </p>
                        </motion.div>
                    )}
                </AnimatePresence>
                {s.lastEvents.some(
                    (e) =>
                        e.type === EventType.IncorrectReactionThrow &&
                        e.playerId === id,
                ) && (
                    <p role="status" className="penalty">
                        {t("wrongThrow")}
                    </p>
                )}
                {s.lastEvents.some(
                    (e) => e.type === EventType.AbilityExpired,
                ) && <p role="status">{t("abilityExpired")}</p>}
                {own?.pendingDrawnCard && ready && (
                    <div className="drawn-preview">
                        {now < showDrawUntil ? (
                            <CardMagnifier
                                card={own.pendingDrawnCard}
                                label={t("pendingDraw")}
                            />
                        ) : (
                            <Button
                                variant="secondary"
                                onClick={() =>
                                    setShowDrawUntil(Date.now() + 5000)
                                }
                            >
                                {t("revealDraw")}
                            </Button>
                        )}
                    </div>
                )}
                {s.reveal && s.reveal.until > now && (
                    <Button
                        variant="ghost"
                        onClick={() => useGameStore.setState({ reveal: null })}
                    >
                        {t("hide")}
                    </Button>
                )}
                {view.lastCompletedRound && (
                    <Button
                        variant="ghost"
                        onClick={() => setDismissedRound(0)}
                    >
                        {t("viewResults")}
                    </Button>
                )}
                <small className="rotate-hint">{t("rotateHint")}</small>
            </div>
            <Modal
                open={!!expandedPlayer && king && !!ready}
                onOpenChange={(open) => {
                    if (!open) setExpandedPlayer(null);
                }}
                title={expandedPlayer ? name(expandedPlayer) : ""}
                description={t("selectKing")}
            >
                <div className="expanded-hand hand-cards" dir="ltr">
                    {Array.from(
                        {
                            length:
                                view.players.find(
                                    (p) => p.playerId === expandedPlayer,
                                )?.handCount ?? 0,
                        },
                        (_, index) => (
                            <PlayingCard
                                key={index}
                                label={t("selectCard", {
                                    name: expandedPlayer
                                        ? name(expandedPlayer)
                                        : "",
                                    index: index + 1,
                                })}
                                onClick={() => {
                                    select(expandedPlayer!, index);
                                    setExpandedPlayer(null);
                                }}
                            />
                        ),
                    )}
                </div>
                <Button
                    variant="secondary"
                    onClick={() => setExpandedPlayer(null)}
                >
                    {t("cancel")}
                </Button>
            </Modal>
            <KingSwapDialog
                key="king-confirmation"
                open={swapOpen && king && !!target}
                onOpenChange={setSwapOpen}
                pending={s.pending || !ready || !abilityLive}
                own={t("selectCard", {
                    name: name(id),
                    index: (selected[0] ?? 0) + 1,
                })}
                target={t("selectCard", {
                    name: target ? name(target.playerId) : "",
                    index: (target?.handIndex ?? 0) + 1,
                })}
                onConfirm={() => {
                    if (target && selected.length === 1)
                        submit(Action.ResolveKingAbility, {
                            handIndex: selected[0],
                            targetPlayerId: target.playerId,
                            targetHandIndex: target.handIndex,
                        });
                }}
            />
            <RoundResults
                view={view}
                open={
                    !!view.lastCompletedRound &&
                    dismissedRound !== view.lastCompletedRound.roundNumber
                }
                onOpenChange={(open) => {
                    if (!open)
                        setDismissedRound(view.lastCompletedRound!.roundNumber);
                }}
            />
        </>
    );
}
