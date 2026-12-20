using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C20.1: Iceman (MC46) hero kit, nemesis set and the Sauron modular encounter set.
static class IcemanChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C20.1 " + name, () => { body(); return Task.CompletedTask; }));

        // Iceman / Aggression starter on Rhino (moduleCount 1), the Sauron set forced as the module.
        GameState Start(bool hero = true, string scenario = "rhino", string[]? modules = null)
        {
            var setup = e.Catalog.FirstSetup((h, _) => h == "iceman", scenario)!;
            if (modules is not null) setup = setup with { Modules = modules.ToList() };
            var s = k.Start(setup, 11, hero);
            k.ClearHand(s);
            return s;
        }
        int Frostbites(GameState s) => s.Zones[Zone.SetAside].Count(c => s.Cards[c].DefinitionId == "46002");

        GameState Play(GameState s, string code, int cost)
        {
            var card = k.Put(s, code, Zone.Hand);
            var paid = Enumerable.Range(0, cost).Select(_ => k.Put(s, "46003", Zone.Hand)).ToList();
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card));
            return k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, CardIds: paid));
        }

        Test("Frostbite reduces attack and scheme across seats", () =>
        {
            var setup=new GameSetup("jubilee","jubilee-justice","rhino","standard",["sauron"],Seats:[new("iceman","iceman-aggression")]);
            var s=e.Create("frost",7,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var villain=s.Villain.CardId;
            var attack=e.Value(s,villain,Stat.Attack);
            var scheme=e.Value(s,villain,Stat.Scheme);
            var copy=k.Find(s,"46002");
            s.CurrentPlayer=1;
            Move(s,copy,Zone.Upgrades);
            s.CurrentPlayer=0;
            s.Cards[copy].AttachedTo=villain;
            Kit.Check(!s.Zones[Zone.Upgrades].Contains(copy) && e.Value(s,villain,Stat.Attack)==attack-1 &&
                e.Value(s,villain,Stat.Scheme)==scheme-1,"teammate modifier");
        });

        Test("Confusion replaces both effects of Chill Out", () =>
        {
            var s=Start();
            s.MainScheme.Threat=4;
            s.Player.Status.Confused=1;
            s=k.Settle(Play(s,"46011",2));
            Kit.Check(s.Player.Status.Confused==0 && s.MainScheme.Threat==4 && Frostbites(s)==6,"confused thwart");
        });

        Test("Azazel refuses Frostbite even when attached directly", () =>
        {
            var s=Start();
            var m=k.Put(s,"48027",Zone.Minions);
            s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m)),useInterrupt:true);
            Kit.Check(Frostbites(s)==6,"illegal attachment");
            s.MainScheme.Threat=4;
            s=k.Settle(Play(s,"46011",2),g=>g.Decision!.Options.FirstOrDefault(o=>o.Value==m)?.Value);
            Kit.Check(s.Zones[Zone.Upgrades].Any(c=>s.Cards[c].AttachedTo==s.Villain.CardId),"illegal Chill Out choice");
        });

        Test("Ice Wall protects a different seat's indirect attack allocation", () =>
        {
            var setup=new GameSetup("jubilee","jubilee-justice","rhino","standard",["sauron"],Seats:[new("iceman","iceman-aggression")]);
            var s=e.Create("wall",7,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);
            var wall=k.Find(s,"46008");
            Operations.Move(s,wall,Zone.Supports);
            var pyro=k.Put(s,"46025",Zone.Minions);
            var hp=s.Player.Health;
            s=k.Settle(e.ActivateEnemy(s,pyro,true));
            Kit.Check(s.Player.Health==hp && s.Cards[wall].Damage==e.Value(s,pyro,Stat.Attack),"indirect attack allocation");
        });

        Test("Chill Out attaches to the chosen enemy", () =>
        {
            var s = Start();
            s.MainScheme.Threat = 4;
            var m = k.Put(s, "01101", Zone.Minions);
            s = k.Settle(Play(s, "46011", 2), x => x.Decision!.Options.FirstOrDefault(o => o.Value == m)?.Value);
            Kit.Check(s.MainScheme.Threat == 1 && s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == m), "missing threat removal or attachment");
        });

        Test("Shadowcat suppresses only the chosen scheme", () =>
        {
            var s = Start();
            var a = k.Put(s, "01108", Zone.SideSchemes);
            var b = k.Put(s, "01109", Zone.SideSchemes);
            foreach (var scheme in new[] { a, b }) s.Cards[scheme].Counters["threat"] = 3;
            s = k.Settle(Play(s, "46019", 3), x => x.Decision!.Options.FirstOrDefault(o => o.Value == b)?.Value ?? x.Decision.Options.First(o => o.Value != "pass").Value);
            Kit.Check(s.Cards[b].Counters.GetValueOrDefault("internal:icons-suppressed") == s.Round &&
                !s.Cards[a].Counters.ContainsKey("internal:icons-suppressed"), "wrong scheme suppressed");
        });

        Test("Lethal Life Drain ends the game before Chimera can offer an attack choice", () =>
        {
            var s = Start(modules: ["sauron"]);
            k.Put(s, "40096", Zone.Minions);
            s.Player.Health = 2;
            s = k.Settle(e.RevealEncounter(s, k.Find(s, "46031")));
            Kit.Check(s.Phase == Phase.GameOver && s.Result == "Defeat" && s.Queue.Count == 0 &&
                s.Activation is null && s.Decision is null, "Terminal state must have no attack continuation");
            e.Restore(e.Checkpoint(s));
        });

        Test("Direct Life Drain reveal limits ties and activates the chosen minion", () =>
        {
            var s = Start(modules: ["sauron"]);
            var weak = k.Put(s, "01101", Zone.Minions);
            var a = k.Put(s, "01102", Zone.Minions);
            var b = k.Put(s, "01102", Zone.Minions);
            var drain = k.Find(s, "46031");
            s = k.Settle(e.RevealEncounter(s, drain), x =>
            {
                var choices = x.Decision!.Options.Select(o => o.Value).ToList();
                if (!choices.Contains(b)) return null;
                Kit.Check(choices.Contains(a) && !choices.Contains(weak), "incorrect Life Drain hosts");
                return b;
            });
            Kit.Check(s.Cards[drain].AttachedTo == b && s.Cards[b].Status.Tough > 0, "chosen host did not attack");
        });

        Test("Flamethrower attaches only to Pyro and otherwise surges", () =>
        {
            foreach (var present in new[] { true, false })
            {
                var s = Start();
                var pyro = present ? k.Put(s, "46025", Zone.Minions) : null;
                var card = k.Find(s, "46027");
                var extra = k.Top(s, Zone.EncounterDeck, "01101");
                s = k.Settle(e.RevealEncounter(s, card));
                Kit.Check(s.Cards[card].AttachedTo == pyro && s.Zones[Zone.Minions].Contains(extra) == !present, "wrong host or surge");
            }
        });

        Test("Eye mental icons let the player choose the discard", () =>
        {
            var s = Start(modules: ["sauron"]);
            var keep = k.Put(s, "46003", Zone.Hand);
            var discard = k.Put(s, "46004", Zone.Hand);
            k.Top(s, Zone.PlayerDeck, "46005");
            k.Top(s, Zone.PlayerDeck, "46009");
            var chose = false;
            s = k.Settle(e.RevealEncounter(s, k.Find(s, "46032")), x =>
            {
                if (!x.Decision!.Options.Any(o => o.Value == discard)) return null;
                chose = true;
                return discard;
            });
            Kit.Check(chose && s.Zones[Zone.Hand].Contains(keep) && s.Zones[Zone.PlayerDiscard].Contains(discard), "mental discard was not chosen");
        });

        Test("Setup sets the six Frostbite copies aside", () =>
        {
            var s = Start(hero: false);
            Kit.Check(Frostbites(s) == 6, $"expected 6 Frostbites set aside, found {Frostbites(s)}");
            Kit.Check(!s.Zones[Zone.PlayerDeck].Any(c => s.Cards[c].DefinitionId == "46002"), "Frostbites stayed in the deck");
        });

        Test("Freeze! attaches a Frostbite to the attacked enemy", () =>
        {
            var s = Start(hero: true);
            var villain = s.Villain.CardId;
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: villain));
            Kit.Check(s.Window is { Kind: WindowKind.BasicPower }, "no basic-power window");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, SourceId: s.Player.IdentityId, DecisionId: s.Window!.Id));
            var attached = s.Zones[Zone.Upgrades].Where(u => s.Cards[u].DefinitionId == "46002" && s.Cards[u].AttachedTo == villain).ToList();
            Kit.Check(attached.Count == 1, "Freeze! did not attach Frostbite");
            Kit.Check(Frostbites(s) == 5, "the pool did not lose a copy");
        });

        Test("Frostbite weakens the attached enemy and melts after it activates", () =>
        {
            var s = Start(hero: true);
            var villain = s.Villain.CardId;
            var baseAtk = e.Value(s, villain, Stat.Attack);
            var frost = k.Put(s, "46002", Zone.Upgrades);
            s.Cards[frost].AttachedTo = villain;
            Kit.Check(e.Value(s, villain, Stat.Attack) == baseAtk - 1, "Frostbite did not give -1 ATK");
            // Attach during an activation survives it (grace); attaching outside an activation melts on the next activation.
            s = k.Settle(e.ActivateEnemy(s, villain, false));
            Kit.Check(!s.Zones[Zone.Upgrades].Contains(frost) && s.Zones[Zone.SetAside].Contains(frost), "Frostbite did not melt after the activation");
        });

        Test("Defensive Freeze and Ice Wall protect new copies for exactly one activation", () =>
        {
            foreach (var defend in new[] { true, false })
            {
                var s = Start();
                var enemy = k.Put(s, "01102", Zone.Minions);
                var wall = defend ? null : k.Put(s, "46008", Zone.Supports);
                if (wall != null) s.Cards[wall].Damage = 7;
                s = k.Settle(e.ActivateEnemy(s, enemy, true), defender: defend ? s.Player.IdentityId : "none", useInterrupt: defend);
                if (wall != null) Kit.Check(s.Zones[Zone.PlayerDiscard].Contains(wall), "Ice Wall did not break");
                Kit.Check(Frostbites(s) == 5 && s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == enemy), "new Frostbite melted too soon");
                s = k.Settle(e.ActivateEnemy(s, enemy, false));
                Kit.Check(Frostbites(s) == 6, "Frostbite survived a second activation");
            }
        });

        Test("Freeze enables Surprise Move on the same attack and readies on defeat", () =>
        {
            var s = Start();
            var enemy = k.Put(s, "01101", Zone.Minions);
            var move = k.Put(s, "46015", Zone.Hand);
            var pay = k.Put(s, "46004", Zone.Hand);
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: enemy));
            Kit.Check(!e.InterruptOptions(s).Contains(move), "Surprise Move before upgrade");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, s.Player.IdentityId, DecisionId: s.Window!.Id));
            s = e.Restore(e.Checkpoint(s));
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, move, DecisionId: s.Window!.Id, CardIds: [pay]));
            s = k.Settle(s);
            Kit.Check(s.Zones[Zone.EncounterDiscard].Contains(enemy) && s.Cards[s.Player.IdentityId].Ready && Frostbites(s) == 6, "defeat did not ready or return Frostbite");
        });

        Test("Sauron finds Life Drain and it attaches to the strongest minion", () =>
        {
            var s = Start(hero: true, modules: ["sauron"]);
            var sauron = k.Find(s, "46029");
            s = k.Settle(e.RevealEncounter(s, sauron));
            var drain = s.Cards.Values.FirstOrDefault(c => c.DefinitionId == "46031");
            Kit.Check(drain is not null && s.Cards[drain.Id].AttachedTo == sauron, "Life Drain did not attach to Sauron");
            Kit.Check(s.Cards[sauron].Status.Tough > 0, "Life Drain did not trigger an attack");
            Kit.Check(s.Zones[Zone.Minions].Contains(sauron), "Sauron is not in play");
        });

        Test("Sauron Lives! deals Sauron facedown to its defeater", () =>
        {
            var s = Start(hero: true, modules: ["sauron"]);
            var lives = k.Put(s, "46030", Zone.SideSchemes);
            s.Cards[lives].Counters["threat"] = 1;
            s = k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: lives));
            s = k.Settle(s);
            var sauron = s.Cards.Values.FirstOrDefault(c => c.DefinitionId == "46029" && c.Zone == Zone.DealtEncounter);
            Kit.Check(sauron is not null, "Sauron was not dealt");
            Kit.Check(s.Cards[sauron!.Id].AssignedTo == s.Player.Id, "Sauron was not dealt to the defeater");
        });

        Test("The Eye of Sauron discards the top two cards", () =>
        {
            var s = Start(hero: true, modules: ["sauron"]);
            var deck = s.Zones[Zone.PlayerDeck].Count;
            var eye = k.Find(s, "46032");
            s = k.Settle(e.RevealEncounter(s, eye));
            Kit.Check(s.Zones[Zone.PlayerDeck].Count == deck - 2, $"The Eye discarded {deck - s.Zones[Zone.PlayerDeck].Count} cards, expected 2");
        });
    }
}