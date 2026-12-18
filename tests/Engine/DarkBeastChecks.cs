using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;
static class DarkBeastChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C19.7 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=GameSetup.Default with {Scenario="dark-beast",Modules=["dystopian_nightmare"]};
        string Setting(GameState s)=>s.Zones[Zone.Environments].Single(c=>e.HasTrait(s,c,"Setting"));
        string Set(GameState s)=>e.Definition(s,Setting(s)).SetCode;
        foreach(var mode in new[]{"standard","expert"})
            Test(mode+" setup and deterministic stage change",()=>{
                var s=k.Start(setup with {Difficulty=mode},hero:true);
                var first=Set(s);
                Kit.Check(s.Zones[Zone.SetAside].Count(c=>e.HasTrait(s,c,"Setting"))==2 &&
                    s.Zones[Zone.EncounterDeck].Any(c=>e.Definition(s,c).SetCode==first),"setting");
                Kit.Check(s.Zones[Zone.Attachments].Count==(mode=="expert"?1:0) && s.Zones[Zone.DealtEncounter].Count==(mode=="expert"?1:0),"expert");
                s.Villain.Health=1;
                var restored=e.Restore(e.Checkpoint(s));
                GameState Hit(GameState x)=>k.Settle(k.Apply(x,new(CommandKind.Attack,x.Player.Id,TargetId:x.Villain.CardId)));
                var after=Hit(s);
                Kit.Check(Set(after)!=first && Set(after)==Set(Hit(restored)) && after.Zones[Zone.SetAside].Count(c=>e.HasTrait(after,c,"Setting"))==1,"switch");
            });
        foreach(var module in new[]{"blue_moon","savage_land","genosha"})
        {
            Test(module+" standalone",()=>{
                var s=k.Start(GameSetup.Default with {Modules=[module]});
                Kit.Check(Set(s)==module && !e.Catalog.Offers(setup with {Modules=[module]}),"pool");
            });
            Test(module+" attack interrupt",()=>{
                var s=Enumerable.Range(1,40).Select(i=>k.Start(setup,(uint)i,true)).First(x=>Set(x)==module);
                var n=s.Zones[Zone.PlayerDiscard].Count;
                var threat=s.MainScheme.Threat;
                var hp=s.Player.Health;
                k.Top(s,Zone.EncounterDeck,"01101");
                s=k.Settle(e.ActivateEnemy(s,s.Villain.CardId,true),defender:s.Player.IdentityId);
                Kit.Check(module switch {
                    "savage_land"=>s.Zones[Zone.PlayerDiscard].Count==n+3,
                    "genosha"=>s.MainScheme.Threat==threat+1,
                    _=>s.Player.Health==hp-1
                },"special "+module);
            });
        }
        Test("Expert attachment hero action",()=>{
            var s=k.Start(setup with {Difficulty="expert",AlternativeSets=["standard_iii"],Modules=["bomb_scare"]},hero:true);
            var id=k.Find(s,"45122");
            s=k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id)));
            Kit.Check(!s.Cards[s.Player.IdentityId].Ready && s.Cards[id].Zone==Zone.EncounterDiscard,"cost");
        });
        Test("Cruel Experiment finds a minion",()=>{
            var s=k.Start(setup);
            var m=k.Top(s,Zone.EncounterDeck,"45130");
            var id=k.Find(s,"45124");
            s=k.Settle(e.RevealEncounter(s,id));
            Kit.Check(s.Cards[id].AttachedTo==m && e.HitPoints(s,m)==e.Definition(s,m).Health+2,"attach");
        });
    }
}
