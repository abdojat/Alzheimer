import { expect, it, vi } from "vitest";
import { newCommandId } from "@/lib/commandId";
it("creates fresh v4 UUIDs on HTTP LAN browsers without randomUUID", () => {
    vi.stubGlobal("crypto", {
        getRandomValues: (buffer: Uint8Array) => {
            for (let i = 0; i < buffer.length; i++) buffer[i] = i;
            return buffer;
        },
    });
    try {
        expect(newCommandId()).toBe("00010203-0405-4607-8809-0a0b0c0d0e0f");
    } finally {
        vi.unstubAllGlobals();
    }
});
