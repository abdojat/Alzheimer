import createNextIntlPlugin from "next-intl/plugin";
import type { NextConfig } from "next";
const config: NextConfig = {
    reactStrictMode: true,
    output: "standalone",
    poweredByHeader: false,
};
export default createNextIntlPlugin("./src/config/i18n/request.ts")(config);
