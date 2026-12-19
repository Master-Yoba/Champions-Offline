using System.Reflection;
using System.Text.Json;

namespace MarvelChampions.Local.Engine;

// Campaign mode (roadmap G2). A campaign's chapters play scenarios in order; a run records the campaign log, each
// seat's deck changes and the choices its victory instructions ask for. Definitions are content
// (content/campaigns.json); each campaign's setup and victory instructions are a CampaignRules script in Content.
public sealed record CampaignChapterDefinition(string Id, string Title, string Scenario, string Prologue,
    List<string> SetupInstructions, List<string> VictoryInstructions, string Epilogue = "");
public sealed record CampaignDefinition(string Id, string Title, string Pack, string Blurb, string Creator, string Origin, string BoxName,
    string Introduction, List<string> CampaignRules, List<CampaignChapterDefinition> Chapters, Dictionary<string, string>? LogLabels = null,
    List<string>? EncounterSets = null);
// EncounterSets: campaign-only encounter sets its setup instructions add (The Galaxy's Most Wanted's Campaign – Challenge
// side schemes and Badoon Headhunter).

// A run. Status, as live: Active, Won, Lost (expert Red Skull), Abandoned. ChapterIndex is the next chapter.
public sealed class CampaignRun
{
    public int Id { get; set; }
    public string CampaignId { get; set; } = "";
    public string? Name { get; set; }
    public bool Expert { get; set; }
    public int StandardTier { get; set; } = 1;
    public int ExpertTier { get; set; }
    public int ChapterIndex { get; set; }
    public string Status { get; set; } = "Active";
    // Lost attempts at the current chapters (the live game counts replays, not wins).
    public int Attempts { get; set; }
    public string? CurrentGameId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastPlayedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<CampaignSeat> Seats { get; set; } = [new()];
    public List<CampaignLogEntry> Log { get; set; } = [];
    public List<CampaignChoice> Choices { get; set; } = [];
    public string? PrivateState { get; set; }
    public CampaignResult? LastResult { get; set; }
    // Deck changes the interlude's decisions made at a launch; the next result reports them, as live.
    public List<CampaignDeckChange> CarriedDeckChanges { get; set; } = [];
    // Every run that is not Active is over, abandoned ones included, as live ("Completed": a won run saved by an
    // earlier build).
    public bool Completed => Status != "Active";
    // The difficulty chapters are played in: an expert set (expert tier) means Expert.
    public string Difficulty => ExpertTier > 0 ? "expert" : "standard";
}
// One player's seat: the identity fixed by the first chapter, the deck last used, and the campaign's changes to it.
public sealed class CampaignSeat
{
    public int Number { get; set; } = 1;
    public string? Identity { get; set; }
    public string? DeckId { get; set; }
    public string? Aspect { get; set; }
    public List<string> Added { get; set; } = [];
    public List<string> Banned { get; set; } = [];
    public int? RemainingHitPoints { get; set; }
    // The Market (The Galaxy's Most Wanted): unspent units; market cards bought since the last scenario was won, which can
    // still be returned; an expert heal paid for the next chapter.
    public int Units { get; set; }
    public List<string> Bought { get; set; } = [];
    public bool HealPaid { get; set; }
    // Expert campaign deck customization restriction: the aspect and basic cards of the deck the seat first played.
    public List<string>? Locked { get; set; }
}
public sealed class CampaignLogEntry
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Label { get; set; }
    public int? Seat { get; set; }
}
// A choice the victory instructions (or an expert step) ask for. DistinctAcrossSeats: two seats cannot take the
// same option (Hydra Campaign cards exist once). Decision is null until decided; "none" declines an optional one.
// A decision may change until the next chapter launches, which applies it (an undecided optional choice is declined).
public sealed class CampaignChoice
{
    public string Key { get; set; } = "";
    public int Seat { get; set; } = 1;
    public string Label { get; set; } = "";
    public List<CampaignChoiceOption> Options { get; set; } = [];
    public bool DistinctAcrossSeats { get; set; }
    public bool Optional { get; set; }
    public string? Decision { get; set; }
    public DateTime? DecidedAt { get; set; }
}
public sealed record CampaignChoiceOption(string Value, string Label, List<string> Cards);
// A seat at a chapter's launch: its hero, deck and aspect.
public sealed record CampaignLaunchSeat(string Identity, string DeckId, string Aspect, PlayerDeckList? DeckList);
public sealed class CampaignResult
{
    public int ChapterNumber { get; set; }
    public string ChapterTitle { get; set; } = "";
    public bool Won { get; set; }
    // "advanced" (won), "replay" (lost: reset the scenario), "won" (the campaign is won), "lost" (the campaign is lost),
    // as the live game names them.
    public string Outcome { get; set; } = "";
    public List<CampaignLogChange> Changes { get; set; } = [];
    public List<CampaignDeckChange> DeckChanges { get; set; } = [];
    public DateTime At { get; set; }
}
// Label and BeforeLabel: the values as the player reads them (Before and After are the logged values).
public sealed record CampaignLogChange(string Key, int? Seat, string? Label, string? Before, string? After, string? BeforeLabel = null);
public sealed record CampaignDeckChange(int Seat, string Kind, string Card);

