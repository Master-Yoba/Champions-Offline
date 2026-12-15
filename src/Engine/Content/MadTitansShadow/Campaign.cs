using System.Globalization;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow campaign (docs/rules/mad-titans-shadow-rules.md, Campaign mode rules, each scenario's Campaign
// instructions, Expert campaign rules). Chapters: Ebony Maw, Tower Defense, Thanos, Hela, Loki. Campaign log keys: identity
// and hp (each seat); the campaign pool: cosmo, breach (Security Breach), shawarma, swan (Black Swan), shock (System Shock),
// norn (Norn Stone), odin; damaged (Avengers Tower had the Damaged trait), stones (The Infinity Stones 1B was completed).
[CampaignRules(MadTitanCampaign.Id)]
internal sealed class MadTitansShadowCampaign : CampaignRules
{
    static bool Has(CampaignRun run, string key) => run.Log.Any(l => l.Key == key && l.Seat is null && l.Value == "1");
    static string Text(int n) => n.ToString(CultureInfo.InvariantCulture);
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex == 4;

    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter = run.ChapterIndex + 1;
        // "Each player shuffles one copy of Shawarma (System Shock) into their deck."
        var added = new Dictionary<string, int>();
        if (chapter >= 3 && Has(run, "shawarma")) added[MadTitanCampaign.Shawarma] = 1;
        if (chapter >= 4 && Has(run, "shock")) added[MadTitanCampaign.SystemShock] = 1;
        // Expert: the recorded hit points; a player may place an acceleration token on the main scheme to heal to full after
        // the mulligans ("heal"). A player defeated in the last scenario rejoins that way, at full hit points ("rejoin").
        var steps = new List<string>();
        int? hp = null;
        if (run.Expert && chapter > 1 && seat.RemainingHitPoints is { } remaining)
        {
            if (remaining <= 0) steps.Add("rejoin");
            else { hp = remaining; if (remaining < CampaignPlay.PrintedHitPoints(catalog, seat)) steps.Add("heal"); }
        }
        if (seat.Number != 1) return new CampaignSetup(MadTitanCampaign.Id, chapter, AddedCards: added, HitPoints: hp, Steps: steps);
        var encounter = new List<string>();
        var scenarioSteps = new List<string>();
        switch (chapter)
        {
            case 1:
                scenarioSteps.Add("scheme:" + MadTitanCampaign.LandingPad); encounter.Add(MadTitanCampaign.SecurityBreach); break;
            case 2:
                scenarioSteps.Add("scheme:" + MadTitanCampaign.ShawarmaPlace); if (Has(run, "breach")) encounter.Add(MadTitanCampaign.SecurityBreach); break;
            case 3:
                scenarioSteps.Add("scheme:" + MadTitanCampaign.HackComputer);
                if (Has(run, "cosmo")) scenarioSteps.Add("cosmo");
                if (Has(run, "breach")) encounter.Add(MadTitanCampaign.SecurityBreach);
                if (Has(run, "swan")) scenarioSteps.Add("swan");
                if (Has(run, "damaged")) steps.Add("damaged");
                break;
            case 4:
                scenarioSteps.Add("scheme:" + MadTitanCampaign.NornStones); encounter.Add(MadTitanCampaign.SummonedBack);
                if (Has(run, "stones")) scenarioSteps.Add("half");
                break;
            case 5:
                scenarioSteps.Add("scheme:" + MadTitanCampaign.OpenTheDungeons); scenarioSteps.Add("captives"); encounter.Add(MadTitanCampaign.SummonedBack);
                if (Has(run, "stones")) scenarioSteps.Add("half");
                if (Has(run, "norn")) scenarioSteps.Add("norn");
                if (Has(run, "odin")) scenarioSteps.Add("odin");
                break;
        }
        return new CampaignSetup(MadTitanCampaign.Id, chapter, AddedCards: added, EncounterCards: encounter, HitPoints: hp, Steps: [.. scenarioSteps, .. steps]);
    }

    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random) { }

    // The victory instructions. A player defeated in a game their teammates won takes no part in its victory steps; they
    // rejoin by placing an acceleration token (rulebook, Expert campaign rules).
    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter = run.ChapterIndex + 1;
        var display = game.Zones[Zone.VictoryDisplay].Select(c => game.Cards[c].DefinitionId).ToList();
        bool Exists(string code) => game.Cards.Values.Any(c => c.DefinitionId == code);
        // A main scheme's stage 1B completed: the game ended on a later stage.
        var completed = catalog.Scenarios[game.Setup.Scenario].MainSchemeStages.IndexOf(game.Cards[game.MainScheme.CardId].DefinitionId) > 0;
        void Pool(string key, string label) => CampaignPlay.Log(run, result, key, "1", label);
        switch (chapter)
        {
            case 1:
                if (Exists(MadTitanCampaign.Cosmo)) Pool("cosmo", "Added");
                if (completed) Pool("breach", "Added");
                break;
            case 2:
                if (Exists(MadTitanCampaign.BlackSwan)) Pool("shawarma", "Added");
                if (!display.Contains(MadTitanCampaign.BlackSwan)) Pool("swan", "Added");
                if (Tower.Card(game) is { } tower && game.Cards[tower].DefinitionId == Tower.Damaged) Pool("damaged", "Yes");
                break;
            case 3:
                if (!display.Contains(MadTitanCampaign.DefensiveProtocols)) Pool("shock", "Added");
                if (completed) Pool("stones", "Yes");
                break;
            case 4:
                if (Exists(MadTitanCampaign.OdinsArmor)) Pool("norn", "Added");
                if (display.Contains(MadTitanCampaign.OdinsArmor)) Pool("odin", "Added");
                break;
        }
        if (run.Expert && chapter < 5)
            foreach (var (seat, player) in run.Seats.Select((seat, i) => (seat, i)).Where(x => x.i < game.Players.Count))
            {
                var printed = CampaignPlay.PrintedHitPoints(catalog, seat);
                var health = game.Players[player].Eliminated ? 0 : Math.Min(game.Players[player].Health, printed);
                seat.RemainingHitPoints = health;
                CampaignPlay.Log(run, result, "hp", Text(health), health == 0 ? "Defeated: rejoins by placing an acceleration token" : $"{health} hit points remaining", seat.Number);
            }
    }
}

