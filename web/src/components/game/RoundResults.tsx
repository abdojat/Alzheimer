"use client";
import { useTranslations } from "next-intl";
import type { PublicView } from "@/types/protocol";
import { Modal } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { useGameActions } from "@/hooks/useGameActions";
import { useGameStore } from "@/store/gameStore";
import { PlayingCard } from "./PlayingCard";
export function RoundResults({
    view,
    open,
    onOpenChange,
}: {
    view: PublicView;
    open: boolean;
    onOpenChange: (open: boolean) => void;
}) {
    const t = useTranslations();
    const actions = useGameActions();
    const pending = useGameStore((s) => s.pending);
    const localId = useGameStore((s) => s.localPlayerId);
    const result = view.lastCompletedRound;
    if (!result) return null;
    const name = (id: string) =>
        view.players.find((p) => p.playerId === id)?.displayName ?? id;
    return (
        <Modal
            open={open}
            onOpenChange={onOpenChange}
            title={
                view.matchCompleted
                    ? t("matchComplete")
                    : t("roundResults", { number: result.roundNumber })
            }
            description={
                view.matchCompleted
                    ? t("winners", {
                          names: view.winnerPlayerIds.map(name).join(" · "),
                      })
                    : t("resultsHint")
            }
        >
            {view.matchCompleted && <section className="match-outcome" role="status">
                <h2>{t(view.winnerPlayerIds.includes(localId ?? "") ? "youWon" : "matchComplete")}</h2>
                <p>{t("matchThreshold", { names: result.scores.filter((s) => s.cumulativeScore >= 100).map((s) => name(s.playerId)).join(" / ") })}</p>
                <p>{t("matchEndedHint")}</p>
            </section>}
            <p>{t(result.reason === 1 ? "drawExhausted" : "finalCompleted")}</p>
            <div className="results-table">
                <table>
                    <thead>
                        <tr>
                            <th>{t("displayName")}</th>
                            <th>{t("baseScore")}</th>
                            <th>{t("adjustedScore")}</th>
                            <th>{t("totalScore")}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {[...result.scores].sort((a, b) => a.cumulativeScore - b.cumulativeScore).map((s) => (
                            <tr key={s.playerId}>
                                <th>{view.matchCompleted && view.winnerPlayerIds.includes(s.playerId) ? "\u{1F3C6} " : ""}<bdi>{name(s.playerId)}</bdi></th>
                                <td>{s.baseScore}</td>
                                <td>{s.adjustedRoundScore}</td>
                                <td>{s.cumulativeScore}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {result.revealedHands.map((hand) => (
                <section key={hand.playerId} className="result-hand">
                    <strong><bdi>{name(hand.playerId)}</bdi></strong>
                    <div className="hand-cards" dir="ltr">
                        {hand.cards.map((card) => (
                            <PlayingCard
                                key={card.physicalCardId}
                                card={card}
                                disabled
                            />
                        ))}
                    </div>
                </section>
            ))}
            {view.matchCompleted && <>
                {localId === view.hostPlayerId
                    ? <Button disabled={pending} onClick={() => void actions.start()}>{t("startAgain")}</Button>
                    : <p>{t("hostRestartHint")}</p>}
                <Button disabled={pending} onClick={() => void actions.leave()}>{t("leaveRoom")}</Button>
            </>}
            <Button onClick={() => onOpenChange(false)}>
                {t("closeResults")}
            </Button>
        </Modal>
    );
}
