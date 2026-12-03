import {
    Phase,
    Rank,
    type PublicView,
    type PrivateView,
    type Card,
} from "@/types/protocol";
export const rankLabel = (rank: Rank) =>
    ["★", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K"][
        rank
    ];
export const suitLabel = (suit: number) => ["", "♣", "♦", "♥", "♠"][suit];
export function seatPositions(count: number, localIndex: number) {
    return Array.from({ length: count }, (_, index) => {
        // Screen coordinates: bottom -> left -> top -> right is clockwise.
        const angle =
            Math.PI / 2 +
            (((index - localIndex + count) % count) * 2 * Math.PI) / count;
        return { x: 50 + 41 * Math.cos(angle), y: 50 + 38 * Math.sin(angle) };
    });
}
export function reactionRanks(view: PublicView): Rank[] {
    return view.queenReactionTargets
        ? [
              ...new Set([
                  view.queenReactionTargets.queenRank,
                  view.queenReactionTargets.selectedCardRank,
              ]),
          ]
        : view.discardPile.length
          ? [view.discardPile[view.discardPile.length - 1].rank]
          : [];
}
export function canReact(view: PublicView, id: string, now: number): boolean {
    return (
        view.phase === Phase.AwaitingReactionResolution &&
        !view.callerId &&
        view.reactionWindowId !== null &&
        !view.reactionDonePlayerIds.includes(id) &&
        !!view.reactionDeadlineUtc &&
        Date.parse(view.reactionDeadlineUtc) > now
    );
}
export function visibleHandCard(
    view: PrivateView | null,
    index: number,
    reveal: {
        cards: Record<number, Card>;
        until: number;
        round: number;
    } | null,
    now: number,
): Card | undefined {
    const card = reveal?.cards[index];
    return card &&
        reveal.until > now &&
        reveal.round === view?.public.roundNumber &&
        view.ownHand.find((s) => s.handIndex === index)?.knownCard
            ?.physicalCardId === card.physicalCardId
        ? card
        : undefined;
}