// A campaign's setup and victory instructions (Content: [CampaignRules("id")]).
[AttributeUsage(AttributeTargets.Class)]
internal sealed class CampaignRulesAttribute(string id) : Attribute { public string Id { get; } = id; }
internal abstract class CampaignRules
{
    // The next chapter's setup for a seat (added and removed cards come from the seat).
    public virtual List<string> Modules(Catalog catalog, CampaignRun run, ScenarioDefinition scenario, Random random) => scenario.DefaultModules;
    public virtual IEnumerable<CampaignChoice> InitialChoices(Catalog catalog, CampaignRun run) => [];
    public abstract CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random);
    // The victory instructions: log entries, deck changes and choices. Runs before the chapter index advances.
    public abstract void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result);
    // An expert Red Skull loss ends the campaign.
    public virtual void Defeat(Catalog catalog, CampaignRun run, GameState game) { }
    public virtual bool LossEndsCampaign(CampaignRun run) => false;
    // Choices offered before the next chapter (expert campaign: an obligation to heal).
    public virtual IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run) => [];
    // Apply a decided choice.
    public abstract void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random);
    // The Market: each card's unit cost (none: the campaign has no market).
    public virtual IReadOnlyDictionary<string, int> Market(Catalog catalog) => new Dictionary<string, int>();
    // Expert campaign: a seat may pay 1 unit to heal its identity before the next chapter.
    public virtual bool HealOffered(CampaignRun run) => false;
    // Expert campaign: the aspect and basic cards are locked for the whole campaign (expertDeckLock "mandatory").
    public virtual void ValidateDeck(IReadOnlyDictionary<string,int> cards) { }
    public virtual bool LocksExpertDecks => false;
}

// A campaign's own setup steps inside the chapter game (CampaignSetup.Steps; Content: [CampaignRules("id")]). Setup runs
// with the scenario's (it cannot pause); AfterMulligan queues the steps that ask the players something or can start an
// attack, once the mulligans are done; each queued EffectKind.CampaignStep comes back to Step.
internal abstract class CampaignGame
{
    public virtual bool PreventsEntry(GameEngine e, GameState s, string id) => false;
    private static readonly Dictionary<string, CampaignGame> Games = typeof(CampaignGame).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(CampaignGame).IsAssignableFrom(t) && t.GetCustomAttribute<CampaignRulesAttribute>() is not null)
        .ToDictionary(t => t.GetCustomAttribute<CampaignRulesAttribute>()!.Id, t => (CampaignGame)Activator.CreateInstance(t, nonPublic: true)!);
    public static CampaignGame? For(string? campaign) => campaign is not null && Games.TryGetValue(campaign, out var game) ? game : null;
    public virtual void Setup(GameEngine e, GameState s, CampaignSetup campaign) { }
    public virtual bool HandlesOpeningHand => false;
    public virtual IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign) => [];
    public virtual void Step(GameEngine e, GameState s, Effect effect) { }
}

