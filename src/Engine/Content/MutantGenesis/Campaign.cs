using System.Globalization;
using MarvelChampions.Local.Engine.Content.MadTitansShadow;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// The Mutant Genesis campaign (docs/rules/mutant-genesis-rules.md: Campaign mode rules, Campaign roles, Expert campaign,
// each scenario's Campaign instructions). Chapters: Sabretooth, Project Wideawake, Master Mold, Mansion Attack, Magneto.
// Campaign log keys: identity, role and roles_used (per seat), hp (expert per seat), fp_encounter, fp_removed, frightened,
// enemy, prisoners, surprise, jubilee, captives, lost_allies; transient per-chapter selections end with "Offer".
internal static class MutantGenesisCampaignMeta
{
    public const string Id = "mutant-genesis";
    public static readonly string[] Roles = ["brawler", "commander", "defender", "peacekeeper"];
    public static string RoleLabel(string role) => role switch
    {
        "brawler" => "Brawler (Aggression / Protection)",
        "commander" => "Commander (Aggression / Leadership)",
        "defender" => "Defender (Justice / Protection)",
        "peacekeeper" => "Peacekeeper (Justice / Leadership)",
        _ => role
    };
    public static string ShortRoleLabel(string role) => role.Length == 0 ? "" : char.ToUpperInvariant(role[0]) + role[1..];
    public static string? Log(CampaignRun run, string key, int? seat = null) =>
        run.Log.FirstOrDefault(l => l.Key == key && (seat is null ? l.Seat is null : l.Seat == seat))?.Value;
    public static List<string> List(CampaignRun run, string key, int? seat = null) =>
        [.. (Log(run, key, seat) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];
    public static bool Has(CampaignRun run, string key) => Log(run, key) == "1";
    public static string Text(int n) => n.ToString(CultureInfo.InvariantCulture);

    public static string ChapterScheme(int chapter) => chapter switch
    {
        1 => MutantGenesisCampaignCards.FrightenedPolice,
        2 => MutantGenesisCampaignCards.EnemyOfMyEnemy,
        3 => MutantGenesisCampaignCards.FindThePrisoners,
        4 => MutantGenesisCampaignCards.SurpriseAttack,
        5 => MutantGenesisCampaignCards.MagnetosFortress,
        _ => ""
    };
    public static string? PreviousSchemeKey(int chapter) => chapter switch
    {
        2 => "frightened",
        3 => "enemy",
        4 => "prisoners",
        5 => "surprise",
        _ => null
    };
}

[CampaignRules(MutantGenesisCampaignMeta.Id)]
internal sealed class MutantGenesisCampaign : CampaignRules
{
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex == 4;

    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex + 1;
        var seatSteps = new List<string>();
        int? hp = null;
        if (run.Expert && chapter > 1 && seat.RemainingHitPoints is { } remaining)
        {
            if (remaining <= 0) seatSteps.Add("rejoin");
            else { hp = remaining; if (remaining < CampaignPlay.PrintedHitPoints(catalog, seat)) seatSteps.Add("heal"); }
        }
        // Chapters 2-5: earn 1 random unused role upgrade if the previous chapter's campaign side scheme was defeated.
        if (chapter > 1 && MutantGenesisCampaignMeta.PreviousSchemeKey(chapter) is { } prevKey && MutantGenesisCampaignMeta.Has(run, prevKey)
            && MutantGenesisCampaignMeta.Log(run, "role", seat.Number) is { } role)
        {
            var used = MutantGenesisCampaignMeta.List(run, "roles_used", seat.Number).ToHashSet();
            var pool = MutantGenesisCampaignCards.RolePool(role).Where(c => !used.Contains(c)).ToList();
            if (pool.Count > 0) seatSteps.Add("role-upgrade:" + pool[random.Next(pool.Count)]);
        }
        // Temporary role-building selections (this chapter only; verified against deck contents by name in Setup).
        foreach (var key in new[] { "roleEventOffer", "roleUpgradeOffer" })
        {
            if (MutantGenesisCampaignMeta.Log(run, key, seat.Number) is { } val
                && val.Split(':', 2) is [var ch, var code] && ch == MutantGenesisCampaignMeta.Text(chapter))
                seatSteps.Add("role-build:" + code);
        }
        // Temporary captive ally assignments (chapters 3-5; this chapter only).
        var lost = MutantGenesisCampaignMeta.List(run, "lost_allies").ToHashSet();
        foreach (var entry in run.Log.Where(l => l.Key.StartsWith("captiveOffer:", StringComparison.Ordinal)))
        {
            var captiveCode = entry.Key["captiveOffer:".Length..];
            if (!lost.Contains(captiveCode) && entry.Value.Split(':', 2) is [var ch, var seatStr]
                && ch == MutantGenesisCampaignMeta.Text(chapter) && int.TryParse(seatStr, out var targetSeat) && targetSeat == seat.Number)
                seatSteps.Add("captive:" + captiveCode);
        }

