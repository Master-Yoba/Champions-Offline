using System.Text.Json;
using System.Text.Json.Serialization;
using static MarvelChampions.Local.Engine.Operations;

namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine(Catalog catalog, IRandomSource? random = null)
{
    private readonly IRandomSource random = random ?? new DeterministicRandom();
    internal IRandomSource Rng => random;
    public Catalog Catalog { get; } = WithDefinitions(catalog);
    // The card definitions TextBlanked reads (C7.3). Every engine loads the same pinned content.
    static IReadOnlyDictionary<string, CardDefinition> definitions = new Dictionary<string, CardDefinition>();
    static Catalog WithDefinitions(Catalog c) { definitions = c.Definitions; return c; }
    // A card's printed definition by code, for the static rules helpers (Operations.CanReady).
    internal static CardDefinition? Printed(string code) => definitions.GetValueOrDefault(code);
    // A side scheme or attachment in play blanks the card's printed text box (no abilities or keywords), as Tech Theft
    // does for Tech player cards and In a Bind for Gamora. They are asked through the registry, so their own text is never
    // blanked in the process.
    // A card's ability can also blank one card until the end of the round (Vivian: BlankedThisRound).
    public static bool TextBlanked(GameState s, string id) =>
        s.Mission is {} area && s.Cards[id].Zone==Zone.Mission && area.Allies(s).Contains(id) ||
        !CardRegistry.For(s.Cards[id].DefinitionId).CannotBeBlanked && HasBlankingEffect(s, id);
    private static bool HasBlankingEffect(GameState s, string id) =>
        s.Cards[id].Zone == Zone.Minions && AreaPlayers(s).Any(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades].Any(u =>
            s.Cards[u].AttachedTo == id && CardRegistry.For(s.Cards[u].DefinitionId).BlanksHost)) ||
        s.Cards[id].Counters.ContainsKey("blank-until-villain-phase") ||
        s.Activation is { Attack:true } attack && (attack.DefenderId ?? attack.TargetId) == id &&
        s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == attack.EnemyId && CardRegistry.For(s.Cards[a].DefinitionId).BlanksAttackTarget) || s.RoundUses.ContainsKey(BlankedThisRound + id) ||
        s.Cards[id].Zone == Zone.Supports && definitions.TryGetValue(s.Cards[id].DefinitionId, out var support) &&
        s.Zones[Zone.Supports].Contains(id) && s.Zones[Zone.Supports].Any(x => x != id && CardRegistry.For(s.Cards[x].DefinitionId).BlanksPrintedText(support)) ||
        (s.Zones[Zone.SideSchemes].Count > 0 || s.Zones[Zone.Attachments].Count > 0) && definitions.TryGetValue(s.Cards[id].DefinitionId, out var card) &&
        s.Zones[Zone.SideSchemes].Concat(s.Zones[Zone.Attachments]).Any(x => CardRegistry.For(s.Cards[x].DefinitionId).BlanksPrintedText(card) ||
            s.Cards[x].AttachedTo == id && CardRegistry.For(s.Cards[x].DefinitionId).BlanksAttachedIdentity);
    internal const string BlankedThisRound = "blanked:";
    // "You may look at the top card of the encounter deck at any time" this round (Sector Scan), for any player.
    internal const string PeekEncounterThisRound = "peek-encounter:";
    public static bool EncounterTopVisible(GameState s) =>
        s.Phase==Phase.Player && AreaPlayers(s).Any(p=>p.Form==Form.Hero && Script(s,p.IdentityId).RevealsEncounterTop) ||
        s.RoundUses.Keys.Any(k => k.StartsWith(PeekEncounterThisRound, StringComparison.Ordinal));
    // The card a player may look at then: the top of the active villain's encounter deck.
    public static string? VisibleEncounterTop(GameState s) => EncounterTopVisible(s) ? EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).FirstOrDefault() : null;
    public static readonly JsonSerializerOptions CheckpointJson = new() { Converters = { new JsonStringEnumConverter() } };
    // Checkpoint layout, and the version of the rules implementation that produced it.
    // Schema 6 saves also gain the empty environment zone; schema 6 and 7 saves gain player and
    // villain lists (R7). Older layouts are refused.
    // Schema 9: the Invocation deck and its discard pile (C5.7).
    public const int SchemaVersion = 9;
    public const int RulesVersion = 1;
    public GameState Create(string gameId, uint seed, int[]? outcomeTape = null, GameSetup? setup = null)
    {
        setup ??= GameSetup.Default;
        var identity = Catalog.Identities[setup.Identity]; var scenario = Catalog.Scenarios[setup.Scenario];
        var (playerDeck, encounterDeck, nemesis) = Catalog.Recipes(setup);
        var s = new GameState { GameId = gameId, Seed = seed, Setup = setup,
            Random = new() { State = seed, Tape = outcomeTape?.ToArray() }, StoredZones = Enum.GetValues<Zone>().Where(z=>z!=Zone.Mission).ToDictionary(z => z, _ => new List<string>()) };
        s.Player.Id = NextId(s);
        string Add(string definition, Zone zone)
        {
            var id = NextId(s); s.Cards[id] = new(id, definition, zone is Zone.EncounterDeck or Zone.SetAside or Zone.Villain or Zone.MainScheme or Zone.MainSchemeDeck ? "encounter" : s.Player.Id, zone);
            s.Zones[zone].Add(id); return id;
        }
        s.Player.IdentityId = Add(identity.AlterEgoFace, Zone.Identity);
        // Villains in activation order; the active villain counter starts on the first (RR FAQ:
        // the lowest activation order). Each villain's later stages wait set aside.
        s.Villains = [];
        foreach (var entry in scenario.VillainList.OrderBy(v => v.Order))
        {
            var stages = entry.Stages[setup.Difficulty];
            s.Villains.Add(new() { Key = entry.Key, Order = entry.Order, Pile = entry.EncounterSets is { Count: > 0 } ? entry.Key : null, CardId = Add(stages[0], Zone.Villain) });
            foreach (var stage in stages.Skip(1)) Add(stage, Zone.SetAside);
        }
        var stagesInPlay = scenario.SelectedStages(setup);
        s.MainScheme.CardId = Add(stagesInPlay[0], Zone.MainScheme);
        foreach (var stage in stagesInPlay.Skip(1)) Add(stage, Zone.MainSchemeDeck);
        s.Player.MaxHealth = s.Player.Health = HitPoints(s, Definition(s, s.Player.IdentityId));
        foreach (var enemy in s.Villains) enemy.MaxHealth = enemy.Health = HitPoints(s, Definition(s, enemy.CardId));
        var scheme = Definition(s, s.MainScheme.CardId);
        s.MainScheme.Limit = scheme.TargetThreat * PlayerCount(s); s.MainScheme.Threat = StartingThreat(s, scheme);
        var piles = scenario.VillainList.SelectMany(v => (v.EncounterSets ?? []).Select(set => (set, v.Key)))
            .Concat((scenario.SeparateDecks ?? []).SelectMany(d => d.Value.Select(set => (set, d.Key)))).ToDictionary(x => x.set, x => x.Key);
        foreach (var (recipe, zone) in new[] { (playerDeck, Zone.PlayerDeck), (encounterDeck, Zone.EncounterDeck), (nemesis, Zone.SetAside) })
            foreach (var pair in recipe.OrderBy(p => p.Key, StringComparer.Ordinal))
                for (var i = 0; i < pair.Value; i++)
                {
                    var id = Add(pair.Key, zone);
                    if (zone == Zone.EncounterDeck && piles.TryGetValue(Definition(s, id).SetCode, out var pile)) s.Cards[id].Pile = pile;
                }
        foreach (var card in scenario.SetAside ?? []) Add(card, Zone.SetAside);
        foreach (var set in scenario.SetAsideSets ?? []) foreach (var (code, quantity) in Catalog.EncounterSetCards(set)) for (var i = 0; i < quantity; i++) Add(code, Zone.SetAside);
        if (scenario.ModulesSetAside) foreach (var set in setup.Modules.Where(m => !Catalog.OptionalEncounters.ContainsKey(m))) foreach (var (code, quantity) in Catalog.EncounterSetCards(set)) for (var i = 0; i < quantity; i++) Add(code, Zone.SetAside);
        foreach (var card in setup.Campaign?.EncounterCards ?? []) Add(card, Zone.EncounterDeck);
        foreach (var card in Catalog.InvocationCards(identity)) Add(card, Zone.InvocationDeck);
        foreach (var card in Catalog.WeatherCards(identity)) Add(card, Zone.WeatherDeck);
        // An identity's separately filed set-aside kit (Iceman's Frostbite): the whole kit is set aside at the beginning
        // of the game, unless the decklist lists the copies itself (then SetupBeforeDraw moves them from the deck).
        foreach (var card in Catalog.SetAsideSetCards(identity)) if (!playerDeck.ContainsKey(card)) for (var i = 0; i < Catalog.Definitions[card].Quantity; i++) Add(card, Zone.SetAside);
        // An aspect is chosen per seat. An off-aspect card in a deck does not select its aspect.
        bool Uses(GameSetup seat, string aspect)
        {
            if (seat.DeckList is {} list)
            {
                var check = DeckRules.Validate(Catalog,seat.Identity,list.Aspect,list.Cards);
                return check.Aspect == aspect || check.Aspect2 == aspect || check.Aspect == DeckRules.AllAspects &&
                    list.Cards.Keys.Any(c => Catalog.Definitions[c].Aspect == aspect);
            }
            var precon = Catalog.Decks[seat.Deck];
            return precon.Aspect == aspect || precon.Aspect2 == aspect || precon.Aspect == DeckRules.AllAspects &&
                precon.Cards.Keys.Any(c => Catalog.Definitions[c].Aspect == aspect);
        }
        foreach (var rule in Catalog.AspectEncounters)
            if (Uses(setup,rule.Aspect) || (setup.Seats ?? []).Any(seat => Uses(setup.ForSeat(seat),rule.Aspect)))
                foreach (var (code,count) in Catalog.EncounterSetCards(rule.Set))
                    for (int i = 0; i < count; i++) Add(code,code == rule.Entry ? Zone.EncounterDeck : Zone.SetAside);
        Shuffle(s, Zone.PlayerDeck, random); Shuffle(s, Zone.EncounterDeck, random);
        if (s.Zones[Zone.InvocationDeck].Count > 0) Shuffle(s, Zone.InvocationDeck, random);
        if (s.Zones[Zone.WeatherDeck].Count > 0) Shuffle(s, Zone.WeatherDeck, random);
        AddSeats(s, setup, Add);
        foreach (var linked in Catalog.Definitions.Values.Where(d => d.Rules.Has(Keyword.Linked)))
            foreach (var player in s.Players)
                if (s.ZonesOf(s.Players.IndexOf(player))[Zone.PlayerDeck].Any(c => linked.Rules.Get(Keyword.Linked)!.Detail is {} title &&
                    (Definition(s,c).Name == title || Definition(s,c).Name+" "+Definition(s,c).Type == title)))
                {
                    var card = Add(linked.Id, Zone.SetAside);
                    s.Cards[card] = s.Cards[card] with { OwnerId = player.Id };
                }
        // Linked allies are set aside once per encounter set, even when the module itself starts set aside.
        foreach (var linked in Catalog.Definitions.Values.Where(d => d.Rules.Has(Keyword.Linked) && setup.Modules.Contains(d.SetCode)))
            Add(linked.Id, Zone.SetAside);
        // RR Appendix II, step 3: the players select a first player; setup steps "in player order" start with them,
        // and they mulligan first.
        // GameSetup.RandomFirstPlayer: chosen at random from the game's seed, after the shuffles, so a replay draws the same.
        if (setup.FirstPlayer != GameSetup.RandomFirstPlayer && (setup.FirstPlayer < 0 || setup.FirstPlayer >= s.Players.Count)) throw new RuleViolation("The first player must be one of the players.");
        s.FirstPlayer = setup.FirstPlayer == GameSetup.RandomFirstPlayer ? random.Next(s.Random, s.Players.Count) : setup.FirstPlayer;
        for (var p = 0; p < s.Players.Count; p++) { s.CurrentPlayer = p; PutSetupCardsIntoPlay(s); }
        s.CurrentPlayer = s.FirstPlayer;
        ScenarioSetup(s);
        CampaignChapterSetup(s, setup.Campaign);
        // RR Appendix II, step 14: draw until the hand holds hand size cards (a campaign setup may have put one there: Planning
        // Ahead).
        if (CampaignGame.For(setup.Campaign?.CampaignId)?.HandlesOpeningHand==true) Drain(s);
        else
        for (var p = s.Players.Count - 1; p >= 0; p--) { s.CurrentPlayer = p; DrawCards(s, Math.Max(0, HandSize(s) - HandCount(s)), upToHandSize: true); }
        if(s.Decision is null)s.CurrentPlayer = s.FirstPlayer;
        foreach (var player in s.Players) player.StartingHealth = player.Health;
        var villain = Definition(s, s.Villain.CardId);
        Emit(s, "Setup", $"{Definition(s, s.Player.IdentityId).Name} faces {villain.Name} {villain.Stage}. Choose any opening cards to replace, or keep your hand.");
        Validate(s); return s;
    }
    // Local multiplayer (M1): each other seat's player, identity, deck (shuffled), Invocation deck, obligation (into the
    // encounter deck, then reshuffled) and nemesis set (set aside). Hit points and threat limits per player follow.
    private void AddSeats(GameState s, GameSetup setup, Func<string, Zone, string> add)
    {
        if (setup.Seats is not { Count: > 0 } seats) return;
        foreach (var seat in seats)
        {
            var identity = Catalog.Identities[seat.Identity];
            var (deck, encounter, nemesis) = Catalog.Recipes(setup.ForSeat(seat));
            s.Players.Add(new PlayerState { Identity = seat.Identity }); s.CurrentPlayer = s.Players.Count - 1; s.Player.Id = NextId(s);
            s.Player.IdentityId = add(identity.AlterEgoFace, Zone.Identity);
            s.Player.MaxHealth = s.Player.Health = HitPoints(s, Definition(s, s.Player.IdentityId));
            foreach (var (code, quantity) in deck.OrderBy(p => p.Key, StringComparer.Ordinal)) for (var i = 0; i < quantity; i++) add(code, Zone.PlayerDeck);
            if (encounter.ContainsKey(identity.Obligation)) add(identity.Obligation, Zone.EncounterDeck);
            foreach (var (code, quantity) in nemesis.OrderBy(p => p.Key, StringComparer.Ordinal)) for (var i = 0; i < quantity; i++) add(code, Zone.SetAside);
            foreach (var card in Catalog.InvocationCards(identity)) add(card, Zone.InvocationDeck);
            foreach (var card in Catalog.WeatherCards(identity)) add(card, Zone.WeatherDeck);
            foreach (var card in Catalog.SetAsideSetCards(identity)) if (!deck.ContainsKey(card)) for (var i = 0; i < Catalog.Definitions[card].Quantity; i++) add(card, Zone.SetAside);
            Shuffle(s, Zone.PlayerDeck, random);
            if (s.Zones[Zone.InvocationDeck].Count > 0) Shuffle(s, Zone.InvocationDeck, random);
            if (s.Zones[Zone.WeatherDeck].Count > 0) Shuffle(s, Zone.WeatherDeck, random);
        }
        s.CurrentPlayer = 0;
        Shuffle(s, Zone.EncounterDeck, random);
        foreach (var enemy in s.Villains) enemy.MaxHealth = enemy.Health = HitPoints(s, Definition(s, enemy.CardId));
        s.MainScheme.Limit = Definition(s, s.MainScheme.CardId).TargetThreat * PlayerCount(s);
        s.MainScheme.Threat = StartingThreat(s, Definition(s, s.MainScheme.CardId));
    }
    // Rules Reference Appendix II, step 11: cards with the setup keyword begin the game in play (the
    // Hydra Campaign upgrades). They enter as if put into play, without being played.
    private void PutSetupCardsIntoPlay(GameState s)
    {
        foreach (var id in s.Zones[Zone.PlayerDeck].Where(id => Definition(s, id).Rules.Has(Keyword.Setup)).ToArray())
        {
            var zone = Definition(s, id).Type switch { "support" => Zone.Supports, "ally" => Zone.Allies, _ => Zone.Upgrades };
            Move(s, id, zone); s.Cards[id].Ready = true; EntersPlay(s, id);
            Emit(s, "Setup", Definition(s, id).Name + " begins the game in play.", id);
        }
        Script(s, s.Player.IdentityId).SetupBeforeDraw(this, s, s.Player.IdentityId);
        RefreshPlayerHitPoints(s);
        s.Player.Health = s.Player.MaxHealth;
    }
    // Rules Reference Appendix II, step 13: a campaign chapter's setup instructions.
    private void CampaignChapterSetup(GameState s, CampaignSetup? campaign)
    {
        if (campaign is null) return;
        if (campaign.EncounterCards is { Count: > 0 } added)
        {
            Shuffle(s, Zone.EncounterDeck, random);
            Emit(s, "Campaign", string.Join(", ", added.Select(code => Catalog.Definitions[code].Name)) + " shuffled into the encounter deck.");
        }
        if (campaign.MainSchemeThreat > 0) { s.MainScheme.Threat += campaign.MainSchemeThreat; Emit(s, "Campaign", $"Campaign setup: {campaign.MainSchemeThreat} threat on the main scheme.", s.MainScheme.CardId, amount: campaign.MainSchemeThreat); }
        AsPlayer(s, 0, () => { if (campaign.HitPoints is { } hp) s.Player.Health = Math.Clamp(hp, 1, s.Player.MaxHealth); if (campaign.DealEncounter) DealEncounter(s); });
        // Each other seat's own hit points and dealt encounter card (M1.6).
        for (var p = 1; p < s.Players.Count; p++)
            if (s.Setup.Seats?[p - 1].Campaign is { } seat)
                AsPlayer(s, p, () => { if (seat.HitPoints is { } seatHp) s.Player.Health = Math.Clamp(seatHp, 1, s.Player.MaxHealth); if (seat.DealEncounter) DealEncounter(s); });
        CampaignGame.For(campaign.CampaignId)?.Setup(this, s, campaign);
    }
    // Rules Reference Appendix II, step 12: the 1A "Setup" ability, 1B's "When Revealed", then the
    // villain's. These must resolve without player input, before the opening hand is drawn.
    private void ScenarioSetup(GameState s)
    {
        foreach (var villain in s.Villains) EntersPlay(s, villain.CardId);
        // RR Appendix II, step 11, for the encounter deck: a card with the setup keyword begins the game in play (the Milano).
        foreach (var id in s.Zones[Zone.EncounterDeck].Where(id => Definition(s, id).Rules.Has(Keyword.Setup)).ToArray()) PutSetupCardIntoPlay(s, id);
        RevealMainSchemeStage(s, setup: true);
        foreach (var villain in s.Villains) Script(s, villain.CardId).OnStageEntered(this, s, villain.CardId);
        if (s.Queue.Count > 0 || s.Decision is not null || s.Window is not null || s.Acknowledgment is not null || s.Activation is not null)
            throw new InvalidOperationException("Scenario setup needs player input, which setup cannot pause for: "+(s.Decision?.Prompt??s.Window?.Kind.ToString()??string.Join(", ",s.Queue.Select(q=>q.Kind+" "+Definition(s,q.SourceId).Name))));
    }
    public string Checkpoint(GameState s) { Validate(s); return JsonSerializer.Serialize(s, CheckpointJson); }
    public GameState Restore(string json)
    {
        var state = JsonSerializer.Deserialize<GameState>(Migrate(json), CheckpointJson) ?? throw new InvalidDataException("Missing checkpoint");
        Validate(state);
        // Pre-R8 multi-villain saves could strand another seat's ordinary
        // upgrade on the removed final stage. Repair storage without replaying triggers.
        foreach (var villain in state.Villains.Where(v => v.Defeated && state.Cards[v.CardId].Zone == Zone.Removed))
        {
            foreach (var card in state.Cards.Values.Where(c => c.Zone == Zone.Upgrades && c.AttachedTo == villain.CardId
                && c.OwnerId != "encounter" && (CanLeavePlay(state,c.Id) || Script(state,c.Id).SetAsideWhenHostLeaves(this,state,c.Id))).ToList())
            {
                Move(state,card.Id,Script(state,card.Id).SetAsideWhenHostLeaves(this,state,card.Id) ? Zone.SetAside : Zone.PlayerDiscard);
                var moved = state.Cards[card.Id];
                moved.AttachedTo = null;
                moved.Counters.Clear();
                moved.Damage = 0;
                moved.Status = new();
                state.LastingEffects.RemoveAll(l => l.TargetId == card.Id);
            }
        }
        RestoreResponseGroup(state);
        return state;
    }
    // Schema 6: no environment zone. Schemas 6 and 7: a single Player and Villain object. The
    // other R7 fields default to one player holding the first player token and the active villain.
    private static string Migrate(string json)
    {
        // A checkpoint written since C15.4 has every zone; only older ones need the JSON rewritten.
        if (json.Contains("\"WeatherDeck\":", StringComparison.Ordinal) && json.Contains($"\"SchemaVersion\":{SchemaVersion},", StringComparison.Ordinal)) return json;
        if (System.Text.Json.Nodes.JsonNode.Parse(json) is not System.Text.Json.Nodes.JsonObject node
            || node["SchemaVersion"]?.GetValue<int>() is not (>= 6 and <= SchemaVersion) || node["Zones"] is not System.Text.Json.Nodes.JsonObject zones) return json;
        var version = node["SchemaVersion"]!.GetValue<int>();
        if (version == 6) zones.TryAdd(nameof(Zone.Environments), new System.Text.Json.Nodes.JsonArray());
        if (version < 8)
            foreach (var (single, list) in new[] { ("Player", "Players"), ("Villain", "Villains") })
                if (node[single] is { } value) { node.Remove(single); node[list] = new System.Text.Json.Nodes.JsonArray(value); }
        // Zones added later (C5.7 the Invocation deck; C8.2 The Collection and the victory display) start empty.
        foreach (var zone in new[] { Zone.InvocationDeck, Zone.InvocationDiscard, Zone.Collection, Zone.VictoryDisplay, Zone.WeatherDeck }) zones.TryAdd(zone.ToString(), new System.Text.Json.Nodes.JsonArray());
        if(node["Players"] is System.Text.Json.Nodes.JsonArray players)
            foreach(var player in players)if(player?["Zones"] is System.Text.Json.Nodes.JsonObject personal)
                personal.TryAdd(nameof(Zone.WeatherDeck),new System.Text.Json.Nodes.JsonArray());
        // Keep the zones in declaration order, as a new game writes them.
        var ordered = zones.OrderBy(pair => Enum.TryParse<Zone>(pair.Key, out var zone) ? (int)zone : int.MaxValue).Select(pair => pair.Key).ToList();
        foreach (var key in ordered) { var value = zones[key]; zones.Remove(key); zones[key] = value; }
        node["SchemaVersion"] = SchemaVersion;
        return node.ToJsonString();
    }
    public void Validate(GameState s)
    {
        if (s.SchemaVersion != SchemaVersion || s.RulesVersion != RulesVersion) throw new InvalidDataException("Checkpoint content/version mismatch");
        if (s.Setup is null || !Catalog.Identities.ContainsKey(s.Setup.Identity) || !Catalog.Scenarios.TryGetValue(s.Setup.Scenario, out var scenario)
            || !(s.Setup.DeckList is { } list ? DeckRules.Validate(Catalog, s.Setup.Identity, list.Aspect, list.Cards).Errors.Count == 0 : Catalog.Decks.ContainsKey(s.Setup.Deck))
            || !scenario.Offers(s.Setup.Difficulty) || !scenario.AcceptsStages(s.Setup.MainSchemeStage1, s.Setup.MainSchemeStage2)) throw new InvalidDataException("Checkpoint setup is not supported");
        // Local multiplayer seats: known identities, legal decks, no hero twice, one player per seat.
        if (s.Setup.Seats is { } seats && (seats.Count > 3 || seats.Any(seat => !Catalog.Identities.ContainsKey(seat.Identity)
            || !(seat.DeckList is { } seatList ? DeckRules.Validate(Catalog, seat.Identity, seatList.Aspect, seatList.Cards).Errors.Count == 0 : Catalog.Decks.TryGetValue(seat.Deck, out var seatDeck) && seatDeck.Identity == seat.Identity))
            || seats.Select(seat => seat.Identity).Append(s.Setup.Identity).Distinct().Count() != seats.Count + 1 || s.Players.Count != seats.Count + 1))
            throw new InvalidDataException("Checkpoint seats are not supported");
        if (!Enum.GetValues<Zone>().All(z => z==Zone.Mission && s.Mission is null || s.StoredZones.ContainsKey(z))) throw new InvalidDataException("Missing zone");
        var located = s.AllZoneLists().SelectMany(z => z.Ids).ToArray();
        if (located.Length != s.Cards.Count || located.Distinct().Count() != located.Length || !located.ToHashSet().SetEquals(s.Cards.Keys)) throw new InvalidDataException("Card identity/zone conservation failed");
        foreach (var (zone, ids) in s.AllZoneLists())
            foreach (var id in ids)
                if (s.Cards[id].Id != id || s.Cards[id].Zone != zone || !Catalog.Definitions.ContainsKey(s.Cards[id].DefinitionId) || s.Cards[id].AttachedTo is { } target && !s.Cards.ContainsKey(target)) throw new InvalidDataException("Invalid card location/definition/attachment");
        // A player deck can contain encounter-owned cards. Becoming a facedown
        // minion does not change the physical card's owner or discard pile.
        foreach (var c in s.Cards.Values.Where(c => c.FacedownSourceId is not null))
            if (c.Zone != Zone.Minions || c.OwnerId != "encounter" && !s.Players.Any(p => p.Id == c.OwnerId) ||
                !s.Zones[Zone.Environments].Contains(c.FacedownSourceId!) || Script(s, c.FacedownSourceId!).FacedownMinionDefinition is null)
                throw new InvalidDataException("Invalid facedown minion role");
        foreach (var c in s.Cards.Values.Where(c => c.MinionSourceId is not null))
            // A player's ally, or a scenario's ally a player controlled (The Mad Titan's Shadow campaign's Asgardian captives).
            if (c.Zone != Zone.Minions || c.OwnerId != "encounter" && !s.Players.Any(p => p.Id == c.OwnerId) || !s.Cards.TryGetValue(c.MinionSourceId!, out var role) || role.Zone != Zone.Attachments || role.AttachedTo != c.Id) throw new InvalidDataException("Invalid minion role");
        ValidateSides(s, scenario);
        if (!s.Zones[Zone.MainScheme].Contains(s.MainScheme.CardId)) throw new InvalidDataException("Missing identity, villain or scheme");
        if (scenario.MainSchemeStage1Options != null)
        {
            var stages = scenario.SelectedStages(s.Setup);
            var remaining = s.Zones[Zone.MainSchemeDeck];
            if (remaining.Count > 1 || s.Cards[s.MainScheme.CardId].DefinitionId != stages[1 - remaining.Count] ||
                remaining.Count == 1 && s.Cards[remaining[0]].DefinitionId != stages[1])
                throw new InvalidDataException("Main scheme does not match the selected stages");
        }
        if (s.Players.Any(p => p.Health < 0 || p.Health > p.MaxHealth) || s.Villains.Any(v => v.Health < 0 || v.Health > v.MaxHealth) || s.MainScheme.Threat < 0) throw new InvalidDataException("Invalid health/threat");
        if (s.Decision is { } d && (d.OwnerId != s.Player.Id || !s.Cards.ContainsKey(d.SourceId) || d.Options.Count == 0 || d.Options.Select(o => o.Id).Distinct().Count() != d.Options.Count || d.Options.Any(o => !o.Id.StartsWith(d.Id + ":", StringComparison.Ordinal)))) throw new InvalidDataException("Invalid pending decision");
        if (s.Payment is { } p && (p.OwnerId != s.Player.Id || !(p.Ability ? s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Identity]).Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Environments]).Concat(s.Zones[Zone.MainScheme]).Concat(HandActions(s)).Concat(p.ByEffect?s.Zones[Zone.Resolving].Concat(s.Zones[Zone.Villain]).Concat(s.Zones[Zone.Boost]).Concat(s.Zones[Zone.EncounterDiscard]):[]) : p.FromDeckTop ? s.Zones[Zone.Resolving].Where(c => s.Cards[c].OwnerId == s.Player.Id && ShowsDeckTop(s)) : p.RecruitSource is not null ? AllDiscards(s) : s.Zones[Zone.Hand].Concat(DiscardPlayCards(s))).Contains(p.CardId) || s.Decision is not null)) throw new InvalidDataException("Invalid pending payment");
        if (s.Acknowledgment is { } ack && (!Guid.TryParse(ack.Id,out _) || ack.Cards.Any(id=>!s.Cards.ContainsKey(id)) || s.Decision is not null || s.Window is not null || s.Payment is not null)) throw new InvalidDataException("Invalid acknowledgment continuation");
        if (s.Activation is { } a && (!Guid.TryParse(a.Id,out _) || !s.Cards.ContainsKey(a.EnemyId) || !s.Cards.ContainsKey(a.TargetId) || a.Defense<0 || a.Amount<0 || a.AwaitingDefender&&(!a.Attack||a.DefenderSelected) || a.BoostIds.Any(id=>!s.Cards.ContainsKey(id)) || a.ChargeIds.Any(id=>!s.Cards.ContainsKey(id)) || a.EncounterCardId is {} encounter&&!s.Cards.ContainsKey(encounter))) throw new InvalidDataException("Invalid activation continuation");
        if (s.Phase==Phase.GameOver && (s.Result is not ("Victory" or "Defeat") || s.Queue.Count>0 || s.Decision is not null || s.Window is not null || s.Payment is not null || s.Activation is not null || s.Acknowledgment is not null)) throw new InvalidDataException("Invalid terminal state");
        if(s.EncounterReveals is null||s.EncounterReveals.Any(id=>!s.Cards.ContainsKey(id)))throw new InvalidDataException("Invalid encounter reveal history");
        if(s.Queue.Any(e=>e.Cards?.Any(id=>!s.Cards.ContainsKey(id))==true))throw new InvalidDataException("Invalid queued presentation card");
        if (s.Commands.Count != s.Revision || s.Commands.Where((c, i) => c.Revision != i + 1).Any()) throw new InvalidDataException("Command log/revision mismatch");
        if (s.Events.Where((e, i) => e.Sequence != i + 1).Any()) throw new InvalidDataException("Event sequence mismatch");
    }
    public Transition Apply(GameState authoritative, Command command) =>
        ApplyInternal(authoritative, Restore(Checkpoint(authoritative)), command, validate: true);

    // Fast in-memory trial application for read-only lookahead (same rules, skips JSON round-trip & Validate).
    public Transition TryApply(GameState authoritative, Command command) =>
        ApplyInternal(authoritative, authoritative.DeepClone(), command, validate: false);

    private Transition ApplyInternal(GameState authoritative, GameState s, Command command, bool validate)
    {
        try
        {
            Require(command.PlayerId == s.Player.Id, "Command belongs to another player");
            Require(command.ExpectedRevision is null || command.ExpectedRevision == s.Revision, "Stale state revision");
            Require(s.Phase!=Phase.GameOver,"The game has ended");
            // Conceding ends the game in defeat at any point (the client's Settings menu; a campaign chapter then replays).
            if(command.Kind==CommandKind.Concede)EndGame(s,"Defeat","You conceded.");
            else if(command.Kind==CommandKind.Acknowledge)Acknowledge(s,command);
            else if(command.Kind==CommandKind.Defend)SelectDefender(s,command);
            else if (command.Kind == CommandKind.Choose) ResolveChoice(s, command);
            else if (command.Kind == CommandKind.Interrupt) ResolveInterrupt(s, command);
            else if (command.Kind == CommandKind.Mulligan) Mulligan(s, command);
            else if (command.Kind is CommandKind.DiscardCard or CommandKind.ConfirmDiscard) DiscardPhase(s, command);
            else
            {
                Require(s.Phase == Phase.Player || s.Payment is { ByEffect: true } && command.Kind is CommandKind.PlayCard or CommandKind.CancelPayment, "Not in the player phase");
                Require(s.Decision is null && s.Window is null && s.Acknowledgment is null && (s.Activation is null || s.Payment is {ByEffect:true,Ability:true}), "Resolve the pending decision first");
                if (command.Kind is not (CommandKind.PlayCard or CommandKind.CancelPayment)) Require(s.Payment is null, "Finish or cancel the pending payment first");
                switch (command.Kind)
                {
                    case CommandKind.ChangeForm:
                        Require(CanChangeForm(s), "Cannot change form now");
                        // A three-sided identity names the face to change to (any form to any other); otherwise it flips.
                        var face = command.TargetId ?? (s.Player.Form == Form.Hero ? Identity(s).AlterEgoFace : Identity(s).HeroFace);
                        Require(FormTargets(s).Contains(face), "Cannot change to that form");
                        UseLimit(s.TurnUses, "change-form"); ChangeFace(s, face); break;
                    case CommandKind.Attack: case CommandKind.Thwart: BasicPower(s, command); break;
                    case CommandKind.AllyAttack: case CommandKind.AllyThwart: AllyPower(s, command); break;
                    case CommandKind.Recover:
                        Require(CanRecover(s), "Cannot recover now"); Exhaust(s, s.Player.IdentityId);
                        var replacements=CollectTriggers(s,new(EventKind.Recovering,s.Player.IdentityId));
                        QueueTriggers(s,replacements,prepend:false);
                        s.Queue.Add(new(EffectKind.BasicRecovery,s.Player.IdentityId,Cards:replacements.Select(t=>t.SourceId).ToList()));
                        break;
                    case CommandKind.InitiatePlay: BeginPayment(s, command); break;
                    case CommandKind.CancelPayment:
                        Require(s.Payment is not null, "No pending payment");
                        if (s.Payment is {ByEffect:true,Ability:true} effectPayment)
                            Script(s,effectPayment.CardId).PaymentCancelled(this,s,effectPayment.CardId,effectPayment.CardId);
                        // Make the Call returns to hand unplayed, so its resolution does not finish (Q3.1).
                        if(s.Payment!.RecruitSource is {} cancelled){Move(s,cancelled,Zone.Hand);s.Queue.RemoveAll(q=>q.Kind==EffectKind.FinishEvent&&q.SourceId==cancelled);}
                        else if(!s.Payment.Ability&&s.Cards[s.Payment.CardId] is {Zone:Zone.Captured,AttachedTo:{} holder}&&s.Cards.ContainsKey(holder))Script(s,holder).PaymentCancelled(this,s,holder,s.Payment.CardId);
                        if (s.Payment.FromDeckTop)
                        {
                            var card = s.Payment.CardId;
                            Move(s,card,Zone.PlayerDeck);
                            s.Zones[Zone.PlayerDeck].Remove(card);
                            s.Zones[Zone.PlayerDeck].Insert(0,card);
                        }
                        s.Cards[s.Payment.CardId].Counters.Remove("internal:play-area");
                        var cancelledPayment=s.Payment;
                        s.Payment = null;
                        Emit(s, "Payment", "Payment cancelled.");
                        if(cancelledPayment.PlaySourceId is {} source)
                            Script(s,source).PaymentCancelled(this,s,source,cancelledPayment.CardId);
                        break;
                    case CommandKind.PlayCard: PayAndPlay(s, command); break;
                    case CommandKind.UseAbility: UseAbility(s, command); break;
                    case CommandKind.EndTurn:
                        Require(!ForcedActionPending(s),"Perform the remaining forced actions before ending the turn.");
                        // Amount 1: the last turn, the end of the player phase.
                        QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerTurnEnded,s.Player.IdentityId,Amount:NextInOrder(s) is null?1:0)),prepend:false);
                        // The end of the player phase: lasting abilities that act as it ends (Blaze of Glory).
                        if (NextInOrder(s) is null)
                            foreach (var lasting in s.LastingEffects.Where(l => l.Kind == LastingKind.Ability && l.Until == Expiry.EndOfPhase).ToList())
                                if (s.Cards.ContainsKey(lasting.SourceId)) s.Queue.AddRange(Script(s, lasting.SourceId).PhaseEnds(this, s, lasting));
                        EndTurnEffects(s);
                        // Local multiplayer: the next player in player order takes a turn; after the last, each player
                        // discards, draws up and readies, in player order (observed on the live server).
                        if (NextInOrder(s) is { } nextTurn)
                        {
                            s.CurrentPlayer = nextTurn; StartTurnLimits(s);
                            Emit(s, "Turn", $"{Definition(s, s.Player.IdentityId).Name}'s turn begins.");
                            QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerTurnBegan)),prepend:false); break;
                        }
                        if (s.Players.Count > 1) s.CurrentPlayer = s.FirstPlayer;
                        s.Phase = Phase.Discard; Emit(s, "EndTurn", "Discard any unwanted cards, then draw up and ready.");
                        if(s.Zones[Zone.Hand].Count==0)DiscardPhase(s,new(CommandKind.ConfirmDiscard,s.Player.Id));break;
                    default: throw new RuleViolation("Unsupported command");
                }
            }
            Drain(s);
            // Initiation step 3 moves a played top card to the table before resources are paid.
            if (s.Payment is { Ability:false, FromDeckTop:false } pending && PlayableTop(s,pending.CardId))
            {
                Move(s,pending.CardId,Zone.Resolving);
                s.Payment = pending with { FromDeckTop = true };
            }
            s.Revision++; s.Commands.Add(new(s.Revision, command, s.Random.Position));
            if (validate) Validate(s);
            return new(true, s, null);
        }
        catch (RuleViolation error) { return new(false, authoritative, error.Message); }
    }
    private void Mulligan(GameState s, Command c)
    {
        Require(s.Phase == Phase.Mulligan && s.Decision is null && s.Payment is null, "Mulligan already finished");
        var selected = c.CardIds ?? [];
        Require(selected.Count == selected.Distinct().Count() && selected.All(s.Zones[Zone.Hand].Contains), "Mulligan selects distinct cards from the opening hand");
        Require(selected.All(id => Discardable(s, id)), "That card cannot be chosen to be discarded");
        foreach (var id in selected) Move(s, id, Zone.PlayerDiscard);
        // RR Mulligan: draw until the hand holds hand size cards (what was discarded, unless one did not count toward it).
        DrawCards(s, Math.Max(0, HandSize(s) - HandCount(s)), upToHandSize: true);
        // Local multiplayer: each player mulligans in player order; then each player's setup abilities resolve in player
        // order, and the first player's turn begins.
        if (NextInOrder(s) is { } next) { s.CurrentPlayer = next; Emit(s, "Mulligan", $"Mulligan complete. {Definition(s, s.Player.IdentityId).Name} chooses opening cards to replace."); return; }
        if (s.Players.Count > 1)
        {
            s.CurrentPlayer = s.FirstPlayer; s.Phase = Phase.Player; Emit(s, "Mulligan", "Mulligan complete. Your turn begins.");
            QueueDeferredReveals(s);
            foreach (var player in PlayerOrder(s).ToList()) s.Queue.Add(new(EffectKind.PlayerSetup, player.IdentityId, Amount: s.Players.IndexOf(player)));
            s.Queue.Add(new(EffectKind.SetPlayer, s.Player.IdentityId, Amount: s.FirstPlayer));
            return;
        }
        s.Phase = Phase.Player; Emit(s, "Mulligan", "Mulligan complete. Your turn begins.");
        QueueDeferredReveals(s);
        Script(s,s.Player.IdentityId).PlayerSetup(this,s,s.Player.IdentityId);
    }
    // A villain stage revealed during setup whose When Revealed asks the players something (Expert Collector (II)): setup
    // cannot pause, so it resolves once the mulligans are done, after campaign setup (FFG ruling, March 2026).
    internal const string RevealAfterMulligan = "internal:reveal-after-mulligan";
    // A card in play turned facedown (Spectrum's energy forms): its constant abilities and responses are off.
    public const string FacedownCounter = "internal:facedown";
    private void QueueDeferredReveals(GameState s)
    {
        // Campaign setup first (the same ruling), then the deferred villain reveals.
        if (s.Setup.Campaign is { } campaign && CampaignGame.For(campaign.CampaignId) is { } game) s.Queue.AddRange(game.AfterMulligan(this, s, campaign));
        // A setup minion can have an entry response that asks its engaged player for input.
        foreach (var id in s.Zones[Zone.Minions].Where(id => s.Cards[id].Counters.Remove(RevealAfterMulligan)).ToList())
            s.Queue.AddRange(EachPlayerEffects(s, id, () => EngagedWithYou(s, id)
                ? [new Effect(EffectKind.Chosen, id, Detail: RevealAfterMulligan)] : []));
        foreach (var villain in VillainsInPlay(s).Where(v => s.Cards[v.CardId].Counters.Remove(RevealAfterMulligan)).ToList())
            s.Queue.Add(new(EffectKind.StageSetup, villain.CardId));
        // The same for a main scheme's setup step (The Armies of Thanos 2A: each player's Black Order Besieger asks them).
        foreach (var main in MainSchemes(s).Where(m => s.Cards[m.CardId].Counters.Remove(RevealAfterMulligan)).ToList())
            s.Queue.Add(new(EffectKind.Chosen, main.CardId, Detail: RevealAfterMulligan));
    }
    private void DiscardPhase(GameState s, Command c)
    {
        Require(s.Phase == Phase.Discard && s.Decision is null && s.Window is null, "Not in the discard phase");
        if (c.Kind == CommandKind.DiscardCard)
        {
            Require(c.SourceId is not null && s.Zones[Zone.Hand].Contains(c.SourceId), "Select a card in your hand");
            Require(Discardable(s, c.SourceId!), "That card cannot be chosen to be discarded");
            Move(s, c.SourceId!, Zone.PlayerDiscard); Emit(s, "Discard", "Discarded " + Definition(s, c.SourceId!).Name + ".", c.SourceId);
        }
        else
        {
            var limit = HandSize(s);
            Require(DiscardedDownToHandSize(s), "Discard down to your hand size first");
            var resetBefore=s.Events.Count(e=>e.Kind=="DeckExhausted");
            DrawCards(s, Math.Max(0, limit - HandCount(s)), upToHandSize: true);
            if(s.Events.Count(e=>e.Kind=="DeckExhausted")>resetBefore){
                s.Phase=Phase.Player;s.Queue.Add(new(EffectKind.StartVillainPhase,s.Player.IdentityId));
                Notify(s,"EncounterCardDealt","Encounter Card Dealt!");
            }else ReadyForVillainPhase(s);
        }
    }
    private void ReadyForVillainPhase(GameState s)
    {
        foreach(var id in s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo==s.Player.IdentityId && Script(s,c).ForcedAction)) Ready(s,id,byRules:true);
        foreach(var zone in new[]{Zone.Identity,Zone.Allies,Zone.Supports,Zone.Upgrades})foreach(var id in s.Zones[zone].ToArray())Ready(s,id,byRules:true);
        // Local multiplayer: the next player discards, draws up and readies.
        if(NextInOrder(s) is {} next)
        {
            s.CurrentPlayer=next;s.Phase=Phase.Discard;
            if(s.Zones[Zone.Hand].Count==0)DiscardPhase(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
            return;
        }
        if(s.Players.Count>1)s.CurrentPlayer=s.FirstPlayer;
        EndPhaseEffects(s);
        var end=Script(s,s.MainScheme.CardId).EndPlayerPhase(this,s,s.MainScheme.CardId).ToList();
        if(end.Count==0) StartVillainPhase(s);
        else
        {
            // Discard and readying are finished. Resolve closing choices before villain step one.
            s.Phase=Phase.Villain;
            s.Queue.AddRange([..end,new(EffectKind.BeginVillainPhase,s.MainScheme.CardId)]);
        }
    }
    // The next player after the one acting now, in player order from the first player; null after the last.
    internal static int? NextInOrder(GameState s)
    {
        var order=PlayerOrder(s).ToList();
        if(s.Phase==Phase.Player && s.PrioritySeat is int first && order.Remove(s.Players[first])) order.Insert(0,s.Players[first]);
        var at=order.IndexOf(s.Player);
        return at>=0&&at+1<order.Count?s.Players.IndexOf(order[at+1]):null;
    }
    public CardDefinition Definition(GameState s, string id) => s.Cards[id].AllySourceId is {} upgrade ? Script(s,upgrade).AllyDefinition(Catalog.Definitions[s.Cards[id].DefinitionId]) : s.Cards[id].FacedownSourceId is {} source ? Script(s, source).FacedownMinionDefinition!
        : s.Cards[id].MinionSourceId is {} role ? Script(s, role).MinionDefinition(Catalog.Definitions[s.Cards[id].DefinitionId])! : s.Cards[id].Zone == Zone.SideSchemes ? Script(s,id).SchemeDefinition(this,s,Catalog.Definitions[s.Cards[id].DefinitionId]) : Catalog.Definitions[s.Cards[id].DefinitionId];
    internal static CardScript Script(GameState s, string id) => CardRegistry.For(s.Cards[id].AllySourceId is null && s.Cards[id].FacedownSourceId is null && s.Cards[id].MinionSourceId is null && !TextBlanked(s, id) ? s.Cards[id].DefinitionId : "");
    // The identity of the player acting now (the setup's own for the first player).
    // The current player's identity, as its current version (Ironheart's Level Up!).
    public IdentityDefinition Identity(GameState s) => Catalog.Identities[s.Player.Identity ?? s.Setup.Identity].AtVersion(s.Player.Version);
    public ScenarioDefinition Scenario(GameState s) => Catalog.Scenarios[s.Setup.Scenario];
    public static IReadOnlyCollection<string> ScriptedDefinitionIds => CardRegistry.Codes.ToArray();
    private static bool Free(GameState s) => s.Phase == Phase.Player && s.Payment is null && s.Decision is null && s.Window is null && s.Acknowledgment is null && s.Activation is null;
    public static bool CanChangeFormByEffect(GameState s) => !FormChangeBlocked(s,s.Player.IdentityId) && !FormLocked(s);
    // "You cannot change form until your next turn ends" (Care for Cassie): the last turn of the lock.
    internal const string FormLock = "form-locked-until-turn";
    // "You cannot ready your identity until your next turn ends" (Need for Speed): the last turn of the lock.
    internal const string ReadyLock = "ready-locked-until-turn";
    internal static bool ReadyLocked(GameState s) => Locked(s, ReadyLock);
    // Each lock is the player's own ("your identity", "you": Q3.4 a); a save from before keeps the shared key.
    internal static string PlayerLock(GameState s, string key) => key + ":" + s.Player.Id;
    static bool Locked(GameState s, string key) => LockedBy(s, PlayerLock(s, key)) || LockedBy(s, key);
    static bool LockedBy(GameState s, string key) => s.Counters.TryGetValue(key, out var turn) && (s.Turn < turn || s.Turn == turn && s.Phase is Phase.Mulligan or Phase.Player or Phase.Discard);
    internal static bool FormLocked(GameState s) => Locked(s, FormLock);
    public static bool CanChangeForm(GameState s) => Free(s) && CanChangeFormByEffect(s) && s.TurnUses.GetValueOrDefault("change-form") == 0;
    public static bool CanAttack(GameState s) => Free(s) && s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready && (VillainsInPlay(s).Any(v => v.Health > 0) || !VillainsInPlay(s).Any() && s.Zones[Zone.Minions].Count > 0) && !BasicAttackBlocked(s) && !IdentityCannotAttack(s);
    // An attachment on your identity forbidding your basic attacks (Seduced).
    public static bool BasicAttackBlocked(GameState s) => s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == s.Player.IdentityId && CardRegistry.For(s.Cards[a].DefinitionId).BlocksBasicAttack);
    // Your identity cannot attack, or defend, at all (Intangible): no basic attack and no attack ability; not a defender, and no
    // defense ability during an attack (FFG rulings: "That includes all forms of attacking or defending", Caleb; October 18,
    // 2024: no Defense event either, even one that would not make him the defender).
    public static bool IdentityCannotAttack(GameState s) => IdentityCards(s).Any(u => Script(s, u).PreventsIdentityAttacking(s, u));
    public static bool IdentityCannotDefend(GameState s) => IdentityCards(s).Any(u => Script(s, u).PreventsIdentityDefending(s, u));
    // The upgrades and supports in a player's play area and the encounter attachments on their identity (Wrapped in Metal,
    // Permanently Phased), whose restrictions apply to that identity.
    internal static IEnumerable<string> IdentityCards(GameState s) => s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Attachments].Where(a => s.Cards[a].AttachedTo == s.Player.IdentityId));
    public bool CanThwart(GameState s) => !IdentityThwartBlocked(s) && Free(s) && s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready && (SchemeTargets(s,s.Player.IdentityId).Count > 0 || s.Player.Status.Confused > 0);
    public static bool CanRecover(GameState s) => Free(s) && s.Player.Form == Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && s.Player.Health < s.Player.MaxHealth
        && !IdentityCards(s).Any(c => Script(s, c).PreventsIdentityRecovering(s, c));
    private static void Require(bool condition, string error) { if (!condition) throw new RuleViolation(error); }
}
