import { test, expect, type Page } from "@playwright/test";
async function peek(page: Page) {
    const hand = page.locator('[data-local="true"] .playing-card');
    await expect(hand).toHaveCount(4);
    await hand.nth(0).click();
    await hand.nth(1).click();
    await page
        .getByRole("button", { name: "Peek at two selected cards" })
        .click();
}
test("two browsers play ordinary turns, score a round, and receive the next deal", async ({
    browser,
}) => {
    const a = await browser.newContext();
    const b = await browser.newContext();
    const host = await a.newPage();
    const guest = await b.newPage();
    const errors: string[] = [];
    host.on("pageerror", (e) => errors.push(e.message));
    guest.on("pageerror", (e) => errors.push(e.message));
    await host.goto("/en/lobby");
    await guest.goto("/en/lobby");
    await host.getByLabel("Your name").fill("Host");
    await host
        .getByRole("button", { name: "Create room", exact: true })
        .click();
    const code = await host.getByTestId("room-code").innerText();
    await guest.getByLabel("Your name").fill("Guest");
    await guest.getByLabel("Room code").fill(code);
    await guest.getByRole("button", { name: "Join room", exact: true }).click();
    await expect(host.getByText("Guest", { exact: true })).toBeVisible();
    await host.getByRole("button", { name: "Start game" }).click();
    await expect(host).toHaveURL(/\/game$/);
    await expect(guest).toHaveURL(/\/game$/);
    const readCredential = () => guest.evaluate(() => JSON.parse(
        sessionStorage.getItem("alzheimer.reconnect.v1") ?? "null",
    ));
    const originalSeat = await readCredential();
    await guest.reload();
    await expect(guest.locator('[data-local="true"] .playing-card')).toHaveCount(4);
    await expect.poll(async () => (await readCredential())?.reconnectToken)
        .not.toBe(originalSeat.reconnectToken);
    expect(await readCredential()).toMatchObject({
        roomCode: code,
        playerId: originalSeat.playerId,
    });
    await peek(host);
    await peek(guest);
    await expect(host.locator('[data-local="false"] .face')).toHaveCount(0);
    await host.locator(".draw-pile button").click();
    await host
        .getByRole("button", { name: "Discard drawn card", exact: true })
        .click();
    await host.getByRole("button", { name: "End turn", exact: true }).click();
    await host.getByRole("button", { name: "Done", exact: true }).click();
    await expect(
        host.getByRole("button", { name: "Throw selected card", exact: true }),
    ).toHaveCount(0);
    await guest.getByRole("button", { name: "Done", exact: true }).click();
    await guest.locator(".draw-pile button").click();
    await guest.locator('[data-local="true"] .playing-card').nth(2).click();
    await guest
        .getByRole("button", { name: "Replace selected card", exact: true })
        .click();
    await expect(
        guest.locator('[data-local="true"] .playing-card').nth(2),
    ).not.toHaveClass(/face/);
    await guest
        .getByRole("button", { name: "Call Alzheimer", exact: true })
        .click();
    await expect(
        host.getByText("Guest called Alzheimer!", { exact: true }),
    ).toBeVisible();
    await host.locator(".draw-pile button").click();
    await host
        .getByRole("button", { name: "Discard drawn card", exact: true })
        .click();
    await expect(
        host.getByRole("button", { name: "Call Alzheimer", exact: true }),
    ).toHaveCount(0);
    await host.getByRole("button", { name: "End turn", exact: true }).click();
    await expect(host.getByRole("dialog")).toBeVisible();
    await expect(guest.getByRole("dialog")).toBeVisible();
    await expect(
        host.getByRole("columnheader", { name: "Round score", exact: true }),
    ).toBeVisible();
    await expect(host.locator(".results-table tbody")).toHaveText(
        (await guest.locator(".results-table tbody").textContent())!,
    );
    await expect(host.locator(".result-hand .face")).toHaveCount(8);
    await host.getByRole("button", { name: "Continue", exact: true }).click();
    await guest.getByRole("button", { name: "Continue", exact: true }).click();
    await expect(host.locator(".game-topbar")).toContainText("Round 2");
    await expect(host.locator('[data-local="true"] .face')).toHaveCount(0);
    await peek(host);
    await peek(guest);
    await host.screenshot({
        path: "test-results/table-desktop.png",
        fullPage: true,
    });
    await host.setViewportSize({ width: 844, height: 390 });
    await host.screenshot({
        path: "test-results/table-landscape.png",
        fullPage: true,
    });
    await host.setViewportSize({ width: 390, height: 844 });
    await host.screenshot({
        path: "test-results/table-portrait.png",
        fullPage: true,
    });
    await b.close();
    await host.waitForTimeout(500);
    await expect(host).toHaveURL(/\/game$/);
    await expect(host.locator("body")).not.toContainText("room closed");
    expect(errors).toEqual([]);
    await a.close();
});
test("Arabic renders RTL while table geometry and cards keep LTR", async ({
    page,
}) => {
    await page.goto("/ar");
    await expect(page.locator("html")).toHaveAttribute("dir", "rtl");
    await page.screenshot({path: "test-results/landing-arabic.png", fullPage: true});
    await expect(
        page.getByRole("link", { name: "العب الآن", exact: true }),
    ).toBeVisible();
    await page.getByRole("link", { name: "العب الآن", exact: true }).click();
    const nameInput = page.getByLabel("اسمك");
    await expect(nameInput).toBeVisible();
    await expect(nameInput).toHaveAttribute("dir", "auto");
    await nameInput.fill("اللاعب أحمد [متصل]");
    await expect(nameInput).toHaveValue("اللاعب أحمد [متصل]");
    await nameInput.fill("3bdojat_14");
    await expect(nameInput).toHaveValue("3bdojat_14");

    const codeInput = page.getByLabel("رمز الغرفة");
    await expect(codeInput).toHaveAttribute("dir", "ltr");
    await codeInput.fill("012345");
    await expect(codeInput).toHaveValue("012345");
    await expect(page.locator("select").first()).toHaveAttribute("dir", "ltr");

    const samples = [
        "عدد الرزم (1-4)",
        "عدد اللاعبين (2-10)",
        "رمز الغرفة: 012345",
        "اللاعب (Ahmed)",
        "اللاعب (3bdojat_14)",
        "النقاط: 100",
        "النسبة: 50%",
        "الوقت المتبقي (30 ثانية)",
        "اللاعب أحمد [متصل]",
        "العربية / English",
    ];
    await page.evaluate((logicalStrings) => {
        const preview = document.createElement("section");
        preview.dataset.testid = "rtl-text-preview";
        preview.lang = "ar";
        preview.dir = "rtl";
        Object.assign(preview.style, {
            position: "fixed",
            zIndex: "9999",
            top: "12px",
            right: "12px",
            width: "min(520px, calc(100vw - 24px))",
            padding: "16px",
            background: "#fff3dc",
            color: "#172c24",
            font: "20px/1.5 sans-serif",
        });
        for (const logicalString of logicalStrings) {
            const line = document.createElement("p");
            for (const part of logicalString.split(/(\d+-\d+)/g)) {
                if (/^\d+-\d+$/.test(part)) {
                    const range = document.createElement("bdi");
                    range.dir = "ltr";
                    range.textContent = part;
                    line.append(range);
                } else {
                    line.append(document.createTextNode(part));
                }
            }
            line.style.margin = "0";
            line.style.color = "inherit";
            preview.append(line);
        }
        document.body.append(preview);
    }, samples);
    const preview = page.getByTestId("rtl-text-preview");
    await expect(preview.locator("p")).toHaveCount(samples.length);
    for (const [index, sample] of samples.entries()) {
        await expect(preview.locator("p").nth(index)).toHaveText(sample);
    }
    await expect(preview.locator("p").first()).toHaveCSS(
        "color",
        "rgb(23, 44, 36)",
    );
    expect(await preview.evaluate((element) => {
        const lines = [...element.children].map((line) => line.getBoundingClientRect());
        return lines.every((line, index) =>
            line.width <= element.clientWidth
            && (index === 0 || lines[index - 1].bottom <= line.top)
        );
    })).toBe(true);
    await page.screenshot({
        path: "test-results/rtl-text-regression-arabic.png",
        fullPage: false,
    });
});
