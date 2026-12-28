using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MarvelChampions.Local.Engine;

// One playable identity: its faces, obligation and nemesis set (content/identities.json).
// InvocationSet: a second deck the identity starts with (Doctor Strange's Invocation deck).
// AspectCount: aspects chosen during deck-building (Spider-Woman's Double Agent: 2).
// OffAspectCards: cards of the named type with any listed trait a one-aspect deck may take from other aspects, up to Count if specified (Gamora's
// Skilled Tactician: 6 attack and/or thwart events); they count toward the deck size (Gamora rulesheet FAQ).
// SecondHeroFace: a three-sided identity's other hero form (Ant-Man's Giant form; HeroFace is Tiny).
// Companion: an identity split over two cards (SP//dr): the other card's faces, [alter-ego form's, hero form's] (the Inactive
// SP//dr Suit support, the SP//dr upgrade attached to the Suit).
// Counter: the type of counter the identity card holds (Drax: vengeance), which a counter placed on "your identity" takes.
// Versions: the later identity cards of a progressing identity, each its [hero face, alter-ego face] (Ironheart: Versions 2
// and 3, set aside at setup and swapped in by Level Up!).
public sealed record OffAspectCards(string Type, List<string> Traits, int? Count = null, int? OptionalFullTitles = null);
// SetAsideSet: an identity-specific set MarvelCDB files separately from the hero set (Iceman's six Frostbite copies):
// the copies begin the game set aside and are neither required by, nor rejected from, a decklist (DeckRules).
public sealed record IdentityDefinition(string Id, string HeroFace, string AlterEgoFace, string Obligation, string NemesisSet, string? InvocationSet = null, int AspectCount = 1, string? SecondHeroFace = null,
    OffAspectCards? OffAspectCards = null, List<List<string>>? Versions = null, string? Counter = null, List<string>? Companion = null, string? WeatherSet = null, string? SetAsideSet = null)
{
    public string FaceFor(Form form) => form == Form.Hero ? HeroFace : AlterEgoFace;
    public IReadOnlyList<string> HeroFaces => SecondHeroFace is null ? [HeroFace] : [HeroFace, SecondHeroFace];
    public IReadOnlyList<string> Faces => [.. HeroFaces, AlterEgoFace];
    // Every face of every version, for the catalog and deck import.
    public IReadOnlyList<string> AllFaces => [.. Faces, .. (Versions ?? []).SelectMany(v => v), .. Companion ?? []];
    // The identity as its version `version` (0: the first, printed one).
    public IdentityDefinition AtVersion(int version) => version <= 0 || Versions is null ? this : this with { HeroFace = Versions[version - 1][0], AlterEgoFace = Versions[version - 1][1] };
}
// A scenario: villain and main-scheme stages and its encounter sets (content/scenarios.json).
// Most scenarios name one villain's stages; Villains lists several (The Wrecking Crew).
// PlayerEncounterCards false leaves out each identity's obligation and nemesis set. ClientName is
// the frozen client's built-in villain-picker label when it differs from Name.
public sealed record ScenarioDefinition(string Id, Dictionary<string, List<string>>? VillainStages, List<string> MainSchemeStages,
    List<string> EncounterSets, Dictionary<string, List<string>> DifficultySets, List<string> DefaultModules, Dictionary<string,int>? EncounterCardQuantities = null, string? Name = null,
    List<ScenarioVillain>? Villains = null, bool PlayerEncounterCards = true, string? ClientName = null,
    Dictionary<string, List<string>>? SeparateDecks = null, List<string>? SetAside = null, List<string>? ClientFixedModules = null,
    List<string>? SetAsideSets = null, bool ModulesSetAside = false, bool VillainsReturn = false, bool VillainDeck = false, bool ShuffledMainSchemes = false,
    Dictionary<string,string>? MainSchemeStage1Options = null, Dictionary<string,string>? MainSchemeStage2Options = null,
    List<string>? ExcludedModules = null)
{
    // The pinned client sends printed titles. Keep the two small maps on the scenario,
    // resolving a pair only when starting a game, never multiplying the setup list.
    public IEnumerable<string> AllMainSchemes => MainSchemeStage1Options is null ? MainSchemeStages :
        MainSchemeStage1Options.Values.Concat(MainSchemeStage2Options!.Values);

    public bool AcceptsStages(string? first, string? second) =>
        first is null && second is null ||
        first is not null && second is not null &&
        MainSchemeStage1Options?.ContainsKey(first) == true && MainSchemeStage2Options?.ContainsKey(second) == true;

    public List<string> SelectedStages(GameSetup setup)
    {
        if (!AcceptsStages(setup.MainSchemeStage1, setup.MainSchemeStage2))
            throw new InvalidDataException("Invalid main scheme selection for " + Id);
        return setup.MainSchemeStage1 is null ? MainSchemeStages :
            [MainSchemeStage1Options![setup.MainSchemeStage1], MainSchemeStage2Options![setup.MainSchemeStage2!]];
    }

    // ShuffledMainSchemes: the later main scheme stages are shuffled at setup (Mansion Attack), so a stage's place is how many
    // came before it, not its position in MainSchemeStages.
    // VillainDeck: the villain stages are a shuffled villain deck of one-stage villains, the top one in play, the others set
    // aside facedown in an order the players do not know (Mansion Attack); the scenario's scripts shuffle and reveal it.
    // VillainsReturn: a defeated villain is set aside and can come back, and the players may have no villain in play
    // (The Sinister Six): the active counter is then held by a set-aside villain until one enters (main scheme's
    // VillainWouldActivate).
    // ModulesSetAside: the chosen modular sets start set aside instead of in the encounter deck, and the scenario shuffles
    // them in one at a time (The Hood: "Choose 7 modular encounter sets and set them aside").
    // SetAsideSets: whole encounter sets that start set aside instead of in the encounter deck, and are not module choices
    // (Escape the Museum: "Set aside the Ship Command modular encounter set").
    // ClientFixedModules: the scenario's own sets that the client's setup request always lists among the
    // modular sets (OfficialCatalog DefaultModules: Hydra Patrol for Taskmaster); not a module choice.
    // SetAside: cards of the scenario's sets that start set aside, out of play (Hunting Down Heroes 1A:
    // "Set each Captive ally aside"); cards the encounter recipe would not include, such as allies.
    // SeparateDecks: encounter sets that form a face-down deck of their own beside the main-scheme
    // deck (Crossbones' Experimental Weapons); their cards are in the encounter recipe, tagged with the
    // deck's key as their pile, and join the ordinary encounter deck when an effect reveals them.
    public IReadOnlyList<ScenarioVillain> VillainList => Villains ?? [new(ScenarioVillain.SingleKey, VillainStages ?? throw new InvalidDataException("Scenario has no villain: " + Id))];
    public bool Offers(string difficulty) => VillainList.All(v => v.Stages.ContainsKey(difficulty));
}
// One villain of a scenario: its stages per difficulty, activation order, and the encounter sets
// that form its own encounter deck (none: its cards join the shared encounter deck).
public sealed record ScenarioVillain(string Key, Dictionary<string, List<string>> Stages, int Order = 1, List<string>? EncounterSets = null)
{
    public const string SingleKey = "villain";
}
// A fixed player deck (content/decks.json). MarvelCdbDeckId is MarvelCDB's published precon
// decklist when it matches exactly, otherwise a documented local ID; LegacyDeckIds are earlier
// IDs still accepted (the client remembers recent deck IDs).
// Aspect2: the second aspect of a two-aspect deck (Spider-Woman), shown beside Aspect.
public sealed record DeckDefinition(string Id, string Name, string Identity, string Aspect, int MarvelCdbDeckId, Dictionary<string, int> Cards, string PreconId = "", string PreconName = "", List<int>? LegacyDeckIds = null, string? Aspect2 = null)
{
    public bool Answers(long deckId) => MarvelCdbDeckId == deckId || (LegacyDeckIds?.Contains((int)Math.Min(deckId, int.MaxValue)) ?? false);
}
// Card packs whose MarvelCDB snapshot is loaded (content/supported.json).
// PlayerCards false: the pack is loaded for its encounter content, and its player cards are not
// reachable through deck import until its hero steps (C6: The Rise of Red Skull before Hawkeye).
public sealed record AspectEncounter(string Aspect, string Set, string Entry);
public sealed record PackDefinition(string Code, string Name, bool PlayerCards = true, bool DirectAllyAttacks = false);
// Supported identities with their decks, and scenarios with difficulties and allowed module
// sets; every combination is an offered setup (content/supported.json, schema 2). A scenario
// lists its module combinations (Modules) or takes any ModuleCount distinct sets from the
// modular pool (modularSets) except its own sets, as the Rules Reference allows (C6.0), and its ExcludedModules (the
// Infinity Gauntlet needs exactly one villain from the start: not Tower Defense; FFG advises against it with Kang).
public sealed record SupportedIdentity(string Identity, List<string> Decks);
// ModulesByRule: the ModuleCount choices are too many to list (The Hood: 7 of the pool, millions); Setups lists the
// default choice only, and Offers checks any other by rule (C11.3).
// Rules can be staged before a scenario is offered. ModuleCount in the
// existing setup model includes the first player's share.
public sealed record ModuleChoiceRule(string Scenario, int ModuleChoiceCount, int ModuleChoiceCountPerPlayer, List<string> ModuleChoicePool)
{
    public int Required(int players) => ModuleChoiceCount + players * ModuleChoiceCountPerPlayer;
    public SupportedScenario Apply(SupportedScenario scenario)
    {
        if (ModuleChoiceCount < 0 || ModuleChoiceCountPerPlayer is < 0 or > 1 ||
            ModuleChoicePool.Distinct().Count() != ModuleChoicePool.Count || Required(4) > ModuleChoicePool.Count)
            throw new InvalidDataException("Invalid module choice rule for " + Scenario);
        return scenario with { ModuleCount = Required(1), ExtraModulePerSeat = ModuleChoiceCountPerPlayer == 1, AllowedModules = ModuleChoicePool };
    }
}

