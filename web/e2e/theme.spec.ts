import { test, expect } from "@playwright/test";

for (const theme of ["light", "dark"]) {
    test(`blue-retro surfaces and controls stay readable in ${theme} mode`, async ({ page }) => {
        await page.addInitScript((value) => localStorage.setItem("theme", value), theme);
        await page.goto("/en/lobby");
        await expect(page.locator("html")).toHaveClass(new RegExp(theme));
        await expect(page.locator("body")).toHaveCSS("background-color", "rgb(30, 42, 68)");
        const button = page.locator(".primary").first();
        await expect(button).toHaveCSS("background-color", "rgb(191, 207, 221)");
        await expect(button).toHaveCSS("color", "rgb(107, 122, 140)");
        await page.getByLabel("Your name").fill("Theme check");
        await expect(button).toBeEnabled();
        await expect(button).toHaveCSS("background-color", "rgb(111, 175, 231)");
        await expect(button).toHaveCSS("color", "rgb(30, 42, 68)");
        await button.hover();
        await expect(button).toHaveCSS("background-color", "rgb(95, 163, 224)");
        await page.mouse.down();
        await expect(button).toHaveCSS("background-color", "rgb(79, 143, 201)");
        await page.mouse.move(0, 0);
        await page.mouse.up();
        const panel = page.locator(".panel").first();
        const contrast = await panel.evaluate((element) => {
            const luminance = (color: string) => {
                const values = color.match(/[\d.]+/g)!.slice(0, 3).map(Number).map(v => {
                    const c = v / 255;
                    return c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4;
                });
                return values[0] * .2126 + values[1] * .7152 + values[2] * .0722;
            };
            const style = getComputedStyle(element);
            const a = luminance(style.color), b = luminance(style.backgroundColor);
            return (Math.max(a,b) + .05) / (Math.min(a,b) + .05);
        });
        expect(contrast).toBeGreaterThanOrEqual(4.5);
        await page.screenshot({ path: `test-results/theme-${theme}.png`, fullPage: true });
    });
}
