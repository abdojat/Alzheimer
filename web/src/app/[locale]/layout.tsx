import { NextIntlClientProvider } from "next-intl";
import { getMessages, setRequestLocale } from "next-intl/server";
import { notFound } from "next/navigation";
import { AppProviders } from "@/components/shared/app-providers";
import { Shell } from "@/components/shared/shell";
export default async function Layout({
    children,
    params,
}: {
    children: React.ReactNode;
    params: Promise<{ locale: string }>;
}) {
    const { locale } = await params;
    if (locale !== "en" && locale !== "ar") notFound();
    setRequestLocale(locale);
    return (
        <NextIntlClientProvider locale={locale} messages={await getMessages()}>
            <AppProviders>
                <div lang={locale} dir={locale === "ar" ? "rtl" : "ltr"}>
                    <Shell />
                    {children}
                </div>
            </AppProviders>
        </NextIntlClientProvider>
    );
}
