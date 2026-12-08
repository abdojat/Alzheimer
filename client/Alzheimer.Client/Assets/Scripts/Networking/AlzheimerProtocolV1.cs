using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace Alzheimer.Client.Networking
{
    public enum GameplayActionV1
    {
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
        MarkReactionDone = 11
    }

    public enum GamePhaseV1
    {
        WaitingForInitialPeeks = 0,
        AwaitingDraw = 1,
        AwaitingDrawResolution = 2,
        AwaitingAbilityResolution = 3,
        AwaitingPostResolutionDecision = 4,
        AwaitingReactionResolution = 5,
        FinalPhase = 6,
        RoundCompleted = 7
    }

    public enum DrawResolutionOptionV1
    {
        Discard = 0,
        Replace = 1,
        ActivateAbility = 2
    }

    public enum CardRankV1
    {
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
        King = 13
    }

    public enum CardSuitV1
    {
        None = 0,
        Clubs = 1,
        Diamonds = 2,
        Hearts = 3,
        Spades = 4
    }

    public enum CardKnowledgeV1
    {
        Unknown = 0,
        KnownToOwner = 1
    }

    public enum RoundCompletionReasonV1
    {
        FinalTurnsCompleted = 0,
        DrawPileExhausted = 1
    }

    [Serializable]
    public sealed class LobbyPlayerV1
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("isHost")] public bool IsHost;
        [JsonProperty("isConnected")] public bool IsConnected = true;
        [JsonProperty("connectionGeneration")] public int ConnectionGeneration;
    }

    [Serializable]
    public sealed class LobbySnapshotV1
    {
        [JsonProperty("code")] public string Code;
        [JsonProperty("deckCount")] public int DeckCount;
        [JsonProperty("maxPlayers")] public int MaxPlayers;
        [JsonProperty("players")] public LobbyPlayerV1[] Players;
        [JsonProperty("localPlayerId")] public string LocalPlayerId;
        [JsonProperty("reconnectToken")] public string ReconnectToken;
        [JsonProperty("matchId")] public string MatchId;
        [JsonProperty("isPaused")] public bool IsPaused;
        [JsonProperty("recoveryDeadlineUtc")] public DateTimeOffset? RecoveryDeadlineUtc;
        [JsonProperty("updateSequence")] public long UpdateSequence;
    }

    [Serializable]
    public sealed class ReconnectSessionRequestV1
    {
        [JsonProperty("protocolVersion")] public int ProtocolVersion = 1;
        [JsonProperty("roomCode")] public string RoomCode;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("reconnectToken")] public string ReconnectToken;
    }

    [Serializable]
    public sealed class ReconnectSessionResponseV1
    {
        [JsonProperty("protocolVersion")] public int ProtocolVersion;
        [JsonProperty("accepted")] public bool Accepted;
        [JsonProperty("errorCode")] public string ErrorCode;
        [JsonProperty("reconnectToken")] public string ReconnectToken;
        [JsonProperty("lobby")] public LobbySnapshotV1 Lobby;
        [JsonProperty("publicView")] public PublicGameViewV1 PublicView;
        [JsonProperty("privateView")] public PlayerGameViewV1 PrivateView;
        [JsonProperty("matchId")] public string MatchId;
        [JsonProperty("stateSequence")] public long? StateSequence;
        [JsonProperty("recoveryDeadlineUtc")] public DateTimeOffset? RecoveryDeadlineUtc;
    }

    [Serializable]
    public sealed class CardViewV1
    {
        [JsonProperty("physicalCardId")] public string PhysicalCardId;
        [JsonProperty("rank")] public CardRankV1 Rank;
        [JsonProperty("suit")] public CardSuitV1 Suit;
    }

    [Serializable]
    public sealed class CardSlotViewV1
    {
        [JsonProperty("handIndex")] public int HandIndex;
        [JsonProperty("knowledge")] public CardKnowledgeV1 Knowledge;
        [JsonProperty("knownCard")] public CardViewV1 KnownCard;
    }

    [Serializable]
    public sealed class PublicPlayerViewV1
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("displayName")] public string DisplayName;
        [JsonProperty("handCount")] public int HandCount;
        [JsonProperty("cumulativeScore")] public int CumulativeScore;
        [JsonProperty("roundPenaltyPoints")] public int RoundPenaltyPoints;
    }

    [Serializable]
    public sealed class QueenReactionTargetsViewV1
    {
        [JsonProperty("queenRank")] public CardRankV1 QueenRank;
        [JsonProperty("selectedCardRank")] public CardRankV1 SelectedCardRank;
        [JsonProperty("finalTopCard")] public CardViewV1 FinalTopCard;
    }

    [Serializable]
    public sealed class PlayerRoundScoreViewV1
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("baseScore")] public int BaseScore;
        [JsonProperty("adjustedRoundScore")] public int AdjustedRoundScore;
        [JsonProperty("cumulativeScore")] public int CumulativeScore;
    }

    [Serializable]
    public sealed class RoundEndHandViewV1
    {
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("cards")] public CardViewV1[] Cards;
    }

    [Serializable]
    public sealed class RoundCompletionViewV1
    {
        [JsonProperty("roundNumber")] public int RoundNumber;
        [JsonProperty("reason")] public RoundCompletionReasonV1 Reason;
        [JsonProperty("callerId")] public string CallerId;
        [JsonProperty("scores")] public PlayerRoundScoreViewV1[] Scores;
        [JsonProperty("revealedHands")] public RoundEndHandViewV1[] RevealedHands;
        [JsonProperty("requiredFinalTurnPlayerIds")] public string[] RequiredFinalTurnPlayerIds;
        [JsonProperty("pendingFinalTurnPlayerIds")] public string[] PendingFinalTurnPlayerIds;
    }

    [Serializable]
    public sealed class PublicGameViewV1
    {
        [JsonProperty("phase")] public GamePhaseV1 Phase;
        [JsonProperty("hostPlayerId")] public string HostPlayerId;
        [JsonProperty("activePlayerId")] public string ActivePlayerId;
        [JsonProperty("callerId")] public string CallerId;
        [JsonProperty("deckCount")] public int DeckCount;
        [JsonProperty("drawPileCount")] public int DrawPileCount;
        [JsonProperty("players")] public PublicPlayerViewV1[] Players;
        [JsonProperty("discardPile")] public CardViewV1[] DiscardPile;
        [JsonProperty("queenReactionTargets")] public QueenReactionTargetsViewV1 QueenReactionTargets;
        [JsonProperty("reactionWindowId")] public long? ReactionWindowId;
        [JsonProperty("reactionDeadlineUtc")] public DateTimeOffset? ReactionDeadlineUtc;
        [JsonProperty("reactionDonePlayerIds")] public string[] ReactionDonePlayerIds;
        [JsonProperty("requiredFinalTurnPlayerIds")] public string[] RequiredFinalTurnPlayerIds;
        [JsonProperty("pendingFinalTurnPlayerIds")] public string[] PendingFinalTurnPlayerIds;
        [JsonProperty("isFinalTurnMode")] public bool IsFinalTurnMode;
        [JsonProperty("roundNumber")] public int RoundNumber;
        [JsonProperty("lastCompletedRound")] public RoundCompletionViewV1 LastCompletedRound;
        [JsonProperty("matchCompleted")] public bool MatchCompleted;
        [JsonProperty("winnerPlayerIds")] public string[] WinnerPlayerIds;
    }

    [Serializable]
    public sealed class PlayerGameViewV1
    {
        [JsonProperty("public")] public PublicGameViewV1 Public;
        [JsonProperty("ownHand")] public CardSlotViewV1[] OwnHand;
        [JsonProperty("pendingDrawnCard")] public CardViewV1 PendingDrawnCard;
        [JsonProperty("availableDrawResolutions")] public DrawResolutionOptionV1[] AvailableDrawResolutions;
        [JsonProperty("abilityDeadlineUtc")] public DateTimeOffset? AbilityDeadlineUtc;
        [JsonProperty("canCallAlzheimer")] public bool CanCallAlzheimer;
        [JsonProperty("canEndTurn")] public bool CanEndTurn;
    }

    public enum GameEventTypeV1
    {
        InitialCardsPeeked, TurnStarted, CardDrawn, DrawnCardDiscarded, HandCardReplaced,
        AbilityWindowOpened, AbilityResolved, AbilityExpired, ReactionWindowStarted,
        AlzheimerCalled, TurnEnded, ReactionCardThrown, IncorrectReactionThrow,
        ReactionDone, ReactionWindowCompleted, RoundCompleted, RoundStarted, MatchCompleted
    }

    [Serializable]
    public sealed class GameEventV1
    {
        [JsonProperty("type")] public GameEventTypeV1 Type;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("handIndex")] public int? HandIndex;
    }

    [Serializable]
    public sealed class PresentationActionV1
    {
        [JsonProperty("action")] public GameplayActionV1 Action;
        [JsonProperty("playerId")] public string PlayerId;
        [JsonProperty("handIndex")] public int? HandIndex;
        [JsonProperty("targetPlayerId")] public string TargetPlayerId;
        [JsonProperty("targetHandIndex")] public int? TargetHandIndex;
    }

    [Serializable]
    public sealed class GamePublicUpdateV1
    {
        [JsonProperty("events")] public GameEventV1[] Events;
        [JsonProperty("presentation")] public PresentationActionV1 Presentation;
        [JsonProperty("protocolVersion")] public int ProtocolVersion;
        [JsonProperty("sequence")] public long Sequence;
        [JsonProperty("view")] public PublicGameViewV1 View;
    }

    [Serializable]
    public sealed class GamePrivateUpdateV1
    {
        [JsonProperty("protocolVersion")] public int ProtocolVersion;
        [JsonProperty("sequence")] public long Sequence;
        [JsonProperty("view")] public PlayerGameViewV1 View;
    }

    [Serializable]
    public sealed class StartMatchResponseV1
    {
        [JsonProperty("protocolVersion")] public int ProtocolVersion;
        [JsonProperty("stateSequence")] public long? StateSequence;
        [JsonProperty("accepted")] public bool Accepted;
        [JsonProperty("errorCode")] public string ErrorCode;
        [JsonProperty("publicView")] public PublicGameViewV1 PublicView;
        [JsonProperty("privateView")] public PlayerGameViewV1 PrivateView;
    }

    [Serializable]
    public sealed class GameCommandResponseV1
    {
        [JsonProperty("events")] public GameEventV1[] Events;
        [JsonProperty("protocolVersion")] public int ProtocolVersion;
        [JsonProperty("stateSequence")] public long? StateSequence;
        [JsonProperty("commandId")] public Guid? CommandId;
        [JsonProperty("accepted")] public bool Accepted;
        [JsonProperty("errorCode")] public string ErrorCode;
        [JsonProperty("publicView")] public PublicGameViewV1 PublicView;
        [JsonProperty("privateView")] public PlayerGameViewV1 PrivateView;
    }

    [Serializable]
    public sealed class GameplayCommandV1
    {
        [JsonProperty("protocolVersion")] public int ProtocolVersion = 1;
        [JsonProperty("commandId")] public Guid CommandId;
        [JsonProperty("action")] public GameplayActionV1 Action;
        [JsonProperty("firstHandIndex")] public int? FirstHandIndex;
        [JsonProperty("secondHandIndex")] public int? SecondHandIndex;
        [JsonProperty("handIndex")] public int? HandIndex;
        [JsonProperty("targetPlayerId")] public string TargetPlayerId;
        [JsonProperty("targetHandIndex")] public int? TargetHandIndex;
        [JsonProperty("reactionWindowId")] public long? ReactionWindowId;

        public static GameplayCommandV1 Create(GameplayActionV1 action)
        {
            return new GameplayCommandV1
            {
                CommandId = Guid.NewGuid(),
                Action = action
            };
        }

        public static GameplayCommandV1 CreateReactionThrow(int handIndex, long reactionWindowId)
        {
            var command = Create(GameplayActionV1.ThrowReactionCard);
            command.HandIndex = handIndex;
            command.ReactionWindowId = reactionWindowId;
            return command;
        }
    }

    [Serializable]
    internal sealed class NegotiateResponseV1
    {
        [JsonProperty("connectionToken")] public string ConnectionToken;
        [JsonProperty("accessToken")] public string AccessToken;
    }

    public sealed class SignalRFrameParser
    {
        private const int MaximumFrameBytes = 1024 * 1024;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private readonly List<byte> _frameBytes = new List<byte>();

        public IReadOnlyList<string> Append(byte[] bytes, int count)
        {
            if (bytes == null)
                throw new ArgumentNullException(nameof(bytes));
            if (count < 0 || count > bytes.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            var frames = new List<string>();
            for (var i = 0; i < count; i++)
            {
                if (bytes[i] == 0x1e)
                {
                    frames.Add(StrictUtf8.GetString(_frameBytes.ToArray()));
                    _frameBytes.Clear();
                    continue;
                }

                _frameBytes.Add(bytes[i]);
                if (_frameBytes.Count > MaximumFrameBytes)
                    throw new InvalidOperationException("SignalR frame exceeded the maximum supported size.");
            }

            return frames;
        }

        public void Reset()
        {
            _frameBytes.Clear();
        }
    }

    [Serializable]
    internal sealed class HubInvocationV1
    {
        [JsonProperty("type")] public int Type;
        [JsonProperty("invocationId")] public string InvocationId;
        [JsonProperty("target")] public string Target;
        [JsonProperty("arguments")] public object[] Arguments;
        [JsonProperty("result")] public object Result;
        [JsonProperty("error")] public string Error;
    }
}
