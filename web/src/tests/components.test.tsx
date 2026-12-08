import React, { StrictMode } from "react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { render, renderHook, act, screen, fireEvent, cleanup } from "@testing-library/react";
import { NextIntlClientProvider } from "next-intl";
import { ActionBar } from "@/components/game/ActionBar";
import { PlayingCard } from "@/components/game/PlayingCard";
import { RoundTable } from "@/components/game/RoundTable";
import { useGameAnimations } from "@/hooks/useGameAnimations";
import { GameTimer } from "@/components/game/GameTimer";
import { useGameStore } from "@/store/gameStore";
import { gameConnection } from "@/services/gameConnection";
import { Action, Phase, Rank } from "@/types/protocol";
import en from "@/locales/en.json";
import ar from "@/locales/ar.json";
import { publicView, privateView, room, card } from "./fixtures";
afterEach(cleanup);
beforeEach(() => {
    useGameStore.getState().clearRoom();
    useGameStore.getState().setRoom(room);
});
const wrap = (ui: React.ReactNode, locale = "en") =>
    render(
        <NextIntlClientProvider
            locale={locale}
            messages={locale === "ar" ? ar : en}
        >
            {ui}
        </NextIntlClientProvider>,
    );
it("keeps hidden card faces out of markup and accessible names", () => {
    const { container } = wrap(<PlayingCard />);
    expect(container.textContent).not.toContain("7");
    expect(screen.getByRole("button").getAttribute("aria-label")).toBe(
        "Face-down card 1",
    );
});
it("renders English and Arabic control labels with identical translation keys", () => {
    expect(Object.keys(ar).sort()).toEqual(Object.keys(en).sort());
    expect(ar.errors.ConnectionRestored).toBe("تمت استعادة الاتصال.");
    wrap(<PlayingCard />, "ar");
    expect(screen.getByRole("button").getAttribute("aria-label")).toContain(
        "مخفية",
    );
});
it("reaction payload contains authoritative window id and selected hand index", () => {
    const submit = vi.fn();
    wrap(
        <ActionBar
            view={{
                ...publicView(),
                phase: Phase.AwaitingReactionResolution,
                reactionWindowId: 7,
            }}
            own={privateView()}
            id="host"
            selected={[2]}
            pending={false}
            ready
            reacting
            abilityLive={false}
            submit={submit}
        />,
    );
    fireEvent.click(
        screen.getByRole("button", { name: "Throw selected card" }),
    );
    expect(submit).toHaveBeenCalledWith(Action.ThrowReactionCard, {
        handIndex: 2,
        reactionWindowId: 7,
    });
});
it("disables deadline actions and displays waiting for server when expired", () => {
    wrap(<GameTimer deadline={new Date(0).toISOString()} />);
    expect(screen.getByRole("timer").textContent).toBe("Waiting for server…");
});
it("final turns expose draw and suppress voluntary calls and reactions", () => {
    wrap(
        <ActionBar
            view={{
                ...publicView(),
                phase: Phase.FinalPhase,
                callerId: "guest",
                isFinalTurnMode: true,
            }}
            own={privateView()}
            id="host"
            selected={[]}
            pending={false}
            ready
            reacting={false}
            abilityLive={false}
            submit={vi.fn()}
        />,
    );
    expect(screen.getByRole("button", { name: "Draw card" })).toBeDefined();
    expect(screen.queryByRole("button", { name: "Call Alzheimer" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Done" })).toBeNull();
});
it("shows both persistent Queen target ranks and irreversible Done", () => {
    wrap(
        <ActionBar
            view={{
                ...publicView(),
                phase: Phase.AwaitingReactionResolution,
                queenReactionTargets: {
                    queenRank: Rank.Queen,
                    selectedCardRank: Rank.Seven,
                    finalTopCard: card,
                },
                reactionDonePlayerIds: ["host"],
            }}
            own={privateView()}
            id="host"
            selected={[]}
            pending={false}
            ready
            reacting={false}
            abilityLive={false}
            submit={vi.fn()}
        />,
    );
    expect(screen.getByText("Target ranks: Q / 7")).toBeDefined();
    expect(
        screen.getByText("Done — you cannot throw again this window."),
    ).toBeDefined();
    expect(
        screen.queryByRole("button", { name: "Throw selected card" }),
    ).toBeNull();
});
it("direct King targeting highlights two hidden cards and submits confirmed positions", async () => {
    const view = { ...publicView(), phase: Phase.AwaitingAbilityResolution };
    const own = {
        ...privateView(),
        public: view,
        pendingDrawnCard: { ...card, rank: Rank.King },
        abilityDeadlineUtc: new Date(Date.now() + 30000).toISOString(),
    };
    useGameStore.setState({
        publicView: view,
        privateView: own,
        publicSequence: 1,
        privateSequence: 1,
    });
    const submit = vi
        .spyOn(gameConnection, "submit")
        .mockResolvedValue(undefined);
    const { container } = wrap(<RoundTable />);
    fireEvent.click(screen.getByRole("button", { name: "Host, card 2" }));
    fireEvent.click(screen.getByRole("button", { name: "Guest, card 3" }));
    expect(container.querySelectorAll(".player-seat .face")).toHaveLength(0);
    fireEvent.click(await screen.findByRole("button", { name: /^Confirm$/ }));
    expect(submit).toHaveBeenCalledWith(Action.ResolveKingAbility, {
        handIndex: 1,
        targetPlayerId: "guest",
        targetHandIndex: 2,
    });
});
it("Strict Mode presentation mount/unmount never starts or disposes the shared connection", () => {
    const connect = vi.spyOn(gameConnection, "connect");
    const disconnect = vi.spyOn(gameConnection, "disconnect");
    useGameStore.setState({
        publicView: publicView(),
        privateView: privateView(),
        publicSequence: 1,
        privateSequence: 1,
    });
    const ui = wrap(
        <StrictMode>
            <RoundTable />
        </StrictMode>,
    );
    ui.rerender(
        <NextIntlClientProvider locale="en" messages={en}>
            <StrictMode>
                <RoundTable />
            </StrictMode>
        </NextIntlClientProvider>,
    );
    ui.unmount();
    expect(connect).not.toHaveBeenCalled();
    expect(disconnect).not.toHaveBeenCalled();
});

it("notifies a King target without showing hand values", () => {
    const view = publicView();
    useGameStore.setState({ publicView: view, privateView: privateView(), publicSequence: 1, privateSequence: 1 });
    useGameStore.getState().applyPublic({ protocolVersion: 1, sequence: 2, view, events: [],
        presentation: { action: Action.ResolveKingAbility, playerId: "guest", handIndex: 2, targetPlayerId: "host", targetHandIndex: 1 } });
    const { container } = wrap(<RoundTable />);
    expect(screen.getByRole("dialog", { name: "Your card was switched" })).toBeDefined();
    expect(screen.getAllByText(/Guest, card 3.*Host, card 2/).length).toBeGreaterThan(0);
    expect(container.querySelectorAll(".player-seat .face")).toHaveLength(0);
    fireEvent.click(screen.getByRole("button", { name: "Confirm" }));
    expect(screen.queryByRole("dialog")).toBeNull();
});

it("dismisses King swap feedback after five seconds", () => {
    vi.useFakeTimers();
    try {
        const view = publicView();
        useGameStore.setState({ publicView: view, privateView: privateView() });
        useGameStore.getState().applyPublic({ protocolVersion: 1, sequence: 2, view, events: [],
            presentation: { action: Action.ResolveKingAbility, playerId: "guest", handIndex: 2, targetPlayerId: "host", targetHandIndex: 1 } });
        wrap(<RoundTable />);
        act(() => vi.advanceTimersByTime(4999));
        expect(screen.getByRole("dialog", { name: "Your card was switched" })).toBeDefined();
        act(() => vi.advanceTimersByTime(1));
        expect(screen.queryByRole("dialog")).toBeNull();
        expect(document.querySelector(".swap-notice")).toBeNull();
    } finally {
        cleanup();
        vi.useRealTimers();
    }
});

it("shows final tied winners, sorted totals and a working leave action", () => {
    const view = { ...publicView(), matchCompleted: true, winnerPlayerIds: ["host", "guest"],
        lastCompletedRound: { roundNumber: 1, reason: 1 as const, callerId: null,
            scores: [ { playerId: "third", baseScore: 60, adjustedRoundScore: 120, cumulativeScore: 120 },
                { playerId: "host", baseScore: 10, adjustedRoundScore: 20, cumulativeScore: 20 },
                { playerId: "guest", baseScore: 10, adjustedRoundScore: 20, cumulativeScore: 20 } ],
            revealedHands: [], requiredFinalTurnPlayerIds: [], pendingFinalTurnPlayerIds: [] } };
    useGameStore.setState({ publicView: view, privateView: privateView(), publicSequence: 1, privateSequence: 1 });
    const leave = vi.spyOn(gameConnection, "leave").mockResolvedValue(undefined);
    const start = vi.spyOn(gameConnection, "start").mockResolvedValue(undefined);
    wrap(<RoundTable />);
    expect(screen.getByText("You won!")).toBeDefined();
    expect(screen.getByText(/Winner\(s\): Host.*Guest/)).toBeDefined();
    expect(screen.getByText("third reached 100 or more points. The match is over.")).toBeDefined();
    expect(screen.getAllByRole("row")[1].textContent).toContain("Host");
    fireEvent.click(screen.getByRole("button", { name: "Leave room" }));
    expect(leave).toHaveBeenCalledOnce();
    fireEvent.click(screen.getByRole("button", { name: "Start again" }));
    expect(start).toHaveBeenCalledOnce();
});


it("keeps both face-down King motions for the full slower duration across server updates", () => {
    vi.useFakeTimers();
    try {
        useGameStore.setState({ publicView: publicView(), motionSequence: 4,
            presentation: { action: Action.ResolveKingAbility, playerId: "host", handIndex: 1, targetPlayerId: "guest", targetHandIndex: 2 } });
        const hook = renderHook(() => useGameAnimations());
        expect(hook.result.current).toHaveLength(2);
        expect(hook.result.current[0].duration).toBe(1.8);
        expect(hook.result.current[0].from).toEqual(hook.result.current[1].to);
        expect(hook.result.current[0].to).toEqual(hook.result.current[1].from);
        act(() => { vi.advanceTimersByTime(600); useGameStore.setState({ motionSequence: 5, presentation: null }); });
        expect(hook.result.current).toHaveLength(2);
        act(() => vi.advanceTimersByTime(1400));
        expect(hook.result.current).toHaveLength(0);
        hook.unmount();
    } finally { vi.useRealTimers(); }
});
