using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ThunderboltChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        foreach(var difficulty in new[]{"standard","expert"})
            tests.Add(("C21.7 Thunderbolt Backup "+difficulty,()=>{
                var s=k.Start(k.Setup("spider-man","thunderbolts") with {Difficulty=difficulty,Modules=["gravitational_pull","hard_sound"]},11,true);
                var backup=k.Find(s,"50131b");
                var minions=s.Zones[Zone.Minions];
                Kit.Check(minions.Count==2 && minions.Count(c=>s.Cards[c].AttachedTo==backup)==1,"One backup");
                var reserve=minions.Single(c=>s.Cards[c].AttachedTo==backup);
                Kit.Check(e.EnemyTargets(s,true).Contains(reserve) && !e.EnemyTargets(s,true).Contains(s.Villain.CardId),"Guard and targetability");
                Kit.Check(minions.All(c=>s.Cards[c].Status.Tough==(difficulty=="expert"?1:0)),"Expert tough");
                var scheme=k.Put(s,"50162",Zone.SideSchemes);
                s.Cards[scheme].Counters["threat"]=2;
                var top=k.Top(s,Zone.PlayerDeck,"01088");
                s.Queue.Insert(0,new(EffectKind.Damage,s.Player.IdentityId,reserve,1,Detail:"basic-attack"));
                s.Acknowledgment=new(NextId(s),"Test","Attack",[]);
                s=k.Settle(k.Ack(e.Restore(e.Checkpoint(s))));
                Kit.Check(s.Cards[reserve].AttachedTo==null && s.Cards[reserve].AssignedTo==s.Player.Id,"Attack engages backup");
                Kit.Check(s.Cards[top].Zone==Zone.PlayerDiscard && s.Cards[scheme].Counters["threat"]>=4,"Coup de Foudre on engagement");
                return Task.CompletedTask;
            }));
    }
}
