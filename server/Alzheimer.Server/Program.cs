using Alzheimer.Core;
using Alzheimer.Server;

var builder = WebApplication.CreateBuilder(args);
var browserOrigins = BrowserOrigins.Parse(
    BrowserOrigins.ReadConfiguration(builder.Configuration, builder.Environment.ContentRootPath),
    builder.Environment.IsDevelopment());
builder.Services.AddBrowserCors(browserOrigins);
builder.Services.AddSignalR();
builder.Services.AddSingleton(_ => new SocialStore(
    builder.Configuration["ALZHEIMER_SOCIAL_DB"] ?? "data/social.sqlite3", builder.Configuration["DATABASE_URL"]));
builder.Services.AddSingleton<IGameClock, SystemGameClock>();
builder.Services.AddSingleton<LobbyStore>();
builder.Services.AddHostedService<GameDeadlineService>();

var app = builder.Build();
// Validate the schema before the host advertises readiness.
_ = app.Services.GetRequiredService<SocialStore>();
app.UseBrowserOrigins(browserOrigins);
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "Alzheimer.Server", phase = "authoritative-multiplayer" }));
app.MapGet("/api/config", () => Results.Ok(new { minPlayers = 2, maxPlayers = 10, minDecks = 1, maxDecks = 4, cardsPerDeck = 54 }));
app.MapHub<LobbyHub>("/hubs/lobby");
app.Run();

public partial class Program { }
