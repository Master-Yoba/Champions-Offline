using MarvelChampions.Local.Engine;

static class RegistrationChecks
{
    internal static void Games(Catalog catalog, string scenario)
    {
        var fuzzer = new Fuzzer(new GameEngine(catalog));
        var coverage = new Fuzzer.Coverage();
        var modules = catalog.Scenarios[scenario].DefaultModules;
        foreach (var setup in modules.Select(m => GameSetup.Default with { Modules = [m] })
            .Concat(new[] { "standard", "expert" }.Select(d => GameSetup.Default with
                { Scenario = scenario, Difficulty = d, Modules = modules })))
        {
            Kit.Check(catalog.Offers(setup), Kit.Name(setup));
            var result = fuzzer.Play(setup, 24, coverage, failureDirectory: ".local/evidence/c24-failures");
            Kit.Check(result.Passed, $"{Kit.Name(setup)}: {result.Failure}");
        }
    }

    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        void Test(string name, Action run) => tests.Add(("C24.4 " + name, () => { run(); return Task.CompletedTask; }));
        var k = new Kit(e);
        GameSetup Setup(string leader, string first = "Public Outrage") => GameSetup.Default with
        {
            Scenario = leader, Modules = e.Catalog.Scenarios[leader].DefaultModules,
            MainSchemeStage1 = first, MainSchemeStage2 = "No Going Back"
        };
        GameState Reveal(GameState s, params string[] cards)
        {
            foreach (var code in cards)
            {
                var id = k.Put(s, code, Zone.Resolving);
                s.Queue.Add(new(EffectKind.RevealCard, id));
            }
            s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            var checkpoint = e.Checkpoint(s);
            var resolved = k.Settle(e.Restore(checkpoint));
            Kit.Check(e.Checkpoint(resolved) == e.Checkpoint(k.Settle(e.Restore(checkpoint))), "Encounter replay");
            return resolved;
        }
        Test("Madame Masque finds Criminal Underworld or increases its threat", () =>
        {
            foreach (var active in new[] { false, true })
            {
                var s = e.Create("criminals", 56);
                var scheme = k.Put(s, "56025", active ? Zone.SideSchemes : Zone.EncounterDiscard);
                s.Cards[scheme].Counters["threat"] = active ? 2 : 0;
                var hood = k.Put(s, "56024", Zone.Minions);
                var jigsaw = k.Put(s, "56028", Zone.Minions);
                s = Reveal(s, "56027", "56026");
                Kit.Check(s.Cards[scheme].Zone == Zone.SideSchemes && s.Cards[scheme].Counters["threat"] ==
                    (active ? 4 : e.Definition(s, scheme).BaseThreat), "Fetch or place two threat");
                Kit.Check(s.Cards[k.Find(s, "56026")].AttachedTo == hood, "Mantle prefers the Hood");
                foreach (var criminal in new[] { hood, jigsaw })
                    s.Queue.Add(new(EffectKind.Damage, s.Player.IdentityId, criminal, 1));
                s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
                Kit.Check(s.Cards[hood].Damage == 0 && s.Cards[jigsaw].Damage == 0, "Criminals cannot take damage");
            }
        });
        Test("Fantastic Powers finds Super Skrull and grants hit points and retaliate", () =>
        {
            foreach (var zone in new[] { Zone.Minions, Zone.SetAside, Zone.EncounterDiscard, Zone.EncounterDeck })
            {
                var s = e.Create("powers", 56);
                var host = k.Put(s, "56055", zone);
                s = Reveal(s, "56057");
                Kit.Check(s.Cards[host].Zone == Zone.Minions && s.Cards[k.Find(s, "56057")].AttachedTo == host &&
                    e.KeywordValue(s, host, Keyword.Retaliate) == 1 && e.HitPoints(s, host) == e.Definition(s, host).Health + 3,
                    "Retrieve and attach from " + zone);
            }
        });
        Test("Maria Hill searches for a Decoy and Executive Order places threat on each scheme", () =>
        {
            var s = e.Create("decoy", 24);
            k.Put(s, "56084", Zone.EncounterDiscard);
            s = Reveal(s, "56083");
            var hill = k.Find(s, "56083");
            Kit.Check(s.Cards[k.Find(s, "56084")].AttachedTo == hill && e.HasKeyword(s, hill, Keyword.Stalwart), "Decoy");
            s = e.Create("order", 24);
            var side = k.Put(s, "56082", Zone.SideSchemes);
            s.Cards[side].Counters["threat"] = 1;
            var threat = s.MainScheme.Threat;
            s = Reveal(s, "56085");
            Kit.Check(s.MainScheme.Threat == threat + 2 && s.Cards[side].Counters["threat"] == 3, "All schemes");
        });
        Test("Unregistered Super remains in play and Bring Them In exhausts the identity", () =>
        {
            var s = Reveal(e.Create("unregistered", 24), "56106", "56107");
            var obligation = k.Find(s, "56106");
            Kit.Check(s.Cards[obligation].Zone == Zone.Supports && e.HasTrait(s, s.Player.IdentityId, "Unregistered")
                && !s.Cards[s.Player.IdentityId].Ready, "Unregistered identity");
            var pay = k.Put(s, "01005", Zone.Hand);
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, obligation));
            s = k.Choose(e.Restore(e.Checkpoint(s)), pay);
            Kit.Check(s.Cards[obligation].Zone == Zone.EncounterDiscard && s.Cards[pay].Zone == Zone.PlayerDiscard &&
                !e.HasTrait(s, s.Player.IdentityId, "Unregistered"), "Discard identity card and obligation");
        });
        Test("Bounty Hunting counts resource icons and Excessive Force counts minions", () =>
        {
            var s = e.Create("bounty", 24);
            k.ClearHand(s);
            k.Put(s, "01088", Zone.Hand);
            k.Put(s, "56105", Zone.Minions);
            var threat = s.MainScheme.Threat;
            s = Reveal(s, "56115", "56090");
            Kit.Check(s.MainScheme.Threat == threat + 3, "Two resources and one minion");
        });
        Test("Recruits scales hinder and deals a distinct minion to each seat", () =>
        {
            var partners = new List<SeatSetup> { new("she-hulk", "she-hulk-aggression-core"),
                new("hulkling", "hulkling-protection"), new("tigra", "tigra-aggression") };
            for (var n = 2; n <= 4; n++)
            {
                var setup = Setup("captain-marvel-villain", "S.H.I.E.L.D. Recruits") with { Seats = partners.Take(n - 1).ToList() };
                var s = e.Create("recruits", 24, setup: setup);
                var d = e.Definition(s, s.MainScheme.CardId);
                Kit.Check(s.Players.Count == n && s.MainScheme.Threat == 2 * n + d.BaseThreat * (d.BaseThreatFixed ? 1 : n), "Hinder");
                for (var j = 0; j < n; j++) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
                var checkpoint = e.Checkpoint(s);
                s = k.Settle(e.Restore(checkpoint));
                Kit.Check(s.Zones[Zone.DealtEncounter].Select(c => s.Cards[c].AssignedTo).Distinct().Count() == n &&
                    s.Zones[Zone.DealtEncounter].All(c => e.Definition(s, c).Type == "minion"), "One minion per player");
                Kit.Check(e.Checkpoint(s) == e.Checkpoint(k.Settle(e.Restore(checkpoint))), "Reproducible deals");
            }
        });
        Test("leader side scheme, Tech and damage immunity through phase end", () =>
        {
            var s = e.Create("leader", 24, setup: Setup("iron-man-villain"));
            Kit.Check(s.Zones[Zone.SideSchemes].Single() == k.Find(s, "56072"), "Find Stark Tower even with a different stage 1");
            s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            s = k.Choose(e.Restore(e.Checkpoint(s)), k.Find(s, "56066"));
            s = k.Settle(s);
            var leader = s.Villain.CardId;
            Kit.Check(e.HasTrait(s, leader, "Aerial") && e.Value(s, leader, Stat.Scheme) == e.Definition(s, leader).Scheme + 1, "Rocket Boots");
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            s.Villain.Health = 1;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: leader)));
            var next = s.Villain.CardId;
            Kit.Check(next == k.Find(s, "56060") && s.Zones[Zone.DealtEncounter].Count == 1, "Deal one when stage II enters");
            var ally = k.Put(s, "01002", Zone.Allies);
            var health = s.Villain.Health;
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, next)));
            Kit.Check(s.Villain.Health == health, "Protected for the rest of the phase");
        });
        Test("S.H.I.E.L.D. Recruits deals one minion and preserves Alpha Flight Station", () =>
        {
            var s = k.Start(Setup("captain-marvel-villain", "S.H.I.E.L.D. Recruits"), 24);
            Kit.Check(s.Zones[Zone.SideSchemes].Contains(k.Find(s, "56104")) &&
                e.Definition(s, s.Zones[Zone.DealtEncounter].Single()).Type == "minion", "Recruits");
        });
        Test("Yellowjacket correction and shared printed Avenger keywords", () =>
        {
            var s = k.Start();
            var yellow = k.Put(s, "56073", Zone.Minions);
            var agent = k.Put(s, "56075", Zone.Minions);
            k.Put(s, "56077", Zone.SideSchemes);
            Kit.Check(e.Definition(s, yellow).Name == "Yellowjacket" && e.HasKeyword(s, yellow, Keyword.Retaliate), "Retaliate from U.S. Agent");
            Kit.Check(e.KeywordValue(s, agent, Keyword.Retaliate) == 1, "Do not grant own keyword twice");
        });
        Test("Government Contractor and Homeland Security grant traits and guard", () =>
        {
            var s = k.Start(Setup("captain-marvel-villain", "Homeland Security"), 24);
            var enemy = k.Put(s, "56105", Zone.Minions);
            Kit.Check(e.HasKeyword(s, enemy, Keyword.Guard), "Guard");
            k.Put(s, "56120", Zone.SideSchemes);
            Kit.Check(e.HasTrait(s, s.Player.IdentityId, "Unregistered"), "Contractor also applies in alter ego");
        });
    }
}
