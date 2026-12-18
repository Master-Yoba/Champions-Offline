using MarvelChampions.Local.Engine;
static class HorsemenChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C19.5 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=GameSetup.Default with {Scenario="four-horsemen",Modules=["dystopian_nightmare","hounds"]};
        string Row(GameState s)=>string.Join(",",s.Villains.OrderBy(v=>v.Order).Select(v=>v.Key));
        GameState Activate(GameState s,string key,bool attack=true)
        {
            k.Top(s,Zone.EncounterDeck,"45086");
            return k.Settle(e.ActivateEnemy(s,s.Villains.Single(v=>v.Key==key).CardId,attack));
        }
        foreach(var mode in new[]{"standard","expert"})
            Test(mode+" random row and replay",()=>{
                var config=setup with {Difficulty=mode};
                var s=k.Start(config);
                Kit.Check(s.Villains.Count==4 && s.Villain.Order==1 && s.Villains.All(v=>v.Health==(mode=="expert"?12:9)),"faces");
                Kit.Check(s.Zones[Zone.SideSchemes].Count==1 && e.EnemyTargets(s,true).Count==4,"setup");
                Kit.Check(Row(s)==Row(k.Start(config)) && Row(s)==Row(e.Restore(e.Checkpoint(s))) &&
                    Enumerable.Range(2,5).Any(i=>Row(k.Start(config,(uint)i))!=Row(s)),"order");
            });
        Test("modules",()=>{
            var s=k.Start(setup with {Modules=["infinites","bomb_scare"],AlternativeSets=["standard_iii"]});
            Kit.Check(s.Zones[Zone.SideSchemes].Count==2 && !s.Cards.Values.Any(c=>c.DefinitionId=="45098"),"substitute");
            Kit.Check(!e.Catalog.Offers(setup with {Modules=["hounds","hounds"]}) && !e.Catalog.Offers(setup with {Modules=["hounds"]}),"slots");
        });
        Test("activation moves from counter even out of order",()=>{
            var s=k.Start(setup);
            for(int i=1;i<=4;i++)
            {
                s.MainScheme.Threat=0;
                s=Activate(s,s.Villains.First(v=>v!=s.Villain).Key,false);
                Kit.Check(s.Villain.Order==i%4+1,"rotation "+i);
            }
        });
        Test("Pestilence blanks through restore",()=>{
            var s=Activate(k.Start(setup,hero:true),"pestilence");
            s=e.Restore(e.Checkpoint(s));
            Kit.Check(GameEngine.TextBlanked(s,s.Player.IdentityId),"blank");
            s.ActiveVillain=s.Villains.FindIndex(v=>v.Key=="war");
            k.Top(s,Zone.EncounterDeck,"45086");
            k.Top(s,Zone.EncounterDeck,"45087");
            s=k.Settle(k.EndTurn(s));
            Kit.Check(!GameEngine.TextBlanked(s,s.Player.IdentityId),"expiry");
        });
        Test("Famine discards ten",()=>{
            var s=k.Start(setup,hero:true);
            var n=s.Zones[Zone.PlayerDiscard].Count;
            s=Activate(s,"famine");
            Kit.Check(s.Zones[Zone.PlayerDiscard].Count==n+10,"discard");
        });
        Test("hold at zero and simultaneous victory",()=>{
            var s=k.Start(setup,hero:true);
            foreach(var key in new[]{"war","death","famine","pestilence"})
            {
                var v=s.Villains.Single(v=>v.Key==key);
                v.Health=1;
                s.Cards[s.Player.IdentityId].Ready=true;
                s=k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:v.CardId)));
                Kit.Check((s.Phase==Phase.GameOver)==(key=="pestilence") && !s.Villains.Any(x=>x.Defeated),"lock "+key);
            }
        });
        Test("zero HP suppresses response until healed",()=>{
            var s=k.Start(setup,hero:true);
            var f=s.Villains.Single(v=>v.Key=="famine");
            f.Health=0;
            s.ActiveVillain=s.Villains.IndexOf(f);
            k.Top(s,Zone.EncounterDeck,"45087");
            k.Top(s,Zone.EncounterDeck,"45086");
            s=k.Settle(k.EndTurn(s));
            Kit.Check(s.Zones[Zone.PlayerDiscard].Count<10,"zero HP response");
            k.Top(s,Zone.EncounterDeck,"45086");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45093")));
            Kit.Check(s.Villains.Single(v=>v.Key=="famine").Health==2 && s.Zones[Zone.PlayerDiscard].Count>=10,"reactivation");
        });
        Test("Metal Wings transfers counter",()=>{
            var s=k.Start(setup);
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45091")));
            Kit.Check(s.Villain.Key=="death" && e.HasKeyword(s,s.Villain.CardId,Keyword.Retaliate),"active");
        });
        Test("Ahab finds Release the Hounds",()=>{
            var s=k.Start(setup);
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45097")));
            Kit.Check(s.Zones[Zone.SideSchemes].Contains(k.Find(s,"45100")),"find");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45098")));
            Kit.Check(s.Player.Form==Form.Hero,"Hound changes form");
        });
    }
}
