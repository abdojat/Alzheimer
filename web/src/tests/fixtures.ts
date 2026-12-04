import {
    Phase,
    Rank,
    Suit,
    type PublicView,
    type PrivateView,
    type Card,
} from "@/types/protocol";
export const card: Card = {
    physicalCardId: "private-card",
    rank: Rank.Seven,
    suit: Suit.Hearts,
};
export const publicView = (): PublicView => ({
    phase: Phase.AwaitingDraw,
    hostPlayerId: "host",
    activePlayerId: "host",
    callerId: null,
    deckCount: 1,
    drawPileCount: 45,
    players: [
        {
            playerId: "host",
            displayName: "Host",
            handCount: 4,
            cumulativeScore: 0,
            roundPenaltyPoints: 0,
        },
        {
            playerId: "guest",
            displayName: "Guest",
            handCount: 4,
            cumulativeScore: 0,
            roundPenaltyPoints: 0,
        },
    ],
    discardPile: [],
    queenReactionTargets: null,
    reactionWindowId: null,
    reactionDeadlineUtc: null,
    reactionDonePlayerIds: [],
    requiredFinalTurnPlayerIds: [],
    pendingFinalTurnPlayerIds: [],
    isFinalTurnMode: false,
    roundNumber: 1,
    lastCompletedRound: null,
    matchCompleted: false,
    winnerPlayerIds: [],
});
export const privateView = (): PrivateView => ({
    public: publicView(),
    ownHand: Array.from({ length: 4 }, (_, i) => ({
        handIndex: i,
        knowledge: 0,
        knownCard: null,
    })),
    pendingDrawnCard: null,
    availableDrawResolutions: [],
    abilityDeadlineUtc: null,
    canCallAlzheimer: false,
    canEndTurn: false,
});
export const room = {
    code: "012345",
    deckCount: 1,
    maxPlayers: 4,
    localPlayerId: "host",
    players: [
        { playerId: "host", displayName: "Host", isHost: true },
        { playerId: "guest", displayName: "Guest", isHost: false },
    ],
};
