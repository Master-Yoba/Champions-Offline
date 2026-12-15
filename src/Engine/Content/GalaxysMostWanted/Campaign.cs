using System.Globalization;
using System.Text.RegularExpressions;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// The Galaxy's Most Wanted campaign (docs/rules/galaxys-most-wanted-rules.md, Campaign mode, Units and The Market, each
// scenario's Campaign instructions). Chapters: Brotherhood of Badoon, Infiltrate the Museum, Escape the Museum, Nebula,
// Ronan the Accuser. Campaign log keys: identity, units and market (each seat), collection (each seat's cards left in The
// Collection), artifacts, headhunter (the chapters whose Badoon Headhunter was defeated), stone (the seat whose identity
// held the Power Stone), evasion, supremacy, hp (expert).
internal static partial class GalaxyCampaign
{
    public const string Id = "galaxys-most-wanted";
    public const string Headhunter = "16183", OnTheHunt = "16184", DeadToRights = "16185", Henchman = "16186", FugitiveRecovery = "16187";
    public static readonly string[] Challenges = ["16178", "16179", "16180", "16181", "16182"];
    public static readonly string[] Artifacts = ["16127", "16128", "16129", "16130"];
    public const string YouStandAccused = "16116", PincerManeuver = "16112";
    [GeneratedRegex(@"Unit Cost (\d+)\.")] public static partial Regex UnitCost();
    public static string? Value(CampaignRun run, string key, int? seat = null) => run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat)?.Value;
    public static List<string> Codes(CampaignRun run, string key, int? seat = null) => Value(run, key, seat)?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList() ?? [];
    public static int Marks(CampaignRun run) => Codes(run, "headhunter").Count;
    public static int Number(string? value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
}

[CampaignRules(GalaxyCampaign.Id)]
internal sealed class GalaxysMostWantedCampaign : CampaignRules
{
    static string Name(Catalog c, string code) => c.Definitions[code].Name;
    static string Text(int n) => n.ToString(CultureInfo.InvariantCulture);

