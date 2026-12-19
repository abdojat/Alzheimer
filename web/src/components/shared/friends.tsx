"use client";
import { useEffect, useRef, useState } from "react";
import * as Dialog from "@radix-ui/react-dialog";
import { ArrowLeft, Bell, MessageCircle, Search, Send, Users, X } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useRouter } from "next/navigation";
import { gameConnection as client } from "@/services/gameConnection";
import { useGameStore } from "@/store/gameStore";
import { usePreferencesStore } from "@/store/preferencesStore";
import type { ChatLine, FriendAction, Inbox } from "@/types/social";
import { Button } from "@/components/ui/button";

export function Friends() {
    const t = useTranslations("social");
    const locale = useLocale();
    const router = useRouter();
    const room = useGameStore(s => s.room);
    const playing = useGameStore(s => !!s.publicView);
    const pending = useGameStore(s => s.pending);
    const [open, setOpen] = useState(false);
    const [register, setRegister] = useState(false);
    const [me, setMe] = useState(client.accountName);
    const [inbox, setInbox] = useState<Inbox | null>(null);
    const [found, setFound] = useState<string[] | null>(null);
    const [peer, setPeer] = useState<string | null>(null); // "" is the current table
    const [lines, setLines] = useState<ChatLine[]>([]);
    const [tableUnread, setTableUnread] = useState(0);
    const [busy, setBusy] = useState(false);
    const [note, setNote] = useState("");
    const [alert, setAlert] = useState("");
    const [revision, refresh] = useState(0);
    const [chatRevision, refreshChat] = useState(0);
    const [visible, setVisible] = useState(true);
    const log = useRef<HTMLDivElement>(null);
    const invited = inbox?.invites ?? [];
    const contacts = inbox?.contacts ?? [];
    const count = invited.length + tableUnread + contacts.reduce((n, c) =>
        n + c.unread + Number(c.justAccepted || c.status === "incoming"), 0);
    const canInvite = room && !playing && room.players.length < room.maxPlayers;

    function reset() {
        setInbox(null);
        setMe("");
        setFound(null);
        setPeer(null);
        setLines([]);
        setTableUnread(0);
        setAlert("");
    }
    function select(name: string | null) {
        setPeer(name);
        setLines([]);
        setNote("");
        setFound(null);
    }
    function toggle(value: boolean) {
        setOpen(value);
        select(null);
        setAlert("");
    }
    function report(error: unknown) {
        const code = String(error).match(/HubException: (\w+)/)?.[1];
        setNote(code && t.has(code) ? t(code) : t("failed"));
    }
    async function run(work: () => Promise<void>) {
        if (busy) return;
        setBusy(true);
        setNote("");
        try { await work(); }
        catch (error) { report(error); }
        finally { setBusy(false); refresh(n => n + 1); }
    }

    useEffect(() => {
        const change = () => setVisible(!document.hidden);
        change();
        document.addEventListener("visibilitychange", change);
        return () => document.removeEventListener("visibilitychange", change);
    }, []);
    useEffect(() => client.onSocial(kind => {
        if (kind === "expired") {
            reset();
            setAlert(t("SignInRequired"));
            return;
        }
        if (kind === "table") {
            if (!useGameStore.getState().room) return;
            if (!(open && visible && peer === "")) setTableUnread(n => n + 1);
        } else refresh(n => n + 1);
        if (["message", "sent", "table", "refresh"].includes(kind))
            refreshChat(n => n + 1);
        if (["message", "request", "accepted", "invite", "table"].includes(kind)) {
            const text = t("notice_" + kind);
            if (!open || peer !== null) setAlert(text);
            if (document.hidden && typeof Notification !== "undefined" && Notification.permission === "granted") {
                try { new Notification("Alzheimer", { body: text, tag: "alzheimer-" + kind }); }
                catch { /* Some mobile browsers require a service worker. */ }
            }
        }
    }), [open, peer, visible, t]);
    useEffect(() => {
        if (!alert) return;
        const timer = setTimeout(() => setAlert(""), 4500);
        return () => clearTimeout(timer);
    }, [alert]);
    useEffect(() => {
        setTableUnread(0);
        if (!room && peer === "") select(null);
    }, [room?.code]);
    useEffect(() => {
        if (!me) return;
        let active = true;
        void client.social("SocialInboxV1").then(result => {
            if (!active) return;
            setInbox(result);
            if (peer && !result.contacts.some(c => c.name === peer && c.status === "friend"))
                select(null);
        }).catch(error => { if (active) report(error); });
        return () => { active = false; };
    }, [me, open, revision, peer, visible, room?.code, room?.players.length]);
    useEffect(() => {
        if (!invited.length) return;
        const timer = setInterval(() => refresh(n => n + 1), 15000);
        return () => clearInterval(timer);
    }, [invited.length]);
    useEffect(() => {
        if (!open || !visible || !me || peer === null) return;
        let active = true;
        void client.social("MessagesV1", peer).then(result => {
            if (!active) return;
            setLines(result);
            if (!peer) setTableUnread(0);
            else refresh(n => n + 1);
        }).catch(error => { if (active) report(error); });
        return () => { active = false; };
    }, [me, open, visible, peer, chatRevision]);
    useEffect(() => {
        if (log.current) log.current.scrollTop = log.current.scrollHeight;
    }, [lines]);

    const friend = (name: string, action: FriendAction) => run(async () => {
        await client.social("FriendV1", name, action);
        setFound(null);
    });
    const invite = (name: string) => run(async () => {
        await client.social("InviteV1", name);
        setNote(t("invited", { name }));
    });
    const [permission, setPermission] = useState(false);
    useEffect(() => setPermission(typeof Notification !== "undefined" && Notification.permission === "default"), [open]);

    return <Dialog.Root open={open} onOpenChange={toggle}>
        <Dialog.Trigger asChild>
            <Button className="friends-trigger" variant="ghost" aria-label={t("title")}>
                <Users size={20} /><span>{t("title")}</span>
                {count > 0 && <b aria-live="polite">{count}</b>}
            </Button>
        </Dialog.Trigger>
        {!open && alert && <button className="friends-toast" onClick={() => toggle(true)}>
            <Bell size={18}/><span role="status">{alert}</span>
        </button>}
        <Dialog.Portal>
            <Dialog.Overlay className="friends-shade" />
            <Dialog.Content className="friends-panel" dir={locale === "ar" ? "rtl" : "ltr"} aria-describedby={undefined}>
                <div className="friends-row friends-header">
                    {peer !== null && <button aria-label={t("back")} onClick={() => select(null)}><ArrowLeft /></button>}
                    <Dialog.Title>{peer === null ? t("title") : peer || t("table")}</Dialog.Title>
                    {me && peer === null && <bdi>@{me}</bdi>}
                    <Dialog.Close aria-label={t("close")}><X /></Dialog.Close>
                </div>
                {(note || alert) && <div role="status" className="friends-note">{note || alert}</div>}
                {!me ? <form className="friends-body" onSubmit={e => {
                    e.preventDefault();
                    const data = new FormData(e.currentTarget);
                    void run(async () => {
                        const account = await client.social("SignInV1", String(data.get("name")).trim(),
                            String(data.get("password")), register);
                        setMe(account.name);
                        usePreferencesStore.getState().update({ name: account.name });
                    });
                }}>
                    <h3>{t(register ? "register" : "login")}</h3>
                    <p>{t("intro")}</p>
                    <label>{t("username")}<input name="name" autoComplete="username" dir="auto" minLength={3} maxLength={20} required /></label>
                    <label>{t("password")}<input name="password" type="password" dir="auto" autoComplete={register ? "new-password" : "current-password"} minLength={10} maxLength={128} required /></label>
                    <p>{t("requirements")}</p>
                    <div className="friends-row">
                        <Button type="submit" disabled={busy}>{t(register ? "register" : "login")}</Button>
                        <Button variant="secondary" disabled={busy} onClick={() => {setRegister(!register); setNote("");}}>
                            {t(register ? "login" : "register")}
                        </Button>
                    </div>
                </form> : peer !== null ? <>
                    <div className="friends-body friends-log" role="log" ref={log}>
                        {!lines.length && <p>{t("startChat")}</p>}
                        {lines.map((line, i) => <div className={line.sender === me ? "mine" : ""} key={i}>
                            <small><bdi>{line.sender}</bdi> · {new Date(line.sentAt).toLocaleTimeString(locale, {hour:"2-digit", minute:"2-digit"})}</small>
                            <div dir="auto">{line.body}</div>
                        </div>)}
                    </div>
                    <form className="friends-row friends-compose" key={peer} onSubmit={e => {
                        e.preventDefault();
                        const input = e.currentTarget.elements.namedItem("message") as HTMLInputElement;
                        const body = input.value;
                        if (!body.trim()) return;
                        void run(async () => {
                            await client.social("SendMessageV1", peer, body);
                            if (input.value === body) input.value = "";
                            refreshChat(n => n + 1);
                            input.focus();
                        });
                    }}>
                        <input name="message" aria-label={t("message")} placeholder={t("message")} dir="auto" maxLength={500} required />
                        <Button type="submit" aria-label={t("send")} disabled={busy}><Send size={20}/></Button>
                    </form>
                </> : <div className="friends-body">
                    <form className="friends-row" onSubmit={e => {
                        e.preventDefault();
                        const prefix = String(new FormData(e.currentTarget).get("prefix")).trim();
                        void run(async () => setFound(await client.social("FindPlayersV1", prefix)));
                    }}>
                        <input name="prefix" dir="auto" minLength={2} maxLength={20} required
                            placeholder={t("search")} aria-label={t("search")} onChange={() => setFound(null)} />
                        <Button disabled={busy} type="submit" aria-label={t("find")}><Search size={20}/></Button>
                    </form>
                    {found?.length === 0 && <p>{t("none")}</p>}
                    {found?.map(name => <div key={name} className="friends-row contact">
                        <bdi>{name}</bdi>
                        {contacts.some(c => c.name === name) ? <small>{t("listed")}</small> :
                            <Button disabled={busy} onClick={() => friend(name, "request")}>{t("add")}</Button>}
                    </div>)}
                    {room && <Button className="table-chat" variant="secondary" onClick={() => select("")}>
                        <MessageCircle size={18}/>{t("table")} {tableUnread || ""}
                    </Button>}
                    {invited.map(i => <div className="contact" key={i.id}>
                        <p>{t("invitation", {name:i.from, code:i.code})}</p>
                        <div className="friends-row">
                            <Button disabled={!!room || busy || pending} onClick={() => run(async () => {
                                if (!await client.joinInvite(i.id)) { setNote(t("InviteExpired")); return; }
                                toggle(false);
                                router.push("/" + locale + "/lobby");
                            })}>{t("join")}</Button>
                            <Button variant="secondary" disabled={busy} onClick={() => run(() => client.social("DeclineInviteV1", i.id))}>{t("decline")}</Button>
                        </div>
                    </div>)}
                    {contacts.filter(c => c.status !== "friend").map(c => <div className="contact" key={c.name}>
                        <p>{t(c.status, {name:c.name})}</p>
                        <div className="friends-row">
                            {c.status === "incoming" && <Button disabled={busy} onClick={() => friend(c.name, "accept")}>{t("accept")}</Button>}
                            <Button disabled={busy} variant="secondary" onClick={() => friend(c.name, c.status === "incoming" ? "decline" : "cancel")}>
                                {t(c.status === "incoming" ? "decline" : "cancel")}
                            </Button>
                        </div>
                    </div>)}
                    <h3>{t("list")}</h3>
                    {!contacts.some(c => c.status === "friend") && <p>{t("empty")}</p>}
                    {contacts.some(c => c.status === "friend") && !room && <p>{t("hint")}</p>}
                    {contacts.filter(c => c.status === "friend").map(c => <div className="contact" key={c.name}>
                        {c.justAccepted && <button className="friends-link" onClick={() => friend(c.name, "seen")}>
                            {t("accepted", {name:c.name})} ×
                        </button>}
                        <div className="friends-row">
                            <button className="chat-name" onClick={() => {
                                if (c.justAccepted) void friend(c.name, "seen");
                                select(c.name);
                            }}>
                                <MessageCircle size={18}/><bdi>{c.name}</bdi>{c.unread > 0 && <b>{c.unread}</b>}
                            </button>
                            {canInvite && !c.atTable && <Button disabled={busy} onClick={() => invite(c.name)}>{t("invite")}</Button>}
                            <button aria-label={t("remove")} title={t("remove")} onClick={() => {
                                if (confirm(t("confirm", {name:c.name}))) void friend(c.name, "remove");
                            }}><X size={18}/></button>
                        </div>
                    </div>)}
                    <div className="friends-row friends-footer">
                        {permission && <button className="friends-link" onClick={() => run(async () => {
                            await Notification.requestPermission();
                            setPermission(Notification.permission === "default");
                        })}>{t("alerts")}</button>}
                        <button className="friends-link" disabled={busy} onClick={() => run(async () => {
                            await client.social("SignOutV1");
                            reset();
                        })}>{t("logout")}</button>
                    </div>
                </div>}
            </Dialog.Content>
        </Dialog.Portal>
    </Dialog.Root>;
}
