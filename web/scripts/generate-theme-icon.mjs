// Render the shared vector emblem for Unity/Android; run from web with Node.
import { chromium } from "playwright";
import { readFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
const source = new URL("../public/images/alzheimer-blue.svg", import.meta.url);
const output = new URL("../../client/Alzheimer.Client/Assets/Art/Icons/AlzheimerBlueAppIcon.png", import.meta.url);
const browser = await chromium.launch();
try {
    const page = await browser.newPage({ viewport: { width: 1024, height: 1024 } });
    await page.setContent('<style>html,body{margin:0;width:1024px;height:1024px}svg{width:1024px;height:1024px;display:block}</style>' + await readFile(source, "utf8"));
    await page.screenshot({ path: fileURLToPath(output), omitBackground: true });
} finally { await browser.close(); }
