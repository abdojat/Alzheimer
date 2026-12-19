"use client";
import { Friends } from "./friends";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect } from "react";
import { useLocale, useTranslations } from "next-intl";
import { useTheme } from "next-themes";
import { Moon, Settings, Sun, Languages } from "lucide-react";
import { Button } from "@/components/ui/button";
import { useGameStore } from "@/store/gameStore";
import { usePreferencesStore } from "@/store/preferencesStore";
export function Shell() {
    const t = useTranslations();
    const locale = useLocale();
    const path = usePathname();
    const router = useRouter();
    const { resolvedTheme, setTheme } = useTheme();
    const status = useGameStore((s) => s.status);
    const error = useGameStore((s) => s.error);
    const notice = useGameStore((s) => s.notice);
    const reduced = usePreferencesStore((s) => s.reducedAnimations);
    useEffect(() => {
        document.documentElement.dataset.reducedMotion = String(reduced);
    }, [reduced]);
    useEffect(() => {
        document.documentElement.lang = locale;
        document.documentElement.dir = locale === "ar" ? "rtl" : "ltr";
    }, [locale]);
    function language() {
        const next = locale === "ar" ? "en" : "ar";
        usePreferencesStore.getState().update({ locale: next });
        router.replace(path.replace(/^\/(en|ar)/, `/${next}`));
    }
    return (
        <>
            <header className="site-header">
                <Link className="brand" href={`/${locale}`}>
                    <img
                        src="/images/alzheimer-party.svg"
                        alt=""
                        width="40"
                        height="40"
                    />
                    <span>
                        Alzheimer<small>{t("brandLine")}</small>
                    </span>
                </Link>
                <nav>
                    <Friends />
                    <span className={`connection ${status}`} role="status">
                        {t(`connection.${status}`)}
                    </span>
                    <Button
                        variant="ghost"
                        onClick={language}
                        aria-label={t("language")}
                    >
                        <Languages size={18} />
                        {locale === "en" ? "العربية" : "English"}
                    </Button>
                    <Button
                        variant="ghost"
                        onClick={() =>
                            setTheme(
                                resolvedTheme === "dark" ? "light" : "dark",
                            )
                        }
                        aria-label={t("theme")}
                    >
                        <Sun size={18} />
                        <Moon size={14} />
                    </Button>
                    <Link
                        className="icon-link"
                        href={`/${locale}/settings`}
                        aria-label={t("settings")}
                    >
                        <Settings size={20} />
                    </Link>
                </nav>
            </header>
            {(error || notice) && (
                <div className="message" role="alert">
                    {t.has(`errors.${error ?? notice}`)
                        ? t(`errors.${error ?? notice}`)
                        : t("errors.Rejected")}
                    <Button
                        variant="ghost"
                        onClick={() =>
                            useGameStore.setState({ error: null, notice: null })
                        }
                    >
                        {t("dismiss")}
                    </Button>
                </div>
            )}
        </>
    );
}
