import { readFileSync } from "node:fs";
import { expect, it } from "vitest";
import { Action, Phase, Rank, Suit, EventType } from "@/types/protocol";
// Compare to the real backend source rather than a second hand-written expected list.
function enumNames(path: string, name: string) {
    const source = readFileSync(new URL(path, import.meta.url), "utf8");
    const body = source.match(new RegExp(`enum ${name}\\s*\\{([^}]+)\\}`))?.[1];
    if (!body) throw new Error(`Missing C# enum ${name}`);
    return body
        .split(",")
        .map((s) => s.trim().split(/\s*=/)[0])
        .filter(Boolean);
}
it("matches C# action/phase/card/event numeric contracts", () => {
    for (const [file, name, actual] of [
        [
            "../../../server/Alzheimer.Server/GameplayProtocolV1.cs",
            "GameplayActionTypeV1",
            Action,
        ],
        ["../../../core/Alzheimer.Core/GameModels.cs", "GamePhase", Phase],
        [
            "../../../core/Alzheimer.Core/GameModels.cs",
            "GameEventType",
            EventType,
        ],
        ["../../../core/Alzheimer.Core/PlayingCard.cs", "CardRank", Rank],
        ["../../../core/Alzheimer.Core/PlayingCard.cs", "CardSuit", Suit],
    ] as const) {
        // fixtures live at web/src/tests, so repository root is three levels up.
        enumNames(file, name).forEach((label, index) =>
            expect(actual[index]).toBe(label),
        );
    }
});