public sealed record SupportedScenario(string Scenario, List<string> Difficulties, List<List<string>>? Modules = null, int? ModuleCount = null, List<string>? ExcludedModules = null,
    bool ModulesByRule = false, List<string>? AllowedModules = null, bool ExtraModulePerSeat = false, int? MaxModuleCount = null);
// An alternative encounter set used instead of another in any scenario requiring that one (The Hood insert: Standard II
// for Standard, Expert II for Expert). CardQuantities per difficulty override its card counts (Formidable Foe: the
// Standard side in standard mode, the Expert side in expert). A choice checked by rule, not listed in Setups.
public sealed record AlternativeSet(string Set, string Replaces, Dictionary<string, Dictionary<string, int>>? CardQuantities = null);
// A campaign chapter's setup (roadmap G2; The Rise of Red Skull rulebook, Campaign Instructions):
// - AddedCards: cards the campaign added to the player's deck (they do not count toward its size);
// - EncounterCards: cards shuffled into the encounter deck (Experimental attachments recorded in the log);
// - MainSchemeThreat: threat placed on the main scheme (delay counters recorded, Red Skull);
// - HitPoints: expert campaign, the identity's remaining hit points (null: full);
// - DealEncounter: expert campaign, deal the player an encounter card (engaged with an enemy in Zola).
// - RemovedCards: cards of the chosen deck the campaign removed (allies left beneath Hydra Prison).
// - RemovedCopies: one copy each of the chosen deck removed from the game (cards left in The Collection, The Galaxy's Most
//   Wanted scenario #3).
// - Steps: the campaign's own setup steps, run by its CampaignGame script (side schemes revealed, cards dealt, and steps
//   after the mulligans that ask the players something).
public sealed record CampaignSetup(string CampaignId, int Chapter, Dictionary<string, int>? AddedCards = null,
    List<string>? EncounterCards = null, int MainSchemeThreat = 0, int? HitPoints = null, bool DealEncounter = false, List<string>? RemovedCards = null,
    List<string>? RemovedCopies = null, List<string>? Steps = null);
