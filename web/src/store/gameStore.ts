import { create } from "zustand";
import {
    Action,
    EventType,
    type Card,
    type LobbySnapshot,
    type PublicUpdate,
    type PrivateUpdate,
    type Response,
    type PublicView,
    type PrivateView,
    type Presentation,
} from "@/types/protocol";
export type ConnectionStatus =
    | "idle"
    | "connecting"
    | "connected"
    | "failed"
    | "lost"
    | "reconnecting"
    | "expired";
export interface Reveal {
    cards: Record<number, Card>;
    until: number;
    round: number;
}
interface Session {
    status: ConnectionStatus;
    room: LobbySnapshot | null;
    localPlayerId: string | null;
    publicView: PublicView | null;
    privateView: PrivateView | null;
    publicSequence: number;
    privateSequence: number;
    pending: boolean;
    error: string | null;
    notice: string | null;
    reveal: Reveal | null;
    presentation: Presentation | null;
    motionSequence: number;
    lastSwap: { sequence: number; presentation: Presentation } | null;
    lastEvents: PublicUpdate["events"];
    setRoom: (room: LobbySnapshot) => void;
    clearRoom: (notice?: string) => void;
    applyPublic: (update: PublicUpdate) => void;
    applyPrivate: (update: PrivateUpdate) => void;
    applyResponse: (response: Response) => void;
    revealCards: (indices: number[], now?: number) => void;
}
const empty = {
    room: null,
    localPlayerId: null,
    publicView: null,
    privateView: null,
    publicSequence: -1,
    privateSequence: -1,
    pending: false,
    reveal: null,
    presentation: null,
    motionSequence: -1,
    lastSwap: null,
    lastEvents: [],
};
export const useGameStore = create<Session>((set, get) => ({
    ...empty,
    status: "idle",
    error: null,
    notice: null,
    setRoom: (room) => {
        const old = get();
        if (room.localPlayerId)
            set({
                ...empty,
                room,
                localPlayerId: room.localPlayerId,
                error: null,
                notice: null,
            });
        else if (old.room?.code === room.code)
            set({ room: { ...room, localPlayerId: old.localPlayerId } });
    },
    clearRoom: (notice) => set({ ...empty, notice: notice ?? null }),
    applyPublic: (update) => {
        const s = get();
        if (
            !s.room ||
            update.protocolVersion !== 1 ||
            update.sequence <= s.publicSequence ||
            !update.view.players.some((p) => p.playerId === s.localPlayerId)
        )
            return;
        const restarted = !!s.publicView?.matchCompleted && !update.view.matchCompleted;
        set({
            publicView: update.view,
            publicSequence: update.sequence,
            presentation: update.presentation,
            motionSequence: update.sequence,
            lastEvents: update.events,
            ...(update.presentation?.action === Action.ResolveKingAbility
                ? { lastSwap: { sequence: update.sequence, presentation: update.presentation } }
                : restarted || s.publicView?.roundNumber !== update.view.roundNumber ? { lastSwap: null } : {}),
            ...(restarted || s.publicView?.roundNumber !== update.view.roundNumber ||
            update.presentation?.action === Action.ResolveKingAbility
                ? { reveal: null }
                : {}),
        });
    },
    applyPrivate: (update) => {
        const s = get();
        if (
            !s.room ||
            update.protocolVersion !== 1 ||
            update.sequence <= s.privateSequence ||
            !update.view.public.players.some(
                (p) => p.playerId === s.localPlayerId,
            )
        )
            return;
        set({ privateView: update.view, privateSequence: update.sequence });
        // Reveal only a fresh private identity; repeated snapshots never restart the timer.
        // Explicit Jack/peek/incorrect-throw response also handles already-known cards.
        const fresh = update.view.ownHand.filter(
            (slot) =>
                slot.knownCard &&
                s.privateView?.ownHand.find(
                    (old) => old.handIndex === slot.handIndex,
                )?.knownCard?.physicalCardId !== slot.knownCard.physicalCardId,
        );
        const revealEvent =
            s.publicSequence === update.sequence &&
            s.lastEvents.some(
                (e) =>
                    e.playerId === s.localPlayerId &&
                    (e.type === EventType.InitialCardsPeeked ||
                        e.type === EventType.IncorrectReactionThrow ||
                        (e.type === EventType.AbilityResolved &&
                            s.presentation?.action ===
                                Action.ResolveJackAbility)),
            );
        if (fresh.length && revealEvent)
            get().revealCards(fresh.map((slot) => slot.handIndex));
    },
    applyResponse: (response) => {
        if (response.protocolVersion !== 1) {
            set({ error: "UnsupportedProtocolVersion" });
            return;
        }
        if (response.stateSequence !== null) {
            if (response.publicView)
                get().applyPublic({
                    protocolVersion: 1,
                    sequence: response.stateSequence,
                    view: response.publicView,
                    events: response.events ?? [],
                    presentation: null,
                });
            if (response.privateView)
                get().applyPrivate({
                    protocolVersion: 1,
                    sequence: response.stateSequence,
                    view: response.privateView,
                });
        }
        if (!response.accepted)
            set({ error: response.errorCode ?? "Rejected" });
        const s = get();
        if (response.accepted && response.stateSequence === s.privateSequence) {
            const indices = (response.events ?? [])
                .filter(
                    (e) =>
                        e.playerId === s.localPlayerId &&
                        e.handIndex !== null &&
                        e.type === EventType.IncorrectReactionThrow,
                )
                .map((e) => e.handIndex!);
            if (indices.length) s.revealCards(indices);
        }
    },
    revealCards: (indices, now = Date.now()) => {
        const view = get().privateView;
        if (!view) return;
        const cards: Record<number, Card> = {};
        indices.forEach((i) => {
            const card = view.ownHand.find((s) => s.handIndex === i)?.knownCard;
            if (card) cards[i] = card;
        });
        if (Object.keys(cards).length)
            set({
                reveal: {
                    cards,
                    until: now + 5000,
                    round: view.public.roundNumber,
                },
            });
    },
}));
