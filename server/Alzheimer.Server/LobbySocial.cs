using Microsoft.AspNetCore.SignalR;

namespace Alzheimer.Server;

public sealed record Invitation(Guid Id, string From, string Code, long ExpiresAt);

public sealed partial class LobbyStore
{
    // The inviting connection must still hold the original seat, even if a
    // short numeric room code has since been reused.
    private sealed record PendingInvite(Invitation View, string Recipient, string Connection, string Seat)
    {
        public string Code => View.Code;
    }
    private readonly Dictionary<Guid, PendingInvite> _invites = new();

    // These are signed-in handles, independent of editable guest display names.
    private readonly Dictionary<string, string> _accounts = new();

    internal void SetAccount(string connection, string? name)
    {
        lock (_sync)
        {
            if (name != null) _accounts[connection] = name;
            else
            {
                _accounts.Remove(connection);
                foreach (var (id, value) in _invites)
                    if (value.Connection == connection) _invites.Remove(id);
            }
        }
    }

    private bool HasAccount(Lobby room, string name) =>
        room.Players.Any(p => p.ConnectionId != null && _accounts.GetValueOrDefault(p.ConnectionId) == name);

    internal Contact[] AtTable(string connection, Contact[] contacts)
    {
        lock (_sync)
        {
            if (!_roomsByConnection.TryGetValue(connection, out var room)) return contacts;
            return contacts.Select(c => c with { AtTable = HasAccount(room, c.Name) }).ToArray();
        }
    }

    private bool IsOpen(PendingInvite pending) =>
        pending.View.ExpiresAt > _clock.UtcNow.ToUnixTimeMilliseconds()
        && _roomsByConnection.TryGetValue(pending.Connection, out var room)
        && room.Code == pending.Code && room.Engine == null
        && room.Players.Count < room.Settings.MaxPlayers && !HasAccount(room, pending.Recipient)
        && room.Players.Any(p => p.PlayerId == pending.Seat && p.ConnectionId == pending.Connection);

    private void PruneInvites()
    {
        foreach (var (id, value) in _invites)
            if (!IsOpen(value)) _invites.Remove(id);
    }

    internal void Invite(string connection, string me, string peer)
    {
        lock (_sync)
        {
            PruneInvites();
            if (!_roomsByConnection.TryGetValue(connection, out var room)
                || room.Engine != null || room.Players.Count >= room.Settings.MaxPlayers)
                throw new HubException("LobbyRequired");
            if (HasAccount(room, peer)) throw new HubException("AlreadyHere");
            if (_invites.Values.Any(i => i.Code == room.Code && i.Recipient == peer && i.View.From == me))
                throw new HubException("AlreadyInvited");
            var view = new Invitation(Guid.NewGuid(), me, room.Code, _clock.UtcNow.AddMinutes(10).ToUnixTimeMilliseconds());
            var seat = room.Players.Single(p => p.ConnectionId == connection).PlayerId;
            _invites.Add(view.Id, new PendingInvite(view, peer, connection, seat));
        }
    }

    internal Invitation[] Invitations(string me)
    {
        lock (_sync)
        {
            PruneInvites();
            return _invites.Values.Where(i => i.Recipient == me).Select(i => i.View).ToArray();
        }
    }

    internal void ForgetInvites(string a, string b)
    {
        lock (_sync)
            foreach (var (id, value) in _invites)
                if ((value.View.From == a && value.Recipient == b) || (value.View.From == b && value.Recipient == a))
                    _invites.Remove(id);
    }

    internal void Decline(string me, Guid id)
    {
        lock (_sync)
            if (_invites.TryGetValue(id, out var pending) && pending.Recipient == me) _invites.Remove(id);
    }

    internal string PostToRoom(string connection, ChatLine line)
    {
        lock (_sync)
        {
            if (!_roomsByConnection.TryGetValue(connection, out var room)) throw new HubException("LobbyRequired");
            room.Chat.Enqueue(line);
            if (room.Chat.Count > 50) room.Chat.Dequeue();
            return room.Code;
        }
    }

    internal ChatLine[] RoomChat(string connection)
    {
        lock (_sync)
            return _roomsByConnection.TryGetValue(connection, out var room)
                ? room.Chat.ToArray() : throw new HubException("LobbyRequired");
    }
}
