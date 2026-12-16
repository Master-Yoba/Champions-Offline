using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MojoManiaChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        var milestone = "C16.1";
        void Test(string name, Action body) => tests.Add((milestone + " " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(string module = "crime")
        {
            var s = k.Start(GameSetup.Default with { Modules = [module] }, 7, true);
            k.ClearHand(s);
            s.MainScheme.Threat = 2;
            s.MainScheme.Limit = 100;
            return s;
        }
        GameState Reveal(GameState s, string code, Zone from = Zone.EncounterDeck, string? choice = null)
        {
            var id = k.Find(s, code);
            if (s.Cards[id].Zone != from) Move(s, id, from);
            return k.Settle(e.RevealEncounter(s, id), choose: st => choice);
        }
        Test("a Show from the deck replaces a Setting and grants incite to its surge", () =>
        {
            var s = Start();
            var old = k.Put(s, "24060", Zone.Environments);
            var side = k.Find(s, "39037");
            s.Zones[Zone.EncounterDeck].Remove(side);
            s.Zones[Zone.EncounterDeck].Insert(0, side);
            s = Reveal(s, "39035");
            Kit.Check(s.Cards[old].Zone == Zone.EncounterDiscard && s.Cards[side].Zone == Zone.SideSchemes, "replace and surge");
            Kit.Check(s.MainScheme.Threat == 3 && s.Cards[side].Counters["threat"] == 6, "incite and hinder");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Thwart) == 2, "Spider-Man +1 THW");
            Kit.Check(e.KeywordValue(s, s.Villain.CardId, Keyword.Incite) == 1, "villain also gains incite");
        });
        Test("set-aside Show does not surge and crime scene locks all other schemes", () =>
        {
            var s = Reveal(Start(), "39035", Zone.SetAside);
            Kit.Check(s.MainScheme.Threat == 2 && s.EncounterReveals.Count == 1, "no surge");
            s = Reveal(Reveal(s, "39038"), "39037");
            Kit.Check(e.SchemeTargets(s).SequenceEqual([k.Find(s, "39037")]), "only investigation allowed");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 0, "Law and Order");
        });
        Test("three symbol-specific actions survive payment restore and collect clues", () =>
        {
            var s = Reveal(Start(), "39036");
            var obligation = k.Find(s, "39036");
            Kit.Check(e.Acceleration(s) == 1, "obligation adds acceleration");
            foreach (var (code, resource) in new[] { ("39037", "01089"), ("39038", "01088"), ("39039", "01090") })
            {
                s = Reveal(s, code);
                var side = k.Find(s, code);
                s.Cards[side].Counters["threat"] = 2;
                var payment = k.Put(s, resource, Zone.Hand);
                s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, side));
                Kit.Check(s.Payment is { Variable: true }, "variable spend");
                s = e.Restore(e.Checkpoint(s));
                s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, side, CardIds: [payment])));
                Kit.Check(s.Cards[side].Zone == Zone.EncounterDiscard, "two symbols remove two threat");
            }
            Kit.Check(s.Cards[obligation].Zone == Zone.EncounterDiscard && e.Acceleration(s) == 0, "third clue removes obligation");
        });
        Test("Elementary moves all threat and defeats the chosen scheme", () =>
        {
            var s = Reveal(Start(), "39039");
            var side = k.Find(s, "39039");
            s = Reveal(s, "39040", choice: side);
            Kit.Check(s.MainScheme.Threat == 8 && s.Cards[side].Zone == Zone.EncounterDiscard, "threat moved");
        });
        Test("Elementary finds a side scheme when there is none in play", () =>
        {
            var s = Start();
            var side = k.Find(s, "39038");
            s.Zones[Zone.EncounterDeck].Remove(side);
            s.Zones[Zone.EncounterDeck].Insert(0, side);
            s = Reveal(s, "39040");
            Kit.Check(s.Cards[side].Zone == Zone.SideSchemes, "found and revealed");
        });
        Test("Fantasy adds hand size and Mana Drain discards printed symbols after drawing", () =>
        {
            var s = Start("fantasy");
            var size = e.HandSize(s);
            s = Reveal(s, "39041", Zone.SetAside);
            Kit.Check(e.HandSize(s) == size + 1, "hand size");
            var mental = k.Put(s, "01089", Zone.Hand);
            var physical = k.Put(s, "01090", Zone.Hand);
            var n = s.Zones[Zone.PlayerDeck].Count;
            s = Reveal(s, "39046", choice: "Mental");
            Kit.Check(s.Cards[mental].Zone == Zone.PlayerDiscard && s.Cards[physical].Zone == Zone.Hand &&
                s.Zones[Zone.PlayerDeck].Count == n - 2 && s.Zones[Zone.Hand].All(c =>
                    !e.Definition(s, c).Resources.Any(r => r.Symbol == "Mental")), "draw before discard");
        });
        Test("Dragon takes double damage from Black Cat and draws four on defeat", () =>
        {
            var s = Start("fantasy");
            var dragon = k.Find(s, "39042");
            Move(s, dragon, Zone.Minions);
            var cat = k.Put(s, "01002", Zone.Allies);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, cat, dragon)));
            Kit.Check(s.Cards[dragon].Damage == 2, "printed Energy");
            s.Cards[dragon].Damage = 9;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: dragon)));
            Kit.Check(s.Zones[Zone.Hand].Count == 4 && s.Cards[dragon].Zone == Zone.EncounterDiscard, "reward");
        });
        Test("Goblin resists basic damage and loses to a printed physical resource", () =>
        {
            var s = Start("fantasy");
            var goblin = k.Find(s, "39043");
            Move(s, goblin, Zone.Minions);
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: goblin)));
            Kit.Check(s.Cards[goblin].Zone == Zone.Minions && s.Cards[goblin].Damage == 0, "prevention");
            var ally = k.Put(s, "01058", Zone.Allies);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, goblin)));
            Kit.Check(s.Cards[goblin].Zone == Zone.EncounterDiscard && s.MainScheme.Threat == 0, "reward");
        });
        Test("Troll takes extra mental damage and offers a discarded ally", () =>
        {
            var s = Start("fantasy");
            var troll = k.Find(s, "39044");
            Move(s, troll, Zone.Minions);
            var ally = k.Put(s, "01002", Zone.PlayerDiscard);
            var hit = k.Put(s, "01005", Zone.Hand);
            var payment = k.Put(s, "01014", Zone.Hand);
            s.Cards[troll].Damage = 0;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, hit, troll));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, hit, troll, CardIds: [payment]));
            s = k.Settle(s, choose: st => st.Decision!.Options.Any(o => o.Value == ally) ? ally : null);
            Kit.Check(s.Cards[ally].Zone == Zone.Allies, "discarded ally returned");
        });
        Test("Fetch Quest resolves each search in player order and restores the active seat", () =>
        {
            var s = k.Start(GameSetup.Default with { Modules = ["fantasy"],
                Seats = [new("she-hulk", "she-hulk-aggression-core")] }, 7);
            s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            var quest = k.Find(s, "39045");
            Move(s, quest, Zone.SideSchemes);
            s.Cards[quest].Counters["threat"] = 1;
            var order = new List<string>();
            s = k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: quest));
            s = k.Settle(s, st =>
            {
                var search = st.Decision!.Options.Any(o => o.Value == "search");
                order.Add(st.Player.Id);
                return search ? "search" : "skip";
            });
            var first = s.Players[0].Id;
            var second = s.Players[1].Id;
            Kit.Check(order.SequenceEqual([first, first, second, second]) && s.Player.Id == first,
                "each player finishes before the next offer");
        });
        Test("Fetch Quest searches on defeat and plays a legal card at no resource cost", () =>
        {
            var s = Start("fantasy");
            var quest = k.Find(s, "39045");
            Move(s, quest, Zone.SideSchemes);
            s.Cards[quest].Counters["threat"] = 1;
            var aunt = k.Find(s, "01006");
            s = k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: quest));
            s = k.Settle(e.Restore(e.Checkpoint(s)), choose: st =>
            {
                if (st.Decision!.Options.Any(o => o.Value == "search")) return "search";
                Kit.Check(st.Decision.Options.All(o => !st.Cards.ContainsKey(o.Value) ||
                    e.Definition(st, o.Value).Type != "resource"), "resources excluded");
                return aunt;
            });
            Kit.Check(s.Cards[aunt].Zone == Zone.Supports && s.Payment == null, "played without payment");
        });
        milestone = "C16.2";
        Test("Horror grants quickstrike and reduces ally consequences only against minions", () =>
        {
            var s = Reveal(Start("horror"), "39047", Zone.SetAside);
            var pack = k.Find(s, "39052");
            var hp = s.Player.Health;
            s = Reveal(s, "39052");
            Kit.Check(s.Player.Health < hp, "quickstrike");
            var ally = k.Put(s, "01058", Zone.Allies);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, pack)));
            Kit.Check(s.Cards[ally].Damage == 0, "no consequence");
        });
        Test("Werewolf Pack consumes its captive once instead of being defeated", () =>
        {
            var s = Start("horror");
            var ally = k.Put(s, "01002", Zone.Allies);
            var pack = k.Find(s, "39052");
            s = Reveal(s, "39052");
            Kit.Check(s.Cards[ally].Zone == Zone.Captured, "captured");
            s.Cards[pack].Damage = e.HitPoints(s, pack) - 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: pack)));
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Cards[pack].Damage == 0 &&
                s.Cards[pack].Zone == Zone.Minions, "replacement");
        });
        Test("Bandolier pays on reveal and pierces Vampire", () =>
        {
            var s = Start("horror");
            var pay = k.Put(s, "01089", Zone.Hand);
            var stakes = k.Find(s, "39048");
            var vampire = k.Top(s, Zone.EncounterDeck, "39051");
            s = Reveal(s, "39048", choice: pay);
            Kit.Check(s.Cards[stakes].AttachedTo == s.Player.IdentityId && s.Cards[pay].Zone == Zone.PlayerDiscard, "paid");
            s.Cards[vampire].Status.Tough = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: vampire)), useInterrupt: true);
            Kit.Check(s.Cards[stakes].Counters["stake"] == 2 && s.Cards[vampire].Zone == Zone.EncounterDiscard, "piercing");
        });
        Test("Mojo Runner grants toughness on entry and Blob caps attacks", () =>
        {
            var s = Reveal(Start("sci-fi"), "39053", Zone.SetAside);
            var blob = k.Find(s, "39055");
            s = Reveal(s, "39055");
            Kit.Check(s.Cards[blob].Status.Tough == 1, "toughness");
            s.Cards[blob].Status.Tough = 0;
            var ally = k.Put(s, "01084", Zone.Allies);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, blob)));
            Kit.Check(s.Cards[blob].Damage == 2, "capped");
        });
        Test("ICE-Teroid grants guard and patrol and Toad returns its captive", () =>
        {
            var s = Start("sci-fi");
            var upgrade = k.Put(s, "01008", Zone.Upgrades);
            var toad = k.Find(s, "39058");
            s = Reveal(s, "39058");
            s = Reveal(s, "39059");
            Kit.Check(s.Cards[upgrade].Zone == Zone.Captured && !e.EnemyTargets(s, true).Contains(s.Villain.CardId)
                && !e.SchemeTargets(s, s.Player.IdentityId).Contains(s.MainScheme.CardId), "capture and restrictions");
            s.Cards[toad].Damage = e.HitPoints(s, toad) - 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: toad)));
            Kit.Check(s.Cards[upgrade].Zone == Zone.Hand, "returned");
        });
        milestone = "C16.3";
        Test("Watch Me Play reports a lookup, accelerates and clears in alter ego", () =>
        {
            var s = Reveal(k.Start(GameSetup.Default with { Modules = ["sitcom"] }, 7), "39060", Zone.SetAside);
            k.ClearHand(s);
            s.MainScheme.Threat = 2;
            var id = k.Find(s, "39065");
            s = Reveal(s, "39065");
            Kit.Check(s.MainScheme.Threat == 5 && e.Acceleration(s) == 1, "incite and acceleration");
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, id, AbilityIndex: 1));
            Kit.Check(s.Player.Status.Confused == 1, "looked up a rule");
            s = k.Settle(k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, id)), choose: st => "draw");
            Kit.Check(s.Player.Status.Confused == 0 && e.Acceleration(s) == 0 && s.Zones[Zone.Hand].Count == 1, "removed");
        });
        Test("Sitcom obligations blank supports, raise upgrade costs and lower ally limit", () =>
        {
            var s = Start("sitcom");
            var support = k.Put(s, "01006", Zone.Supports);
            var upgrade = k.Put(s, "01008", Zone.Hand);
            var cost = e.Cost(s, upgrade);
            s = Reveal(Reveal(Reveal(s, "39061"), "39062"), "39063");
            Kit.Check(GameEngine.TextBlanked(s, support) && e.Cost(s, upgrade) == cost + 2 &&
                e.Value(s, s.Player.IdentityId, Stat.AllyLimit) == 1, "obligations");
        });
        Test("The Breakup shares peril but other Sitcom penalties stay local", () =>
        {
            var s = k.Start(GameSetup.Default with { Modules = ["sitcom"],
                Seats = [new("she-hulk", "she-hulk-aggression-core")] }, 7);
            var encounter = s.Zones[Zone.EncounterDeck].First(c => !e.HasKeyword(s, c, Keyword.Peril));
            foreach (var code in new[] { "39062", "39063", "39064" })
                Move(s, k.Find(s, code), Zone.Supports);
            s.CurrentPlayer = 1 - s.CurrentPlayer;
            Kit.Check(e.HasKeyword(s, encounter, Keyword.Peril), "other seat gains peril");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.AllyLimit) == 3, "other seat keeps ally limit");
        });
        Test("Wild Wild Mojo increases positive damage without creating a consequence", () =>
        {
            var s = Reveal(Start("western"), "39066", Zone.SetAside);
            var ally = k.Put(s, "01002", Zone.Allies);
            var hp = s.Villain.Health;
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, s.Villain.CardId)));
            Kit.Check(s.Villain.Health == hp - 2 && s.Cards[ally].Damage == 0 &&
                e.HasKeyword(s, s.Villain.CardId, Keyword.Overkill), "attack and zero consequence");
        });
        Test("Dead or Alive increases printed HP and rewards a defeat", () =>
        {
            var s = Start("western");
            var shark = k.Put(s, "39068", Zone.Minions);
            var card = k.Put(s, "01089", Zone.PlayerDiscard);
            var hp = e.HitPoints(s, shark);
            s = Reveal(s, "39067");
            Kit.Check(e.HitPoints(s, shark) == hp + 3, "HP bonus");
            s.Cards[shark].Damage = hp + 2;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: shark)));
            Kit.Check(s.Cards[card].Zone == Zone.Hand, "bounty");
        });
        milestone = "C16.4";
        GameState Scenario(string scenario, string[] modules, string difficulty = "standard") =>
            k.Start(GameSetup.Default with { Scenario = scenario, Modules = [.. modules], Difficulty = difficulty }, 7, true);
        Test("Longshot is additional, never fills a slot and joins the revealing player", () =>
        {
            Kit.Check(!e.Catalog.Offers(GameSetup.Default with { Modules = ["longshot"] }), "additional only");
            var s = Scenario("rhino", ["crime", "longshot"]);
            var id = k.Find(s, "39071");
            k.Top(s, Zone.EncounterDeck, "01106");
            s = Reveal(s, "39071");
            Kit.Check(s.Cards[id].Zone == Zone.Allies && e.HasKeyword(s, id, Keyword.Piercing), "piercing ally");
        });
        Test("MaGog resets and the Challengers flip and win in both difficulties", () =>
        {
            foreach (var difficulty in new[] { "standard", "expert" })
            {
                var s = Scenario("magog", ["crime"], difficulty);
                Move(s, k.Find(s, "39007"), Zone.EncounterDiscard);
                var amount = difficulty == "standard" ? 3 : 2;
                for (var score = 0; score < 10; score += amount)
                {
                    s.Villain.Health = 1;
                    s.Cards[s.Player.IdentityId].Ready = true;
                    s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
                    if (score + amount >= 10) break;
                    Kit.Check(s.Villain.Health == 10 && s.Zones[Zone.DealtEncounter].Count == score / amount + 1, "reset");
                    if (score + amount >= 5) Kit.Check(s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == "39007"), "tag team");
                    s = e.Restore(e.Checkpoint(s));
                }
                Kit.Check(s.Result == "Victory", "ratings victory");
            }
        });
        Test("MaGog resets main scheme threat and wins by ratings", () =>
        {
            var s = Scenario("magog", ["crime"]);
            for (var i = 0; i < 5; i++)
            {
                s.MainScheme.Threat = s.MainScheme.Limit - 1;
                s = Reveal(s, "39011");
                Kit.Check(s.MainScheme.Threat == 0, "reset");
            }
            Kit.Check(s.Result == "Defeat", "ratings loss");
        });
        milestone = "C16.5";
        Test("Spiral requires three genres and isolates the show deck", () =>
        {
            Kit.Check(e.Catalog.ScenarioModules["spiral"].Count == 20 &&
                !e.Catalog.Offers(GameSetup.Default with { Scenario = "spiral", Modules = ["crime","western","reavers"] }), "genre pool");
            var s = Scenario("spiral", ["crime","fantasy","horror"]);
            var search = k.Find(s, "39016");
            Kit.Check(s.Zones[Zone.Environments].Count == 1 && s.Zones[Zone.SetAside].Count(c =>
                e.Definition(s, c).Type == "environment" || s.Cards[c].DefinitionId == "39017") == 3, "show deck");
            Kit.Check(!e.SchemeTargets(s, s.Player.IdentityId).Contains(s.MainScheme.CardId), "escaped");
            for (var i = 0; i < 3 && s.Cards[s.Villain.CardId].DefinitionId == "39012a"; i++)
            {
                s = k.Settle(k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.UseAbility, s.Player.Id, search)));
                Kit.Check(s.Cards[search].Counters["threat"] == 3 && s.Zones[Zone.Environments].Count == 1, "search reset");
            }
            Kit.Check(s.Cards[s.Villain.CardId].DefinitionId == "39012b" && s.Cards[k.Find(s, "39017")].Zone == Zone.SetAside, "cornered");
            s.Villain.Health = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Kit.Check(s.Cards[s.Villain.CardId].DefinitionId == "39013b", "next stage stays cornered");
            s.MainScheme.Limit = 100;
            for (var i = 0; i < 2; i++) s = k.Settle(e.ActivateEnemy(s, s.Villain.CardId, false));
            Kit.Check(s.Cards[s.Villain.CardId].DefinitionId == "39013a", "teleported");
        });
        milestone = "C16.6";
        Test("Mojo requires one more genre than players, with Longshot outside the count", () =>
        {
            var setup = GameSetup.Default with { Scenario = "mojo", Modules = ["crime","western"] };
            SeatSetup[] seats = [new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")];
            for (var n = 0; n < 4; n++)
            {
                var game = setup with { Seats = n == 0 ? null : [.. seats.Take(n)] };
                var modules = new[] { "crime","western","sitcom","fantasy","horror" }.Take(n + 2).ToList();
                Kit.Check(e.Catalog.Offers(game with { Modules = [.. modules, "longshot"] }) &&
                    !e.Catalog.Offers(game with { Modules = [.. modules.Skip(1), "longshot"] }), "seat count");
                var s = e.Create("mojo", 3, setup: game with { Modules = modules });
                Kit.Check(s.Zones[Zone.Environments].Count == 2 && s.Zones[Zone.SetAside].Count(c =>
                    e.Definition(s, c).Type == "environment") == n + 1, "one active show");
            }
        });
        Test("Mojo transfers threat on stage change and player elimination", () =>
        {
            var s = k.Start(GameSetup.Default with { Scenario = "mojo",
                Modules = ["crime","western","sitcom"], Seats = [new("she-hulk","she-hulk-aggression-core")] }, 7);
            s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            s.MainScheme.Limit = 100;
            var initial = s.MainScheme.Threat;
            var old = s.Villain.CardId;
            s.Cards[old].Counters["threat"] = 4;
            s.Villain.Health = 1;
            s.Queue.Insert(0, new Effect(EffectKind.Damage, s.Player.IdentityId, old, 1));
            s.Acknowledgment = new(NextId(s), "Test", "Stage defeat", []);
            s = k.Settle(k.Ack(s));
            Kit.Check(s.Villain.CardId != old && !s.Cards[s.Villain.CardId].Counters.ContainsKey("threat") &&
                s.MainScheme.Threat == initial + 4, "stage transfer");
            var id = s.Player.IdentityId;
            s.Cards[id].Counters["threat"] = 3;
            var ally = k.Put(s, "01002", Zone.Allies);
            s.Cards[ally].Counters["threat"] = 2;
            s.Queue.Insert(0, new Effect(EffectKind.DamageFriendly, s.Villain.CardId, id, 100));
            s.Acknowledgment = new(NextId(s), "Test", "Player defeat", []);
            s = k.Settle(k.Ack(s));
            Kit.Check(s.Cards[id].Zone == Zone.Removed && !s.Cards[id].Counters.ContainsKey("threat") &&
                s.Cards[ally].Zone == Zone.Removed && !s.Cards[ally].Counters.ContainsKey("threat") &&
                s.MainScheme.Threat == initial + 9, "identity and ally transfer");
        });
        Test("Mojo moves threat from a flipping identity and resets the wheel", () =>
        {
            var s = Scenario("mojo", ["sci-fi","sitcom"], "expert");
            Kit.Check(s.MainScheme.Threat == 12 && !s.Cards[s.Player.IdentityId].Counters.ContainsKey("threat"), "flip");
            var wheel = k.Find(s, "39026a");
            var villain = s.Villain.CardId;
            s.MainScheme.Limit = 100;
            foreach (var c in s.Zones[Zone.EncounterDeck].Skip(1).ToList()) Move(s, c, Zone.EncounterDiscard);
            s = k.Settle(e.ActivateEnemy(s, villain, false));
            Kit.Check(s.Cards[wheel].DefinitionId == "39026b", "stopped");
            s = e.Restore(e.Checkpoint(s));
            s = k.Settle(k.EndTurn(s));
            Kit.Check(s.Cards[wheel].DefinitionId == "39026a", "new genre at dealing");
        });
        Test("Mojo lets the first player choose a replacement and discards Tail before retaliate", () =>
        {
            foreach (var choice in new[] { "tail", "undercover" })
            {
                var s = Scenario("mojo", ["sci-fi","sitcom"]);
                s = Reveal(Reveal(s, "39028"), "39031");
                var tail = k.Find(s, "39028");
                s.Cards[tail].Damage = 4;
                var hp = s.Player.Health;
                var villain = s.Villain.Health;
                s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId));
                s = k.Settle(e.Restore(e.Checkpoint(s)), choose: st => choice);
                Kit.Check(s.Villain.Health == villain && s.Player.Health == hp - (choice == "tail" ? 0 : 2) &&
                    (s.Cards[tail].Zone == Zone.EncounterDiscard) == (choice == "tail"), "interrupt order");
            }
        });
        milestone = "C16.7";
        Test("MojoMania campaign carries rewards and health, tracks genres, retries and finishes", () =>
        {
            var catalog = e.Catalog;
            var campaign = CampaignPlay.Load(".").Single(c => c.Id == "mojomania");
            var now = DateTime.UnixEpoch;
            foreach (var expert in new[] { false, true })
            {
                var run = CampaignPlay.Start(catalog, campaign, 1, null, expert, 1, expert ? 1 : 0, now);
                var used = new HashSet<string>();
                GameSetup Launch() => CampaignPlay.Launch(catalog, campaign, run, "spider-man", "spider-man-justice-core", "justice", null, new Random(7));
                for (var chapter = 0; chapter < 3; chapter++)
                {
                    if (chapter == 1) CampaignPlay.Decide(run, "record1", 1, "01008", now);
                    var setup = Launch();
                    var modules = setup.Modules.Where(m => m != "longshot").ToList();
                    Kit.Check(modules.All(used.Add) && setup.Modules.Contains("longshot"), "unused genres");
                    var s = e.Create("campaign", 3, setup: setup);
                    if (chapter == 0)
                    {
                        s.Result = "Defeat";
                        CampaignPlay.Record(catalog, campaign, run, s, now);
                        Kit.Check(Launch().Modules.SequenceEqual(setup.Modules), "retry");
                        k.Put(s, "01008", Zone.Upgrades);
                        s.Player.Health = 4;
                    }
                    else
                    {
                        Kit.Check(s.Zones[Zone.Upgrades].Any(c => s.Cards[c].DefinitionId == "01008"), "reward");
                        Kit.Check(s.Player.Health == (expert ? 4 : s.Player.MaxHealth), "health");
                    }
                    s.Result = "Victory";
                    CampaignPlay.Record(catalog, campaign, run, s, now);
                    run = System.Text.Json.JsonSerializer.Deserialize<CampaignRun>(System.Text.Json.JsonSerializer.Serialize(run))!;
                }
                Kit.Check(used.Count == 6 && run.Status == "Won", "won");
            }
        });
        Test("Two and four seats play all three scenarios with Longshot", () =>
        {
            var fuzzer = new Fuzzer(e);
            var coverage = new Fuzzer.Coverage();
            SeatSetup[] seats = [new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")];
            foreach (var count in new[] { 1, 3 })
            foreach (var scenario in new[] { "magog", "spiral", "mojo" })
            foreach (var difficulty in new[] { "standard", "expert" })
            {
                List<string> modules = scenario switch
                {
                    "magog" => ["western"],
                    "spiral" => ["fantasy","sci-fi","sitcom"],
                    _ => [.. new[] { "crime","horror","western","sci-fi","sitcom" }.Take(count + 2)]
                };
                var setup = GameSetup.Default with { Scenario = scenario, Difficulty = difficulty,
                    Modules = [.. modules, "longshot"], Seats = [.. seats.Take(count)] };
                var result = fuzzer.Play(setup, 3, coverage, failureDirectory: ".local/evidence/c16-multiplayer");
                Kit.Check(result.Passed, $"{scenario} {count + 1} players {difficulty}: {result.Failure}");
            }
        });
    }
}
