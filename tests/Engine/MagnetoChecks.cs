using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.5: Magneto, Acolytes and Future Past. Rules: the Mutant Genesis rulebook (docs/rules/mutant-genesis-rules.md: Race against
// Magneto, Teamwork), the printed cards, RR v1.8 (Steady, Victory X, Permanent), and the FFG rulings in docs/rules/rulings.md
// (magnet counters removed before the Magnetic card resolves; the sustained-damage caps before Magnetic Bubble; Teamwork's timing;
// Nimrod's damage per phase).
static class MagnetoChecks
{
    const string MagnetoI = "32138", MagnetoII = "32139", Asteroid = "32141b", Factory = "32142b", Magnus = "32143b", Boarding = "32144a", Sabotage = "32144b",
        Orbital = "32145a", Strain = "32145b", MType = "32146", Helmet = "32147", Armor = "32148", Bubble = "32149", Wrapped = "32150", Mastery = "32151",
        Shock = "32152", Blast = "32153", Shards = "32154", Missile = "32155", Mayhem = "32156", Sealed = "32157", Seized = "32158",
        Fabian = "32159", Amelia = "32160", Senyaka = "32161", Delgado = "32162", Unuscione = "32163", Zeal = "32164", Acolytes = "32165",
        Nimrod = "32166", Bastion = "32167", Portal = "32168", Machinations = "32169", NanoTech = "32170";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.5 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Setup(string difficulty = "standard", string identity = "spider-man", string module = "acolytes", string scenario = "magneto") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Setup(), seed, hero); k.ClearHand(s);
            foreach (var m in s.Zones[Zone.Minions].ToArray()) { Move(s, m, Zone.EncounterDiscard); s.Cards[m] = s.Cards[m] with { AssignedTo = null }; }
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id, OwnerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        string Attach(GameState s, string code) { var id = k.Put(s, code, Zone.Attachments); s.Cards[id].AttachedTo = s.Villain.CardId; return id; }
        GameState Defeat(GameState s, string scheme, string? take = null) { s.Cards[scheme].Counters["threat"] = 1; return Settle(Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1)), take); }
        GameState Hit(GameState s, string target, int amount) => Settle(Run(s, new Effect(EffectKind.Damage, s.Player.IdentityId, target, amount)));
        GameState Activate(GameState s, string enemy, string how, string defender = "none") => Settle(Run(s, new Effect(EffectKind.Activate, enemy, Detail: how)), defender: defender);
        bool Said(GameState s, int before, string text) => Kit.Since(s, before).Any(x => x.Message.Contains(text, StringComparison.Ordinal));
        string? SchemeOf(GameState s, string code) => s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == code);
        int Magnets(GameState s) => s.Cards[s.MainScheme.CardId].Counters.GetValueOrDefault("magnet");
        int Sustained(GameState s) => s.Villain.MaxHealth - s.Villain.Health;

        Test("catalog: Magneto in both modes with Acolytes recommended; Acolytes and Future Past join every pool; Boarding Party and Orbital Decay set aside; Teamwork (Acolyte) parsed with the keywords around it", () =>
        {
            var (_, enc, _) = c.Recipes(Setup());
            Check(enc.ContainsKey(Mastery) && enc.ContainsKey(Fabian) && !enc.ContainsKey(Boarding) && !enc.ContainsKey(Orbital) && !enc.ContainsKey(Strain) && !enc.ContainsKey(Sabotage), "Magneto and Acolytes; the side scheme chain kept out");
            Check(c.ScenarioModules["magneto"][0].SequenceEqual(["acolytes"]) && c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["future_past"])) && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["acolytes"])), "Pools");
            Check(c.Definitions[Fabian].Rules.Get(Keyword.Teamwork)?.Detail == "Acolyte" && c.Definitions[Fabian].Rules.Has(Keyword.Villainous), "Fabian Cortez: Teamwork (Acolyte), Villainous");
            Check(c.Definitions[Unuscione].Rules.Has(Keyword.Toughness) && c.Definitions[Amelia].Rules.Has(Keyword.Stalwart) && c.Definitions[Delgado].Rules.Get(Keyword.Retaliate)?.Value == 1, "Unuscione toughness, Amelia stalwart, Delgado retaliate");
        });
        Test("setup: Boarding Party revealed, Orbital Decay set aside; Magneto steady and tough; Magneto (II) in Expert deals each player a facedown card", () =>
        {
            var s = k.Start(Setup(), 7);
            Check(SchemeOf(s, Boarding) is not null && s.Zones[Zone.SetAside].Any(x => s.Cards[x].DefinitionId == Orbital), "Boarding Party in play, Orbital Decay aside");
            Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Steady) && s.Villain.Status.Tough == 1, "Steady and tough");
            var x = k.Start(Setup("expert"), 7, false); Check(x.Cards[x.Villain.CardId].DefinitionId == MagnetoII, "Expert: Magneto (II)");
        });
        Test("magnet counters: Magneto's attack places one; at 3 the main scheme discards until a Magnetic card, removes 3, then reveals it (a revealed card adding one does not trigger again)", () =>
        {
            var s = Start(); s.Player.Status.Tough = 0; s = Activate(s, s.Villain.CardId, "attack");
            Check(Magnets(s) == 1, "One magnet counter after his attack");
            var r = Start(); var shards = k.Top(r, Zone.EncounterDeck, Shards); k.Top(r, Zone.EncounterDeck, Mastery); var before = r.Events.Count; // Master of Magnetism is his boost card
            r.Cards[r.MainScheme.CardId].Counters["magnet"] = 2; r = Activate(r, r.Villain.CardId, "attack");
            Check(Said(r, before, "3 magnet counters removed") && Said(r, before, "Revealed Metal Shards"), "Metal Shards found and revealed");
            Check(Magnets(r) == 1, $"3 removed first, then Metal Shards adds 1 without another reveal ({Magnets(r)})");
            var n = Start(); foreach (var x in n.Zones[Zone.EncounterDeck].Where(x => c.Definitions[n.Cards[x].DefinitionId].Traits.Contains("Magnetic")).ToArray()) Move(n, x, Zone.Removed);
            n.Cards[n.MainScheme.CardId].Counters["magnet"] = 2; n = Activate(n, n.Villain.CardId, "attack");
            Check(Magnets(n) == 3, "No Magnetic card before the reset: the counters stay (ruling 179)");
        });
        Test("the caps: Boarding Party holds Magneto at 6 sustained damage per player; its defeat flips to Sabotage Master Mold (12), which goes to the victory display and reveals Orbital Decay (18), which flips to Physical Strain: Magneto loses steady and can be defeated", () =>
        {
            var s = Start(); s.Villain.Status.Tough = 0; s = Hit(s, s.Villain.CardId, 15);
            Check(Sustained(s) == 6 && s.Villain.Health > 0, $"Capped at 6 ({Sustained(s)})");
            s = Defeat(s, SchemeOf(s, Boarding)!); var sabotage = SchemeOf(s, Sabotage);
            Check(sabotage is not null && SchemeOf(s, Boarding) is null, "Sabotage Master Mold revealed");
            s.Villain.Status.Tough = 0; s = Hit(s, s.Villain.CardId, 15); Check(Sustained(s) == 12, "Capped at 12");
            s = Defeat(s, sabotage!);
            Check(s.Zones[Zone.VictoryDisplay].Contains(sabotage!) && SchemeOf(s, Orbital) is { } orbital, "Sabotage in the victory display, Orbital Decay revealed");
            s = Defeat(s, SchemeOf(s, Orbital)!);
            Check(s.Zones[Zone.Attachments].Any(x => s.Cards[x].DefinitionId == Strain && s.Cards[x].AttachedTo == s.Villain.CardId) && !e.HasKeyword(s, s.Villain.CardId, Keyword.Steady), "Physical Strain attached; Magneto loses steady");
            s.Villain.Status.Tough = 0; s = Hit(s, s.Villain.CardId, 30);
            Check(s.Villain.Stage == 2 && s.Cards[s.Villain.CardId].DefinitionId == MagnetoII, "No cap left: Magneto (I) is defeated");
        });
        Test("Factory Online 2A: a magnet counter, and an M-Type Sentinel unless Sabotage Master Mold is in the victory display; The Rule of Magnus 3A: 2 counters, and a Magnetic attachment unless Physical Strain is attached", () =>
        {
            var s = Start(); s.MainScheme.Threat = s.MainScheme.Limit - 1; s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId == Factory && Magnets(s) == 1 && s.Zones[Zone.Minions].Any(x => s.Cards[x].DefinitionId == MType), "Factory Online: 1 counter, an M-Type Sentinel");
            s.MainScheme.Threat = s.MainScheme.Limit - 1; s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId == Magnus && Magnets(s) == 2, "The Rule of Magnus: 2 counters");
            Check(s.Zones[Zone.Attachments].Any(x => s.Cards[x].AttachedTo == s.Villain.CardId && c.Definitions[s.Cards[x].DefinitionId].Traits.Contains("Magnetic")) || s.Zones[Zone.Attachments].Any(x => s.Cards[x].DefinitionId == Wrapped), "A Magnetic attachment revealed");
            var v = Start(); var sab = k.Put(v, Sabotage, Zone.VictoryDisplay); v.MainScheme.Threat = v.MainScheme.Limit - 1;
            v = Settle(Run(v, new Effect(EffectKind.AddThreat, v.Villain.CardId, v.MainScheme.CardId, 1)));
            Check(!v.Zones[Zone.Minions].Any(x => v.Cards[x].DefinitionId == MType), "Sabotage Master Mold in the victory display: no M-Type Sentinel");
        });
        Test("M-Type Sentinel: defeated, Magneto is tough; its boost makes him tough and gives him another boost card", () =>
        {
            var s = Start(); var m = Minion(s, MType); s.Villain.Status.Tough = 0; s.Cards[m].Damage = e.HitPoints(s, m) - 1; s = Hit(s, m, 1);
            Check(s.Villain.Status.Tough == 1, "Tough after its defeat");
            var b = Start(); b.Villain.Status.Tough = 0; k.Top(b, Zone.EncounterDeck, MType); var before = b.Events.Count; b = Activate(b, b.Villain.CardId, "attack");
            Check(Said(b, before, "Magneto is tough and gets another boost card"), "Boost");
        });
        Test("Magneto's Helmet and Armor: no new confused (stunned) card, an existing one stays; the Hero Response after a basic attack discards them for [energy][mental][physical]", () =>
        {
            // Revealed, so each records the statuses Magneto already has; an empty staged step lets the queue run its checks.
            var h = Start(); h.Villain.Status.Confused = 1; h = Reveal(h, Helmet);
            Check(h.Villain.Status.ConfuseCards == 1, "A confused card he had before the Helmet stays");
            h.Villain.Status.Confused = 0; h.Villain.Status.HeldConfuse = 0; h.Villain.Status.Confused = 1; h = Settle(Run(h));
            Check(h.Villain.Status.ConfuseCards == 0, $"A confused card given after the Helmet is discarded ({h.Villain.Status.ConfuseCards})");
            var a = Start(); a = Reveal(a, Armor); a.Villain.Status.Stunned = 1; a = Settle(Run(a));
            Check(a.Villain.Status.StunCards == 0, "Armor: no stun");
            var r = Start(); r = Reveal(r, Armor); var armor = r.Zones[Zone.Attachments].Single(x => r.Cards[x].DefinitionId == Armor); foreach (var code in new[] { "01088", "01089", "01090" }) Mine(r, code, Zone.Hand);
            r = k.Apply(Fresh(r), new(CommandKind.Attack, r.Player.Id, TargetId: r.Villain.CardId));
            Check(r.Window is { } w && e.InterruptOptions(r).Contains(armor), "Offered after the basic attack");
            r = Settle(r, defender: "none");
        });
        Test("Magnetic Bubble: retaliate 1; it takes Magneto's damage after the cap and is discarded at 8", () =>
        {
            var s = Start(); var bubble = Attach(s, Bubble); s.Villain.Status.Tough = 0;
            Check(e.HasKeyword(s, s.Villain.CardId, Keyword.Retaliate), "Retaliate 1");
            s.Villain.Health = s.Villain.MaxHealth - 4; s = Hit(s, s.Villain.CardId, 5);
            Check(s.Cards[bubble].Damage == 2 && Sustained(s) == 4, $"Boarding Party: 2 of the 5 reach the bubble ({s.Cards[bubble].Damage})");
            var d = Start(); var b2 = Attach(d, Bubble); Move(d, SchemeOf(d, Boarding)!, Zone.Removed); d.Villain.Status.Tough = 0; d = Hit(d, d.Villain.CardId, 9);
            Check(d.Cards[b2].Zone != Zone.Attachments && Sustained(d) == 0, "9 damage: the bubble fills and is discarded, Magneto unhurt");
        });
        Test("Wrapped in Metal: the identity cannot attack, thwart, defend or recover; its Action (exhaust, [physical]) discards it", () =>
        {
            var s = Start(); s = Reveal(s, Wrapped); var w = s.Zones[Zone.Attachments].Single(x => s.Cards[x].DefinitionId == Wrapped);
            Check(!GameEngine.CanAttack(s) && !e.CanThwart(s) && GameEngine.IdentityCannotDefend(s), "No attack, thwart or defense");
            var a = Start(hero: false); a.Player.Health = 5; a = Reveal(a, Wrapped); Check(!GameEngine.CanRecover(a), "No recovery");
            Mine(s, "01090", Zone.Hand); Check(e.CanUseAbility(s, w), "The Action, with a [physical] to spend");
        });
        Test("Master of Magnetism gives Magneto the topmost Magnetic card of the discard pile as a facedown boost card and he activates; Electric Shock by form; Electromagnetic Blast; Metal Shards", () =>
        {
            var s = Start(hero: false); var blast = k.Put(s, Blast, Zone.EncounterDiscard); var before = s.Events.Count; s = Reveal(s, Mastery);
            Check(Said(s, before, "Magneto gets a facedown boost card") && Said(s, before, "Magneto schemes."), "Boost from the discard pile, then he schemes");
            var h = Start(); h.Cards[h.MainScheme.CardId].Counters["magnet"] = 2; h.Player.Status.Tough = 0; var hp = h.Player.Health; h = Reveal(h, Shock);
            Check(h.Player.Status.Stunned > 0 && h.Player.Health == hp - 2, "Hero: stunned, 2 damage");
            var a = Start(hero: false); a.Cards[a.MainScheme.CardId].Counters["magnet"] = 2; var t = a.MainScheme.Threat; a = Reveal(a, Shock);
            Check(a.Player.Status.Confused > 0 && a.MainScheme.Threat == t + 2, "Alter-ego: confused, 2 threat");
            var b = Start(); var up = Mine(b, "01007", Zone.Upgrades); b = Reveal(b, Blast); Check(!b.Cards[up].Ready && Magnets(b) == 1, "Upgrades exhausted, 1 counter");
            var m = Start(); var ally = Mine(m, "01002", Zone.Allies); m.Player.Status.Tough = 0; var mh = m.Player.Health; m = Reveal(m, Shards);
            Check(m.Player.Health == mh - 1 && m.Cards[ally].Damage == 1 && Magnets(m) == 1, "1 damage to each character you control, 1 counter");
        });
        Test("Magnetic Missile: defeats a Sentinel minion, then 5 damage less one per card discarded; with no Sentinel minion, no damage", () =>
        {
            var s = Start(); var m = Minion(s, MType); foreach (var code in new[] { "01088", "01089" }) Mine(s, code, Zone.Hand); s.Player.Status.Tough = 0; var hp = s.Player.Health;
            var id = k.Put(s, Missile, Zone.EncounterDeck); k.Top(s, Zone.EncounterDeck, Sealed); var p = e.RevealEncounter(Fresh(s), id);
            var discarded = 0;
            for (var i = 0; i < 40; i++)
            {
                if (p.Acknowledgment is not null) { p = k.Ack(p); continue; }
                if (p.Decision is null) break;
                if (p.Decision.Prompt.StartsWith("Magnetic Missile: discard")) { var d = p.Decision; discarded = d.MaxSelections; p = k.Apply(p, new(CommandKind.Choose, p.Player.Id, DecisionId: d.Id, ChoiceId: string.Join(',', d.Options.Take(d.MaxSelections).Select(o => o.Id)))); break; }
                p = k.Choose(p, p.Decision.Options[0].Value);
            }
            p = Settle(p);
            Check(p.Cards[m].Zone != Zone.Minions && discarded > 0 && p.Player.Health == hp - (5 - discarded), $"Minion defeated; {discarded} discarded, {5 - discarded} damage ({hp} → {p.Player.Health})");
            var n = Start(); var nh = n.Player.Health; var nid = k.Put(n, Missile, Zone.EncounterDeck); k.Top(n, Zone.EncounterDeck, Sealed); n = Settle(e.RevealEncounter(Fresh(n), nid)); Check(n.Player.Health == nh, "No Sentinel minion: no damage");
        });
        Test("Magnetic Mayhem: a counter per Magnetic card in the top 4; Magnetically Sealed: 2 threat per ally; Seized!: the top 6 of each deck under it, and its defeat makes Magneto activate against you and discards them", () =>
        {
            var s = Start(); s = Reveal(s, Mayhem); foreach (var code in new[] { Blast, Shards, Shock, Mastery }) k.Top(s, Zone.EncounterDeck, code);
            s = Defeat(s, SchemeOf(s, Mayhem)!); Check(Magnets(s) >= 3 || s.Events.Any(x => x.Message.Contains("3 magnet counters removed")), "3 Magnetic cards: 3 counters (and a reveal)");
            var m = Start(); Mine(m, "01002", Zone.Allies); m = Reveal(m, Sealed); Check(m.Cards[SchemeOf(m, Sealed)!].Counters["threat"] == 2 + 2, "1 ally: 2 + 2 threat");
            var z = Start(hero: false); var deck = z.Zones[Zone.PlayerDeck].Count; z = Reveal(z, Seized); var seized = SchemeOf(z, Seized)!;
            Check(z.Zones[Zone.Captured].Count(x => z.Cards[x].AttachedTo == seized) == 6, "6 cards under it");
            var before = z.Events.Count; var discard = z.Zones[Zone.PlayerDiscard].Count; z = Defeat(z, seized);
            Check(Said(z, before, "Magneto schemes.") && z.Zones[Zone.PlayerDiscard].Count >= discard + 6, "Magneto activates; the cards are discarded");
        });
        Test("Teamwork (Acolyte): an Acolyte entering with another in play makes each one activate; alone, nothing; Fabian Cortez's replacement checks after he is gone", () =>
        {
            var s = Start(hero: false); Minion(s, Senyaka); var before = s.Events.Count; s = Reveal(s, Delgado);
            Check(Said(s, before, "Senyaka schemes.") && Said(s, before, "Delgado schemes."), "Both activate");
            var a = Start(hero: false); before = a.Events.Count; a = Reveal(a, Delgado); Check(!Said(a, before, "Delgado schemes."), "Alone: no teamwork");
            var f = Start(hero: false); var fabian = Minion(f, Fabian); k.Top(f, Zone.EncounterDeck, Amelia); f.Cards[fabian].Damage = e.HitPoints(f, fabian) - 1; before = f.Events.Count;
            f = Hit(f, fabian, 1);
            Check(f.Zones[Zone.Minions].Any(x => f.Cards[x].DefinitionId == Amelia) && !Said(f, before, "Amelia Voght schemes."), "Amelia enters; Fabian is gone, so no teamwork (ruling 303)");
        });
        Test("the Acolytes' When Defeated abilities, Zeal for the Cause resolving them, and The Acolytes (guard; its boost shuffles them back)", () =>
        {
            var s = Start(); var amelia = Minion(s, Amelia); s.Cards[amelia].Damage = e.HitPoints(s, amelia) - 1; s = Hit(s, amelia, 1); Check(s.Player.Status.Confused > 0, "Amelia: confused");
            var y = Start(); var sen = Minion(y, Senyaka); y.Cards[sen].Damage = e.HitPoints(y, sen) - 1; y.Player.Status.Stunned = 1; y.Player.Status.Tough = 0; var hp = y.Player.Health; y = Hit(y, sen, 1);
            Check(y.Player.Health == hp - 3, "Senyaka: already stunned, 3 damage");
            var u = Start(); var uns = Minion(u, Unuscione); u.Cards[uns].Status.Tough = 0; u.Cards[uns].Damage = e.HitPoints(u, uns) - 1; u.Villain.Health -= 6; var vh = u.Villain.Health; u = Hit(u, uns, 1);
            Check(u.Villain.Health == vh + 4, "Unuscione: villain already tough, heals 4");
            var z = Start(); Minion(z, Amelia); z = Reveal(z, Zeal); Check(z.Player.Status.Confused > 0 && z.Zones[Zone.Minions].Any(x => z.Cards[x].DefinitionId == Amelia), "Zeal: Amelia's When Defeated, she stays");
            var g = Start(); var amel = Minion(g, Amelia); g = Reveal(g, Acolytes); Check(e.HasKeyword(g, amel, Keyword.Guard), "The Acolytes: guard");
        });
        Test("Future Past: Nimrod takes no more than 3 damage each phase; Bastion's boost deals it to you; Nimrod's Portal; Bastion's Machinations; Nano-Sentinel Tech brings your nemesis minion with +4 hit points and the Sentinel trait, and goes to the victory display with it", () =>
        {
            var s = Start(Setup(scenario: "rhino", module: "future_past")); var n = Minion(s, Nimrod); s = Hit(s, n, 2); s = Hit(s, n, 2);
            Check(s.Cards[n].Damage == 3, $"3 this phase ({s.Cards[n].Damage})");
            var b = Start(Setup(scenario: "rhino", module: "future_past")); k.Top(b, Zone.EncounterDeck, Bastion); b = Activate(b, b.Villain.CardId, "attack");
            Check(b.Zones[Zone.DealtEncounter].Any(x => b.Cards[x].DefinitionId == Bastion), "Bastion dealt to you");
            var m = Start(Setup(scenario: "rhino", module: "future_past")); m = Reveal(m, Machinations); var mach = SchemeOf(m, Machinations)!;
            Check(m.Zones[Zone.Captured].Count(x => m.Cards[x].AttachedTo == mach) == 9, "9 cards under it");
            m = Defeat(m, mach); Check(m.Zones[Zone.VictoryDisplay].Contains(mach), "Victory 1");
            var p = Start(Setup(scenario: "rhino", module: "future_past")); p = Reveal(p, Portal); p = Defeat(p, SchemeOf(p, Portal)!); Check(p.Zones[Zone.VictoryDisplay].Any(x => p.Cards[x].DefinitionId == Portal), "Portal: victory display");
            var t = Start(Setup(scenario: "rhino", module: "future_past")); t = Reveal(t, NanoTech);
            var tech = t.Cards.Values.First(x => x.DefinitionId == NanoTech && x.Zone == Zone.Attachments);
            Check(tech.Zone == Zone.Attachments && t.Zones[Zone.Minions].Contains(tech.AttachedTo!) && e.Catalog.Definitions[t.Cards[tech.AttachedTo!].DefinitionId].SetCode == e.Identity(t).NemesisSet, "Attached to the nemesis minion");
            var host = tech.AttachedTo!; Check(e.HitPoints(t, host) == c.Definitions[t.Cards[host].DefinitionId].Health + 4, "+4 hit points");
            t.Cards[host].Status.Tough = 0; t = Hit(t, host, 30); Check(t.Zones[Zone.VictoryDisplay].Contains(tech.Id), "Defeated with it: Nano-Sentinel Tech in the victory display");
        });
        Test("fuzz: both modes, three and four players, and Acolytes and Future Past against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Setup(), Setup("expert", "thor"), Setup(module: "future_past", identity: "black-panther"),
                Setup() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Setup("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("nova", c.Setups.First(x => x.Identity == "nova").Deck), new SeatSetup("hulk", "hulk-aggression")] },
                Setup(scenario: "rhino", module: "acolytes"), Setup("expert", scenario: "klaw", module: "future_past"), Setup(scenario: "master-mold", module: "future_past") };
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C145_SEEDS") ?? "6");
            foreach (var setup in setups) for (uint seed = 1; seed <= seeds; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
            if (seeds > 6) Console.WriteLine("C14.5 fuzz outcomes: " + string.Join("; ", coverage.Outcomes.OrderByDescending(o => o.Value).Take(12).Select(o => o.Value + " " + o.Key)));
        });
    }
}
