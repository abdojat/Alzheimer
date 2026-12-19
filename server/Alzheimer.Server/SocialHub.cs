using Microsoft.AspNetCore.SignalR;

namespace Alzheimer.Server;

public sealed partial class LobbyHub
{
    private const string AccountKey = "social-token";
    private static string Group(string name) => "account:" + name;
    private string Account => social.Current(Context.Items.TryGetValue(AccountKey, out var token) ? token as string : null);

    // Events contain only an invalidation reason. All private content is
    // fetched via a fresh session and friendship/membership check.
    private Task Changed(string name, string kind = "refresh") =>
        Clients.Group(Group(name)).SendAsync("SocialChangedV1", kind);

    public async Task<AccountSession> SignInV1(string name, string password, bool register)
    {
        var address = Context.GetHttpContext()?.Connection.RemoteIpAddress?.ToString() ?? Context.ConnectionId;
        var session = await social.Authenticate(address, name, password, register);
        await RestoreAccountV1(session.Token);
        return session;
    }

    public async Task<string> RestoreAccountV1(string token)
    {
        var name = social.Current(token);
        if (Context.Items.TryGetValue(AccountKey, out var previous) && previous as string != token)
            await SignOutV1();
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(name));
        Context.Items[AccountKey] = token;
        Context.Items["social-name"] = name;
        rooms.SetAccount(Context.ConnectionId, name);
        return name;
    }

    public async Task SignOutV1()
    {
        rooms.SetAccount(Context.ConnectionId, null);
        if (Context.Items.Remove(AccountKey, out var token) && token is string secret)
            social.Revoke(secret);
        if (Context.Items.Remove("social-name", out var value) && value is string name)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(name));
    }

    public async Task<SocialInbox> SocialInboxV1()
    {
        var me = Account;
        return new(me, rooms.AtTable(Context.ConnectionId, await social.Contacts(me)), rooms.Invitations(me));
    }

    public Task<string[]> FindPlayersV1(string prefix) => social.Search(Account, prefix);

    public async Task FriendV1(string name, string action)
    {
        var me = Account;
        var peer = await social.ChangeFriend(me, name, action);
        if (action == "remove") rooms.ForgetInvites(me, peer);
        if (action != "seen")
            await Changed(peer, action switch { "request" => "request", "accept" => "accepted", _ => "refresh" });
        await Changed(me);
    }

    public async Task<ChatLine[]> MessagesV1(string peer)
    {
        var me = Account;
        if (peer == "") return rooms.RoomChat(Context.ConnectionId);
        var lines = await social.Read(me, peer);
        await Clients.OthersInGroup(Group(me)).SendAsync("SocialChangedV1", "read");
        return lines;
    }

    public async Task SendMessageV1(string peer, string body)
    {
        var me = Account;
        var line = social.MakeMessage(me, body);
        if (peer == "")
        {
            var code = rooms.PostToRoom(Context.ConnectionId, line);
            await Clients.OthersInGroup(code).SendAsync("SocialChangedV1", "table");
            return;
        }
        await social.Send(peer, line);
        await Changed(peer, "message");
        await Clients.OthersInGroup(Group(me)).SendAsync("SocialChangedV1", "sent");
    }

    public async Task InviteV1(string peer)
    {
        var me = Account;
        social.Limit("invite:" + me, 20);
        await social.RequireFriend(me, peer);
        rooms.Invite(Context.ConnectionId, me, peer);
        await Changed(peer, "invite");
    }

    public async Task DeclineInviteV1(Guid id)
    {
        var me = Account;
        rooms.Decline(me, id);
        await Changed(me);
    }

    public async Task<LobbySnapshot> JoinInviteV1(Guid id)
    {
        var me = Account;
        var invite = rooms.Invitations(me).SingleOrDefault(i => i.Id == id) ?? throw new HubException("InviteExpired");
        await social.RequireFriend(me, invite.From);
        LobbySnapshot room;
        try { room = await rooms.JoinAsync(Context.ConnectionId, invite.Code, me, id); }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            throw new HubException("InviteExpired");
        }
        await PublishJoin(room);
        await Changed(me);
        return room;
    }
}
