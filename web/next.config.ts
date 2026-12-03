import createNextIntlPlugin from "next-intl/plugin";
import type { NextConfig } from "next";
import { existsSync } from "node:fs";
import { resolve } from "node:path";
import { loadEnvFile } from "node:process";

// Keep local web configuration at the repository root. Deployment variables
// and Next.js's web-local environment files retain precedence.
const rootEnvFile = resolve(__dirname, "../.env.local");
if (existsSync(rootEnvFile)) loadEnvFile(rootEnvFile);

const config: NextConfig = {
    reactStrictMode: true,
    output: "standalone",
    poweredByHeader: false,
};
export default createNextIntlPlugin("./src/config/i18n/request.ts")(config);
