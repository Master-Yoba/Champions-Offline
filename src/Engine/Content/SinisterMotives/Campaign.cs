using System.Globalization;
using MarvelChampions.Local.Engine.Content.MadTitansShadow;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Sinister Motives campaign (docs/rules/sinister-motives-rules.md: Campaign mode rules, Campaign log, Reputation track,
// Expert campaign, each scenario's Campaign instructions). Chapters: Sandman, Venom, Mysterio, The Sinister Six, Venom
// Goblin. Campaign log keys: identity and hp (each seat); reputation (nodes marked), osborn (Osborn Tech codes), waking
// (Waking Nightmare), planning, aspect and shield (each seat: a card code), community (Community Service codes), last (Last
// Ones Standing: villain names), final (Final Reputation Score).
internal static class Motives
{
    public const string Id = "sinister-motives";
    public const string Light = "27102a", Helicarrier = "01092", Suit = "27191";
    public static readonly string[] OsbornTech = ["27147", "27148", "27149", "27150", "27151", "27152"];
    public static readonly string[] Assault = ["27158", "27159", "27160", "27161", "27162", "27163"];
    // Expert: the facedown encounter cards a player deals themself to heal to full, by chapter (scenarios #2–#5).
    public static int HealCards(int chapter) => chapter switch { 2 => 1, 3 or 4 => 2, 5 => 3, _ => 0 };
    public static string? Log(CampaignRun run, string key, int? seat = null) => run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat)?.Value;
    public static List<string> List(CampaignRun run, string key) => (Log(run, key) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    public static int Reputation(CampaignRun run) => int.TryParse(Log(run, "reputation"), out var n) ? n : 0;
    public static string Text(int n) => n.ToString(CultureInfo.InvariantCulture);
    // The reputation track's Conditions (rulebook p. 22), at the end of a won game.
    public static int ReputationValue(GameEngine e, GameState s)
    {
        var display = s.Zones[Zone.VictoryDisplay].Sum(c => s.Cards[c].DefinitionId == Outcry.Snitches ? -1 : e.Definition(s, c).Rules.Get(Keyword.Victory)?.Value ?? 0);
        var minions = Enumerable.Range(0, s.Players.Count).Any(p => s.ZonesOf(p)[Zone.Minions].Count > 0);
        var tokens = s.Counters.GetValueOrDefault("acceleration") + s.Cards.Values.Where(c => c.Zone is Zone.MainScheme or Zone.SideSchemes)
            .Sum(c => c.Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) + c.Counters.GetValueOrDefault("acceleration"));
        // A negative total (Snitches Get Stitches' Victory -1) marks no nodes and erases none (FFG ruling, March 2026).
        return Math.Max(0, display + (minions ? 0 : 1) + (s.Zones[Zone.SideSchemes].Count == 0 ? 1 : 0) + (GameEngine.MainSchemes(s).All(m => m.Threat == 0) ? 1 : 0)
            + (tokens < GameEngine.PlayerCount(s) ? 1 : 0) + (s.Players.Any(p => p.Eliminated) ? 0 : 1));
    }
}

