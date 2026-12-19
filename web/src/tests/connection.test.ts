import { beforeEach, expect, it, vi } from "vitest";
import { useGameStore } from "@/store/gameStore";
import { Action } from "@/types/protocol";
import { room, publicView, privateView } from "./fixtures";
const hub = vi.hoisted(() => ({
    state: "Disconnected",
    start: vi.fn(),
    stop: vi.fn(),
    invoke: vi.fn(),
    on: vi.fn(),
    onclose: vi.fn(),
}));
vi.mock("@microsoft/signalr", () => ({
    LogLevel: { Warning: 3 },
    HubConnectionBuilder: class {
        withUrl() {
            return this;
        }
        configureLogging() {
            return this;
        }
        build() {
            return hub;
        }
    },
}));
import { GameConnection } from "@/services/gameConnection";
beforeEach(() => {
    vi.clearAllMocks();
    sessionStorage.clear();
    process.env.NEXT_PUBLIC_ALZHEIMER_SERVER_URL = "http://localhost:5067";
    hub.state = "Disconnected";
    hub.start.mockImplementation(async () => {
        hub.state = "Connected";
    });
    hub.stop.mockResolvedValue(undefined);
    useGameStore.getState().clearRoom();
    useGameStore.setState({ error: null });
});
it("serializes concurrent starts and installs exactly one copy of each event handler", async () => {
    const client = new GameConnection();
    await Promise.all([client.connect(), client.connect()]);
    expect(hub.start).toHaveBeenCalledTimes(1);
    expect(hub.on.mock.calls.map((c) => c[0])).toEqual([
        "RoomUpdated",
        "RoomClosed",
        "MatchStartedV1",
        "GameStateUpdatedV1",
        "GamePrivateStateUpdatedV1",
        "SocialChangedV1",
    ]);
    await client.disconnect();
    expect(hub.stop).toHaveBeenCalledTimes(1);
});
it("invokes typed room methods with the actual positional argument contract", async () => {
    const client = new GameConnection();
    hub.invoke.mockResolvedValue(room);
    await client.create(2, 8, " Host ");
    expect(hub.invoke).toHaveBeenCalledWith("CreateRoom", 2, 8, "Host");
    expect(useGameStore.getState().localPlayerId).toBe("host");
    await client.leave();
    expect(hub.invoke).toHaveBeenCalledWith("LeaveRoom");
    expect(useGameStore.getState().room).toBeNull();
    await client.join(" 012345 ", "Guest");
    expect(hub.invoke).toHaveBeenCalledWith("JoinRoom", "012345", "Guest");
});
it("host-only start does not invoke hub for a guest", async () => {
    const client = new GameConnection();
    await client.connect();
    useGameStore.getState().setRoom({ ...room, localPlayerId: "guest" });
    await client.start();
    expect(hub.invoke).not.toHaveBeenCalled();
    expect(useGameStore.getState().error).toBe("HostOnly");
});
it("prevents duplicate in-flight commands and sends UUID plus current window", async () => {
    const client = new GameConnection();
    await client.connect();
    useGameStore.getState().setRoom(room);
    useGameStore.setState({
        publicView: { ...publicView(), reactionWindowId: 23 },
        privateView: privateView(),
    });
    let resolve!: (value: unknown) => void;
    hub.invoke.mockImplementation(
        () =>
            new Promise((r) => {
                resolve = r;
            }),
    );
    const first = client.submit(Action.ThrowReactionCard, {
        handIndex: 2,
        reactionWindowId: 23,
    });
    const duplicate = client.submit(Action.ThrowReactionCard, {
        handIndex: 2,
        reactionWindowId: 23,
    });
    expect(hub.invoke).toHaveBeenCalledTimes(1);
    const command = hub.invoke.mock.calls[0][1];
    expect(command).toMatchObject({
        protocolVersion: 1,
        action: 10,
        handIndex: 2,
        reactionWindowId: 23,
    });
    expect(command.commandId).toMatch(/^[a-f0-9-]{36}$/);
    expect(command).not.toHaveProperty("playerId");
    expect(command).not.toHaveProperty("rank");
    resolve({
        protocolVersion: 1,
        stateSequence: null,
        accepted: true,
        errorCode: null,
        publicView: null,
        privateView: null,
    });
    await Promise.all([first, duplicate]);
    expect(useGameStore.getState().pending).toBe(false);
});
it("blocks stale reaction payloads and irreversible Done before invocation", async () => {
    const client = new GameConnection();
    await client.connect();
    useGameStore.getState().setRoom(room);
    useGameStore.setState({
        publicView: { ...publicView(), reactionWindowId: 9 },
    });
    await client.submit(Action.ThrowReactionCard, {
        handIndex: 0,
        reactionWindowId: 8,
    });
    useGameStore.setState({
        publicView: {
            ...publicView(),
            reactionWindowId: 9,
            reactionDonePlayerIds: ["host"],
        },
    });
    await client.submit(Action.ThrowReactionCard, {
        handIndex: 0,
        reactionWindowId: 9,
    });
    expect(hub.invoke).not.toHaveBeenCalled();
});
it("connection loss clears membership and hidden state without reconnecting", async () => {
    const client = new GameConnection();
    await client.connect();
    useGameStore.getState().setRoom(room);
    useGameStore.setState({ privateView: privateView() });
    hub.onclose.mock.calls[0][0]();
    expect(useGameStore.getState().status).toBe("lost");
    expect(useGameStore.getState().privateView).toBeNull();
    expect(useGameStore.getState().notice).toBe("ConnectionLost");
    expect(hub.start).toHaveBeenCalledTimes(1);
});

it("keeps a healthy seat and retries when the old transport still owns it", async () => {
    vi.useFakeTimers();
    try {
        const client = new GameConnection();
        hub.invoke.mockResolvedValueOnce({ ...room, reconnectToken: "original-token" });
        await client.create(1, 2, "Host");
        expect(await client.recover()).toBe(true);
        expect(hub.invoke).toHaveBeenCalledTimes(1);

        hub.state = "Disconnected";
        hub.invoke
            .mockResolvedValueOnce({ accepted: false, errorCode: "AlreadyConnected" })
            .mockResolvedValueOnce({
                accepted: true,
                lobby: room,
                reconnectToken: "rotated-token",
                publicView: publicView(),
                privateView: privateView(),
                stateSequence: 6,
            });
        const recover = client.recover();
        await vi.advanceTimersByTimeAsync(2000);

        expect(await recover).toBe(true);
        expect(hub.invoke.mock.calls.filter(([method]) => method === "ResumeSessionV1")).toHaveLength(2);
        expect(client.readCredentialPublic()?.reconnectToken).toBe("rotated-token");
        expect(useGameStore.getState()).toMatchObject({ status: "connected", privateSequence: 6 });
    } finally {
        vi.useRealTimers();
    }
});

it("clears cached room state and credentials when recovery expires", async () => {
    const client = new GameConnection();
    hub.invoke.mockResolvedValueOnce({ ...room, reconnectToken: "expired-token" });
    await client.create(1, 2, "Host");
    useGameStore.setState({ privateView: privateView() });
    hub.state = "Disconnected";
    hub.invoke.mockResolvedValueOnce({ accepted: false, errorCode: "SessionExpired" });

    expect(await client.recover()).toBe(false);
    expect(client.readCredentialPublic()).toBeNull();
    expect(useGameStore.getState()).toMatchObject({ status: "expired", room: null, privateView: null });
});
