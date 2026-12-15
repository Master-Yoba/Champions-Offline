using System.Globalization;
using System.Text.Json;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// G2: the client's campaign pages (docs/progress/g2.md). Runs are solo and belong to the request's owner (the
// client shows campaigns to signed-in profiles). A chapter is a normal local game; its result is recorded the next
// time the run is read after the game ends.
public sealed partial class EngineAdapter
{
    // The signed-in profile's name for this request (host, member and decider names, as live).
    private static readonly AsyncLocal<string?> campaignViewer = new();
    private static string Host => campaignViewer.Value ?? "Local Player";
    private IReadOnlyList<CampaignDefinition> Campaigns => campaignDefinitions;
    private CampaignDefinition? Campaign(string? id) => Campaigns.FirstOrDefault(c => c.Id == id);
    private Random CampaignRandom() => fixedSeed is { } seed ? new Random(unchecked((int)seed)) : new Random();
    private string CardName(string code) => catalog.Definitions.TryGetValue(code, out var d) ? d.Name : code;
    private static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);

    private async ValueTask<CompatibilityReply?> HandleCampaignAsync(string method, string path, JsonElement? body, string? owner, string? ownerName, CancellationToken cancellationToken)
    {
        if (!path.StartsWith("/api/campaigns", StringComparison.Ordinal)) return null;
        campaignViewer.Value = ownerName;
        if (campaignStore is null || owner is null)
            return method == "GET" && path is "/api/campaigns" or "/api/campaigns/runs" ? Reply(200, Array.Empty<object>()) : Reject(404, "Campaigns are not available on this host.");
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        using var held = await campaignStore.LockAsync(cancellationToken);
        if (method == "GET" && parts.Length == 2) return Reply(200, await SummariesAsync(owner, cancellationToken));
        if (method == "GET" && parts.Length == 3 && parts[2] == "runs")
        {
            var runs = new List<object>();
            foreach (var stored in campaignStore.For(owner).Where(r => Campaign(r.Run.CampaignId) is not null))
            { await SettleAsync(stored, cancellationToken); runs.Add(RunDto(stored)); }
            return Reply(200, runs);
        }
        if (method == "POST" && parts.Length == 3 && parts[2] == "start") return Start(body, owner);
        if (method == "GET" && parts.Length == 3 && parts[2] is not ("runs" or "start" or "invites"))
            return Campaign(parts[2]) is { } campaign ? Reply(200, await DetailAsync(campaign, null, owner, cancellationToken)) : Reject(404, "That campaign is not available locally.");
        if (parts.Length < 4 || parts[2] != "runs" || !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var runId))
            return Reject(404, "That campaign page is not available locally.");
        if (campaignStore.Find(runId, owner) is not { } run || Campaign(run.Run.CampaignId) is not { } definition)
            return Reject(404, "That campaign run could not be found, or you are not in it.");
        await SettleAsync(run, cancellationToken);
        var action = parts.Length > 4 ? string.Join('/', parts[4..]) : "";
        try
        {
            switch (method, action)
            {
                case ("GET", ""): return Reply(200, await DetailAsync(definition, run, owner, cancellationToken));
                case ("GET", "interlude"): return Reply(200, Interlude(run, definition));
                case ("POST", "launch"): return await LaunchAsync(run, definition, body, owner, cancellationToken);
                case ("POST", "interlude/decide"): case ("POST", "interlude/vote"):
                    var choice = Body<CampaignChoiceRequest>(body) ?? throw new RuleViolation("Missing choice.");
                    if (run.Run.CurrentGameId is not null) throw new RuleViolation("The chapter is in progress; decide after it ends.");
                    CampaignPlay.Decide(run.Run, choice.Key, choice.Seat, choice.Value, DateTime.UtcNow);
                    campaignStore.Save(run); return Reply(200, Interlude(run, definition));
                // The Market (C8.8): buy, return, heal and unheal between chapters.
                case ("POST", "market"):
                    var trade = Body<CampaignMarketRequest>(body) ?? throw new RuleViolation("Missing market request.");
                    CampaignPlay.Market(catalog, definition, run.Run, trade.Seat, trade.Action ?? "", trade.Code);
                    campaignStore.Save(run); return Reply(200, Interlude(run, definition));
                case ("POST", "rename"):
                    var name = Body<RenameCampaignRunRequest>(body)?.Name?.Trim();
                    if (name is { Length: > 60 }) throw new RuleViolation("Keep the name to 60 characters.");
                    run.Run.Name = string.IsNullOrEmpty(name) ? null : name; campaignStore.Save(run); return Reply(200, RunDto(run));
                case ("POST", "abandon"):
                    Confirm(body, run);
                    if (run.Run.Status == "Active") { run.Run.Status = "Abandoned"; run.Run.CompletedAt = DateTime.UtcNow; campaignStore.Save(run); }
                    return Reply(200, RunDto(run));
                case ("POST", "delete"):
                    Confirm(body, run); campaignStore.Delete(run); return Reply(200, new { deleted = true });
            }
        }
        catch (Exception error) when (error is JsonException or RuleViolation) { return Reject(400, error.Message); }
        return Reject(400, "Local campaign runs are played at this screen: invitations and shared tables are online-only.");
    }
    private static T? Body<T>(JsonElement? body) where T : class => body?.Deserialize<T>(WireJson.Requests);
    private static void Confirm(JsonElement? body, StoredCampaignRun run)
    {
        if (Body<DeleteCampaignRunRequest>(body)?.Confirm != Invariant(run.Run.Id)) throw new RuleViolation("Confirm with the run's number.");
    }

    // A chapter game that ended is recorded; one that was forgotten no longer holds the chapter.
    private async Task SettleAsync(StoredCampaignRun stored, CancellationToken cancellationToken)
    {
        if (stored.Run.CurrentGameId is not { } gameId || Campaign(stored.Run.CampaignId) is not { } definition) return;
        if (!sessions.TryGetValue(gameId, out var session) || session.Coordinator.Forgotten) { stored.Run.CurrentGameId = null; campaignStore!.Save(stored); return; }
        var recorded = await session.Coordinator.ReadAsync(s =>
        {
            if (s.Phase != Phase.GameOver) return false;
            CampaignPlay.Record(catalog, definition, stored.Run, s, DateTime.UtcNow); return true;
        }, cancellationToken);
        if (recorded) campaignStore!.Save(stored);
    }

    private CompatibilityReply Start(JsonElement? body, string owner)
    {
        StartCampaignRequest? request;
        try { request = Body<StartCampaignRequest>(body); } catch (JsonException) { return Reject(400, "Invalid campaign request"); }
        if (request is null || Campaign(request.CampaignId) is not { } campaign) return Reject(400, "That campaign is not available locally.");
        if ((request.StandardTier ?? 1) != 1 || request.ExpertTier is not (null or 0 or 1)) return Reject(400, "Local campaigns play Standard or Expert (Standard II and III and Expert II are not available locally).");
        if (request.Name?.Trim() is { Length: > 60 }) return Reject(400, "Keep the name to 60 characters.");
        var run = CampaignPlay.Start(catalog, campaign, campaignStore!.NextId, request.Name, request.Expert, 1, request.ExpertTier ?? 0, DateTime.UtcNow);
        var stored = new StoredCampaignRun { Owner = owner, Run = run };
        campaignStore.Save(stored);
        return Reply(200, RunDto(stored));
    }

    private async ValueTask<CompatibilityReply> LaunchAsync(StoredCampaignRun stored, CampaignDefinition definition, JsonElement? body, string owner, CancellationToken cancellationToken)
    {
        var request = Body<LaunchChapterRequest>(body) ?? throw new RuleViolation("Missing launch request.");
        // Solo or multi-handed (M1.6): one to four seats, every hero played on this screen.
        if (request.Seats is not { Count: >= 1 and <= 4 } requested) throw new RuleViolation("Launch with one to four seats.");
        if (stored.Run.CurrentGameId is not null) throw new RuleViolation("This chapter is already in progress; resume it from the campaign page.");
        if (stored.Run.Status != "Active") throw new RuleViolation("This campaign is over.");
        var seats = new List<CampaignLaunchSeat>();
        foreach (var seat in requested)
        {
            if (seat.DeckId is not { } deckId) throw new RuleViolation("Choose a deck for each seat.");
            // A starter deck, or a deck this owner imported (a MarvelCDB deck is stored when the seat validates it).
            string identity, deckKey, aspect; PlayerDeckList? list = null;
            if (Precons.FirstOrDefault(d => d.Answers(deckId)) is { } precon) { identity = precon.Identity; deckKey = precon.Id; aspect = precon.Aspect; }
            else if (decks?.Find(deckId, owner) is { } deck && decks.Check(deck).IsValid) { identity = deck.Identity; deckKey = deckId.ToString(CultureInfo.InvariantCulture); aspect = deck.Aspect; list = new(deck.Name, deck.Aspect, new(deck.Cards), deck.Source); }
            else throw new RuleViolation("That deck is not among the starter decks or your legal imported decks.");
            if (!string.Equals(HeroName(identity), seat.HeroName, StringComparison.OrdinalIgnoreCase)) throw new RuleViolation("The seat's hero does not match its deck.");
            seats.Add(new(identity, deckKey, aspect, list));
        }
        // Launch changes the run (decisions applied, the identities fixed): work on a copy until the game exists.
        var run = JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(stored.Run, WireJson.Web), WireJson.Web)!;
        var setup = CampaignPlay.Launch(catalog, definition, run, seats, CampaignRandom());
        var (gameId, refused) = await CreateGameAsync(owner, setup, cancellationToken);
        if (gameId is null) return refused!;
        // A new list: the post-game link reads GameIds without the store lock.
        run.CurrentGameId = gameId; stored.Run = run; stored.GameIds = [.. stored.GameIds, gameId];
        campaignStore!.Save(stored);
        var chapter = definition.Chapters[run.ChapterIndex];
        return Reply(200, new { gameId, chapterTitle = chapter.Title, chapterNumber = run.ChapterIndex + 1 });
    }

    // --- The client's campaign DTOs (captured from the live game; docs/client-dto.md) ------------------------------
    private async Task<object> SummariesAsync(string owner, CancellationToken cancellationToken)
    {
        var list = new List<object>();
        foreach (var campaign in Campaigns)
        {
            var latest = campaignStore!.For(owner).FirstOrDefault(r => r.Run.CampaignId == campaign.Id && r.Run.Status != "Abandoned");
            if (latest is not null) await SettleAsync(latest, cancellationToken);
            list.Add(Summary(campaign, latest));
        }
        return list;
    }
    private Dictionary<string, object?> Summary(CampaignDefinition c, StoredCampaignRun? run) => new()
    {
        ["id"] = c.Id, ["title"] = c.Title, ["blurb"] = c.Blurb, ["creator"] = c.Creator, ["origin"] = c.Origin, ["originUrl"] = "",
        ["isOfficial"] = true, ["boxName"] = c.BoxName, ["chapterCount"] = c.Chapters.Count, ["villainIds"] = c.Chapters.Select(ch => ch.Scenario).ToArray(),
        ["run"] = run is null ? null : RunDto(run),
    };
    private async Task<object> DetailAsync(CampaignDefinition c, StoredCampaignRun? run, string owner, CancellationToken cancellationToken)
    {
        var runs = campaignStore!.For(owner).Where(r => r.Run.CampaignId == c.Id).ToList();
        foreach (var r in runs) await SettleAsync(r, cancellationToken);
        run ??= runs.FirstOrDefault(r => r.Run.Status != "Abandoned");
        var detail = Summary(c, run);
        detail["introduction"] = c.Introduction; detail["campaignRules"] = c.CampaignRules;
        detail["chapters"] = c.Chapters.Select((_, i) => Chapter(c, i, run?.Run)).ToArray();
        detail["runs"] = runs.Select(RunDto).ToArray(); detail["expertDeckLock"] = CampaignPlay.LocksExpertDecks(c) ? "mandatory" : "none";
        return detail;
    }
    private object Chapter(CampaignDefinition c, int index, CampaignRun? run)
    {
        var chapter = c.Chapters[index];
        return new
        {
            id = chapter.Id, title = chapter.Title, number = index + 1, villainId = chapter.Scenario, villainName = chapter.Scenario,
            moduleNames = FixedModules(chapter.Scenario).Concat(catalog.Scenarios[chapter.Scenario].DefaultModules).Select(ClientModule).ToArray(),
            prologue = chapter.Prologue, epilogue = chapter.Epilogue,
            // A standard run leaves out the expert campaign's steps.
            setupInstructions = chapter.SetupInstructions.Where(i => run?.Expert != false || !i.StartsWith("Expert campaign:", StringComparison.Ordinal)).ToArray(),
            isComplete = run is not null && (index < run.ChapterIndex), isCurrent = run is not null && run.Status == "Active" && index == run.ChapterIndex,
            isLocked = run is null ? index > 0 : index > run.ChapterIndex, offers = Array.Empty<object>(),
        };
    }
    private object RunDto(StoredCampaignRun stored)
    {
        var run = stored.Run; var campaign = Campaign(run.CampaignId)!;
        string Label(string key) => campaign.LogLabels?.GetValueOrDefault(key) ?? key;
        var seats = run.Seats.Where(s => s.Identity is not null).ToList();
        return new
        {
            id = run.Id, campaignId = run.CampaignId, campaignTitle = campaign.Title, hostName = Host, yourSeat = 1, inviteCode = (string?)null, name = run.Name,
            chapterIndex = run.ChapterIndex, completed = run.Completed, status = run.Status == "Completed" ? "Won" : run.Status, isExpert = run.Expert, standardTier = run.StandardTier, expertTier = run.ExpertTier,
            isHost = true, attempts = run.Attempts, currentGameId = run.CurrentGameId, identities = seats.Select(s => HeroName(s.Identity!)).ToArray(),
            // The identity shows with the seat; the live log does not repeat it.
            log = run.Log.Where(l => l.Key != "identity").Select(l => new { key = l.Key, value = l.Label ?? l.Value, label = Label(l.Key), seat = l.Seat }).ToArray(),
            seats = seats.Select(s => new
            {
                seatNumber = s.Number, heroName = HeroName(s.Identity!), isHost = true, isYou = true, hasMember = false, memberName = Host,
                // The expert campaign's deck lock (The Galaxy's Most Wanted): the aspect and basic cards the seat started with.
                overlay = new { added = s.Added.Select(CardRef).ToArray(), banned = s.Banned.Select(CardName).ToArray(), deckLocked = run.Expert && s.Locked is not null,
                    lockedCards = run.Expert && s.Locked is { } locked ? locked.Where(c => !c.StartsWith("aspect:", StringComparison.Ordinal)).Distinct().Select(CardRef).ToArray() : Array.Empty<object>() },
            }).ToArray(),
            lastResult = run.LastResult is not { } last ? null : new
            {
                chapterNumber = last.ChapterNumber, chapterTitle = last.ChapterTitle, won = last.Won, outcome = last.Outcome,
                changes = last.Changes.Select(ch => new { key = ch.Key, seat = ch.Seat, label = Label(ch.Key), before = ch.BeforeLabel ?? ch.Before, after = ch.Label ?? ch.After }).ToArray(),
                // The client reads every change that is not a ban as "added to the deck"; removals show in the log changes.
                deckChanges = last.DeckChanges.Where(d => d.Kind != "removed").Select(d => new { seat = d.Seat, kind = d.Kind, card = CardName(d.Card) }).ToArray(),
                at = last.At,
            },
            createdAt = run.CreatedAt, lastPlayedAt = run.LastPlayedAt, completedAt = run.CompletedAt,
        };
    }
    private object CardRef(string code) => new { code, name = CardName(code), imageUrl = "/images/cards/" + code + ".jpg" };
    private object OptionCard(string code) => new
    {
        code, name = CardName(code), imageUrl = "/images/cards/" + code + ".jpg", aspect = catalog.Definitions.TryGetValue(code, out var d) ? d.Aspect == "campaign" ? "Basic" : Title(d.Aspect ?? "") : null, // live shows campaign cards as Basic
        type = d is null ? null : Title(d.Type), caption = (string?)null, wide = false,
    };
    // CampaignMarketDto: open between chapters; each seat's units, market cards and (expert) the heal for the next chapter.
    private object? Market(CampaignRun run, CampaignDefinition campaign)
    {
        var market = CampaignPlay.MarketCards(catalog, campaign);
        if (market.Count == 0) return null;
        var closed = CampaignPlay.MarketClosed(run);
        return new
        {
            open = closed is null, closedReason = closed, healOffered = CampaignPlay.HealOffered(campaign, run),
            seats = run.Seats.Where(s => s.Identity is not null).Select(s => new
            {
                seat = s.Number, heroName = HeroName(s.Identity!), units = s.Units, canAct = closed is null,
                owned = s.Added.Where(market.ContainsKey).ToArray(), returnable = s.Bought.ToArray(),
                remainingHitPoints = run.Expert ? s.RemainingHitPoints ?? CampaignPlay.PrintedHitPoints(catalog, s) : (int?)null,
                printedHitPoints = run.Expert ? CampaignPlay.PrintedHitPoints(catalog, s) : (int?)null,
                canHeal = closed is null && CampaignPlay.CanHeal(catalog, campaign, run, s), healPaid = s.HealPaid,
            }).ToArray(),
            cards = market.Select(m => { var d = catalog.Definitions[m.Key]; return new
            {
                code = m.Key, name = d.Name, type = Title(d.Type), traits = string.Join(" ", d.Traits.Select(t => t + ".")), unitCost = m.Value, resourceCost = d.Cost,
                imageUrl = "/images/cards/" + m.Key + ".jpg", ownedBySeat = run.Seats.FirstOrDefault(s => s.Added.Contains(m.Key))?.Number,
            }; }).ToArray(),
        };
    }
    private object Interlude(StoredCampaignRun stored, CampaignDefinition campaign)
    {
        var run = stored.Run;
        return new
        {
            run = RunDto(stored), nextChapter = CampaignPlay.NextChapter(campaign, run) is null ? null : Chapter(campaign, run.ChapterIndex, run),
            firstPlayerSeat = 1, yourSeat = 1, chapterInProgress = run.CurrentGameId is not null, openTableId = (string?)null,
            choices = run.Choices.Select(c => new
            {
                id = c.Key + ":" + Invariant(c.Seat), key = c.Key, seat = c.Seat, isTableWide = false, label = c.Label,
                options = c.Options.Select(o => new { value = o.Value, label = o.Label, cards = o.Cards.Select(OptionCard).ToArray() }).ToArray(),
                subjectCard = (object?)null, distinctAcrossSeats = c.DistinctAcrossSeats, deciderSeat = c.Seat, deciderName = Host, youDecide = true,
                votes = Array.Empty<object>(), decision = c.Decision, decidedBySeat = c.Decision is null ? (int?)null : c.Seat, decidedAt = c.DecidedAt,
            }).ToArray(),
            // Endeavor rewards are online-only; The Market (The Galaxy's Most Wanted) is the run's.
            rewards = Array.Empty<object>(), supportAsk = false, market = Market(run, campaign),
        };
    }
}