// The campaign's steps in the chapter game.
[CampaignRules(MadTitanCampaign.Id)]
internal sealed class MadTitansShadowGame : CampaignGame
{
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        foreach (var step in campaign.Steps ?? [])
        {
            var (kind, value) = step.Split(':', 2) is [var k, var v] ? (k, v) : (step, "");
            var source = s.MainScheme.CardId;
            switch (kind)
            {
                // The chapter's campaign side scheme is put into play (Hinder: its threat).
                case "scheme": e.PutSideSchemeIntoPlay(s, MadTitanCampaign.Create(s, value)); break;
                case "cosmo": MadTitanCampaign.PutAllyIntoPlay(e, s, MadTitanCampaign.Create(s, MadTitanCampaign.Cosmo), s.FirstPlayer); break;
                case "swan": MadTitanCampaign.PutBlackSwanIntoPlay(e, s, source, setup: true); break;
                // "If The Infinity Stones 1B was completed, each player discards the top half of their deck."
                case "half":
                    for (var p = 0; p < s.Players.Count; p++) AsPlayer(s, p, () => e.DiscardTopOfDeck(s, s.Zones[Zone.PlayerDeck].Count / 2));
                    break;
                case "norn":
                    for (var p = 0; p < s.Players.Count; p++) AsPlayer(s, p, () => MadTitanCampaign.Give(e, s, MadTitanCampaign.NornStone, Zone.Upgrades));
                    Emit(s, "Campaign", "Each player puts a Norn Stone into play on its setup side.");
                    break;
                case "odin": MadTitanCampaign.PutAllyIntoPlay(e, s, MadTitanCampaign.Create(s, MadTitanCampaign.OdinKing), s.FirstPlayer); break;
                // Open the Dungeons' Captive allies wait set aside.
                case "captives": foreach (var code in MadTitanCampaign.Captives) { var id = MadTitanCampaign.Create(s, code); Move(s, id, Zone.SetAside); } break;
            }
        }
    }
    // After the mulligans: each player's expert heal (or rejoining), in player order, then Avengers Tower's damage.
    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        var source = s.MainScheme.CardId;
        CampaignSetup? Of(int p) => p == 0 ? campaign : s.Setup.Seats?.ElementAtOrDefault(p - 1)?.Campaign;
        var order = GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).ToList();
        foreach (var p in order)
            if (Of(p)?.Steps?.FirstOrDefault(x => x is "heal" or "rejoin") is { } heal)
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: heal))) yield return effect;
        if (campaign.Steps?.Contains("damaged") == true)
            foreach (var p in order)
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.CampaignStep, source, Detail: "damaged"))) yield return effect;
    }
    public override void Step(GameEngine e, GameState s, Effect effect)
    {
        var source = effect.SourceId;
        switch (effect.Detail)
        {
            case "heal" or "rejoin":
                var schemes = GameEngine.MainSchemes(s).Select(m => m.CardId).ToList();
                if (effect.Detail == "rejoin" && schemes.Count == 1) { Heal(e, s, schemes[0]); break; }
                var options = schemes.Select(m => (m, "Place an acceleration token on " + e.Definition(s, m).Name + " to heal to full", new List<Effect> { new(EffectKind.CampaignStep, source, m, Detail: "token") })).ToList();
                if (effect.Detail == "heal") options.Add(("keep", $"Keep {s.Player.Health} hit points", []));
                e.Pause(s, source, effect.Detail == "heal" ? "Expert campaign: heal your identity to full by placing an acceleration token on the main scheme?" : "Expert campaign: rejoin by placing an acceleration token on a main scheme.", options);
                break;
            case "token": Heal(e, s, effect.TargetId!); break;
            // "If Avengers Tower had the Damaged trait, deal three damage to each identity."
            case "damaged": e.Prepend(s, new Effect(EffectKind.DamageFriendly, source, s.Player.IdentityId, 3)); break;
        }
    }
    static void Heal(GameEngine e, GameState s, string scheme)
    {
        // One acceleration token on the main scheme; with two main schemes (Tower Defense), on the one chosen.
        if (s.OtherMainScheme is null) e.PlaceAccelerationToken(s);
        else s.Cards[scheme].Counters[GameEngine.SchemeAcceleration] = s.Cards[scheme].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) + 1;
        s.Player.Health = s.Player.MaxHealth;
        Emit(s, "Acceleration", e.DisplayName(s, s.Player.IdentityId) + " places an acceleration token on " + e.Definition(s, scheme).Name + " and heals to full.", scheme);
    }
}
