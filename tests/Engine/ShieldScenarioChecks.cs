using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ShieldScenarioChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action check)=>tests.Add(("C21."+name,()=>{check();return Task.CompletedTask;}));
        GameSetup Setup(string scenario)=>GameSetup.Default with{Scenario=scenario,Modules=e.Catalog.Scenarios[scenario].DefaultModules};
        GameState Resolve(GameState s,Effect effect,bool settle=true)
        {
            s.Queue.Insert(0,effect);
            s.Acknowledgment=new(NextId(s),"Test","Resolve",[]);
            s=k.Ack(e.Restore(e.Checkpoint(s)));
            return settle?k.Settle(s):s;
        }
        foreach(var (stage,scenario) in new[]{(4,"black-widow-villain"),(5,"batroc"),(6,"modok"),(7,"thunderbolts"),(8,"baron-zemo")})
        foreach(var difficulty in new[]{"standard","expert"})
            Test(stage+" module choices and Standard III "+scenario+" "+difficulty,()=>{
                var setup=Setup(scenario) with{Difficulty=difficulty,AlternativeSets=["standard_iii"]};
                var sets=setup.Modules;
                Kit.Check(e.Catalog.Offers(setup),"Recommended modules");
                Kit.Check(!e.Catalog.Offers(setup with{Modules=sets.Skip(1).ToList()}),"No missing module");
                Kit.Check(!e.Catalog.Offers(setup with{Modules=[..sets,sets[0]]}),"No duplicate module");
                var replacement=stage==7?"supersonic":GameSetup.Default.Modules[0];
                var alt=e.Catalog.WithChoices(setup,[replacement,..sets.Skip(1)],["standard_iii"]);
                Kit.Check(alt!=null,"Legal substitution");
                var s=e.Create("shield-setup",11,setup:alt);
                var actual=s.Cards.Values.Select(c=>e.Catalog.Definitions[c.DefinitionId].SetCode).ToHashSet();
                Kit.Check(actual.Contains(replacement) && actual.Contains("standard_iii") && !actual.Contains("standard") && !actual.Contains(sets[0]),"Physical deck membership");
                if(stage==8) Kit.Check(actual.Contains("s.h.i.e.l.d._executive_board") && actual.Contains("executive_board_evidence"),"Fixed board and evidence");
                e.Restore(e.Checkpoint(s));
            });
        foreach(var module in e.Catalog.ModuleChoiceRules["thunderbolts"].ModuleChoicePool)
            Test("7 standalone "+module,()=>{
                var setup=GameSetup.Default with{Modules=[module]};
                var s=k.Start(setup,11);
                Kit.Check(s.Zones[Zone.EncounterDeck].Count(c=>e.Definition(s,c).SetCode==module && e.Definition(s,c).Type=="minion")==1,"Elite in encounter deck");
            });
        Test("6 Adaptoid overkill frees the top cell before the minion trigger",()=>{
            var s=k.Start(Setup("modok"),11);
            var minion=s.Zones[Zone.Minions].Single();
            s.Cards[minion].Status.Tough=0;
            s.Villain.Health=1;
            var first=s.Zones[Zone.Environments].Single(c=>s.Cards[c].Counters.ContainsKey("lock"));
            s=Resolve(s,new(EffectKind.Damage,s.Player.IdentityId,minion,50,Detail:"basic-attack-overkill"));
            Kit.Check(s.Zones[Zone.Allies].Contains(first) && s.Zones[Zone.Environments].Any(c=>s.Cards[c].Counters.GetValueOrDefault("lock")==1),"Second cell loses one counter");
        });
        Test("7 Citizen V cannot be defeated before a Thunderbolt reaches victory",()=>{
            var s=k.Start(Setup("thunderbolts"),11);
            var hit=new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,100);
            s=Resolve(s,hit);
            Kit.Check(s.Phase!=Phase.GameOver,"Defeat locked");
            var target=s.Zones[Zone.Minions].First();
            s=Resolve(s,hit with{TargetId=target});
            Kit.Check(s.Zones[Zone.VictoryDisplay].Contains(target),"Elite victory");
            s=Resolve(s,hit);
            Kit.Check(s.Result=="Victory","Citizen V defeated");
        });
        Test("8 Wrong accusation loses when all members flip",()=>{
            var s=k.Start(Setup("baron-zemo") with{Difficulty="expert"},11);
            s=k.Choose(k.EndTurn(s),"accuse");
            var wrong=s.Decision!.Options.First(o=>!s.Evidence!.Sealed.Any(o.Value.Contains));
            s=k.Choose(s,wrong.Value);
            Kit.Check(s.Result=="Defeat" && s.Zones[Zone.Attachments].Count(c=>e.HasTrait(s,c,"Board Member"))==3,"All three members betrayed");
        });
        Test("8 Reluctant Foe borrows a hero and removes both cards on defeat",()=>{
            var s=k.Start(Setup("baron-zemo"),11);
            var foe=k.Find(s,"50171");
            s=Resolve(s,new(EffectKind.RevealCard,foe),false);
            while(s.Acknowledgment!=null) s=k.Ack(s);
            Kit.Check(s.Decision!=null && s.Decision.Options.All(o=>o.Value!="01001a"),"An unused identity");
            s=k.Settle(k.Choose(s,"01010a"));
            var hero=s.Cards[foe].AttachedTo!;
            var printed=e.Catalog.Definitions["01010a"];
            Kit.Check(e.Definition(s,hero).Scheme==printed.Thwart && e.HitPoints(s,hero)==printed.Health && e.HasKeyword(s,hero,Keyword.Villainous),"Borrowed stats");
            s=Resolve(s,new(EffectKind.Damage,s.Player.IdentityId,hero,100));
            Kit.Check(s.Cards[hero].Zone==Zone.Removed && s.Cards[foe].Zone==Zone.Removed,"Both removed");
        });
    }
}
