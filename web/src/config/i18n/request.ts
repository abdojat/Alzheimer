import { getRequestConfig } from "next-intl/server";
export default getRequestConfig(async ({ requestLocale }) => {
    const candidate = await requestLocale;
    const locale = candidate === "ar" ? "ar" : "en";
    return {
        locale,
        messages: (await import(`../../locales/${locale}.json`)).default,
    };
});
