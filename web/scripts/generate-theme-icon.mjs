// Rebuild the shared vector branding without changing existing Unity GUIDs.
import { chromium } from "@playwright/test";
import { readFile, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
const source = new URL("../public/images/alzheimer-party.svg", import.meta.url);
const icons = new URL("../../client/Alzheimer.Client/Assets/Art/Icons/", import.meta.url);
const browser = await chromium.launch();
try {
    const page = await browser.newPage({ viewport: { width: 1024, height: 1024 } });
    const svg = await readFile(source, "utf8");
    for (const [file, fraction, background] of [
        ["AlzheimerBlueAppIcon.png", 1, null], // Existing asset path is retained for GUID stability.
        ["AlzheimerAppIcon.png", 1, null],
        ["icon.png", 1, null],
        ["AlzheimerAdaptiveForeground.png", 2 / 3, null],
        ["AlzheimerAdaptiveBackground.png", 0, "#015D47"],
    ]) {
        const encoded = await page.evaluate(async ({ svg, fraction, background }) => {
            const canvas = document.createElement("canvas"); canvas.width = canvas.height = 1024;
            const context = canvas.getContext("2d");
            if (background) { context.fillStyle = background; context.fillRect(0, 0, 1024, 1024); }
            if (fraction) {
                const image = new Image(); image.src = "data:image/svg+xml;base64," + btoa(svg);
                await image.decode();
                const extent = 1024 * fraction, offset = (1024 - extent) / 2;
                context.drawImage(image, offset, offset, extent, extent);
            }
            return canvas.toDataURL("image/png").split(",")[1];
        }, { svg, fraction, background });
        const data = Buffer.from(encoded, "base64");
        await writeFile(new URL(file, icons), data);
        if (file === "AlzheimerBlueAppIcon.png") await writeFile(new URL("../public/images/alzheimer.png", import.meta.url), data);
    }
} finally { await browser.close(); }
