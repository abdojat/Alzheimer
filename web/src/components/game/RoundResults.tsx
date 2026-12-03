"use client";
import { useTranslations } from "next-intl";
import type { PublicView } from "@/types/protocol";
import { Modal } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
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
                        {result.scores.map((s) => (
                            <tr key={s.playerId}>
                                <th>{name(s.playerId)}</th>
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
                    <strong>{name(hand.playerId)}</strong>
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
            <Button onClick={() => onOpenChange(false)}>
                {t("closeResults")}
            </Button>
        </Modal>
    );
}
