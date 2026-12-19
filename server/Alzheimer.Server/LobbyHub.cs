using Microsoft.AspNetCore.SignalR;

namespace Alzheimer.Server;

public sealed partial class LobbyHub(LobbyStore rooms, SocialStore social) : Hub
{
    public async Task<LobbySnapshot> CreateRoom(int deckCount, int maxPlayers, string playerName)
    {
        var room = rooms.Create(Context.ConnectionId, deckCount, maxPlayers, playerName);
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Clients.Group(room.Code).SendAsync("RoomUpdated", room with { LocalPlayerId = null, ReconnectToken = null });
        return room;
    }

    public async Task<LobbySnapshot> JoinRoom(string code, string playerName)
    {
        return await PublishJoin(await rooms.JoinAsync(Context.ConnectionId, code, playerName));
    }

    private async Task<LobbySnapshot> PublishJoin(LobbySnapshot room)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Code);
        await Clients.Group(room.Code).SendAsync("RoomUpdated", room with { LocalPlayerId = null, ReconnectToken = null });
        var currentGame = await rooms.GetCurrentGameSnapshotAsync(Context.ConnectionId);
        if (currentGame is not null)
        {
            await Clients.Client(Context.ConnectionId)
                .SendAsync("GameStateUpdatedV1", currentGame.PublicUpdate);
            foreach (var (connectionId, privateUpdate) in currentGame.PrivateUpdates)
                await Clients.Client(connectionId).SendAsync("GamePrivateStateUpdatedV1", privateUpdate);
        }
        return room;
    }

    public async Task LeaveRoom()
    {
        var result = await rooms.LeaveAsync(Context.ConnectionId);
        if (result is null) return;
        if (result.Snapshot is null)
        {
            await Clients.Group(result.Code).SendAsync("RoomClosed");
            foreach (var connectionId in result.ConnectionIdsToRemove)
                await Groups.RemoveFromGroupAsync(connectionId, result.Code);
        }
        else
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, result.Code);
            await Clients.Group(result.Code).SendAsync("RoomUpdated", result.Snapshot);
        }
    }

    public async Task<StartMatchResponseV1> StartMatchV1()
    {
        var (response, update) = await rooms.StartMatchAsync(Context.ConnectionId);
        if (update is not null)
            await PublishGameUpdate(update, "MatchStartedV1");
        return response;
    }

    public async Task<GameCommandResponseV1> SubmitGameplayCommandV1(GameplayCommandV1? command)
    {
        var outcome = await rooms.ExecuteCommandAsync(Context.ConnectionId, command);
        if (outcome.Update is not null)
            await PublishGameUpdate(outcome.Update, "GameStateUpdatedV1");
        return outcome.Response;
    }

    public async Task<ReconnectSessionResponseV1> ResumeSessionV1(ReconnectSessionRequestV1? request)
    {
        if (request is null)
            return new ReconnectSessionResponseV1(
                1, false, "InvalidReconnectRequest", null, null, null, null, null, null, null);

        var (response, update) = await rooms.ResumeSessionAsync(Context.ConnectionId, request);
        if (response.Accepted)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, request.RoomCode);
            if (response.Lobby is not null)
                await Clients.Group(request.RoomCode).SendAsync(
                    "RoomUpdated",
                    response.Lobby with { LocalPlayerId = null, ReconnectToken = null });
        }
        if (update is not null)
            await PublishGameUpdate(update, "GameStateUpdatedV1");
        return response;
    }

    private async Task PublishGameUpdate(GameStateUpdateBundle update, string publicEvent)
    {
        await Clients.Group(update.RoomCode).SendAsync(publicEvent, update.PublicUpdate);
        foreach (var (connectionId, privateUpdate) in update.PrivateUpdates)
        {
            await Clients.Client(connectionId).SendAsync("GamePrivateStateUpdatedV1", privateUpdate);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        rooms.SetAccount(Context.ConnectionId, null);
        var result = await rooms.HandleDisconnectAsync(Context.ConnectionId);
        if (result is not null)
        {
            if (result.Snapshot is null)
            {
                await Clients.Group(result.Code).SendAsync("RoomClosed");
                foreach (var connectionId in result.ConnectionIdsToRemove)
                    await Groups.RemoveFromGroupAsync(connectionId, result.Code);
            }
            else
                await Clients.Group(result.Code).SendAsync("RoomUpdated", result.Snapshot);
        }
        await base.OnDisconnectedAsync(exception);
    }
}
