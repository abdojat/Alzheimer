"use client";
import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useLocale, useTranslations } from "next-intl";
import { useQuery } from "@tanstack/react-query";
import { Crown, Users } from "lucide-react";
import { useGameStore } from "@/store/gameStore";
import { usePreferencesStore } from "@/store/preferencesStore";
import { useGameActions } from "@/hooks/useGameActions";
import { serverOrigin } from "@/lib/environment";
import { roomCodeInput } from "@/lib/roomCode";
import { Button } from "@/components/ui/button";
export default function Lobby() {
    const t = useTranslations();
    const locale = useLocale();
    const router = useRouter();
    const actions = useGameActions();
    const room = useGameStore((s) => s.room);
    const id = useGameStore((s) => s.localPlayerId);
    const game = useGameStore((s) => s.publicView);
    const pending = useGameStore((s) => s.pending);
    const status = useGameStore((s) => s.status);
    const name = usePreferencesStore((s) => s.name);
    const update = usePreferencesStore((s) => s.update);
    const [code, setCode] = useState("");
    const [decks, setDecks] = useState(1);
    const [players, setPlayers] = useState(4);
    const [hydrated, setHydrated] = useState(false);
    useEffect(() => setHydrated(true), []);
    useEffect(() => {
        if (game && room) router.replace(`/${locale}/game`);
    }, [game, room, locale, router]);
    const config = useQuery({
        queryKey: ["server-config"],
        queryFn: async () => {
            const response = await fetch(`${serverOrigin()}/api/config`, {
                signal: AbortSignal.timeout(120000),
                credentials: "include",
            });
            if (!response.ok) throw Error();
            return response.json() as Promise<{ maxPlayers: number }>;
        },
        enabled: status === "connected",
        staleTime: Infinity,
    });
    const disabled = !hydrated || pending || !name.trim();
    return (
        <main className="lobby-page">
            <div className="page-heading">
                <span className="eyebrow">{t("gatherFriends")}</span>
                <h1>{t("lobby")}</h1>
                <p>{t("lobbyIntro")}</p>
            </div>
            {room ? (
                <section className="panel room-panel">
                    <span className="eyebrow">{t("roomCode")}</span>
                    <strong
                        className="room-code"
                        data-testid="room-code"
                        dir="ltr"
                    >
                        {room.code}
                    </strong>
                    <p>{t("shareCode")}</p>
                    <ul className="roster">
                        {room.players.map((p) => (
                            <li key={p.playerId}>
                                <span>
                                    <Users size={18} />
                                    <bdi>{p.displayName}</bdi>
                                    {p.playerId === id && (
                                        <small>{t("you")}</small>
                                    )}
                                </span>
                                {p.isHost && (
                                    <span>
                                        <Crown size={18} />
                                        {t("host")}
                                    </span>
                                )}
                            </li>
                        ))}
                    </ul>
                    <p>
                        {t("roomSettings", {
                            decks: room.deckCount,
                            players: room.maxPlayers,
                        })}
                    </p>
                    <div className="actions">
                        <Button
                            disabled={
                                pending ||
                                room.players.length < 2 ||
                                !room.players.some(
                                    (p) => p.playerId === id && p.isHost,
                                )
                            }
                            onClick={() => actions.start()}
                        >
                            {t("startGame")}
                        </Button>
                        <Button
                            variant="secondary"
                            disabled={pending}
                            onClick={() => actions.leave()}
                        >
                            {t("leaveRoom")}
                        </Button>
                    </div>
                    {!room.players.some(
                        (p) => p.playerId === id && p.isHost,
                    ) && <p>{t("waitingHost")}</p>}
                </section>
            ) : (
                <section className="panel">
                    <label>
                        {t("displayName")}
                        <input
                            disabled={!hydrated || pending}
                            dir="auto"
                            autoComplete="nickname"
                            maxLength={24}
                            value={name}
                            onChange={(e) => update({ name: e.target.value })}
                        />
                    </label>
                    <div className="lobby-grid">
                        <div>
                            <h2>{t("createRoom")}</h2>
                            <label>
                                {t("deckCount")}
                                <select
                                    disabled={!hydrated || pending}
                                    dir="ltr"
                                    value={decks}
                                    onChange={(e) => setDecks(+e.target.value)}
                                >
                                    {[1, 2, 3, 4].map((n) => (
                                        <option key={n}>{n}</option>
                                    ))}
                                </select>
                            </label>
                            <label>
                                {t("maxPlayers")}
                                <select
                                    disabled={!hydrated || pending}
                                    dir="ltr"
                                    value={players}
                                    onChange={(e) =>
                                        setPlayers(+e.target.value)
                                    }
                                >
                                    {Array.from(
                                        { length: 9 },
                                        (_, i) => i + 2,
                                    ).map((n) => (
                                        <option key={n}>{n}</option>
                                    ))}
                                </select>
                            </label>
                            <Button
                                disabled={disabled}
                                onClick={() =>
                                    actions.create(decks, players, name)
                                }
                            >
                                {pending ? t("pleaseWait") : t("createRoom")}
                            </Button>
                        </div>
                        <div>
                            <h2>{t("joinRoom")}</h2>
                            <label>
                                {t("roomCode")}
                                <input
                                    disabled={!hydrated || pending}
                                    dir="ltr"
                                    type="text"
                                    inputMode="numeric"
                                    pattern="[0-9]{6}"
                                    autoComplete="off"
                                    maxLength={6}
                                    value={code}
                                    onChange={(e) =>
                                        setCode(roomCodeInput(e.target.value))
                                    }
                                    placeholder="123456"
                                />
                            </label>
                            <p>{t("joinHint")}</p>
                            <Button
                                variant="secondary"
                                disabled={disabled || code.trim().length !== 6}
                                onClick={() => actions.join(code, name)}
                            >
                                {pending ? t("pleaseWait") : t("joinRoom")}
                            </Button>
                        </div>
                    </div>
                </section>
            )}
            <p className="footnote">
                {t("guestNotice")}
                {config.isError && ` ${t("errors.ConfigUnavailable")}`}
            </p>
        </main>
    );
}
