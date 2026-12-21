using MarvelChampions.Local.Engine;

static class ResistanceChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        void Test(string name, Action run) => tests.Add(("C24.5 " + name, () => { run(); return Task.CompletedTask; }));
        var k = new Kit(e);
        GameSetup Setup(string leader) => GameSetup.Default with
        {
            Scenario = leader, Modules = e.Catalog.Scenarios[leader].DefaultModules,
            MainSchemeStage1 = "Going Underground", MainSchemeStage2 = "Guerilla Warfare"
        };
        Test("every selectable second stage survives advancement and replay", () =>
        {
            foreach (var sc in e.Catalog.Scenarios.Values.Where(c => c.MainSchemeStage1Options != null))
            foreach (var (name, face) in sc.MainSchemeStage2Options!)
            {
                var setup = GameSetup.Default with { Scenario = sc.Id, Modules = sc.DefaultModules,
                    MainSchemeStage1 = sc.MainSchemeStage1Options!.Keys.ElementAt(1), MainSchemeStage2 = name };
                var s = e.Create("flip", 1206, setup: setup);
                s.Queue.Add(new(EffectKind.AddThreat, s.Villain.CardId, s.MainScheme.CardId, s.MainScheme.Limit));
                s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
                var checkpoint = e.Checkpoint(s);
                s = k.Settle(e.Restore(checkpoint));
                Kit.Check(e.Definition(s, s.MainScheme.CardId).Id == face && e.CompletionLoses(s, s.MainScheme.CardId) &&
                    e.MainSchemeStageNumber(s) == 2, "Stage 2 " + name);
                Kit.Check(e.Checkpoint(s) == e.Checkpoint(k.Settle(e.Restore(checkpoint))), "Replay " + name);
            }
        });
        Test("Cap's Shield starts tough, blocks piercing, and moves after basic damage", () =>
        {
            var s = k.Start(Setup("captain-america-villain") with { Identity = "tigra", Deck = "tigra-aggression" }, 24, true);
            var shield = k.Find(s, "56143");
            var cap = s.Villain.CardId;
            Kit.Check(s.Cards[shield].AttachedTo == cap && s.Villain.Status.Tough == 1 && e.HasKeyword(s, cap, Keyword.Steady), "Setup");
            var claws = k.Put(s, "56005", Zone.Upgrades);
            var hp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: cap));
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, claws, DecisionId: s.Window!.Id));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), "piercing"));
            Kit.Check(s.Villain.Health == hp && s.Villain.Status.Tough == 0 && s.Cards[shield].AttachedTo == cap, "Shield stops piercing");
            s.Cards[s.Player.IdentityId].Ready = true;
            s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: cap)));
            Kit.Check(s.Villain.Health == hp - 2 && s.Cards[shield].AttachedTo == s.Player.IdentityId &&
                e.HasKeyword(s, s.Player.IdentityId, Keyword.Retaliate), "Attacker gains shield");
        });
        Test("Finesse caps skill and Venom Blast consumes all three counters", () =>
        {
            var s = e.Create("finesse", 24, setup: Setup("spider-woman-villain"));
            var finesse = k.Find(s, "56174");
            var pheromones = k.Put(s, "56176", Zone.Resolving);
            s.Queue.Add(new(EffectKind.RevealCard, pheromones));
            s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
            Kit.Check(s.Cards[finesse].Counters["skill"] == 2 && s.Player.Status.Stunned == 1 && s.Player.Status.Confused == 1, "Treachery and Pheromones");
            var blast = k.Put(s, "56177", Zone.Resolving);
            s.Queue.Add(new(EffectKind.RevealCard, blast));
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            while (s.Acknowledgment != null) s = k.Ack(s);
            while (s.Window != null) s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id));
            s = e.Restore(e.Checkpoint(s));
            Kit.Check(s.Activation is { Attack: true, Ranged: true, Piercing: true, Overkill: true } &&
                !s.Cards[finesse].Counters.ContainsKey("skill"), "Venom Blast upgrades");
        });
        Test("Tangled Up cancels one attack or thwart without adding a status", () =>
        {
            foreach (var attack in new[] { true, false })
            {
                var s = k.Start(seed: 24, hero: true);
                var web = k.Put(s, "56181", Zone.Attachments);
                s.Cards[web].AttachedTo = s.Player.IdentityId;
                s.MainScheme.Threat = 2;
                var hp = s.Villain.Health;
                s = k.Settle(k.Apply(s, new(attack ? CommandKind.Attack : CommandKind.Thwart, s.Player.Id,
                    TargetId: attack ? s.Villain.CardId : s.MainScheme.CardId)));
                Kit.Check(s.MainScheme.Threat == 2 && s.Villain.Health == hp && s.Player.Status.Stunned == 0 &&
                    s.Cards[web].Zone == Zone.EncounterDiscard, "Tangled Up");
            }
        });
        Test("a revealed boost attaches and changes the leader's keywords", () =>
        {
            var s = k.Start(Setup("captain-america-villain"), 24, true);
            var helmet = k.Top(s, Zone.EncounterDeck, "56144");
            s = k.Settle(k.EndTurn(s));
            Kit.Check(s.Cards[helmet].AttachedTo == s.Villain.CardId && e.HasKeyword(s, s.Villain.CardId, Keyword.Stalwart), "Helmet boost");
        });
    }
}
