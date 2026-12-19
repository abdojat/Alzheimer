using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Alzheimer.Server;

public sealed record AccountSession(string Name, string Token);
public sealed record Contact(string Name, string Status, int Unread, bool JustAccepted, bool AtTable = false);
public sealed record ChatLine(string Sender, string Body, long SentAt);
public sealed record SocialInbox(string Name, Contact[] Contacts, Invitation[] Invites);

// One server, like the in-memory lobby store. Only short SQL operations share
// the database lock. Password hashing, networking and room gates stay outside.
public sealed class SocialStore : IDisposable
{
    private readonly SqliteConnection _db;
    private readonly object _gate = new();
    private readonly MemoryCache _sessions = new(new MemoryCacheOptions { SizeLimit = 20000 });
    private readonly MemoryCache _limits = new(new MemoryCacheOptions { SizeLimit = 20000 });
    private readonly PasswordHasher<string> _hasher = new(Options.Create(
        new PasswordHasherOptions { IterationCount = 220000 }));
    private readonly string _dummy;

    public SocialStore(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Missing social database path.");
        if (path != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, ForeignKeys = true, Pooling = false
        }.ToString());
        _db.Open();
        using var setup = Command("""
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS accounts (
                name TEXT COLLATE NOCASE PRIMARY KEY, password_hash TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS friendships (
                sender TEXT NOT NULL REFERENCES accounts(name),
                recipient TEXT NOT NULL REFERENCES accounts(name),
                accepted INTEGER NOT NULL DEFAULT 0, acknowledged INTEGER NOT NULL DEFAULT 0,
                CHECK (sender <> recipient)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS friend_pair ON friendships(
                min(sender,recipient), max(sender,recipient)
            );
            CREATE INDEX IF NOT EXISTS incoming ON friendships(recipient);
            CREATE INDEX IF NOT EXISTS outgoing ON friendships(sender);
            CREATE TABLE IF NOT EXISTS messages (
                id INTEGER PRIMARY KEY, sender TEXT NOT NULL REFERENCES accounts(name),
                recipient TEXT NOT NULL REFERENCES accounts(name), body TEXT NOT NULL,
                sent_at INTEGER NOT NULL, unread INTEGER NOT NULL DEFAULT 1
            );
            CREATE INDEX IF NOT EXISTS conversation ON messages(sender,recipient,id);
            """);
        setup.ExecuteNonQuery();
        _dummy = _hasher.HashPassword("", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    private SqliteCommand Command(string sql, params object[] values)
    {
        var cmd = _db.CreateCommand();
        cmd.CommandText = sql;
        for (var i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("$" + i, values[i]);
        return cmd;
    }

    private int Run(string sql, params object[] values)
    {
        using var cmd = Command(sql, values);
        return cmd.ExecuteNonQuery();
    }

    private T[] Query<T>(string sql, Func<SqliteDataReader, T> map, params object[] values)
    {
        using var cmd = Command(sql, values);
        using var reader = cmd.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read()) rows.Add(map(reader));
        return rows.ToArray();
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

    internal AccountSession Authenticate(string address, string name, string password, bool register)
    {
        Limit("auth:" + address, 40);
        name = Handle(name);
        Limit("login:" + name.ToUpperInvariant(), 10);
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 10 or > 128)
            throw new HubException("InvalidPassword");
        if (register)
        {
            var hash = _hasher.HashPassword(name, password);
            lock (_gate)
                if (Run("INSERT OR IGNORE INTO accounts VALUES ($0,$1)", name, hash) != 1)
                    throw new HubException("NameTaken");
        }
        else
        {
            (string Name, string Hash) user;
            lock (_gate)
                user = Query("SELECT name,password_hash FROM accounts WHERE name=$0",
                    r => (r.GetString(0), r.GetString(1)), name).SingleOrDefault();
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

    internal string[] Search(string me, string prefix)
    {
        Limit("search:" + me, 60);
        var term = Handle(prefix, 2).Replace("_", "!_") + "%";
        lock (_gate)
            return Query("SELECT name FROM accounts WHERE name LIKE $0 ESCAPE '!' AND name<>$1 ORDER BY name LIMIT 20",
                r => r.GetString(0), term, me);
    }

    internal Contact[] Contacts(string me)
    {
        lock (_gate)
            return Query("""
                SELECT friend, status, (SELECT count(*) FROM messages
                    WHERE sender=friend AND recipient=$0 AND unread=1) AS unread, fresh
                FROM (
                    SELECT CASE WHEN sender=$0 THEN recipient ELSE sender END AS friend,
                        CASE WHEN accepted THEN 'friend' WHEN sender=$0 THEN 'outgoing' ELSE 'incoming' END AS status,
                        accepted AND sender=$0 AND NOT acknowledged AS fresh
                    FROM friendships WHERE sender=$0 OR recipient=$0
                ) ORDER BY unread DESC, fresh DESC, friend COLLATE NOCASE
                """, r => new Contact(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetBoolean(3)), me);
    }

    internal string ChangeFriend(string me, string other, string action)
    {
        Limit("friend:" + me, 30);
        lock (_gate)
        {
            var peer = Query("SELECT name FROM accounts WHERE name=$0 AND name<>$1",
                r => r.GetString(0), Handle(other), me).SingleOrDefault() ?? throw new HubException("InvalidPlayer");
            var count = action switch
            {
                "request" => Run("INSERT OR IGNORE INTO friendships(sender,recipient) VALUES ($0,$1)", me, peer),
                "accept" => Run("UPDATE friendships SET accepted=1 WHERE sender=$1 AND recipient=$0 AND accepted=0", me, peer),
                "decline" => Run("DELETE FROM friendships WHERE sender=$1 AND recipient=$0 AND accepted=0", me, peer),
                "cancel" => Run("DELETE FROM friendships WHERE sender=$0 AND recipient=$1 AND accepted=0", me, peer),
                "seen" => Run("UPDATE friendships SET acknowledged=1 WHERE sender=$0 AND recipient=$1 AND accepted=1", me, peer),
                "remove" => Run("DELETE FROM friendships WHERE accepted=1 AND " + Pair, me, peer),
                _ => 0
            };
            if (count != 1) throw new HubException("RequestChanged");
            return peer;
        }
    }

    private const string Pair = "((sender=$0 AND recipient=$1) OR (sender=$1 AND recipient=$0))";

    internal void RequireFriend(string me, string peer)
    {
        lock (_gate)
        {
            if (Handle(peer) != peer) throw new HubException("InvalidPlayer");
            using var cmd = Command("SELECT 1 FROM friendships WHERE accepted=1 AND " + Pair, me, peer);
            if (cmd.ExecuteScalar() is null) throw new HubException("FriendsOnly");
        }
    }

    internal ChatLine MakeMessage(string me, string body)
    {
        Limit("chat:" + me, 60);
        body = body?.Trim() ?? "";
        if (body.Length is < 1 or > 500 || body.Any(char.IsControl))
            throw new HubException("InvalidMessage");
        return new ChatLine(me, body, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    internal void Send(string peer, ChatLine line)
    {
        lock (_gate)
        {
            RequireFriend(line.Sender, peer);
            Run("INSERT INTO messages(sender,recipient,body,sent_at) VALUES($0,$1,$2,$3)",
                line.Sender, peer, line.Body, line.SentAt);
            Run("DELETE FROM messages WHERE id IN (SELECT id FROM messages WHERE " + Pair +
                " ORDER BY id DESC LIMIT -1 OFFSET 100)", line.Sender, peer);
        }
    }

    internal ChatLine[] Read(string me, string peer)
    {
        lock (_gate)
        {
            RequireFriend(me, peer);
            var lines = Query("SELECT sender,body,sent_at FROM messages WHERE " + Pair + " ORDER BY id",
                r => new ChatLine(r.GetString(0), r.GetString(1), r.GetInt64(2)), me, peer);
            Run("UPDATE messages SET unread=0 WHERE sender=$1 AND recipient=$0 AND unread=1", me, peer);
            return lines;
        }
    }

    public void Dispose()
    {
        _sessions.Dispose();
        _limits.Dispose();
        _db.Dispose();
    }
}
