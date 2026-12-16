using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Q5: open-source cross-engine rules hardening (docs/plans/q5-plan.md). Each check cites the Rules Reference v1.8
// section or official ruling that governs the expectation (D030).
static class Q5Checks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("Q5 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        GameState Start(string identity, string scenario = "rhino", bool hero = true)
        {
            var s = k.Start(k.Setup(identity, scenario), 5, hero);
            k.ClearHand(s);
            s.MainScheme.Limit = 100;
            return s;
        }
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s, Command c) => k.Apply(Fresh(s), c);
        GameState Settle(GameState s, string defender = "none") => k.Settle(Fresh(s), defender: defender);
        GameState Play(GameState s, string id, List<string>? paid = null, string? target = null)
        {
            s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return s.Payment is null ? s : Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, target, CardIds: paid ?? []));
        }
        GameState Interrupt(GameState s, string? id, List<string>? paid = null) =>
            Apply(s, new(CommandKind.Interrupt, s.Player.Id, id, CardIds: paid, DecisionId: s.Window!.Id));
        string Card(GameState s, string code, Zone zone)
        {
            var id = NextId(s);
            var d = e.Catalog.Definitions[code];
            s.Cards[id] = new(id, code, d.Aspect == "encounter" ? "encounter" : s.Player.Id, zone);
            s.Zones[zone].Add(id);
            return id;
        }
        List<string> Pay(GameState s, int n, string code = "01090") =>
            Enumerable.Range(0, n).Select(_ => Card(s, code, Zone.Hand)).ToList();
        GameState Run(GameState s, params Effect[] effects)
        {
            s.Queue.InsertRange(0, effects);
            s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []);
            return k.Ack(s);
        }

        Test("Q5.1a Schadenfreude heals Rocket when dealing damage to a Tough enemy (RR v1.8 Prevent, Tough)", () =>
        {
            var s = Start("rocket");
            s.Player.Health -= 3;
            var before = s.Player.Health;
            s.Villain.Status.Tough = 1;
            var schadenfreude = k.Put(s, "16032", Zone.Hand);
            s = Settle(Play(s, schadenfreude, Pay(s, 1)));
            s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId)));
            Check(s.Villain.Status.Tough == 0, "Rhino's tough status card is discarded");
            Check(s.Player.Health == before + 2, $"Rocket heals 2 from Schadenfreude even when Tough prevents taking damage (expected {before + 2}, got {s.Player.Health})");
        });

        Test("Q5.1b EnemyDealtDamage includes damage increases and skips replaced damage (RR v1.8 Prevent, Replacement Effects)", () =>
        {
            // (1) Damage increase (Exploit Weakness +1) raises a 2-ATK basic attack to 3 dealt -> moves Power Stone.
            var s = Start("captain-america");
            var stone = k.Put(s, "16149", Zone.Attachments);
            s.Cards[stone].AttachedTo = s.Villain.CardId;
            var exploit = k.Put(s, "33005", Zone.Upgrades);
            s.Cards[exploit].AttachedTo = s.Villain.CardId;
            // Captain America has 2 ATK + 1 from Exploit Weakness = 3 damage dealt.
            s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId)));
            Check(s.Cards[stone].AttachedTo == s.Player.IdentityId, "Power Stone moves to Captain America when Exploit Weakness increases damage dealt to 3");

            // (2) Damage replacement (Armored Rhino Suit places damage on the suit instead) -> does NOT move Power Stone.
            s = Start("hulk");
            stone = k.Put(s, "16149", Zone.Attachments);
            s.Cards[stone].AttachedTo = s.Villain.CardId;
            var suit = k.Put(s, "01098", Zone.Attachments);
            s.Cards[suit].AttachedTo = s.Villain.CardId;
            // Hulk has 3 ATK, replaced by Armored Rhino Suit ("place it here instead").
            s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId)));
            Check(s.Cards[stone].AttachedTo == s.Villain.CardId, "Power Stone stays on Rhino when Armored Rhino Suit replaces the damage");
        });

        Test("Q5.1c Held Hostage stays attached when the stunned villain's attack is replaced (RR v1.8 Then, Stun, Resolve)", () =>
        {
            var s = Start("spider-man", "wrecking-crew");
            var wrecker = s.Villains.First(v => v.Key == "wrecker");
            var scheme = s.Zones[Zone.SideSchemes].First(id => s.Cards[id].DefinitionId == "07004");
            var hostage = k.Put(s, "07005", Zone.Attachments);
            s.Cards[hostage].AttachedTo = scheme;
            wrecker.Status.Stunned = 1;
            s = Settle(Apply(s, new(CommandKind.UseAbility, s.Player.Id, hostage)));
            Check(s.Villains.First(v => v.Key == "wrecker").Status.Stunned == 0, "Wrecker's stun is removed instead of attacking");
            Check(s.Zones[Zone.Attachments].Contains(hostage), "Held Hostage stays attached because the pre-'Then' attack did not resolve");
        });

        Test("Q5.1d Crowbar Toss does not move the active villain counter when Wrecker is defeated or stunned (RR v1.8 Then)", () =>
        {
            // (1) Wrecker is stunned -> removes stun, no attack -> active counter stays on Piledriver.
            var s = Start("spider-man", "wrecking-crew");
            var wrecker = s.Villains.First(v => v.Key == "wrecker");
            var piledriver = s.Villains.First(v => v.Key == "piledriver");
            s.ActiveVillain = s.Villains.IndexOf(piledriver);
            // Make Wrecker's side scheme have the least threat so moving would pick Wrecker.
            foreach (var ss in s.Zones[Zone.SideSchemes]) s.Cards[ss].Counters["threat"] = 5;
            var wreckerScheme = s.Zones[Zone.SideSchemes].First(id => s.Cards[id].DefinitionId == "07004");
            s.Cards[wreckerScheme].Counters["threat"] = 1;
            wrecker.Status.Stunned = 1;
            var toss = k.Put(s, "07012", Zone.EncounterDiscard);
            s = Settle(Run(s, new Effect(EffectKind.RevealCard, toss)));
            Check(s.Villains.First(v => v.Key == "wrecker").Status.Stunned == 0, "Wrecker's stun is removed instead of attacking");
            Check(s.Villain.Key == "piledriver", $"Active villain stays Piledriver when Wrecker's attack was stunned (got {s.Villain.Key})");

            // (2) Wrecker is defeated -> no attack -> active counter stays on Piledriver.
            s = Start("spider-man", "wrecking-crew");
            wrecker = s.Villains.First(v => v.Key == "wrecker");
            wrecker.Health = 1;
            s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, wrecker.CardId)));
            Check(s.Villains.First(v => v.Key == "wrecker").Defeated, "Wrecker is defeated");
            piledriver = s.Villains.First(v => v.Key == "piledriver");
            s.ActiveVillain = s.Villains.IndexOf(piledriver);
            foreach (var ss in s.Zones[Zone.SideSchemes]) s.Cards[ss].Counters["threat"] = 5;
            var bulldozerScheme = s.Zones[Zone.SideSchemes].First(id => e.Definition(s, id).SetCode == "bulldozer");
            s.Cards[bulldozerScheme].Counters["threat"] = 1;
            toss = k.Put(s, "07012", Zone.EncounterDiscard);
            s = Settle(Run(s, new Effect(EffectKind.RevealCard, toss)));
            Check(s.Villain.Key == "piledriver", $"Active villain stays Piledriver when Wrecker is defeated (got {s.Villain.Key})");
        });

        Test("Q5.1e Honor Among Thieves skips the villain boost card when the Criminal minion's reveal is cancelled (RR v1.8 Then)", () =>
        {
            var s = Start("captain-america");
            var widow = k.Put(s, "01075", Zone.Allies);
            s.Cards[widow].Ready = true;
            var resource = Card(s, "01089", Zone.Hand);
            // Put a Criminal minion (Pirate Commander, 16138) on top of the encounter deck.
            var criminal = k.Put(s, "16138", Zone.EncounterDeck);
            s.Zones[Zone.EncounterDeck].Remove(criminal);
            s.Zones[Zone.EncounterDeck].Insert(0, criminal);
            // Put a harmless card underneath for Black Widow's replacement reveal (e.g. an attachment or minion? Use a treachery that can't boost).
            var honor = k.Put(s, "16141", Zone.EncounterDiscard);
            s = Run(s, new Effect(EffectKind.RevealCard, honor));
            // Decline cancelling Honor Among Thieves itself, then cancel the Criminal minion it reveals.
            while (s.Acknowledgment is not null) s = k.Ack(s);
            if (s.Window is { Kind: WindowKind.EncounterReveal } && s.Window.SourceId == honor)
                s = Interrupt(s, null);
            while (s.Acknowledgment is not null) s = k.Ack(s);
            Check(s.Window is { Kind: WindowKind.EncounterReveal } && s.Window.SourceId == criminal, "EncounterReveal window opens for the Criminal minion");
            s = Interrupt(s, widow, [resource]);
            // Decline any further windows and settle.
            s = Settle(s);
            Check(!s.Zones[Zone.Minions].Contains(criminal), "Criminal minion was cancelled and discarded");
            var boosts = s.Zones[Zone.Boost].Count(c => s.Cards[c].AttachedTo == s.Villain.CardId);
            Check(boosts == 0, $"Villain gets no facedown boost card when the Criminal minion's reveal was cancelled (got {boosts})");
        });

        Test("Q5.1f Cross-seat Honorary Avenger grants +1 HP and Avenger trait to a teammate's Identity (RR v1.8 Attachment, Friendly)", () =>
        {
            var setup = k.Setup("captain-america", "rhino") with { Seats = [new SeatSetup("spider-man", "spider-man-justice-core")] };
            var s = e.Create("q5-mp", 5, setup: setup);
            for (var i = 0; i < 4 && s.Phase == Phase.Mulligan; i++)
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            k.ClearHand(s);
            s.MainScheme.Limit = 100;
            var p2 = s.Players[1];
            var p2BeforeMax = p2.MaxHealth;
            var p2BeforeHp = p2.Health;
            Check(!e.HasTrait(s, p2.IdentityId, "Avenger"), "Spider-Man starts without the Avenger trait");

            var honorary = k.Put(s, "03025", Zone.Hand);
            s = Settle(Play(s, honorary, [], p2.IdentityId));

            Check(s.Players[1].MaxHealth == p2BeforeMax + 1, $"Teammate MaxHealth increases by 1 (expected {p2BeforeMax + 1}, got {s.Players[1].MaxHealth})");
            Check(s.Players[1].Health == p2BeforeHp + 1, $"Teammate Health increases by 1 (expected {p2BeforeHp + 1}, got {s.Players[1].Health})");
            Check(e.HasTrait(s, s.Players[1].IdentityId, "Avenger"), "Teammate gains the Avenger trait from Player 1's Honorary Avenger");
            // Also check from Player 2's own perspective.
            s.CurrentPlayer = 1;
            Check(e.HasTrait(s, s.Players[1].IdentityId, "Avenger"), "Teammate still has the Avenger trait during Player 2's turn");
            Check(e.Value(s, s.Players[1].IdentityId, Stat.HitPoints) == p2BeforeMax + 1, "Value(Stat.HitPoints) reflects cross-seat Honorary Avenger");
        });

        Test("Q5.2a Unique minion put into play (not revealed) is discarded without dealing a facedown encounter card (RR v1.8 Unique Icon)", () =>
        {
            var s = Start("spider-man");
            var first = Card(s, "01129", Zone.Minions); // Radioactive Man (Unique, Masters of Evil)
            var second = Card(s, "01129", Zone.EncounterDeck);
            s.Zones[Zone.EncounterDeck].Remove(second);
            s.Zones[Zone.EncounterDeck].Insert(0, second);
            var masters = k.Put(s, "01128", Zone.EncounterDiscard); // The Masters of Evil: When Revealed puts a Masters of Evil minion into play
            var dealtBefore = s.Zones[Zone.DealtEncounter].Count;
            s = Settle(Run(s, new Effect(EffectKind.RevealCard, masters)));
            Check(s.Zones[Zone.Minions].Contains(first), "Existing unique minion stays in play");
            Check(!s.Zones[Zone.Minions].Contains(second), "Duplicate unique minion does not enter play");
            Check(s.Zones[Zone.DealtEncounter].Count == dealtBefore, $"Put into play (not revealed) deals no facedown encounter card (expected {dealtBefore}, got {s.Zones[Zone.DealtEncounter].Count})");
        });

        Test("Q5.2b Revealed unique attachment clashes with an identical attachment already in play (RR v1.8 Unique Icon)", () =>
        {
            var s = Start("spider-man");
            var first = Card(s, "04064", Zone.Attachments); // Crossbones' Machine Gun (Unique)
            s.Cards[first].AttachedTo = s.Villain.CardId;
            var second = Card(s, "04064", Zone.EncounterDiscard);
            var dealtBefore = s.Zones[Zone.DealtEncounter].Count;
            s = Settle(Run(s, new Effect(EffectKind.RevealCard, second)));
            Check(s.Zones[Zone.Attachments].Count(c => s.Cards[c].DefinitionId == "04064") == 1, "Only one copy of the unique attachment remains in play");
            Check(s.Zones[Zone.DealtEncounter].Count == dealtBefore + 1, $"Revealed unique attachment clash deals 1 facedown encounter card (expected {dealtBefore + 1}, got {s.Zones[Zone.DealtEncounter].Count})");
        });

        Test("Q5.2c Eliminating the defending hero mid-attack discards the attack's boost cards (RR v1.8 Player Elimination, Boost)", () =>
        {
            var setup = k.Setup("captain-america", "rhino") with { Seats = [new SeatSetup("spider-man", "spider-man-justice-core")] };
            var s = e.Create("q5-elim-def", 5, setup: setup);
            for (var i = 0; i < 4 && s.Phase == Phase.Mulligan; i++)
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            s.MainScheme.Limit = 100;
            var boost = k.Put(s, "01097", Zone.Boost);
            s.Activation = new() { Id = NextId(s), EnemyId = s.Villain.CardId, Attack = true, TargetId = s.Players[1].IdentityId, DefenderId = s.Players[1].IdentityId, Home = 0, Amount = 3, BoostIds = [boost] };
            s.Queue.Add(new Effect(EffectKind.ResolveActivation, s.Villain.CardId));
            s.CurrentPlayer = 1;
            s.Players[1].Health = 1;
            // Eliminate defending hero (Player 2) during the boost step.
            s = Settle(Run(s, new Effect(EffectKind.DamageFriendly, s.Villain.CardId, s.Players[1].IdentityId, 1)));
            Check(s.Players[1].Eliminated, "Defending hero is eliminated");
            Check(s.Activation is null, "Activation ends when defending hero is eliminated");
            Check(!s.Zones[Zone.Boost].Contains(boost), "Attack's boost card is discarded, not stranded in Zone.Boost");
        });

        Test("Q5.2d Eliminating the attacked player during a teammate-defended attack ends the attack immediately (RR v1.8 Player Elimination)", () =>
        {
            var setup = k.Setup("captain-america", "rhino") with { Seats = [new SeatSetup("spider-man", "spider-man-justice-core")] };
            var s = e.Create("q5-elim-home", 5, setup: setup);
            for (var i = 0; i < 4 && s.Phase == Phase.Mulligan; i++)
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s);
            s.MainScheme.Limit = 100;
            s.CurrentPlayer = 1;
            var ally = Card(s, "01083", Zone.Allies); // Mockingbird owned by Player 2
            var boost = k.Put(s, "01097", Zone.Boost);
            // Rhino attacks Player 1 (Home = 0), defended by Player 2's ally.
            s.Activation = new() { Id = NextId(s), EnemyId = s.Villain.CardId, Attack = true, TargetId = ally, DefenderId = ally, Home = 0, Amount = 3, BoostIds = [boost] };
            s.Queue.Add(new Effect(EffectKind.ResolveActivation, s.Villain.CardId));
            s.CurrentPlayer = 0;
            s.Players[0].Health = 1;
            // Eliminate attacked player (Player 1) during the boost step.
            s = Settle(Run(s, new Effect(EffectKind.DamageFriendly, s.Villain.CardId, s.Players[0].IdentityId, 1)));
            Check(s.Players[0].Eliminated, "Attacked player is eliminated");
            Check(s.Activation is null, "Attack ends immediately when the attacked player is eliminated even while a teammate's ally is defending");
            Check(s.Zones[Zone.Allies].Contains(ally) && s.Cards[ally].Damage == 0, "Defending teammate ally takes no damage after attacked player is eliminated");
            Check(!s.Zones[Zone.Boost].Contains(boost), "Attack's boost card is discarded");
        });

        Test("Q5.3a Limitless Stamina cannot be played when the hero is already ready (RR v1.8 Initiating Abilities)", () =>
        {
            var s = Start("hulk"); // 18 printed HP (>= 14)
            var stamina = Card(s, "31023", Zone.Hand);
            Card(s, "01090", Zone.Hand);
            Check(s.Cards[s.Player.IdentityId].Ready, "Hulk starts ready");
            Check(!e.LegalActions(s).Any(a => a.Kind == CommandKind.InitiatePlay && a.SourceId == stamina),
                "Limitless Stamina is not playable while the hero is already ready");
            s.Cards[s.Player.IdentityId].Ready = false;
            Check(e.LegalActions(s).Any(a => a.Kind == CommandKind.InitiatePlay && a.SourceId == stamina),
                "Limitless Stamina becomes playable once the hero is exhausted");
        });

        Test("Q5.3b Build Support respects Max 1 TEAM card per player for Guardians of the Galaxy, Mighty Avengers, and Uncanny X-Men (RR v1.8 Max)", () =>
        {
            var s = Start("captain-america");
            var existing = Card(s, "21015", Zone.Supports); // Mighty Avengers (Team)
            var guardians = Card(s, "22033", Zone.PlayerDeck); // Guardians of the Galaxy (Team, cost 2)
            var xmen = Card(s, "36018", Zone.PlayerDeck); // Uncanny X-Men (Team, cost 2)
            var quinjet = Card(s, "03019", Zone.PlayerDeck); // Quinjet (non-Team support, cost 1)
            var build = Card(s, "40027", Zone.SideSchemes);
            s.Cards[build].Counters["threat"] = 1;
            // Defeat Build Support to trigger its search.
            s = Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, build, 1));
            s = k.Choose(Fresh(s), "search");
            Check(s.Decision is not null, "Build Support opens a search choice");
            var values = s.Decision!.Options.Select(o => o.Value).ToHashSet();
            Check(values.Contains(quinjet), "Non-Team support (Quinjet) is offered by Build Support");
            Check(!values.Contains(guardians), "Guardians of the Galaxy is not offered while controlling another Team card");
            Check(!values.Contains(xmen), "Uncanny X-Men is not offered while controlling another Team card");
            Check(s.Zones[Zone.Supports].Contains(existing), "Existing Team card stays in play");
        });

        Test("Q5.3c Ricochet Beam is blocked by Lost Visor and replaced by Stunned (RR v1.8 Attack, Stun)", () =>
        {
            var s = Start("cyclops");
            var beam = Card(s, "33009", Zone.Hand);
            Pay(s, 3);
            var visor = Card(s, "33027", Zone.Supports); // Lost Visor: prevents Cyclops from attacking
            Check(!e.LegalActions(s).Any(a => a.Kind == CommandKind.InitiatePlay && a.SourceId == beam),
                "Ricochet Beam cannot be played while Lost Visor prevents Cyclops from attacking");

            // Remove Lost Visor, stun Cyclops, and play Ricochet Beam -> stun is removed and 0 damage is dealt.
            Move(s, visor, Zone.Removed);
            s.Player.Status.Stunned = 1;
            var villainHpBefore = s.Villain.Health;
            s = Settle(Play(s, beam, Pay(s, 2), s.Villain.CardId));
            Check(s.Player.Status.Stunned == 0, "Stunned status card is discarded instead of attacking with Ricochet Beam");
            Check(s.Villain.Health == villainHpBefore, $"Ricochet Beam deals no damage when replaced by Stunned (expected {villainHpBefore}, got {s.Villain.Health})");
        });

        Test("Q5.4a Printed card corrections for Ant-Man Tiny ATK, Heart-Shaped Herb boost, Whiplash trait, and Size Increase", () =>
        {
            var d = e.Catalog.Definitions;
            Check(d["12001a"].Attack == 1, $"Ant-Man Tiny hero face prints ATK 1 (got {d["12001a"].Attack})");
            Check(d["01158"].Boost == 0 && d["01158"].BoostStar, $"Heart-Shaped Herb prints 0 boost icons and a boost star (got boost={d["01158"].Boost}, star={d["01158"].BoostStar})");
            Check(d["01172"].Traits.Contains("Criminal"), "Whiplash prints the Criminal trait");
            Check(d["12028"].Traits.Contains("Condition"), "Size Increase prints the Condition trait");
            Check(d["12028"].Boost == 1, $"Size Increase prints 1 boost icon (got {d["12028"].Boost})");
            Check(d["12028"].Rules.Get(Keyword.Uses) is { Value: 3, Detail: "size" }, "Size Increase parses Uses (3 size counters)");
        });

        Test("Q5.5a Hope Summers still loses the game when leaving play even if blanked or treated as a blank minion (RR v1.8 Win/Loss Conditions)", () =>
        {
            var s = Start("cable", "juggernaut");
            var hope = s.Zones[Zone.Allies].First(id => s.Cards[id].DefinitionId == "40130");
            // Manipulated Mind (27171) turns Hope Summers into a blank minion.
            var mind = Card(s, "27171", Zone.EncounterDiscard);
            s = Settle(Run(s, new Effect(EffectKind.RevealCard, mind)));
            Check(s.Zones[Zone.Minions].Contains(hope) && s.Cards[hope].MinionSourceId == mind, "Manipulated Mind turns Hope Summers into a blank minion");
            s = Settle(Run(s, new Effect(EffectKind.Damage, s.Player.IdentityId, hope, 10)));
            Check(s.Phase == Phase.GameOver && s.Result == "Defeat",
                $"Blanked Hope Summers leaving play must still lose the game (phase={s.Phase}, result={s.Result})");
        });
    }
}