public static class CampaignPlay
{
    private static readonly Dictionary<string, CampaignRules> Rules = typeof(CampaignRules).Assembly.GetTypes()
        .Where(t => !t.IsAbstract && typeof(CampaignRules).IsAssignableFrom(t) && t.GetCustomAttribute<CampaignRulesAttribute>() is not null)
        .ToDictionary(t => t.GetCustomAttribute<CampaignRulesAttribute>()!.Id, t => (CampaignRules)Activator.CreateInstance(t, nonPublic: true)!);
    private static CampaignRules RulesFor(string id) => Rules.TryGetValue(id, out var rules) ? rules : throw new InvalidOperationException("No rules for campaign " + id);
    public static bool Supported(string id) => Rules.ContainsKey(id);

    public static IReadOnlyList<CampaignDefinition> Load(string root)
    {
        var path = Path.Combine(root, "content/campaigns.json");
        if (!File.Exists(path)) return [];
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 1) throw new InvalidDataException("Unsupported campaigns schema");
        return doc.RootElement.GetProperty("campaigns").Deserialize<List<CampaignDefinition>>(new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
    }

    public static CampaignRun Start(Catalog catalog, CampaignDefinition campaign, int id, string? name, bool expert, int standardTier, int expertTier, DateTime now)
    {
        var run = new CampaignRun { Id = id, CampaignId = campaign.Id, Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(), Expert = expert,
            StandardTier = Math.Max(1, standardTier), ExpertTier = Math.Max(0, expertTier), CreatedAt = now };
        run.Choices.AddRange(RulesFor(campaign.Id).InitialChoices(catalog, run));
        return run;
    }

    public static CampaignChapterDefinition? NextChapter(CampaignDefinition campaign, CampaignRun run) =>
        run.Completed || run.ChapterIndex >= campaign.Chapters.Count ? null : campaign.Chapters[run.ChapterIndex];
    public static IEnumerable<CampaignChoice> Pending(CampaignRun run) => run.Choices.Where(c => c.Decision is null);
    // Choices the next chapter cannot launch without.
    public static IEnumerable<CampaignChoice> Required(CampaignRun run) => Pending(run).Where(c => !c.Optional);