[CampaignRules(Motives.Id)]
internal sealed class SinisterMotivesCampaign : CampaignRules
{
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex == 4;

    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex + 1; var reputation = Motives.Reputation(run);
        var steps = new List<string> { "prohibited" };
        int? hp = null;
        // Expert: the recorded hit points, and the heal by facedown encounter cards (a defeated player rejoins that way).
        if (run.Expert && chapter > 1 && seat.RemainingHitPoints is { } remaining)
        {
            if (remaining <= 0) steps.Add("rejoin");
            else { hp = remaining; if (remaining < CampaignPlay.PrintedHitPoints(catalog, seat)) steps.Add("heal"); }
        }
        // The reputation track's pink boxes, left side top to bottom (each player's), then the right side (the scenario's).
        if (chapter > 1)
        {
            if (reputation >= 5) steps.Add("mulligan");
            if (reputation >= 13) steps.Add("enhanced");
            if (reputation >= 17 && Motives.Log(run, "planning", seat.Number) is { } planning) steps.Add("planning:" + planning);
            if (reputation >= 21) steps.Add("helicarrier");
            if (reputation >= 25) steps.Add("suit");
        }
        if (seat.Number != 1) return new CampaignSetup(Motives.Id, chapter, HitPoints: hp, Steps: steps);
        var encounter = new List<string> { Outcry.Smear };
        var scenario = new List<string> { "outcry" };
        if (chapter is 3 or 4) { scenario.Insert(0, "venom"); encounter.Add(Outcry.Snitches); }
        if (chapter <= 4)
        {
            var open = CommunityService.Codes.Except(Motives.List(run, "community")).ToList();
            if (open.Count > 0) encounter.Add(open[random.Next(open.Count)]);
        }
        if (chapter == 4 && int.TryParse(Motives.Log(run, "waking"), out var waking) && waking > 0) scenario.Add("light:" + Motives.Text(waking));
        if (chapter == 5)
            foreach (var name in Motives.List(run, "last")) if (Motives.Assault.FirstOrDefault(c => catalog.Definitions[c].Name == name) is { } minion) encounter.Add(minion);
        var threat = 0;
        if (chapter > 1)
        {
            if (reputation >= 1) encounter.AddRange(Motives.List(run, "osborn"));
            if (reputation >= 5) threat = run.Seats.Count(s => s.Identity is not null || s.Number == 1);
            if (reputation >= 9) scenario.Add("minions");
            if (reputation >= 17) scenario.Add("side-scheme");
            if (reputation >= 25) scenario.Add("deal");
        }
        if (run.Expert)
            scenario.Add(chapter switch { 1 => "sand", 2 => "boost", 3 => "illusions", 5 => "threat-each", _ => "" });
        return new CampaignSetup(Motives.Id, chapter, EncounterCards: encounter, MainSchemeThreat: threat, HitPoints: hp, Steps: [.. scenario.Where(x => x.Length > 0), .. steps]);
    }

    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter = run.ChapterIndex + 1; var e = new GameEngine(catalog);
        var before = Motives.Reputation(run); var after = before + Motives.ReputationValue(e, game);
        CampaignPlay.Log(run, result, "reputation", Motives.Text(after), $"{after} node(s) marked");
        var random = new Random((int)(game.Seed ^ (uint)chapter));
        // The players who take part in the victory steps (a defeated one in an expert campaign does not).
        var seats = run.Seats.Select((seat, i) => (seat, i)).Where(x => x.i < game.Players.Count && !(run.Expert && game.Players[x.i].Eliminated)).ToList();
        for (var node = before + 1; node <= after; node++)
            switch (node)
            {
                case 1: ShieldTechChoices(catalog, run, seats.Select(x => x.seat), random); Osborn(catalog, run, result, random); break;
                case 9:
                    foreach (var (seat, _) in seats)
                        run.Choices.Add(new() { Key = "aspect", Seat = seat.Number, Label = "Aspect Advantage: an aspect card to add in its maximum number of copies",
                            Options = [.. catalog.Supported.Select(c => catalog.Definitions[c]).Where(d => DeckRules.Aspects.Contains(d.Aspect) && d.Type is not ("hero" or "alter_ego") && !d.Rules.Has(Keyword.Linked)).DistinctBy(d => d.Name)
                                .OrderBy(d => d.Name, StringComparer.Ordinal).Select(d => new CampaignChoiceOption(d.Id, d.Name, [d.Id]))] });
                    break;
                case 13 or 21: Osborn(catalog, run, result, random); break;
                case 17:
                    foreach (var (seat, i) in seats)
                    {
                        var deck = game.Cards.Values.Where(c => c.OwnerId == game.Players[i].Id && c.Id != game.Players[i].IdentityId && catalog.Definitions[c.DefinitionId].Type is not ("hero" or "alter_ego" or "obligation") && catalog.Definitions[c.DefinitionId].Aspect != "encounter")
                            .Select(c => catalog.Definitions[c.DefinitionId]).DistinctBy(d => d.Name).OrderBy(d => d.Name, StringComparer.Ordinal).ToList();
                        run.Choices.Add(new() { Key = "planning", Seat = seat.Number, Label = "Planning Ahead: a card of your deck to start each scenario with in hand",
                            Options = [.. deck.Select(d => new CampaignChoiceOption(d.Id, d.Name, [d.Id]))] });
                    }
                    break;
            }
        var display = game.Zones[Zone.VictoryDisplay].Select(c => game.Cards[c].DefinitionId).ToHashSet();
        if (chapter <= 4 && CommunityService.Codes.FirstOrDefault(display.Contains) is { } service)
        {
            var recorded = Motives.List(run, "community"); recorded.Add(service);
            CampaignPlay.Log(run, result, "community", string.Join(",", recorded.Distinct()), string.Join("|", recorded.Distinct().Select(c => catalog.Definitions[c].Name)));
        }
        if (chapter == 3)
        {
            var illusions = Enumerable.Range(0, game.Players.Count).SelectMany(p => game.ZonesOf(p)[Zone.PlayerDeck]).Count(c => game.Cards[c].OwnerId == "encounter" && catalog.Definitions[game.Cards[c].DefinitionId].Traits.Contains("Illusion"));
            CampaignPlay.Log(run, result, "waking", Motives.Text(illusions), $"{illusions} Illusion card(s)");
        }
        if (chapter == 4)
        {
            var names = GameEngine.VillainsInPlay(game).Select(v => catalog.Definitions[game.Cards[v.CardId].DefinitionId].Name).Distinct().ToList();
            CampaignPlay.Log(run, result, "last", string.Join(",", names), names.Count == 0 ? "None" : string.Join("|", names));
        }
        if (chapter == 5) CampaignPlay.Log(run, result, "final", Motives.Text(after), $"{after}");
        if (run.Expert && chapter < 5)
            foreach (var (seat, player) in run.Seats.Select((seat, i) => (seat, i)).Where(x => x.i < game.Players.Count))
            {
                var printed = CampaignPlay.PrintedHitPoints(catalog, seat);
                var health = game.Players[player].Eliminated ? 0 : Math.Min(game.Players[player].Health, printed);
                seat.RemainingHitPoints = health;
                CampaignPlay.Log(run, result, "hp", Motives.Text(health), health == 0 ? "Defeated: rejoins by dealing themself encounter cards" : $"{health} hit points remaining", seat.Number);
            }
    }
    // Node 1 (left): 3 S.H.I.E.L.D. Tech upgrades dealt at random to each player, who may keep 1 (one copy of each for the group).
    static void ShieldTechChoices(Catalog catalog, CampaignRun run, IEnumerable<CampaignSeat> seats, Random random)
    {
        var owned = run.Seats.SelectMany(s => s.Added).ToHashSet();
        var pool = ShieldTech.Codes.Where(c => !owned.Contains(c)).OrderBy(_ => random.Next()).ToList();
        foreach (var seat in seats)
        {
            var dealt = pool.Take(3).ToList(); pool = [.. pool.Skip(3), .. dealt];
            run.Choices.Add(new() { Key = "shield", Seat = seat.Number, Label = "S.H.I.E.L.D. Tech: keep one of three upgrades for the rest of the campaign", Optional = true, DistinctAcrossSeats = true,
                Options = [.. dealt.Select(c => new CampaignChoiceOption(c, catalog.Definitions[c].Name, [c]))] });
        }
    }
    // Nodes 1, 13 and 21 (right): one Osborn Tech attachment at random, recorded.
    static void Osborn(Catalog catalog, CampaignRun run, CampaignResult result, Random random)
    {
        var recorded = Motives.List(run, "osborn"); var open = Motives.OsbornTech.Except(recorded).ToList();
        if (open.Count == 0) return;
        recorded.Add(open[random.Next(open.Count)]);
        CampaignPlay.Log(run, result, "osborn", string.Join(",", recorded), string.Join("|", recorded.Select(c => catalog.Definitions[c].Name)));
    }
    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        var code = choice.Decision!;
        switch (choice.Key)
        {
            case "shield":
                CampaignPlay.AddCard(run, result, choice.Seat, code);
                CampaignPlay.Log(run, result, "shield", code, catalog.Definitions[code].Name, choice.Seat);
                break;
            case "aspect":
                for (var i = 0; i < catalog.Definitions[code].DeckLimit; i++) CampaignPlay.AddCard(run, result, choice.Seat, code);
                CampaignPlay.Log(run, result, "aspect", code, catalog.Definitions[code].Name, choice.Seat);
                break;
            case "planning":
                CampaignPlay.Log(run, result, "planning", code, catalog.Definitions[code].Name, choice.Seat);
                break;
        }
    }
}