        if (seat.Number != 1)
            return new CampaignSetup(MutantGenesisCampaignMeta.Id, chapter, HitPoints: hp, Steps: seatSteps);

        var encounter = chapter == 1 ? new List<string>() : MutantGenesisCampaignMeta.List(run, "fp_encounter");
        var removed = MutantGenesisCampaignMeta.List(run, "fp_removed").ToHashSet();
        var encounterSet = encounter.ToHashSet();
        var scenarioSteps = new List<string>();
        foreach (var fp in MutantGenesisCampaignCards.FuturePast.Where(c => !removed.Contains(c) && !encounterSet.Contains(c)))
            scenarioSteps.Add("future-past:" + fp);
        if (chapter >= 3 && MutantGenesisCampaignMeta.Has(run, "jubilee"))
            scenarioSteps.Add("jubilee");
        var scheme = MutantGenesisCampaignMeta.ChapterScheme(chapter);
        if (scheme.Length > 0)
            scenarioSteps.Add((chapter == 3 ? "scheme-after:" : "scheme:") + scheme);

        return new CampaignSetup(MutantGenesisCampaignMeta.Id, chapter, EncounterCards: encounter, HitPoints: hp, Steps: [.. scenarioSteps, .. seatSteps]);
    }

    public override IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run)
    {
        var nextChapter = run.ChapterIndex + 1; // called after ChapterIndex++ for next chapter (2..5)
        foreach (var seat in run.Seats)
        {
            if (MutantGenesisCampaignMeta.Log(run, "role", seat.Number) is not { } role) continue;
            var (firstAspect, secondAspect) = MutantGenesisCampaignCards.RoleAspects(role);
            List<CampaignChoiceOption> AspectOptions(string cardType) =>
                [.. catalog.Supported.Select(c => catalog.Definitions[c])
                    .Where(d => (d.Aspect == firstAspect || d.Aspect == secondAspect) && d.Type == cardType && !d.Rules.Has(Keyword.Linked))
                    .DistinctBy(d => d.Name)
                    .OrderBy(d => d.Name, StringComparer.Ordinal)
                    .Select(d => new CampaignChoiceOption(d.Id, d.Name, [d.Id]))];

            var events = AspectOptions("event");
            if (events.Count > 0)
                yield return new()
                {
                    Key = "role-event",
                    Seat = seat.Number,
                    Label = $"Role-building ({MutantGenesisCampaignMeta.ShortRoleLabel(role)}): optional event to add for this scenario",
                    Optional = true,
                    Options = events
                };
            var upgrades = AspectOptions("upgrade");
            if (upgrades.Count > 0)
                yield return new()
                {
                    Key = "role-upgrade",
                    Seat = seat.Number,
                    Label = $"Role-building ({MutantGenesisCampaignMeta.ShortRoleLabel(role)}): optional upgrade to add for this scenario",
                    Optional = true,
                    Options = upgrades
                };
        }
        if (nextChapter >= 3)
        {
            var lost = MutantGenesisCampaignMeta.List(run, "lost_allies").ToHashSet();
            foreach (var code in MutantGenesisCampaignMeta.List(run, "captives").Where(c => !lost.Contains(c)))
            {
                var name = catalog.Definitions[code].Name;
                yield return new()
                {
                    Key = "captive:" + code,
                    Seat = 1,
                    Label = $"Captive ally: shuffle {name} into a player's deck for this scenario?",
                    Optional = true,
                    Options = [.. run.Seats.Select(s =>
                    {
                        var heroName = s.Identity is not null ? catalog.Definitions[catalog.Identities[s.Identity].HeroFace].Name : $"Player {s.Number}";
                        return new CampaignChoiceOption(MutantGenesisCampaignMeta.Text(s.Number), $"Player {s.Number} ({heroName})", [code]);
                    })]
                };
            }
        }
    }

    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        var chapterText = MutantGenesisCampaignMeta.Text(run.ChapterIndex + 1);
        var val = choice.Decision!;
        if (choice.Key == "role-event")
            UpsertLog(run, "roleEventOffer", $"{chapterText}:{val}", catalog.Definitions[val].Name, choice.Seat);
        else if (choice.Key == "role-upgrade")
            UpsertLog(run, "roleUpgradeOffer", $"{chapterText}:{val}", catalog.Definitions[val].Name, choice.Seat);
        else if (choice.Key.StartsWith("captive:", StringComparison.Ordinal))
        {
            var code = choice.Key["captive:".Length..];
            UpsertLog(run, "captiveOffer:" + code, $"{chapterText}:{val}", $"Player {val}", null);
        }
    }

    static void UpsertLog(CampaignRun run, string key, string value, string label, int? seat)
    {
        run.Log.RemoveAll(l => l.Key == key && l.Seat == seat);
        run.Log.Add(new() { Key = key, Value = value, Label = label, Seat = seat });
    }

    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter = run.ChapterIndex + 1;
        // Clear any transient *Offer selections from the chapter that just finished.
        run.Log.RemoveAll(l => l.Key.EndsWith("Offer", StringComparison.Ordinal) || l.Key.StartsWith("captiveOffer:", StringComparison.Ordinal));

        if (chapter >= 5) return;

        // Record each player's chosen role after chapter 1 (always recorded; role upgrades that entered play leave the campaign pool).
        var seats = run.Seats.Select((seat, i) => (seat, i)).Where(x => x.i < game.Players.Count).ToList();
        if (chapter == 1)
        {
            foreach (var (seat, p) in seats)
            {
                if (game.Counters.TryGetValue($"mg_role_p:{p}", out var rIdx) && rIdx >= 1 && rIdx <= MutantGenesisCampaignMeta.Roles.Length)
                {
                    var role = MutantGenesisCampaignMeta.Roles[rIdx - 1];
                    CampaignPlay.Log(run, result, "role", role, MutantGenesisCampaignMeta.ShortRoleLabel(role), seat.Number);
                }
            }
        }

        // Remove every role upgrade that began the game in play from the campaign pool (used or not).
        foreach (var (seat, p) in seats)
        {
            if (run.Expert && game.Players[p].Eliminated) continue;
            var used = MutantGenesisCampaignMeta.List(run, "roles_used", seat.Number);
            foreach (var kv in game.Counters)
            {
                if (!kv.Key.StartsWith("mg_role_upgrade:", StringComparison.Ordinal) || kv.Value != p + 1) continue;
                var code = kv.Key["mg_role_upgrade:".Length..];
                if (!used.Contains(code)) used.Add(code);
            }
            if (used.Count > 0)
            {
                var ordered = used.Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
                CampaignPlay.Log(run, result, "roles_used", string.Join(",", ordered), string.Join("|", ordered.Select(c => catalog.Definitions[c].Name)), seat.Number);
            }
        }

        // Record defeated campaign side scheme.
        var scheme = MutantGenesisCampaignMeta.ChapterScheme(chapter);
        var schemeKey = MutantGenesisCampaignMeta.PreviousSchemeKey(chapter + 1);
        if (schemeKey is not null && MutantGenesisCampaignCards.WasDefeated(game, scheme))
            CampaignPlay.Log(run, result, schemeKey, "1", "Yes");

        // Future Past cards: victory display leaves campaign permanently; encounter deck / discard / play / dealt stay recorded.
        var fpRemoved = MutantGenesisCampaignMeta.List(run, "fp_removed").ToHashSet();
        var fpEncounter = new HashSet<string>();
        foreach (var card in game.Cards.Values.Where(c => MutantGenesisCampaignCards.FuturePast.Contains(c.DefinitionId)))
        {
            if (card.Zone == Zone.VictoryDisplay) fpRemoved.Add(card.DefinitionId);
            else if (card.Zone != Zone.Removed && card.Pile != MutantGenesisCampaignCards.FuturePastPile)
                fpEncounter.Add(card.DefinitionId);
        }
        fpEncounter.ExceptWith(fpRemoved);
        var fpRemovedList = fpRemoved.OrderBy(c => c, StringComparer.Ordinal).ToList();
        var fpEncounterList = fpEncounter.OrderBy(c => c, StringComparer.Ordinal).ToList();
        CampaignPlay.Log(run, result, "fp_removed", string.Join(",", fpRemovedList),
            fpRemovedList.Count == 0 ? "None" : string.Join("|", fpRemovedList.Select(c => catalog.Definitions[c].Name)));
        CampaignPlay.Log(run, result, "fp_encounter", string.Join(",", fpEncounterList),
            fpEncounterList.Count == 0 ? "None" : string.Join("|", fpEncounterList.Select(c => catalog.Definitions[c].Name)));

        // Jubilee & Captive / lost allies (chapters 2-4).
        if (chapter == 2)
        {
            if (game.Zones[Zone.Allies].Any(c => game.Cards[c].DefinitionId == MutantGenesisCampaignCards.Jubilee))
                CampaignPlay.Log(run, result, "jubilee", "1", "Yes");
            var captives = game.Cards.Values
                .Where(c => MutantGenesisCampaignCards.Captives.Contains(c.DefinitionId) && c.Zone != Zone.SetAside && c.Pile == null)
                .Select(c => c.DefinitionId)
                .Distinct()
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToList();
            CampaignPlay.Log(run, result, "captives", string.Join(",", captives),
                captives.Count == 0 ? "None" : string.Join("|", captives.Select(c => catalog.Definitions[c].Name)));
        }
        else if (chapter is 3 or 4)
        {
            var jubileeInPlay = game.Zones[Zone.Allies].Any(c => game.Cards[c].DefinitionId == MutantGenesisCampaignCards.Jubilee);
            CampaignPlay.Log(run, result, "jubilee", jubileeInPlay ? "1" : "0", jubileeInPlay ? "Yes" : "Removed");
        }

        if (chapter == 3)
        {
            var holders = game.Cards.Values
                .Where(c => c.DefinitionId is MutantGenesisCampaignCards.FindThePrisoners or MutantGenesisCampaignCards.RescueCaptives)
                .Select(c => c.Id)
                .ToHashSet();
            var lostCodes = new List<string>();
            foreach (var cap in game.Zones[Zone.Captured].Select(id => game.Cards[id]).Where(c => c.AttachedTo is { } h && holders.Contains(h)))
            {
                lostCodes.Add(cap.DefinitionId);
                foreach (var (seat, p) in seats)
                    if (game.Players[p].Id == cap.OwnerId)
                        CampaignPlay.BanCard(run, result, seat.Number, cap.DefinitionId);
            }
            var distinctLost = lostCodes.Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
            CampaignPlay.Log(run, result, "lost_allies", string.Join(",", distinctLost),
                distinctLost.Count == 0 ? "None" : string.Join("|", distinctLost.Select(c => catalog.Definitions[c].Name)));
        }

        // Expert campaign persistent hit points (for scenarios #1-#4).
        if (run.Expert)
        {
            foreach (var (seat, p) in seats)
            {
                var printed = CampaignPlay.PrintedHitPoints(catalog, seat);
                var health = game.Players[p].Eliminated ? 0 : Math.Min(game.Players[p].Health, printed);
                seat.RemainingHitPoints = health;
                CampaignPlay.Log(run, result, "hp", MutantGenesisCampaignMeta.Text(health),
                    health == 0 ? "Defeated: rejoins by placing an acceleration token" : $"{health} hit points remaining", seat.Number);
            }
        }
    }
}