// A player deck resolved from an import (C4), stored in the checkpoint so a save never
// depends on the local deck store or the network. Cards exclude the identity.
public sealed record PlayerDeckList(string Name, string Aspect, Dictionary<string, int> Cards, string Source = "");
// What a game is built from. Stored in every checkpoint. Deck names a catalog deck, or the
// local deck reference of DeckList when the deck was imported.
// Campaign: a campaign chapter's changes to this game's setup (roadmap G2), from the run's campaign log.
// Seats: the other players of a local multiplayer game (M1), each with an identity and deck; the setup's own identity and
// deck are the first player's.
// FirstPlayer: the player index (0 is this setup's own seat) the players chose as first player (RR Appendix II, step 3),
// or RandomFirstPlayer.
public sealed partial record GameSetup(string Identity, string Deck, string Scenario, string Difficulty, List<string> Modules, PlayerDeckList? DeckList = null, CampaignSetup? Campaign = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] List<SeatSetup>? Seats = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] int FirstPlayer = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] List<string>? AlternativeSets = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? TutorialId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? MainSchemeStage1 = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? MainSchemeStage2 = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] List<BotSeatSetup>? Bots = null)
{
    // AlternativeSets: the alternative encounter sets used instead of the difficulty's own (Standard II), in catalog order.
    public const int RandomFirstPlayer = -1;
    // The setup as one seat would build its own player deck, obligation and nemesis set.
    public GameSetup ForSeat(SeatSetup seat) => this with { Identity = seat.Identity, Deck = seat.Deck, DeckList = seat.DeckList, Campaign = seat.Campaign, Seats = null, Bots = null };
    public int PlayerCount => 1 + (Seats?.Count ?? 0);
    public bool HasBots => Bots is { Count: > 0 };
    // seatIndex is 0-based (matching GameState.CurrentPlayer); BotSeatSetup.Seat is 1-based (2..4).
    public bool IsBotSeat(int seatIndex) => Bots is { Count: > 0 } && Bots.Any(b => b.Seat == seatIndex + 1);
    public string BotFocusFor(int seatIndex) => Bots?.FirstOrDefault(b => b.Seat == seatIndex + 1)?.Focus ?? "Balanced";
}
// A computer-controlled seat (B1.5): 1-based seat number (2..4) and starting focus ("Balanced", "Threat", "Villain", "Minions", "Protect").
public sealed record BotSeatSetup(int Seat, string Focus = "Balanced");
// Another player's identity and deck (a precon deck, or an imported deck list).
// Campaign: this seat's campaign chapter setup (M1.6: its added and removed cards, hit points, a dealt encounter card).
public sealed record SeatSetup(string Identity, string Deck, PlayerDeckList? DeckList = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CampaignSetup? Campaign = null);

public sealed class Catalog
{
    // An encounter set's support (Ship Command's Milano) comes with its set; it begins the game in play (Setup).
    // A linked attachment on the reverse of an environment enters play only by flipping.
    private readonly HashSet<string> environmentBacks = [];
    private bool EncounterFront(CardDefinition card) => EncounterTypes.Contains(card.Type) && !environmentBacks.Contains(card.Id);
    private static readonly HashSet<string> EncounterTypes = ["attachment", "minion", "treachery", "side_scheme", "environment", "obligation", "support"];
    private static readonly JsonSerializerOptions ContentJson = new() { PropertyNameCaseInsensitive = true };

    // Every card in the loaded packs; only Supported ones may appear in a game.
    public Dictionary<string, CardDefinition> Definitions { get; } = [];
    public IReadOnlyList<AspectEncounter> AspectEncounters { get; }
    public IReadOnlySet<string> Supported { get; }
    // Every offered setup, in the order of nested loops over identities, decks, scenarios, difficulties and module choices.
    // Computed from its index, not held (SetupList): about 3 million records took the host past 900 MB (C14.0). Scanning it
    // builds each setup; lookups by identity and scenario use FirstSetup and the lists below instead.
    public IReadOnlyList<GameSetup> Setups { get; }
    // The supported identities with their decks, and the supported scenarios, in content order.
    public IReadOnlyList<SupportedIdentity> SupportedIdentityList { get; }
    public IReadOnlyList<SupportedScenario> SupportedScenarioList { get; }
    // The modular sets a scenario may choose from (content/supported.json modularSets) and each
    // supported scenario's module combinations, its default first.
    public Dictionary<string, ModuleChoiceRule> ModuleChoiceRules { get; }
    public Dictionary<string, string> OptionalEncounters { get; }
    public HashSet<string> PrintedCosts { get; } = [];
    public IReadOnlyList<string> ModularSets { get; }
    public IReadOnlyDictionary<string, IReadOnlyList<List<string>>> ScenarioModules { get; }
    public IReadOnlyDictionary<string, SupportedScenario> SupportedScenarios { get; }
    public IReadOnlyList<AlternativeSet> AlternativeSets { get; } = [];
    public Dictionary<string, PackDefinition> Packs { get; }
    // MarvelCDB module set code → the module id the frozen client uses (e.g. the_doomsday_chair → doomsday-chair).
    public Dictionary<string, string> ClientModuleIds { get; }
    // A module the frozen client's picker labels differently from the card data (enchantress → "Enchantress (modular)",
    // beside the Enchantress villain).
    public Dictionary<string, string> ClientModuleNames { get; } = [];
    // Encounter and card set names from the card data (set code → name, e.g. masters_of_evil → Masters of Evil).
    public Dictionary<string, string> SetNames { get; } = [];
    public Dictionary<string, IdentityDefinition> Identities { get; }
    public Dictionary<string, ScenarioDefinition> Scenarios { get; }
    public Dictionary<string, DeckDefinition> Decks { get; }
    // Recipes of the default setup, kept for tests and the comparison runner.
    public Dictionary<string, int> PlayerDeck { get; }
    public Dictionary<string, int> EncounterDeck { get; }
    public Dictionary<string, int> Nemesis { get; }
    public string Fingerprint { get; }
    private readonly Dictionary<string, List<string>> supportedIdentities;

