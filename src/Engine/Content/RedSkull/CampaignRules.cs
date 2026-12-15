namespace MarvelChampions.Local.Engine.Content.RedSkull;

// The Rise of Red Skull campaign (docs/rules/rise-of-red-skull-rules.md, Campaign Instructions). Chapters: Crossbones,
// Absorbing Man, Taskmaster, Zola, Red Skull. The campaign log keys: identity, experimental (Experimental attachments
// that entered Crossbones' game), delay, rescued, engaged, prison, hp (expert) and added.
[CampaignRules("rise-of-red-skull")]
internal sealed class RiseOfRedSkullCampaign : CampaignRules
{
    static readonly string[] Tech = ["04155", "04156", "04157", "04158"];
    static readonly string[] Basic = ["04159a", "04160a", "04161a", "04162a"];
    static readonly string[] Obligations = ["04163", "04164", "04165", "04166"];
    const string HydraPrison = "04122", ExperimentalSet = "exper_weapon", Captive = "Captive";
    static string Name(Catalog c, string code) => c.Definitions[code].Name;
    static List<string> Codes(CampaignRun run, string key, int? seat = null) => run.Log.FirstOrDefault(l => l.Key == key && (seat is null || l.Seat == seat))?.Value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() ?? [];
    static bool Taken(CampaignRun run, string code) => run.Seats.Any(s => s.Added.Contains(code));

    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex + 1;
        var later = chapter > 1;
        var delay = int.TryParse(run.Log.FirstOrDefault(l => l.Key == "delay")?.Value, out var d) ? d : 0;
        return new CampaignSetup("rise-of-red-skull", chapter,
            EncounterCards: later ? Codes(run, "experimental") : null,
            MainSchemeThreat: chapter == 5 ? delay : 0,
            HitPoints: run.Expert && later ? seat.RemainingHitPoints : null,
            DealEncounter: run.Expert && chapter == 5 && run.Log.Any(l => l.Key == "engaged" && l.Seat == seat.Number));
    }

    // The victory instructions. "Each player" steps are each seat's, read from that player in the game (M1.6: seat N is
    // player N); a player defeated in a game their teammates won takes no part in them (rulebook, Persistent damage).
    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter = run.ChapterIndex + 1;
        var seats = run.Seats.Select((seat, i) => (Seat: seat, Player: i < game.Players.Count ? i : -1)).Where(x => x.Player >= 0).ToList();
        T As<T>(int player, Func<T> read) => Operations.AsPlayer(game, player, read);
        foreach (var (seat, player) in seats)
        {
            var id = game.Players[player].Id;
            // A TECH upgrade used this scenario (discarded by its own ability) leaves the campaign log.
            foreach (var used in game.Events.Where(e => e.Kind == CampaignLog.Remove && e.SourceId is not null && game.Cards[e.SourceId].OwnerId == id).Select(e => game.Cards[e.SourceId!].DefinitionId).Distinct())
                if (seat.Added.Contains(used))
                {
                    CampaignPlay.RemoveCard(run, result, seat.Number, used);
                    var removed = Codes(run, "removed", seat.Number).Append(used).ToList();
                    CampaignPlay.Log(run, result, "removed", string.Join(",", removed), string.Join("|", removed.Select(c => Name(catalog, c))), seat.Number);
                }
        }
        var playing = seats.Where(x => !game.Players[x.Player].Eliminated).ToList();
        switch (chapter)
        {
            case 1:
                foreach (var (seat, _) in playing) run.Choices.Add(Choice(catalog, run, "tech", seat.Number, "TECH upgrade chosen", Tech, optional: false));
                var entered = game.Cards.Values.Where(c => catalog.Definitions[c.DefinitionId].SetCode == ExperimentalSet && c.Pile is null).Select(c => c.DefinitionId).Distinct().Order().ToList();
                CampaignPlay.Log(run, result, "experimental", string.Join(",", entered), entered.Count == 0 ? "None" : string.Join("|", entered.Select(c => Name(catalog, c))));
                break;
            case 2:
                var delay = game.Cards[game.MainScheme.CardId].Counters.GetValueOrDefault("delay");
                CampaignPlay.Log(run, result, "delay", delay.ToString(System.Globalization.CultureInfo.InvariantCulture), delay.ToString(System.Globalization.CultureInfo.InvariantCulture));
                var basics = Basic.Where(c => !Taken(run, c)).ToArray();
                if (basics.Length > 0) foreach (var (seat, _) in playing) run.Choices.Add(Choice(catalog, run, "condition", seat.Number, "Condition upgrade chosen", basics, optional: true));
                break;
            case 3:
                foreach (var (seat, player) in playing)
                {
                    var id = game.Players[player].Id;
                    var rescued = game.Cards.Values.Where(c => c.OwnerId == id && catalog.Definitions[c.DefinitionId].Traits.Contains(Captive) && catalog.Definitions[c.DefinitionId].Type == "ally").Select(c => c.DefinitionId).Distinct().Order().ToList();
                    foreach (var ally in rescued) CampaignPlay.AddCard(run, result, seat.Number, ally);
                    CampaignPlay.Log(run, result, "rescued", string.Join(",", rescued), rescued.Count == 0 ? "None" : string.Join("|", rescued.Select(c => Name(catalog, c))), seat.Number);
                }
                break;
            case 4:
                foreach (var (seat, player) in playing)
                    if (game.Zones[Zone.Minions].Any(m => GameEngine.EngagedPlayer(game, m) == game.Players[player])) CampaignPlay.Log(run, result, "engaged", "1", "1", seat.Number);
                var prison = game.Zones[Zone.SideSchemes].FirstOrDefault(c => game.Cards[c].DefinitionId == HydraPrison);
                if (prison is not null)
                    foreach (var (seat, player) in playing)
                    {
                        // Each player's hero-specific ally held beneath Hydra Prison leaves their deck.
                        var id = game.Players[player].Id;
                        var held = game.Zones[Zone.Captured].Where(c => game.Cards[c].AttachedTo == prison && game.Cards[c].OwnerId == id).Select(c => game.Cards[c].DefinitionId).Distinct().ToList();
                        foreach (var ally in held) CampaignPlay.BanCard(run, result, seat.Number, ally);
                        CampaignPlay.Log(run, result, "prison", string.Join(",", held), held.Count == 0 ? "None" : string.Join("|", held.Select(c => Name(catalog, c))), seat.Number);
                    }
                // "May replace" its Basic side: the Improved side keeps everything and adds a draw, so it is applied
                // at once, as live does.
                else
                    foreach (var (seat, player) in playing)
                        if (game.Players[player].Form == Form.Hero && seat.Added.FirstOrDefault(Basic.Contains) is { } basic) Improve(catalog, run, result, seat, basic);
                break;
        }
        if (run.Expert)
            foreach (var (seat, player) in seats)
            {
                // A defeated player rejoins only by healing with an obligation (required before the next chapter).
                var health = game.Players[player].Eliminated ? 0 : Math.Min(game.Players[player].Health, As(player, () => game.Player.MaxHealth));
                seat.RemainingHitPoints = health;
                CampaignPlay.Log(run, result, "hp", health.ToString(System.Globalization.CultureInfo.InvariantCulture), health == 0 ? "Defeated: heal with an obligation to rejoin" : $"{health} hit points remaining", seat.Number);
            }
    }
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex == 4;

    // Expert campaign: before a scenario, a player may add a random obligation from their Expert Campaign set to heal
    // their identity to full.
    public override IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run)
    {
        if (!run.Expert) yield break;
        foreach (var seat in run.Seats.Where(s => s.RemainingHitPoints is not null && Obligations.Any(o => !s.Added.Contains(o))))
            yield return new CampaignChoice { Key = "heal", Seat = seat.Number, Optional = seat.RemainingHitPoints > 0, Label = "Healed with an Expert Campaign obligation",
                Options = [new("heal", "Add an obligation and heal", [])] };
    }

    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        var seat = run.Seats.First(s => s.Number == choice.Seat);
        switch (choice.Key)
        {
            // The card chosen is the log entry, as live ("TECH upgrade chosen: Tactical Scanner").
            case "tech": case "condition":
                CampaignPlay.AddCard(run, result, seat.Number, choice.Decision!);
                CampaignPlay.Log(run, result, choice.Key, choice.Decision!, Name(catalog, choice.Decision!), seat.Number);
                break;
            case "improve": // A choice saved by an earlier build; improving is now automatic.
                if (seat.Added.FirstOrDefault(Basic.Contains) is { } basic) Improve(catalog, run, result, seat, basic);
                break;
            case "heal":
                // A random obligation from the seat's own Expert Campaign set (numbered by seat): one of each card.
                var left = Obligations.Where(o => !seat.Added.Contains(o)).ToArray();
                if (left.Length == 0) break;
                var obligation = left[random.Next(left.Length)];
                CampaignPlay.AddCard(run, result, seat.Number, obligation);
                seat.RemainingHitPoints = null;
                CampaignPlay.Log(run, result, "obligation", obligation, Name(catalog, obligation), seat.Number);
                CampaignPlay.Log(run, result, "hp", "full", "Healed to full (obligation added)", seat.Number);
                break;
        }
    }

    static void Improve(Catalog catalog, CampaignRun run, CampaignResult? result, CampaignSeat seat, string basic)
    {
        var improved = basic[..^1] + "b";
        CampaignPlay.RemoveCard(run, result, seat.Number, basic); CampaignPlay.AddCard(run, result, seat.Number, improved);
        CampaignPlay.Log(run, result, "condition", improved, Name(catalog, improved), seat.Number);
    }
    static CampaignChoice Choice(Catalog catalog, CampaignRun run, string key, int seat, string label, IEnumerable<string> codes, bool optional) => new()
    {
        Key = key, Seat = seat, Label = label, DistinctAcrossSeats = true, Optional = optional,
        Options = codes.Where(c => !Taken(run, c)).Select(c => new CampaignChoiceOption(c, Name(catalog, c), [c])).ToList(),
    };
}
