namespace Alzheimer.Server;

public static class BrowserOrigins
{
    public const string Policy = "BrowserClients";

    public static string? ReadConfiguration(IConfiguration configuration, string contentRoot)
    {
        // Hosting environment variables and command-line settings override the local file.
        var configured = configuration["ALZHEIMER_ALLOWED_ORIGINS"];
        if (configured is not null) return configured;
        var directory = File.Exists(Path.Combine(contentRoot, "Alzheimer.Server.csproj"))
            ? Path.GetFullPath(Path.Combine(contentRoot, "../.."))
            : contentRoot;
        var path = Path.Combine(directory, ".env");
        if (!File.Exists(path)) return null;

        string? value = null;
        foreach (var line in File.ReadLines(path))
        {
            var entry = line.Trim();
            if (entry.StartsWith("export ", StringComparison.Ordinal)) entry = entry[7..].TrimStart();
            var separator = entry.IndexOf('=');
            if (separator < 0 || entry[..separator].Trim() != "ALZHEIMER_ALLOWED_ORIGINS") continue;
            value = entry[(separator + 1)..].Trim();
            if (value.StartsWith('"') || value.StartsWith('\''))
            {
                if (value.Length < 2 || value[^1] != value[0])
                    throw new InvalidOperationException("Unclosed quote in ALZHEIMER_ALLOWED_ORIGINS in .env.");
                value = value[1..^1];
            }
        }
        return value;
    }

    public static string[] Parse(string? configured, bool development)
    {
        var origins = new HashSet<string>(StringComparer.Ordinal);
        if (development) origins.Add("http://localhost:3000");
        foreach (var value in (configured ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || uri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(uri.UserInfo)
                || uri.AbsolutePath != "/" || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)
                || value.Contains('*') || (uri.Scheme != "https" && !uri.IsLoopback))
                throw new InvalidOperationException("ALZHEIMER_ALLOWED_ORIGINS must contain comma-separated exact HTTPS origins (HTTP allowed for loopback development).");
            origins.Add(uri.GetLeftPart(UriPartial.Authority));
        }
        return origins.ToArray();
    }

    public static void AddBrowserCors(this IServiceCollection services, string[] origins) =>
        services.AddCors(options => options.AddPolicy(Policy, policy =>
        {
            // An empty production list grants no browser origins.
            policy.SetIsOriginAllowed(origin => origins.Contains(origin, StringComparer.Ordinal))
                .AllowAnyHeader().WithMethods("GET", "POST", "DELETE", "OPTIONS").AllowCredentials();
        }));

    public static void UseBrowserOrigins(this WebApplication app, string[] origins)
    {
        app.UseCors(Policy);
        app.Use(async (context, next) =>
        {
            // WebSocket upgrades bypass HTTP CORS enforcement. Native clients have no Origin.
            if (context.Request.Path.StartsWithSegments("/hubs/lobby")
                && context.Request.Headers.Upgrade.Any(value => string.Equals(value, "websocket", StringComparison.OrdinalIgnoreCase))
                && context.Request.Headers.TryGetValue("Origin", out var origin)
                && !origins.Contains(origin.ToString(), StringComparer.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            await next(context);
        });
    }
}