[CampaignRules(MutantGenesisCampaignMeta.Id)]
internal sealed class MutantGenesisGame : CampaignGame
{
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        CampaignSetup? Of(int p) => p == 0 ? campaign : s.Setup.Seats?.ElementAtOrDefault(p - 1)?.Campaign;
        var futurePast = new List<string>();
        foreach (var step in campaign.Steps ?? [])
        {
            var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
            switch (kind)
            {
                case "future-past":
                    var fpCard = MadTitanCampaign.Create(s, value);
                    s.Cards[fpCard] = s.Cards[fpCard] with { Pile = MutantGenesisCampaignCards.FuturePastPile };
                    Move(s, fpCard, Zone.SetAside);
                    futurePast.Add(fpCard);
                    break;
                case "scheme":
                    e.PutSideSchemeIntoPlay(s, MadTitanCampaign.Create(s, value));
                    break;
                case "jubilee":
                    MadTitanCampaign.PutAllyIntoPlay(e, s, MadTitanCampaign.Create(s, MutantGenesisCampaignCards.Jubilee), s.FirstPlayer);
                    break;
            }
        }
        if (futurePast.Count > 1)
        {
            // Randomize the set-aside Future Past deck order in Zone.SetAside.
            var others = s.Zones[Zone.SetAside].Where(c => !futurePast.Contains(c)).ToList();
            for (var i = futurePast.Count - 1; i > 0; i--)
            {
                var j = e.Rng.Next(s.Random, i + 1);
                (futurePast[i], futurePast[j]) = (futurePast[j], futurePast[i]);
            }
            s.Zones[Zone.SetAside].Clear();
            s.Zones[Zone.SetAside].AddRange(futurePast);
            s.Zones[Zone.SetAside].AddRange(others);
            Emit(s, "Campaign", $"Future Past deck ({futurePast.Count} card(s)) is shuffled and set aside.");
        }
        else if (futurePast.Count == 1)
        {
            Emit(s, "Campaign", "Future Past deck (1 card) is set aside.");
        }

