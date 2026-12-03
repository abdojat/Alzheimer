import { test, expect } from "@playwright/test";
import { HubConnectionBuilder } from "@microsoft/signalr";
test("real rooms render every seat and hand for 2–10 players", async ({
    page,
}) => {
    test.setTimeout(180000);
    for (let count = 2; count <= 10; count++) {
        await page.goto("/en/lobby");
        await page.getByLabel("Your name").fill("Browser Host");
        await page.getByLabel("Seats at the table").selectOption("10");
        await page
            .getByRole("button", { name: "Create room", exact: true })
            .click();
        const code = await page.getByTestId("room-code").innerText();
        const peers = Array.from({ length: count - 1 }, () =>
            new HubConnectionBuilder()
                .withUrl("http://localhost:5067/hubs/lobby")
                .build(),
        );
        try {
            for (let i = 0; i < peers.length; i++) {
                await peers[i].start();
                await peers[i].invoke("JoinRoom", code, `Peer ${i + 1}`);
            }
            await expect(page.locator(".roster li")).toHaveCount(count);
            await page.getByRole("button", { name: "Start game" }).click();
            await expect(page.locator(".player-seat")).toHaveCount(count);
            await expect(
                page.locator(".player-seat .playing-card"),
            ).toHaveCount(count * 4);
            await expect(
                page.locator('[data-local="false"] .face'),
            ).toHaveCount(0);
            await expect(page.locator(".table-wrap")).toHaveAttribute(
                "dir",
                "ltr",
            );
            if (count === 10) {
                for (const viewport of [
                    { width: 1280, height: 800 },
                    { width: 844, height: 390 },
                    { width: 390, height: 844 },
                ]) {
                    await page.setViewportSize(viewport);
                    const clipped = await page
                        .locator(".player-seat")
                        .evaluateAll((seats) =>
                            seats.some((seat) => {
                                const r = seat.getBoundingClientRect();
                                return r.left < 0 || r.right > innerWidth;
                            }),
                        );
                    expect(clipped).toBe(false);
                    const overlapping = await page.locator('.player-seat').evaluateAll(seats => {
                        const boxes = seats.map(seat => seat.getBoundingClientRect());
                        return boxes.some((a, i) => boxes.some((b, j) => i < j && Math.min(a.right,b.right)-Math.max(a.left,b.left) > 2 && Math.min(a.bottom,b.bottom)-Math.max(a.top,b.top) > 2));
                    });
                    expect(overlapping).toBe(false);
                    await page.screenshot({
                        path: `test-results/table-ten-${viewport.width}.png`,
                        fullPage: true,
                    });
                }
                await page.setViewportSize({ width: 1280, height: 720 });
            }
            page.once("dialog", (dialog) => dialog.accept());
            await page.getByRole("button", { name: "Leave room" }).click();
            await expect(page.getByText("Join a room to play.")).toBeVisible();
        } finally {
            await Promise.all(peers.map((peer) => peer.stop()));
        }
    }
});
