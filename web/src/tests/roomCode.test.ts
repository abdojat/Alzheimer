import { expect, it } from "vitest";
import { roomCodeInput } from "@/lib/roomCode";
it("preserves leading zeroes and limits numeric room codes to six digits", () => {
    expect(roomCodeInput("001234")).toBe("001234");
    expect(roomCodeInput("1234567")).toBe("123456");
    expect(roomCodeInput("a-01b23 c")).toBe("0123");
});
it("accepts Arabic and Persian numerals on localized keyboards", () => {
    expect(roomCodeInput("\u0660\u0661\u0662\u0663\u0664\u0665")).toBe("012345");
    expect(roomCodeInput("\u06f0\u06f1\u06f2\u06f3\u06f4\u06f5")).toBe("012345");
});
