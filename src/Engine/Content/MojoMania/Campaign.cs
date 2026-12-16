using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[CampaignRules("mojomania")]
internal sealed class BroadcastCampaign : CampaignRules
{
    static string? Read(CampaignRun run, string key, int? seat = null) =>
        run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat)?.Value;
    static List<string> Used(CampaignRun run) => [.. (Read(run, "genres") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
    static CampaignChoice GenreChoice(Catalog catalog, CampaignRun run)
    {
        var pool = catalog.ModulePool(catalog.SupportedScenarios["spiral"]);
        var fresh = pool.Except(Used(run)).ToList();
        var count = run.ChapterIndex switch { 0 => 1, 1 => 3, _ => run.Seats.Count + 1 };
        var options = new List<CampaignChoiceOption>();
        for (var mask = 1; mask < 1 << pool.Count; mask++)
        {
            var choice = pool.Where((_, i) => (mask & 1 << i) != 0).ToList();
            if (choice.Count != count || choice.Intersect(fresh).Count() != Math.Min(count, fresh.Count)) continue;
            options.Add(new(string.Join(",", choice), string.Join(", ", choice.Select(m => catalog.SetNames[m])), []));
        }
        return new() { Key = "genres" + run.ChapterIndex, Label = "Choose genres or leave open for a random selection", Options = options, Optional = true };
    }
    public override IEnumerable<CampaignChoice> InitialChoices(Catalog catalog, CampaignRun run) => [GenreChoice(catalog, run)];
    public override IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run)
    {
        yield return GenreChoice(catalog, run);
        if (Read(run, "longshot") == "yes")
            yield return new() { Key = "reveal" + run.ChapterIndex, Label = "Who reveals Longshot instead of shuffling him in?",
                Optional = true, Options = run.Seats.Select(p => new CampaignChoiceOption(p.Number.ToString(), $"Player {p.Number}", ["39071"])).ToList() };
        foreach (var seat in run.Seats)
        {
            if (run.Expert && seat.RemainingHitPoints > 0 && seat.RemainingHitPoints < CampaignPlay.PrintedHitPoints(catalog, seat))
                yield return new() { Key = "heal" + run.ChapterIndex, Seat = seat.Number, Label = "Take one facedown encounter card to heal?",
                    Optional = true, Options = [new("yes", "Restore full health", [])] };
            for (var i = 1; i <= run.ChapterIndex; i++)
            {
                if (Read(run, "record" + i, seat.Number) == null && !run.Choices.Any(c => c.Key == "record" + i && c.Seat == seat.Number)) continue;
                yield return new() { Key = $"skip{run.ChapterIndex}-{i}", Seat = seat.Number,
                    Label = $"Leave chapter {i} reward in the deck instead of paying threat?", Optional = true,
                    Options = [new("yes", "Leave in deck", [])] };
            }
        }
    }
    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        var selected = choice.Options.Single(o => o.Value == choice.Decision);
        int? seat = choice.Key.StartsWith("genres") || choice.Key.StartsWith("reveal") ? null : choice.Seat;
        CampaignPlay.Log(run, result, choice.Key, selected.Value, selected.Label, seat);
    }
    public override List<string> Modules(Catalog catalog, CampaignRun run, ScenarioDefinition scenario, Random random)
    {
        var options = GenreChoice(catalog, run);
        var selected = Read(run, options.Key);
        if (selected == null)
        {
            var option = options.Options[random.Next(options.Options.Count)];
            CampaignPlay.Log(run, null, options.Key, option.Value, option.Label);
            selected = option.Value;
        }
        return [.. selected.Split(','), "longshot"];
    }
    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex;
        var steps = new List<string>();
        for (var i = 1; i <= chapter; i++)
            if (Read(run, $"skip{chapter}-{i}", seat.Number) == null && Read(run, "record" + i, seat.Number) is {} code)
                steps.Add("carry:" + code);
        if (Read(run, "reveal" + chapter) == seat.Number.ToString()) steps.Add("reveal");
        var heal = run.Expert && (seat.RemainingHitPoints == 0 || Read(run, "heal" + chapter, seat.Number) == "yes");
        return new("mojomania", chapter + 1, HitPoints: run.Expert && !heal ? seat.RemainingHitPoints : null,
            DealEncounter: heal, Steps: steps);
    }
    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        if (run.ChapterIndex == 2) return;
        var used = Used(run).Union(game.Setup.Modules.Where(m => m != "longshot")).ToList();
        CampaignPlay.Log(run, result, "genres", string.Join(",", used), string.Join(", ", used.Select(m => catalog.SetNames[m])));
        var present = game.Cards.Values.Any(c => c.DefinitionId == "39071" && c.Zone == Zone.Allies);
        CampaignPlay.Log(run, result, "longshot", present ? "yes" : "no");
        var bonus = run.ChapterIndex == 0 ? game.Cards[Arena.Crowd(game, false)].DefinitionId == "39003a" :
            game.MainScheme.Threat < 10 * game.Players.Count;
        foreach (var seat in run.Seats)
        {
            var player = game.Players[seat.Number - 1];
            if (run.Expert)
            {
                var hp = player.Eliminated ? 0 : Math.Min(player.Health, CampaignPlay.PrintedHitPoints(catalog, seat));
                seat.RemainingHitPoints = hp;
                CampaignPlay.Log(run, result, "hp", hp.ToString(), seat: seat.Number);
            }
            if (player.Eliminated) continue;
            var zones = game.ZonesOf(seat.Number - 1);
            var cards = zones[Zone.Upgrades].Concat(zones[Zone.Supports]).Select(c => game.Cards[c].DefinitionId).Distinct()
                .Where(c => catalog.PrintedCosts.Contains(c) && catalog.Definitions[c].Type is "upgrade" or "support" &&
                    catalog.Definitions[c].Cost <= (bonus ? 3 : 2)).Select(c => new CampaignChoiceOption(c, catalog.Definitions[c].Name, [c])).ToList();
            if (cards.Count > 0) run.Choices.Add(new() { Key = "record" + (run.ChapterIndex + 1), Seat = seat.Number,
                Label = "Record a support or upgrade", Optional = true, Options = cards });
        }
    }
}

