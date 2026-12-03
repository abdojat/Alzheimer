"use client";
import Link from "next/link";
import { useLocale, useTranslations } from "next-intl";
import { useGameStore } from "@/store/gameStore";
import { useGameActions } from "@/hooks/useGameActions";
import { RoundTable } from "@/components/game/RoundTable";
import { Button } from "@/components/ui/button";
export default function Game() {
    const t = useTranslations();
    const locale = useLocale();
    const view = useGameStore((s) => s.publicView);
    const room = useGameStore((s) => s.room);
    const pending = useGameStore((s) => s.pending);
    const actions = useGameActions();
    if (!view || !room)
        return (
            <main className="lobby-page panel">
                <h1>{t("noGame")}</h1>
                <Link className="button primary" href={`/${locale}/lobby`}>
                    {t("backLobby")}
                </Link>
            </main>
        );
    return (
        <main className="game-page">
            <div className="game-topbar">
                <span>
                    {t("round", { number: view.roundNumber })}
                    <small dir="ltr"> · {room.code}</small>
                </span>
                <Button
                    variant="ghost"
                    disabled={pending}
                    onClick={() => {
                        if (view.matchCompleted || confirm(t("leaveConfirm")))
                            void actions.leave();
                    }}
                >
                    {t("leaveRoom")}
                </Button>
            </div>
            <RoundTable />
        </main>
    );
}
