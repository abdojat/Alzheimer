// SignalR JSON uses camelCase properties and numeric C# enums. Protocol v1.
export enum Action {
    PeekInitialCards = 0,
    DrawCard = 1,
    DiscardDrawnCard = 2,
    ReplaceHandCard = 3,
    ActivateDrawnAbility = 4,
    ResolveJackAbility = 5,
    ResolveQueenAbility = 6,
    ResolveKingAbility = 7,
    CallAlzheimer = 8,
    EndTurn = 9,
    ThrowReactionCard = 10,
    MarkReactionDone = 11,
}
export enum Phase {
    WaitingForInitialPeeks = 0,
    AwaitingDraw = 1,
    AwaitingDrawResolution = 2,
    AwaitingAbilityResolution = 3,
    AwaitingPostResolutionDecision = 4,
    AwaitingReactionResolution = 5,
    FinalPhase = 6,
    RoundCompleted = 7,
}
export enum Resolution {
    Discard = 0,
    Replace = 1,
    ActivateAbility = 2,
}
export enum Rank {
    Joker = 0,
    Ace = 1,
    Two = 2,
    Three = 3,
    Four = 4,
    Five = 5,
    Six = 6,
    Seven = 7,
    Eight = 8,
    Nine = 9,
    Ten = 10,
    Jack = 11,
    Queen = 12,
    King = 13,
}
export enum Suit {
    None = 0,
    Clubs = 1,
    Diamonds = 2,
    Hearts = 3,
    Spades = 4,
}
export enum Knowledge {
    Unknown = 0,
    KnownToOwner = 1,
}
export enum EventType {
    InitialCardsPeeked = 0,
    TurnStarted = 1,
    CardDrawn = 2,
    DrawnCardDiscarded = 3,
    HandCardReplaced = 4,
    AbilityWindowOpened = 5,
    AbilityResolved = 6,
    AbilityExpired = 7,
    ReactionWindowStarted = 8,
    AlzheimerCalled = 9,
    TurnEnded = 10,
    ReactionCardThrown = 11,
    IncorrectReactionThrow = 12,
    ReactionDone = 13,
    ReactionWindowCompleted = 14,
    RoundCompleted = 15,
    RoundStarted = 16,
    MatchCompleted = 17,
}
export interface LobbyPlayer {
    playerId: string;
    displayName: string;
    isHost: boolean;
    isConnected?: boolean;
    connectionGeneration?: number;
}
export interface LobbySnapshot {
    code: string;
    deckCount: number;
    maxPlayers: number;
    players: LobbyPlayer[];
    localPlayerId: string | null;
    reconnectToken?: string | null;
    matchId?: string | null;
    isPaused?: boolean;
    recoveryDeadlineUtc?: string | null;
    updateSequence?: number;
}
export interface ReconnectSessionRequest {
    protocolVersion: 1;
    roomCode: string;
    playerId: string;
    reconnectToken: string;
}
export interface ReconnectSessionResponse {
    protocolVersion: number;
    accepted: boolean;
    errorCode: string | null;
    reconnectToken: string | null;
    lobby: LobbySnapshot | null;
    publicView: PublicView | null;
    privateView: PrivateView | null;
    matchId: string | null;
    stateSequence: number | null;
    recoveryDeadlineUtc: string | null;
}
export interface Card {
    physicalCardId: string;
    rank: Rank;
    suit: Suit;
}
export interface Slot {
    handIndex: number;
    knowledge: Knowledge;
    knownCard: Card | null;
}
export interface PublicPlayer {
    playerId: string;
    displayName: string;
    handCount: number;
    cumulativeScore: number;
    roundPenaltyPoints: number;
}
export interface RoundResults {
    roundNumber: number;
    reason: 0 | 1;
    callerId: string | null;
    scores: {
        playerId: string;
        baseScore: number;
        adjustedRoundScore: number;
        cumulativeScore: number;
    }[];
    revealedHands: { playerId: string; cards: Card[] }[];
    requiredFinalTurnPlayerIds: string[];
    pendingFinalTurnPlayerIds: string[];
}
export interface PublicView {
    phase: Phase;
    hostPlayerId: string;
    activePlayerId: string;
    callerId: string | null;
    deckCount: number;
    drawPileCount: number;
    players: PublicPlayer[];
    discardPile: Card[];
    queenReactionTargets: {
        queenRank: Rank;
        selectedCardRank: Rank;
        finalTopCard: Card;
    } | null;
    reactionWindowId: number | null;
    reactionDeadlineUtc: string | null;
    reactionDonePlayerIds: string[];
    requiredFinalTurnPlayerIds: string[];
    pendingFinalTurnPlayerIds: string[];
    isFinalTurnMode: boolean;
    roundNumber: number;
    lastCompletedRound: RoundResults | null;
    matchCompleted: boolean;
    winnerPlayerIds: string[];
}
export interface PrivateView {
    public: PublicView;
    ownHand: Slot[];
    pendingDrawnCard: Card | null;
    availableDrawResolutions: Resolution[];
    abilityDeadlineUtc: string | null;
    canCallAlzheimer: boolean;
    canEndTurn: boolean;
}
export interface GameEvent {
    type: EventType;
    playerId: string | null;
    handIndex: number | null;
}
export interface Presentation {
    action: Action;
    playerId: string;
    handIndex: number | null;
    targetPlayerId: string | null;
    targetHandIndex: number | null;
}
export interface PublicUpdate {
    protocolVersion: number;
    sequence: number;
    view: PublicView;
    events: GameEvent[];
    presentation: Presentation | null;
}
export interface PrivateUpdate {
    protocolVersion: number;
    sequence: number;
    view: PrivateView;
}
export interface Response {
    protocolVersion: number;
    stateSequence: number | null;
    accepted: boolean;
    errorCode: string | null;
    publicView: PublicView | null;
    privateView: PrivateView | null;
    commandId?: string | null;
    events?: GameEvent[];
}
export interface Command {
    protocolVersion: 1;
    commandId: string;
    action: Action;
    firstHandIndex?: number;
    secondHandIndex?: number;
    handIndex?: number;
    targetPlayerId?: string;
    targetHandIndex?: number;
    reactionWindowId?: number;
}
export interface HubMethods {
    JoinInviteV1: { args: [string]; result: LobbySnapshot };
    CreateRoom: { args: [number, number, string]; result: LobbySnapshot };
    JoinRoom: { args: [string, string]; result: LobbySnapshot };
    ResumeSessionV1: { args: [ReconnectSessionRequest]; result: ReconnectSessionResponse };
    LeaveRoom: { args: []; result: void };
    StartMatchV1: { args: []; result: Response };
    SubmitGameplayCommandV1: { args: [Command]; result: Response };
}