    public Catalog(string root)
    {
        List<SupportedIdentity> supportedIdentitiesList;List<SupportedScenario> supportedScenarios;
        var supported = File.ReadAllBytes(Path.Combine(root, "content/supported.json"));
        using (var doc = JsonDocument.Parse(supported))
        {
            if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 2) throw new InvalidDataException("Unsupported content schema: supported");
            AspectEncounters = doc.RootElement.TryGetProperty("aspectEncounters", out var rules) ? rules.Deserialize<List<AspectEncounter>>(ContentJson)! : [];
            Packs = doc.RootElement.GetProperty("packs").Deserialize<List<PackDefinition>>(ContentJson)!.ToDictionary(p => p.Code);
            var identities = doc.RootElement.GetProperty("identities").Deserialize<List<SupportedIdentity>>(ContentJson)!;
            supportedIdentitiesList = identities;
            supportedScenarios = doc.RootElement.GetProperty("scenarios").Deserialize<List<SupportedScenario>>(ContentJson)!;
            OptionalEncounters = doc.RootElement.GetProperty("optionalEncounters").Deserialize<Dictionary<string,string>>(ContentJson)!;
            ModularSets = doc.RootElement.TryGetProperty("modularSets", out var pool) ? pool.Deserialize<List<string>>(ContentJson)! : [];
            ClientModuleIds = doc.RootElement.GetProperty("clientModuleIds").Deserialize<Dictionary<string, string>>(ContentJson)!;
            if (doc.RootElement.TryGetProperty("clientModuleNames", out var labels)) ClientModuleNames = labels.Deserialize<Dictionary<string, string>>(ContentJson)!;
            if (doc.RootElement.TryGetProperty("alternativeSets", out var alternatives)) AlternativeSets = alternatives.Deserialize<List<AlternativeSet>>(ContentJson)!;
        }
        var paths = new[] { "content/identities.json", "content/scenarios.json", "content/decks.json" }
            .Concat(Packs.Keys.Order(StringComparer.Ordinal).Select(p => $"content/cards/{p}.json"));
        var bytes = paths.Select(p => File.ReadAllBytes(Path.Combine(root, p))).Prepend(supported).ToArray();
        var correctionBytes = File.ReadAllBytes(Path.Combine(root, "content/card-corrections.json"));
        var corrections = LoadCorrections(correctionBytes);
        Fingerprint = Convert.ToHexStringLower(SHA256.HashData(bytes.Append(correctionBytes).SelectMany(b => b).ToArray()));
        foreach (var data in bytes.Skip(4))
        {
            using var cards = JsonDocument.Parse(data);
            foreach (var row in cards.RootElement.EnumerateArray())
            {
                var c = corrections.Remove(Text(row, "code"), out var fields) ? Corrected(row, fields) : row;
                var id = Text(c, "code");
                if (Text(c,"type_code") == "environment" && Text(c,"linked_to_code") is {Length: > 0} back)
                    environmentBacks.Add(back);
                if (Text(c, "card_set_code") is { Length: > 0 } setCode) SetNames.TryAdd(setCode, Text(c, "card_set_name"));
                var resources = new[] { "energy", "mental", "physical", "wild" }
                    .Where(r => Number(c, "resource_" + r) > 0)
                    .Select(r => new Resource(char.ToUpperInvariant(r[0]) + r[1..], Number(c, "resource_" + r))).ToArray();
                if (c.TryGetProperty("cost", out var cost) && cost.ValueKind == JsonValueKind.Number) PrintedCosts.Add(id);
                Definitions[id] = new(id, Text(c, "name"), Text(c, "type_code"), Text(c, "faction_code"), Number(c, "cost"),
                    c.TryGetProperty("is_unique", out var unique) && unique.ValueKind == JsonValueKind.True,
                    Number(c, "health"), Number(c, "attack"), Number(c, "thwart"), Number(c, "defense"), Number(c, "recover"), Number(c, "hand_size"),
                    Text(c, "text"), System.Text.RegularExpressions.Regex.Split(Text(c, "traits").TrimEnd('.'), @"\.\s+").Where(t => t.Length > 0).ToArray(), resources, Number(c, "attack_cost"), Number(c, "thwart_cost"), Number(c, "scheme"), Number(c,"boost"), c.TryGetProperty("boost_star",out var star)&&star.ValueKind==JsonValueKind.True, Number(c,"base_threat"), Number(c,"scheme_hazard"), Number(c,"scheme_acceleration"), Number(c,"scheme_crisis"),
                    c.TryGetProperty("health_per_hero", out var perHero) && perHero.ValueKind == JsonValueKind.True, Number(c,"threat"), Number(c,"escalation_threat"), KeywordParser.Parse(Text(c, "text")),
                    Text(c, "set_code"), Math.Max(1, Number(c, "quantity")), Text(c, "stage"), Text(c, "pack_code"), Text(c, "subname"),
                    c.TryGetProperty("deck_limit", out var limit) && limit.ValueKind == JsonValueKind.Number ? limit.GetInt32() : 3, Text(c, "octgn_id"),
                    c.TryGetProperty("permanent", out var permanent) && permanent.ValueKind == JsonValueKind.True, Number(c, "scheme_amplify"),
                    Flag(c, "base_threat_fixed"), Flag(c, "escalation_threat_fixed"), Flag(c, "cost_per_hero"));
            }
        }
        environmentBacks.RemoveWhere(code=>Definitions.GetValueOrDefault(code)?.Type != "attachment");
        if (corrections.Count > 0) throw new InvalidDataException("Card correction for a card outside the loaded packs: " + string.Join(", ", corrections.Keys));
        Identities = Load<IdentityDefinition>(bytes[1], "identities").ToDictionary(x => x.Id);
        Scenarios = Load<ScenarioDefinition>(bytes[2], "scenarios").ToDictionary(x => x.Id);
        foreach (var sc in Scenarios.Values.Where(x => x.MainSchemeStage1Options != null || x.MainSchemeStage2Options != null))
        {
            bool Valid(Dictionary<string,string>? options, int index) =>
                options != null && options.ContainsValue(sc.MainSchemeStages[index]) &&
                options.All(pair => Definitions.TryGetValue(pair.Value, out var face) &&
                    face.Type == "main_scheme" && face.Stage == $"{index + 1}B" && string.Equals(face.Name, pair.Key, StringComparison.OrdinalIgnoreCase));
            if (sc.MainSchemeStages.Count != 2 || sc.ShuffledMainSchemes ||
                !Valid(sc.MainSchemeStage1Options, 0) || !Valid(sc.MainSchemeStage2Options, 1))
                throw new InvalidDataException("Invalid main scheme options for " + sc.Id);
        }
        Decks = Load<DeckDefinition>(bytes[3], "decks").ToDictionary(x => x.Id);
        ModuleChoiceRules = Load<ModuleChoiceRule>(bytes[2], "moduleChoiceRules").ToDictionary(r=>r.Scenario);
        supportedScenarios = supportedScenarios.Select(sc=>ModuleChoiceRules.TryGetValue(sc.Scenario,out var rule) ? rule.Apply(sc) : sc).ToList();
        SupportedScenarios = supportedScenarios.ToDictionary(sc => sc.Scenario);
        ScenarioModules = supportedScenarios.ToDictionary(sc => sc.Scenario, ModuleChoices);
        supportedIdentities = supportedIdentitiesList.ToDictionary(i => i.Identity, i => i.Decks);
        SupportedIdentityList = supportedIdentitiesList; SupportedScenarioList = supportedScenarios;
        Setups = new SetupList(supportedIdentitiesList, supportedScenarios, ScenarioModules);
        foreach (var code in Identities.Values.SelectMany(i => i.AllFaces.Append(i.Obligation))
            .Concat(Scenarios.Values.SelectMany(x => x.VillainList.SelectMany(v => v.Stages.Values.SelectMany(stages => stages)).Concat(x.MainSchemeStages).Concat(x.SetAside ?? [])))
            .Concat(Decks.Values.SelectMany(d => d.Cards.Keys)))
            if (!Definitions.ContainsKey(code)) throw new InvalidDataException("Content definition references a card outside the loaded packs: " + code);

