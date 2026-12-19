using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

namespace Alzheimer.Server;

// SQLite needs one live connection for :memory:. PostgreSQL borrows a connection
// per operation so an idle server does not hold a session open on the provider.
internal sealed class SocialDatabase : IDisposable
{
    private readonly NpgsqlDataSource? _postgres;
    private readonly SqliteConnection? _sqlite;
    private readonly SemaphoreSlim _sqliteGate = new(1, 1);

    internal SocialDatabase(string path, string? databaseUrl)
    {
        if (databaseUrl != null)
        {
            _postgres = NpgsqlDataSource.Create(PostgresOptions(databaseUrl));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Missing social database path.");
            if (path != ":memory:") Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            _sqlite = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path, ForeignKeys = true, Pooling = false
            }.ToString());
        }

        try
        {
            using var pg = _postgres?.OpenConnection();
            _sqlite?.Open();
            using var setup = ((DbConnection?)pg ?? _sqlite!).CreateCommand();
            setup.CommandText = Schema(pg != null);
            setup.ExecuteNonQuery();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static NpgsqlConnectionStringBuilder PostgresOptions(string url)
    {
        // Never echo raw input or forward arbitrary URL options to the driver.
        const string invalid = "Invalid DATABASE_URL. Use the complete PostgreSQL URL with TLS enabled.";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("postgres" or "postgresql")
            || string.IsNullOrEmpty(uri.Host) || uri.Port == 0 || uri.Fragment.Length != 0
            || uri.AbsolutePath.Length < 2 || uri.AbsolutePath[1..].Contains('/'))
            throw new InvalidOperationException(invalid);
        var credentials = uri.UserInfo.Split(':', 2);
        if (credentials.Length != 2 || credentials.Any(string.IsNullOrEmpty))
            throw new InvalidOperationException(invalid);

        var options = QueryHelpers.ParseQuery(uri.Query);
        if (options.Keys.Any(key => key is not ("sslmode" or "channel_binding"))
            || options.TryGetValue("sslmode", out var ssl) && ssl.ToString() is not ("require" or "verify-full"))
            throw new InvalidOperationException(invalid);
        var binding = options.TryGetValue("channel_binding", out var value) ? value.ToString() : "prefer";
        return new NpgsqlConnectionStringBuilder
        {
            Host = uri.IdnHost,
            Port = uri.Port < 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath[1..]),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = Uri.UnescapeDataString(credentials[1]),
            SslMode = SslMode.VerifyFull,
            ChannelBinding = binding switch
            {
                "require" => ChannelBinding.Require,
                "prefer" => ChannelBinding.Prefer,
                _ => throw new InvalidOperationException(invalid)
            },
            MaxPoolSize = 10,
            ConnectionIdleLifetime = 60
        };
    }

    private static string Schema(bool pg) => $"""
        {(pg ? "" : "PRAGMA journal_mode=WAL;")}
        CREATE TABLE IF NOT EXISTS accounts (
            name TEXT COLLATE {(pg ? "\"C\"" : "NOCASE")} PRIMARY KEY, password_hash TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS account_handle ON accounts(lower(name));
        CREATE TABLE IF NOT EXISTS friendships (
            sender TEXT NOT NULL REFERENCES accounts(name),
            recipient TEXT NOT NULL REFERENCES accounts(name),
            accepted INTEGER NOT NULL DEFAULT 0, acknowledged INTEGER NOT NULL DEFAULT 0,
            CHECK (sender <> recipient)
        );
        CREATE UNIQUE INDEX IF NOT EXISTS friend_pair ON friendships(
            {(pg ? "least" : "min")}(sender,recipient), {(pg ? "greatest" : "max")}(sender,recipient)
        );
        CREATE INDEX IF NOT EXISTS incoming ON friendships(recipient);
        CREATE INDEX IF NOT EXISTS outgoing ON friendships(sender);
        CREATE TABLE IF NOT EXISTS messages (
            id {(pg ? "BIGINT GENERATED ALWAYS AS IDENTITY" : "INTEGER")} PRIMARY KEY,
            sender TEXT NOT NULL REFERENCES accounts(name),
            recipient TEXT NOT NULL REFERENCES accounts(name), body TEXT NOT NULL,
            sent_at BIGINT NOT NULL, unread INTEGER NOT NULL DEFAULT 1
        );
        CREATE INDEX IF NOT EXISTS conversation ON messages(sender,recipient,id);
        """;

    internal async Task<T> Use<T>(Func<Session, Task<T>> action, bool transactional = false)
    {
        await using var pg = _postgres == null ? null : await _postgres.OpenConnectionAsync();
        if (_sqlite != null) await _sqliteGate.WaitAsync();
        try
        {
            var connection = (DbConnection?)pg ?? _sqlite!;
            await using var transaction = transactional ? await connection.BeginTransactionAsync() : null;
            var result = await action(new Session(connection, transaction));
            if (transaction != null) await transaction.CommitAsync();
            return result;
        }
        finally
        {
            if (_sqlite != null) _sqliteGate.Release();
        }
    }

    internal sealed class Session(DbConnection connection, DbTransaction? transaction)
    {
        // Serialize competing reads, sends and removals on this friendship only.
        internal string LockPair => connection is NpgsqlConnection && transaction != null ? " FOR UPDATE" : "";

        private DbCommand Command(string sql, object[] values)
        {
            var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = sql;
            for (var i = 0; i < values.Length; i++)
            {
                var parameter = cmd.CreateParameter();
                parameter.ParameterName = "@p" + i;
                parameter.Value = values[i];
                cmd.Parameters.Add(parameter);
            }
            return cmd;
        }

        internal async Task<int> Run(string sql, params object[] values)
        {
            await using var cmd = Command(sql, values);
            return await cmd.ExecuteNonQueryAsync();
        }

        internal async Task<T[]> Query<T>(string sql, Func<DbDataReader, T> map, params object[] values)
        {
            await using var cmd = Command(sql, values);
            await using var reader = await cmd.ExecuteReaderAsync();
            var rows = new List<T>();
            while (await reader.ReadAsync()) rows.Add(map(reader));
            return rows.ToArray();
        }
    }

    public void Dispose()
    {
        _postgres?.Dispose();
        _sqlite?.Dispose();
        _sqliteGate.Dispose();
    }
}
