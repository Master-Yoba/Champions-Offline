using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class WidowChecks
{
    internal static void Register(GameEngine engine,List<(string Name,Func<Task> Run)> tests)
    {
        var k = new Kit(engine);
        void Test(string name, Action body) => tests.Add(("C21.4 "+name,() => {body();return Task.CompletedTask;}));
        foreach (var difficulty in new[]{"standard","expert"})
            Test("Widow setup "+difficulty,() =>
            {
                var setup = k.Setup("maria-hill","black-widow-villain") with {Difficulty=difficulty};
                var s = k.Start(setup,11);
                Kit.Check(s.Zones[Zone.Minions].Count >= 1,"Starting minion");
                Kit.Check(engine.Value(s,s.MainScheme.CardId,Stat.EscalationThreat) == (difficulty=="standard"?1:2),"Stage escalation");
            });
        GameState Stage(string top)
        {
            var s = k.Start(hero:true);
            var villain = s.Villain.CardId;
            s.Cards[villain] = s.Cards[villain] with {DefinitionId="50064"};
            s.MainScheme.Threat = 2;
            k.Top(s,Zone.EncounterDeck,top);
            return s;
        }

        GameState Hit(GameState s, bool attack = true)
        {
            s.Queue.Insert(0,new(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,2,Detail:attack?"basic-attack":"damage"));
            s.Acknowledgment = new(NextId(s),"Test","Attack",[]);
            return k.Settle(k.Ack(engine.Restore(engine.Checkpoint(s))));
        }
        foreach (var mode in new[]{"normal","empty","non-attack","stunned"})
            Test("Preparation "+mode,() =>
            {
                var s = Stage("50076");
                if (mode == "empty") s.MainScheme.Threat = 0;
                var hp = s.Villain.Health;
                var deck = s.Zones[Zone.EncounterDeck].Count;
                if (mode == "stunned")
                {
                    s.Player.Status.Stunned = 1;
                    s = k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,s.Player.IdentityId,s.Villain.CardId)));
                }
                else s = Hit(s,mode != "non-attack");
                Kit.Check(s.Villain.Health == hp - (mode is "non-attack" or "empty" ? 2 : 0),"Damage");
                Kit.Check(s.Zones[Zone.EncounterDeck].Count == deck - (mode == "normal" ? 1 : 0),"Top card");
                Kit.Check(s.MainScheme.Threat == (mode == "empty" ? 0 : mode == "normal" ? 1 : 2),"Threat cost");
            });
        Test("Grunt intercepts the attack",() =>
        {
            var s = Stage("50073");
            var hp = s.Villain.Health;
            s = Hit(s);
            var grunt = k.Find(s,"50073");
            Kit.Check(s.Villain.Health == hp && (s.Cards[grunt].Damage == 2 || s.Cards[grunt].Zone == Zone.EncounterDiscard),"Attack redirected");
        });
        Test("Goggles give a card without Preparation a prevention effect",() =>
        {
            var s = Stage("50070");
            s = Hit(s);
            var goggles = k.Find(s,"50070");
            Kit.Check(s.Cards[goggles].AttachedTo == s.Villain.CardId,"Goggles attached");
            var hp = s.Villain.Health;
            k.Top(s,Zone.EncounterDeck,"01188");
            s = Hit(s);
            Kit.Check(s.Villain.Health == hp && s.Cards[goggles].Zone == Zone.EncounterDiscard,"Prevent and discard");
        });
        Test("Scientist protected by another engaged minion",() =>
        {
            var s = Stage("50083");
            var scientist = k.Put(s,"50083",Zone.Minions);
            Kit.Check(engine.EnemyTargets(s,true).Contains(scientist),"Attackable alone");
            k.Put(s,"50084",Zone.Minions);
            Kit.Check(!engine.EnemyTargets(s,true).Contains(scientist) && engine.EnemyTargets(s).Contains(scientist),"Only attacks blocked");
        });
        Test("Abduct Superhumans captures departing ally",() =>
        {
            var s = Stage("50081");
            var scheme = k.Put(s,"50081",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 1;
            var ally = k.Put(s,"01002",Zone.Allies);
            s.Queue.Insert(0,new(EffectKind.Discard,s.Player.IdentityId,ally));
            s.Acknowledgment = new(NextId(s),"Test","Discard",[]);
            s = k.Settle(k.Ack(s));
            Kit.Check(s.Cards[ally].Zone == Zone.Captured && s.Cards[ally].AttachedTo == scheme,"Ally captured");
            Kit.Check(s.Cards[scheme].Counters["threat"] == 1+engine.Definition(s,ally).Cost && s.Cards[scheme].Counters["acceleration"] == 1,"Cost and acceleration");
            s.Queue.Insert(0,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,10));
            s.Acknowledgment = new(NextId(s),"Test","Clear",[]);
            s = k.Settle(k.Ack(engine.Restore(engine.Checkpoint(s))));
            Kit.Check(s.Cards[ally].Zone == Zone.Allies,"Ally released");
        });
    }
}
