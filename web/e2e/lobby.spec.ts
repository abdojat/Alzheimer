import { test, expect } from "@playwright/test";
test("two browser sessions share a real authoritative lobby", async ({
    browser,
}) => {
    const a = await browser.newContext();
    const b = await browser.newContext();
    const host = await a.newPage();
    const guest = await b.newPage();
    await host.goto("/en/lobby");
    await guest.goto("/en/lobby");
    await host.getByLabel("Your name").fill("Browser Host");
    await host
        .getByRole("button", { name: "Create room", exact: true })
        .click();
    const code = await host.getByTestId("room-code").innerText();
    expect(code).toMatch(/^[0-9]{6}$/);
    await expect(guest.getByLabel("Room code")).toHaveAttribute("inputmode", "numeric");
    await guest.getByLabel("Your name").fill("Browser Guest");
    await guest.getByLabel("Room code").fill(code);
    await guest.getByRole("button", { name: "Join room", exact: true }).click();
    await expect(
        host.getByText("Browser Guest", { exact: true }),
    ).toBeVisible();
    await expect(
        guest.getByRole("button", { name: "Start game" }),
    ).toBeDisabled();
    await expect(
        host.getByRole("button", { name: "Start game" }),
    ).toBeEnabled();
    await guest.getByRole("button", { name: "Leave room" }).click();
    await expect(
        host.getByRole("button", { name: "Start game" }),
    ).toBeDisabled();
    await a.close();
    await b.close();
});