        // Supported cards: everything any supported setup can put into a game, plus every player
        // card of a loaded pack, because deck import (C4) can reach cards no offered deck uses.
        var set = new HashSet<string>(StringComparer.Ordinal);
        // A deck contributes the same cards to every scenario. Prefer one that includes
        // obligations and nemeses, so one recipe per deck covers its whole contribution.
        IEnumerable<GameSetup> CoverageRecipes()
        {
            var playable = supportedScenarios.Where(sc => sc.Difficulties.Count > 0 && ScenarioModules[sc.Scenario].Count > 0).ToList();
            var first = playable.OrderByDescending(sc => Scenarios[sc.Scenario].PlayerEncounterCards).First();
            foreach (var identity in supportedIdentitiesList)
                foreach (var deck in identity.Decks)
                    yield return new(identity.Identity, deck, first.Scenario, first.Difficulties[0], ScenarioModules[first.Scenario][0]);

            // Recipes adds modules by set union. For coverage only, combine their IDs once
            // per scenario, preserving quantity overrides and the normal alternative sets.
            var starter = supportedIdentitiesList.First(i => i.Decks.Count > 0);
            foreach (var sc in playable)
            {
                var choices = ScenarioModules[sc.Scenario];
                var combined = choices.SelectMany(m => m).Distinct().ToList();
                foreach (var difficulty in sc.Difficulties)
                    foreach (var alternative in AlternativeChoices(sc.Scenario, difficulty))
                        yield return new(starter.Identity, starter.Decks[0], sc.Scenario, difficulty,
                            alternative.Count == 0 ? combined : choices[0], AlternativeSets: alternative.Count == 0 ? null : alternative);
            }
        }
        foreach (var setup in CoverageRecipes())
        {
            var (player, encounter, nemesis) = Recipes(setup);
            var identity = Identities[setup.Identity]; var scenario = Scenarios[setup.Scenario];
            set.UnionWith(InvocationCards(identity));
            set.UnionWith(WeatherCards(identity));
            set.UnionWith(SetAsideSetCards(identity));
            if (scenario.ModulesSetAside) set.UnionWith(ModulePool(SupportedScenarios[setup.Scenario]).SelectMany(EncounterSetCards).Select(x => x.Code));
            set.UnionWith(player.Keys.Concat(encounter.Keys).Concat(nemesis.Keys).Concat(identity.AllFaces).Concat(scenario.VillainList.SelectMany(v => v.Stages[setup.Difficulty])));
            foreach (var stage in scenario.AllMainSchemes)
            {
                set.Add(stage);
                // The A sides of selectable schemes are rules references. Their previews use the chosen B faces.
                if (scenario.MainSchemeStage1Options is null && stage.EndsWith('b') && Definitions.ContainsKey(stage[..^1] + "a"))
                    set.Add(stage[..^1] + "a");
            }
        }
        var heroSets = supportedIdentitiesList.Where(i => i.Decks.Count > 0 && supportedScenarios.Any(sc => ScenarioModules[sc.Scenario].Count > 0))
            .Select(i => Definitions[Identities[i.Identity].HeroFace].SetCode).ToHashSet();
        // A hero set's cards belong to that hero whatever their aspect (Spider-Woman's Venom Blast; DeckRules).
        var otherHeroSets = Definitions.Values.Where(d => d.Type == "hero" && !heroSets.Contains(d.SetCode)).Select(d => d.SetCode).ToHashSet();
        // Basic cards in leader sets are earned only in competitive mode.
        var leaderSets = Definitions.Values.Where(d => d.Type == "leader").Select(d => d.SetCode).ToHashSet();
        set.UnionWith(Definitions.Values.Where(d => !leaderSets.Contains(d.SetCode) && d.Type is not ("hero" or "alter_ego") && Packs.GetValueOrDefault(d.PackCode)?.PlayerCards != false
            && !otherHeroSets.Contains(d.SetCode) && (d.Aspect == "basic" || DeckRules.Aspects.Contains(d.Aspect) || d.Aspect == "hero" && heroSets.Contains(d.SetCode))).Select(d => d.Id));
        // Campaign mode (G2): the campaign-only cards of a pack with a campaign (Hydra Campaign, Expert Campaign sets).
        var campaigns = CampaignPlay.Load(root);
        var campaignPacks = campaigns.Select(c => c.Pack).ToHashSet();
        set.UnionWith(Definitions.Values.Where(d => d.Aspect == "campaign" && campaignPacks.Contains(d.PackCode)).Select(d => d.Id));
        set.UnionWith(campaigns.SelectMany(c => c.EncounterSets ?? []).SelectMany(EncounterSetCards).Select(x => x.Code));
        set.UnionWith(Scenarios.Values.SelectMany(sc => sc.SetAside ?? []));
        // Recipes includes the optional entry and its whole encounter set.
        // Include both before discovering reverse faces.
        set.UnionWith(OptionalEncounters.Values);
        set.UnionWith(OptionalEncounters.Keys.SelectMany(EncounterSetCards).Select(x => x.Code));
        foreach(var code in set.ToArray())
            if(Definitions[code].Type is "villain" or "environment" or "attachment" && code.EndsWith('a'))
                foreach(var suffix in new[]{"b","c"}) if(Definitions.ContainsKey(code[..^1]+suffix))set.Add(code[..^1]+suffix);
        foreach (var rule in AspectEncounters)
        {
            if (ModularSets.Contains(rule.Set) || !EncounterSetCards(rule.Set).Any(c => c.Code == rule.Entry && c.Quantity == 1))
                throw new InvalidDataException("Invalid aspect encounter set " + rule.Set);
            set.UnionWith(EncounterSetCards(rule.Set).Select(c => c.Code));
        }
        set.UnionWith(Definitions.Values.Where(d => ModularSets.Contains(d.SetCode) && d.Rules.Has(Keyword.Linked)).Select(d => d.Id));
        Supported = set;
        foreach (var d in Supported.Select(id => Definitions[id]))
            foreach (var k in d.Rules.Keywords.Where(k => !KeywordParser.Implemented.Contains(k.Kind)))
                throw new InvalidDataException($"{d.Id} {d.Name}: keyword {k.Kind} is not implemented");
        (PlayerDeck, EncounterDeck, Nemesis) = Recipes(GameSetup.Default);
    }

    // The first setup in Setups order whose deck (identity, deck) passes, on the scenario and difficulty if given; null if none.
    public GameSetup? FirstSetup(Func<string, string, bool> deck, string? scenario = null, Func<string, bool>? difficulty = null)
    {
        foreach (var i in SupportedIdentityList)
            foreach (var d in i.Decks.Where(d => deck(i.Identity, d)))
                foreach (var sc in SupportedScenarioList.Where(sc => (scenario is null || sc.Scenario == scenario) && ScenarioModules[sc.Scenario].Count > 0))
                    if (sc.Difficulties.FirstOrDefault(x => difficulty is null || difficulty(x)) is { } chosen)
                        return new GameSetup(i.Identity, d, sc.Scenario, chosen, ScenarioModules[sc.Scenario][0]);
        return null;
    }

    public IEnumerable<string> WeatherCards(IdentityDefinition identity) =>
        identity.WeatherSet is { } set ? Definitions.Values.Where(d=>d.SetCode==set).Select(d=>d.Id).Order(StringComparer.Ordinal) : [];
    public IEnumerable<string> InvocationCards(IdentityDefinition identity) =>
        identity.InvocationSet is { } set ? Definitions.Values.Where(d => d.SetCode == set).OrderBy(d => d.Id, StringComparer.Ordinal).Select(d => d.Id) : [];
    // The identity's separately filed set-aside kit (Iceman's Frostbite): six copies begin the game set aside.
    public IEnumerable<string> SetAsideSetCards(IdentityDefinition identity) =>
        identity.SetAsideSet is { } set ? Definitions.Values.Where(d => d.SetCode == set).OrderBy(d => d.Id, StringComparer.Ordinal).Select(d => d.Id) : [];
    // A scenario's module choices: its listed combinations, or every ModuleCount-set combination of
    // the pool without its own sets; the scenario's default combination first, then pool order.
    private IReadOnlyList<List<string>> ModuleChoices(SupportedScenario sc)
    {
        if (sc.MaxModuleCount is {} max && (!sc.ModulesByRule || sc.ExtraModulePerSeat ||
            sc.ModuleCount is not {} min || max < min || max > ModulePool(sc).Count))
            throw new InvalidDataException("Invalid range of module choices for " + sc.Scenario);
        if (sc.ModuleCount is not { } count) return sc.Modules ?? throw new InvalidDataException("Scenario without module choices: " + sc.Scenario);
        var scenario = Scenarios[sc.Scenario];
        var pool = ModulePool(sc);
        if (count < 0 || count > pool.Count) throw new InvalidDataException($"{sc.Scenario}: {count} modular sets from a pool of {pool.Count}");
        if (sc.ModulesByRule)
            return ModulesFit(sc, scenario.DefaultModules) ? [scenario.DefaultModules.ToList()] : throw new InvalidDataException(sc.Scenario + ": its default modular sets do not fit its rule");
        var all = Combinations(pool, count).ToList();
        var preferred = all.FirstOrDefault(c => c.Order(StringComparer.Ordinal).SequenceEqual(scenario.DefaultModules.Order(StringComparer.Ordinal)));
        // The default keeps its written order (the rulebook's, as the client preselects it).
        return preferred is null ? all : all.Where(c => c != preferred).Prepend(scenario.DefaultModules.ToList()).ToList();
        static IEnumerable<List<string>> Combinations(List<string> items, int n, int start = 0)
        {
            if (n == 0) { yield return []; yield break; }
            for (var i = start; i <= items.Count - n; i++)
                foreach (var rest in Combinations(items, n - 1, i + 1)) yield return [items[i], .. rest];
        }
    }
    // The modular sets a ModuleCount scenario chooses from: the pool without its own sets and its ExcludedModules.
    public List<string> ModulePool(SupportedScenario sc)
    {
        var scenario = Scenarios[sc.Scenario];
        var own = scenario.EncounterSets.Concat(scenario.DifficultySets.Values.SelectMany(x => x)).Concat(scenario.VillainList.SelectMany(v => v.EncounterSets ?? [])).Concat(scenario.SetAsideSets ?? []).ToHashSet();
        return ModularSets.Where(m => !own.Contains(m) && scenario.ExcludedModules?.Contains(m) != true && (sc.AllowedModules?.Contains(m) ?? true) && !(sc.ExcludedModules?.Contains(m) ?? false)).ToList();
    }
    private bool ModulesFit(SupportedScenario sc, IReadOnlyCollection<string> modules) =>
        sc.ModuleCount is { } count && modules.Count >= count && modules.Count <= (sc.MaxModuleCount ?? count) && modules.Distinct().Count() == modules.Count && modules.All(ModulePool(sc).Contains);
    // The alternative sets a scenario's difficulty may use (each set it requires that one replaces), every combination
    // with none first: standard mode [], [Standard II]; expert mode adds [Expert II] and both.
    public IReadOnlyList<List<string>> AlternativeChoices(string scenario, string difficulty)
    {
        var choices = new List<List<string>> { new() };
        foreach (var alternative in AlternativeSets.Where(a => Scenarios[scenario].DifficultySets[difficulty].Contains(a.Replaces)))
        {
            var conflicts = AlternativeSets.Where(a => a.Replaces == alternative.Replaces).Select(a => a.Set);
            choices.AddRange(choices.Where(choice => !choice.Intersect(conflicts).Any())
                .Select(choice => new List<string>(choice) { alternative.Set }).ToArray());
        }
        return choices;
    }
    // Why the catalog does not offer a setup, or null when it does: a supported identity's deck (or an imported deck list),
    // a supported scenario and difficulty, a module choice that is listed or fits the scenario's rule, alternative sets
    // the difficulty may use; each seat the same.
    public string? Refuses(GameSetup setup) => Refuses(setup, setup.Seats?.Count ?? 0);
    private string? Refuses(GameSetup setup, int extraSeats)
    {
        if (!SupportedScenarios.TryGetValue(setup.Scenario, out var sc) || !sc.Difficulties.Contains(setup.Difficulty)) return "That scenario and difficulty are not supported.";
        if (!Scenarios[setup.Scenario].AcceptsStages(setup.MainSchemeStage1, setup.MainSchemeStage2))
            return "Choose one offered main scheme for each stage.";
        string? Seat(string identity, string deck, PlayerDeckList? list) =>
            !supportedIdentities.TryGetValue(identity, out var decks) ? "That identity is not supported."
            : list is null && !decks.Contains(deck) ? "That deck is not supported." : null;
        if (Seat(setup.Identity, setup.Deck, setup.DeckList) is { } problem) return problem;
        foreach (var seat in setup.Seats ?? []) if (Seat(seat.Identity, seat.Deck, seat.DeckList) is { } seatProblem) return seatProblem;
        if (setup.Modules.Count != setup.Modules.Distinct().Count()) return "Duplicate modular set.";
        var required = setup.Modules.Where(m => !OptionalEncounters.ContainsKey(m)).ToList();
        if (sc.ExtraModulePerSeat)
            sc = sc with { ModuleCount = sc.ModuleCount + extraSeats, ModulesByRule = true };
        var listed = !sc.ExtraModulePerSeat && ScenarioModules[setup.Scenario].Any(m => m.Order(StringComparer.Ordinal).SequenceEqual(required.Order(StringComparer.Ordinal)));
        if (!listed && !(sc.ModulesByRule && ModulesFit(sc, required))) return "That choice of modular sets is not offered.";
        if (setup.AlternativeSets is { } alternatives && !AlternativeChoices(setup.Scenario, setup.Difficulty).Any(a => a.Count > 0 && a.SequenceEqual(alternatives))) return "Those alternative encounter sets are not offered.";
        return null;
    }
    public bool Offers(GameSetup setup) => Refuses(setup) is null;
    // A setup with these module and alternative-set choices when offered, else null. A listed module choice keeps its
    // listed form (the scenario's default its written order); one checked by rule takes pool order.
    public GameSetup? WithChoices(GameSetup setup, IReadOnlyCollection<string> modules, IReadOnlyCollection<string> alternatives, int? extraSeats = null)
    {
        if (!SupportedScenarios.TryGetValue(setup.Scenario, out var sc)) return null;
        if (modules.Count != modules.Distinct().Count()) return null;
        var key = modules.Where(m => !OptionalEncounters.ContainsKey(m)).Order(StringComparer.Ordinal).ToList();
        var chosen = ScenarioModules[sc.Scenario].FirstOrDefault(m => m.Order(StringComparer.Ordinal).SequenceEqual(key))
            ?? (sc.ModulesByRule || sc.ExtraModulePerSeat ? ModulePool(sc).Where(modules.Contains).ToList() : null);
        if (chosen is null || chosen.Count != key.Count) return null;
        chosen = chosen.Concat(modules.Where(OptionalEncounters.ContainsKey)).ToList();
        var alternative = AlternativeSets.Select(a => a.Set).Where(alternatives.Contains).ToList();
        var result = setup with { Modules = chosen, AlternativeSets = alternative.Count == 0 ? null : alternative };
        return alternative.Count != alternatives.Distinct().Count() || Refuses(result, extraSeats ?? result.Seats?.Count ?? 0) != null ? null : result;
    }
    public (Dictionary<string, int> Player, Dictionary<string, int> Encounter, Dictionary<string, int> Nemesis) Recipes(GameSetup setup)
    {
        var identity = Identities[setup.Identity]; var scenario = Scenarios[setup.Scenario];
        Dictionary<string, int> cards;
        if (setup.DeckList is { } list)
        {
            var problems = DeckRules.Validate(this, setup.Identity, list.Aspect, list.Cards).Errors;
            if (problems.Count > 0) throw new InvalidDataException("Invalid imported deck: " + string.Join("; ", problems));
            cards = list.Cards;
        }
        else
        {
            var deck = Decks[setup.Deck];
            if (deck.Identity != identity.Id) throw new InvalidDataException("Deck belongs to another identity");
            cards = deck.Cards;
        }
        var alternatives = AlternativeSets.Where(a => setup.AlternativeSets?.Contains(a.Set) == true).ToList();
        var difficultySets = scenario.DifficultySets[setup.Difficulty].Select(set => alternatives.FirstOrDefault(a => a.Replaces == set)?.Set ?? set);
        var sets = scenario.EncounterSets.Concat(difficultySets).Concat(scenario.ModulesSetAside ? [] : setup.Modules)
            .Concat(scenario.VillainList.SelectMany(v => v.EncounterSets ?? [])).ToHashSet();
        var encounter = Definitions.Values.Where(d => sets.Contains(d.SetCode) && EncounterFront(d)).ToDictionary(d => d.Id, d => d.Quantity);
        foreach (var (code, quantity) in alternatives.SelectMany(a => a.CardQuantities?.GetValueOrDefault(setup.Difficulty) ?? []))
            if (quantity == 0) encounter.Remove(code); else encounter[code] = quantity;
        foreach (var (code,quantity) in scenario.EncounterCardQuantities ?? [])
        {
            if (!encounter.ContainsKey(code) || quantity < 0) throw new InvalidDataException("Invalid scenario encounter quantity override: " + code);
            if (quantity == 0) encounter.Remove(code); else encounter[code] = quantity;
        }
        foreach (var m in setup.Modules.Concat(scenario.EncounterSets).Distinct())
            if (OptionalEncounters.TryGetValue(m, out var extra)) {
                encounter[extra] = 1;
                foreach (var (card, count) in EncounterSetCards(m)) encounter[card] = count;
            }
        // The Wrecking Crew insert: "Nemesis cards and obligations are not used when playing this scenario."
        if (scenario.PlayerEncounterCards) encounter[identity.Obligation] = 1;
        var nemesis = scenario.PlayerEncounterCards ? Definitions.Values.Where(d => d.SetCode == identity.NemesisSet).ToDictionary(d => d.Id, d => d.Quantity) : [];
        var player = new Dictionary<string, int>(cards);
        foreach (var code in setup.Campaign?.RemovedCards ?? []) player.Remove(code);
        foreach (var code in setup.Campaign?.RemovedCopies ?? []) if (player.GetValueOrDefault(code) is > 0 and var n) { if (n == 1) player.Remove(code); else player[code] = n - 1; }
        foreach (var (code, quantity) in setup.Campaign?.AddedCards ?? []) player[code] = player.GetValueOrDefault(code) + quantity;
        return (player, encounter, nemesis);
    }

    // The encounter cards of a set, with their quantities (a scenario's set-aside sets).
    public IEnumerable<(string Code, int Quantity)> EncounterSetCards(string set) =>
        Definitions.Values.Where(d => d.SetCode == set && EncounterFront(d)).OrderBy(d => d.Id, StringComparer.Ordinal).Select(d => (d.Id, d.Quantity));
    private static List<T> Load<T>(byte[] data, string property)
    {
        using var doc = JsonDocument.Parse(data);
        if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 1) throw new InvalidDataException("Unsupported content schema: " + property);
        return doc.RootElement.GetProperty(property).Deserialize<List<T>>(ContentJson) ?? throw new InvalidDataException("Missing " + property);
    }
    // content/card-corrections.json: MarvelCDB fields of a card replaced before the card is read, each
    // checked against the printed card (scripts/verify-project.py fails on an entry that changes nothing).
    private static Dictionary<string, JsonObject> LoadCorrections(byte[] data)
    {
        var root = JsonNode.Parse(data)!.AsObject();
        if (root["schemaVersion"]?.GetValue<int>() != 1) throw new InvalidDataException("Unsupported content schema: card-corrections");
        return root["cards"]!.AsObject().ToDictionary(e => e.Key, e => e.Value!["fields"]!.AsObject());
    }
    private static JsonElement Corrected(JsonElement card, JsonObject fields)
    {
        var node = JsonNode.Parse(card.GetRawText())!.AsObject();
        foreach (var (key, value) in fields) node[key] = value?.DeepClone();
        return JsonSerializer.SerializeToElement(node);
    }
    private static string Text(JsonElement c, string key) => c.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
    private static bool Flag(JsonElement c, string key) => c.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;
    private static int Number(JsonElement c, string key) => c.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
}