[CampaignRules("mojomania")]
internal sealed class BroadcastGame : CampaignGame
{
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        for (var p = 0; p < s.Players.Count; p++)
        {
            var setup = p == 0 ? campaign : s.Setup.Seats![p - 1].Campaign;
            foreach (var step in setup?.Steps ?? [])
            {
                if (step == "reveal")
                {
                    var ally = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "39071");
                    Move(s, ally, Zone.SetAside);
                    continue;
                }
                if (!step.StartsWith("carry:")) continue;
                var code = step[6..];
                var copy = Enumerable.Range(0, s.Players.Count).OrderBy(i => i == p ? 0 : 1)
                    .SelectMany(i => s.ZonesOf(i)[Zone.PlayerDeck]).FirstOrDefault(c => s.Cards[c].DefinitionId == code);
                if (copy == null) continue;
                AsPlayer(s, p, () =>
                {
                    var d = e.Definition(s, copy);
                    Move(s, copy, d.Type == "upgrade" ? Zone.Upgrades : Zone.Supports);
                    e.GiveControl(s, copy, s.Player.Id);
                    e.EntersPlay(s, copy);
                    s.MainScheme.Threat += d.Cost;
                    Emit(s, "Campaign", $"{d.Name} starts in play for {d.Cost} threat.", copy);
                });
            }
        }
    }
    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        for (var p = 0; p < s.Players.Count; p++)
        {
            var setup = p == 0 ? campaign : s.Setup.Seats![p - 1].Campaign;
            if (setup?.Steps?.Contains("reveal") != true) continue;
            var ally = s.Zones[Zone.SetAside].Single(c => s.Cards[c].DefinitionId == "39071");
            return GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.RevealCard, ally));
        }
        return [];
    }
}
