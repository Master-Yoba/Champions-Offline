using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class EmbassyChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        GameState Clear(GameState s)
        {
            s.Queue.Insert(0,new(EffectKind.RemoveThreat,s.Player.IdentityId,s.MainScheme.CardId,s.MainScheme.Threat));
            s.Acknowledgment = new(NextId(s),"Test","Clear",[]);
            return k.Ack(e.Restore(e.Checkpoint(s)));
        }
        foreach (var difficulty in new[]{"standard","expert"})
            tests.Add(("C21.5 Batroc rescue and extract "+difficulty,() =>
            {
                var setup = k.Setup("maria-hill","batroc") with {Difficulty=difficulty};
                var s = k.Start(setup,11,hero:true);
                var alert = k.Find(s,"50090a");
                Kit.Check(s.Cards[alert].Zone == Zone.Environments && s.Cards[alert].Counters.GetValueOrDefault("threat") == (difficulty=="standard"?0:2),"Alert setup");
                Kit.Check(s.Zones[Zone.SetAside].Count(c=>s.Cards[c].DefinitionId == "50091") == 4,"Four captives");
                s = k.Settle(Clear(s));
                Kit.Check(s.Cards[s.MainScheme.CardId].DefinitionId == "50088b","Stage two");
                s = k.Choose(Clear(s),"repeat");
                Kit.Check(s.MainScheme.Threat == 3 && !s.Cards[s.Zones[Zone.Allies].Single()].Ready,"Rescue and reset");
                s = k.Choose(Clear(s),"advance");
                Kit.Check(s.Cards[s.MainScheme.CardId].DefinitionId == "50089b" && s.Zones[Zone.Allies].Count == 2,"Extraction");
                Kit.Check(s.Cards[alert].DefinitionId=="50090b" && s.Cards[alert].Counters.GetValueOrDefault("threat")== (difficulty=="expert"?2:0),"Extraction flips Alert Level");
                s = Clear(s);
                Kit.Check(s.Phase == Phase.GameOver && s.Counters.GetValueOrDefault("rescued-captives") == 2,"Victory with two captives");
                return Task.CompletedTask;
            }));
    }
}