        // Per-seat setup: random role upgrade into play, temporary role-building cards & captive allies shuffled into deck.
        for (var p = 0; p < s.Players.Count; p++)
        {
            AsPlayer(s, p, () =>
            {
                var shuffled = false;
                foreach (var step in Of(p)?.Steps ?? [])
                {
                    var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
                    switch (kind)
                    {
                        case "role-upgrade":
                            MadTitanCampaign.Give(e, s, value, Zone.Upgrades);
                            s.Counters["mg_role_upgrade:" + value] = p + 1;
                            Emit(s, "Campaign", $"{e.DisplayName(s, s.Player.IdentityId)} puts {e.Catalog.Definitions[value].Name} into play.");
                            break;
                        case "role-build":
                            var name = e.Catalog.Definitions[value].Name;
                            var inDeck = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies])
                                .Any(c => s.Cards[c].OwnerId == s.Player.Id && e.Definition(s, c).Name == name);
                            if (!inDeck)
                            {
                                var added = MadTitanCampaign.Create(s, value, s.Player.Id);
                                Move(s, added, Zone.PlayerDeck);
                                shuffled = true;
                                Emit(s, "Campaign", $"Role-building: {name} shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", added);
                            }
                            break;
                        case "captive":
                            var cap = MadTitanCampaign.Create(s, value, s.Player.Id);
                            Move(s, cap, Zone.PlayerDeck);
                            shuffled = true;
                            Emit(s, "Campaign", $"Captive ally {e.Catalog.Definitions[value].Name} shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", cap);
                            break;
                    }
                }
                if (shuffled) Shuffle(s, Zone.PlayerDeck, e.Rng);
            });
        }
    }

    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        var source = s.MainScheme.CardId;
        CampaignSetup? Of(int p) => p == 0 ? campaign : s.Setup.Seats?.ElementAtOrDefault(p - 1)?.Campaign;
        var order = GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).ToList();

        // Chapter 1: choose distinct roles (puts 1 random role upgrade into play + optional role-building).
        if (campaign.Chapter == 1)
            foreach (var p in order)
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: "role")))
                    yield return effect;

        // Chapters 2-5: expert heal/rejoin (by placing an acceleration token on the main scheme), then Find the Prisoners.
        foreach (var p in order)
            if (Of(p)?.Steps?.FirstOrDefault(x => x is "heal" or "rejoin") is { } heal)
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: heal)))
                    yield return effect;

        if (campaign.Steps?.FirstOrDefault(x => x.StartsWith("scheme-after:", StringComparison.Ordinal)) is { } sa)
            foreach (var effect in GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, new Effect(EffectKind.CampaignStep, source, sa["scheme-after:".Length..], Detail: "scheme-after")))
                yield return effect;
    }

    public override void Step(GameEngine e, GameState s, Effect effect)
    {
        var source = effect.SourceId;
        var detail = effect.Detail ?? "";
        if (detail == "role")
        {
            var available = MutantGenesisCampaignMeta.Roles.Where(r => s.Counters.GetValueOrDefault("mg_role:" + r) == 0).ToList();
            if (available.Count == 0) return;
            e.Pause(s, source, $"{e.DisplayName(s, s.Player.IdentityId)}: choose a campaign role.",
                [.. available.Select(r => (r, MutantGenesisCampaignMeta.RoleLabel(r), new List<Effect> { new(EffectKind.CampaignStep, source, r, Detail: "role-picked") }))]);
            return;
        }
        if (detail == "role-picked" && effect.TargetId is { } role)
        {
            var rIdx = Array.IndexOf(MutantGenesisCampaignMeta.Roles, role);
            if (rIdx < 0) return;
            s.Counters[$"mg_role_p:{s.CurrentPlayer}"] = rIdx + 1;
            s.Counters["mg_role:" + role] = s.CurrentPlayer + 1;
            var pool = MutantGenesisCampaignCards.RolePool(role);
            var upg = pool[e.Rng.Next(s.Random, pool.Count)];
            MadTitanCampaign.Give(e, s, upg, Zone.Upgrades);
            s.Counters["mg_role_upgrade:" + upg] = s.CurrentPlayer + 1;
            Emit(s, "Campaign", $"{e.DisplayName(s, s.Player.IdentityId)} chooses {MutantGenesisCampaignMeta.ShortRoleLabel(role)} and puts {e.Catalog.Definitions[upg].Name} into play.");
            e.Prepend(s,
                new Effect(EffectKind.CampaignStep, source, Detail: "rb-event:" + role),
                new Effect(EffectKind.CampaignStep, source, Detail: "rb-upgrade:" + role));
            return;
        }
        if (detail.StartsWith("rb-event:", StringComparison.Ordinal) || detail.StartsWith("rb-upgrade:", StringComparison.Ordinal))
        {
            var isEvent = detail.StartsWith("rb-event:", StringComparison.Ordinal);
            var r = detail[(isEvent ? "rb-event:" : "rb-upgrade:").Length..];
            var (a, b) = MutantGenesisCampaignCards.RoleAspects(r);
            var type = isEvent ? "event" : "upgrade";
            var deckNames = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies])
                .Where(c => s.Cards[c].OwnerId == s.Player.Id).Select(c => e.Definition(s, c).Name).ToHashSet();
            var candidates = e.Catalog.Supported.Select(c => e.Catalog.Definitions[c])
                .Where(d => (d.Aspect == a || d.Aspect == b) && d.Type == type && !d.Rules.Has(Keyword.Linked) && !deckNames.Contains(d.Name))
                .DistinctBy(d => d.Name)
                .OrderBy(d => d.Name, StringComparer.Ordinal)
                .ToList();
            if (candidates.Count == 0) return;
            var options = new List<(string, string, List<Effect>)> { ("skip", "Skip role-building", []) };
            options.AddRange(candidates.Select(d => (d.Id, d.Name, new List<Effect> { new(EffectKind.CampaignStep, source, d.Id, Detail: "rb-add") })));
            e.Pause(s, source, $"Role-building ({MutantGenesisCampaignMeta.ShortRoleLabel(r)}): add 1 {type} to your deck for this game?", options);
            return;
        }
        if (detail == "rb-add" && effect.TargetId is { } addCode)
        {
            var card = MadTitanCampaign.Create(s, addCode, s.Player.Id);
            Move(s, card, Zone.PlayerDeck);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Campaign", $"Role-building: {e.Catalog.Definitions[addCode].Name} shuffled into {e.DisplayName(s, s.Player.IdentityId)}'s deck.", card);
            return;
        }
        if (detail == "scheme-after" && effect.TargetId is { } schemeCode)
        {
            e.PutSideSchemeIntoPlay(s, MadTitanCampaign.Create(s, schemeCode));
            return;
        }
        if (detail is "heal" or "rejoin")
        {
            var schemes = GameEngine.MainSchemes(s).Select(m => m.CardId).ToList();
            if (detail == "rejoin" && schemes.Count == 1) { HealWithAcceleration(e, s, schemes[0]); return; }
            var options = schemes.Select(m => (m, "Place an acceleration token on " + e.Definition(s, m).Name + " to heal to full",
                new List<Effect> { new(EffectKind.CampaignStep, source, m, Detail: "token") })).ToList();
            if (detail == "heal") options.Add(("keep", $"Keep {s.Player.Health} hit points", []));
            e.Pause(s, source, detail == "heal"
                ? "Expert campaign: place 1 acceleration token on the main scheme to heal your identity to full?"
                : "Expert campaign: rejoin by placing 1 acceleration token on a main scheme.", options);
            return;
        }
        if (detail == "token")
            HealWithAcceleration(e, s, effect.TargetId!);
    }

    static void HealWithAcceleration(GameEngine e, GameState s, string scheme)
    {
        if (s.OtherMainScheme is null) e.PlaceAccelerationToken(s);
        else s.Cards[scheme].Counters[GameEngine.SchemeAcceleration] = s.Cards[scheme].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) + 1;
        s.Player.Health = s.Player.MaxHealth;
        Emit(s, "Acceleration", $"{e.DisplayName(s, s.Player.IdentityId)} places an acceleration token on {e.Definition(s, scheme).Name} and heals to full.", scheme);
    }
}
