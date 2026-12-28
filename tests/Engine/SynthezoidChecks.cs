using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class SynthezoidChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        void Test(string name, Action run) => tests.Add(("C25 " + name, () => { run(); return Task.CompletedTask; }));
        var k = new Kit(e);

        GameSetup Setup(string leader, string first, string second, string identity = "spider-man", string deck = "spider-man-justice-core", string difficulty = "standard") =>
            GameSetup.Default with
            {
                Identity = identity,
                Deck = deck,
                Scenario = leader,
                Difficulty = difficulty,
                Modules = e.Catalog.Scenarios[leader].DefaultModules,
                MainSchemeStage1 = first,
                MainSchemeStage2 = second
            };

        GameState Start(string id, GameSetup setup)
        {
            var s = e.Create(id, 57, setup: setup);
            s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            return k.Settle(s);
        }

        GameState Reveal(GameState s, params string[] cards)
        {
            foreach (var code in cards)
            {
                var id = k.Put(s, code, Zone.Resolving);
                s.Queue.Add(new(EffectKind.RevealCard, id));
            }
            if (s.Phase == Phase.Mulligan) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            else s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            var checkpoint = e.Checkpoint(s);
            var resolved = k.Settle(e.Restore(checkpoint));
            Kit.Check(e.Checkpoint(resolved) == e.Checkpoint(k.Settle(e.Restore(checkpoint))), "Encounter replay");
            return resolved;
        }

        Test("C25.1 She-Hulk setup, alter-ego to hero damage, Tiny-to-Giant exclusion (Q4 #372), and title isolation", () =>
        {
            var s = Start("c25-sh-ant", Setup("she-hulk-villain", "Enforce The Law", "Mighty Avengers", "ant-man", "ant-man-leadership"));
            Kit.Check(s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == "57007" && s.Cards[c].AttachedTo == s.Villain.CardId),
                "Setup attaches Superhuman Strength to She-Hulk");
            Kit.Check(s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == "57012"),
                "Setup reveals Legal Practice");
            Kit.Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Steady), "Enforce the Law grants Steady");

            // Alter-ego -> Tiny (Hero): She-Hulk deals 1 damage.
            var hp0 = s.Player.Health;
            var tiny = e.FormTargets(s).First(f => e.FormMode(f) == "Tiny");
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id, TargetId: tiny)));
            Kit.Check(s.Player.Health == hp0 - 1, $"Alter-ego to Tiny deals 1 damage (was {hp0}, now {s.Player.Health})");

            // Tiny -> Giant (Hero -> Hero): must NOT trigger She-Hulk's alter-ego-to-hero Forced Response (Q4 #372).
            s.TurnUses.Remove("change-form");
            var giant = e.FormTargets(s).First(f => e.FormMode(f) == "Giant");
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id, TargetId: giant)));
            Kit.Check(s.Player.Health == hp0 - 1, $"Tiny to Giant must not trigger She-Hulk (still {hp0 - 1}, got {s.Player.Health})");

            // She-Hulk hero can face She-Hulk Leader in cooperative play.
            var sh = Start("c25-sh-vs-sh", Setup("she-hulk-villain", "Enforce The Law", "Mighty Avengers", "she-hulk", "she-hulk-aggression-core"));
            Kit.Check(sh.Villain.CardId != sh.Player.IdentityId && e.Definition(sh, sh.Villain.CardId).Id == "57001",
                "She-Hulk hero faces She-Hulk Leader");
        });

        Test("C25.1 She-Hulk attachments, treacheries, Legal Practice, and Mighty Avengers ATK bonus", () =>
        {
            // Legal Practice blocks hero thwart, allows Alter-Ego Response after changing form.
            var s = Start("c25-sh-lp", Setup("she-hulk-villain", "Enforce The Law", "Mighty Avengers"));
            var lp = s.Zones[Zone.SideSchemes].Single(c => s.Cards[c].DefinitionId == "57012");
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id))); // to Hero
            k.Reject(s, new(CommandKind.Thwart, s.Player.Id, TargetId: lp));
            s.TurnUses.Remove("change-form");
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)); // back to Alter-Ego -> FormChanged window offers Legal Practice
            Kit.Check(s.Window is { Kind: WindowKind.FormChanged } && e.InterruptOptions(s).Contains(lp),
                "Alter-Ego Response on Legal Practice offered after changing form");
            var cp = e.Checkpoint(s);
            s = k.Settle(k.Apply(e.Restore(cp), new(CommandKind.Interrupt, s.Player.Id, SourceId: lp, DecisionId: s.Window!.Id)));
            Kit.Check(!s.Cards[s.Player.IdentityId].Ready && !s.Zones[Zone.SideSchemes].Contains(lp),
                "Exhausting identity removes 3 threat and defeats Legal Practice");

            // Mighty Avengers (+1 ATK defended, +2 ATK undefended) works on both She-Hulk and Iron Man leaders.
            foreach (var leader in new[] { "she-hulk-villain", "iron-man-villain" })
            {
                var m = Start("c25-ma-" + leader, Setup(leader, "Enforce The Law", "Mighty Avengers"));
                foreach (var a in m.Zones[Zone.Attachments].ToList()) Move(m, a, Zone.EncounterDiscard);
                m.MainScheme.Threat = m.MainScheme.Limit;
                m.Queue.Add(new(EffectKind.CompleteScheme, m.MainScheme.CardId));
                // Reveal 57020 (Justice Like Lightning, no minions -> leader attacks with no boost) while flipping to Hero
                var baseAtk = e.Definition(m, m.Villain.CardId).Attack;
                var hpBefore = m.Player.Health;
                m = Reveal(m, "57020");
                Kit.Check(m.Cards[m.MainScheme.CardId].DefinitionId == "57006b", $"{leader} advances to Mighty Avengers");
                var flipDmg = leader == "she-hulk-villain" ? 1 : 0;
                Kit.Check(m.Player.Health == hpBefore - flipDmg - (baseAtk + 2),
                    $"{leader} undefended attack on Mighty Avengers deals {baseAtk + 2} (total dmg {hpBefore - m.Player.Health})");
            }

            // Gamma Slam discards highest-cost ally/support and places threat equal to cost.
            var g = Start("c25-sh-slam", Setup("she-hulk-villain", "Enforce The Law", "Mighty Avengers"));
            var mansion = k.Put(g, "01091", Zone.Supports); // Avengers Mansion cost 4
            var threatBefore = g.MainScheme.Threat;
            g = Reveal(g, "57011");
            Kit.Check(!g.Zones[Zone.Supports].Contains(mansion) && g.MainScheme.Threat == threatBefore + 4,
                "Gamma Slam discards highest-cost support and places 4 threat");

            // Ground Stomp exhausts all ready characters.
            var gs = Start("c25-sh-stomp", Setup("she-hulk-villain", "Enforce The Law", "Mighty Avengers"));
            gs = Reveal(gs, "57010");
            Kit.Check(!gs.Cards[gs.Player.IdentityId].Ready, "Ground Stomp exhausts identity");
        });

        Test("C25.1 Registration modulars: S.H.I.E.L.D. Ops, Thunderbolts, Taskmaster (incl. AoS pool), Deadly Duo", () =>
        {
            // S.H.I.E.L.D. Ops: Homeland Security makes first minion revealed each round gain surge.
            var s = Start("c25-reg-mods", GameSetup.Default with { Modules = ["shield_ops"] });
            var hs = k.Put(s, "57016", Zone.SideSchemes);
            s.Cards[hs].Counters["threat"] = 3;
            var deckBefore = s.Zones[Zone.EncounterDeck].Count;
            s = Reveal(s, "57013"); // S.H.I.E.L.D. Operator: +2 threat AND first minion surge
            Kit.Check(s.Zones[Zone.EncounterDeck].Count < deckBefore, "Homeland Security grants surge to first minion revealed");
            var overwatch = Reveal(Start("c25-so", GameSetup.Default with { Modules = ["shield_ops"] }), "57014");
            Kit.Check(overwatch.Villain.Status.Tough > 0, "Strategic Overwatch gives enemy leader Tough");

            // Thunderbolts: The Thunderbolts blocks threat removal while a Thunderbolt minion is in play.
            var tb = Start("c25-tb", GameSetup.Default with { Modules = ["thunderbolts_modular"] });
            var tbScheme = k.Put(tb, "57021", Zone.SideSchemes);
            tb.Cards[tbScheme].Counters["threat"] = 4;
            tb = k.Settle(k.Apply(tb, new(CommandKind.ChangeForm, tb.Player.Id)));
            Kit.Check(e.SchemeTargets(tb).Contains(tbScheme), "The Thunderbolts can be thwarted with no Thunderbolt minion");
            k.Put(tb, "57017", Zone.Minions); // Atlas (Thunderbolt)
            Kit.Check(!e.SchemeTargets(tb).Contains(tbScheme), "The Thunderbolts blocks threat removal while Thunderbolt minion in play");

            // Taskmaster: Taskmaster's Shield prefers Taskmaster and reduces damage by 1; AoS Thunderbolts accepts taskmaster_modular.
            var tm = Start("c25-tm", GameSetup.Default with { Modules = ["taskmaster_modular"] });
            var task = k.Put(tm, "57022", Zone.Minions);
            tm = Reveal(tm, "57024"); // Taskmaster's Shield attaches to Taskmaster
            var shield = k.Find(tm, "57024");
            Kit.Check(tm.Cards[shield].AttachedTo == task, "Taskmaster's Shield prefers Taskmaster");
            tm.Cards[task].Status.Tough = 0;
            tm = k.Settle(k.Apply(tm, new(CommandKind.Attack, tm.Player.Id, TargetId: task))); // Spider-Man 2 ATK -> reduced to 1 by Taskmaster's Shield
            Kit.Check(tm.Cards[task].Damage == 1, $"Taskmaster's Shield reduces 2 ATK to 1 damage (got {tm.Cards[task].Damage})");
            Kit.Check(e.Catalog.Offers(GameSetup.Default with { Scenario = "thunderbolts", Modules = ["gravitational_pull", "taskmaster_modular"] }),
                "AoS Thunderbolts scenario accepts Taskmaster (Civil War)");

            // Deadly Duo: Mad Jack's Platform +4 HP & stalwart.
            var dd = Start("c25-dd", GameSetup.Default with { Modules = ["deadly_duo"] });
            var jester = k.Put(dd, "57027", Zone.Minions);
            var baseHp = e.Value(dd, jester, Stat.HitPoints);
            dd = Reveal(dd, "57029");
            Kit.Check(e.Value(dd, jester, Stat.HitPoints) == baseHp + 4 && e.HasKeyword(dd, jester, Keyword.Stalwart),
                "Mad Jack's Platform grants +4 HP and Stalwart");
        });

        Test("C25.1 She-Hulk and Registration modulars play to completion (fuzz)", () =>
            RegistrationChecks.Games(e.Catalog, "she-hulk-villain"));

        Test("C25.2 Vision setup, Dense/Intangible flip after step 1, Mass Increase, Density Control, and title isolation", () =>
        {
            var s = Start("c25-vis-setup", Setup("vision-villain", "Protect Secret Identities", "Expose Overreach", "vision", "vision-protection"));
            var mf = s.Zones[Zone.Attachments].Single(c => s.Cards[c].DefinitionId == "57046a" && s.Cards[c].AttachedTo == s.Villain.CardId);
            Kit.Check(s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId == "57054"), "Setup reveals Just Passing Through");
            Kit.Check(s.Cards[s.Villain.CardId].DefinitionId == "57040" && s.Cards[s.Player.IdentityId].DefinitionId == "26001b",
                "Vision hero faces Vision Leader without collision");
            // Ensure 57046b is NOT duplicated in the encounter deck.
            Kit.Check(!s.Cards.Values.Any(c => c.DefinitionId == "57046b"), "Intangible back face is not a separate encounter card");

            // End turn -> Villain Phase Step 1 flips Dense -> Intangible AND Protect Secret Identities discards top 3 of player deck.
            var deckBefore = s.Zones[Zone.PlayerDeck].Count;
            s = k.Settle(k.EndTurn(s));
            Kit.Check(s.Cards[mf].DefinitionId == "57046b", $"Step 1 flipped Vision mass form to Intangible (got {s.Cards[mf].DefinitionId})");
            Kit.Check(s.Zones[Zone.PlayerDeck].Count < deckBefore, "Protect Secret Identities discarded top 3 cards after step 1");

            // Intangible reduces damage Vision takes by 1 (flip Vision hero's own mass form to Dense so he can attack for 4 -> 3).
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var heroMassForm = s.Zones[Zone.Upgrades].Single(c => s.Cards[c].DefinitionId is "26002a" or "26002b");
            if (s.Cards[heroMassForm].DefinitionId == "26002a")
                s = k.Settle(k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, SourceId: s.Player.IdentityId)));
            var vhp = s.Villain.Health;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId))); // Vision hero 2 ATK (Dense) -> reduced to 1
            Kit.Check(s.Villain.Health == vhp - 1, $"Intangible reduces 2 ATK to 1 damage (lost {vhp - s.Villain.Health})");

            // Mass Increase while Dense prevents attack damage, stuns attacker, and discards itself.
            var mi2 = Start("c25-vis-mi2", Setup("vision-villain", "Protect Secret Identities", "Expose Overreach"));
            mi2 = Reveal(mi2, "57049"); // flips AE -> Hero and attaches Mass Increase while Dense
            var miHp = mi2.Villain.Health;
            mi2 = k.Settle(k.Apply(mi2, new(CommandKind.Attack, mi2.Player.Id, TargetId: mi2.Villain.CardId)));
            Kit.Check(mi2.Villain.Health == miHp && mi2.Player.Status.Stunned > 0 && !mi2.Zones[Zone.Attachments].Any(c => mi2.Cards[c].DefinitionId == "57049"),
                "Mass Increase prevents attack damage while Dense, stuns attacker, and discards");
        });

        Test("C25.2 Expose Overreach + Make the Call (Q4 #599), Moon Knight RRG v1.8 erratum, Spellcasting, Blood Debt", () =>
        {
            // Expose Overreach exhausts allies entering play, including via Make the Call (Q4 #599).
            var eo = Start("c25-eo-mtc", Setup("vision-villain", "Protect Secret Identities", "Expose Overreach", "captain-marvel", "captain-marvel-leadership-core"));
            eo.MainScheme.Threat = eo.MainScheme.Limit;
            eo.Queue.Add(new(EffectKind.CompleteScheme, eo.MainScheme.CardId));
            eo = k.Settle(k.Apply(eo, new(CommandKind.ChangeForm, eo.Player.Id)));
            Kit.Check(eo.Cards[eo.MainScheme.CardId].DefinitionId == "57045b", "Advanced to Expose Overreach");
            k.ClearHand(eo);
            var mtc = k.Put(eo, "01071", Zone.Hand); // Make the Call (cost 0)
            var maria = k.Put(eo, "01067", Zone.PlayerDiscard); // Maria Hill (cost 2)
            var res = k.Put(eo, "01089", Zone.Hand); // Genius (2 mental)
            eo = k.Apply(eo, new(CommandKind.InitiatePlay, eo.Player.Id, SourceId: mtc));
            eo = k.Apply(eo, new(CommandKind.PlayCard, eo.Player.Id, SourceId: mtc, CardIds: []));
            eo = k.Choose(eo, maria);
            eo = k.Settle(k.Apply(eo, new(CommandKind.PlayCard, eo.Player.Id, SourceId: maria, CardIds: [res])));
            Kit.Check(eo.Zones[Zone.Allies].Contains(maria) && !eo.Cards[maria].Ready,
                "Expose Overreach exhausts ally put into play by Make the Call (Q4 #599)");

            // Moon Knight (57065) RRG v1.8 erratum: (Limit once per phase.) prevents infinite loop with Mighty Avengers (56076).
            var mk = Start("c25-mk-errata", GameSetup.Default with { Modules = ["moon_knight_modular"] });
            var maTreachery = k.Put(mk, "56076", Zone.EncounterDiscard); // Mighty Avengers treachery (re-reveals all minions!)
            mk = Reveal(mk, "57065"); // Moon Knight triggers 56076, which re-reveals Moon Knight -> capped at once per phase!
            Kit.Check(mk.Zones[Zone.Minions].Any(c => mk.Cards[c].DefinitionId == "57065") && mk.Phase == Phase.Player,
                "Moon Knight once-per-phase erratum terminates Mighty Avengers recursion cleanly");

            // Spellcasting (57063) cancels the next played card (ally/upgrade/event) and discards itself.
            var sp = Start("c25-spell", GameSetup.Default with { Modules = ["scarlet_twins"] });
            sp = Reveal(sp, "57063");
            Kit.Check(sp.Zones[Zone.Supports].Any(c => sp.Cards[c].DefinitionId == "57063"), "Spellcasting stays in play area");
            k.ClearHand(sp);
            var haymaker = k.Put(sp, "01087", Zone.Hand); // Haymaker (cost 2)
            var gen = k.Put(sp, "01089", Zone.Hand);
            var vhp0 = sp.Villain.Health;
            sp = k.Apply(sp, new(CommandKind.InitiatePlay, sp.Player.Id, SourceId: haymaker));
            sp = k.Settle(k.Apply(sp, new(CommandKind.PlayCard, sp.Player.Id, SourceId: haymaker, TargetId: sp.Villain.CardId, CardIds: [gen])));
            Kit.Check(sp.Villain.Health == vhp0 && !sp.Zones[Zone.Supports].Any(c => sp.Cards[c].DefinitionId == "57063"),
                "Spellcasting cancels played card and discards itself");

            // Blood Debt (57072) grants Hunted trait and Alter-Ego Action discards top 8 to discard itself.
            var bd = Start("c25-bd", GameSetup.Default with { Modules = ["royal_guard"] });
            bd = Reveal(bd, "57072");
            var debt = bd.Zones[Zone.Supports].Single(c => bd.Cards[c].DefinitionId == "57072");
            Kit.Check(e.HasTrait(bd, bd.Player.IdentityId, "Hunted"), "Blood Debt grants Hunted trait");
            bd.TurnUses.Remove("change-form");
            bd = k.Settle(k.Apply(bd, new(CommandKind.ChangeForm, bd.Player.Id))); // back to Alter-Ego
            bd = k.Settle(k.Apply(bd, new(CommandKind.UseAbility, bd.Player.Id, SourceId: debt)));
            Kit.Check(!bd.Zones[Zone.Supports].Contains(debt) && !e.HasTrait(bd, bd.Player.IdentityId, "Hunted"),
                "Blood Debt Alter-Ego Action discards itself and removes Hunted");
        });

        Test("C25.2 Vision and Resistance modulars play to completion (fuzz)", () =>
            RegistrationChecks.Games(e.Catalog, "vision-villain"));
    }
}