// Catalog.Setups: setup n is computed from n. Each (identity, deck) has the same block of (scenario, difficulty, module
// choice) segments, and a setup shares its module list with ScenarioModules (as the listed records did).
internal sealed class SetupList : IReadOnlyList<GameSetup>
{
    private readonly (string Identity, string Deck)[] decks;
    private readonly (string Scenario, string Difficulty, IReadOnlyList<List<string>> Modules, int Start)[] segments;
    private readonly int block;

    public SetupList(IEnumerable<SupportedIdentity> identities, IEnumerable<SupportedScenario> scenarios, IReadOnlyDictionary<string, IReadOnlyList<List<string>>> modules)
    {
        decks = identities.SelectMany(i => i.Decks.Select(d => (i.Identity, d))).ToArray();
        var list = new List<(string, string, IReadOnlyList<List<string>>, int)>();
        foreach (var sc in scenarios)
            foreach (var difficulty in sc.Difficulties)
                if (modules[sc.Scenario] is { Count: > 0 } choices) { list.Add((sc.Scenario, difficulty, choices, block)); block += choices.Count; }
        segments = list.ToArray();
        Count = checked(decks.Length * block);
    }

    public int Count { get; }

    public GameSetup this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            var (identity, deck) = decks[index / block];
            var offset = index % block;
            int low = 0, high = segments.Length - 1;
            while (low < high) { var mid = (low + high + 1) / 2; if (segments[mid].Start <= offset) low = mid; else high = mid - 1; }
            var s = segments[low];
            return new GameSetup(identity, deck, s.Scenario, s.Difficulty, s.Modules[offset - s.Start]);
        }
    }

    public IEnumerator<GameSetup> GetEnumerator()
    {
        foreach (var (identity, deck) in decks)
            foreach (var s in segments)
                foreach (var modules in s.Modules)
                    yield return new GameSetup(identity, deck, s.Scenario, s.Difficulty, modules);
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
