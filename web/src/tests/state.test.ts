import { beforeEach, describe, expect, it } from "vitest";
import { useGameStore as store } from "@/store/gameStore";
import { Action, EventType, Phase, Rank } from "@/types/protocol";
import {
    canReact,
    reactionRanks,
    seatPositions,
    visibleHandCard,
} from "@/lib/game/presentation";
import { serverOrigin } from "@/lib/environment";
import { card, privateView, publicView, room } from "./fixtures";
beforeEach(() => {
    store.getState().clearRoom();
    store.getState().setRoom(room);
});
describe("protocol and projections", () => {
    it("retains numeric protocol enum values", () => {
        expect(
            Object.values(Action).filter((v) => typeof v === "number"),
        ).toEqual(Array.from({ length: 12 }, (_, i) => i));
        expect(Phase.FinalPhase).toBe(6);
        expect(Rank.King).toBe(13);
    });
    it("preserves local identity across room broadcasts", () => {
        store.getState().setRoom({ ...room, localPlayerId: null });
        expect(store.getState().localPlayerId).toBe("host");
        store.getState().setRoom({ ...room, code: "OLD", localPlayerId: null });
        expect(store.getState().room?.code).toBe(room.code);
    });
    it("filters independent stale public/private sequences and unsupported versions", () => {
        const s = store.getState();
        s.applyPublic({
            protocolVersion: 1,
            sequence: 5,
            view: publicView(),
            events: [],
            presentation: null,
        });
        s.applyPublic({
            protocolVersion: 1,
            sequence: 4,
            view: { ...publicView(), drawPileCount: 1 },
            events: [],
            presentation: null,
        });
        s.applyPrivate({
            protocolVersion: 1,
            sequence: 3,
            view: privateView(),
        });
        s.applyPrivate({
            protocolVersion: 1,
            sequence: 2,
            view: { ...privateView(), pendingDrawnCard: card },
        });
        s.applyPublic({
            protocolVersion: 2,
            sequence: 10,
            view: publicView(),
            events: [],
            presentation: null,
        });
        expect(store.getState().publicSequence).toBe(5);
        expect(store.getState().privateSequence).toBe(3);
        expect(store.getState().publicView?.drawPileCount).toBe(45);
        expect(store.getState().privateView?.pendingDrawnCard).toBeNull();
    });
    it("does not roll back broadcasts when invocation response arrives late", () => {
        const s = store.getState();
        s.applyPublic({
            protocolVersion: 1,
            sequence: 8,
            view: publicView(),
            events: [],
            presentation: null,
        });
        s.applyResponse({
            protocolVersion: 1,
            stateSequence: 4,
            accepted: true,
            errorCode: null,
            publicView: {
                ...publicView(),
                phase: Phase.WaitingForInitialPeeks,
            },
            privateView: null,
        });
        expect(store.getState().publicSequence).toBe(8);
        expect(store.getState().publicView?.phase).toBe(Phase.AwaitingDraw);
    });
    it("resets both sequences and ignores retired room updates", () => {
        store.setState({ publicSequence: 100, privateSequence: 100 });
        store.getState().clearRoom();
        store.getState().applyPublic({
            protocolVersion: 1,
            sequence: 101,
            view: publicView(),
            events: [],
            presentation: null,
        });
        expect(store.getState().publicView).toBeNull();
        store.getState().setRoom(room);
        expect(store.getState().privateSequence).toBe(-1);
    });
});
describe("privacy", () => {
    it("known hand identities stay hidden without a temporary reveal", () => {
        const own = privateView();
        own.ownHand[0].knownCard = card;
        expect(visibleHandCard(own, 0, null, 0)).toBeUndefined();
    });
    it("expires reveals and rejects shifted slots or new rounds", () => {
        const own = privateView();
        own.ownHand[0].knownCard = card;
        const reveal = { cards: { 0: card }, until: 5000, round: 1 };
        expect(visibleHandCard(own, 0, reveal, 4999)).toEqual(card);
        expect(visibleHandCard(own, 0, reveal, 5000)).toBeUndefined();
        own.ownHand[0].knownCard = { ...card, physicalCardId: "swapped" };
        expect(visibleHandCard(own, 0, reveal, 0)).toBeUndefined();
        own.public.roundNumber = 2;
        expect(visibleHandCard(own, 0, reveal, 0)).toBeUndefined();
    });
    it("replacement and Queen index shifts do not cause private reveals", () => {
        const own = privateView();
        own.ownHand[0].knownCard = card;
        store.getState().applyPublic({
            protocolVersion: 1,
            sequence: 1,
            view: publicView(),
            events: [
                {
                    type: EventType.AbilityResolved,
                    playerId: "host",
                    handIndex: 0,
                },
            ],
            presentation: {
                action: Action.ResolveQueenAbility,
                playerId: "host",
                handIndex: 0,
                targetPlayerId: null,
                targetHandIndex: null,
            },
        });
        store
            .getState()
            .applyPrivate({ protocolVersion: 1, sequence: 1, view: own });
        expect(store.getState().reveal).toBeNull();
    });
    it("Jack reveals privately without repeating snapshot extending expiry", () => {
        const own = privateView();
        own.ownHand[0].knownCard = card;
        store.getState().applyPublic({
            protocolVersion: 1,
            sequence: 1,
            view: publicView(),
            events: [
                {
                    type: EventType.AbilityResolved,
                    playerId: "host",
                    handIndex: 0,
                },
            ],
            presentation: {
                action: Action.ResolveJackAbility,
                playerId: "host",
                handIndex: 0,
                targetPlayerId: null,
                targetHandIndex: null,
            },
        });
        store
            .getState()
            .applyPrivate({ protocolVersion: 1, sequence: 1, view: own });
        const until = store.getState().reveal?.until;
        expect(until).toBeDefined();
        store
            .getState()
            .applyPrivate({ protocolVersion: 1, sequence: 2, view: own });
        expect(store.getState().reveal?.until).toBe(until);
    });
    it("King swap clears temporary reveals", () => {
        store.getState().applyPublic({
            protocolVersion: 1,
            sequence: 1,
            view: publicView(),
            events: [],
            presentation: null,
        });
        store.setState({
            reveal: { cards: { 0: card }, until: 5000, round: 1 },
        });
        store.getState().applyPublic({
            protocolVersion: 1,
            sequence: 2,
            view: publicView(),
            events: [],
            presentation: {
                action: Action.ResolveKingAbility,
                playerId: "host",
                handIndex: 0,
                targetPlayerId: "guest",
                targetHandIndex: 0,
            },
        });
        expect(store.getState().reveal).toBeNull();
    });
});
describe("presentation eligibility", () => {
    it("Done, caller and expired deadlines suppress reactions", () => {
        const v = {
            ...publicView(),
            phase: Phase.AwaitingReactionResolution,
            reactionWindowId: 7,
            reactionDeadlineUtc: new Date(5000).toISOString(),
        };
        expect(canReact(v, "host", 0)).toBe(true);
        expect(
            canReact({ ...v, reactionDonePlayerIds: ["host"] }, "host", 0),
        ).toBe(false);
        expect(canReact({ ...v, callerId: "guest" }, "host", 0)).toBe(false);
        expect(canReact(v, "host", 5000)).toBe(false);
    });
    it("shows persistent Queen dual ranks without local matching", () => {
        const v = {
            ...publicView(),
            discardPile: [{ ...card, rank: Rank.Ace }],
            queenReactionTargets: {
                queenRank: Rank.Queen,
                selectedCardRank: Rank.Seven,
                finalTopCard: card,
            },
        };
        expect(reactionRanks(v)).toEqual([12, 7]);
    });
    for (let count = 2; count <= 10; count++)
        it(`places ${count} players equally clockwise with local at bottom`, () => {
            for (let local = 0; local < count; local++) {
                const p = seatPositions(count, local);
                expect(p[local].x).toBeCloseTo(50);
                expect(p[local].y).toBeCloseTo(88);
                expect(
                    p.every(
                        (pos) =>
                            pos.x >= 9 &&
                            pos.x <= 91 &&
                            pos.y >= 12 &&
                            pos.y <= 88,
                    ),
                ).toBe(true);
                const next = p[(local + 1) % count];
                expect(next.x).toBeLessThanOrEqual(50.00001);
            }
        });
    it("validates server origins without credentials, paths or mixed content", () => {
        expect(serverOrigin("http://localhost:5050")).toBe(
            "http://localhost:5050",
        );
        for (const bad of [
            "ftp://server",
            "https://user:pass@server",
            "https://server/hubs/lobby",
            "https://server?token=x",
        ])
            expect(() => serverOrigin(bad)).toThrow("InvalidServerUrl");
    });
});