    public override IReadOnlyDictionary<string, int> Market(Catalog catalog) =>
        catalog.Definitions.Values.Where(d => d.SetCode == "the_market" && catalog.Supported.Contains(d.Id) && GalaxyCampaign.UnitCost().Match(d.Text) is { Success: true })
            .OrderBy(d => d.Id, StringComparer.Ordinal).ToDictionary(d => d.Id, d => int.Parse(GalaxyCampaign.UnitCost().Match(d.Text).Groups[1].Value, CultureInfo.InvariantCulture));
    // "Expert Campaign Only: each player may subtract 1 unit … to heal" (scenarios 2–5).
    public override bool HealOffered(CampaignRun run) => run.Expert && run.ChapterIndex is >= 1 and <= 4;
    public override bool LocksExpertDecks => true;
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex == 4;

    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex + 1;
        // Expert: the recorded hit points, unless the seat paid to heal or was defeated (it rejoins at printed hit points:
        // rulebook, Elimination and victory; FFG ruling March 2026).
        var hp = run.Expert && chapter > 1 && !seat.HealPaid && seat.RemainingHitPoints is > 0 and var remaining ? remaining : (int?)null;
        var removed = chapter == 3 ? GalaxyCampaign.Codes(run, "collection", seat.Number) : null;
        if (seat.Number != 1) return new CampaignSetup(GalaxyCampaign.Id, chapter, HitPoints: hp, RemovedCopies: removed);
        var marks = GalaxyCampaign.Marks(run);
        var encounter = new List<string> { GalaxyCampaign.Headhunter };
        // The Badoon Headhunter set by marks, as far as each scenario's setup lists it.
        foreach (var (card, needed, from) in new[] { (GalaxyCampaign.OnTheHunt, 1, 2), (GalaxyCampaign.DeadToRights, 2, 3), (GalaxyCampaign.Henchman, 3, 4), (GalaxyCampaign.FugitiveRecovery, 4, 5) })
            if (chapter >= from && marks >= needed) encounter.Add(card);
        var steps = new List<string>();
        var side = run.Expert ? "b" : "a";
        if (chapter < 5 || GalaxyCampaign.Value(run, "supremacy") == "1") steps.Add("scheme:" + GalaxyCampaign.Challenges[chapter - 1] + side);
        if (chapter == 4)
            foreach (var artifact in GalaxyCampaign.Codes(run, "artifacts")) { encounter.Add(artifact); steps.Add("artifact:" + artifact); }
        if (chapter == 5)
        {
            if (GalaxyCampaign.Value(run, "stone") is { } holder) steps.Add("accused:" + holder);
            steps.Add("pincer:" + Text(Math.Max(0, 3 - GalaxyCampaign.Number(GalaxyCampaign.Value(run, "evasion")))));
        }
        if (run.Expert) steps.Add("expert:" + chapter switch { 1 => "engage-minion", 2 => "collection-from-hand", 3 => "reveal-attachment", 4 => "technique", _ => "none" });
        return new CampaignSetup(GalaxyCampaign.Id, chapter, EncounterCards: encounter, MainSchemeThreat: run.Expert && chapter == 5 ? 1 : 0, HitPoints: hp,
            RemovedCopies: removed, Steps: steps);
    }

    // Kree Supremacy is optional (scenario #5 setup): the players decide before the chapter.
    public override IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run)
    {
        if (run.ChapterIndex == 4)
            yield return new CampaignChoice { Key = "supremacy", Seat = 1, Optional = true, Label = "Kree Supremacy revealed",
                Options = [new("reveal", "Reveal Kree Supremacy (" + (run.Expert ? "expert" : "standard") + " side)", [GalaxyCampaign.Challenges[4] + (run.Expert ? "b" : "a")])] };
    }
    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        if (choice.Key == "supremacy") CampaignPlay.Log(run, result, "supremacy", "1", "Yes");
    }

    // The victory instructions. A player defeated in a game their teammates won takes no part in an expert campaign's
    // victory steps (rulebook, Elimination and victory): no units, and they rejoin at printed hit points.
    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter = run.ChapterIndex + 1;
        var seats = run.Seats.Select((seat, i) => (Seat: seat, Player: i < game.Players.Count ? i : -1)).Where(x => x.Player >= 0).ToList();
        var display = game.Zones[Zone.VictoryDisplay].Select(c => game.Cards[c].DefinitionId).ToList();
        var victory = Math.Min(3, display.Sum(c => catalog.Definitions[c].Rules.Get(Keyword.Victory)?.Value ?? 0));
        var stage1B = catalog.Scenarios[game.Setup.Scenario].MainSchemeStages.IndexOf(game.Cards[game.MainScheme.CardId].DefinitionId) == 0;
        var artifacts = display.Where(c => GalaxyCampaign.Artifacts.Contains(c)).Distinct().Order(StringComparer.Ordinal).ToList();
        var bonus = chapter switch
        {
            1 => (game.Zones[Zone.Minions].Count == 0 ? 1 : 0) + (stage1B ? 1 : 0),
            2 => (game.Zones[Zone.Collection].Count <= 1 ? 1 : 0) + (game.MainScheme.Threat == 0 ? 1 : 0),
            3 => artifacts.Count / 2,
            4 => (Evasion.Count(game) <= 1 ? 1 : 0) + (stage1B ? 1 : 0),
            _ => 0,
        };
        if (chapter < 5)
            foreach (var (seat, player) in seats)
            {
                if (run.Expert && game.Players[player].Eliminated) continue;
                seat.Units += 1 + victory + bonus;
                CampaignPlay.LogMarket(catalog, Market(catalog), run, result, seat);
            }
        if (chapter == 2)
            foreach (var (seat, player) in seats)
            {
                var owner = game.Players[player].Id;
                var held = game.Zones[Zone.Collection].Where(c => game.Cards[c].OwnerId == owner).Select(c => game.Cards[c].DefinitionId).Order(StringComparer.Ordinal).ToList();
                CampaignPlay.Log(run, result, "collection", string.Join(",", held), held.Count == 0 ? "None" : string.Join("|", held.Select(c => Name(catalog, c))), seat.Number);
            }
        if (chapter == 3) CampaignPlay.Log(run, result, "artifacts", string.Join(",", artifacts), artifacts.Count == 0 ? "None" : string.Join("|", artifacts.Select(c => Name(catalog, c))));
        if (chapter < 5 && display.Contains(GalaxyCampaign.Headhunter))
        {
            var marked = GalaxyCampaign.Codes(run, "headhunter").Append(Text(chapter)).Distinct().ToList();
            CampaignPlay.Log(run, result, "headhunter", string.Join(",", marked), string.Join(", ", marked.Select(n => "Scenario #" + n)));
        }
        if (chapter == 4)
        {
            var holder = seats.FirstOrDefault(x => PowerStone.HeldBy(game, game.Players[x.Player].IdentityId));
            if (holder.Seat is not null) CampaignPlay.Log(run, result, "stone", Text(holder.Seat.Number), catalog.Definitions[catalog.Identities[holder.Seat.Identity!].HeroFace].Name);
            var evasion = Evasion.Count(game);
            CampaignPlay.Log(run, result, "evasion", Text(evasion), Text(evasion));
        }
        if (run.Expert && chapter < 5)
            foreach (var (seat, player) in seats)
            {
                var printed = CampaignPlay.PrintedHitPoints(catalog, seat);
                var health = game.Players[player].Eliminated ? 0 : Math.Min(game.Players[player].Health, printed);
                seat.RemainingHitPoints = health;
                CampaignPlay.Log(run, result, "hp", Text(health), health == 0 ? "Defeated: rejoins at printed hit points" : $"{health} hit points remaining", seat.Number);
            }
    }
}