    // Launch the next chapter for the seat's identity and deck: the chapter game's setup. The identity is fixed by the
    // first chapter; later chapters may use another deck of the same identity (deck customization between scenarios).
    public static GameSetup Launch(Catalog catalog, CampaignDefinition campaign, CampaignRun run, string identity, string deckId, string aspect, PlayerDeckList? deckList, Random random) =>
        Launch(catalog, campaign, run, [new(identity, deckId, aspect, deckList)], random);
    // Several seats (M1.6, multi-handed): the first chapter fixes how many and their heroes; each seat keeps its number
    // (the expert campaign set it uses) and its deck changes. Seat 1 is the first player.
    public static GameSetup Launch(Catalog catalog, CampaignDefinition campaign, CampaignRun run, IReadOnlyList<CampaignLaunchSeat> launched, Random random)
    {
        if (run.Status != "Active") throw new RuleViolation("This campaign is over.");
        if (Required(run).Any()) throw new RuleViolation("Decide the campaign's pending choices first.");
        var chapter = NextChapter(campaign, run) ?? throw new RuleViolation("No chapter left to play.");
        if (launched.Count is < 1 or > 4) throw new RuleViolation("A campaign is played by one to four heroes.");
        if (launched.Select(l => l.Identity).Distinct().Count() != launched.Count) throw new RuleViolation("Each hero can be played only once.");
        var fixedSeats = run.Seats.Where(s => s.Identity is not null).ToList();
        if (fixedSeats.Count > 0 && (fixedSeats.Count != launched.Count || fixedSeats.Where((s, i) => s.Identity != launched[i].Identity).Any()))
            throw new RuleViolation("This run's heroes are fixed: play the same identities, in the same seats, for the whole campaign.");
        if (fixedSeats.Count == 0) run.Seats = launched.Select((_, i) => run.Seats.ElementAtOrDefault(i) is { } kept ? kept : new CampaignSeat { Number = i + 1 }).ToList();
        var scenario = catalog.Scenarios[chapter.Scenario];
        var difficulty = run.Difficulty;
        if (!scenario.Offers(difficulty)) throw new RuleViolation("This chapter is not offered in " + difficulty + ".");
        var rules = RulesFor(campaign.Id);
        foreach (var launch in launched) rules.ValidateDeck(launch.DeckList?.Cards ?? catalog.Decks[launch.DeckId].Cards);
        var carried = new CampaignResult();
        foreach (var choice in run.Choices.Where(c => c.Decision is not (null or "none"))) rules.Decide(catalog, run, choice, carried, random);
        run.CarriedDeckChanges.AddRange(carried.DeckChanges);
        run.Choices.Clear();
        var setups = new List<(CampaignLaunchSeat Launch, CampaignSetup Setup)>();
        for (var i = 0; i < launched.Count; i++)
        {
            var seat = run.Seats[i]; var (identity, deckId, aspect, deckList) = launched[i];
            var banned = seat.Banned.ToHashSet();
            var cards = deckList?.Cards ?? catalog.Decks[deckId].Cards;
            if (run.Expert && rules.LocksExpertDecks)
            {
                var locked = Lockable(catalog, aspect, cards);
                if (seat.Locked is null) seat.Locked = locked;
                else if (!seat.Locked.Order(StringComparer.Ordinal).SequenceEqual(locked.Order(StringComparer.Ordinal)))
                    throw new RuleViolation($"Expert campaign: seat {seat.Number} must keep the aspect and basic cards it started the campaign with.");
            }
            var chapterSetup = rules.ChapterSetup(catalog, run, seat, random);
            // The seat's campaign cards, and the cards this chapter's setup shuffles into its deck (Shawarma, System Shock).
            var added = seat.Added.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
            foreach (var (code, count) in chapterSetup.AddedCards ?? []) added[code] = added.GetValueOrDefault(code) + count;
            setups.Add((launched[i], chapterSetup with
            {
                AddedCards = added,
                RemovedCards = cards.Keys.Where(banned.Contains).ToList(),
            }));
            seat.Identity = identity; seat.DeckId = deckId; seat.Aspect = aspect;
            // Setup (chapter 1): each player records their identity in the campaign log.
            if (!run.Log.Any(l => l.Key == "identity" && l.Seat == seat.Number))
                Log(run, null, "identity", identity, catalog.Definitions[catalog.Identities[identity].HeroFace].Name, seat.Number);
        }
        var (first, firstSetup) = setups[0];
        var modules = rules.Modules(catalog, run, scenario, random);
        return new GameSetup(first.Identity, first.DeckId, chapter.Scenario, difficulty, [.. modules], first.DeckList, firstSetup,
            setups.Count > 1 ? setups.Skip(1).Select(x => new SeatSetup(x.Launch.Identity, x.Launch.DeckId, x.Launch.DeckList, x.Setup)).ToList() : null);
    }

