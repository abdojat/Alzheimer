"use client";
import { useTranslations } from "next-intl";
import {
    Action,
    Phase,
    Rank,
    Resolution,
    type Command,
    type PrivateView,
    type PublicView,
} from "@/types/protocol";
import { Button } from "@/components/ui/button";
import { GameTimer } from "./GameTimer";
import { reactionRanks, rankLabel } from "@/lib/game/presentation";
export function ActionBar({
    view,
    own,
    id,
    selected,
    pending,
    ready,
    reacting,
    abilityLive,
    submit,
}: {
    view: PublicView;
    own: PrivateView | null;
    id: string;
    selected: number[];
    pending: boolean;
    ready: boolean;
    reacting: boolean;
    abilityLive: boolean;
    submit: (action: Action, fields?: Partial<Command>) => void;
}) {
    const t = useTranslations();
    const active = view.activePlayerId === id;
    const locked = pending || !ready;
    const options = own?.availableDrawResolutions ?? [];
    const peeked = own?.ownHand.filter((s) => s.knownCard).length === 2;
    let hint = t("waitingTurn", {
        name:
            view.players.find((p) => p.playerId === view.activePlayerId)
                ?.displayName ?? "",
    });
    if (view.phase === Phase.WaitingForInitialPeeks)
        hint = t(peeked ? "waitingPeeks" : "selectTwo");
    else if (
        active &&
        (view.phase === Phase.AwaitingDraw || view.phase === Phase.FinalPhase)
    )
        hint = t("drawHint");
    else if (active && view.phase === Phase.AwaitingDrawResolution)
        hint = t("resolveHint");
    else if (active && view.phase === Phase.AwaitingAbilityResolution)
        hint = t(
            own?.pendingDrawnCard?.rank === Rank.King
                ? "selectKing"
                : "selectOwn",
        );
    else if (active && view.phase === Phase.AwaitingPostResolutionDecision)
        hint = t("postHint");
    if (view.phase === Phase.AwaitingReactionResolution)
        hint = t(
            view.reactionDonePlayerIds.includes(id)
                ? "doneIrreversible"
                : "reactionHint",
        );
    if (view.matchCompleted) return <aside className="action-bar"><strong>{t("matchComplete")}</strong><p>{t("matchEndedHint")}</p></aside>;
    return (
        <aside className="action-bar">
            <span className="eyebrow">
                {view.phase === Phase.AwaitingReactionResolution
                    ? t("reaction")
                    : t("round", { number: view.roundNumber })}
            </span>
            <p aria-live="polite">{hint}</p>
            {view.phase === Phase.AwaitingReactionResolution && (
                <>
                    <GameTimer deadline={view.reactionDeadlineUtc} />
                    <p className="reaction-targets">
                        {t("targets", {
                            ranks: reactionRanks(view)
                                .map(rankLabel)
                                .join(" / "),
                        })}
                    </p>
                </>
            )}
            {active && view.phase === Phase.AwaitingAbilityResolution && (
                <GameTimer deadline={own?.abilityDeadlineUtc ?? null} />
            )}
            <div className="action-buttons">
                {view.phase === Phase.WaitingForInitialPeeks && !peeked && (
                    <Button
                        disabled={locked || selected.length !== 2}
                        onClick={() =>
                            submit(Action.PeekInitialCards, {
                                firstHandIndex: selected[0],
                                secondHandIndex: selected[1],
                            })
                        }
                    >
                        {t("peek")}
                    </Button>
                )}
                {active &&
                    (view.phase === Phase.AwaitingDraw ||
                        view.phase === Phase.FinalPhase) && (
                        <Button
                            disabled={locked}
                            onClick={() => submit(Action.DrawCard)}
                        >
                            {t("draw")}
                        </Button>
                    )}
                {active && view.phase === Phase.AwaitingDrawResolution && (
                    <>
                        {options.includes(Resolution.Discard) && (
                            <Button
                                disabled={locked}
                                onClick={() => submit(Action.DiscardDrawnCard)}
                            >
                                {t("discard")}
                            </Button>
                        )}
                        {options.includes(Resolution.Replace) && (
                            <Button
                                variant="secondary"
                                disabled={locked || selected.length !== 1}
                                onClick={() =>
                                    submit(Action.ReplaceHandCard, {
                                        handIndex: selected[0],
                                    })
                                }
                            >
                                {t("replace")}
                            </Button>
                        )}
                        {options.includes(Resolution.ActivateAbility) && (
                            <Button
                                variant="secondary"
                                disabled={locked}
                                onClick={() =>
                                    submit(Action.ActivateDrawnAbility)
                                }
                            >
                                {t("activate")}
                            </Button>
                        )}
                    </>
                )}
                {active &&
                    view.phase === Phase.AwaitingAbilityResolution &&
                    own?.pendingDrawnCard?.rank !== Rank.King && (
                        <Button
                            disabled={
                                locked || !abilityLive || selected.length !== 1
                            }
                            onClick={() =>
                                submit(
                                    own?.pendingDrawnCard?.rank === Rank.Jack
                                        ? Action.ResolveJackAbility
                                        : Action.ResolveQueenAbility,
                                    { handIndex: selected[0] },
                                )
                            }
                        >
                            {t(
                                own?.pendingDrawnCard?.rank === Rank.Jack
                                    ? "jack"
                                    : "queen",
                            )}
                        </Button>
                    )}
                {active && own?.canCallAlzheimer && (
                    <Button
                        variant="danger"
                        disabled={locked}
                        onClick={() => submit(Action.CallAlzheimer)}
                    >
                        {t("call")}
                    </Button>
                )}
                {active && own?.canEndTurn && (
                    <Button
                        disabled={locked}
                        onClick={() => submit(Action.EndTurn)}
                    >
                        {t("endTurn")}
                    </Button>
                )}
                {reacting && (
                    <>
                        <Button
                            disabled={locked || selected.length !== 1}
                            onClick={() =>
                                submit(Action.ThrowReactionCard, {
                                    handIndex: selected[0],
                                    reactionWindowId: view.reactionWindowId!,
                                })
                            }
                        >
                            {t("throw")}
                        </Button>
                        <Button
                            variant="secondary"
                            disabled={locked}
                            onClick={() =>
                                submit(Action.MarkReactionDone, {
                                    reactionWindowId: view.reactionWindowId!,
                                })
                            }
                        >
                            {t("done")}
                        </Button>
                    </>
                )}
            </div>
        </aside>
    );
}
