using MarvelChampions.Local.Engine;

static class UnusChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C19.4 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=GameSetup.Default with {Scenario="unus",Modules=["dystopian_nightmare"]};
        int Threat(GameState s)=>s.Cards[k.Find(s,"45071")].Counters["threat"];
        foreach(var mode in new[]{"standard","expert"})
        {
            Test(mode+" setup",()=>{
                var s=k.Start(setup with {Difficulty=mode});
                Kit.Check(Threat(s)==4 && s.Zones[Zone.SideSchemes].Contains(k.Find(s,"45071")),"Gene Pool");
                Kit.Check(s.Zones[Zone.DealtEncounter].Count==(mode=="expert"?1:0),"deal");
                Kit.Check(s.Villain.Status.Tough==1 && s.Zones[Zone.EncounterDeck].Contains(k.Find(s,"45072")),"setup");
            });
            Test(mode+" standalone",()=>{
                var s=k.Start(GameSetup.Default with {Difficulty=mode,Modules=["infinites"]});
                Kit.Check(Threat(s)==(mode=="expert"?2:1),"modular difficulty");
            });
            Test(mode+" substitution",()=>{
                var s=k.Start(setup with {Difficulty=mode,AlternativeSets=["standard_iii"],Modules=["bomb_scare"]});
                Kit.Check(Threat(s)==4 && s.Cards.Values.All(c=>c.DefinitionId!="45072") && k.Find(s,"45075a")!=null,"recipe");
            });
        }
        Test("fixed set cannot occupy a slot",()=>{
            Kit.Check(!e.Catalog.Offers(setup with {Modules=["infinites"]}) &&
                !e.Catalog.Offers(setup with {Modules=[]}) &&
                !e.Catalog.Offers(setup with {Modules=["dystopian_nightmare","dystopian_nightmare"]}),"module validation");
        });
        Test("permanent at zero then phase step one",()=>{
            var s=k.Start(setup,hero:true);
            var p=k.Find(s,"45071");
            s.Cards[p].Counters["threat"]=1;
            s=k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:p)));
            Kit.Check(Threat(s)==0 && s.Zones[Zone.SideSchemes].Contains(p),"permanent");
            k.Top(s,Zone.EncounterDeck,"45073");
            k.Top(s,Zone.EncounterDeck,"45063");
            s=k.Settle(k.EndTurn(s));
            Kit.Check(Threat(s)==1,"step one");
        });
        Test("Hunter defeats ally",()=>{
            var s=k.Start(setup);
            k.Put(s,"01084",Zone.Allies);
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45065")));
            Kit.Check(Threat(s)==7 && s.Zones[Zone.Allies].Count==0,"ally defeat");
        });
        Test("War-Weary repeated",()=>{
            var s=k.Start(setup);
            var hp=s.Player.Health;
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45073")));
            s=k.Settle(e.RevealEncounter(s,k.Top(s,Zone.EncounterDeck,"45073")));
            Kit.Check(s.Player.Status.Stunned==1 && s.Player.Health==hp-2,"stun and damage");
        });
        Test("continuous thresholds",()=>{
            var s=k.Start(setup);
            var m=k.Put(s,"45069",Zone.Minions);
            var v=s.Villain.CardId;
            foreach(var n in new[]{0,2,3,5,6,8,9,0})
            {
                s.Cards[k.Find(s,"45071")].Counters["threat"]=n;
                Kit.Check(e.HasKeyword(s,v,Keyword.Retaliate)==(n>=3) && e.HasKeyword(s,m,Keyword.Quickstrike)==(n>=3),"3");
                Kit.Check(e.HasKeyword(s,v,Keyword.Stalwart)==(n>=6) && e.HasKeyword(s,m,Keyword.Surge)==(n>=6),"6");
                Kit.Check(e.AmplifyIcons(s)==(n>=9?1:0) && e.HitPoints(s,m)==e.Definition(s,m).Health+(n>=9?3:0),"9");
            }
        });
        Test("Culling the Weak",()=>{
            var s=k.Start(setup);
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45070")));
            Kit.Check(Threat(s)==8,"add four");
        });
    }
}