    // A chapter game finished: record its result and apply the victory instructions or the loss.
    public static CampaignResult Record(Catalog catalog, CampaignDefinition campaign, CampaignRun run, GameState game, DateTime now)
    {
        var chapter = NextChapter(campaign, run) ?? throw new InvalidOperationException("No chapter in progress.");
        var won = game.Result == "Victory";
        var result = new CampaignResult { ChapterNumber = run.ChapterIndex + 1, ChapterTitle = chapter.Title, Won = won, At = now, DeckChanges = [.. run.CarriedDeckChanges] };
        run.CarriedDeckChanges.Clear();
        var rules = RulesFor(campaign.Id);
        run.LastPlayedAt = now; run.CurrentGameId = null;
        if (!won) { run.Attempts++; rules.Defeat(catalog,run,game); }
        if (won)
        {
            // Bought market cards stay in the decks now; a paid heal was used.
            foreach (var seat in run.Seats) { seat.Bought.Clear(); seat.HealPaid = false; }
            rules.Victory(catalog, run, game, result);
            run.ChapterIndex++;
            if (run.Status=="Lost") { run.CompletedAt=now; result.Outcome="lost"; result.Won=false; }
            else if (run.ChapterIndex >= campaign.Chapters.Count) { run.Status = "Won"; run.CompletedAt = now; result.Outcome = "won"; }
            else { result.Outcome = "advanced"; run.Choices.AddRange(rules.BeforeChapter(catalog, run)); }
        }
        else if (rules.LossEndsCampaign(run)) { run.Status = "Lost"; run.CompletedAt = now; result.Outcome = "lost"; }
        else result.Outcome = "replay";
        run.LastResult = result;
        return result;
    }

    // The aspect and basic cards of a deck, one entry per copy, with its aspect (the expert deck lock).
    private static List<string> Lockable(Catalog catalog, string aspect, IReadOnlyDictionary<string, int> cards) =>
        [.. cards.Where(c => catalog.Definitions[c.Key].Aspect is "basic" || DeckRules.Aspects.Contains(catalog.Definitions[c.Key].Aspect)).SelectMany(c => Enumerable.Repeat(c.Key, c.Value)), "aspect:" + aspect];

    // The Market (The Galaxy's Most Wanted, Units and The Market): between scenarios each seat spends its units on market
    // cards, one copy of each for the group; one bought since the last scenario was won can be returned (the live help
    // text). Expert campaign: 1 unit heals the identity to its printed hit points for the next chapter.
    public static IReadOnlyDictionary<string, int> MarketCards(Catalog catalog, CampaignDefinition campaign) => RulesFor(campaign.Id).Market(catalog);
    public static bool HealOffered(CampaignDefinition campaign, CampaignRun run) => RulesFor(campaign.Id).HealOffered(run);
    public static bool LocksExpertDecks(CampaignDefinition campaign) => Rules.TryGetValue(campaign.Id, out var rules) && rules.LocksExpertDecks;
    public static string? MarketClosed(CampaignRun run) =>
        run.Status != "Active" ? "The campaign is over." : run.CurrentGameId is not null ? "The chapter is in progress; the Market opens again after it."
        : run.ChapterIndex == 0 ? "The Market opens once the first scenario is won." : null;
    public static int PrintedHitPoints(Catalog catalog, CampaignSeat seat) => seat.Identity is null ? 0 : catalog.Definitions[catalog.Identities[seat.Identity].HeroFace].Health;
    public static bool CanHeal(Catalog catalog, CampaignDefinition campaign, CampaignRun run, CampaignSeat seat) =>
        HealOffered(campaign, run) && !seat.HealPaid && seat.Units >= 1 && seat.RemainingHitPoints is { } hp && hp > 0 && hp < PrintedHitPoints(catalog, seat);
    public static void Market(Catalog catalog, CampaignDefinition campaign, CampaignRun run, int seatNumber, string action, string? code)
    {
        if (MarketClosed(run) is { } closed) throw new RuleViolation(closed);
        var seat = run.Seats.FirstOrDefault(s => s.Number == seatNumber && s.Identity is not null) ?? throw new RuleViolation("No such seat.");
        var market = MarketCards(catalog, campaign);
        switch (action)
        {
            case "buy":
                if (code is null || !market.TryGetValue(code, out var cost)) throw new RuleViolation("That card is not in The Market.");
                if (run.Seats.Any(s => s.Added.Contains(code))) throw new RuleViolation("Only one copy of each market card can be used by the group.");
                if (seat.Units < cost) throw new RuleViolation($"{catalog.Definitions[code].Name} costs {cost} units; seat {seat.Number} has {seat.Units}.");
                seat.Units -= cost; seat.Added.Add(code); seat.Bought.Add(code);
                break;
            case "return":
                if (code is null || !seat.Bought.Contains(code)) throw new RuleViolation("Only a card bought since the last scenario was won can be returned.");
                seat.Units += market[code]; seat.Added.Remove(code); seat.Bought.Remove(code);
                break;
            case "heal":
                if (!CanHeal(catalog, campaign, run, seat)) throw new RuleViolation("This seat cannot pay to heal now.");
                seat.Units--; seat.HealPaid = true;
                break;
            case "unheal":
                if (!seat.HealPaid) throw new RuleViolation("No heal was paid.");
                seat.Units++; seat.HealPaid = false;
                break;
            default: throw new RuleViolation("Unknown market action.");
        }
        LogMarket(catalog, market, run, null, seat);
    }
    // The seat's units and market cards in the campaign log.
    internal static void LogMarket(Catalog catalog, IReadOnlyDictionary<string, int> market, CampaignRun run, CampaignResult? result, CampaignSeat seat)
    {
        var owned = seat.Added.Where(market.ContainsKey).ToList();
        var units = seat.Units.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Log(run, result, "units", units, units + (seat.HealPaid ? " (1 paid to heal)" : ""), seat.Number);
        if (owned.Count > 0 || run.Log.Any(l => l.Key == "market" && l.Seat == seat.Number))
            Log(run, result, "market", string.Join(",", owned), owned.Count == 0 ? "None" : string.Join("|", owned.Select(c => catalog.Definitions[c].Name)), seat.Number);
    }

