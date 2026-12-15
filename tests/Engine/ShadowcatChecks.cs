using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.7: Shadowcat (Mutant Genesis).
static class ShadowcatChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add(("C14.7 " + name, () => { run(); return Task.CompletedTask; }));
        var setup = new GameSetup("shadowcat", "shadowcat-aggression", "rhino", "standard", ["bomb_scare"]);
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(bool hero = true, string? scenario = null, List<string>? modules = null)
        {
            var g = scenario is null ? setup : setup with { Scenario = scenario, Modules = modules ?? ["bomb_scare"] };
            var s = k.Start(g, hero: hero);
            k.ClearHand(s);
            s.MainScheme.Limit = 100;
            return s;
        }
        string MassForm(GameState s) => s.Zones[Zone.Upgrades].First(c => s.Cards[c].DefinitionId is "32031a" or "32031b");
        string Minion(GameState s, string code) { var m = k.Put(s, code, Zone.Minions); s.Cards[m].AssignedTo = s.Player.Id; return m; }
        GameState Interrupt(GameState s, string id, params string[] cards) =>
            k.Apply(Fresh(s), new(CommandKind.Interrupt, s.Player.Id, SourceId: id, DecisionId: s.Window!.Id, CardIds: [.. cards]));
        GameState Play(GameState s, string card, string? target = null, string[]? payment = null, string[]? abilities = null, Func<GameState, string?>? choose = null)
        {
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            if (s.Payment is not null)
                s = k.Apply(Fresh(s), new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: payment is null ? [] : [.. payment], ResourceAbilityIds: abilities is null ? [] : [.. abilities]));
            return k.Settle(s, choose: choose ?? (x => x.Decision!.Options.First(o => o.Value != "pass").Value));
        }
        GameState ToWindow(GameState s, string defender = "none")
        {
            for (var n = 0; n < 20; n++)
            {
                if (s.Acknowledgment is not null) { s = k.Ack(Fresh(s)); continue; }
                if (s.Activation?.AwaitingDefender == true) { s = k.Apply(Fresh(s), new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id)); continue; }
                return s;
            }
            return s;
        }

        Test("Aggression starter, setup Solid, Phase Control and Ready to Rumble", () =>
        {
            var deck = e.Catalog.Decks[setup.Deck];
            var validation = DeckRules.Validate(e.Catalog, setup.Identity, deck.Aspect, deck.Cards);
            Check(validation.IsValid && validation.Count == 40, string.Join("; ", validation.Errors));
            Check(deck.Cards.GetValueOrDefault("32031a") == 1, "Mass form present in starter");
            var s = k.Start(setup);
            var form = MassForm(s);
            Check(s.Cards[form].DefinitionId == "32031a", "Solid starts in play");
            Check(s.Zones[Zone.Hand].Count + s.Zones[Zone.PlayerDeck].Count == 40, "40 non-permanent cards in deck/hand");
            Check(!s.Zones[Zone.Hand].Concat(s.Zones[Zone.PlayerDeck]).Any(c => s.Cards[c].DefinitionId is "32031a" or "32031b"), "Mass form not in hand or deck");

            Check(e.CanUseAbility(s, s.Player.IdentityId), "Phase Control available in alter-ego");
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId)));
            Check(s.Cards[form].DefinitionId == "32031b", "Phase Control flips Solid to Phased");
            Check(!e.CanUseAbility(s, s.Player.IdentityId), "Phase Control is once per round");
            Check(GameEngine.CanChangeForm(s), "Phase Control does not consume turn form change");

            s.TurnUses.Clear();
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.ChangeForm, s.Player.Id)));
            Check(s.Player.Form == Form.Hero && s.Cards[form].DefinitionId == "32031b", "Changed to Hero form");
            s = Start();
            form = MassForm(s);
            var rumble = k.Put(s, "32051", Zone.Upgrades);
            s.Cards[rumble].Ready = true;
            s = k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            Check(!s.Cards[s.Player.IdentityId].Ready && s.Window?.Kind == WindowKind.HeroAttackResolved && e.InterruptOptions(s).Contains(form), "Solid offered after attacking");
            s = Interrupt(s, form);
            Check(s.Cards[form].DefinitionId == "32031b" && s.Window?.Kind == WindowKind.FormChanged && e.InterruptOptions(s).Contains(rumble), "Mass form flip triggers FormChanged for Ready to Rumble");
            s = k.Settle(Interrupt(s, rumble));
            Check(s.Cards[rumble].Zone == Zone.PlayerDiscard && s.Cards[s.Player.IdentityId].Ready, "Ready to Rumble discarded and readies hero");
        });

        Test("Solid generates physical only for Attack or Defense events and flips after attacking or defending", () =>
        {
            var s = Start();
            var form = MassForm(s);
            var airwalk = k.Put(s, "32039", Zone.Hand);
            var lockheed = k.Put(s, "32032", Zone.Hand);
            var surprise = k.Put(s, "32037", Zone.Hand);
            var punch = k.Put(s, "32014", Zone.Hand);
            Check(!e.ResourceAbilities(s, airwalk).Any(a => a.Id == form), "Solid does not pay for thwart events");
            Check(!e.ResourceAbilities(s, lockheed).Any(a => a.Id == form), "Solid does not pay for allies");
            Check(e.ResourceAbilities(s, surprise).Any(a => a.Id == form && a.Symbol == "Physical"), "Solid pays physical for attack events");
            Check(e.ResourceAbilities(s, punch).Any(a => a.Id == form && a.Symbol == "Physical"), "Solid pays physical for defense events");

            var ae = Start(hero: false);
            var aeSurprise = k.Put(ae, "32037", Zone.Hand);
            Check(!e.ResourceAbilities(ae, aeSurprise).Any(a => a.Id == MassForm(ae)), "Solid resource is Hero form only");

            var pay = k.Put(s, "32043", Zone.Hand);
            var hp = s.Villain.Health;
            s = k.Apply(Fresh(s), new(CommandKind.InitiatePlay, s.Player.Id, surprise));
            s = k.Apply(Fresh(s), new(CommandKind.PlayCard, s.Player.Id, surprise, s.Villain.CardId, CardIds: [pay], ResourceAbilityIds: [form]));
            Check(!s.Cards[form].Ready && s.Villain.Health == hp - 3, "Solid exhausted to pay for attack event");
            Check(s.Window?.Kind == WindowKind.HeroAttackResolved && e.InterruptOptions(s).Contains(form), "Solid offered after attack event");
            s = k.Settle(Interrupt(s, form));
            Check(s.Cards[form].DefinitionId == "32031b", "Solid flipped to Phased");

            var d = Start();
            var dForm = MassForm(d);
            k.Top(d, Zone.EncounterDeck, "01104");
            d = ToWindow(e.ActivateEnemy(d, d.Villain.CardId, true), d.Player.IdentityId);
            Check(d.Window?.Kind == WindowKind.HeroDefended && e.InterruptOptions(d).Contains(dForm), "Solid offered after defending");
            d = k.Settle(Interrupt(d, dForm));
            Check(d.Cards[dForm].DefinitionId == "32031b", "Solid flipped to Phased after defending");
        });

        Test("Phased prevents defense and indirect damage, flips back after attack or defense, Powerful Punch and Quick Shift", () =>
        {
            // Basic defense in Phased takes 0 damage and Forced Response flips back to Solid.
            var s = Start();
            var form = MassForm(s);
            s.Cards[form] = s.Cards[form] with { DefinitionId = "32031b" };
            k.Top(s, Zone.EncounterDeck, "01104");
            var hp = s.Player.Health;
            s = k.Settle(e.ActivateEnemy(s, s.Villain.CardId, true), defender: s.Player.IdentityId);
            Check(s.Player.Health == hp && s.Cards[form].DefinitionId == "32031a", "Phased defense takes 0 damage and flips back to Solid");

            // Indirect damage while defending in Phased is routed to allies instead of Shadowcat.
            var ind = Start();
            var indForm = MassForm(ind);
            ind.Cards[indForm] = ind.Cards[indForm] with { DefinitionId = "32031b" };
            var wolverine = k.Put(ind, "32041", Zone.Allies);
            var starshark = Minion(ind, "16137");
            var indHp = ind.Player.Health;
            ind = k.Settle(e.ActivateEnemy(ind, starshark, true), defender: ind.Player.IdentityId);
            Check(ind.Player.Health == indHp && ind.Cards[wolverine].Damage == 1 && ind.Cards[indForm].DefinitionId == "32031a",
                "Indirect damage routed to ally while Shadowcat defends in Phased, then flips back to Solid");

            // Attacking in Phased flips back to Solid via Forced Response without re-triggering Solid in the same window.
            var atk = Start();
            var atkForm = MassForm(atk);
            atk.Cards[atkForm] = atk.Cards[atkForm] with { DefinitionId = "32031b" };
            atk = k.Settle(k.Apply(Fresh(atk), new(CommandKind.Attack, atk.Player.Id, TargetId: atk.Villain.CardId)));
            Check(atk.Cards[atkForm].DefinitionId == "32031a" && atk.Window is null, "Attacking in Phased flips back to Solid");

            // Powerful Punch (32014) in Solid deals 4, flips to Phased before attack damage (0 taken), then flips back to Solid.
            var pp = Start();
            var ppForm = MassForm(pp);
            var punch = k.Put(pp, "32014", Zone.Hand);
            var p1 = k.Put(pp, "32043", Zone.Hand);
            var p2 = k.Put(pp, "32044", Zone.Hand);
            k.Top(pp, Zone.EncounterDeck, "01104");
            var vHp = pp.Villain.Health;
            var pHp = pp.Player.Health;
            pp = Interrupt(e.ActivateEnemy(pp, pp.Villain.CardId, true), punch, p1, p2);
            Check(pp.Villain.Health == vHp - 4 && pp.Window?.Kind == WindowKind.HeroAttackResolved && e.InterruptOptions(pp).Contains(ppForm),
                "Powerful Punch dealt 4 and offers Solid flip");
            pp = k.Settle(Interrupt(pp, ppForm));
            Check(pp.Player.Health == pHp && pp.Cards[ppForm].DefinitionId == "32031a",
                "Powerful Punch flipped to Phased to prevent damage, then Forced Response flipped back to Solid");

            // Quick Shift (32040) in Solid flips to Phased (0 damage) then back to Solid.
            var qs1 = Start();
            var qs1Form = MassForm(qs1);
            var shift1 = k.Put(qs1, "32040", Zone.Hand);
            k.Top(qs1, Zone.EncounterDeck, "01104");
            var qs1Hp = qs1.Player.Health;
            qs1 = Interrupt(e.ActivateEnemy(qs1, qs1.Villain.CardId, true), shift1);
            Check(qs1.Cards[qs1Form].DefinitionId == "32031b", "Quick Shift in Solid flipped to Phased");
            qs1 = k.Settle(qs1);
            Check(qs1.Player.Health == qs1Hp && qs1.Cards[qs1Form].DefinitionId == "32031a",
                "Quick Shift in Solid prevented damage and flipped back to Solid");

            // Quick Shift (32040) in Phased draws 2 cards (0 damage) then flips back to Solid.
            var qs2 = Start();
            var qs2Form = MassForm(qs2);
            qs2.Cards[qs2Form] = qs2.Cards[qs2Form] with { DefinitionId = "32031b" };
            var shift2 = k.Put(qs2, "32040", Zone.Hand);
            k.Top(qs2, Zone.EncounterDeck, "01104");
            var qs2Hp = qs2.Player.Health;
            qs2 = Interrupt(e.ActivateEnemy(qs2, qs2.Villain.CardId, true), shift2);
            Check(qs2.Zones[Zone.Hand].Count == 2, "Quick Shift in Phased drew 2 cards");
            qs2 = k.Settle(qs2);
            Check(qs2.Player.Health == qs2Hp && qs2.Cards[qs2Form].DefinitionId == "32031a",
                "Quick Shift in Phased prevented damage and flipped back to Solid");
        });

        Test("Selective Intangibility, Acute Control and Intangible Interference", () =>
        {
            // Guard ignored -> Acute Control deals 2 damage to the Guard minion.
            var g = Start();
            var guard = Minion(g, "01101");
            var acute = k.Put(g, "32034", Zone.Upgrades);
            g.Cards[acute].Ready = true;
            var surprise = k.Put(g, "32037", Zone.Hand);
            Check(!e.PlayTargets(g, surprise).Contains(g.Villain.CardId), "Solid cannot attack villain past Guard");
            k.Reject(g, new(CommandKind.Attack, g.Player.Id, TargetId: g.Villain.CardId));
            g.Cards[MassForm(g)] = g.Cards[MassForm(g)] with { DefinitionId = "32031b" };
            Check(e.PlayTargets(g, surprise).Contains(g.Villain.CardId), "Phased can attack villain past Guard");
            var vHp = g.Villain.Health;
            g = k.Settle(k.Apply(Fresh(g), new(CommandKind.Attack, g.Player.Id, TargetId: g.Villain.CardId)), choose: _ => "damage");
            Check(g.Villain.Health == vHp - 2 && !g.Cards[acute].Ready && g.Cards[guard].Damage == 2 && g.Cards[MassForm(g)].DefinitionId == "32031a",
                "Attacking villain past Guard triggered Acute Control (2 damage) and flipped back to Solid");

            // Patrol ignored -> Acute Control deals 2 damage to the Patrol minion.
            var p = Start();
            p.MainScheme.Threat = 5;
            var patrol = Minion(p, "16132");
            var pAcute = k.Put(p, "32034", Zone.Upgrades);
            p.Cards[pAcute].Ready = true;
            var airwalk = k.Put(p, "32039", Zone.Hand);
            Check(!e.PlayTargets(p, airwalk).Contains(p.MainScheme.CardId), "Solid cannot thwart main scheme past Patrol");
            p.Cards[MassForm(p)] = p.Cards[MassForm(p)] with { DefinitionId = "32031b" };
            p = k.Settle(k.Apply(Fresh(p), new(CommandKind.Thwart, p.Player.Id, TargetId: p.MainScheme.CardId)), choose: _ => "damage");
            Check(p.MainScheme.Threat == 3 && !p.Cards[pAcute].Ready && p.Cards[patrol].Damage == 2,
                "Thwarting main scheme past Patrol triggered Acute Control (2 damage)");

            // Crisis ignored -> Intangible Interference removes 2 threat from the Crisis side scheme.
            var c = Start();
            c.MainScheme.Threat = 5;
            var crisis = k.Put(c, "01108", Zone.SideSchemes);
            c.Cards[crisis].Counters["threat"] = 2;
            var interference = k.Put(c, "32035", Zone.Upgrades);
            c.Cards[interference].Ready = true;
            var cAirwalk = k.Put(c, "32039", Zone.Hand);
            Check(!e.PlayTargets(c, cAirwalk).Contains(c.MainScheme.CardId), "Solid cannot thwart main scheme past Crisis");
            c.Cards[MassForm(c)] = c.Cards[MassForm(c)] with { DefinitionId = "32031b" };
            c = k.Settle(k.Apply(Fresh(c), new(CommandKind.Thwart, c.Player.Id, TargetId: c.MainScheme.CardId)), choose: _ => "thwart");
            Check(c.MainScheme.Threat == 3 && !c.Cards[interference].Ready && c.Cards[crisis].Zone == Zone.EncounterDiscard,
                "Thwarting main scheme past Crisis triggered Intangible Interference and defeated Crowd Control");
        });

        Test("Lockheed, Kitty's Room, Phased and Confused, Shadowcat Surprise, Phased Strike and Airwalk", () =>
        {
            // Lockheed (32032): Solid 2 damage / Phased 2 threat.
            var l1 = Start();
            var vh = l1.Villain.Health;
            l1 = Play(l1, k.Put(l1, "32032", Zone.Hand), payment: [k.Put(l1, "32052", Zone.Hand)],
                choose: x => x.Decision!.Options.FirstOrDefault(o => o.Value == "damage")?.Value ?? l1.Villain.CardId);
            Check(l1.Villain.Health == vh - 2, "Lockheed in Solid deals 2 damage");
            var l2 = Start();
            l2.Cards[MassForm(l2)] = l2.Cards[MassForm(l2)] with { DefinitionId = "32031b" };
            l2.MainScheme.Threat = 5;
            l2 = Play(l2, k.Put(l2, "32032", Zone.Hand), payment: [k.Put(l2, "32052", Zone.Hand)],
                choose: x => x.Decision!.Options.FirstOrDefault(o => o.Value == "threat")?.Value ?? l2.MainScheme.CardId);
            Check(l2.MainScheme.Threat == 3, "Lockheed in Phased removes 2 threat");

            // Kitty's Room (32033): Alter-Ego only, Solid heal 2 / Phased draw 1.
            var r = Start();
            var room = k.Put(r, "32033", Zone.Supports);
            r.Cards[room].Ready = true;
            r.Player.Health = 5;
            Check(!e.CanUseAbility(r, room), "Kitty's Room unusable in Hero form");
            r.TurnUses.Remove("change-form");
            r = k.Settle(k.Apply(Fresh(r), new(CommandKind.ChangeForm, r.Player.Id)));
            Check(e.CanUseAbility(r, room), "Kitty's Room usable in Alter-Ego when damaged in Solid");
            r = k.Apply(Fresh(r), new(CommandKind.UseAbility, r.Player.Id, room));
            Check(r.Player.Health == 7 && !r.Cards[room].Ready, "Kitty's Room healed 2 in Solid");
            r.Cards[room].Ready = true;
            r.Cards[MassForm(r)] = r.Cards[MassForm(r)] with { DefinitionId = "32031b" };
            r = k.Apply(Fresh(r), new(CommandKind.UseAbility, r.Player.Id, room));
            Check(r.Zones[Zone.Hand].Count == 1 && !r.Cards[room].Ready, "Kitty's Room drew 1 in Phased");

            // Phased and Confused (32036): Hero form only, max 1 per enemy, stun has priority, replaces attack & confuses.
            var pcAe = Start(hero: false);
            var pacAe = k.Put(pcAe, "32036", Zone.Hand);
            k.Put(pcAe, "32052", Zone.Hand);
            k.Put(pcAe, "32053", Zone.Hand);
            Check(!e.CanPlay(pcAe, pacAe, out _), "Phased and Confused is Hero form only");

            var pc = Start();
            var pac1 = k.Put(pc, "32036", Zone.Hand);
            var pac2 = k.Put(pc, "32036", Zone.Hand);
            pc = Play(pc, pac1, pc.Villain.CardId, [k.Put(pc, "32052", Zone.Hand), k.Put(pc, "32053", Zone.Hand)]);
            Check(pc.Cards[pac1].Zone == Zone.Upgrades && pc.Cards[pac1].AttachedTo == pc.Villain.CardId, "Attached to villain");
            k.Put(pc, "32054", Zone.Hand);
            k.Put(pc, "32043", Zone.Hand);
            Check(!e.PlayTargets(pc, pac2).Contains(pc.Villain.CardId), "Max 1 Phased and Confused per enemy");
            pc.Villain.Status.Stunned = 1;
            var pcHp = pc.Player.Health;
            pc = k.Settle(e.ActivateEnemy(pc, pc.Villain.CardId, true));
            Check(pc.Villain.Status.Stunned == 0 && pc.Villain.Status.Confused == 0 && pc.Cards[pac1].Zone == Zone.Upgrades && pc.Player.Health == pcHp,
                "Stun has priority over Phased and Confused");
            pc = k.Settle(e.ActivateEnemy(pc, pc.Villain.CardId, true));
            Check(pc.Cards[pac1].Zone == Zone.PlayerDiscard && pc.Villain.Status.Confused == 1 && pc.Player.Health == pcHp,
                "Phased and Confused replaces attack, discards itself and confuses enemy");

            // Shadowcat Surprise (32037): 3 damage + ready, stunned cancels ready too.
            var ss = Start();
            Operations.Exhaust(ss, ss.Player.IdentityId);
            vh = ss.Villain.Health;
            ss = Play(ss, k.Put(ss, "32037", Zone.Hand), ss.Villain.CardId, [k.Put(ss, "32052", Zone.Hand)]);
            Check(ss.Villain.Health == vh - 3 && ss.Cards[ss.Player.IdentityId].Ready, "Shadowcat Surprise dealt 3 and readied hero");
            Operations.Exhaust(ss, ss.Player.IdentityId);
            ss.Player.Status.Stunned = 1;
            vh = ss.Villain.Health;
            ss = Play(ss, k.Put(ss, "32037", Zone.Hand), ss.Villain.CardId, [k.Put(ss, "32053", Zone.Hand)]);
            Check(ss.Player.Status.Stunned == 0 && ss.Villain.Health == vh && !ss.Cards[ss.Player.IdentityId].Ready,
                "Stunned cancels Shadowcat Surprise damage and ready");

            // Phased Strike (32038): 6 damage, in Phased discards attachment with Hero Action / Hero Response.
            var ps1 = Start();
            var horn1 = k.Put(ps1, "01100", Zone.Attachments);
            ps1.Cards[horn1].AttachedTo = ps1.Villain.CardId;
            vh = ps1.Villain.Health;
            ps1 = Play(ps1, k.Put(ps1, "32038", Zone.Hand), ps1.Villain.CardId, [k.Put(ps1, "32052", Zone.Hand), k.Put(ps1, "32053", Zone.Hand)]);
            Check(ps1.Villain.Health == vh - 6 && ps1.Cards[horn1].Zone == Zone.Attachments, "Phased Strike in Solid deals 6 and leaves attachment");

            var ps2 = Start();
            ps2.Cards[MassForm(ps2)] = ps2.Cards[MassForm(ps2)] with { DefinitionId = "32031b" };
            var horn2 = k.Put(ps2, "01100", Zone.Attachments);
            ps2.Cards[horn2].AttachedTo = ps2.Villain.CardId;
            var charge = k.Put(ps2, "01099", Zone.Attachments);
            ps2.Cards[charge].AttachedTo = ps2.Villain.CardId;
            vh = ps2.Villain.Health;
            var strike2 = k.Put(ps2, "32038", Zone.Hand);
            var psPay1 = k.Put(ps2, "32052", Zone.Hand);
            var psPay2 = k.Put(ps2, "32053", Zone.Hand);
            ps2 = k.Apply(Fresh(ps2), new(CommandKind.InitiatePlay, ps2.Player.Id, strike2, ps2.Villain.CardId));
            ps2 = k.Apply(Fresh(ps2), new(CommandKind.PlayCard, ps2.Player.Id, strike2, ps2.Villain.CardId, CardIds: [psPay1, psPay2]));
            // Resolve any HeroAttackResolved/Phased Forced Response first if needed, to reach the Phased Strike discard decision.
            while (ps2.Decision is null && (ps2.Acknowledgment is not null || ps2.Window is not null))
                ps2 = ps2.Acknowledgment is not null ? k.Ack(Fresh(ps2)) : k.Apply(Fresh(ps2), new(CommandKind.Interrupt, ps2.Player.Id, DecisionId: ps2.Window!.Id));
            Check(ps2.Decision is not null && ps2.Decision.Options.Any(o => o.Value == horn2) && !ps2.Decision.Options.Any(o => o.Value == charge),
                "Phased Strike offers only Hero Action/Response attachment");
            ps2 = k.Settle(k.Choose(Fresh(ps2), horn2));
            Check(ps2.Villain.Health == vh - 6 && ps2.Cards[horn2].Zone == Zone.EncounterDiscard && ps2.Cards[charge].Zone == Zone.Attachments,
                "Phased Strike in Phased dealt 6 and discarded Enhanced Ivory Horn");

            // Airwalk (32039): 2 threat in Solid, 4 in Phased.
            var aw = Start();
            aw.MainScheme.Threat = 10;
            aw = Play(aw, k.Put(aw, "32039", Zone.Hand), aw.MainScheme.CardId, [k.Put(aw, "32052", Zone.Hand)]);
            Check(aw.MainScheme.Threat == 8, "Airwalk removes 2 threat in Solid");
            aw.Cards[MassForm(aw)] = aw.Cards[MassForm(aw)] with { DefinitionId = "32031b" };
            aw = Play(aw, k.Put(aw, "32039", Zone.Hand), aw.MainScheme.CardId, [k.Put(aw, "32053", Zone.Hand)]);
            Check(aw.MainScheme.Threat == 4, "Airwalk removes 4 threat in Phased");
        });

        Test("Permanently Phased flips to Phased, blocks attack, defense and mass form flip, and Alter-Ego Action removes it", () =>
        {
            var s = Start();
            var form = MassForm(s);
            var ob = k.Put(s, "32055", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, ob));
            Check(s.Zones[Zone.Supports].Contains(ob) && s.Cards[form].DefinitionId == "32031b", "Permanently Phased flips Solid to Phased on reveal");
            Check(!GameEngine.CanAttack(s), "Blocks basic attack");
            k.Reject(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
            var surprise = k.Put(s, "32037", Zone.Hand);
            k.Put(s, "32052", Zone.Hand);
            Check(!e.CanPlay(s, surprise, out _), "Blocks attack events");

            var atk = e.ActivateEnemy(Fresh(s), s.Villain.CardId, true);
            while (atk.Acknowledgment is not null) atk = k.Ack(Fresh(atk));
            Check(atk.Activation?.AwaitingDefender == true && !e.Defenders(atk).Contains(atk.Player.IdentityId), "Blocks identity defending");

            s.TurnUses.Clear();
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.ChangeForm, s.Player.Id)));
            Check(!e.CanUseAbility(s, s.Player.IdentityId), "Phase Control blocked while Permanently Phased is in play");
            Check(e.CanUseAbility(s, ob), "Permanently Phased Alter-Ego Action available");
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, ob)));
            Check(s.Cards[ob].Zone == Zone.Removed && !s.Cards[s.Player.IdentityId].Ready && e.CanUseAbility(s, s.Player.IdentityId),
                "Permanently Phased removed from game, identity exhausted, mass form flip unblocked");
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, s.Player.IdentityId)));
            Check(s.Cards[form].DefinitionId == "32031a", "Phase Control can flip mass form again");
        });

        Test("White Queen nemesis set: continuous confused, Hellfire Club, Hellfire Pawn and Telepathic Restraint", () =>
        {
            // White Queen (32056): continuous confused (re-applied after thwart attempt; steady gets 2; removed after defeat), Villainous, boost confuses.
            var s = Start();
            s.MainScheme.Threat = 5;
            var wq = k.Put(s, "32056", Zone.EncounterDeck);
            s = k.Settle(e.RevealEncounter(s, wq));
            Check(s.Zones[Zone.Minions].Contains(wq) && s.Player.Status.Confused == 1, "White Queen confuses engaged player");
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)));
            Check(s.MainScheme.Threat == 5 && s.Player.Status.Confused == 1, "Continuous confused persists after thwart attempt");
            Operations.Ready(s, s.Player.IdentityId);
            s = k.Settle(Play(s, k.Put(s, "32038", Zone.Hand), wq, [k.Put(s, "32052", Zone.Hand), k.Put(s, "32053", Zone.Hand)]));
            Check(s.Cards[wq].Zone == Zone.EncounterDiscard && s.Player.Status.Confused == 1, "Confused remains after White Queen defeated until removed");
            s = k.Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: s.MainScheme.CardId)));
            Check(s.Player.Status.Confused == 0, "Confused removed by thwart once White Queen is gone");

            // Steady hero with White Queen gets 2 confused cards.
            var st = Start();
            k.Put(st, "31024", Zone.Upgrades);
            var wqSt = k.Put(st, "32056", Zone.EncounterDeck);
            st = k.Settle(e.RevealEncounter(st, wqSt));
            Check(st.Player.Status.ConfuseCards == 2 && st.Player.Status.Confused == 2 && st.Player.Status.HeldConfuse == 0,
                "Steady hero gets 2 confused status cards from White Queen");

            // White Queen Villainous (gets boost card) & Boost (confuses).
            var wb = Start();
            var wq2 = Minion(wb, "32056");
            var vBoost = k.Top(wb, Zone.EncounterDeck, "01104");
            wb = k.Settle(e.ActivateEnemy(wb, wq2, true));
            Check(wb.Cards[vBoost].Zone == Zone.EncounterDiscard, "White Queen Villainous deals and discards a boost card");
            k.Top(wb, Zone.EncounterDeck, "32056");
            wb = k.Settle(e.ActivateEnemy(wb, wb.Villain.CardId, true));
            Check(wb.Player.Status.Confused == 1, "White Queen boost confuses");

            // The Hellfire Club (32057): When Defeated puts Hellfire Pawn (32058) into play.
            var hc = Start();
            var club = k.Put(hc, "32057", Zone.EncounterDeck);
            hc = k.Settle(e.RevealEncounter(hc, club));
            Check(hc.Zones[Zone.SideSchemes].Contains(club) && hc.Cards[club].Counters["threat"] == 2, "The Hellfire Club enters with 2 threat");
            hc = k.Settle(k.Apply(Fresh(hc), new(CommandKind.Thwart, hc.Player.Id, TargetId: club)));
            Check(hc.Cards[club].Zone == Zone.EncounterDiscard && hc.Zones[Zone.Minions].Any(m => hc.Cards[m].DefinitionId == "32058"),
                "Defeating The Hellfire Club puts Hellfire Pawn into play");

            // Hellfire Pawn (32058): Guard, Patrol, Surge, Boost puts it into play.
            var hp = Start();
            k.Top(hp, Zone.EncounterDeck, "01104");
            var pawn = k.Top(hp, Zone.EncounterDeck, "32058");
            hp = k.Settle(e.RevealEncounter(hp, pawn));
            Check(hp.Zones[Zone.Minions].Contains(pawn) && e.HasKeyword(hp, pawn, Keyword.Guard) && e.HasKeyword(hp, pawn, Keyword.Patrol)
                && hp.Zones[Zone.EncounterDiscard].Any(c => hp.Cards[c].DefinitionId == "01104"),
                "Hellfire Pawn has Guard, Patrol and Surge");
            var pawnBoost = k.Top(hp, Zone.EncounterDeck, "32058");
            hp = k.Settle(e.ActivateEnemy(hp, hp.Villain.CardId, true));
            Check(hp.Zones[Zone.Minions].Contains(pawnBoost), "Hellfire Pawn boost puts it into play engaged with you");

            // Telepathic Restraint (32059): continuous stunned, Action ([mental][mental]) discards it.
            var tr = Start();
            var restraint = k.Put(tr, "32059", Zone.EncounterDeck);
            tr = k.Settle(e.RevealEncounter(tr, restraint));
            Check(tr.Zones[Zone.Attachments].Contains(restraint) && tr.Cards[restraint].AttachedTo == tr.Player.IdentityId && tr.Player.Status.Stunned == 1,
                "Telepathic Restraint attaches to identity and stuns");
            tr = k.Settle(k.Apply(Fresh(tr), new(CommandKind.Attack, tr.Player.Id, TargetId: tr.Villain.CardId)));
            Check(tr.Player.Status.Stunned == 1, "Continuous stunned re-applied after attack attempt");
            Check(!e.CanUseAbility(tr, restraint), "Telepathic Restraint Action requires [mental][mental]");
            var genius = k.Put(tr, "32053", Zone.Hand);
            Check(e.CanUseAbility(tr, restraint), "Telepathic Restraint Action available with Genius");
            tr = k.Apply(Fresh(tr), new(CommandKind.UseAbility, tr.Player.Id, restraint));
            tr = k.Settle(k.Apply(Fresh(tr), new(CommandKind.PlayCard, tr.Player.Id, restraint, CardIds: [genius])));
            Check(tr.Cards[restraint].Zone == Zone.EncounterDiscard, "Telepathic Restraint discarded");
            Operations.Ready(tr, tr.Player.IdentityId);
            tr = k.Settle(k.Apply(Fresh(tr), new(CommandKind.Attack, tr.Player.Id, TargetId: tr.Villain.CardId)));
            Check(tr.Player.Status.Stunned == 0, "Remaining stun consumed once Telepathic Restraint is gone");
            Operations.Ready(tr, tr.Player.IdentityId);
            var trVh = tr.Villain.Health;
            tr = k.Settle(k.Apply(Fresh(tr), new(CommandKind.Attack, tr.Player.Id, TargetId: tr.Villain.CardId)));
            Check(tr.Villain.Health == trVh - 2, "Can attack normally once Telepathic Restraint and stun are gone");
        });

        Test("Checkpoint round-trip at pauses keeps decisions and resolves identically", () =>
        {
            // Pause 1: Quick Shift (AttackInitiated window).
            var q = Start();
            var shift = k.Put(q, "32040", Zone.Hand);
            k.Top(q, Zone.EncounterDeck, "01104");
            q = e.ActivateEnemy(q, q.Villain.CardId, true);
            Check(q.Window?.Kind == WindowKind.AttackInitiated && e.InterruptOptions(q).Contains(shift), "Quick Shift pause");
            var qCp = e.Checkpoint(q);
            var qRestored = e.Restore(qCp);
            Check(e.Checkpoint(qRestored) == qCp, "Quick Shift checkpoint round-trips");
            Check(e.Checkpoint(k.Settle(Interrupt(q, shift))) == e.Checkpoint(k.Settle(Interrupt(qRestored, shift))),
                "Quick Shift resolves identically after restore");

            // Pause 2: Phased Strike attachment discard decision.
            var ps = Start();
            ps.Cards[MassForm(ps)] = ps.Cards[MassForm(ps)] with { DefinitionId = "32031b" };
            var horn = k.Put(ps, "01100", Zone.Attachments);
            ps.Cards[horn].AttachedTo = ps.Villain.CardId;
            var strike = k.Put(ps, "32038", Zone.Hand);
            var pay1 = k.Put(ps, "32052", Zone.Hand);
            var pay2 = k.Put(ps, "32053", Zone.Hand);
            ps = k.Apply(ps, new(CommandKind.InitiatePlay, ps.Player.Id, strike, ps.Villain.CardId));
            ps = k.Apply(ps, new(CommandKind.PlayCard, ps.Player.Id, strike, ps.Villain.CardId, CardIds: [pay1, pay2]));
            while (ps.Decision is null && (ps.Acknowledgment is not null || ps.Window is not null))
                ps = ps.Acknowledgment is not null ? k.Ack(ps) : k.Apply(ps, new(CommandKind.Interrupt, ps.Player.Id, DecisionId: ps.Window!.Id));
            Check(ps.Decision is not null, "Phased Strike discard decision pause");
            var psCp = e.Checkpoint(ps);
            var psRestored = e.Restore(psCp);
            Check(e.Checkpoint(psRestored) == psCp, "Phased Strike checkpoint round-trips");
            Check(e.Checkpoint(k.Settle(k.Choose(ps, horn))) == e.Checkpoint(k.Settle(k.Choose(psRestored, horn))),
                "Phased Strike resolves identically after restore");

            // Pause 3: Acute Control offer on GuardIgnored.
            var ac = Start();
            ac.Cards[MassForm(ac)] = ac.Cards[MassForm(ac)] with { DefinitionId = "32031b" };
            Minion(ac, "01101");
            var acute = k.Put(ac, "32034", Zone.Upgrades);
            ac.Cards[acute].Ready = true;
            ac = k.Apply(ac, new(CommandKind.Attack, ac.Player.Id, TargetId: ac.Villain.CardId));
            while (ac.Decision is null && (ac.Acknowledgment is not null || ac.Window is not null))
                ac = ac.Acknowledgment is not null ? k.Ack(ac) : k.Apply(ac, new(CommandKind.Interrupt, ac.Player.Id, DecisionId: ac.Window!.Id));
            Check(ac.Decision is not null, "Acute Control offer pause");
            var acCp = e.Checkpoint(ac);
            var acRestored = e.Restore(acCp);
            Check(e.Checkpoint(acRestored) == acCp, "Acute Control checkpoint round-trips");
            Check(e.Checkpoint(k.Settle(k.Choose(ac, "damage"))) == e.Checkpoint(k.Settle(k.Choose(acRestored, "damage"))),
                "Acute Control resolves identically after restore");
        });

        Test("fuzz across Mutant Genesis, Rhino, Klaw and three players", () =>
        {
            var fuzzer = new Fuzzer(e);
            var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup>
            {
                setup,
                setup with { Scenario = "klaw", Difficulty = "expert" },
                setup with { Seats = [new SeatSetup("colossus", "colossus-protection"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] }
            };
            foreach (var scenario in new[] { "sabretooth", "project-wideawake", "master-mold", "mansion-attack", "magneto" })
                setups.Add(setup with { Scenario = scenario, Modules = e.Catalog.ScenarioModules[scenario][0] });
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C147_SEEDS") ?? "6");
            foreach (var game in setups)
                for (uint seed = 1; seed <= seeds; seed++)
                {
                    var r = fuzzer.Play(game, seed, coverage);
                    Check(r.Passed, $"{Kit.Name(game)} seats {game.Seats?.Count ?? 0} seed {seed}: {r.Failure}");
                }
        });
    }
}
