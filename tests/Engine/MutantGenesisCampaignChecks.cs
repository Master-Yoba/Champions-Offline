using System.Text.Json;
using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.8: the Mutant Genesis campaign. Rules: docs/rules/mutant-genesis-rules.md (Campaign mode rules, Campaign roles,
// Role-building, Expert campaign, Future Past modular set, and each scenario's Campaign instructions), campaign cards
// (32166–32195, 32088b, 32089–32092).
static class MutantGenesisCampaignChecks
{
    const string
        FrightenedPolice = "32171a", MetroPd = "32171b",
        EnemyOfMyEnemy = "32172a", MagnetoAlly = "32172b",
        FindThePrisoners = "32173a", RescueCaptives = "32173b",
        SurpriseAttack = "32174a", ReactiveDefense = "32174b",
        MagnetosFortress = "32175a", MagnetosPower = "32175b",
        Jubilee = "32088b";

    static readonly string[] FuturePast = ["32166", "32167", "32168", "32169", "32170"];
    static readonly string[] Captives = ["32089", "32090", "32091", "32092"];
    static readonly string[] Brawler = ["32176", "32177", "32178", "32179", "32180"];
    static readonly string[] Commander = ["32181", "32182", "32183", "32184", "32185"];
    static readonly string[] Defender = ["32186", "32187", "32188", "32189", "32190"];
    static readonly string[] Peacekeeper = ["32191", "32192", "32193", "32194", "32195"];

    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        var c = e.Catalog;
        void Test(string name, Action run) => tests.Add(("C14.8 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s, Command cmd) => k.Apply(Fresh(s), cmd);
        GameState Choose(GameState s, string value)
        {
            var d = s.Decision ?? throw new Exception("No pending decision");
            return Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: d.Options.Single(o => o.Value == value).Id));
        }
        GameState Settle(GameState s, Func<GameState, string?>? choose = null, string defender = "none", string? interrupt = null)
        {
            for (var n = 0; n < 400 && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) { s = Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id)); continue; }
                if (s.Decision is { IndirectAmount: not null }) { s = k.AllocateIndirect(Fresh(s)); continue; }
                if (s.Decision is { MinSelections: > 1 } multi && choose is null)
                { s = Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: multi.Id, ChoiceId: string.Join(',', multi.Options.Take(multi.MinSelections).Select(o => o.Id)))); continue; }
                if (s.Decision is { } d) { s = Choose(s, choose?.Invoke(s) ?? d.Options.FirstOrDefault(o => o.Value is "pass" or "skip" or "keep")?.Value ?? d.Options[0].Value); continue; }
                if (s.Activation?.AwaitingDefender == true) { s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id)); continue; }
                if (s.Window is { } w)
                {
                    var pick = interrupt is not null && e.InterruptOptions(s).Contains(interrupt) ? interrupt : null;
                    s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: pick, DecisionId: w.Id));
                    continue;
                }
                return s;
            }
            return s;
        }
        GameState Run(GameState s, Func<GameState, string?>? choose, params Effect[] effects) => RunWith(s, choose, "none", null, effects);
        GameState RunWith(GameState s, Func<GameState, string?>? choose, string defender, string? interrupt, params Effect[] effects)
        {
            s.Queue.InsertRange(0, effects);
            s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []);
            return Settle(Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id)), choose, defender, interrupt);
        }
        GameState Start(string scenario = "rhino", bool hero = true, string identity = "spider-man")
        {
            var s = k.Start(c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == "standard"), 7, hero);
            k.ClearHand(s);
            foreach (var m in GameEngine.MainSchemes(s)) { m.Limit = 100; m.Threat = 5; }
            return s;
        }
        string Put(GameState s, string code, Zone zone, string? owner = null)
        {
            var id = NextId(s);
            s.Cards[id] = new(id, code, owner ?? s.Player.Id, zone);
            s.Zones[zone].Add(id);
            return id;
        }
        string Scheme(GameState s, string code, int threat)
        {
            var id = Put(s, code, Zone.SideSchemes, "encounter");
            s.Cards[id].Counters["threat"] = threat;
            return id;
        }
        GameState MulliganAll(GameState s)
        {
            while (s.Phase == Phase.Mulligan) s = Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            return s;
        }

        var campaign = CampaignPlay.Load(".").Single(x => x.Id == "mutant-genesis");
        var now = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
        CampaignRun NewRun(bool expert = false) => CampaignPlay.Start(c, campaign, 1, "MG Test", expert, 1, expert ? 1 : 0, now);
        GameSetup Launch(CampaignRun run, params CampaignLaunchSeat[] seats) =>
            CampaignPlay.Launch(c, campaign, run, seats.Length > 0 ? seats : [new("shadowcat", "shadowcat-aggression", "aggression", null)], new Random(1));
        string? Logged(CampaignRun run, string key, int? seat = null) => run.Log.FirstOrDefault(l => l.Key == key && l.Seat == seat)?.Value;
        GameState Finish(GameSetup setup, bool won, Action<GameState>? stage = null)
        {
            var s = e.Create("mg-chapter", 11, setup: setup);
            stage?.Invoke(s);
            s.Phase = Phase.GameOver;
            s.Result = won ? "Victory" : "Defeat";
            s.Queue.Clear();
            return s;
        }

        Test("C15.6 Cyclops and Phoenix retain roles and reset Phoenix Force between chapters", () =>
        {
            var run = NewRun();
            CampaignLaunchSeat[] pair = [new("cyclops", "cyclops-leadership", "leadership", null), new("phoenix", "phoenix-justice", "justice", null)];
            var game = MulliganAll(e.Create("mg-pair", 5, setup: Launch(run, pair)));
            foreach (var choice in new[] { "brawler", "skip", "skip", "commander", "skip", "skip" })
                game = Choose(game, choice);
            CardInstance Force(GameState state) => state.ZonesOf(1)[Zone.Upgrades].Select(id => state.Cards[id]).Single(card => card.DefinitionId == "34002a");
            Force(game).Counters["power"] = 1;
            game.Phase = Phase.GameOver;
            game.Result = "Victory";
            game.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, game, now);
            run = JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
            Check(run.ChapterIndex == 1 && Logged(run, "role", 1) == "brawler" && Logged(run, "role", 2) == "commander", "Roles restored after victory");
            var next = Launch(run, pair);
            var second = MulliganAll(e.Create("mg-pair-next", 5, setup: next));
            second = Settle(second, st => st.Decision!.Options[0].Value);
            Check(Force(second).Counters["power"] == 4, "Fresh Phoenix Force");
            CampaignPlay.Record(c, campaign, run, Finish(next, false), now);
            Check(run.ChapterIndex == 1, "Defeat permits a retry");
        });

        Test("campaign structure: 5 chapters in order, all campaign cards supported, prologues and instructions present", () =>
        {
            Check(campaign.Chapters.Select(x => x.Id).SequenceEqual(["sabretooth", "project-wideawake", "master-mold", "mansion-attack", "magneto"]), "Chapter IDs in order");
            Check(campaign.Chapters.Select(x => x.Scenario).SequenceEqual(["sabretooth", "project-wideawake", "master-mold", "mansion-attack", "magneto"]), "Scenarios in order");
            var supportedCampaignCards = new[] { FrightenedPolice, MetroPd, EnemyOfMyEnemy, MagnetoAlly, FindThePrisoners, RescueCaptives, SurpriseAttack, ReactiveDefense, MagnetosFortress, MagnetosPower }
                .Concat(FuturePast).Concat(Brawler).Concat(Commander).Concat(Defender).Concat(Peacekeeper).ToArray();
            var missing = supportedCampaignCards.Where(code => !c.Supported.Contains(code)).ToList();
            Check(missing.Count == 0, "All campaign cards supported; missing: " + string.Join(", ", missing));
            var scenarioCampaignAllies = new[] { Jubilee }.Concat(Captives).ToArray();
            Check(scenarioCampaignAllies.All(c.Definitions.ContainsKey), "Jubilee (32088b) and Captives (32089-32092) defined in catalog");
            Check(campaign.Chapters.All(x => x.Prologue.Length > 100 && x.SetupInstructions.Count > 0 && x.VictoryInstructions.Count > 0), "Every chapter has prologue, setup instructions, and victory instructions");
        });

        Test("chapter 1 setup, Future Past set aside, role selection, role-building exclusions, and 2-player distinct roles", () =>
        {
            var run = NewRun();
            var setup = Launch(run);
            var s = e.Create("mg-ch1", 5, setup: setup);
            Check(s.Zones[Zone.SideSchemes].Any(id => s.Cards[id].DefinitionId == FrightenedPolice), "Chapter 1 reveals 32171a Frightened Police");
            var fp = s.Zones[Zone.SetAside].Where(id => s.Cards[id].Pile == "future_past").Select(id => s.Cards[id].DefinitionId).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Check(fp.SequenceEqual(FuturePast), "All 5 Future Past cards set aside in pile future_past: " + string.Join(",", fp));

            // Mulligan and AfterMulligan role selection + role-building.
            s = MulliganAll(s);
            Check(s.Decision is not null && s.Decision.Options.Select(o => o.Value).SequenceEqual(["brawler", "commander", "defender", "peacekeeper"]), "All 4 roles offered");
            s = Choose(s, "brawler");
            var upg = s.Zones[Zone.Upgrades].SingleOrDefault(id => Brawler.Contains(s.Cards[id].DefinitionId));
            Check(upg is not null, "1 random Brawler upgrade (32176-32180) put into Zone.Upgrades");

            // Role-building event: Toe to Toe (32046) is already in shadowcat-aggression deck, so excluded!
            Check(s.Decision is not null && s.Decision.Options.Any(o => o.Value == "skip"), "Role-building event prompt offered");
            Check(!s.Decision!.Options.Any(o => o.Value == "32046"), "Event already in deck by name (Toe to Toe) excluded");
            Check(s.Decision.Options.Any(o => o.Value == "01053"), "Aggression event not in deck (Relentless Assault) offered");
            s = Choose(s, "01053");
            Check(s.Zones[Zone.PlayerDeck].Any(id => s.Cards[id].DefinitionId == "01053"), "Role-building event shuffled into Zone.PlayerDeck");

            // Role-building upgrade: Attack Training (32043) is already in deck, so excluded!
            Check(s.Decision is not null && !s.Decision.Options.Any(o => o.Value == "32043"), "Upgrade already in deck by name (Attack Training) excluded");
            Check(s.Decision!.Options.Any(o => o.Value == "01057"), "Aggression upgrade not in deck (Combat Training) offered");
            s = Choose(s, "01057");
            Check(s.Zones[Zone.PlayerDeck].Any(id => s.Cards[id].DefinitionId == "01057"), "Role-building upgrade shuffled into Zone.PlayerDeck");
            Check(run.Seats[0].Added.Count == 0, "Ch 1 role-building is for Ch 1 only (seat.Added stays empty)");

            // 2-player distinct role enforcement.
            var mpRun = NewRun();
            var mpSetup = Launch(mpRun, new("shadowcat", "shadowcat-aggression", "aggression", null), new("colossus", "colossus-protection", "protection", null));
            var ms = MulliganAll(e.Create("mg-mp", 5, setup: mpSetup));
            Check(ms.CurrentPlayer == 0, "Player 1 chooses role first");
            ms = Choose(ms, "brawler");
            // Skip player 1 role-building event and upgrade.
            ms = Choose(ms, "skip");
            ms = Choose(ms, "skip");
            Check(ms.CurrentPlayer == 1 && ms.Decision is not null, "Player 2 role choice next");
            Check(!ms.Decision!.Options.Any(o => o.Value == "brawler"), "Distinct role enforcement: Seat 2 cannot choose brawler");
            Check(ms.Decision.Options.Select(o => o.Value).SequenceEqual(["commander", "defender", "peacekeeper"]), "Seat 2 sees remaining 3 roles");
            ms = Choose(ms, "commander");
            ms = Settle(ms);
            Check(ms.ZonesOf(1)[Zone.Upgrades].Any(id => Commander.Contains(ms.Cards[id].DefinitionId)), "Seat 2 put 1 Commander upgrade into Zone.Upgrades");
        });

        Test("campaign side schemes: Frightened Police -> Metro P.D. (ignores Crisis), Enemy of My Enemy -> Magneto, Find the Prisoners -> Rescue Captives", () =>
        {
            // 32171a Frightened Police -> 32171b Metro P.D.
            var s = Start();
            var fp1 = Put(s, "32166", Zone.SetAside, "encounter");
            s.Cards[fp1] = s.Cards[fp1] with { Pile = "future_past" };
            var fpScheme = Scheme(s, FrightenedPolice, 2);
            s = Run(s, null, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, fpScheme, 2));
            Check(s.Cards[fp1].Zone == Zone.EncounterDeck && s.Cards[fp1].Pile is null, "Frightened Police defeated: top Future Past card shuffled into EncounterDeck");
            Check(s.Cards[fpScheme].DefinitionId == MetroPd && s.Cards[fpScheme].Zone == Zone.Supports && s.Cards[fpScheme].ControllerId == s.Players[s.FirstPlayer].Id, "Flips to 32171b Metro P.D. in Zone.Supports under first player");
            var vh = s.Villain.Health;
            s = Settle(Apply(s, new(CommandKind.UseAbility, s.Player.Id, fpScheme)), choose: st => st.Decision!.Options.Any(o => o.Value == "dmg") ? "dmg" : s.Villain.CardId);
            Check(s.Villain.Health == vh - 1 && !s.Cards[fpScheme].Ready, "Metro P.D. dmg option deals 1 damage to an enemy");

            // Metro P.D. threat removal ignores Crisis.
            s.Cards[fpScheme].Ready = true;
            Scheme(s, "01108", 3); // Crowd Control (Crisis)
            s.MainScheme.Threat = 4;
            s = Settle(Apply(s, new(CommandKind.UseAbility, s.Player.Id, fpScheme)), choose: st => st.Decision!.Options.Any(o => o.Value == "thw") ? "thw" : st.Decision.Options.Any(o => o.Value == st.MainScheme.CardId) ? st.MainScheme.CardId : null);
            Check(s.MainScheme.Threat == 3, "Metro P.D. thw option removes 1 threat from main scheme ignoring Crisis");

            // 32172a Enemy of My Enemy -> 32172b Magneto ally (ignoring ally limit)
            var s2 = Start();
            var fp2 = Put(s2, "32167", Zone.SetAside, "encounter");
            s2.Cards[fp2] = s2.Cards[fp2] with { Pile = "future_past" };
            Put(s2, "01002", Zone.Allies); Put(s2, "01084", Zone.Allies); Put(s2, "01060", Zone.Allies); // 3 allies already in play
            var eome = Scheme(s2, EnemyOfMyEnemy, 2);
            s2 = Run(s2, null, new Effect(EffectKind.RemoveThreat, s2.Player.IdentityId, eome, 2));
            Check(s2.Cards[fp2].Zone == Zone.EncounterDeck && s2.Cards[eome].DefinitionId == MagnetoAlly && s2.Zones[Zone.Allies].Contains(eome) && s2.Cards[eome].ControllerId == s2.Players[s2.FirstPlayer].Id, "Enemy of My Enemy defeated: shuffles Future Past card, flips to Magneto ally under first player");

            // 32173a Find the Prisoners -> captures ally -> 32173b Rescue Captives -> rescues ally on Sentinel minion defeat
            var s3 = Start();
            var fp3 = Put(s3, "32168", Zone.SetAside, "encounter");
            s3.Cards[fp3] = s3.Cards[fp3] with { Pile = "future_past" };
            var deckAlly = s3.Zones[Zone.PlayerDeck].First(id => e.Definition(s3, id).Type == "ally");
            var find = Put(s3, FindThePrisoners, Zone.EncounterDeck, "encounter");
            s3 = Settle(e.RevealEncounter(Fresh(s3), find), choose: st => st.Decision!.Options.Any(o => o.Value == deckAlly) ? deckAlly : null);
            Check(s3.Cards[deckAlly].Zone == Zone.Captured && s3.Cards[deckAlly].AttachedTo == find, "Find the Prisoners revealed: captured an ally from deck in Zone.Captured");
            var threat = s3.Cards[find].Counters["threat"];
            s3 = Run(s3, null, new Effect(EffectKind.RemoveThreat, s3.Player.IdentityId, find, threat));
            Check(s3.Cards[fp3].Zone == Zone.EncounterDeck && s3.Cards[find].DefinitionId == RescueCaptives && s3.Zones[Zone.Environments].Contains(find), "Find the Prisoners defeated: shuffles Future Past card, flips to 32173b Rescue Captives");
            Check(s3.Cards[deckAlly].Zone == Zone.Captured && s3.Cards[deckAlly].AttachedTo == find, "Rescue Captives keeps captured allies");
            var sentinel = Put(s3, "32093", Zone.Minions, "encounter"); // Sentinel Mark IV
            var pay = Put(s3, "01088", Zone.Hand);
            s3 = Run(s3, st => st.Decision!.Options.FirstOrDefault(o => o.Value == "rescue" || o.Value == pay || o.Value == deckAlly)?.Value ?? st.Decision.Options[0].Value,
                new Effect(EffectKind.Damage, s3.Player.IdentityId, sentinel, 20, Detail: "damage"));
            Check(s3.Zones[Zone.Allies].Contains(deckAlly) && s3.Cards[pay].Zone == Zone.PlayerDiscard, "Defeating a Sentinel minion and spending 1 resource rescues captured ally into play");
        });

        Test("campaign side schemes: Surprise Attack -> Reactive Defense, Magneto's Fortress -> Magneto's Power", () =>
        {
            // 32174a Surprise Attack defeated by Player 2 -> 32174b Reactive Defense in Player 2's Supports
            var mpSetup = new GameSetup("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"], Seats: [new("shadowcat", "shadowcat-aggression")]);
            var s = MulliganAll(e.Create("mg-sa", 7, setup: mpSetup));
            s = Settle(s);
            s = Apply(s, new(CommandKind.EndTurn, s.Players[0].Id));
            s = Settle(s);
            Check(s.CurrentPlayer == 1, "Player 2 active");
            var fp4 = Put(s, "32169", Zone.SetAside, "encounter");
            s.Cards[fp4] = s.Cards[fp4] with { Pile = "future_past" };
            var sa = Scheme(s, SurpriseAttack, 2);
            s = Run(s, null, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, sa, 2));
            Check(s.Cards[fp4].Zone == Zone.EncounterDeck && s.Cards[sa].DefinitionId == ReactiveDefense && s.ZonesOf(1)[Zone.Supports].Contains(sa) && s.Cards[sa].ControllerId == s.Players[1].Id,
                "Surprise Attack defeated by Player 2: shuffles Future Past, puts Reactive Defense in Player 2's Supports");
            k.ClearHand(s);
            Check(!e.CanUseAbility(s, sa), "Reactive Defense Alter-Ego Action unavailable without [energy][mental][physical]");
            var rE = Put(s, "01088", Zone.Hand); var rM = Put(s, "01089", Zone.Hand); var rP = Put(s, "01090", Zone.Hand);
            Check(e.CanUseAbility(s, sa), "Reactive Defense available in Alter-Ego with [energy][mental][physical]");
            // Check Hero form on a separate copy (once-per-turn form change limit): unavailable in Hero form even with resources.
            var heroCheck = Settle(Apply(Fresh(s), new(CommandKind.ChangeForm, s.Player.Id)));
            Check(!e.CanUseAbility(heroCheck, sa), "Reactive Defense unavailable in Hero form");
            var minion = Put(s, "01103", Zone.Minions, "encounter");
            s.Villain.Health = 20; s.Cards[minion].Damage = 0;
            s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, sa));
            s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, sa, CardIds: [rE, rM, rP])));
            Check(s.Villain.Health == 15 && s.Cards[minion].Zone != Zone.Minions && s.Cards[sa].Zone == Zone.Removed,
                "Reactive Defense deals 5 damage to each enemy and removes itself from game");

            // 32175a Magneto's Fortress -> 32175b Magneto's Power (+1 ATK on Magneto)
            var ms = Start(scenario: "magneto", hero: true);
            var fp5 = Put(ms, "32170", Zone.SetAside, "encounter");
            ms.Cards[fp5] = ms.Cards[fp5] with { Pile = "future_past" };
            var magneto = ms.Villain.CardId;
            var baseAtk = e.Value(ms, magneto, Stat.Attack);
            var fort = Scheme(ms, MagnetosFortress, 2);
            ms = Run(ms, null, new Effect(EffectKind.RemoveThreat, ms.Player.IdentityId, fort, 2));
            Check(ms.Cards[fp5].Zone == Zone.EncounterDeck, "Magneto's Fortress defeated: shuffles Future Past card");
            Check(ms.Cards[fort].DefinitionId == MagnetosPower && ms.Cards[fort].Zone == Zone.Attachments && ms.Cards[fort].AttachedTo == magneto, "Flips to Magneto's Power attached to Magneto");
            Check(e.Value(ms, magneto, Stat.Attack) == baseAtk + 1, "Magneto's Power grants +1 ATK to Magneto");
        });

        Test("Future Past lifecycle and role upgrade retirement across chapters 1 and 2", () =>
        {
            var run = NewRun();
            var ch1 = Launch(run);
            var g1 = MulliganAll(e.Create("mg-fp1", 5, setup: ch1));
            g1 = Choose(g1, "brawler");
            g1 = Choose(g1, "skip");
            g1 = Choose(g1, "skip");
            var u1Id = g1.Zones[Zone.Upgrades].Single(id => Brawler.Contains(g1.Cards[id].DefinitionId));
            var u1Code = g1.Cards[u1Id].DefinitionId;

            // Leave u1 unused in Zone.Upgrades; stage Future Past outcomes.
            var fp1 = g1.Cards.Values.First(x => x.DefinitionId == "32166"); Move(g1, fp1.Id, Zone.VictoryDisplay);
            var fp2 = g1.Cards.Values.First(x => x.DefinitionId == "32167"); fp2.Pile = null; Move(g1, fp2.Id, Zone.EncounterDeck);
            var fp3 = g1.Cards.Values.First(x => x.DefinitionId == "32168"); fp3.Pile = null; Move(g1, fp3.Id, Zone.EncounterDiscard);
            var fp4 = g1.Cards.Values.First(x => x.DefinitionId == "32169"); fp4.Pile = null; Move(g1, fp4.Id, Zone.SideSchemes);
            // 32170 remains in Zone.SetAside with Pile == "future_past".
            g1.Counters["mg_defeated:" + FrightenedPolice] = 1;
            g1.Phase = Phase.GameOver; g1.Result = "Victory"; g1.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g1, now);

            Check(Logged(run, "role", 1) == "brawler", "Ch 1 role recorded");
            Check(Logged(run, "roles_used", 1) == u1Code, "Unused Ch 1 role upgrade retired into roles_used");
            Check(Logged(run, "frightened") == "1", "Frightened Police defeated logged");
            Check(Logged(run, "fp_removed") == "32166", "Victory Display Future Past recorded in fp_removed");
            Check(Logged(run, "fp_encounter") == "32167,32168,32169", "Encounter deck/discard/play Future Past recorded in fp_encounter");

            // BeforeChapter temporary role-building offers for Ch 2.
            Check(run.Choices.Any(x => x.Key == "role-event" && x.Seat == 1 && x.Optional) && run.Choices.Any(x => x.Key == "role-upgrade" && x.Seat == 1 && x.Optional), "BeforeChapter offers role-event and role-upgrade");
            CampaignPlay.Decide(run, "role-event", 1, "01053", now);
            CampaignPlay.Decide(run, "role-upgrade", 1, "01057", now);
            var ch2 = Launch(run);
            Check(run.Seats[0].Added.Count == 0, "Temporary Ch 2 role-building does not mutate seat.Added");
            var g2 = MulliganAll(e.Create("mg-fp2", 5, setup: ch2));
            Check(new[] { "32167", "32168", "32169" }.All(code => g2.Zones[Zone.EncounterDeck].Any(id => g2.Cards[id].DefinitionId == code)), "fp_encounter cards in Ch 2 encounter deck");
            Check(!g2.Cards.Values.Any(x => x.DefinitionId == "32166"), "fp_removed card excluded from Ch 2");
            Check(g2.Zones[Zone.SetAside].Single(id => g2.Cards[id].DefinitionId == "32170") is { } rem && g2.Cards[rem].Pile == "future_past", "Remaining Future Past card set aside in Ch 2");
            var u2Id = g2.Zones[Zone.Upgrades].SingleOrDefault(id => Brawler.Contains(g2.Cards[id].DefinitionId));
            Check(u2Id is not null && g2.Cards[u2Id].DefinitionId != u1Code, "Earned 1 unused Brawler upgrade (not u1 from roles_used)");
            Check(g2.Zones[Zone.PlayerDeck].Concat(g2.Zones[Zone.Hand]).Any(id => g2.Cards[id].DefinitionId == "01053")
                && g2.Zones[Zone.PlayerDeck].Concat(g2.Zones[Zone.Hand]).Any(id => g2.Cards[id].DefinitionId == "01057"), "BeforeChapter role-building cards present in Ch 2");

            // Finish Ch 2 Victory without deciding role-building for Ch 3: offers cleared and not carried to Ch 3.
            g2.Phase = Phase.GameOver; g2.Result = "Victory"; g2.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g2, now);
            Check(!run.Log.Any(l => l.Key is "roleEventOffer" or "roleUpgradeOffer"), "Transient role-building offers cleared on Victory");
            var ch3 = Launch(run);
            var g3 = e.Create("mg-fp3", 5, setup: ch3);
            Check(!g3.Cards.Values.Any(x => x.DefinitionId is "01053" or "01057"), "Ch 2 role-building cards were for Ch 2 only");

            // Separate run: frightened NOT defeated -> no role upgrade earned in Ch 2.
            var runNoEarn = NewRun();
            var ch1b = Launch(runNoEarn);
            var g1b = MulliganAll(e.Create("mg-noearn", 5, setup: ch1b));
            g1b = Choose(g1b, "brawler"); g1b = Choose(g1b, "skip"); g1b = Choose(g1b, "skip");
            var usedCard = g1b.Zones[Zone.Upgrades].Single(id => Brawler.Contains(g1b.Cards[id].DefinitionId));
            var usedCode = g1b.Cards[usedCard].DefinitionId;
            Emit(g1b, "CampaignRemove", e.Definition(g1b, usedCard).Name + " is removed from the campaign log.", usedCard);
            Move(g1b, usedCard, Zone.Removed);
            g1b.Phase = Phase.GameOver; g1b.Result = "Victory"; g1b.Queue.Clear();
            CampaignPlay.Record(c, campaign, runNoEarn, g1b, now);
            Check(Logged(runNoEarn, "roles_used", 1) == usedCode, "Used Ch 1 role upgrade recorded in roles_used");
            var ch2NoEarn = Launch(runNoEarn);
            Check(!ch2NoEarn.Campaign!.Steps!.Any(s => s.StartsWith("role-upgrade:", StringComparison.Ordinal)), "No role upgrade earned when Frightened Police was not defeated");
        });

        Test("Jubilee, Captive allies, and Chapter 3 lost allies banned in Chapter 4", () =>
        {
            var run = NewRun();
            run.ChapterIndex = 1; // Chapter 2
            CampaignPlay.Log(run, null, "role", "brawler", "Brawler", 1);
            var ch2 = Launch(run);
            var g2 = Finish(ch2, true, s =>
            {
                // Put Jubilee (32088b) into play, 32089 in Allies, 32090 in Captured, leaving 32091/32092 in SetAside.
                var mall = s.Cards.Values.First(x => x.DefinitionId == "32088a");
                s.Cards[mall.Id] = mall with { DefinitionId = Jubilee, OwnerId = s.Player.Id, ControllerId = s.Player.Id };
                Move(s, mall.Id, Zone.Allies);
                var rictor = s.Cards.Values.First(x => x.DefinitionId == "32089" && x.Zone == Zone.SetAside);
                Move(s, rictor.Id, Zone.Allies);
                var boom = s.Cards.Values.First(x => x.DefinitionId == "32090" && x.Zone == Zone.SetAside);
                Move(s, boom.Id, Zone.Captured);
            });
            CampaignPlay.Record(c, campaign, run, g2, now);
            Check(Logged(run, "jubilee") == "1", "Ch 2 Victory: Jubilee in play -> jubilee = 1");
            Check(Logged(run, "captives") == "32089,32090", "Ch 2 Victory: Captives outside SetAside recorded: " + Logged(run, "captives"));

            // Ch 3 BeforeChapter offers captive:32089 and captive:32090.
            Check(run.Choices.Any(x => x.Key == "captive:32089") && run.Choices.Any(x => x.Key == "captive:32090"), "Ch 3 offers unlocked captive allies");
            CampaignPlay.Decide(run, "captive:32089", 1, "1", now);
            var ch3 = Launch(run);
            Check(run.Seats[0].Added.Count == 0, "Captive offer is temporary (seat.Added stays empty)");
            Check(ch3.Campaign!.Steps!.Contains("jubilee") && ch3.Campaign.Steps.Contains("captive:32089") && ch3.Campaign.Steps.Contains("scheme-after:" + FindThePrisoners), "Ch 3 setup steps include jubilee, captive:32089, scheme-after:32173a");
            var g3 = e.Create("mg-ch3", 5, setup: ch3);
            Check(g3.Zones[Zone.Allies].Any(id => g3.Cards[id].DefinitionId == Jubilee), "Ch 3 setup puts Jubilee into play");
            Check(g3.Zones[Zone.PlayerDeck].Concat(g3.Zones[Zone.Hand]).Any(id => g3.Cards[id].DefinitionId == "32089"), "Captive 32089 shuffled into Seat 1's deck for Ch 3");
            g3 = MulliganAll(g3);
            Check(g3.Zones[Zone.SideSchemes].Any(id => g3.Cards[id].DefinitionId == FindThePrisoners), "AfterMulligan reveals Find the Prisoners");

            // Ch 3 Victory: Jubilee removed from play -> jubilee = 0; 32089 (captive) and 32041 (Wolverine from deck) left captured under 32173a -> banned & lost_allies.
            var jubId = g3.Zones[Zone.Allies].Single(id => g3.Cards[id].DefinitionId == Jubilee);
            Move(g3, jubId, Zone.Removed);
            var holder = g3.Zones[Zone.SideSchemes].Single(id => g3.Cards[id].DefinitionId == FindThePrisoners);
            var cap = g3.Cards.Values.First(x => x.DefinitionId == "32089");
            Move(g3, cap.Id, Zone.Captured);
            g3.Cards[cap.Id].AttachedTo = holder;
            var wolv = g3.Cards.Values.First(x => x.DefinitionId == "32041" && x.OwnerId == g3.Player.Id);
            Move(g3, wolv.Id, Zone.Captured);
            g3.Cards[wolv.Id].AttachedTo = holder;
            g3.Phase = Phase.GameOver; g3.Result = "Victory"; g3.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g3, now);

            Check(Logged(run, "jubilee") == "0", "Ch 3 Victory: Jubilee absent -> jubilee = 0");
            Check(Logged(run, "lost_allies") == "32041,32089", "Ch 3 Victory: allies under 32173a recorded in lost_allies: " + Logged(run, "lost_allies"));
            Check(run.Seats[0].Banned.Contains("32089") && run.Seats[0].Banned.Contains("32041"), "CampaignPlay.BanCard recorded 32041 and 32089 in seat.Banned");
            Check(!run.Choices.Any(x => x.Key == "captive:32089") && run.Choices.Any(x => x.Key == "captive:32090"), "Lost ally 32089 not re-offered in Ch 4 captive choices");

            // Launch Ch 4 -> BanCard removes 32041 from Seat 1's deck and 32089/Jubilee are absent!
            var ch4 = Launch(run);
            Check(ch4.Campaign!.RemovedCards!.Contains("32041") && !ch4.Campaign.Steps!.Contains("jubilee"), "Ch 4 bans 32041 from deck and omits Jubilee");
            var g4 = e.Create("mg-ch4", 5, setup: ch4);
            Check(!g4.Cards.Values.Any(x => x.OwnerId == g4.Player.Id && x.DefinitionId is "32041" or "32089"), "Lost allies 32041 and 32089 are out of Seat 1's Ch 4 deck");
            Check(!g4.Zones[Zone.Allies].Any(id => g4.Cards[id].DefinitionId == Jubilee), "Jubilee absent in Ch 4");

            // Also verify ally left under 32173b Rescue Captives is banned at Ch 3 Victory.
            var runB = NewRun(); runB.ChapterIndex = 2;
            var g3b = Finish(Launch(runB), true, s =>
            {
                var rescue = Put(s, RescueCaptives, Zone.Environments, "encounter");
                var ally = Put(s, "32090", Zone.Captured, s.Player.Id);
                s.Cards[ally].AttachedTo = rescue;
            });
            CampaignPlay.Record(c, campaign, runB, g3b, now);
            Check(Logged(runB, "lost_allies") == "32090" && runB.Seats[0].Banned.Contains("32090"), "Ally under 32173b Rescue Captives also banned at Ch 3 Victory");
        });

        Test("role upgrades: Brawler (32176–32180) and Commander (32181–32185)", () =>
        {
            void CheckRemoved(GameState s, string id)
            {
                Check(s.Cards[id].Zone == Zone.Removed, $"{e.Definition(s, id).Name} ({e.Definition(s, id).Id}) moved to Zone.Removed");
                Check(s.Events.Any(ev => ev.Kind == "CampaignRemove" && ev.SourceId == id), $"{e.Definition(s, id).Name} emitted CampaignRemove");
            }

            // 32176 & 32181 Coup de Grâce (+3 ATK and overkill on basic hero attack)
            foreach (var code in new[] { "32176", "32181" })
            {
                var s = Start();
                var upg = Put(s, code, Zone.Upgrades);
                var minion = Put(s, "01103", Zone.Minions, "encounter");
                s.Cards[minion].Damage = e.Definition(s, minion).Health - 1; // 1 HP left
                var vh = s.Villain.Health;
                s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: minion)), interrupt: upg);
                Check(s.Cards[minion].Zone != Zone.Minions && s.Villain.Health == vh - 4, $"Coup de Grâce ({code}): +3 damage & overkill spilled 4 excess to villain");
                CheckRemoved(s, upg);
            }

            // 32177 & 32186 Swagger (+3 DEF and ready hero on basic defense)
            foreach (var code in new[] { "32177", "32186" })
            {
                var t = Start();
                var upg2 = Put(t, code, Zone.Upgrades);
                k.Top(t, Zone.EncounterDeck, "01104"); // 0-boost card
                var hp2 = t.Player.Health;
                t = RunWith(t, null, t.Player.IdentityId, upg2, new Effect(EffectKind.Activate, t.Villain.CardId, Detail: "attack"));
                Check(t.Player.Health == hp2 && t.Cards[t.Player.IdentityId].Ready, $"Swagger ({code}): +3 DEF blocked attack and readied hero");
                CheckRemoved(t, upg2);
            }

            // 32178 Brazen Defense (prevent 3 attack damage and deal 3 damage to attacking enemy)
            {
                var s = Start();
                var upg = Put(s, "32178", Zone.Upgrades);
                var pay = Put(s, "01088", Zone.Hand);
                var minion = Put(s, "01103", Zone.Minions, "encounter"); // Shocker (ATK 2, HP 3)
                s.Cards[minion].AssignedTo = s.Player.Id;
                var hp = s.Player.Health;
                s.Queue.Insert(0, new Effect(EffectKind.Activate, minion, Detail: "attack"));
                s.Acknowledgment = new(NextId(s), "Test", "Staged", []);
                s = Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id));
                while (s.Phase != Phase.GameOver && (s.Activation?.AwaitingDefender == true || s.Window is not null || s.Decision is not null || s.Acknowledgment is not null))
                {
                    if (s.Activation?.AwaitingDefender == true) { s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation.Id)); continue; }
                    if (s.Window is { Kind: WindowKind.AttackDamage } w) { s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: upg, DecisionId: w.Id, CardIds: [pay])); continue; }
                    if (s.Window is { } w2) { s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w2.Id)); continue; }
                    if (s.Acknowledgment is not null) { s = Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id)); continue; }
                    if (s.Decision is not null) { s = Choose(s, s.Decision.Options[0].Value); continue; }
                }
                Check(s.Player.Health == hp && s.Cards[minion].Zone != Zone.Minions && s.Cards[pay].Zone == Zone.PlayerDiscard, "Brazen Defense (32178): prevented 3 damage and dealt 3 damage defeating Shocker");
                CheckRemoved(s, upg);
            }

            // 32179 Ferocious Attack (spend 3 -> 6 damage and ready hero)
            {
                var s = Start();
                var upg = Put(s, "32179", Zone.Upgrades);
                Exhaust(s, s.Player.IdentityId);
                var p1 = Put(s, "01088", Zone.Hand); var p2 = Put(s, "01089", Zone.Hand);
                var vh = s.Villain.Health;
                s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, upg, CardIds: [p1, p2])));
                Check(s.Villain.Health == vh - 6 && s.Cards[s.Player.IdentityId].Ready, "Ferocious Attack (32179): dealt 6 damage and readied hero");
                CheckRemoved(s, upg);
            }

            // 32180 War Cry ([wild][wild] for Attack/Defense event -> gain Tough)
            {
                var s = Start();
                var upg = Put(s, "32180", Zone.Upgrades);
                var atkEvent = Put(s, "01087", Zone.Hand); // Haymaker (cost 2, Attack)
                var vh = s.Villain.Health;
                s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, atkEvent));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, atkEvent, CardIds: [upg])));
                Check(s.Villain.Health == vh - 3 && s.Player.Status.Tough == 1, "War Cry (32180): paid for Attack event and granted Tough");
                CheckRemoved(s, upg);
            }

            // 32182 & 32192 Compassion (Alter-Ego Response after recover -> heal 3 among controlled characters + draw 1)
            foreach (var code in new[] { "32182", "32192" })
            {
                var s = Start(hero: false);
                var upg = Put(s, code, Zone.Upgrades);
                s.Player.Health -= 4; // 6/10 -> after REC 3 -> 9/10 (1 damage left)
                var ally = Put(s, "01002", Zone.Allies);
                s.Cards[ally].Damage = 2;
                var hand = s.Zones[Zone.Hand].Count;
                s = Apply(s, new(CommandKind.Recover, s.Player.Id));
                s = Settle(s, choose: st => st.Decision!.Options.Any(o => o.Value == "use") ? "use" : st.Decision.Options[0].Value);
                Check(s.Player.Health == s.Player.MaxHealth && s.Cards[ally].Damage == 0 && s.Zones[Zone.Hand].Count == hand + 1,
                    $"Compassion ({code}): healed 3 across hero & ally and drew 1 card");
                CheckRemoved(s, upg);
            }

            // 32183 Group Assault (prevent all ally attack consequential damage until end of phase)
            {
                var s = Start();
                var upg = Put(s, "32183", Zone.Upgrades);
                var ally = Put(s, "01002", Zone.Allies); // Black Cat (ATK 1, AttackConsequence 1, or let's use 01084 Nick Fury ATK 2 AttackConsequence 1)
                var fury = Put(s, "01084", Zone.Allies);
                s = Settle(Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg)));
                CheckRemoved(s, upg);
                var vh = s.Villain.Health;
                s = Settle(Apply(s, new(CommandKind.AllyAttack, s.Player.Id, SourceId: fury, TargetId: s.Villain.CardId)));
                Check(s.Villain.Health == vh - 2 && s.Cards[fury].Damage == 0, "Group Assault (32183): Nick Fury attacked without taking consequential damage (ally " + s.Cards[ally].Damage + ")");
            }

            // 32184 Shock and Awe (spend 3 -> 6 damage and ready each ally you control)
            {
                var s = Start();
                var upg = Put(s, "32184", Zone.Upgrades);
                var a1 = Put(s, "01002", Zone.Allies); var a2 = Put(s, "01084", Zone.Allies);
                Exhaust(s, a1); Exhaust(s, a2);
                var p1 = Put(s, "01088", Zone.Hand); var p2 = Put(s, "01089", Zone.Hand);
                var vh = s.Villain.Health;
                s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, upg, CardIds: [p1, p2])));
                Check(s.Villain.Health == vh - 6 && s.Cards[a1].Ready && s.Cards[a2].Ready, "Shock and Awe (32184): dealt 6 damage and readied both allies");
                CheckRemoved(s, upg);
            }

            // 32185 Improvisation ([wild][wild] for Attack/Tactic event -> ready ally and heal 2 damage)
            {
                var s = Start();
                var upg = Put(s, "32185", Zone.Upgrades);
                var ally = Put(s, "01084", Zone.Allies);
                Exhaust(s, ally); s.Cards[ally].Damage = 2;
                var atkEvent = Put(s, "01087", Zone.Hand);
                s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, atkEvent));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, atkEvent, CardIds: [upg])));
                Check(s.Cards[ally].Ready && s.Cards[ally].Damage == 0, "Improvisation (32185): readied ally and healed 2 damage");
                CheckRemoved(s, upg);
            }
        });

        Test("role upgrades: Defender (32186–32190) and Peacekeeper (32191–32195)", () =>
        {
            void CheckRemoved(GameState s, string id)
            {
                Check(s.Cards[id].Zone == Zone.Removed, $"{e.Definition(s, id).Name} ({e.Definition(s, id).Id}) moved to Zone.Removed");
                Check(s.Events.Any(ev => ev.Kind == "CampaignRemove" && ev.SourceId == id), $"{e.Definition(s, id).Name} emitted CampaignRemove");
            }

            // 32187 & 32191 Surprise! (after thwart -> remove 3 threat and confuse an enemy)
            foreach (var code in new[] { "32187", "32191" })
            {
                var s = Start();
                var upg = Put(s, code, Zone.Upgrades);
                s.MainScheme.Threat = 6;
                s = Settle(Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)), interrupt: upg);
                Check(s.MainScheme.Threat == 2 && s.Villain.Status.Confused == 1, $"Surprise! ({code}): basic thwart (1) + 3 threat removed and villain confused");
                CheckRemoved(s, upg);
            }

            // 32188 Heroic Intervention (spend 3 -> remove 5 threat among schemes and gain Tough)
            {
                var s = Start();
                var upg = Put(s, "32188", Zone.Upgrades);
                var side = Scheme(s, "01107", 2);
                s.MainScheme.Threat = 5;
                var p1 = Put(s, "01088", Zone.Hand); var p2 = Put(s, "01089", Zone.Hand);
                s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, upg, CardIds: [p1, p2])), choose: st => st.Decision!.Options.Any(o => o.Value == side) ? side : st.Decision.Options[0].Value);
                Check(s.Cards[side].Zone != Zone.SideSchemes && s.MainScheme.Threat == 2 && s.Player.Status.Tough == 1, "Heroic Intervention (32188): removed 5 threat across schemes and gained Tough");
                CheckRemoved(s, upg);
            }

            // 32189 Determined Defense (defend attack, spend 2 -> attack removes threat from main scheme instead of dealing damage)
            {
                var s = Start();
                var upg = Put(s, "32189", Zone.Upgrades);
                var p1 = Put(s, "01088", Zone.Hand);
                s.MainScheme.Threat = 6;
                Put(s, "01099", Zone.Attachments, "encounter"); // Charge (+3 ATK on Rhino -> ATK 5 vs Spider-Man DEF 3 => 2+ damage)
                var charge = s.Zones[Zone.Attachments].Last();
                s.Cards[charge].AttachedTo = s.Villain.CardId;
                var hp = s.Player.Health;
                s.Queue.Insert(0, new Effect(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
                s.Acknowledgment = new(NextId(s), "Test", "Staged", []);
                s = Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id));
                var expectedThreatRemoved = 0;
                while (s.Phase != Phase.GameOver && (s.Activation?.AwaitingDefender == true || s.Window is not null || s.Decision is not null || s.Acknowledgment is not null))
                {
                    if (s.Activation?.AwaitingDefender == true) { s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: s.Player.IdentityId, DecisionId: s.Activation.Id)); continue; }
                    if (s.Window is { Kind: WindowKind.AttackDamage } w) { expectedThreatRemoved = w.Amount; s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: upg, DecisionId: w.Id, CardIds: [p1])); continue; }
                    if (s.Window is { } w2) { s = Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w2.Id)); continue; }
                    if (s.Acknowledgment is not null) { s = Apply(s, new(CommandKind.Acknowledge, s.Player.Id, DecisionId: s.Acknowledgment.Id)); continue; }
                    if (s.Decision is not null) { s = Choose(s, s.Decision.Options[0].Value); continue; }
                }
                Check(expectedThreatRemoved > 0 && s.Player.Health == hp && s.MainScheme.Threat == 6 - expectedThreatRemoved,
                    $"Determined Defense (32189): 0 damage taken, removed {expectedThreatRemoved} threat from main scheme");
                CheckRemoved(s, upg);
            }

            // 32190 Bodyguard ([wild][wild] for Defense/Thwart event -> draw 1 card)
            {
                var s = Start();
                var upg = Put(s, "32190", Zone.Upgrades);
                var thwEvent = Put(s, "01060", Zone.Hand); // For Justice! (cost 2, Thwart)
                var handBefore = s.Zones[Zone.Hand].Count - 1; // after playing thwEvent
                s.MainScheme.Threat = 5;
                s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, thwEvent));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, thwEvent, CardIds: [upg])));
                Check(s.MainScheme.Threat == 1 && s.Zones[Zone.Hand].Count == handBefore + 1, "Bodyguard (32190): paid for Thwart event (4 threat with wild) and drew 1 card");
                CheckRemoved(s, upg);
            }

            // 32193 Rescue Operation (prevent all ally thwart consequential damage until end of phase)
            {
                var s = Start();
                var upg = Put(s, "32193", Zone.Upgrades);
                var fury = Put(s, "01084", Zone.Allies); // Nick Fury THW 2, ThwartConsequence 1
                s.MainScheme.Threat = 5;
                s = Settle(Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg)));
                CheckRemoved(s, upg);
                s = Settle(Apply(s, new(CommandKind.AllyThwart, s.Player.Id, SourceId: fury, TargetId: s.MainScheme.CardId)));
                Check(s.MainScheme.Threat == 3 && s.Cards[fury].Damage == 0, "Rescue Operation (32193): Nick Fury thwarted without taking consequential damage");
            }

            // 32194 Mentorship (spend 3 -> remove 5 threat and ready each ally you control)
            {
                var s = Start();
                var upg = Put(s, "32194", Zone.Upgrades);
                var a1 = Put(s, "01002", Zone.Allies); var a2 = Put(s, "01084", Zone.Allies);
                Exhaust(s, a1); Exhaust(s, a2);
                s.MainScheme.Threat = 7;
                var p1 = Put(s, "01088", Zone.Hand); var p2 = Put(s, "01089", Zone.Hand);
                s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, upg));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, upg, CardIds: [p1, p2])));
                Check(s.MainScheme.Threat == 2 && s.Cards[a1].Ready && s.Cards[a2].Ready, "Mentorship (32194): removed 5 threat and readied both allies");
                CheckRemoved(s, upg);
            }

            // 32195 Fortitude ([wild][wild] for Tactic/Thwart event -> stun an enemy)
            {
                var s = Start();
                var upg = Put(s, "32195", Zone.Upgrades);
                var thwEvent = Put(s, "01060", Zone.Hand); // For Justice! (cost 2, Thwart)
                s.MainScheme.Threat = 5;
                s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, thwEvent));
                s = Settle(Apply(s, new(CommandKind.PlayCard, s.Player.Id, thwEvent, CardIds: [upg])));
                Check(s.Villain.Status.Stunned == 1, "Fortitude (32195): paid for Thwart event and stunned villain");
                CheckRemoved(s, upg);
            }
        });

        Test("expert 5-chapter run: clamped HP, heal & rejoin acceleration tokens, eliminated teammate skips Victory steps, Ch 5 loss/win", () =>
        {
            var run = NewRun(expert: true);
            CampaignLaunchSeat[] twoSeats = [new("shadowcat", "shadowcat-aggression", "aggression", null), new("colossus", "colossus-protection", "protection", null)];
            var ch1 = Launch(run, twoSeats);
            var g1 = MulliganAll(e.Create("mg-ex1", 5, setup: ch1));
            g1 = Choose(g1, "brawler"); g1 = Choose(g1, "skip"); g1 = Choose(g1, "skip");
            g1 = Choose(g1, "commander"); g1 = Choose(g1, "skip"); g1 = Choose(g1, "skip");
            var printed1 = CampaignPlay.PrintedHitPoints(c, run.Seats[0]);
            var printed2 = CampaignPlay.PrintedHitPoints(c, run.Seats[1]);
            // Seat 1 ends above printed HP (verify clamping); Seat 2 is eliminated (skips Victory steps: no role upgrade lost, HP = 0).
            g1.Players[0].Health = printed1 + 4;
            g1.Players[1].Health = 0; g1.Players[1].Eliminated = true;
            g1.Counters["mg_defeated:" + FrightenedPolice] = 1;
            g1.Phase = Phase.GameOver; g1.Result = "Victory"; g1.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g1, now);

            Check(run.Seats[0].RemainingHitPoints == printed1 && Logged(run, "hp", 1) == printed1.ToString(), "Expert Ch 1: Seat 1 HP clamped to printed HP");
            Check(run.Seats[1].RemainingHitPoints == 0 && Logged(run, "hp", 2) == "0", "Expert Ch 1: eliminated Seat 2 HP = 0");
            Check(Logged(run, "roles_used", 1) is { Length: > 0 } && Logged(run, "roles_used", 2) is null, "Eliminated teammate skipped Victory steps (no role upgrade lost)");

            // Ch 2: Seat 1 has no heal step (at full), Seat 2 has rejoin step -> adds 1 acceleration token and heals to full.
            var ch2 = Launch(run, twoSeats);
            Check(!ch2.Campaign!.Steps!.Contains("heal") && ch2.Seats![0].Campaign!.Steps!.Contains("rejoin"), "Ch 2: Seat 1 at full HP, Seat 2 offered rejoin");
            var g2 = e.Create("mg-ex2", 5, setup: ch2);
            var accBefore = g2.Counters.GetValueOrDefault("acceleration");
            g2 = Settle(MulliganAll(g2));
            Check(g2.Players[1].Health == g2.Players[1].MaxHealth && g2.Counters.GetValueOrDefault("acceleration") == accBefore + 1, "Ch 2 rejoin healed Seat 2 to full and added 1 acceleration token");

            g2.Players[0].Health = 4; g2.Players[1].Health = 5;
            g2.Phase = Phase.GameOver; g2.Result = "Victory"; g2.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g2, now);

            // Ch 3: both have heal step; Seat 1 picks "heal" (+1 acceleration token, healed to printed), Seat 2 picks "keep" (stays 5 HP).
            var ch3 = Launch(run, twoSeats);
            Check(ch3.Campaign!.Steps!.Contains("heal") && ch3.Seats![0].Campaign!.Steps!.Contains("heal"), "Ch 3: both injured seats offered heal");
            var g3 = MulliganAll(e.Create("mg-ex3", 5, setup: ch3));
            var acc3 = g3.Counters.GetValueOrDefault("acceleration");
            // First prompt is Player 1 (Seat 1): choose main scheme to heal; second prompt is Player 2 (Seat 2): choose "keep".
            g3 = Choose(g3, g3.MainScheme.CardId);
            g3 = Choose(g3, "keep");
            Check(g3.Players[0].Health == g3.Players[0].MaxHealth && g3.Players[1].Health == 5 && g3.Counters.GetValueOrDefault("acceleration") == acc3 + 1,
                "Ch 3 heal: Seat 1 healed via 1 acceleration token; Seat 2 kept 5 HP");

            CampaignPlay.Record(c, campaign, run, Finish(ch3, true), now); // Ch 3 win -> Ch 4
            CampaignPlay.Record(c, campaign, run, Finish(Launch(run, twoSeats), true), now); // Ch 4 win -> Ch 5
            var ch5 = Launch(run, twoSeats);
            // Ch 5 loss in Expert ends campaign.
            CampaignPlay.Record(c, campaign, run, Finish(ch5, false), now);
            Check(run.Status == "Lost" && run.LastResult!.Outcome == "lost", "Expert Ch 5 loss ends campaign (Status == Lost)");

            // Ch 5 win sets Status == Won; Standard Ch 5 loss does not end campaign.
            var stdRun = NewRun(expert: false); stdRun.ChapterIndex = 4;
            var stdCh5 = Launch(stdRun);
            CampaignPlay.Record(c, campaign, stdRun, Finish(stdCh5, false), now);
            Check(stdRun.Status == "Active" && stdRun.LastResult!.Outcome == "replay", "Standard Ch 5 loss replays instead of losing campaign");
            CampaignPlay.Record(c, campaign, stdRun, Finish(Launch(stdRun), true), now);
            Check(stdRun.Status == "Won" && stdRun.LastResult!.Outcome == "won", "Ch 5 victory wins campaign (Status == Won)");
        });

        Test("3-player multi-handed (colossus, shadowcat, spider-man), distinct roles, and checkpoint/restore", () =>
        {
            var run = NewRun();
            CampaignLaunchSeat[] threeSeats =
            [
                new("colossus", "colossus-protection", "protection", null),
                new("shadowcat", "shadowcat-aggression", "aggression", null),
                new("spider-man", "spider-man-justice-core", "justice", null)
            ];
            var ch1 = Launch(run, threeSeats);
            var g1 = MulliganAll(e.Create("mg-3p", 5, setup: ch1));
            g1 = Choose(g1, "brawler"); g1 = Choose(g1, "skip"); g1 = Choose(g1, "skip");
            g1 = Choose(g1, "commander"); g1 = Choose(g1, "skip"); g1 = Choose(g1, "skip");
            g1 = Choose(g1, "defender"); g1 = Choose(g1, "skip"); g1 = Choose(g1, "skip");
            Check(g1.ZonesOf(0)[Zone.Upgrades].Any(id => Brawler.Contains(g1.Cards[id].DefinitionId)), "3p Seat 1 (Colossus) has Brawler upgrade");
            Check(g1.ZonesOf(1)[Zone.Upgrades].Any(id => Commander.Contains(g1.Cards[id].DefinitionId)), "3p Seat 2 (Shadowcat) has Commander upgrade");
            Check(g1.ZonesOf(2)[Zone.Upgrades].Any(id => Defender.Contains(g1.Cards[id].DefinitionId)), "3p Seat 3 (Spider-Man) has Defender upgrade");

            var cp = e.Checkpoint(g1);
            Check(e.Checkpoint(e.Restore(cp)) == cp, "3-player GameState checkpoint/restore round-trip matches");

            g1.Counters["mg_defeated:" + FrightenedPolice] = 1;
            g1.Phase = Phase.GameOver; g1.Result = "Victory"; g1.Queue.Clear();
            CampaignPlay.Record(c, campaign, run, g1, now);
            Check(Logged(run, "role", 1) == "brawler" && Logged(run, "role", 2) == "commander" && Logged(run, "role", 3) == "defender", "3 distinct roles recorded");

            // CampaignRun checkpoint/restore via JSON round-trip.
            var restoredRun = JsonSerializer.Deserialize<CampaignRun>(JsonSerializer.Serialize(run))!;
            var ch2 = Launch(restoredRun, threeSeats);
            var g2 = MulliganAll(e.Create("mg-3p-2", 5, setup: ch2));
            Check(g2.ZonesOf(0)[Zone.Upgrades].Any(id => Brawler.Contains(g2.Cards[id].DefinitionId))
                && g2.ZonesOf(1)[Zone.Upgrades].Any(id => Commander.Contains(g2.Cards[id].DefinitionId))
                && g2.ZonesOf(2)[Zone.Upgrades].Any(id => Defender.Contains(g2.Cards[id].DefinitionId)), "All 3 earned role upgrades enter play in Ch 2 after CampaignRun JSON round-trip");
        });

        Test("fuzz: each chapter of the campaign, standard and expert, solo and 2-player", () =>
        {
            var fuzzer = new Fuzzer(e);
            var coverage = new Fuzzer.Coverage();
            var runs = Enumerable.Range(0, 5).SelectMany(ch => new[] { false, true }.Select(ex => (Chapter: ch, Expert: ex, Players: 1)))
                .Concat([(2, false, 2), (4, true, 2)]);
            foreach (var (chapter, expert, players) in runs)
            {
                var run = NewRun(expert);
                run.ChapterIndex = chapter;
                run.Seats = Enumerable.Range(1, players).Select(n => new CampaignSeat
                {
                    Number = n,
                    Identity = n == 1 ? "shadowcat" : "colossus",
                    RemainingHitPoints = expert && chapter > 0 ? (n == 1 ? 6 : 0) : null
                }).ToList();
                CampaignPlay.Log(run, null, "role", "brawler", "Brawler", 1);
                if (players == 2) CampaignPlay.Log(run, null, "role", "commander", "Commander", 2);
                if (chapter > 0)
                {
                    CampaignPlay.Log(run, null, "frightened", "1", "Yes");
                    CampaignPlay.Log(run, null, "enemy", "1", "Yes");
                    CampaignPlay.Log(run, null, "prisoners", "1", "Yes");
                    CampaignPlay.Log(run, null, "surprise", "1", "Yes");
                    CampaignPlay.Log(run, null, "fp_encounter", "32166,32167");
                    CampaignPlay.Log(run, null, "fp_removed", "32168");
                    if (chapter >= 2) { CampaignPlay.Log(run, null, "jubilee", "1"); CampaignPlay.Log(run, null, "captiveOffer:32089", $"{chapter + 1}:1"); }
                }
                var seats = new List<CampaignLaunchSeat> { new("shadowcat", "shadowcat-aggression", "aggression", null) };
                if (players == 2) seats.Add(new("colossus", "colossus-protection", "protection", null));
                var setup = Launch(run, [.. seats]);
                foreach (var seed in Enumerable.Range(1, 3).Select(i => (uint)i))
                {
                    var r = fuzzer.Play(setup, seed, coverage, failureDirectory: ".local/evidence/c14.8-fuzz-failures");
                    Check(r.Passed, $"chapter {chapter + 1} {(expert ? "expert" : "standard")} {players}p seed {seed}: {r.Failure}");
                }
            }
        });
    }
}
