using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;
static class NurChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C19.8 "+name,()=>{body();return Task.CompletedTask;}));
        var setup=GameSetup.Default with {Scenario="en-sabah-nur",Modules=["celestial_tech","clan_akkaba"]};
        GameState Reveal(GameState s,string code)=>k.Settle(e.RevealEncounter(s,k.Find(s,code)));
        GameState Run(GameState s,Effect x)
        {
            s.Queue.Add(x);
            s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);
            return k.Settle(s);
        }
        foreach(var mode in new[]{"standard","expert"})
        {
            Test(mode+" changes preserve instance and equipment",()=>{
                var s=k.Start(setup with {Difficulty=mode});
                var n=mode=="standard"?1:2;
                var id=s.Villain.CardId;
                Kit.Check(e.HasKeyword(s,id,Keyword.Overkill) && s.Zones[Zone.DealtEncounter].Count==1,"setup");
                s=Reveal(s,"45156");
                s.Villain.Health-=3;
                var hp=s.Villain.Health;
                var main=s.MainScheme.Threat;
                s=Reveal(s,"45151");
                Kit.Check(s.Villain.Health==hp && s.MainScheme.Threat==main+n && e.HasKeyword(s,id,Keyword.Retaliate),"Cyberpath");
                s=Reveal(e.Restore(e.Checkpoint(s)),"45152");
                Kit.Check(s.Villain.Health==hp+n && e.HasKeyword(s,id,Keyword.Stalwart),"Giant");
                var player=s.Player.Health;
                s=Reveal(s,"45150");
                Kit.Check(s.Player.Health==player-n && s.Villain.CardId==id && s.Cards[k.Find(s,"45156")].AttachedTo==id,"Biomorph");
            });
            Test(mode+" stage advance",()=>{
                var s=Reveal(k.Start(setup with {Difficulty=mode}),"45152");
                s=Run(s,new(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,50));
                Kit.Check(s.Villain.Stage==2 && s.Villain.Health==s.Villain.MaxHealth && e.HasKeyword(s,s.Villain.CardId,Keyword.Overkill),"next");
            });
        }
        foreach(var giant in new[]{false,true})
            Test("Giant Growth when defeated, already Giant "+giant,()=>{
                var s=k.Start(setup);
                if (giant) s=Reveal(s,"45152");
                s=Reveal(s,"45155");
                var scheme=k.Find(s,"45155");
                Kit.Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart)==giant && s.Villain.Status.Tough==0,"premature change");
                var threat=s.MainScheme.Threat;
                s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,20));
                Kit.Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart) &&
                    (giant ? s.MainScheme.Threat>threat : s.Villain.Status.Tough==1),"defeat response");
            });
        Test("Ritual deals and retains excess",()=>{
            var s=k.Start(GameSetup.Default with {Modules=["clan_akkaba"]});
            var side=k.Find(s,"45163");
            s.Cards[side].Counters["threat"]=7;
            s=Reveal(s,"45162");
            Kit.Check(s.Cards[side].Counters["threat"]==7 && s.Zones[Zone.DealtEncounter].Count==1,"threshold");
            s=Run(s,new(EffectKind.RemoveThreat,s.Player.IdentityId,side,10));
            Kit.Check(s.Zones[Zone.SideSchemes].Contains(side),"permanent");
        });
        Test("Ozymandias redirects schemes",()=>{
            var s=Reveal(k.Start(setup),"45159");
            var n=s.MainScheme.Threat;
            k.Top(s,Zone.EncounterDeck,"01101");
            s=k.Settle(e.ActivateEnemy(s,k.Find(s,"45159"),false));
            Kit.Check(s.MainScheme.Threat==n && s.Cards[k.Find(s,"45163")].Counters["threat"]!=5,"redirect");
        });
        Test("substitutions and power counters",()=>{
            var s=k.Start(setup with {Modules=["hounds","bomb_scare"],AlternativeSets=["standard_iii"]});
            Kit.Check(!s.Cards.Values.Any(c=>c.DefinitionId=="45163"),"substitution");
            s.Cards[s.MainScheme.CardId].Counters["power"]=3;
            k.Top(s,Zone.EncounterDeck,"45149");
            s=Run(s,new(EffectKind.VillainPhaseStepOneEnded,s.MainScheme.CardId));
            Kit.Check(s.Cards[s.MainScheme.CardId].Counters["power"]==0 && e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart),"reveal");
        });
        Test("Celestial Tech searches and attaches",()=>{
            var s=Reveal(k.Start(setup),"45158");
            Kit.Check(s.Zones[Zone.Attachments].Count==1,"attachment");
        });
    }
}
