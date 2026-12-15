using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C12.1: Sandman, City in Chaos and Down to Earth. Rules: the Sinister Motives rulebook (docs/rules/sinister-motives-rules.md),
// the printed cards, RR v1.8 (Indirect Damage, Overkill, Peril, Steady), and the FFG rulings in docs/rules/rulings.md (Sand
// Blast's "you" when another player defends, indirect damage up to remaining hit points, Loose Ends' timing, "you may change
// form", Common Criminal's damage).
static class SandmanChecks
{
    const string Streets = "27065", SandForm = "27066", SandClone = "27067", DirtTrap = "27068", TidalSands = "27069", Sandslide = "27070",
        SandStorm = "27071", SandSmash = "27072", Panic = "27127", Rhino = "27128", Favors = "27129", NowOrNever = "27130",
        Criminal = "27131", Family = "27132", Volunteer = "27133", Menace = "27134", LooseEnds = "27135";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C12.1 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Sandman(string difficulty = "standard", string identity = "spider-man", string module = "down_to_earth", string scenario = "sandman") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == scenario && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7) { var s = k.Start(setup ?? Sandman(), seed, hero); k.ClearHand(s); s.MainScheme.Limit = 100; return s; }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        string StreetsOf(GameState s) => s.Zones[Zone.Environments].Single(x => s.Cards[x].DefinitionId == Streets);
        // Reveal a staged encounter card, leaving its pauses unresolved.
        GameState RevealNow(GameState s, string code) { var id = k.Put(s, code, Zone.EncounterDeck); return e.RevealEncounter(Fresh(s), id); }
        // Resolve pauses one at a time (pass or first option, no defender) until `stop` holds.
        GameState Until(GameState s, Func<GameState, bool> stop, string defender = "none")
        {
            for (var n = 0; n < 200 && !stop(s) && s.Phase != Phase.GameOver; n++)
            {
                if (s.Acknowledgment is not null) s = k.Ack(s);
                else if (s.Decision is { } d) s = k.Choose(s, d.Options.FirstOrDefault(o => o.Value == "pass")?.Value ?? d.Options[0].Value);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defender, DecisionId: s.Activation.Id));
                else if (s.Window is { } w) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: w.Id));
                else break;
            }
            return s;
        }
        int Sand(GameState s) => s.Cards[StreetsOf(s)].Counters.GetValueOrDefault("sand");
        void SetSand(GameState s, int n) => s.Cards[StreetsOf(s)].Counters["sand"] = n;
        // Clear the encounter deck down to these cards, top first.
        void Deck(GameState s, params string[] codes) { foreach (var x in s.Zones[Zone.EncounterDeck].ToArray()) Move(s, x, Zone.EncounterDiscard); foreach (var code in codes.Reverse()) k.Top(s, Zone.EncounterDeck, code); }
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        GameState Allocate(GameState s, Dictionary<string, int> allocation) =>
            k.Apply(Fresh(s), new(CommandKind.Choose, s.Player.Id, DecisionId: s.Decision!.Id, ChoiceId: System.Text.Json.JsonSerializer.Serialize(allocation)));

        Test("catalog: Sandman in both modes with City in Chaos required and Down to Earth recommended; both sets join every pool", () =>
        {
            var std = Sandman(); var (_, enc, _) = c.Recipes(std);
            Check(enc.ContainsKey(Streets) && enc.ContainsKey(Rhino) && enc.ContainsKey(Criminal) && enc[SandClone] == 4, "Sandman, City in Chaos and Down to Earth in the encounter deck");
            Check(c.ScenarioModules["sandman"][0].SequenceEqual(["down_to_earth"]) && c.ScenarioModules["sandman"].All(m => m.Count == 1 && m[0] != "city_in_chaos"), "One modular set, Down to Earth first; City in Chaos is the scenario's own");
            Check(c.Scenarios["sandman"].ClientFixedModules!.SequenceEqual(["city_in_chaos"]), "The client sends City in Chaos as a fixed module");
            Check(c.Setups.Any(x => x.Scenario == "rhino" && x.Modules.SequenceEqual(["city_in_chaos"])) && c.Setups.Any(x => x.Scenario == "klaw" && x.Modules.SequenceEqual(["down_to_earth"])), "Both sets join other scenarios' pools");
            Check(c.Setups.Any(x => x.Scenario == "sandman" && x.Difficulty == "expert"), "Expert offered");
        });
        Test("setup: Hapless Pedestrians puts City Streets into play with 4 sand counters; expert's Sandman (II) resolves Surging Sands", () =>
        {
            var s = k.Start(Sandman(), 7);
            Check(e.Definition(s, s.Villain.CardId).Id == "27061" && e.Definition(s, s.MainScheme.CardId).Id == "27064b", "Sandman (I) on Hapless Pedestrians 1B");
            Check(Sand(s) == 4 && !s.Zones[Zone.EncounterDeck].Any(x => s.Cards[x].DefinitionId == Streets), "City Streets with 4 sand counters");
            var x = k.Start(Sandman("expert"), 7);
            Check(e.Definition(x, x.Villain.CardId).Id == "27062" && Sand(x) == 5 && x.Zones[Zone.EncounterDiscard].Count == 5, "Expert: Sandman (II)'s Surging Sands at setup: 5 counters, 5 cards discarded");
        });
        Test("City Streets: exhaust a character to remove sand counters equal to its ATK, once per round per player, hero form only", () =>
        {
            var s = Start(); var streets = StreetsOf(s); var ally = Mine(s, "01067", Zone.Allies); // Maria Hill, 1 ATK
            Check(e.CanUseAbility(s, streets), "Offered in hero form");
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, streets));
            Check(s.Decision!.Options.Count == 2, "The hero or the ally");
            s = Settle(s, ally);
            Check(Sand(s) == 3 && !s.Cards[ally].Ready && s.Cards[s.Player.IdentityId].Ready, "The ally's 1 ATK removed 1 counter");
            Check(!e.CanUseAbility(s, streets), "Once per round");
            var h = Start(); h = Settle(k.Apply(Fresh(h), new(CommandKind.UseAbility, h.Player.Id, StreetsOf(h))), h.Player.IdentityId);
            Check(Sand(h) == 2 && !h.Cards[h.Player.IdentityId].Ready, "Spider-Man's 2 ATK removed 2");
            var a = Start(hero: false); Check(!e.CanUseAbility(a, StreetsOf(a)), "Not in alter-ego form");
            k.Reject(a, new(CommandKind.UseAbility, a.Player.Id, StreetsOf(a)));
        });
        Test("Surging Sands: 1 more counter, then that many encounter cards discarded", () =>
        {
            var a = Start(hero: false);
            Deck(a, "01186", "01187", "01188", "01189", "01186", "01187", "01188");
            a = Reveal(a, SandSmash);
            Check(a.Events.Any(x => x.Message.StartsWith("Sand Smash: 1 sand counter(s) on City Streets (5)")) && a.Events.Any(x => x.Message.StartsWith("Surging Sands discards 5")), "Sand Smash (alter-ego): 5 counters, 5 discards");
            Check(a.Events.Any(x => x.Message == "Sand Smash gains surge."), "…and it gains surge");
        });
        Test("Sand Blast: Sandman's attack deals indirect damage; Surging Sands only when the attacked identity takes damage", () =>
        {
            var s = Start(); var ally = Mine(s, "01067", Zone.Allies);
            s = Until(Fresh(e.ActivateEnemy(s, s.Villain.CardId, true)), x => x.Decision is { IndirectAmount: not null });
            Check(s.Decision is { IndirectAmount: > 0 }, "The undefended attack's damage is assigned as indirect damage");
            var amount = s.Decision!.IndirectAmount!.Value; var sand = Sand(s);
            var toAlly = Allocate(s, new() { [ally] = Math.Min(amount, 2), [s.Player.IdentityId] = Math.Max(0, amount - 2) });
            toAlly = Settle(toAlly);
            Check(amount <= 2 ? Sand(toAlly) == sand : Sand(toAlly) == sand + 1, "Surging Sands follows the identity's damage only");
            var hit = Settle(Allocate(s, new() { [s.Player.IdentityId] = amount }));
            Check(Sand(hit) == sand + 1, "The identity took damage: Surging Sands");
        });
        Test("Sand Blast with two players: another player's defense takes the indirect damage, so no Surging Sands (rulings 58, 74)", () =>
        {
            var setup = Sandman() with { Seats = [new(k.Setup("she-hulk", "sandman").Identity, k.Setup("she-hulk", "sandman").Deck)] };
            var s = e.Create("mp", 7, setup: setup); for (var i = 0; i < 4 && s.Phase == Phase.Mulligan; i++) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Settle(s); s.MainScheme.Limit = 100;
            var other = s.Players[1].IdentityId;
            s = AsHero(s, 1);
            var sand = Sand(s);
            s = Fresh(e.ActivateEnemy(s, s.Villain.CardId, true));
            s = k.Settle(s, defender: other);
            Check(s.Phase != Phase.GameOver && Sand(s) == sand, "She-Hulk defended: no Surging Sands for the attacked Spider-Man");
            Check(s.Players[0].Health == s.Players[0].MaxHealth, "The attacked identity took no damage");
        });
        GameState AsHero(GameState s, int player)
        {
            if (s.Players[player].Form == Form.Hero) return s;
            var home = s.CurrentPlayer; s.CurrentPlayer = player;
            s.Players[player].Form = Form.Hero; s.Cards[s.Players[player].IdentityId] = s.Cards[s.Players[player].IdentityId] with { DefinitionId = e.Catalog.Identities[s.Setup.Seats![player - 1].Identity].HeroFace };
            s.CurrentPlayer = home; return s;
        }
        Test("Sandman (III): Sand Wave's attack gains overkill (not indirect); overkill damage to the identity resolves Surging Sands", () =>
        {
            var s = Start(Sandman("expert")); var villain = s.Villain.CardId;
            Move(s, villain, Zone.SetAside); var three = k.Put(s, "27063", Zone.Villain); s.Villains[0].CardId = three;
            var ally = Mine(s, "01067", Zone.Allies); var sand = Sand(s);
            s = Settle(e.ActivateEnemy(s, three, true), defender: ally);
            Check(s.Cards[ally].Zone != Zone.Allies && s.Players[0].Health < s.Players[0].MaxHealth, "The ally was defeated and the excess reached the identity: " + s.Cards[ally].Zone + " " + s.Players[0].Health + "/" + s.Players[0].MaxHealth + " " + string.Join(" | ", s.Events.TakeLast(12).Select(x => x.Message)));
            Check(Sand(s) == sand + 1, "Surging Sands");
        });
        Test("Hapless Pedestrians: each acceleration token placed on it deals 3 indirect damage to the first player", () =>
        {
            var s = Start(); var health = s.Player.Health;
            s = Settle(Run(s, new Effect(EffectKind.Chosen, k.Put(s, NowOrNever, Zone.Removed), Detail: "acceleration")));
            Check(s.Counters.GetValueOrDefault("acceleration") == 1 && s.Player.Health == health - 3, "1 token, 3 damage");
        });
        Test("Sand Form: damage you would deal Sandman discards it instead and resolves Surging Sands; boost reveals it", () =>
        {
            var s = Start(); var form = k.Put(s, SandForm, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), form));
            Check(s.Cards[form].Zone == Zone.Attachments && s.Cards[form].AttachedTo == s.Villain.CardId, "Attached to Sandman");
            var hp = s.Villain.Health; var sand = Sand(s);
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Villain.Health == hp && s.Cards[form].Zone == Zone.EncounterDiscard && Sand(s) == sand + 1, "Damage replaced, Sand Form discarded, Surging Sands");
            Check(e.Catalog.Definitions[SandForm].BoostStar, "A star boost: reveal this card");
        });
        Test("Sand Clone: ATK X from the sand counters; when defeated, Surging Sands", () =>
        {
            var s = Start(); var clone = Minion(s, SandClone);
            Check(e.Value(s, clone, Stat.Attack) == 4, "4 counters: ATK 4"); SetSand(s, 0); Check(e.Value(s, clone, Stat.Attack) == 0, "None: ATK 0");
            SetSand(s, 2); s.Cards[clone].Damage = 2;
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Attack, s.Player.Id, TargetId: clone)));
            Check(s.Cards[clone].Zone == Zone.EncounterDiscard && Sand(s) == 3, "Defeated: 3 counters after Surging Sands");
        });
        Test("Dirt Trap's defeat resolves Surging Sands twice; Tidal Sands enters with the counters as extra threat", () =>
        {
            var s = Start(); var trap = k.Put(s, DirtTrap, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), trap));
            var threat = s.Cards[trap].Counters["threat"];
            s = Settle(k.Apply(Fresh(s), new(CommandKind.Thwart, s.Player.Id, TargetId: trap)));
            if (s.Zones[Zone.SideSchemes].Contains(trap)) { s.Cards[trap].Counters["threat"] = 1; s = Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, trap, 1)); }
            Check(!s.Zones[Zone.SideSchemes].Contains(trap) && Sand(s) == 6, "Two Surging Sands: 6 counters (threat was " + threat + ")");
            var t = Start(); SetSand(t, 5); var tidal = k.Put(t, TidalSands, Zone.EncounterDeck); t = Settle(e.RevealEncounter(Fresh(t), tidal));
            Check(t.Cards[tidal].Counters["threat"] == 2 + 5, "2 printed + 5 sand counters");
        });
        Test("Sandslide: 2 counters and Surging Sands; stunned if a Sandman card was discarded; its boost resolves the same", () =>
        {
            var s = Start(); Deck(s, SandClone, "01186", "01187", "01188", "01189", "01186", "01187");
            s = Reveal(s, Sandslide);
            Check(Sand(s) == 7 && s.Player.Status.Stunned > 0, "7 counters; Sand Clone discarded: stunned");
            var n = Start(); Deck(n, "01186", "01187", "01188", "01189", "01186", "01187", "01188"); n = Reveal(n, Sandslide);
            Check(n.Player.Status.Stunned == 0, "No Sandman card: not stunned");
        });
        Test("Sand Storm: X indirect damage among the players; with no counters, 3 counters and it goes back into the deck", () =>
        {
            var s = Start(); SetSand(s, 3); var hp = s.Player.Health; s = Reveal(s, SandStorm);
            Check(s.Player.Health == hp - 3, "3 indirect damage");
            var z = Start(); SetSand(z, 0); var storm = k.Put(z, SandStorm, Zone.EncounterDeck); z = Settle(e.RevealEncounter(Fresh(z), storm));
            Check(Sand(z) == 3 && z.Cards[storm].Zone == Zone.EncounterDeck, "3 counters; shuffled back");
        });
        Test("Sand Smash (hero): Sandman attacks you with +1 ATK", () =>
        {
            var s = Start(); s = RevealNow(s, SandSmash);
            s = Until(s, x => x.Activation is not null);
            Check(s.Activation is { Attack: true } a && a.EnemyId == s.Villain.CardId, "Sandman attacks");
        });
        Test("City in Chaos: Panic in the Streets blanks Location and Persona supports; Rhino is steady with overkill and piercing", () =>
        {
            var s = Start(hero: false); var may = Mine(s, "01006", Zone.Supports); s.Player.Health -= 3; // Aunt May (Persona)
            Check(e.CanUseAbility(s, may), "Before: Aunt May's action");
            var panic = k.Put(s, Panic, Zone.SideSchemes); s.Cards[panic].Counters["threat"] = 5;
            Check(!e.CanUseAbility(s, may), "Panic in the Streets: her text box is blank");
            var rhino = Minion(s, Rhino);
            Check(e.HasKeyword(s, rhino, Keyword.Steady) && e.HasKeyword(s, rhino, Keyword.Overkill) && e.HasKeyword(s, rhino, Keyword.Piercing), "Steady, overkill, piercing");
        });
        Test("Calling in Favors: Rhino schemes with +2 SCH; out of play, he is found and engages you; in the Rhino scenario the villain schemes", () =>
        {
            var s = Start(); var rhino = s.Zones[Zone.EncounterDeck].First(x => s.Cards[x].DefinitionId == Rhino);
            s = Reveal(s, Favors);
            Check(s.Cards[rhino].Zone == Zone.Minions && s.Cards[rhino].AssignedTo == s.Player.Id, "Rhino engaged with you");
            var threat = s.MainScheme.Threat; s = Reveal(s, Favors);
            Check(s.MainScheme.Threat == threat + 2, "Rhino schemes with +2 (no printed SCH)");
            var r = Start(Sandman(scenario: "rhino", module: "city_in_chaos")); var before = r.MainScheme.Threat; r = Reveal(r, Favors);
            Check(r.MainScheme.Threat >= before + 2 + e.Value(r, r.Villain.CardId, Stat.Scheme) - 1 && !r.Zones[Zone.Minions].Any(x => r.Cards[x].DefinitionId == Rhino), "Villain Rhino schemes with +2; the minion stays out");
        });
        Test("Now or Never (peril): exhaust a character and spend 1 resource, or 1 acceleration token", () =>
        {
            var s = Start(); var hand = k.Put(s, "01088", Zone.Hand);
            s = RevealNow(s, NowOrNever);
            s = Until(s, x => x.Decision is not null);
            Check(s.Decision!.Options.Any(o => o.Value.StartsWith("exhaust:")) && s.Decision.Options.All(o => o.Value != "pay"), "Exhaust options, no plain payment");
            var paid = Settle(s, "exhaust:" + s.Player.IdentityId);
            Check(!paid.Cards[paid.Player.IdentityId].Ready && paid.Cards[hand].Zone == Zone.PlayerDiscard && paid.Counters.GetValueOrDefault("acceleration") == 0, "Exhausted and paid");
            var token = Settle(s, "alternative");
            Check(token.Counters.GetValueOrDefault("acceleration") == 1, "Or the acceleration token");
            var poor = Start(); poor = RevealNow(poor, NowOrNever);
            poor = Until(poor, x => x.Decision is not null);
            Check(poor.Decision!.Options.Count == 1, "No resource: only the token");
        });
        Test("Common Criminal: alter-ego action spends [physical] for 3 damage; defeated this way, draw 1 or remove 3 threat from a side scheme", () =>
        {
            var s = Start(hero: false); var criminal = Minion(s, Criminal); var strength = k.Put(s, "01090", Zone.Hand);
            Check(e.CanUseAbility(s, criminal), "Offered in alter-ego form");
            s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, criminal));
            s = k.Apply(Fresh(s), new(CommandKind.PlayCard, s.Player.Id, criminal, CardIds: [strength]));
            Check(s.Cards[criminal].Zone != Zone.Minions && s.Decision is { } d && d.Options.Any(o => o.Value == "draw"), "Defeated: the choice");
            var hand = s.Zones[Zone.Hand].Count; s = Settle(s, "draw"); Check(s.Zones[Zone.Hand].Count == hand + 1, "Drew 1");
            var h = Start(); Check(!e.CanUseAbility(h, Minion(h, Criminal)), "Not in hero form");
        });
        Test("Friends and Family: stays in your play area; +1 cost for your events in hero form; discard an identity-specific card to discard it", () =>
        {
            var s = Start(); s = Reveal(s, Family);
            var family = s.Zones[Zone.Supports].Single(x => s.Cards[x].DefinitionId == Family);
            var swing = k.Put(s, "01005", Zone.Hand); // Swinging Web Kick, Spider-Man's event (cost 3)
            Check(e.Cost(s, swing) == 4, "Event costs 1 more in hero form");
            var a = Fresh(s); a.Player.Form = Form.AlterEgo; a.Cards[a.Player.IdentityId] = a.Cards[a.Player.IdentityId] with { DefinitionId = e.Identity(a).AlterEgoFace };
            Check(e.Cost(a, swing) == 3, "Not in alter-ego form");
            Check(e.CanUseAbility(a, family), "Alter-Ego Action with an identity-specific card in hand");
            a = Settle(k.Apply(a, new(CommandKind.UseAbility, a.Player.Id, family)), swing);
            Check(a.Cards[family].Zone == Zone.EncounterDiscard && a.Cards[swing].Zone == Zone.PlayerDiscard, "Discarded both");
        });
        Test("Volunteer Work: cannot be thwarted; alter-ego action removes threat equal to REC, drawing 1 for a Civilian", () =>
        {
            var s = Start(); var work = k.Put(s, Volunteer, Zone.EncounterDeck); s = Settle(e.RevealEncounter(Fresh(s), work));
            Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(work), "Not a thwart target");
            var a = Fresh(s); a.Player.Form = Form.AlterEgo; a.Cards[a.Player.IdentityId] = a.Cards[a.Player.IdentityId] with { DefinitionId = e.Identity(a).AlterEgoFace };
            var r1 = k.Put(a, "01088", Zone.Hand); var r2 = k.Put(a, "01089", Zone.Hand); var threat = a.Cards[work].Counters["threat"];
            a = k.Apply(a, new(CommandKind.UseAbility, a.Player.Id, work)); a = k.Apply(Fresh(a), new(CommandKind.PlayCard, a.Player.Id, work, CardIds: [r1, r2]));
            a = Settle(a);
            Check(!a.Zones[Zone.SideSchemes].Contains(work) || a.Cards[work].Counters["threat"] == threat - e.IdentityRecovery(a), "Threat removed equal to REC");
            Check(a.Zones[Zone.Hand].Count == 0, "Peter Parker is no Civilian: no draw");
            var q = Start(Sandman(identity: "quicksilver"), hero: false); var qwork = k.Put(q, Volunteer, Zone.SideSchemes); q.Cards[qwork].Counters["threat"] = 9;
            var q1 = k.Put(q, "01088", Zone.Hand); var q2 = k.Put(q, "01089", Zone.Hand);
            q = k.Apply(Fresh(q), new(CommandKind.UseAbility, q.Player.Id, qwork)); q = Settle(k.Apply(Fresh(q), new(CommandKind.PlayCard, q.Player.Id, qwork, CardIds: [q1, q2])));
            Check(q.Cards[qwork].Counters["threat"] == 9 - e.IdentityRecovery(q) && q.Zones[Zone.Hand].Count == 1, "Pietro Maximoff (Civilian): REC removed, 1 card drawn");
        });
        Test("\"Threat or Menace?\": you may change form; hero form places 2 threat; alter-ego form locks your next turn's form change", () =>
        {
            var s = Start(); var threat = s.MainScheme.Threat; var stay = Reveal(s, Menace, "stay");
            Check(stay.MainScheme.Threat == threat + 2 && stay.Player.Form == Form.Hero, "Stayed a hero: 2 threat");
            var flip = Reveal(Start(), Menace, "Change to");
            Check(flip.Player.Form == Form.AlterEgo, "Changed to alter-ego");
            var next = Fresh(flip); next.Turn++; next.Phase = Phase.Player; next.TurnUses.Clear(); Check(!GameEngine.CanChangeForm(next), "Locked during the next turn");
            next.Turn++; Check(GameEngine.CanChangeForm(next), "Free afterwards");
        });
        Test("Loose Ends: finds your obligation anywhere, even removed from the game, and reveals it; none found: surge; a change to alter-ego discards at random", () =>
        {
            var s = Start(hero: false); var obligation = e.Identity(s).Obligation;
            var copy = s.Cards.Values.FirstOrDefault(x => x.DefinitionId == obligation)?.Id ?? k.Put(s, obligation, Zone.EncounterDeck);
            Move(s, copy, Zone.Removed);
            s = Reveal(s, LooseEnds);
            Check(s.Events.Any(x => x.Message == "Loose Ends reveals " + e.Catalog.Definitions[obligation].Name + "."), "Revealed from the removed-from-game area");
            var none = Start(hero: false); foreach (var x in none.Cards.Values.Where(x => x.DefinitionId == obligation).ToList()) Move(none, x.Id, Zone.PlayerDiscard);
            none = Reveal(none, LooseEnds); Check(none.Events.Any(x => x.Message.StartsWith("Loose Ends finds no copy")), "Not found: surge");
            var hero = Start(); for (var i = 0; i < 3; i++) k.Put(hero, "01088", Zone.Hand);
            var hand = hero.Zones[Zone.Hand].Count;
            hero = Reveal(hero, LooseEnds, "flip");
            Check(hero.Player.Form == Form.AlterEgo && hero.Events.Any(x => x.Message.StartsWith("Loose Ends: you changed")), "Flipped to alter-ego during Eviction Notice: a random discard");
            var stays = Start(hero: false); for (var i = 0; i < 3; i++) k.Put(stays, "01088", Zone.Hand);
            stays = Reveal(stays, LooseEnds); Check(!stays.Events.Any(x => x.Message.StartsWith("Loose Ends: you changed")), "Already in alter-ego form: no discard");
        });
        Test("fuzz: both modes, three players, and the two sets against other villains", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Sandman(), Sandman("expert", "thor"),
                Sandman() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Sandman("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("quicksilver", c.Setups.First(x => x.Identity == "quicksilver").Deck)] },
                Sandman(scenario: "rhino", module: "city_in_chaos"), Sandman("expert", scenario: "klaw", module: "down_to_earth") };
            foreach (var setup in setups) for (uint seed = 1; seed <= 6; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
        });
        Test("checkpoints: City Streets' choice and Now or Never's choice restore to the same outcome", () =>
        {
            var s = Start(); s = k.Apply(Fresh(s), new(CommandKind.UseAbility, s.Player.Id, StreetsOf(s)));
            var a = Settle(s, s.Player.IdentityId); var b = Settle(e.Restore(e.Checkpoint(s)), s.Player.IdentityId);
            Check(e.Checkpoint(a) == e.Checkpoint(b), "City Streets choice restores");
            var n = Start(); n = RevealNow(n, NowOrNever);
            n = Until(n, x => x.Decision is not null);
            Check(e.Checkpoint(Settle(n, "alternative")) == e.Checkpoint(Settle(e.Restore(e.Checkpoint(n)), "alternative")), "Now or Never restores");
        });
    }
}
