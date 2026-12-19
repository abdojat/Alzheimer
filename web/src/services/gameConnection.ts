import type { SocialMethods } from "@/types/social";
import {
    HubConnectionBuilder,
    LogLevel,
    type HubConnection,
} from "@microsoft/signalr";
import { serverOrigin } from "@/lib/environment";
import { newCommandId } from "@/lib/commandId";
import { useGameStore } from "@/store/gameStore";
import {
    Action,
    type Command,
    type HubMethods,
    type LobbySnapshot,
    type PrivateUpdate,
    type PublicUpdate,
    type ReconnectSessionResponse,
} from "@/types/protocol";

const reconnectStorageKey = "alzheimer.reconnect.v1";
interface ReconnectCredential {
    roomCode: string;
    playerId: string;
    reconnectToken: string;
}
export class GameConnection {
    private hub: HubConnection | null = null;
    private starting: Promise<void> | null = null;
    private busy = false;
    private recovery: Promise<boolean> | null = null;
    private generation = 0;
    private account = "";
    get accountName() { return this.account; }
    private accountToken: string | null = null;
    private socialEvents = new Set<(kind: string) => void>();

    onSocial(listener: (kind: string) => void) {
        this.socialEvents.add(listener);
        return () => { this.socialEvents.delete(listener); };
    }
    private notifySocial(kind: string) {
        this.socialEvents.forEach(listener => listener(kind));
    }
    async social<K extends keyof SocialMethods>(
        method: K, ...args: SocialMethods[K]["args"]
    ): Promise<SocialMethods[K]["result"]> {
        await this.connect();
        const hub = this.hub;
        if (!hub || hub.state !== "Connected") throw Error("ConnectionLost");
        try {
            const result = await hub.invoke(method, ...args);
            if (hub !== this.hub) throw Error("ConnectionLost");
            if (method === "SignInV1") {
                this.accountToken = result.token;
                this.account = result.name;
            }
            if (method === "SignOutV1") {
                this.accountToken = null;
                this.account = "";
            }
            return result;
        } catch (error) {
            if (hub === this.hub && String(error).includes("SignInRequired")) {
                this.accountToken = null;
                this.account = "";
                this.notifySocial("expired");
            }
            throw error;
        }
    }
    joinInvite(id: string) {
        return this.exclusive(async () => {
            const room = await this.invoke("JoinInviteV1", id);
            this.saveRoomCredential(room);
            useGameStore.getState().setRoom(room);
            return room;
        });
    }
    private readCredential(): ReconnectCredential | null {
        if (typeof sessionStorage === "undefined") return null;
        try {
            const value = JSON.parse(sessionStorage.getItem(reconnectStorageKey) ?? "null");
            if (
                value &&
                typeof value.roomCode === "string" &&
                typeof value.playerId === "string" &&
                typeof value.reconnectToken === "string"
            ) return value as ReconnectCredential;
        } catch {}
        return null;
    }
    readCredentialPublic(): ReconnectCredential | null {
        return this.readCredential();
    }
    private writeCredential(credential: ReconnectCredential | null) {
        if (typeof sessionStorage === "undefined") return;
        if (credential) sessionStorage.setItem(reconnectStorageKey, JSON.stringify(credential));
        else sessionStorage.removeItem(reconnectStorageKey);
    }
    private saveRoomCredential(room: LobbySnapshot) {
        if (!room.localPlayerId || !room.reconnectToken) return;
        this.writeCredential({
            roomCode: room.code,
            playerId: room.localPlayerId,
            reconnectToken: room.reconnectToken,
        });
    }
    async connect() {
        if (this.starting) return this.starting;
        if (this.hub?.state === "Connected") return;
        const s = useGameStore;
        s.setState({ status: "connecting", error: null, notice: null });
        try {
            const hub = new HubConnectionBuilder()
                .withUrl(`${serverOrigin()}/hubs/lobby`, { timeout: 120000 })
                .configureLogging(LogLevel.Warning)
                .build();
            this.hub = hub;
            const generation = ++this.generation;
            const current = () => this.generation === generation;
            hub.on("RoomUpdated", (room: LobbySnapshot) => {
                if (current()) s.getState().setRoom(room);
            });
            hub.on("RoomClosed", () => {
                if (current()) {
                    s.getState().clearRoom("RoomClosed");
                    this.writeCredential(null);
                }
            });
            for (const event of ["MatchStartedV1", "GameStateUpdatedV1"])
                hub.on(event, (u: PublicUpdate) => {
                    if (current()) s.getState().applyPublic(u);
                });
            hub.on("GamePrivateStateUpdatedV1", (u: PrivateUpdate) => {
                if (current()) s.getState().applyPrivate(u);
            });
            hub.on("SocialChangedV1", (kind: string) => {
                if (current() && this.accountToken) this.notifySocial(kind);
            });
            hub.onclose(() => {
                if (current()) {
                    if (this.readCredential()) {
                        s.setState({ status: "reconnecting", error: null });
                        void this.recover();
                    } else {
                        s.getState().clearRoom("ConnectionLost");
                        s.setState({ status: "lost" });
                        if (this.accountToken) this.retrySocial(generation);
                    }
                }
            });
            this.starting = hub.start().then(async () => {
                if (current() && this.accountToken) {
                    try {
                        await hub.invoke("RestoreAccountV1", this.accountToken);
                        if (current()) this.notifySocial("refresh");
                    } catch {
                        if (current()) {
                            this.accountToken = null;
                            this.account = "";
                            this.notifySocial("expired");
                        }
                    }
                }
                if (current()) s.setState({ status: "connected" });
            });
            await this.starting;
        } catch (error) {
            useGameStore.setState({
                status: "failed",
                error:
                    error instanceof Error &&
                    ["MissingServerUrl", "InvalidServerUrl"].includes(
                        error.message,
                    )
                        ? error.message
                        : "ServerUnavailable",
            });
            throw error;
        } finally {
            this.starting = null;
        }
    }
    private retrySocial(generation: number) {
        setTimeout(() => {
            if (this.accountToken && this.generation === generation && !this.readCredential())
                void this.connect().catch(() => this.retrySocial(this.generation));
        }, 5000);
    }
    private invoke<K extends keyof HubMethods>(
        method: K,
        ...args: HubMethods[K]["args"]
    ): Promise<HubMethods[K]["result"]> {
        if (!this.hub || this.hub.state !== "Connected")
            return Promise.reject(new Error("ConnectionLost"));
        return this.hub.invoke(method, ...args);
    }
    private async exclusive<T>(run: () => Promise<T>): Promise<T | undefined> {
        if (this.busy) return;
        this.busy = true;
        useGameStore.setState({ pending: true, error: null });
        try {
            return await run();
        } catch {
            if (!useGameStore.getState().error)
                useGameStore.setState({ error: "RequestFailed" });
        } finally {
            this.busy = false;
            useGameStore.setState({ pending: false });
        }
    }
    create(deckCount: number, maxPlayers: number, name: string) {
        return this.exclusive(async () => {
            await this.connect();
            const room = await this.invoke(
                "CreateRoom",
                deckCount,
                maxPlayers,
                name.trim(),
            );
            this.saveRoomCredential(room);
            useGameStore.getState().setRoom(room);
        });
    }
    join(code: string, name: string) {
        return this.exclusive(async () => {
            await this.connect();
            const room = await this.invoke(
                "JoinRoom",
                code.trim(),
                name.trim(),
            );
            this.saveRoomCredential(room);
            useGameStore.getState().setRoom(room);
        });
    }
    leave() {
        return this.exclusive(async () => {
            try {
                await this.invoke("LeaveRoom");
            } finally {
                this.writeCredential(null);
                useGameStore.getState().clearRoom();
            }
        });
    }
    start() {
        return this.exclusive(async () => {
            const s = useGameStore.getState();
            if (
                !s.room?.players.some(
                    (p) => p.playerId === s.localPlayerId && p.isHost,
                )
            ) {
                useGameStore.setState({ error: "HostOnly" });
                return;
            }
            s.applyResponse(await this.invoke("StartMatchV1"));
        });
    }
    submit(
        action: Action,
        fields: Omit<
            Partial<Command>,
            "action" | "protocolVersion" | "commandId"
        > = {},
    ) {
        return this.exclusive(async () => {
            const s = useGameStore.getState();
            if (
                action === Action.ThrowReactionCard ||
                action === Action.MarkReactionDone
            ) {
                if (
                    fields.reactionWindowId !==
                        s.publicView?.reactionWindowId ||
                    s.publicView?.reactionDonePlayerIds.includes(
                        s.localPlayerId!,
                    )
                )
                    return;
            }
            const response = await this.invoke("SubmitGameplayCommandV1", {
                protocolVersion: 1,
                commandId: newCommandId(),
                action,
                ...fields,
            });
            useGameStore.getState().applyResponse(response);
            const currentResponse =
                response.stateSequence ===
                useGameStore.getState().privateSequence;
            if (
                response.accepted &&
                currentResponse &&
                action === Action.PeekInitialCards
            )
                useGameStore
                    .getState()
                    .revealCards([
                        fields.firstHandIndex!,
                        fields.secondHandIndex!,
                    ]);
            if (
                response.accepted &&
                currentResponse &&
                action === Action.ResolveJackAbility
            )
                useGameStore.getState().revealCards([fields.handIndex!]);
            return response;
        });
    }
    recover(): Promise<boolean> {
        if (this.recovery) return this.recovery;
        const session = useGameStore.getState();
        if (this.hub?.state === "Connected" && session.status === "connected" && session.room)
            return Promise.resolve(true);
        this.recovery = (async () => {
            const credential = this.readCredential();
            if (!credential) {
                useGameStore.setState({ status: "lost" });
                return false;
            }

            const maxAttempts = 7;
            for (let attempt = 0; attempt < maxAttempts; attempt++) {
                try {
                    await this.connect();
                    if (this.readCredential()?.reconnectToken !== credential.reconnectToken) return false;
                    useGameStore.setState({ status: "reconnecting" });
                    const response: ReconnectSessionResponse = await this.invoke(
                        "ResumeSessionV1",
                        {
                            protocolVersion: 1,
                            roomCode: credential.roomCode,
                            playerId: credential.playerId,
                            reconnectToken: credential.reconnectToken,
                        },
                    );
                    if (this.readCredential()?.reconnectToken !== credential.reconnectToken) return false;
                    if (!response.accepted) {
                        if (response.errorCode === "SessionExpired") {
                            this.writeCredential(null);
                            useGameStore.getState().clearRoom("RoomClosed");
                            useGameStore.setState({ status: "expired" });
                            return false;
                        }
                        if (response.errorCode !== "AlreadyConnected" && response.errorCode !== "ReconnectRateLimited") {
                            this.writeCredential(null);
                            useGameStore.getState().clearRoom("RoomClosed");
                            useGameStore.setState({
                                status: "failed",
                                error: response.errorCode ?? "ReconnectionFailed",
                            });
                            return false;
                        }
                    } else {
                        this.applyRecovery(response, credential);
                        return true;
                    }
                } catch {
                    if (this.readCredential()?.reconnectToken !== credential.reconnectToken) return false;
                    useGameStore.setState({ status: "reconnecting" });
                }
                if (attempt + 1 === maxAttempts) break;
                const delay = Math.min(30000, 2000 * 2 ** attempt);
                await new Promise((resolve) => setTimeout(resolve, delay));
                if (this.readCredential()?.reconnectToken !== credential.reconnectToken) return false;
            }
            useGameStore.setState({
                status: "failed",
                error: "ReconnectionFailed",
            });
            return false;
        })().finally(() => {
            this.recovery = null;
        });
        return this.recovery;
    }

