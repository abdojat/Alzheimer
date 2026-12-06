import { test, expect } from "@playwright/test";

for (const theme of ["light", "dark"]) {
    test(`party-paper surfaces and controls stay readable in ${theme} mode`, async ({ page }) => {
        await page.addInitScript((value) => localStorage.setItem("theme", value), theme);
        await page.goto("/en/lobby");
        await expect(page.locator("html")).toHaveClass(new RegExp(theme));
        await expect(page.locator("body")).toHaveCSS("background-color", "rgb(1, 93, 71)");
        const button = page.locator(".primary").first();
        await expect(button).toHaveCSS("background-color", "rgb(191, 196, 174)");
        await expect(button).toHaveCSS("color", "rgb(56, 70, 62)");
        await page.evaluate(() => document.fonts.ready);
        expect(await page.evaluate(() =>
            document.fonts.check('700 16px Fredoka', 'GAME')
            && document.fonts.check('400 16px "DM Sans"', 'Body text')
        )).toBe(true);
        expect(await button.evaluate(element => getComputedStyle(element).fontWeight)).toBe("600");
        await expect(button).toHaveCSS("border-radius", "999px");
        await page.getByLabel("Your name").fill("Theme check");
        await expect(button).toBeEnabled();
        await expect(button).toHaveCSS("background-color", "rgb(253, 85, 10)");
        await expect(button).toHaveCSS("color", "rgb(23, 44, 36)");
        await button.hover();
        await expect(button).toHaveCSS("background-color", "rgb(255, 117, 47)");
        await page.mouse.down();
        await expect(button).toHaveCSS("background-color", "rgb(255, 100, 31)");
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


test("Arabic local typography and reduced motion survive mobile settings navigation", async ({ page }) => {
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto("/ar");
    await expect(page.locator("html")).toHaveAttribute("dir", "rtl");
    await page.evaluate(() => document.fonts.ready);
    expect(await page.evaluate(() =>
        document.fonts.check('700 16px "Playpen Sans Arabic"', 'مرحبا')
        && document.fonts.check('500 16px "Playpen Sans Arabic"', 'مرحبا')
    )).toBe(true);
    expect(await page.locator(".brand").first().evaluate(element =>
        getComputedStyle(element).fontFamily
    )).toContain('"Playpen Sans Arabic"');
    const duration = await page.locator(".hero-art img").evaluate(el => getComputedStyle(el).animationDuration);
    expect(parseFloat(duration)).toBeLessThan(.001);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await page.screenshot({ path: "test-results/party-mobile-arabic.png", fullPage: true });
    await expect(page.locator("html")).toHaveAttribute("data-reduced-motion", "false");
    await page.locator('a[href="/ar/settings"]').click();
    await expect(page.getByRole("checkbox")).toHaveCount(3);
    await page.getByRole("checkbox").nth(1).check();
    await expect(page.locator("html")).toHaveAttribute("data-reduced-motion", "true");
    await page.screenshot({ path: "test-results/party-settings-arabic.png", fullPage: true });
});
