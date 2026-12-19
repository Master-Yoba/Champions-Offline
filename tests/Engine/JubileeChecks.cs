using MarvelChampions.Local.Engine;

static class JubileeChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C20.2 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start()
        {
            var s = k.Start(hero: true);
            k.ClearHand(s);
            return s;
        }

        GameState Play(GameState s, string code, string? target, params string[] resources)
        {
            var card = k.Put(s, code, Zone.Hand);
            var paid = resources.Select(r => k.Put(s, r, Zone.Hand)).ToList();
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card, target));
            s = e.Restore(e.Checkpoint(s));
            return k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, target, CardIds: paid));
        }

        Test("Cell Phone bonus survives extra costs and is cleared on cancellation", () =>
        {
            var s=Start();
            var me=s.Player.IdentityId;
            var phone=k.Put(s,"47019",Zone.Supports);
            s.Cards[phone].Counters["charge"]=3;
            var cost=k.Put(s,"13027",Zone.SideSchemes);
            var pay=k.Put(s,"49004",Zone.Hand);
            var hp=s.Villain.Health;
            var atk=e.Value(s,me,Stat.Attack);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,phone));
            s=k.Choose(s,me+"attack"+s.Villain.CardId);
            s=e.Restore(e.Checkpoint(s));
            var cancelled=k.Settle(k.Apply(s,new(CommandKind.CancelPayment,s.Player.Id)));
            Kit.Check(e.Value(cancelled,me,Stat.Attack)==atk,"cancelled power bonus");
            s=k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,cost,CardIds:[pay])));
            Kit.Check(s.Villain.Health==hp-atk-1 && e.Value(s,me,Stat.Attack)==atk,"paid power bonus");
        });

        Test("Waylay remembers whether the thwart event cleared a scheme across restore", () =>
        {
            foreach (var threat in new[] { 3, 5 })
            {
                var s = Start();
                var hp = s.Villain.Health;
                s.MainScheme.Threat = threat;
                var waylay = k.Put(s, "47014", Zone.Hand);
                var a = k.Put(s, "48024", Zone.Hand);
                var b = k.Put(s, "48025", Zone.Hand);
                s = Play(s, "47008a", null, "48023");
                if (s.Decision != null) s = k.Choose(s, s.MainScheme.CardId);
                Kit.Check(e.InterruptOptions(s).Contains(waylay), "missing Waylay");
                s = k.Apply(e.Restore(e.Checkpoint(s)), new(CommandKind.Interrupt, s.Player.Id,
                    waylay, DecisionId: s.Window!.Id, CardIds: [a, b]));
                s = k.Settle(s);
                Kit.Check(s.Villain.Health == hp - (threat == 3 ? 7 : 4), "Waylay damage");
            }
        });

        Test("Jubilee starter keeps all nine art variants and one team-up", () =>
        {
            var s=k.Start(e.Catalog.FirstSetup((h,_)=>h=="jubilee","rhino")!);
            var codes=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Select(c=>s.Cards[c].DefinitionId).ToList();
            Kit.Check(codes.Count==40 && codes.Count(c=>c=="47022")==1,"starter");
            foreach(var number in new[]{"47007","47008","47010"})
                foreach(var face in "abc") Kit.Check(codes.Count(c=>c==number+face)==1,"missing variant");
        });

        Test("Lost Child regresses the highest-cost ally and blanks its text", () =>
        {
            var s=Start();
            var cheap=k.Put(s,"01083",Zone.Allies);
            var ally=k.Put(s,"01084",Zone.Allies);
            var lost=k.Put(s,"47027",Zone.EncounterDiscard);
            s=k.Settle(e.RevealEncounter(s,lost));
            Kit.Check(s.Zones[Zone.Minions].Contains(ally) && s.Zones[Zone.Allies].Contains(cheap) &&
                e.Definition(s,ally) is {Type:"minion",Scheme:2,Text:""} && s.Cards[lost].AttachedTo==ally,"regression");
        });

        Test("Generation X only increases basic thwart against itself", () =>
        {
            var s=k.Start(e.Catalog.FirstSetup((h,_)=>h=="jubilee","rhino")!,hero:true);
            var scheme=k.Put(s,"47016",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"]=8;
            var power=e.Value(s,s.Player.IdentityId,Stat.Thwart);
            s=k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:scheme)));
            Kit.Check(s.Cards[scheme].Counters["threat"]==7-power,"Generation X bonus");
        });

        Test("Chamber reduces the consequence only against confused enemies", () =>
        {
            foreach (var confused in new[] { 0, 1 })
            {
                var s = Start();
                var ally = k.Put(s, "47011", Zone.Allies);
                s.Villain.Status.Confused = confused;
                s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, ally, s.Villain.CardId)));
                Kit.Check(s.Cards[ally].Damage == 1 - confused, "wrong attack consequence");
            }
        });

        Test("Disguise exhausts both cards even in alter-ego form", () =>
        {
            var s = k.Start();
            var card = k.Put(s, "47013", Zone.Upgrades);
            s.MainScheme.Threat = 3;
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, card));
            s = k.Settle(e.Restore(e.Checkpoint(s)));
            Kit.Check(s.MainScheme.Threat == 1 && !s.Cards[card].Ready && !s.Cards[s.Player.IdentityId].Ready, "Disguise");
        });

        Test("Naughty Children counts types across cards, including duplicate icons", () =>
        {
            var s = Start();
            k.Put(s, "47010a", Zone.Hand);
            k.Put(s, "47010b", Zone.Hand);
            var scheme = k.Put(s, "47025", Zone.EncounterDiscard);
            s = k.Settle(e.RevealEncounter(s, scheme));
            Kit.Check(s.Cards[scheme].Counters["threat"] == 5, "expected base plus three types");
        });

        Test("Battle Suit breaks ties by choice and rechecks remaining health on subsequent reveals", () =>
        {
            var s = Start();
            var first = k.Put(s, "01101", Zone.Minions);
            var second = k.Put(s, "01101", Zone.Minions);
            var hp = e.HitPoints(s, first);
            var suit = k.Put(s, "47026", Zone.EncounterDiscard);
            var next = k.Put(s, "47026", Zone.EncounterDiscard);
            s = e.Restore(e.Checkpoint(e.RevealEncounter(s, suit)));
            s = k.Settle(s, x => x.Decision!.Options.Any(o => o.Value == second) ? second : null);
            Kit.Check(s.Cards[suit].AttachedTo == second && e.HitPoints(s, second) == hp + 3 &&
                e.HasTrait(s, second, "Aerial"), "Battle Suit bonuses");
            s = k.Settle(e.RevealEncounter(s, next));
            Kit.Check(s.Cards[next].AttachedTo == first, "ignored modified hit points");
        });

        Test("Unlikely Duo requires both characters and can hit a different confused enemy", () =>
        {
            var s = Start();
            k.Put(s, "35003", Zone.Allies);
            var duo = k.Put(s, "47022", Zone.Hand);
            var payment = k.Put(s, "01088", Zone.Hand);
            Kit.Check(!e.CanPlay(s, duo, out _), "missing Wolverine");
            k.Put(s, "47002", Zone.Allies);
            var minion = k.Put(s, "01102", Zone.Minions);
            s.Villain.Status.Confused = 1;
            var hp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, duo, minion));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, duo, minion, CardIds: [payment]));
            s = k.Settle(e.Restore(e.Checkpoint(s)), x => x.Villain.CardId);
            Kit.Check(s.Cards[minion].Status.Confused == 1 && s.Villain.Health == hp - 4, "independent targets");
        });

        Test("Synch boosts only the chosen basic power, including recovery", () =>
        {
            foreach (var power in new[] { CommandKind.Attack, CommandKind.Thwart, CommandKind.Recover })
            {
                var s = power == CommandKind.Recover ? k.Start() : Start();
                var ally = k.Put(s, "47018", Zone.Allies);
                s.MainScheme.Threat = 6;
                s.Player.Health = 1;
                var hp = s.Villain.Health;
                var (target, stat) = power switch
                {
                    CommandKind.Attack => (s.Villain.CardId, Stat.Attack),
                    CommandKind.Thwart => (s.MainScheme.CardId, Stat.Thwart),
                    _ => (null, Stat.Recovery)
                };
                var printed = e.Value(s, s.Player.IdentityId, stat);
                s = k.Apply(s, new(power, s.Player.Id, TargetId: target));
                s = e.Restore(e.Checkpoint(s));
                Kit.Check(s.Window?.Kind == WindowKind.BasicPower && e.InterruptOptions(s).Contains(ally), "missing Synch " + power);
                s = k.Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, ally, DecisionId: s.Window!.Id)));
                var change = power switch
                {
                    CommandKind.Attack => hp - s.Villain.Health,
                    CommandKind.Thwart => 6 - s.MainScheme.Threat,
                    _ => s.Player.Health - 1
                };
                Kit.Check(change == printed + 1 && !s.Cards[ally].Ready &&
                    e.Value(s, s.Player.IdentityId, stat) == printed, "Synch " + power);
            }
        });

        Test("Shopping Spree excludes heroes and allies and rewards its alter-ego action", () =>
        {
            var s = Start();
            var scheme = k.Put(s, "47003", Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 1;
            var ally = k.Put(s, "46003", Zone.Allies);
            Kit.Check(!e.SchemeTargets(s, ally).Contains(scheme) && !e.SchemeTargets(s, s.Player.IdentityId).Contains(scheme), "illegal basic thwart");
            Kit.Check(!e.CanUseAbility(s, scheme), "hero action");
            s = k.Start();
            scheme = k.Put(s, "47003", Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 1;
            var item = k.Put(s, "47004", Zone.PlayerDiscard);
            s = k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, scheme));
            s = e.Restore(e.Checkpoint(s));
            s = k.Settle(k.Choose(s, item));
            Kit.Check(!s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Upgrades].Contains(item) &&
                !s.Zones[Zone.SideSchemes].Contains(scheme), "Shopping Spree did not resolve");
        });

        Test("Blinding Flash selects distinct enemies across restore", () =>
        {
            var s = Start();
            var first = k.Put(s, "01101", Zone.Minions);
            var second = k.Put(s, "01102", Zone.Minions);
            s = Play(s, "47006", null, "47010a", "46005");
            s = k.Choose(s, first);
            s = e.Restore(e.Checkpoint(s));
            Kit.Check(s.Decision!.Options.All(o => o.Value != first), "duplicate target");
            s = k.Settle(k.Choose(s, second));
            foreach (var m in new[] { first, second })
                Kit.Check(s.Cards[m].Status.Stunned == 1 && s.Cards[m].Status.Confused == 1, "missing statuses");
            Kit.Check(s.Villain.Status.Stunned == 0 && s.Villain.Status.Confused == 0, "unchosen villain");
        });

        Test("Arcade reveals a Trap and its defeat removes his damage protection", () =>
        {
            var s = Start();
            var trap = k.Top(s, Zone.EncounterDeck, "47031");
            var skipped = k.Top(s, Zone.EncounterDeck, "01101");
            var arcade = k.Put(s, "47030", Zone.EncounterDiscard);
            s = k.Settle(e.RevealEncounter(s, arcade));
            Kit.Check(s.Zones[Zone.EncounterDiscard].Contains(skipped) && s.Zones[Zone.SideSchemes].Contains(trap), "Trap search");
            Kit.Check(s.Cards[trap].Counters["threat"] == e.Catalog.Definitions["47031"].BaseThreat + 1, "Hinder");
            s = k.Settle(Play(s, "47007a", arcade, "01088"));
            Kit.Check(s.Cards[arcade].Damage == 0, "Arcade took damage");
            s.Cards[trap].Counters["threat"] = 1;
            var hp = s.Player.Health;
            s = k.Settle(k.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: trap)));
            Kit.Check(s.Player.Health == hp - 2 && !s.Zones[Zone.SideSchemes].Contains(trap), "Murderworld defeat");
            s = k.Settle(Play(s, "47007b", arcade, "01088"));
            Kit.Check(s.Cards[arcade].Damage == 4 || !s.Zones[Zone.Minions].Contains(arcade), "protection persisted");
        });

        Test("Elaborate Trap repeats both status branches without defeating schemes", () =>
        {
            var s = Start();
            var fun = k.Put(s, "47032", Zone.SideSchemes);
            var mirrors = k.Put(s, "47033", Zone.SideSchemes);
            foreach (var t in new[] { fun, mirrors }) s.Cards[t].Counters["threat"] = 2;
            var threat = s.MainScheme.Threat;
            var ally = k.Put(s, "46003", Zone.Allies);
            var trap = k.Put(s, "47034", Zone.EncounterDiscard);
            s = k.Settle(e.RevealEncounter(s, trap));
            Kit.Check(s.Player.Status.Stunned == 1 && s.Player.Status.Confused == 1, "statuses");
            s = k.Settle(e.RevealEncounter(s, trap));
            Kit.Check(s.Zones[Zone.PlayerDiscard].Contains(ally) && s.MainScheme.Threat == threat + 2, "repeat penalties");
            Kit.Check(s.Zones[Zone.SideSchemes].Count == 2, "Trap scheme left play");
        });

        Test("Plasmoid Energy pairs and Firecracker with Sunglasses", () =>
        {
            foreach (var (suffix, pair) in new[] { ("a", "Energy,Mental"), ("b", "Energy,Physical"), ("c", "Mental,Physical") })
            {
                var s = Start();
                var glasses = k.Put(s, "47005", Zone.Upgrades);
                var hp = s.Villain.Health;
                s = Play(s, "47007" + suffix, s.Villain.CardId, "47010" + suffix);
                s = e.Restore(e.Checkpoint(s));
                Kit.Check(s.Window?.PaidTypes is {} types && string.Join(",", types.Order()) == pair, "wrong resource pair " + suffix);
                Kit.Check(s.Villain.Health == hp - 4 && s.Villain.Status.Stunned == 1, "Firecracker damage and stun");
                s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, glasses, DecisionId: s.Window!.Id));
                s = k.Settle(s);
                Kit.Check(s.Villain.Health == hp - 6 && !s.Cards[glasses].Ready, "Sunglasses damage");
            }
            var single = Start();
            single = k.Settle(Play(single, "47007a", single.Villain.CardId, "01088"));
            Kit.Check(single.Villain.Status.Stunned == 0, "double resource counted twice");
        });

        Test("Flash of Light and Coat count distinct types", () =>
        {
            var s = Start();
            s.MainScheme.Threat = 6;
            var coat = k.Put(s, "47004", Zone.Upgrades);
            s = Play(s, "47008c", null, "47010c");
            s = k.Choose(s, s.MainScheme.CardId);
            Kit.Check(s.MainScheme.Threat == 3 && s.Villain.Status.Confused == 1, $"Flash of Light {s.MainScheme.Threat} {s.Villain.Status.Confused} {s.Decision?.Prompt} {s.Window?.Kind}");
            s = k.Settle(k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, coat, DecisionId: s.Window!.Id)));
            Kit.Check(s.MainScheme.Threat == 1 && !s.Cards[coat].Ready, "Coat threat removal");
        });

        Test("Grande Finale and Three Steps Ahead repeat for each type", () =>
        {
            var s = Start();
            var hp = s.Villain.Health;
            s = k.Settle(Play(s, "47009", null, "47010b", "46005"));
            Kit.Check(s.Villain.Health == hp - 8, "base hit plus three more");
            s = Start();
            s.MainScheme.Threat = 6;
            s = k.Settle(Play(s, "47015", null, "47010b", "46005"));
            Kit.Check(s.MainScheme.Threat == 0, "three thwart instances");
        });
    }
}
