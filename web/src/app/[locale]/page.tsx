"use client";
import Link from "next/link";
import { useLocale, useTranslations } from "next-intl";
import { Brain, Users, Sparkles } from "lucide-react";
export default function Home() {
    const t = useTranslations();
    const locale = useLocale();
    return (
        <main className="landing">
            <div className="hero-copy">
                <span className="eyebrow">{t("tagline")}</span>
                <h1>
                    {t("heroTitle")}
                    <em>{t("heroEmphasis")}</em>
                </h1>
                <p>{t("description")}</p>
                <Link
                    className="button primary large"
                    href={`/${locale}/lobby`}
                >
                    {t("playNow")}
                </Link>
                <a className="text-link" href="#how">
                    {t("howToPlay")}
                </a>
                <div className="hero-facts">
                    <span>
                        <Users size={18} /> {t("playersRange")}
                    </span>
                    <span>
                        <Brain size={18} /> {t("memory")}
                    </span>
                    <span>
                        <Sparkles size={18} /> {t("noLogin")}
                    </span>
                </div>
            </div>
            <div className="hero-art">
                <div className="art-orbit" />
                <img src="/images/alzheimer-party.svg" alt={t("artAlt")} />
                <div className="art-label">{t("gatherFriends")}</div>
            </div>
            <section id="how" className="how">
                <h2>{t("howToPlay")}</h2>
                <div className="how-grid">
                    {["remember", "resolve", "react", "call"].map((key) => (
                        <article key={key}>
                            <h3>{t(`how.${key}.title`)}</h3>
                            <p>{t(`how.${key}.body`)}</p>
                        </article>
                    ))}
                </div>
                <p>{t("values")}</p>
            </section>
        </main>
    );
}