// The campaign's steps in the chapter game.
[CampaignRules(GalaxyCampaign.Id)]
internal sealed class GalaxysMostWantedGame : CampaignGame
{
    static string? Find(GameState s, string code, params Zone[] zones) => zones.SelectMany(z => s.Zones[z]).FirstOrDefault(c => s.Cards[c].DefinitionId == code);
    static string Create(GameState s, string code)
    {
        var id = NextId(s); s.Cards[id] = new(id, code, "encounter", Zone.Removed); s.Zones[Zone.Removed].Add(id); return id;
    }
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        foreach (var step in campaign.Steps ?? [])
        {
            var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
            switch (kind)
            {
                // A Campaign – Challenge side scheme revealed at setup (Hinder: its threat).
                case "scheme":
                    e.PutSideSchemeIntoPlay(s, Create(s, value));
                    break;
                // A Galactic Artifacts side scheme shuffled into Nebula's encounter deck, with its setup effect.
                case "artifact":
                    var source = Find(s, value, Zone.EncounterDeck) ?? s.MainScheme.CardId;
                    switch (value)
                    {
                        case "16127": Evasion.Add(s, 1, source); break;
                        case "16128": GameEngine.AsFirstPlayer(s, source, () => e.DealEncounter(s)); Emit(s, "Campaign", "Magical Teapot: the first player is dealt a facedown encounter card.", source); break;
                        case "16129": e.GiveFacedownBoost(s); Emit(s, "Campaign", "Philosopher's Stone: Nebula gets a facedown boost card.", source); break;
                        case "16130": s.Villain.Status.Tough = 1; Emit(s, "Campaign", "Crystal Ball: Nebula gets a tough status card.", source); break;
                    }
                    break;
                // The Power Stone's holder in Nebula's scenario is dealt "You Stand Accused!".
                case "accused":
                    var player = GalaxyCampaign.Number(value) - 1;
                    if (player >= 0 && player < s.Players.Count && Find(s, GalaxyCampaign.YouStandAccused, Zone.EncounterDeck, Zone.EncounterDiscard) is { } accused)
                    {
                        AsPlayer(s, player, () => Move(s, accused, Zone.DealtEncounter));
                        s.Cards[accused].AssignedTo = s.Players[player].Id;
                        Emit(s, "Campaign", "\"You Stand Accused!\" is dealt to " + e.DisplayName(s, s.Players[player].IdentityId) + " (Power Stone control).", accused);
                    }
                    break;
                // Pincer Maneuver revealed with 3 minus the recorded evasion counters as additional threat.
                case "pincer":
                    if (Find(s, GalaxyCampaign.PincerManeuver, Zone.EncounterDeck, Zone.EncounterDiscard) is { } pincer)
                    {
                        e.PutSideSchemeIntoPlay(s, pincer);
                        var extra = GalaxyCampaign.Number(value);
                        if (extra > 0) { s.Cards[pincer].Counters["threat"] += extra; Emit(s, "Campaign", $"Pincer Maneuver: {extra} additional threat.", pincer, amount: extra); }
                    }
                    break;
            }
        }
        if (campaign.EncounterCards is { Count: > 0 }) Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
    // Expert Campaign Only steps that ask the players something or can start an attack: after the mulligans.
    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        if (campaign.Steps?.FirstOrDefault(x => x.StartsWith("expert:", StringComparison.Ordinal)) is not { } expert) yield break;
        var step = expert["expert:".Length..];
        if (step == "technique") { yield return new(EffectKind.CampaignStep, s.MainScheme.CardId, Detail: step); yield break; }
        if (step == "none") yield break;
        foreach (var p in GameEngine.PlayerOrder(s).Where(p => !p.Eliminated).Select(p => s.Players.IndexOf(p)).ToList())
            foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, s.MainScheme.CardId, Detail: step))) yield return effect;
    }
    public override void Step(GameEngine e, GameState s, Effect effect)
    {
        var source = effect.SourceId;
        switch (effect.Detail)
        {
            case "engage-minion":
                if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
                break;
            case "collection-from-hand":
                if (s.Zones[Zone.Hand].Count > 0)
                    e.Pause(s, source, "Expert campaign: choose 1 card from your hand to put into The Collection.",
                        s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.CampaignStep, source, c, Detail: "collect") })).ToList());
                break;
            case "collect":
                if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) e.PutIntoCollection(s, effect.TargetId!);
                break;
            case "reveal-attachment":
                if (e.DiscardUntil(s, d => d.Type == "attachment") is { } attachment) e.Prepend(s, new Effect(EffectKind.RevealCard, attachment));
                break;
            case "technique":
                if (e.DiscardUntil(s, d => d.Type == "attachment" && d.Traits.Contains("Technique")) is { } technique) e.AttachEncounterCard(s, technique, s.Villain.CardId);
                break;
        }
    }
}
