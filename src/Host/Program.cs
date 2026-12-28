using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;
using MarvelChampions.Local.Compatibility;
using MarvelChampions.Local.Host;
using Microsoft.AspNetCore.Http.Features;

var projectRoot = Directory.GetCurrentDirectory();
var port = 4173;
var bindAddress = IPAddress.Loopback;
var fixtures = false;
var boardDemo = false;
var enginePreview = false;
var play = false;
var quarantine = false;
var sandbox = false;
var rebuiltClient = false;
uint? engineSeed = null;
int botDelayMs = BotSessionDriver.DefaultDelayMs;
string? dataDirectory = null;
// The only internet access: MarvelCDB deck import by ID/URL (docs/progress/c4.md).
string? marvelCdbUrl = MarvelCdbDecks.DefaultBaseUrl;
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--data-dir": dataDirectory = Path.GetFullPath(args[++i]); break;
        case "--root": projectRoot = Path.GetFullPath(args[++i]); break;
        case "--port": port = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--bind": bindAddress = IPAddress.Parse(args[++i]); break;
        case "--fixtures": fixtures = true; break;
        case "--board-demo": boardDemo = true; break;
        case "--play": play = true; break;
        case "--engine": enginePreview = true; break;
        case "--quarantine-incompatible-saves": quarantine = true; break;
        case "--sandbox": sandbox = true; break;
        case "--rebuilt-client": rebuiltClient = true; break;
        case "--marvelcdb-url": marvelCdbUrl = new Uri(args[++i], UriKind.Absolute).ToString(); break;
        case "--no-marvelcdb": marvelCdbUrl = null; break;
        case "--engine-seed": engineSeed = uint.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        case "--bot-delay-ms": botDelayMs = int.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); break;
        default: throw new ArgumentException($"Unknown option: {args[i]}");
    }
}
if (port is < 0 or > 65535) throw new ArgumentException("Port must be 0–65535");
var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environments.Production;
if ((fixtures || boardDemo || enginePreview) && environment != Environments.Development) throw new InvalidOperationException("Preview/fixture mode requires Development environment");
if (play && (enginePreview || boardDemo || fixtures)) throw new ArgumentException("Production play cannot enable preview/fixtures");
var engineEnabled=play||enginePreview;
if (enginePreview && (boardDemo || fixtures)) throw new ArgumentException("Choose engine preview or fixture mode, not both");
if (sandbox && !enginePreview) throw new ArgumentException("--sandbox requires --engine");
if (engineSeed is not null && !engineEnabled) throw new ArgumentException("--engine-seed requires --play or --engine");
var client = new FrozenClient(projectRoot, rebuiltClient);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [], ContentRootPath = projectRoot, EnvironmentName = environment });
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(bindAddress, port);
    options.Limits.MaxRequestBodySize = 1024 * 1024;
});
builder.Services.AddSignalR(options => { options.MaximumParallelInvocationsPerClient = 1; });
if (boardDemo)
{
    builder.Services.AddSingleton<IGameStatePublisher, GameStatePublisher>();
    builder.Services.AddSingleton(service => new BoardDemoAdapter(Path.Combine(projectRoot, "fixtures/board-demo"), service.GetRequiredService<IGameStatePublisher>()));
    builder.Services.AddSingleton<ICompatibilityAdapter>(service => service.GetRequiredService<BoardDemoAdapter>());
    builder.Services.AddSingleton<IGameSessionAccess>(service => service.GetRequiredService<BoardDemoAdapter>());
}
else if (engineEnabled)
{
    builder.Services.AddSingleton<IGameStatePublisher, GameStatePublisher>();
    var saves=dataDirectory??Path.Combine(projectRoot,".local","saves");
    builder.Services.AddSingleton(_=>new LocalSaveStore(saves,quarantine));
    builder.Services.AddSingleton(service => new EngineAdapter(projectRoot, service.GetRequiredService<IGameStatePublisher>(), engineSeed,service.GetRequiredService<LocalSaveStore>(),
        Path.Combine(saves,"decks"), new MarvelCdbDecks(marvelCdbUrl is null ? null : MarvelCdbDecks.CreateClient(marvelCdbUrl)), Path.Combine(saves,"campaigns"), botDelayMs));
    builder.Services.AddSingleton<ICompatibilityAdapter>(service => service.GetRequiredService<EngineAdapter>());
    builder.Services.AddSingleton<IGameSessionAccess>(service => service.GetRequiredService<EngineAdapter>());
    builder.Services.AddSingleton(_ => new LocalProfileStore(Path.Combine(saves, "profiles")));
    builder.Services.AddSingleton(service => new LocalOwners(service.GetRequiredService<LocalProfileStore>()));
}
else builder.Services.AddSingleton<ICompatibilityAdapter, PendingEvidenceAdapter>();
if (!engineEnabled) builder.Services.AddSingleton(new LocalOwners(null));
if (fixtures)
{
    builder.Services.AddSingleton<IFixtureScenarioDriver>(new FixtureScenarioDriver(Path.Combine(projectRoot, "fixtures/development")));
    builder.Services.AddSingleton<IClientEventSink, FixtureEventSink>();
}
var app = builder.Build();
if(engineEnabled)app.Services.GetRequiredService<EngineAdapter>(); // Validate saves before accepting traffic.
var owners=app.Services.GetRequiredService<LocalOwners>();
if(engineEnabled)app.MapProfiles(app.Services.GetRequiredService<LocalProfileStore>(),app.Services.GetRequiredService<EngineAdapter>());
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.ContentSecurityPolicy = FrozenClient.ContentSecurityPolicy;
    if ((boardDemo || engineEnabled) && (!context.Request.Cookies.ContainsKey("mc-local-demo")||engineEnabled&&context.Request.Headers.Accept.ToString().Contains("text/html",StringComparison.Ordinal)))
    {
        var owner = context.Request.Cookies["mc-local-demo"]??Guid.NewGuid().ToString("N");
        context.Items["demoOwner"] = owner;
        context.Response.Cookies.Append("mc-local-demo", owner, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict, IsEssential = true, Path = "/", MaxAge = TimeSpan.FromDays(1825) });
    }
    var raw = context.Features.Get<IHttpRequestFeature>()?.RawTarget?.Split('?')[0] ?? context.Request.Path.Value ?? "/";
    var decoded = Uri.UnescapeDataString(raw);
    if (decoded.Contains("..", StringComparison.Ordinal) || decoded.Contains('\\') || decoded.Contains('\0'))
    {
        context.Response.StatusCode = 400;
        return;
    }
    // Ordinary browser resource loads are same-origin. Do not accept cross-origin mutations.
    if (context.Request.Headers.Origin is { Count: > 0 } origin &&
        !string.Equals(origin.ToString(), $"{context.Request.Scheme}://{context.Request.Host}", StringComparison.Ordinal))
    {
        context.Response.StatusCode = 403;
        return;
    }
    await next(context);
});
app.MapGet("/__local/status", () => new
{
    milestone = engineEnabled ? "M9" : "M3", productionPlay=play, client.SnapshotId, client.ManifestId, rebuiltClient, fixtureMode = fixtures, boardDemo, enginePreview,
    gameplayImplemented = engineEnabled, engineComputed = engineEnabled, liveProtocolVerified = false, transport = "ASP.NET Core SignalR"
});
app.MapHub<GameHub>("/gamehub");
if (boardDemo)
{
    app.MapGet("/local-bootstrap.js", () => Results.File(Path.Combine(projectRoot, ".local/host-client/demo-bootstrap.js"), "text/javascript"));
    app.MapGet("/__local/demo/{gameId}", (string gameId, HttpContext context, BoardDemoAdapter driver) =>
        driver.Progress(gameId, owners.Resolve(context)) is { } progress ? Results.Ok(progress) : Results.NotFound());
}
if (engineEnabled)
{
    app.MapGet("/local-bootstrap.js", () => Results.File(Path.Combine(projectRoot, ".local/host-client/engine-bootstrap.js"), "text/javascript"));
    app.MapGet("/__local/supported", (EngineAdapter driver) => Results.Ok(driver.Supported()));
    // Dynamic daily/weekly challenge pool filtered to combinations playable in the current engine catalog.
    app.MapGet("/data/vt-challenges.json", (EngineAdapter driver) =>
        client.PhysicalPath("/data/vt-challenges.json") is { } vtPath
            ? Results.Text(driver.FilterVtChallenges(File.ReadAllText(vtPath)), "application/json; charset=utf-8")
            : Results.NotFound());
    // Offline deck import: the body is a MarvelCDB "Text file" or "Octgn file" download (or API JSON).
    app.MapPost("/__local/decks/import", async (HttpContext context, EngineAdapter driver) =>
    {
        if (context.Request.ContentLength > MarvelChampions.Local.Engine.DeckImport.MaximumBytes) return Results.BadRequest(new { error = "The deck file is too large" });
        using var reader = new StreamReader(context.Request.Body, System.Text.Encoding.UTF8);
        var buffer = new char[MarvelChampions.Local.Engine.DeckImport.MaximumBytes + 1]; var read = await reader.ReadBlockAsync(buffer, context.RequestAborted);
        if (read > MarvelChampions.Local.Engine.DeckImport.MaximumBytes) return Results.BadRequest(new { error = "The deck file is too large" });
        var name = context.Request.Query["name"].ToString();
        return Results.Ok(await driver.ImportDeckAsync(new string(buffer, 0, read), name.Length is > 0 and <= 200 ? name : "deck.txt", owners.Resolve(context), context.RequestAborted));
    });
    app.MapDelete("/__local/decks/{reference:long}", async (long reference, HttpContext context, EngineAdapter driver) =>
        await driver.DeleteDeckAsync(reference, owners.Resolve(context), context.RequestAborted) ? Results.Ok(new { deleted = true }) : Results.NotFound());
    app.MapGet("/__local/engine/{gameId}", async (string gameId, HttpContext context, EngineAdapter driver) =>
        await driver.Progress(gameId, owners.Resolve(context)) is { } progress ? Results.Ok(progress) : Results.NotFound());
    app.MapGet("/__local/game/{gameId}/bots", async (string gameId, HttpContext context, EngineAdapter driver) =>
        await driver.GetBotsAsync(gameId, owners.Resolve(context), context.RequestAborted) is { } bots ? Results.Ok(bots) : Results.NotFound());
    app.MapPost("/__local/game/{gameId}/bot-focus", async (string gameId, HttpContext context, EngineAdapter driver) =>
    {
        if (!context.Request.HasJsonContentType()) return Results.Problem(statusCode: 415, title: "Only JSON payloads are supported");
        int seat; string? focus;
        try
        {
            using var doc = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
            if (!doc.RootElement.TryGetProperty("seat", out var sProp) || sProp.ValueKind != JsonValueKind.Number || !sProp.TryGetInt32(out seat))
                return Results.BadRequest(new { error = "Missing numeric seat" });
            focus = doc.RootElement.TryGetProperty("focus", out var fProp) && fProp.ValueKind == JsonValueKind.String ? fProp.GetString() : null;
        }
        catch (JsonException) { return Results.BadRequest(new { error = "Malformed JSON" }); }
        var (status, payload) = await driver.SetBotFocusAsync(gameId, owners.Resolve(context), seat, focus, context.RequestAborted);
        return Results.Json(payload, statusCode: status);
    });
    // Empty unless --sandbox: the client patch shows its Sandbox link only when positions exist.
    app.MapGet("/__local/sandbox/positions", (EngineAdapter driver) => Results.Ok(sandbox ? driver.SandboxPositions() : Array.Empty<object>()));
    if(sandbox)
    {
        // Playtest positions (content/sandbox): a page listing them; choosing one starts that game for this browser.
        app.MapGet("/__local/sandbox", () => Results.File(Path.Combine(projectRoot, "tools/Playtest/sandbox.html"), "text/html"));
        app.MapPost("/__local/sandbox/{id}", async (string id, HttpContext context, EngineAdapter driver) =>
            await driver.CreateSandboxAsync(owners.Resolve(context) ?? "", id, context.RequestAborted) is { } gameId ? Results.Ok(new { gameId }) : Results.NotFound());
    }
    if(enginePreview)app.MapGet("/__local/engine/{gameId}/checkpoint", async (string gameId, HttpContext context, EngineAdapter driver) =>
        await driver.Checkpoint(gameId, owners.Resolve(context)) is { } checkpoint ? Results.Text(checkpoint, "application/json") : Results.NotFound());
}
if (fixtures)
{
    app.MapHub<FixtureHub>("/__dev/fixturehub");
    app.MapGet("/__dev/scenarios", (IFixtureScenarioDriver driver) => driver.Scenarios.Select(s => new
    {
        s.FixtureId, s.Description, s.EvidenceClass, s.ClientCompatible,
        steps = s.Steps.Select(step => new { step.StepId, step.ExpectedInput, events = step.Events.Select(e => e.Name) })
    }));
}
app.Map("/api/{**path}", async (HttpContext context, ICompatibilityAdapter adapter) =>
{
    JsonElement? body = null;
    if (context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
    {
        if (!context.Request.HasJsonContentType()) return Results.Problem(statusCode: 415, title: "Only JSON compatibility payloads are supported");
        try
        {
            using var document = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: context.RequestAborted);
            body = document.RootElement.Clone();
        }
        catch (JsonException) { return Results.Problem(statusCode: 400, title: "Malformed JSON"); }
    }
    var owner = owners.Resolve(context);
    long? revision=null;
    if(context.Request.Headers.TryGetValue("X-Local-Revision",out var rawRevision)){
        if(!long.TryParse(rawRevision,out var parsed)||parsed<0)return Results.Problem(statusCode:400,title:"Invalid local revision");revision=parsed;
    }
    var reply = await adapter.HandleAsync(new CompatibilityRequest(context.Request.Method, context.Request.Path, body, owner){ExpectedRevision=revision,Query=context.Request.Query.ToDictionary(q=>q.Key,q=>q.Value.ToString()),OwnerName=owners.Profile(context)?.Name}, context.RequestAborted);
    return Results.Json(reply.Payload, contentType: reply.StatusCode >= 400 ? "application/problem+json" : "application/json", statusCode: reply.StatusCode);
});
// The default fallback pattern excludes filenames; this handler must also serve
// the allowlisted runtime/assets before applying its own narrow SPA fallback.
app.MapFallback("/{**path}", async context =>
{
    var path = context.Request.Path.Value ?? "/";
    if (path == "/api" || path.StartsWith("/gamehub/", StringComparison.Ordinal) || path.StartsWith("/__", StringComparison.Ordinal))
    {
        context.Response.StatusCode = 404;
        return;
    }
    if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
    {
        context.Response.StatusCode = 405;
        return;
    }
    var result = client.FileResult(path);
    // VillainArt on the daily/weekly/random cards asks for /images/cards/<CODE>.webp; serve local .jpg art when available.
    if (result is null && path.StartsWith("/images/cards/", StringComparison.Ordinal))
        result = client.LocalizedCardArt(path) ?? client.CardArtWebpFallback(path) ?? client.FileResult("/images/player-card-back.svg");
    var staticPrefix = new[] { "/_framework", "/images", "/css", "/js", "/fonts", "/sounds", "/_content", "/data", "/i18n" }
        .Any(prefix => path == prefix || path.StartsWith(prefix + '/', StringComparison.Ordinal));
    if (result is null && (path == "/" || (!Path.HasExtension(path) && !staticPrefix && context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.Ordinal))))
        result = Results.File(client.IndexFile, "text/html; charset=utf-8");
    await (result ?? Results.NotFound()).ExecuteAsync(context);
});
await app.StartAsync();
Console.WriteLine($"M3_HOST_READY {app.Urls.Single()}");
if (bindAddress.Equals(IPAddress.Any))
{
    var boundPort = new Uri(app.Urls.Single()).Port;
    foreach (var address in NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up)
        .SelectMany(network => network.GetIPProperties().UnicastAddresses)
        .Select(item => item.Address)
        .Where(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
        .Distinct())
        Console.WriteLine($"Open demo: http://{address}:{boundPort}/?ui=v2");
}
await app.WaitForShutdownAsync();
