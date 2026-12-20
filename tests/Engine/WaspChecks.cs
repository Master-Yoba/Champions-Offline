using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.4: Wasp — the three-sided identity of C7.3, Giant Wasp's divided basic powers (each target thwarted or attacked:
// rulesheet; ruling 285), her signature and Aggression cards, the pack's basic and aspect cards, Red Dreams and Beetle's
// nemesis set (Mother's Orders' additional cost to attack; Beetle: ruling 223). Into the Fray: excess damage (Jan 2026).
static class WaspChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(k.Setup("wasp",scenario),7,hero);k.ClearHand(s);s.TurnUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Settle(GameState s,Func<GameState,string?>? choose=null)=>k.Settle(Fresh(s),choose);
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        GameState Respond(GameState s,string? card)
        {
            if(card is not null&&s.Window is {} open&&e.InterruptOptions(s).Contains(card))return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,DecisionId:open.Id));
            while(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
            return s;
        }
        GameState Divide(GameState s,Dictionary<string,int> allocation)=>Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:System.Text.Json.JsonSerializer.Serialize(allocation)));
        string Face(GameState s)=>s.Cards[s.Player.IdentityId].DefinitionId;
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id].Status=new();return id;}
        const string Tiny="13001a",Giant="13001c",Nadia="13001b";
        var precon=e.Catalog.Decks["wasp-aggression"];

        Test("deck and forms: the printed Aggression starter is legal; Tiny, Giant and Nadia Van Dyne with their stats and hand sizes",()=>
        {
            var check=DeckRules.Validate(e.Catalog,"wasp","aggression",precon.Cards);
            Check(check is {IsValid:true,Count:40,Aspect:"aggression"},"Wasp Aggression starter: "+string.Join("; ",check.Errors));
            Check(e.Catalog.Decks.Values.Count(d=>d.Identity=="wasp")==1,"Only the official precon is offered (C10.6b)");
            var s=Start();Check(Face(s)==Tiny&&e.Value(s,s.Player.IdentityId,Stat.Attack)==1,"Tiny Wasp");
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id,TargetId:Giant));Check(Face(s)==Giant&&e.Value(s,s.Player.IdentityId,Stat.Attack)==2&&e.HandSize(s)==5,"Giant Wasp");
            var a=Start(hero:false);Check(Face(a)==Nadia&&e.HandSize(a)==6,"Nadia Van Dyne: hand size 6");
        });
        Test("Giant Wasp divides her basic attack among enemies (each attacked) and her basic thwart among schemes; Tiny Wasp does not",()=>
        {
            var s=Start();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id,TargetId:Giant));s=Respond(s,null);
            var m1=Minion(s,"01103");var m2=Minion(s,"01110");s.Villain.Status=new();var hp=s.Villain.Health;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m1));s=Respond(s,null);
            Check(s.Decision is {IndirectAmount:2,Continuation:EffectKind.Divide}&&s.Decision.Options.Count==3,"Divide 2 damage among the villain and two minions");
            Check(e.AllocationTargets(s,s.Decision!).Values.All(v=>v==2),"Each may take all of it");
            s=Divide(s,new(){[m1]=1,[s.Villain.CardId]=1});s=Settle(s);
            Check(s.Cards[m1].Damage==1&&s.Villain.Health==hp-1&&s.Cards[m2].Damage==0,"1 to Shocker, 1 to the villain");
            Check(s.TurnUses[GameEngine.PlayerAttacks]==1,"A divided basic attack counts once");
            var t=Start();t=Apply(t,new(CommandKind.ChangeForm,t.Player.Id,TargetId:Giant));t=Respond(t,null);t.MainScheme.Threat=5;
            var side=k.Put(t,"01107",Zone.SideSchemes);t.Cards[side].Counters["threat"]=3;
            t=Apply(t,new(CommandKind.Thwart,t.Player.Id,TargetId:t.MainScheme.CardId));t=Respond(t,null);
            Check(t.Decision?.Continuation==EffectKind.Divide,"Divide the thwart among schemes");
            t=Divide(t,new(){[t.MainScheme.CardId]=1,[side]=1});t=Settle(t);
            Check(t.MainScheme.Threat==4&&t.Cards[side].Counters["threat"]==2,"1 threat from each scheme");
            var n=Start();var m=Minion(n,"01103");n=Apply(n,new(CommandKind.Attack,n.Player.Id,TargetId:m));n=Settle(n);
            Check(n.Decision is null&&n.Cards[m].Damage==1,"Tiny Wasp attacks one target");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Rapid Growth: +2 to the basic power used and Giant form (then divisible); Small but Mighty after a defeat; Nadia's G.I.R.L.",()=>
        {
            var s=Start();var growth=Put(s,"13005",Zone.Hand);Energy(s);var m=Minion(s,"01110");s.Villain.Status=new();
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m));
            Check(e.InterruptOptions(s).Contains(growth),"Rapid Growth offered on the basic attack");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:growth,CardIds:s.Zones[Zone.Hand].Where(c=>c!=growth).ToList(),DecisionId:s.Window!.Id));
            s=Respond(s,null);
            Check(Face(s)==Giant,"Giant form");
            Check(s.Decision is {IndirectAmount:3},"1 + 2 damage to divide: "+s.Decision?.IndirectAmount);
            s=Divide(s,new(){[m]=3});s=Settle(s);
            Check(s.Cards[m].Zone!=Zone.Minions,"Hydra Bomber defeated");
            var t=Start();var bomber=Minion(t,"01110");t.Villain.Status=new();var hp=t.Villain.Health;
            t=Apply(t,new(CommandKind.ChangeForm,t.Player.Id,TargetId:Giant));t=Respond(t,null);t.TurnUses.Clear();
            t=Apply(t,new(CommandKind.ChangeForm,t.Player.Id,TargetId:Tiny));t=Respond(t,null);t.Cards[t.Player.IdentityId].Ready=true;
            t.Cards[bomber].Damage=1;t=Apply(t,new(CommandKind.Attack,t.Player.Id,TargetId:bomber));
            t=Settle(t,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="damage")?.Value);
            Check(t.Villain.Health==hp-1,"Small but Mighty dealt 1 damage to the villain after Tiny Wasp defeated a minion: "+(hp-t.Villain.Health));
            var a=Start(hero:false);var g1=Put(a,"13003",Zone.PlayerDiscard);var g2=Put(a,"13004",Zone.PlayerDiscard);var deck=a.Zones[Zone.PlayerDeck].Count;
            Check(e.CanUseAbility(a,a.Player.IdentityId),"G.I.R.L. with [mental] cards in the discard pile");
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,a.Player.IdentityId));
            a=Apply(a,new(CommandKind.Choose,a.Player.Id,DecisionId:a.Decision!.Id,ChoiceId:string.Join(',',a.Decision.Options.Take(2).Select(o=>o.Id))));a=Settle(a);
            Check(a.Zones[Zone.PlayerDeck].Count==deck+2&&!e.CanUseAbility(a,a.Player.IdentityId),"2 shuffled in; once per round");
        });
        Test("signature cards: Giant Help, Pinpoint Strike, Wasp Sting, Red Room Training, Bio-Synthetic Wings, Wasp's Helmet, the Ant-Man ally",()=>
        {
            var s=Start();s.MainScheme.Threat=10;var help=Put(s,"13003",Zone.Hand);s=Play(s,help,null,Energy(s),Energy(s));s=Settle(s,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.MainScheme.CardId)?.Value);
            Check(s.MainScheme.Threat==7,"Giant Help in Tiny form: 3 threat");
            var p=Start();var m=Minion(p,"01101");var pin=Put(p,"13004",Zone.Hand);p.Villain.Status=new();var vh=p.Villain.Health;
            p=Play(p,pin,m,Energy(p),Energy(p));p=Settle(p);
            Check(p.Cards[m].Zone!=Zone.Minions&&p.Villain.Health==vh-5,"Pinpoint Strike defeated Hydra Mercenary (8 with overkill in Tiny form: 5 excess to the villain)");
            var w=Start();w=Apply(w,new(CommandKind.ChangeForm,w.Player.Id,TargetId:Giant));w=Respond(w,null);var m1=Minion(w,"01103");w.Villain.Status=new();var hp=w.Villain.Health;
            var sting=Put(w,"13006",Zone.Hand);w=Play(w,sting,null,Energy(w));
            Check(w.Decision is {IndirectAmount:4},"Wasp Sting in Giant form divides 4");
            w=Divide(w,new(){[m1]=2,[w.Villain.CardId]=2});w=Settle(w);Check(w.Cards[m1].Damage==2&&w.Villain.Health==hp-2,"2 and 2");
            var r=Start();Put(r,"13008",Zone.Upgrades);Check(e.HasKeyword(r,r.Player.IdentityId,Keyword.Piercing)&&e.KeywordValue(r,r.Player.IdentityId,Keyword.Retaliate)==0,"Red Room Training: piercing in Tiny form");
            r=Apply(r,new(CommandKind.ChangeForm,r.Player.Id,TargetId:Giant));r=Respond(r,null);Check(e.KeywordValue(r,r.Player.IdentityId,Keyword.Retaliate)==1,"Retaliate 1 in Giant form");
            var h=Start();Put(h,"13010",Zone.Upgrades);Put(h,"13009",Zone.Upgrades);
            Check(e.Value(h,h.Player.IdentityId,Stat.Attack)==2&&e.HasTrait(h,h.Player.IdentityId,"Aerial"),"Wasp's Helmet +1 ATK in Tiny form; Wings give Aerial");
            var ant=Put(h,"13002",Zone.Allies);Check(e.Value(h,ant,Stat.Thwart)==3&&e.HasTrait(h,ant,"Tiny"),"The Ant-Man ally in Tiny form: +1 THW, Tiny");
            var wings=h.Zones[Zone.Upgrades].First(c=>h.Cards[c].DefinitionId=="13009");var before=h.Player.Health;
            h=Run(h,new Effect(EffectKind.DamageFriendly,h.Villain.CardId,h.Player.IdentityId,3));
            Check(e.WindowOptions(h).Any(o=>o.CardId==wings),"Bio-Synthetic Wings offered when you would take damage");
            h=Respond(h,wings);h=Respond(h,null);h=Settle(h);
            Check(h.Player.Health==before-2&&!h.Cards[wings].Ready,"1 of 3 damage prevented; exhausted");
        });
        Test("Aggression and basic cards: Thor, the Wasp ally's pym counters from [energy], Into the Fray's excess, Surprise Attack, Boot Camp, Lie in Wait, Ironheart, Spider-Man, The Power in All of Us, Quincarrier",()=>
        {
            var s=Start();s.Villain.Status=new();var hp=s.Villain.Health;var thor=Put(s,"13011",Zone.Hand);
            s=Play(s,thor,null,Put(s,"01090",Zone.Hand),Energy(s));s=Settle(s);
            Check(s.Villain.Health==hp-3,"Thor paid with [physical]: 3 damage to the villain");
            var w=Start();var wasp=Put(w,"13012",Zone.Hand);w=Play(w,wasp,null,Energy(w),Energy(w));w=Settle(w);
            Check(w.Cards[wasp].Counters.GetValueOrDefault("pym")==3&&e.HitPoints(w,wasp)==3,"4 [energy] overpaid: 3 pym counters (maximum)");
            var f=Start();f.MainScheme.Threat=10;var bomber=Minion(f,"01110");var fray=Put(f,"13013",Zone.Hand);
            f=Play(f,fray,bomber,Energy(f),Energy(f));f=Settle(f);
            Check(f.MainScheme.Threat==6,"Into the Fray: 4 excess damage, 4 threat removed: "+f.MainScheme.Threat);
            var a=Start();a.Turn=2;a.Villain.Status=new();hp=a.Villain.Health;var surprise=Put(a,"13014",Zone.Hand);var str=Put(a,"01090",Zone.Hand);
            a=Apply(a,new(CommandKind.ChangeForm,a.Player.Id,TargetId:Giant));
            a=Apply(a,new(CommandKind.Interrupt,a.Player.Id,SourceId:surprise,CardIds:[str],DecisionId:a.Window!.Id));a=Settle(a,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId)?.Value);
            Check(a.Villain.Health==hp-4,"Surprise Attack paid with [physical]: 4 damage");
            var b=Start();var ally=Put(b,"13018",Zone.Allies);Put(b,"13016",Zone.Supports);Check(e.Value(b,ally,Stat.Attack)==2,"Boot Camp: +1 ATK to allies");
            var l=Start();var wait=Put(l,"13017",Zone.Upgrades);var shocker=k.Put(l,"01103",Zone.Resolving);
            l=Run(l,new Effect(EffectKind.RevealCard,shocker));while(l.Acknowledgment is not null&&l.Window is null)l=k.Ack(Fresh(l));
            Check(e.WindowOptions(l).Any(o=>o.CardId==wait),"Lie in Wait offered when a minion engages you");
            l=Respond(l,wait);l=Settle(l);
            Check(l.Cards[wait].Zone==Zone.PlayerDiscard&&(l.Cards[shocker].Damage==3||l.Cards[shocker].Zone!=Zone.Minions),"Lie in Wait: discarded, 3 damage");
            var i=Start();var iron=Put(i,"13018",Zone.Hand);var deck=i.Zones[Zone.PlayerDeck].Count;i=Play(i,iron,null,Energy(i));i=Settle(i);
            Check(i.Zones[Zone.PlayerDeck].Count==deck-1,"Ironheart drew 1");
            var sp=Start();var spidey=Put(sp,"13019",Zone.Hand);sp=Play(sp,spidey,null,Energy(sp),Energy(sp));sp=Settle(sp,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="atk")?.Value);
            Check(e.Value(sp,spidey,Stat.Attack)==4,"Spider-Man +2 ATK");
            var pw=Start();var power=Put(pw,"13024",Zone.Hand);var iron2=Put(pw,"13018",Zone.Hand);
            pw=Play(pw,iron2,null,power);Check(pw.Zones[Zone.Allies].Contains(iron2),"The Power in All of Us pays 2 for a basic card");
            var q=Start();var quin=Put(q,"13025",Zone.Supports);Check(e.ResourceAbilities(q).Any(r=>r.Id==quin),"Quincarrier generates a wild resource");
        });
        Test("aspect cards: Running Interference by stage number, All for One exhausting Avengers, Perseverance, Athletic Conditioning",()=>
        {
            var s=Start();s.MainScheme.Threat=10;s.Villain.Stage=1;var run=Put(s,"13031",Zone.Hand);s=Play(s,run,null,Energy(s));s=Settle(s);
            Check(s.MainScheme.Threat==7,"Running Interference at stage I: 3 threat");
            var a=Start();var ally=Put(a,"13002",Zone.Allies);a.Villain.Status=new();var hp=a.Villain.Health;var all=Put(a,"13032",Zone.Hand);
            a=Play(a,all,a.Villain.CardId,Energy(a));
            a=Settle(a,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==ally)?.Value??x.Decision?.Options.FirstOrDefault(o=>o.Value=="done")?.Value);
            Check(a.Villain.Health==hp-4&&!a.Cards[ally].Ready,"All for One: 3 + 1 for the exhausted Ant-Man: "+(hp-a.Villain.Health));
            var p=Start();p.Turn=2;var pers=Put(p,"13033",Zone.Hand);var pay=Energy(p);
            p=Apply(p,new(CommandKind.ChangeForm,p.Player.Id,TargetId:Giant));
            p=Apply(p,new(CommandKind.Interrupt,p.Player.Id,SourceId:pers,CardIds:[pay],DecisionId:p.Window!.Id));p=Respond(p,null);
            Check(p.Player.Status.Tough==1,"Perseverance: tough");
            var c=Start();c.Player.Status.Stunned=1;var cond=Put(c,"13034",Zone.Hand);c=Play(c,cond,null,Energy(c));c=Settle(c);
            Check(c.Player.Status.Stunned==0,"Athletic Conditioning removed the stun");
        });
        Test("Red Dreams; Mother's Orders makes each basic attack cost 1 resource; Beetle (guard) spends [physical] or shuffles back when defeated; Beetle Armor MK IV; Beetle Mania",()=>
        {
            var s=Start(hero:false);var dreams=k.Put(s,"13026",Zone.Resolving);var genius=Put(s,"01089",Zone.Hand);var hp=s.Player.Health;
            s=Settle(Run(s,new Effect(EffectKind.WhenRevealed,dreams)),x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="discard")?.Value);
            Check(s.Cards[genius].Zone==Zone.PlayerDiscard&&s.Player.Health==hp-1,"Red Dreams: the [mental] card discarded, 1 damage");
            var m=Start();var orders=k.Put(m,"13027",Zone.SideSchemes);m.Cards[orders].Counters["threat"]=2;m.Villain.Status=new();hp=m.Villain.Health;
            Check(!e.LegalActions(m).Any(a=>a.Kind==CommandKind.Attack),"No basic attack without a resource to spend");
            var pay=Energy(m);Check(e.LegalActions(m).Any(a=>a.Kind==CommandKind.Attack),"With one");
            m=Apply(m,new(CommandKind.Attack,m.Player.Id,TargetId:m.Villain.CardId));
            Check(m.Payment is {Cost:1}&&m.Payment.CardId==orders,"Pay 1 for Mother's Orders first");
            m=Apply(m,new(CommandKind.PlayCard,m.Player.Id,orders,m.Villain.CardId,CardIds:[pay]));m=Settle(m);
            Check(m.Villain.Health==hp-1&&!m.Cards[m.Player.IdentityId].Ready,"Then the basic attack");
            var b=Start();var beetle=Minion(b,"13028");var strength=Put(b,"01090",Zone.Hand);
            Check(e.HasKeyword(b,beetle,Keyword.Guard),"Beetle has guard");
            b=Settle(Run(b,new Effect(EffectKind.Damage,b.Player.IdentityId,beetle,10,Detail:"damage")),x=>x.Decision?.Options.FirstOrDefault(o=>o.Value=="shuffle")?.Value);
            Check(b.Cards[beetle].Zone==Zone.EncounterDeck&&b.Cards[strength].Zone==Zone.Hand,"Shuffled into the encounter deck");
            var b2=Start();var beetle2=Minion(b2,"13028");var str2=Put(b2,"01090",Zone.Hand);
            b2=Settle(Run(b2,new Effect(EffectKind.Damage,b2.Player.IdentityId,beetle2,10,Detail:"damage")),x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==str2)?.Value);
            Check(b2.Cards[beetle2].Zone==Zone.EncounterDiscard&&b2.Cards[str2].Zone==Zone.PlayerDiscard,"Strength spent; Beetle discarded");
            var r=Start();var bt=Minion(r,"13028");var armor=k.Put(r,"13029",Zone.Resolving);r=Settle(Run(r,new Effect(EffectKind.WhenRevealed,armor)));
            Check(r.Cards[armor].AttachedTo==bt&&e.HitPoints(r,bt)==8,"Beetle Armor MK IV: +4 hit points on Beetle");
            var mania=Start();var bt2=Minion(mania,"13028");hp=mania.Player.Health;var card=k.Put(mania,"13030",Zone.Resolving);
            mania=Settle(Run(mania,new Effect(EffectKind.WhenRevealed,card)));
            Check(mania.Player.Health==hp-2,"Beetle Mania: Beetle attacks you with +1 ATK (1+1)");
        });
        Test("Wasp plays to a result with every deck and against several villains (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=e.Catalog.Decks.Values.Where(d=>d.Identity=="wasp").Select(d=>new GameSetup("wasp",d.Id,"klaw","standard",["masters_of_evil"]))
                .Concat([new GameSetup("wasp","wasp-aggression","kang","expert",["anachronauts"]),new GameSetup("wasp","wasp-aggression","crossbones","standard",["hydra_assault","weap_master","legions_of_hydra"]),
                    new GameSetup("wasp","wasp-aggression","ultron","expert",["under_attack"]),new GameSetup("ant-man","ant-man-leadership","zola","standard",["under_attack"])]);
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.4-fuzz-failures");
                    Check(result.Passed,$"{setup.Deck} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
        });
    }
}
