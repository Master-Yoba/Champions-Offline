using MarvelChampions.Local.Engine;

static class TigraChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action run) => tests.Add(("C24.3 " + name, () => { run(); return Task.CompletedTask; }));
        var setup = GameSetup.Default with { Identity = "tigra", Deck = "tigra-aggression" };
        GameState Stage(bool hero = true) => k.Start(setup, 56, hero);
        GameState Play(GameState s, string code, string? target = null, string? resource = null)
        {
            k.ClearHand(s);
            var id = k.Put(s, code, Zone.Hand);
            var pay = resource == null ? k.Put(s, "01088", Zone.Hand) : null;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.PlayCard, s.Player.Id, id, target,
                CardIds: pay == null ? [] : [pay], ResourceAbilityIds: resource == null ? [] : [resource]));
        }

        Test("Moon Knight searches the discard pile and applies both statuses", () =>
        {
            var s = Stage();
            var guard = k.Put(s, "01101", Zone.EncounterDiscard);
            foreach (var copy in s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].DefinitionId == "01101").ToArray())
                Operations.Move(s, copy, Zone.EncounterDiscard);
            s = Play(s, "56002");
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), guard));
            Kit.Check(s.Cards[guard].Zone == Zone.Minions && s.Cards[guard].Status is { Stunned: 1, Confused: 1 },
                "Put into play, stun and confuse");
        });

        Test("Cat's Head Amulet pays for Tooth and Claw after its discount", () =>
        {
            var s = Stage();
            var amulet = k.Put(s, "56004", Zone.Upgrades);
            var first = k.Put(s, "01101", Zone.Minions);
            var second = k.Put(s, "01101", Zone.Minions);
            s = Play(s, "56008", resource: amulet);
            s = k.Settle(s, state => state.Decision?.Options.FirstOrDefault(o => o.Value == first || o.Value == second)?.Value);
            Kit.Check(!s.Cards[amulet].Ready && s.Cards[first].Zone == Zone.EncounterDiscard &&
                s.Cards[second].Zone == Zone.EncounterDiscard, "Two separate attacks remove both guards");
        });

        Test("Feline Senses stuns only when the scheme is cleared", () =>
        {
            foreach (var threat in new[] { 3, 4 })
            {
                var s = Stage();
                var guard = k.Put(s, "01101", Zone.Minions);
                s.MainScheme.Threat = threat;
                s = k.Settle(Play(s, "56009", s.MainScheme.CardId));
                Kit.Check(s.MainScheme.Threat == threat - 3 && s.Cards[guard].Status.Stunned == (threat == 3 ? 1 : 0),
                    "Last threat condition");
            }
        });

        Test("Cat-Like Reflexes prevents three damage and offers confusion", () =>
        {
            var s = Stage(false);
            var hp = s.Player.Health;
            var reflexes = k.Put(s, "56006", Zone.Upgrades);
            var guard = k.Put(s, "01101", Zone.Minions);
            s.Queue.Add(new(EffectKind.DamageFriendly, s.Villain.CardId, s.Player.IdentityId, 4));
            s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, reflexes, DecisionId: s.Window!.Id));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), guard));
            Kit.Check(s.Player.Health == hp - 1 && s.Cards[guard].Status.Confused == 1 &&
                s.Cards[reflexes].Zone == Zone.PlayerDiscard, "Prevent, discard and confuse");
        });

        Test("Greer Nelson retrieves Hunted once per round and shares identity with the Core ally", () =>
        {
            var s = Stage(false);
            var hero = s.Player.IdentityId;
            foreach (var id in s.Cards.Values.Where(c => c.DefinitionId == "56007").Select(c => c.Id).ToArray())
                Operations.Move(s, id, Zone.PlayerDiscard);
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, hero));
            Kit.Check(s.Zones[Zone.Hand].Count(c => s.Cards[c].DefinitionId == "56007") == 1 && !e.CanUseAbility(s, hero), "Search once");
            var hq = k.Put(s, "56003", Zone.Supports);
            s.MainScheme.Threat = 3;
            s = k.Settle(k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, hq)));
            Kit.Check(s.MainScheme.Threat == 2 && !e.CanUseAbility(s, hq), "An exhausted HQ is not an available action");
            var ally = k.Put(s, "01051", Zone.Hand);
            Kit.Check(!e.CanPlay(s, ally, out _, ignorePayment: true), "Cannot play the same Greer under the expanded name");
        });

        Test("Sharp Claws restores a basic attack with piercing and overkill", () =>
        {
            var s = Stage();
            var target = k.Put(s, "01101", Zone.Minions);
            s.Cards[target].Damage = 1;
            s.Cards[target].Status.Tough = 1;
            var hp = s.Villain.Health;
            var first = k.Put(s, "56005", Zone.Upgrades);
            var second = k.Put(s, "56005", Zone.Upgrades);
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: target));
            var before = e.Checkpoint(s);
            GameState Attack()
            {
                var game = e.Restore(before);
                foreach (var (card, mode) in new[] { (first, "piercing"), (second, "overkill") })
                {
                    game = k.Apply(game, new(CommandKind.Interrupt, game.Player.Id, card, DecisionId: game.Window!.Id));
                    game = k.Choose(e.Restore(e.Checkpoint(game)), mode);
                }
                return k.Settle(game);
            }
            s = Attack();
            Kit.Check(s.Cards[target].Zone == Zone.EncounterDiscard && s.Villain.Health == hp - 2 &&
                !s.Cards[first].Ready && !s.Cards[second].Ready, "Combine both keywords with 4 ATK");
            Kit.Check(e.Checkpoint(s) == e.Checkpoint(Attack()), "Replay both choices");
        });

        Test("Cell Phone and Sharp Claws bonuses stack only for the chosen attack", () =>
        {
            var s = Stage();
            var hero = s.Player.IdentityId;
            var phone = k.Put(s, "47019", Zone.Supports);
            s.Cards[phone].Counters["charge"] = 3;
            var claws = k.Put(s, "56005", Zone.Upgrades);
            var hp = s.Villain.Health;
            var atk = e.Value(s, hero, Stat.Attack);
            s.Villain.Status.Tough = 1;
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, phone));
            s = k.Choose(s, hero + "attack" + s.Villain.CardId);
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, claws, DecisionId: s.Window!.Id));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)), "piercing"));
            Kit.Check(s.Villain.Health == hp - atk - 2 && e.Value(s, hero, Stat.Attack) == atk &&
                s.Villain.Status.Tough == 0, "One piercing attack with both bonuses");
        });

        Test("Core Tigra heals before lethal consequential damage", () =>
        {
            var s = k.Start(seed: 56, hero: true);
            var ally = k.Put(s, "01051", Zone.Allies);
            var merc = k.Put(s, "01101", Zone.Minions);
            s.Cards[merc].Damage = 1;
            var damage = e.Definition(s, ally).Health - 1;
            s.Cards[ally].Damage = damage;
            s = k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, merc));
            Kit.Check(s.Cards[ally].Damage == damage && e.InterruptOptions(s).Contains(ally), "Response precedes damage");
            var saved = e.Checkpoint(s);
            s = k.Settle(k.Apply(e.Restore(saved), new(CommandKind.Interrupt, s.Player.Id, ally, DecisionId: s.Window!.Id)));
            Kit.Check(s.Cards[ally].Zone == Zone.Allies && s.Cards[ally].Damage == damage, "Heal prevents defeat");
            Kit.Check(k.Settle(e.Restore(saved)).Cards[ally].Zone == Zone.PlayerDiscard, "Passing takes lethal damage");
        });
    }
}
