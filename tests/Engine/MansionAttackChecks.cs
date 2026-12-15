using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C14.4: Mansion Attack. Rules: the Mutant Genesis rulebook (docs/rules/mutant-genesis-rules.md: Multiple villains, Variable main
// schemes), the printed cards, RR v1.8 (Victory X and the victory display, Toughness: a tough status card as it enters play,
// Steady, Retaliate), and the FFG rulings in docs/rules/rulings.md (Brotherhood Beatdown counts the villain and minions by name).
static class MansionAttackChecks
{
    const string AvalancheA = "32121a", BlobA = "32122a", PyroA = "32123a", ToadA = "32124a", AvalancheB = "32121b", Strikes = "32125b",
        Atrium = "32126b", Cafeteria = "32127b", Court = "32128b", Courtyard = "32129b", School = "32130", Beatdown = "32131", GroundSwell = "32132",
        Students = "32136", Siege = "32137", AvalancheMinion = "32073", PyroMinion = "32075", BlobMinion = "32074";
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C14.4 " + name, () => { run(); return Task.CompletedTask; }));
        void Check(bool ok, string why) => Kit.Check(ok, why);
        var c = e.Catalog;
        GameSetup Mansion(string difficulty = "standard", string identity = "spider-man", string module = "mystique") =>
            c.Setups.First(x => x.Identity == identity && x.Scenario == "mansion-attack" && x.Difficulty == difficulty && x.Modules.SequenceEqual([module]));
        GameState Fresh(GameState s) => e.Restore(e.Checkpoint(s));
        // Without the minions and dealt cards of setup, so each check counts its own.
        GameState Start(GameSetup? setup = null, bool hero = true, uint seed = 7)
        {
            var s = k.Start(setup ?? Mansion(), seed, hero); k.ClearHand(s);
            foreach (var m in s.Zones[Zone.Minions].ToArray()) { Move(s, m, Zone.EncounterDiscard); s.Cards[m] = s.Cards[m] with { AssignedTo = null }; }
            return s;
        }
        GameState Settle(GameState s, string? take = null, string defender = "none") => k.Settle(Fresh(s), choose: take is null ? null : x => x.Decision!.Options.FirstOrDefault(o => o.Value == take || o.Value.Contains(take, StringComparison.Ordinal) || o.Label.Contains(take, StringComparison.OrdinalIgnoreCase))?.Value, defender: defender);
        GameState Run(GameState s, params Effect[] effects) { s.Queue.InsertRange(0, effects); s.Acknowledgment = new(NextId(s), "Test", "Staged resolution", []); return k.Ack(s); }
        GameState Reveal(GameState s, string code, string? take = null) { var id = k.Put(s, code, Zone.EncounterDeck); return Settle(e.RevealEncounter(Fresh(s), id), take); }
        // Make the villain in play a given one (its card takes that definition; the one holding it in the deck takes the other).
        void Villain(GameState s, string code)
        {
            var current = s.Cards[s.Villain.CardId].DefinitionId; if (current == code) return;
            if (s.Zones[Zone.SetAside].FirstOrDefault(x => s.Cards[x].DefinitionId == code) is { } other) s.Cards[other] = s.Cards[other] with { DefinitionId = current };
            s.Cards[s.Villain.CardId] = s.Cards[s.Villain.CardId] with { DefinitionId = code };
            s.Villain.MaxHealth = s.Villain.Health = e.HitPoints(s, s.Villain.CardId);
        }
        void Scheme(GameState s, string code)
        {
            var current = s.Cards[s.MainScheme.CardId].DefinitionId; if (current == code) return;
            if (s.Zones[Zone.MainSchemeDeck].FirstOrDefault(x => s.Cards[x].DefinitionId == code) is { } other) s.Cards[other] = s.Cards[other] with { DefinitionId = current };
            s.Cards[s.MainScheme.CardId] = s.Cards[s.MainScheme.CardId] with { DefinitionId = code };
        }
        string Minion(GameState s, string code) { var id = k.Put(s, code, Zone.Minions); s.Cards[id] = s.Cards[id] with { AssignedTo = s.Player.Id }; return id; }
        string Mine(GameState s, string code, Zone zone) { var id = k.Put(s, code, zone); s.Cards[id] = s.Cards[id] with { ControllerId = s.Player.Id, OwnerId = s.Player.Id }; s.Cards[id].Ready = true; return id; }
        GameState Kill(GameState s) { s.Villain.Status.Tough = 0; s.Villain.Health = 1; return Settle(Run(s, new Effect(EffectKind.Damage, s.Player.IdentityId, s.Villain.CardId, 1))); }
        GameState Defeat(GameState s, string scheme, string? take = null) { s.Cards[scheme].Counters["threat"] = 1; return Settle(Run(s, new Effect(EffectKind.RemoveThreat, s.Player.IdentityId, scheme, 1)), take); }
        GameState Activate(GameState s, string enemy, string how, string defender = "none") => Settle(Run(s, new Effect(EffectKind.Activate, enemy, Detail: how)), defender: defender);
        bool Said(GameState s, int before, string text) => Kit.Since(s, before).Any(x => x.Message.Contains(text, StringComparison.Ordinal));
        int InVictory(GameState s, string type) => s.Zones[Zone.VictoryDisplay].Count(x => c.Definitions[s.Cards[x].DefinitionId].Type == type);
        string? SchemeOf(GameState s, string code) => s.Zones[Zone.SideSchemes].FirstOrDefault(x => s.Cards[x].DefinitionId == code);

        Test("catalog: Mansion Attack in both modes with Brotherhood required and Mystique recommended; Save the School set aside; the four 2A sides share one name", () =>
        {
            var (_, enc, _) = c.Recipes(Mansion());
            Check(enc.ContainsKey(Beatdown) && enc.ContainsKey(AvalancheMinion) && enc.ContainsKey("32082") && !enc.ContainsKey(School), "Mansion Attack, Brotherhood and Mystique; not Save the School");
            Check(c.Scenarios["mansion-attack"].ClientFixedModules!.SequenceEqual(["brotherhood"]) && c.ScenarioModules["mansion-attack"][0].SequenceEqual(["mystique"]), "Brotherhood fixed, Mystique first");
            Check(c.Scenarios["mansion-attack"].VillainDeck && c.Scenarios["mansion-attack"].ShuffledMainSchemes && c.Setups.Any(x => x.Scenario == "mansion-attack" && x.Difficulty == "expert"), "A villain deck; Expert offered");
            Check(new[] { "32126a", "32127a", "32128a", "32129a" }.All(x => c.Definitions[x].Name == "Attack on Xavier's"), "Every 2A is Attack on Xavier's");
        });
        Test("setup: Save the School in play; one villain of four in play, the others a shuffled villain deck; The Brotherhood Strikes! deals each player a card and goes to the victory display; a main scheme 2 in play", () =>
        {
            var s = k.Start(Mansion(), 7);
            Check(s.Zones[Zone.Environments].Any(x => s.Cards[x].DefinitionId == School), "Save the School");
            Check(s.Zones[Zone.SetAside].Count(x => c.Definitions[s.Cards[x].DefinitionId].Type == "villain") == 3 && c.Definitions[s.Cards[s.Villain.CardId].DefinitionId].Id.EndsWith('a'), "One A villain in play, three in the deck");
            Check(InVictory(s, "main_scheme") == 1 && s.Zones[Zone.VictoryDisplay].Any(x => s.Cards[x].DefinitionId == Strikes), "The Brotherhood Strikes! in the victory display");
            Check(new[] { Atrium, Cafeteria, Court, Courtyard }.Contains(s.Cards[s.MainScheme.CardId].DefinitionId) && s.Zones[Zone.MainSchemeDeck].Count == 3, "A main scheme 2B; three left");
            var firsts = Enumerable.Range(1, 12).Select(seed => { var x = k.Start(Mansion(), (uint)seed); return x.Cards[x.Villain.CardId].DefinitionId; }).Distinct().Count();
            Check(firsts >= 3, $"The first villain varies with the seed ({firsts} of 4 in 12 games)");
            var ex = k.Start(Mansion("expert"), 7); Check(c.Definitions[ex.Cards[ex.Villain.CardId].DefinitionId].Id.EndsWith('b'), "Expert: B sides");
        });
        Test("Save the School: a defeated villain goes to the victory display; each player is dealt an encounter card and the next villain is revealed; the second (Standard) wins, the third in Expert", () =>
        {
            var s = Start(); var first = s.Villain.CardId; var dealt = s.Zones[Zone.DealtEncounter].Count;
            s = Kill(s);
            Check(s.Cards[first].Zone == Zone.VictoryDisplay && s.Phase != Phase.GameOver, "The first villain in the victory display, the game goes on");
            Check(s.Villain.CardId != first && s.Villain.Health == s.Villain.MaxHealth && s.Zones[Zone.SetAside].Count(x => c.Definitions[s.Cards[x].DefinitionId].Type == "villain") == 2, "The next villain at full health");
            Check(s.Zones[Zone.DealtEncounter].Count == dealt + 1, "One encounter card dealt");
            s = Kill(s); Check(s.Phase == Phase.GameOver && s.Result == "Victory", "Two villains: the players win");
            var x = Start(Mansion("expert")); x = Kill(x); x = Kill(x); Check(x.Phase != Phase.GameOver, "Expert: not yet at two");
            x = Kill(x); Check(x.Phase == Phase.GameOver && x.Result == "Victory", "Expert: three win");
        });
        Test("Save the School: a minion with the new villain's title engaged with a player is discarded and the villain activates against that player", () =>
        {
            var s = Start(hero: false); Villain(s, AvalancheA);
            var next = s.Zones[Zone.SetAside].Where(x => s.Cards[x].Counters.ContainsKey("internal:villain-deck")).OrderBy(x => s.Cards[x].Counters["internal:villain-deck"]).First();
            var name = c.Definitions[s.Cards[next].DefinitionId].Name;
            var minion = Minion(s, name switch { "Blob" => BlobMinion, "Pyro" => PyroMinion, _ => "32076" });
            var before = s.Events.Count; s = Kill(s);
            Check(s.Cards[minion].Zone != Zone.Minions, "The minion is discarded");
            Check(Said(s, before, $"{name} schemes."), "The new villain activates against you");
        });
        Test("main schemes 2: completed, each goes to the victory display and the next is revealed; three main schemes there lose", () =>
        {
            var s = Start(); var first = s.MainScheme.CardId;
            s.MainScheme.Threat = s.MainScheme.Limit - 1; s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Cards[first].Zone == Zone.VictoryDisplay && InVictory(s, "main_scheme") == 2 && s.Phase != Phase.GameOver, "To the victory display");
            Check(s.MainScheme.CardId != first && s.MainScheme.Threat == c.Definitions[s.Cards[s.MainScheme.CardId].DefinitionId].BaseThreat, "The next main scheme 2B");
            s.MainScheme.Threat = s.MainScheme.Limit - 1; s = Settle(Run(s, new Effect(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, 1)));
            Check(s.Phase == Phase.GameOver && s.Result == "Defeat" && s.BoundaryReason!.Contains("3 main schemes"), "Three main schemes in the victory display: the players lose");
        });
        Test("the constants: The Atrium (steady), The Cafeteria (retaliate 1), The Basketball Court (toughness entering play only) and The Courtyard (+1 ATK)", () =>
        {
            var a = Start(); Scheme(a, Atrium);
            Check(e.HasKeyword(a, a.Player.IdentityId, Keyword.Steady) && e.HasKeyword(a, a.Villain.CardId, Keyword.Steady), "Steady: hero and villain");
            var f = Start(); Scheme(f, Cafeteria); f.Player.Status.Tough = 0; var vh = f.Villain.Health; f.Villain.Status.Tough = 0;
            f = Activate(f, f.Villain.CardId, "attack");
            Check(e.KeywordValue(f, f.Player.IdentityId, Keyword.Retaliate) == 1 && f.Villain.Health == vh - 1, "Retaliate 1: the hero deals 1 to the attacking villain");
            var b = Start(); var before = Minion(b, BlobMinion); b.Cards[before].Status.Tough = 0; Scheme(b, Court);
            Check(b.Cards[before].Status.Tough == 0, "Already in play: no tough status card");
            b = Reveal(b, PyroMinion); var pyro = b.Zones[Zone.Minions].Single(x => b.Cards[x].DefinitionId == PyroMinion);
            Check(b.Cards[pyro].Status.Tough == 1, "Entering play: a tough status card");
            var y = Start(); Scheme(y, Atrium); var atk = e.Value(y, y.Player.IdentityId, Stat.Attack); var vatk = e.Value(y, y.Villain.CardId, Stat.Attack); Scheme(y, Courtyard);
            Check(e.Value(y, y.Player.IdentityId, Stat.Attack) == atk + 1 && e.Value(y, y.Villain.CardId, Stat.Attack) == vatk + 1, $"+1 ATK: hero {atk} → {e.Value(y, y.Player.IdentityId, Stat.Attack)}, villain {vatk} → {e.Value(y, y.Villain.CardId, Stat.Attack)}; scheme {y.Cards[y.MainScheme.CardId].DefinitionId} in {y.Cards[y.MainScheme.CardId].Zone}");
        });
        Test("the villains: Avalanche exhausts an ally, Blob stuns, Pyro burns the top 2 cards, Toad discards at random", () =>
        {
            var s = Start(); Villain(s, AvalancheA); var ally = Mine(s, "01002", Zone.Allies); s.Player.Status.Tough = 0;
            s = Activate(s, s.Villain.CardId, "attack"); Check(!s.Cards[ally].Ready, "Avalanche: the ally is exhausted");
            var b = Start(); Villain(b, BlobA); b.Player.Status.Tough = 0; b = Activate(b, b.Villain.CardId, "attack");
            Check(b.Player.Status.Stunned > 0, "Blob: stunned");
            var p = Start(); Villain(p, PyroA); var deck = p.Zones[Zone.PlayerDeck].Count; var before = p.Events.Count; p = Activate(p, p.Villain.CardId, "attack");
            Check(p.Zones[Zone.PlayerDeck].Count <= deck - 2 && Said(p, before, "printed resource icon"), "Pyro: the top 2 cards discarded");
            var t = Start(); Villain(t, ToadA); t.Player.Status.Tough = 0; Mine(t, "01088", Zone.Hand); Mine(t, "01089", Zone.Hand);
            t = Activate(t, t.Villain.CardId, "attack"); Check(t.Zones[Zone.Hand].Count == 1, "Toad: a random card discarded");
        });
        Test("Brotherhood Beatdown: one effect for each named enemy in play, villain or minion (ruling, October 2025)", () =>
        {
            var s = Start(); Villain(s, AvalancheA); Minion(s, PyroMinion); var before = s.Events.Count;
            s = Reveal(s, Beatdown);
            Check(!s.Cards[s.Player.IdentityId].Ready && Said(s, before, "(Pyro): 2 indirect damage") && !Said(s, before, "(Blob)"), "Avalanche and Pyro: identity exhausted, 2 indirect damage");
        });
        Test("Ground Swell: Avalanche activates against you; with no Avalanche in play the minion is revealed; its boost gives the villain Avalanche another boost card", () =>
        {
            var s = Start(hero: false); Villain(s, AvalancheA); var before = s.Events.Count; s = Reveal(s, GroundSwell);
            Check(Said(s, before, "Avalanche schemes."), "The villain Avalanche activates");
            var n = Start(); Villain(n, BlobA); n = Reveal(n, GroundSwell);
            Check(n.Zones[Zone.Minions].Any(x => n.Cards[x].DefinitionId == AvalancheMinion), "The Avalanche minion is revealed");
            var b = Start(); Villain(b, AvalancheA); k.Top(b, Zone.EncounterDeck, GroundSwell); before = b.Events.Count; b = Activate(b, b.Villain.CardId, "attack");
            Check(Said(b, before, "Avalanche gets an additional boost card"), "Boost: another boost card");
        });
        Test("Protect the Students (hinder) gives its defeater an ally from deck or discard pile; Under Siege places 3 threat per Brotherhood of Mutants character", () =>
        {
            var s = Start(); s = Reveal(s, Students); var students = SchemeOf(s, Students)!;
            Check(s.Cards[students].Counters["threat"] == 2 + 2, "2 + Hinder 2");
            var ally = k.Put(s, "01002", Zone.PlayerDiscard); s.Cards[ally] = s.Cards[ally] with { OwnerId = s.Player.Id };
            s = Defeat(s, students); Check(s.Zones[Zone.Hand].Any(x => c.Definitions[s.Cards[x].DefinitionId].Type == "ally"), "An ally to hand");
            var u = Start(); Minion(u, BlobMinion); u = Reveal(u, Siege);
            Check(u.Cards[SchemeOf(u, Siege)!].Counters["threat"] == 6, $"Villain and Blob: 6 threat, not {u.Cards[SchemeOf(u, Siege)!].Counters["threat"]}");
        });
        Test("fuzz: both modes, three and four players, and another modular set", () =>
        {
            var fuzzer = new Fuzzer(e); var coverage = new Fuzzer.Coverage();
            var setups = new List<GameSetup> { Mansion(), Mansion("expert", "thor"), Mansion(module: "sentinels", identity: "black-panther"),
                Mansion() with { Seats = [new SeatSetup("she-hulk", "she-hulk-aggression-core"), new SeatSetup("captain-marvel", "captain-marvel-leadership-core")] },
                Mansion("expert", "iron-man") with { Seats = [new SeatSetup("black-panther", "black-panther-protection-core"), new SeatSetup("nova", c.Setups.First(x => x.Identity == "nova").Deck), new SeatSetup("hulk", "hulk-aggression")] } };
            var seeds = uint.Parse(Environment.GetEnvironmentVariable("MC_C144_SEEDS") ?? "6");
            foreach (var setup in setups) for (uint seed = 1; seed <= seeds; seed++) { var r = fuzzer.Play(setup, seed, coverage); Check(r.Passed, $"{Kit.Name(setup)} seats {setup.Seats?.Count ?? 0} seed {seed}: {r.Failure}"); }
            if (seeds > 6) Console.WriteLine("C14.4 fuzz outcomes: " + string.Join("; ", coverage.Outcomes.OrderByDescending(o => o.Value).Take(12).Select(o => o.Value + " " + o.Key)));
        });
    }
}
