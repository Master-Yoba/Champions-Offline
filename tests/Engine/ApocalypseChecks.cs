using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class ApocalypseChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C19.6 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=GameSetup.Default with {Scenario="apocalypse",Modules=["dark_riders","infinites"]};
        GameState Run(GameState s,EffectKind kind,string target,int amount=50)
        {
            s.Queue.Add(new(kind,s.Player.IdentityId,target,amount));
            s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);
            return k.Settle(s);
        }
        foreach(var (mode,stage) in new[]{("easy","45101a"),("standard","45101b"),("expert","45102a")})
            Test(mode+" setup",()=>{
                var s=k.Start(setup with {Difficulty=mode});
                Kit.Check(e.MainSchemeLimit(s)==s.Villain.MaxHealth && s.Cards[s.Villain.CardId].DefinitionId==stage && s.Villain.Status.Tough==1,"stage");
                Kit.Check(s.Zones[Zone.Minions].Count==1 && s.Zones[Zone.SetAside].Count(c=>e.Definition(s,c).SetCode=="prelates")==4,"prelates");
                Kit.Check(!e.SchemeTargets(s).Contains(k.Find(s,"45104a")) && s.Zones[Zone.SideSchemes].Count==2,"lock");
            });
        Test("substitution and required set",()=>{
            var s=k.Start(setup with {Modules=["hounds","bomb_scare"],AlternativeSets=["standard_iii"]});
            Kit.Check(s.Zones[Zone.Minions].Count==1 && !s.Cards.Values.Any(c=>c.DefinitionId=="45112"),"recipe");
            Kit.Check(!e.Catalog.Offers(setup with {Modules=["prelates","infinites"]}),"fixed");
        });
        Test("main scheme advances through IV then loses",()=>{
            var s=k.Start(setup with {Difficulty="easy"});
            foreach(var next in new[]{"45101b","45102a","45102b"})
            {
                s=Run(s,EffectKind.AddThreat,s.MainScheme.CardId);
                Kit.Check(e.MainSchemeLimit(s)==s.Villain.MaxHealth && s.Cards[s.Villain.CardId].DefinitionId==next && s.MainScheme.Threat==0,"stage "+next);
            }
            Kit.Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Overkill),"overkill");
            s=Run(s,EffectKind.AddThreat,s.MainScheme.CardId);
            Kit.Check(s.Result=="Defeat","loss");
        });
        Test("replacement uses printed health despite Beetle Armor",()=>{
            var s=k.Start(setup);
            var v=s.Villain.CardId;
            var armor=k.Put(s,"13029",Zone.EncounterDiscard);
            s=k.Settle(e.RevealEncounter(s,armor));
            Kit.Check(s.Villain.MaxHealth==13,"bonus");
            s.Villain.Status.Tough=0;
            s.MainScheme.Threat=10;
            s=Run(s,EffectKind.Damage,v);
            Kit.Check(s.Villain.Health==9 && s.MainScheme.Threat==1 && s.Cards[armor].Zone==Zone.EncounterDiscard && s.Phase==Phase.Player,"replacement");
        });
        Test("traverse Empire and defeat only after final Prelate",()=>{
            var s=k.Start(setup);
            var v=s.Villain.CardId;
            foreach(var code in new[]{"45104a","45104b","45105a","45105b"})
            {
                var m=s.Zones[Zone.Minions].Single();
                s.Cards[m].Status.Tough=0;
                if (code=="45105b")
                {
                    s.Villain.Status.Tough=0;
                    s=Run(s,EffectKind.Damage,v);
                    Kit.Check(s.Villain.Health==s.Villain.MaxHealth,"shield");
                }
                s=Run(s,EffectKind.Damage,m);
                Kit.Check(s.Cards[m].Zone==Zone.VictoryDisplay,"victory");
                if(code=="45105b") break;
                var side=k.Find(s,code);
                Kit.Check(e.SchemeTargets(s).Contains(side),"unlocked "+code);
                s=Run(s,EffectKind.RemoveThreat,side);
            }
            s=Run(s,EffectKind.Damage,v);
            Kit.Check(s.Result=="Victory","win");
        });
        Test("easy uses front faces of alternative difficulty sets",()=>{
            foreach(var alt in new[]{"standard_ii","standard_iii"})
            {
                var s=k.Start(setup with {Difficulty="easy",AlternativeSets=[alt]});
                var faces=s.Cards.Values.Where(c=>e.Definition(s,c.Id).SetCode==alt && e.Definition(s,c.Id).Type=="environment").ToList();
                Kit.Check(faces.Count==1 && faces[0].DefinitionId.EndsWith('a'),"one front "+alt);
            }
        });
        Test("Mister Sinister is villainous",()=>{
            var s=k.Start(setup);
            var m=k.Find(s,"45179b");
            if (s.Cards[m].Zone==Zone.SetAside) s=k.Settle(e.RevealEncounter(s,m));
            Kit.Check(e.HasKeyword(s,m,Keyword.Villainous),"villainous");
            var boost=k.Top(s,Zone.EncounterDeck,"45110");
            s=k.Settle(e.ActivateEnemy(s,m,false));
            Kit.Check(s.Cards[boost].Zone==Zone.EncounterDiscard,"boost");
        });
        Test("Dark Riders grant toughness and teamwork",()=>{
            var s=k.Start(setup);
            k.Top(s,Zone.EncounterDeck,"45112");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45117")));
            Kit.Check(s.Zones[Zone.Minions].Any(m=>s.Cards[m].DefinitionId=="45112" && s.Cards[m].Status.Tough==1),"tough");
            s=k.Settle(e.RevealEncounter(s,k.Find(s,"45113")));
            Kit.Check(s.Events.Any(x=>x.Kind=="Teamwork"),"teamwork");
        });
    }
}