    private applyRecovery(response: ReconnectSessionResponse, credential: ReconnectCredential) {
        if (response.reconnectToken) {
            this.writeCredential({ ...credential, reconnectToken: response.reconnectToken });
        }
        const store = useGameStore.getState();
        if (response.lobby) store.setRoom(response.lobby);
        if (response.publicView && response.stateSequence !== null) {
            store.applyPublic({
                protocolVersion: 1,
                sequence: response.stateSequence,
                view: response.publicView,
                events: [],
                presentation: null,
            });
        }
        if (response.privateView && response.stateSequence !== null) {
            store.applyPrivate({
                protocolVersion: 1,
                sequence: response.stateSequence,
                view: response.privateView,
            });
        }
        useGameStore.setState({
            status: "connected",
            error: null,
            notice: "ConnectionRestored",
        });
    }
    async disconnect() {
        ++this.generation;
        const hub = this.hub;
        this.hub = null;
        this.writeCredential(null);
        if (hub) await hub.stop();
        useGameStore.getState().clearRoom();
        useGameStore.setState({ status: "idle" });
    }
}
// App lifetime, never tied to a route/component effect cleanup.
export const gameConnection = new GameConnection();

if (typeof window !== "undefined") {
    window.setTimeout(() => {
        if (gameConnection.readCredentialPublic()) void gameConnection.recover();
    }, 0);
    document.addEventListener("visibilitychange", () => {
        if (document.visibilityState === "visible"
            && gameConnection.readCredentialPublic())
            void gameConnection.recover();
    });
}
