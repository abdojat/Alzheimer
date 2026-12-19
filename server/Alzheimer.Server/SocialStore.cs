using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Alzheimer.Server;

public sealed record AccountSession(string Name, string Token);
public sealed record Contact(string Name, string Status, int Unread, bool JustAccepted, bool AtTable = false);
public sealed record ChatLine(string Sender, string Body, long SentAt);
public sealed record SocialInbox(string Name, Contact[] Contacts, Invitation[] Invites);

public sealed class SocialStore : IDisposable
{
    private readonly SocialDatabase _db;
    private readonly MemoryCache _sessions = new(new MemoryCacheOptions { SizeLimit = 20000 });
    private readonly MemoryCache _limits = new(new MemoryCacheOptions { SizeLimit = 20000 });
    private readonly PasswordHasher<string> _hasher = new(Options.Create(
        new PasswordHasherOptions { IterationCount = 220000 }));
    private readonly string _dummy;

    public SocialStore(string path, string? databaseUrl = null)
    {
        _db = new SocialDatabase(path, databaseUrl);
        _dummy = _hasher.HashPassword("", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    internal void Limit(string key, int max)
    {
        lock (_limits)
        {
            var counter = _limits.GetOrCreate(key, entry =>
            {
                entry.SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(1));
                return new Counter();
            })!;
            if (++counter.Count > max) throw new HubException("SlowDown");
        }
    }

    private sealed class Counter { public int Count; }

    private static string Handle(string? input, int min = 3)
    {
        var name = input?.Trim() ?? "";
        if (name.Length < min || name.Length > 20 || !Regex.IsMatch(name, @"\A[A-Za-z0-9_ء-غف-ي٠-٩]+\z"))
            throw new HubException("InvalidName");
        return name;
    }

    internal async Task<AccountSession> Authenticate(string address, string name, string password, bool register)
    {
        Limit("auth:" + address, 40);
        name = Handle(name);
        Limit("login:" + name.ToUpperInvariant(), 10);
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 10 or > 128)
            throw new HubException("InvalidPassword");
        if (register)
        {
            var hash = _hasher.HashPassword(name, password);
            if (await _db.Use(db => db.Run(
                "INSERT INTO accounts VALUES (@p0,@p1) ON CONFLICT DO NOTHING", name, hash)) != 1)
                throw new HubException("NameTaken");
        }
        else
        {
            var user = (await _db.Use(db => db.Query(
                "SELECT name,password_hash FROM accounts WHERE lower(name)=lower(@p0)",
                r => (Name: r.GetString(0), Hash: r.GetString(1)), name))).SingleOrDefault();
            var valid = _hasher.VerifyHashedPassword(name, user.Hash ?? _dummy, password);
            if (user.Name == null || valid == PasswordVerificationResult.Failed)
                throw new HubException("InvalidLogin");
            name = user.Name;
        }
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions.Set(token, name, new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromHours(12)));
        return new AccountSession(name, token);
    }

    internal string Current(string? token) =>
        token is { Length: 64 } && _sessions.TryGetValue(token, out string? name) && name != null
            ? name : throw new HubException("SignInRequired");

    internal void Revoke(string token) => _sessions.Remove(token);

    internal Task<string[]> Search(string me, string prefix)
    {
        Limit("search:" + me, 60);
        var term = Handle(prefix, 2).Replace("_", "!_") + "%";
        return _db.Use(db => db.Query("""
            SELECT name FROM accounts WHERE lower(name) LIKE lower(@p0) ESCAPE '!' AND name<>@p1
            ORDER BY lower(name) LIMIT 20
            """, r => r.GetString(0), term, me));
    }

    internal Task<Contact[]> Contacts(string me) => _db.Use(db => db.Query("""
        SELECT friend, status, (SELECT count(*) FROM messages
            WHERE sender=friend AND recipient=@p0 AND unread=1) AS unread, fresh
        FROM (
            SELECT CASE WHEN sender=@p0 THEN recipient ELSE sender END AS friend,
                CASE WHEN accepted=1 THEN 'friend' WHEN sender=@p0 THEN 'outgoing' ELSE 'incoming' END AS status,
                accepted=1 AND sender=@p0 AND acknowledged=0 AS fresh
            FROM friendships WHERE sender=@p0 OR recipient=@p0
        ) AS contacts ORDER BY unread DESC, fresh DESC, lower(friend)
        """, r => new Contact(r.GetString(0), r.GetString(1), Convert.ToInt32(r.GetValue(2)), r.GetBoolean(3)), me));

    internal Task<string> ChangeFriend(string me, string other, string action)
    {
        Limit("friend:" + me, 30);
        other = Handle(other);
        return _db.Use(async db =>
        {
            var peer = (await db.Query("SELECT name FROM accounts WHERE lower(name)=lower(@p0) AND name<>@p1",
                r => r.GetString(0), other, me)).SingleOrDefault() ?? throw new HubException("InvalidPlayer");
            var count = action switch
            {
                "request" => await db.Run("INSERT INTO friendships(sender,recipient) VALUES (@p0,@p1) ON CONFLICT DO NOTHING", me, peer),
                "accept" => await db.Run("UPDATE friendships SET accepted=1 WHERE sender=@p1 AND recipient=@p0 AND accepted=0", me, peer),
                "decline" => await db.Run("DELETE FROM friendships WHERE sender=@p1 AND recipient=@p0 AND accepted=0", me, peer),
                "cancel" => await db.Run("DELETE FROM friendships WHERE sender=@p0 AND recipient=@p1 AND accepted=0", me, peer),
                "seen" => await db.Run("UPDATE friendships SET acknowledged=1 WHERE sender=@p0 AND recipient=@p1 AND accepted=1", me, peer),
                "remove" => await db.Run("DELETE FROM friendships WHERE accepted=1 AND " + Pair, me, peer),
                _ => 0
            };
            if (count != 1) throw new HubException("RequestChanged");
            return peer;
        });
    }

    private const string Pair = "((sender=@p0 AND recipient=@p1) OR (sender=@p1 AND recipient=@p0))";

    internal Task RequireFriend(string me, string peer) => _db.Use(db => RequireFriend(db, me, peer));

    private static async Task<string> RequireFriend(SocialDatabase.Session db, string me, string peer)
    {
        if (Handle(peer) != peer) throw new HubException("InvalidPlayer");
        var rows = await db.Query("SELECT 1 FROM friendships WHERE accepted=1 AND " + Pair + db.LockPair,
            _ => peer, me, peer);
        return rows.SingleOrDefault() ?? throw new HubException("FriendsOnly");
    }

    internal ChatLine MakeMessage(string me, string body)
    {
        Limit("chat:" + me, 60);
        body = body?.Trim() ?? "";
        if (body.Length is < 1 or > 500 || body.Any(char.IsControl))
            throw new HubException("InvalidMessage");
        return new ChatLine(me, body, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    internal Task Send(string peer, ChatLine line) => _db.Use(async db =>
    {
        await RequireFriend(db, line.Sender, peer);
        await db.Run("INSERT INTO messages(sender,recipient,body,sent_at) VALUES(@p0,@p1,@p2,@p3)",
            line.Sender, peer, line.Body, line.SentAt);
        return await db.Run("DELETE FROM messages WHERE id IN (SELECT id FROM messages WHERE " + Pair +
            " ORDER BY id DESC LIMIT 1 OFFSET 100)", line.Sender, peer);
    }, transactional: true);

    internal Task<ChatLine[]> Read(string me, string peer) => _db.Use(async db =>
    {
        await RequireFriend(db, me, peer);
        var lines = await db.Query("SELECT sender,body,sent_at FROM messages WHERE " + Pair + " ORDER BY id",
            r => new ChatLine(r.GetString(0), r.GetString(1), r.GetInt64(2)), me, peer);
        await db.Run("UPDATE messages SET unread=0 WHERE sender=@p1 AND recipient=@p0 AND unread=1", me, peer);
        return lines;
    }, transactional: true);

    public void Dispose()
    {
        _sessions.Dispose();
        _limits.Dispose();
        _db.Dispose();
    }
}
