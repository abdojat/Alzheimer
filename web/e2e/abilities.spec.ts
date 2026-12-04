import { test, expect, type Page } from "@playwright/test";
async function done(host: Page, guest: Page) {
    await host.getByRole("button", { name: "Done", exact: true }).click();
    await guest.getByRole("button", { name: "Done", exact: true }).click();
}
test("real Jack, Queen, blind King and reaction drag through the authoritative hub", async ({
    browser,
}) => {
    const a = await browser.newContext(),
        b = await browser.newContext();
    const host = await a.newPage(),
        guest = await b.newPage();
    try {
        await host.goto("/en/lobby");
        await guest.goto("/en/lobby");
        await host.getByLabel("Your name").fill("Ability Host");
        await host
            .getByRole("button", { name: "Create room", exact: true })
            .click();
        const code = await host.getByTestId("room-code").innerText();
        await guest.getByLabel("Your name").fill("Ability Guest");
        await guest.getByLabel("Room code").fill(code);
        await guest
            .getByRole("button", { name: "Join room", exact: true })
            .click();
        await expect(host.locator(".roster li")).toHaveCount(2);
        await host.getByRole("button", { name: "Start game" }).click();
        for (const page of [host, guest]) {
            await expect(page).toHaveURL(/\/game$/);
            const own = page.locator('[data-local="true"] .playing-card');
            await own.nth(0).click();
            await own.nth(1).click();
            await page
                .getByRole("button", { name: "Peek at two selected cards" })
                .click();
        }
        await host.locator(".draw-pile button").click();
        await host
            .getByRole("button", { name: "Activate ability", exact: true })
            .click();
        await host.locator('[data-local="true"] .playing-card').nth(2).click();
        await host
            .getByRole("button", {
                name: "Jack · peek at your card",
                exact: true,
            })
            .click();
        await expect(
            host.locator('[data-local="true"] .playing-card').nth(2),
        ).toHaveClass(/face/);
        await expect(guest.locator('[data-local="false"] .face')).toHaveCount(
            0,
        );
        await host
            .getByRole("button", { name: "End turn", exact: true })
            .click();
        await done(host, guest);
        await guest.locator(".draw-pile button").click();
        await guest
            .getByRole("button", { name: "Activate ability", exact: true })
            .click();
        await guest.locator('[data-local="true"] .playing-card').nth(2).click();
        await guest
            .getByRole("button", {
                name: "Queen · discard your card",
                exact: true,
            })
            .click();
        await expect(
            guest.locator('[data-local="true"] .playing-card'),
        ).toHaveCount(3);
        await guest
            .getByRole("button", { name: "End turn", exact: true })
            .click();
        await expect(host.locator(".reaction-targets")).toContainText("Q /");
        await done(host, guest);
        await host.locator(".draw-pile button").click();
        await host
            .getByRole("button", { name: "Activate ability", exact: true })
            .click();
        await host.locator('[data-local="true"] .playing-card').nth(0).click();
        await host.locator('[data-local="false"] .playing-card').nth(1).click();
        await expect(
            host.getByRole("dialog", { name: "Confirm blind swap" }),
        ).toBeVisible();
        await expect(host.locator(".player-seat .selected")).toHaveCount(2);
        await host
            .getByRole("button", { name: "Confirm", exact: true })
            .click();
        await expect(host.getByRole("dialog")).toHaveCount(0);
        await expect(host.locator('[data-local="true"] .face')).toHaveCount(0);
        await expect(guest.locator('[data-local="true"] .face')).toHaveCount(0);
        await expect(guest.getByRole("dialog", { name: "Your card was switched" })).toBeVisible();
        await expect(host.locator(".swap-notice")).toContainText("Ability Host, card 1");
        await expect(guest.getByRole("dialog")).toContainText("Ability Guest, card 2");
        await guest.getByRole("button", { name: "Confirm", exact: true }).click();
        await expect(host.locator(".motion-card")).toHaveCount(2);
        await expect(host.locator(".motion-card")).toHaveCount(0, { timeout: 5000 });
        await host
            .getByRole("button", { name: "End turn", exact: true })
            .click();
        const card = host.locator('[data-local="true"] .playing-card').nth(0);
        const from = (await card.boundingBox())!;
        const to = (await host.locator("[data-discard-target]").boundingBox())!;
        await host.mouse.move(
            from.x + from.width / 2,
            from.y + from.height / 2,
        );
        await host.mouse.down();
        await host.mouse.move(to.x + to.width / 2, to.y + to.height / 2, {
            steps: 8,
        });
        await expect(host.locator(".gesture-preview")).toBeVisible();
        await host.mouse.up();
        await expect(host.locator(".gesture-preview")).toHaveCount(0);
        await expect
            .poll(() =>
                host.locator('[data-local="true"] .playing-card').count(),
            )
            .not.toBe(4);
        await expect(host.locator('[data-local="false"] .face')).toHaveCount(0);
    } finally {
        await a.close();
        await b.close();
    }
});
