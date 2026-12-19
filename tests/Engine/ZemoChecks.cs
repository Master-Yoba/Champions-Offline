using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ZemoChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        foreach (var difficulty in new[]{"standard","expert"})
            tests.Add(("C21.8 Evidence and accusation "+difficulty,()=>{
                var s=k.Start(k.Setup("spider-man","baron-zemo") with {Difficulty=difficulty},11);
                var evidence=s.Evidence!;
                Kit.Check(evidence.Sealed.Count==3 && evidence.Remaining.Count==6 && evidence.Sealed.Concat(evidence.Remaining).Distinct().Count()==9,"Evidence partition");
                var members=s.Zones[Zone.Environments].Where(c=>s.Cards[c].Counters.GetValueOrDefault("secret")==2).ToList();
                Kit.Check(members.Count==3,"Executive Board setup");
                var c=members[0];
                s.Cards[c].Counters["secret"]=0;
                s=k.Choose(k.EndTurn(s),c);
                Kit.Check(s.Evidence!.RuledOut.Count==2 && !s.Evidence.Sealed.Intersect(s.Evidence.RuledOut).Any(),"Two safe clues");
                s=k.Choose(e.Restore(e.Checkpoint(s)),"accuse");
                Kit.Check(s.Decision!.Options.All(o=>!s.Evidence!.RuledOut.Any(o.Value.Contains)),"No eliminated combination offered");
                s=k.Choose(e.Restore(e.Checkpoint(s)),string.Join("-",evidence.Sealed));
                Kit.Check(s.Evidence!.MoleName!=null && s.Cards[s.Villain.CardId].DefinitionId.EndsWith('b'),"Unmasked");
                Kit.Check(s.Cards[s.MainScheme.CardId].DefinitionId=="50169b" && members.Count(m=>s.Cards[m].Zone==Zone.Attachments)==1,"Mole attached");
                return Task.CompletedTask;
            }));
    }
}