// The campaign's steps in the chapter game.
[CampaignRules(Motives.Id)]
internal sealed class SinisterMotivesGame : CampaignGame
{
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        CampaignSetup? Of(int p) => p == 0 ? campaign : s.Setup.Seats?.ElementAtOrDefault(p - 1)?.Campaign;
        foreach (var step in campaign.Steps ?? [])
        {
            var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
            switch (kind)
            {
                case "venom": MadTitanCampaign.PutAllyIntoPlay(e, s, MadTitanCampaign.Create(s, Outcry.VenomAlly, s.Players[s.FirstPlayer].Id), s.FirstPlayer); break;
                case "outcry": Outcry.Enter(e, s); break;
                case "light":
                    if (s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == Motives.Light) is { } light)
                    { s.Cards[light].Counters["threat"] = s.Cards[light].Counters.GetValueOrDefault("threat") + int.Parse(value, CultureInfo.InvariantCulture); Emit(s, "Campaign", $"Waking Nightmare: {value} threat on Light at the End.", light); }
                    break;
                case "boost": Illusions.EachPlayer(e, s, () => VenomScenario.Place(e, s, 1, s.MainScheme.CardId)); break;
                case "illusions": Illusions.EachPlayer(e, s, () => Illusions.ShuffleIn(e, s, 2, s.MainScheme.CardId)); break;
                // Expert Sandman: 2 more sand counters on City Streets, then Surging Sands.
                case "sand": if (Sands.CityStreets(s) is not null) { Sands.Place(e, s, 2, s.MainScheme.CardId); Sands.Surge(e, s, s.MainScheme.CardId); } break;
                case "threat-each":
                    foreach (var main in GameEngine.MainSchemes(s)) main.Threat++;
                    Emit(s, "Campaign", "Expert campaign: 1 threat on each main scheme."); break;
                case "deal": for (var p = 0; p < s.Players.Count; p++) AsPlayer(s, p, () => e.DealEncounter(s)); Emit(s, "Campaign", "Reputation: each player is dealt a facedown encounter card."); break;
            }
        }
        // Each player's steps: prohibited cards out of the deck, the Enhanced side, Planning Ahead, Helicarrier, Symbiote Suit.
        for (var p = 0; p < s.Players.Count; p++)
            AsPlayer(s, p, () =>
            {
                foreach (var step in Of(p)?.Steps ?? [])
                {
                    var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
                    switch (kind)
                    {
                        case "prohibited":
                            foreach (var card in s.Zones[Zone.PlayerDeck].Where(c => s.Cards[c].DefinitionId is Outcry.VenomAlly or Motives.Suit).ToList()) Move(s, card, Zone.Removed);
                            break;
                        case "enhanced":
                            foreach (var tech in s.Zones[Zone.Upgrades].Where(c => ShieldTech.Codes.Contains(s.Cards[c].DefinitionId)).ToList())
                            { s.Cards[tech] = s.Cards[tech] with { DefinitionId = s.Cards[tech].DefinitionId[..^1] + "b" }; Emit(s, "Campaign", $"{e.Definition(s, tech).Name} flips to its Enhanced side.", tech); }
                            break;
                        case "planning":
                            if (s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == value || e.Definition(s, c).Name == e.Catalog.Definitions[value].Name) is { } planned)
                            { Move(s, planned, Zone.Hand); Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Campaign", $"Planning Ahead: {e.Definition(s, planned).Name} to hand.", planned); }
                            break;
                        case "helicarrier": if (!s.Zones[Zone.Supports].Any(c => s.Cards[c].DefinitionId == Motives.Helicarrier)) { var heli = MadTitanCampaign.Give(e, s, Motives.Helicarrier, Zone.Supports); s.Cards[heli].Ready = true; e.EntersPlay(s, heli); } break;
                        case "suit": MadTitanCampaign.Give(e, s, Motives.Suit, Zone.Upgrades); break;
                    }
                }
            });
    }
    // After the mulligans: the extra mulligan, expert heals, then the scenario's steps that ask something (the minions engaged
    // at setup, the side scheme revealed).
    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        var source = s.MainScheme.CardId;
        CampaignSetup? Of(int p) => p == 0 ? campaign : s.Setup.Seats?.ElementAtOrDefault(p - 1)?.Campaign;
        var order = GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).ToList();
        foreach (var p in order)
            foreach (var step in (Of(p)?.Steps ?? []).Where(x => x is "mulligan" or "heal" or "rejoin"))
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: step))) yield return effect;
        var steps = campaign.Steps ?? [];
        if (steps.Contains("minions"))
            foreach (var p in order) foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: "minion"))) yield return effect;
        if (steps.Contains("side-scheme"))
            foreach (var effect in GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.CampaignStep, source, Detail: "side-scheme"))) yield return effect;
    }
    public override void Step(GameEngine e, GameState s, Effect effect)
    {
        var source = effect.SourceId; var chapter = s.Setup.Campaign?.Chapter ?? 1;
        switch (effect.Detail)
        {
            // Node 5 (left): one additional mulligan; the cards chosen are shuffled back once the player is done.
            case "mulligan":
                e.Pause(s, source, "Reputation: take an additional mulligan?", [("yes", "Take an additional mulligan", [new(EffectKind.CampaignStep, source, Detail: "mulligan-pick", Cards: [])]), ("no", "Keep this hand", [])]);
                break;
            case "mulligan-pick":
                var chosen = effect.Cards ?? [];
                var options = s.Zones[Zone.Hand].Where(c => !chosen.Contains(c)).Select(c => (c, $"Replace {e.Definition(s, c).Name}", new List<Effect> { new(EffectKind.CampaignStep, source, Detail: "mulligan-pick", Cards: [.. chosen, c]) })).ToList();
                options.Insert(0, ("done", chosen.Count == 0 ? "Replace nothing" : $"Done ({chosen.Count} replaced)", [new(EffectKind.CampaignStep, source, Detail: "mulligan-done", Cards: chosen)]));
                e.Pause(s, source, "Additional mulligan: choose the cards to replace.", options);
                break;
            case "mulligan-done":
                var replaced = (effect.Cards ?? []).Where(c => s.Zones[Zone.Hand].Contains(c)).ToList();
                foreach (var card in replaced) Move(s, card, Zone.PlayerDiscard);
                e.DrawCards(s, replaced.Count);
                Emit(s, "Campaign", $"Additional mulligan: {replaced.Count} card(s) replaced.");
                break;
            // Expert: deal yourself facedown encounter cards to heal to your printed hit points (rejoining: required).
            case "heal" or "rejoin":
                var cards = Motives.HealCards(chapter);
                var heal = new List<(string, string, List<Effect>)> { ("heal", $"Deal yourself {cards} facedown encounter card(s) and heal to full", [new(EffectKind.CampaignStep, source, Amount: cards, Detail: "healed")]) };
                if (effect.Detail == "heal") heal.Add(("keep", $"Keep {s.Player.Health} hit points", []));
                e.Pause(s, source, effect.Detail == "heal" ? "Expert campaign: heal your identity to full?" : "Expert campaign: rejoin your teammates at full hit points.", heal);
                break;
            case "healed":
                for (var i = 0; i < effect.Amount; i++) e.DealEncounter(s);
                s.Player.Health = s.Player.MaxHealth;
                Emit(s, "Campaign", $"{e.DisplayName(s, s.Player.IdentityId)} is dealt {effect.Amount} encounter card(s) and heals to full.");
                break;
            // Node 9 (right): search the encounter deck and discard pile for a minion and put it into play engaged with you; none
            // found, a facedown encounter card instead.
            case "minion":
                var minions = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c => e.Definition(s, c).Type == "minion").DistinctBy(c => s.Cards[c].DefinitionId).ToList();
                if (minions.Count == 0) { e.DealEncounter(s); Emit(s, "Campaign", "Reputation: no minion found; a facedown encounter card instead."); return; }
                e.Pause(s, source, "Reputation: put a minion from the encounter deck or discard pile into play engaged with you.", minions
                    .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.CampaignStep, source, c, Detail: "minion-in") })).ToList());
                break;
            case "minion-in":
                if (s.Cards[effect.TargetId!].Zone is Zone.EncounterDeck or Zone.EncounterDiscard) { e.PutMinionIntoPlay(s, effect.TargetId!); Shuffle(s, Zone.EncounterDeck, e.Rng); }
                break;
            // Node 17 (right): the first player reveals a scenario-specific side scheme, with 1 more threat per player on it.
            case "side-scheme":
                var sets = e.Catalog.Scenarios[s.Setup.Scenario].EncounterSets.ToHashSet();
                var schemes = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c => e.Definition(s, c).Type == "side_scheme" && sets.Contains(e.Definition(s, c).SetCode)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
                if (schemes.Count == 0) return;
                e.Pause(s, source, "Reputation: reveal a scenario side scheme (1 more threat per player on it).", schemes
                    .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.RevealCard, c), new(EffectKind.CampaignStep, source, c, Detail: "scheme-threat") })).ToList());
                break;
            case "scheme-threat":
                if (s.Zones[Zone.SideSchemes].Contains(effect.TargetId!)) { s.Cards[effect.TargetId!].Counters["threat"] = s.Cards[effect.TargetId!].Counters.GetValueOrDefault("threat") + GameEngine.PlayerCount(s); Shuffle(s, Zone.EncounterDeck, e.Rng); }
                break;
        }
    }
}
