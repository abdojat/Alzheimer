using Alzheimer.Core;
using Alzheimer.Server;

// Test-only Kestrel host, real production hub/store/engine with reproducible deals.
// No test hooks or deterministic deck settings are added to the deployed server.
var builder = WebApplication.CreateBuilder(args);
var origins = BrowserOrigins.Parse("http://localhost:3100", false);
builder.Services.AddBrowserCors(origins);
builder.Services.AddSignalR();
builder.Services.AddSingleton(_ => new SocialStore(":memory:"));
builder.Services.AddSingleton<IGameClock, SystemGameClock>();
var seed = FindAbilitySeed();
builder.Services.AddSingleton(provider => new LobbyStore(provider.GetRequiredService<IGameClock>(), () => new Random(seed)));
builder.Services.AddHostedService<GameDeadlineService>();
var app = builder.Build();
app.UseBrowserOrigins(origins);
app.MapGet("/health", () => new { status = "ok" });
app.MapGet("/api/config", () => new { minPlayers = 2, maxPlayers = 10, minDecks = 1, maxDecks = 4, cardsPerDeck = 54 });
app.MapHub<LobbyHub>("/hubs/lobby");
app.Run();

static int FindAbilitySeed()
{
    for (var seed = 0; seed < 100000; seed++)
    {
        var engine = AlzheimerRoundEngine.StartNewRound(
            new[] { new PlayerDefinition("host", "Host"), new PlayerDefinition("guest", "Guest") },
            "host", new RoomSettings(2, 1), new Random(seed));
        engine.ProcessAction("host", new PeekInitialCards(0, 1));
        engine.ProcessAction("guest", new PeekInitialCards(0, 1));
        var matches = true;
        foreach (var rank in new[] { CardRank.Jack, CardRank.Queen, CardRank.King })
        {
            var active = engine.GetPublicView().ActivePlayerId;
            engine.ProcessAction(active, new DrawCard());
            if (engine.GetPlayerView(active).PendingDrawnCard?.Rank != rank) { matches = false; break; }
            engine.ProcessAction(active, rank == CardRank.Queen ? new ReplaceHandCard(2) : new DiscardDrawnCard());
            if (rank == CardRank.Queen) engine.ProcessAction(active, new CallAlzheimer());
            else engine.ProcessAction(active, new EndTurn());
            var view = engine.GetPublicView();
            if (view.ReactionWindowId is { } window)
            {
                engine.ProcessAction("host", new MarkReactionDone(window, Guid.NewGuid()));
                engine.ProcessAction("guest", new MarkReactionDone(window, Guid.NewGuid()));
            }
        }
        if (matches && !engine.GetPublicView().MatchCompleted) return seed;
    }
    throw new InvalidOperationException("Could not find a reproducible browser-test deal.");
}