    // Record (or, with no value, take back) a decision; the next launch applies it.
    public static void Decide(CampaignRun run, string key, int seat, string? value, DateTime now)
    {
        var choice = run.Choices.FirstOrDefault(c => c.Key == key && c.Seat == seat) ?? throw new RuleViolation("That choice is not pending.");
        if (string.IsNullOrEmpty(value)) { choice.Decision = null; choice.DecidedAt = null; return; }
        if (value == "none" ? !choice.Optional : choice.Options.All(o => o.Value != value)) throw new RuleViolation("Choose one of the offered options.");
        if (choice.DistinctAcrossSeats && value != "none" && run.Choices.Any(c => c != choice && c.Key == key && c.Decision == value)) throw new RuleViolation("Another player took that option.");
        choice.Decision = value; choice.DecidedAt = now;
    }

    public static void Log(CampaignRun run, CampaignResult? result, string key, string value, string? label = null, int? seat = null, bool replace = true)
    {
        var existing = replace ? run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat) : null;
        result?.Changes.Add(new(key, seat, label, existing?.Value, value, existing?.Label));
        if (existing is not null) { existing.Value = value; existing.Label = label ?? existing.Label; }
        else run.Log.Add(new() { Key = key, Value = value, Label = label, Seat = seat });
    }
    public static void AddCard(CampaignRun run, CampaignResult? result, int seat, string code)
    {
        run.Seats.First(s => s.Number == seat).Added.Add(code);
        result?.DeckChanges.Add(new(seat, "added", code));
    }
    public static void RemoveCard(CampaignRun run, CampaignResult? result, int seat, string code)
    {
        run.Seats.First(s => s.Number == seat).Added.Remove(code);
        result?.DeckChanges.Add(new(seat, "removed", code));
    }
    public static void BanCard(CampaignRun run, CampaignResult? result, int seat, string code)
    {
        var s = run.Seats.First(x => x.Number == seat);
        if (!s.Banned.Contains(code)) s.Banned.Add(code);
        result?.DeckChanges.Add(new(seat, "banned", code));
    }
}
