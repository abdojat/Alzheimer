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
} from "@/types/protocol";
export class GameConnection {
    private hub: HubConnection | null = null;
    private starting: Promise<void> | null = null;
    private busy = false;
    private generation = 0;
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
                if (current()) s.getState().clearRoom("RoomClosed");
            });
            for (const event of ["MatchStartedV1", "GameStateUpdatedV1"])
                hub.on(event, (u: PublicUpdate) => {
                    if (current()) s.getState().applyPublic(u);
                });
            hub.on("GamePrivateStateUpdatedV1", (u: PrivateUpdate) => {
                if (current()) s.getState().applyPrivate(u);
            });
            hub.onclose(() => {
                if (current()) {
                    s.getState().clearRoom("ConnectionLost");
                    s.setState({ status: "lost" });
                }
            });
            this.starting = hub.start().then(() => {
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
            useGameStore
                .getState()
                .setRoom(
                    await this.invoke(
                        "CreateRoom",
                        deckCount,
                        maxPlayers,
                        name.trim(),
                    ),
                );
        });
    }
    join(code: string, name: string) {
        return this.exclusive(async () => {
            await this.connect();
            useGameStore
                .getState()
                .setRoom(
                    await this.invoke(
                        "JoinRoom",
                        code.trim().toUpperCase(),
                        name.trim(),
                    ),
                );
        });
    }
    leave() {
        return this.exclusive(async () => {
            try {
                await this.invoke("LeaveRoom");
            } finally {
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
    async disconnect() {
        ++this.generation;
        const hub = this.hub;
        this.hub = null;
        if (hub) await hub.stop();
        useGameStore.getState().clearRoom();
        useGameStore.setState({ status: "idle" });
    }
}
// App lifetime, never tied to a route/component effect cleanup. No automatic reconnect.
export const gameConnection = new GameConnection();
