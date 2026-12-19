using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CellChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        GameState Resolve(GameState s,Effect effect)
        {
            s.Queue.Insert(0,effect);
            s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
            return k.Settle(k.Ack(e.Restore(e.Checkpoint(s))));
        }
        foreach(var difficulty in new[]{"standard","expert"})
            tests.Add(("C21.6 Free and return all four Inhumans "+difficulty,()=>{
                var s=k.Start(k.Setup("spider-man","modok") with {Difficulty=difficulty},11);
                Kit.Check(s.Zones[Zone.Environments].Count==(difficulty=="expert"?3:2),"Upgrade setup");
                Kit.Check(s.Zones[Zone.Minions].Any(c=>s.Cards[c].DefinitionId=="50113"),"Adaptoid setup");
                var hit=new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,30);
                for(var n=4;n>0;n--)
                {
                    var top=s.Zones[Zone.Environments].Single(c=>s.Cards[c].Counters.GetValueOrDefault("lock")==2);
                    Kit.Check(s.Counters["holding-cell-deck"]==n,"Cell count");
                    s=Resolve(s,hit);
                    Kit.Check(s.Zones[Zone.Allies].Contains(top) && s.Cards[top].DefinitionId.EndsWith('b'),"Freed Inhuman");
                }
                var ally=s.Zones[Zone.Allies].First();
                s=Resolve(s,new(EffectKind.Discard,ally,ally));
                Kit.Check(s.Counters["holding-cell-deck"]==1 && s.Cards[ally].Counters["lock"]==2,"Fresh locks on returning cell");
                s=Resolve(Resolve(s,hit),hit);
                Kit.Check(s.Result=="Victory","No cells remain");
                return Task.CompletedTask;
            }));
    }
}
