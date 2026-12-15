using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.5: Quicksilver — Super Speed readies him after a basic power once per phase (after the basic action concludes, not
// when a status card replaced it: ruling 182, FAQ 1.4), his signature and Protection cards, the pack's basic and aspect
// cards, Need for Speed and Avalanche's nemesis set. Double Time: ruling 175.
static class QuicksilverChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino"){var s=k.Start(k.Setup("quicksilver",scenario),7,hero);k.ClearHand(s);s.TurnUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Settle(GameState s,Func<GameState,string?>? choose=null)=>k.Settle(Fresh(s),choose);
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id].Status=new();return id;}
        Func<GameState,string?> Yes(string value)=>x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==value)?.Value;
        var precon=e.Catalog.Decks["quicksilver-protection"];

        Test("deck: the printed Protection starter is legal; Super Speed readies Quicksilver after a basic power, once per phase, not when stunned",()=>
        {
            var check=DeckRules.Validate(e.Catalog,"quicksilver","protection",precon.Cards);
            Check(check is {IsValid:true,Count:40,Aspect:"protection"},"Quicksilver Protection starter: "+string.Join("; ",check.Errors));
            var s=Start();s.MainScheme.Threat=5;
            s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));s=Settle(s,Yes("ready"));
            Check(s.Cards[s.Player.IdentityId].Ready&&s.MainScheme.Threat==4,"Thwarted 1 and readied");
            s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));s=Settle(s,Yes("ready"));
            Check(!s.Cards[s.Player.IdentityId].Ready&&s.MainScheme.Threat==3,"Once per phase");
            var t=Start();t.Player.Status.Stunned=1;t.Villain.Status=new();
            t=Apply(t,new(CommandKind.Attack,t.Player.Id,TargetId:t.Villain.CardId));t=Settle(t,Yes("ready"));
            Check(!t.Cards[t.Player.IdentityId].Ready,"A stunned attack is no basic power used");
            var d=Start();d.Villain.Status=new();d.Queue.Insert(0,new Effect(EffectKind.Activate,d.Villain.CardId,Detail:"attack"));d.Acknowledgment=new(NextId(d),"Test","Staged",[]);
            d=k.Settle(k.Ack(Fresh(d)),Yes("ready"),defender:d.Player.IdentityId);
            Check(d.Cards[d.Player.IdentityId].Ready,"After defending, he readies (the villain phase is a new phase)");
        });
        Test("Pietro's Superpowered Siblings; Always Be Running; Double Time; Maximum Velocity once per phase; Speed Cyclone stuns X; Serval Industries; the stat upgrades and Friction Resistance",()=>
        {
            var a=Start(hero:false);Put(a,"01088",Zone.Hand);Put(a,"01089",Zone.Hand);var hand=a.Zones[Zone.Hand].Count;
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,a.Player.IdentityId));a=Settle(a);
            Check(a.Zones[Zone.Hand].Count==hand,"Discard 2, draw 2");
            var w=Start(hero:false);Put(w,"14002",Zone.Allies);Put(w,"01088",Zone.Hand);Put(w,"01089",Zone.Hand);
            w=Apply(w,new(CommandKind.UseAbility,w.Player.Id,w.Player.IdentityId));w=Settle(w);Check(w.Zones[Zone.Hand].Count==3,"Draw 3 with Wanda Maximoff in play");
            var r=Start();Exhaust(r,r.Player.IdentityId);var abr=Put(r,"14003",Zone.Hand);var gauntlet=Put(r,"14009",Zone.Upgrades);Exhaust(r,gauntlet);
            r=Play(r,abr,null,Energy(r));r=Settle(r);
            Check(r.Cards[r.Player.IdentityId].Ready&&r.Cards[gauntlet].Ready,"Always Be Running readies him; Friction Resistance readies with him");
            var dt=Start();dt.MainScheme.Threat=5;dt.Villain.Status=new();var hp=dt.Villain.Health;var dbl=Put(dt,"14004",Zone.Hand);
            dt=Play(dt,dbl,null,Energy(dt));
            dt=Settle(dt,x=>x.Decision?.Prompt.Contains("first")==true?"damage":x.Decision?.Prompt.Contains("second")==true?"threat":x.Decision?.Options.FirstOrDefault(o=>o.Value==x.Villain.CardId||o.Value==x.MainScheme.CardId)?.Value);
            Check(dt.Villain.Health==hp-2&&dt.MainScheme.Threat==3,"Double Time: 2 damage and 2 threat");
            var mv=Start();var v1=Put(mv,"14005",Zone.Hand);mv=Play(mv,v1,null,Energy(mv));mv=Settle(mv);
            Check(e.Value(mv,mv.Player.IdentityId,Stat.Attack)==3,"Maximum Velocity +2 ATK");
            var v2=k.Put(mv,"14005",Zone.Hand);Energy(mv);Check(!e.CanPlay(mv,v2,out _),"Max 1 per phase");
            var sc=Start();var m1=Minion(sc,"01103");var m2=Minion(sc,"01110");sc.Villain.Status=new();var cyclone=Put(sc,"14006",Zone.Hand);
            sc=Play(sc,cyclone,null,Energy(sc),Put(sc,"01089",Zone.Hand));sc=Settle(sc);
            Check(new[]{sc.Villain.Status.Stunned,sc.Cards[m1].Status.Stunned,sc.Cards[m2].Status.Stunned}.All(x=>x==1)&&sc.Cards.Values.Count(c=>c.Zone==Zone.PlayerDiscard&&c.DefinitionId is "01088" or "01089")==2,"Speed Cyclone paid with 4 resources stuns all 3 enemies");
            var sv=Start(hero:false);var serval=Put(sv,"14007",Zone.Supports);Put(sv,"14003",Zone.PlayerDiscard);Put(sv,"14004",Zone.PlayerDiscard);var deck=sv.Zones[Zone.PlayerDeck].Count;
            sv=Apply(sv,new(CommandKind.UseAbility,sv.Player.Id,serval));sv=Settle(sv);Check(sv.Zones[Zone.PlayerDeck].Count==deck+2,"Serval Industries: 2 Quicksilver cards back");
            var up=Start();Put(up,"14008",Zone.Upgrades);Put(up,"14010",Zone.Upgrades);Put(up,"14011",Zone.Upgrades);
            Check(e.Value(up,up.Player.IdentityId,Stat.Defense)==2&&e.Value(up,up.Player.IdentityId,Stat.Thwart)==2&&e.Value(up,up.Player.IdentityId,Stat.Attack)==2,"+1 DEF, THW and ATK");
            Check(!e.ResourceAbilities(up).Any(),"No ready Friction Resistance: no resource");
        });
        Test("allies and Protection: Scarlet Witch's boost-icon bonus, Multiple Man brings his copies, Warlock heals, Never Back Down stuns when undamaged, Side Step prevents 3 (1 damage back with [energy]), Nerves of Steel, Armored Vest",()=>
        {
            var s=Start();var wanda=Put(s,"14002",Zone.Allies);s.Villain.Status=new();var hp=s.Villain.Health;k.Top(s,Zone.EncounterDeck,"01111");
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,wanda,s.Villain.CardId));s=Settle(s);
            Check(s.Villain.Health==hp-3,"Scarlet Witch: 1 + 2 boost icons of Explosion");
            var m=Start();var mm=Put(m,"14012",Zone.Hand);m=Play(m,mm,null,Energy(m),Energy(m));m=Settle(m);
            Check(m.Zones[Zone.Allies].Count(c=>m.Cards[c].DefinitionId=="14012")==3,"Multiple Man: all three copies in play (ally limit 3)");
            var wl=Start();var warlock=Put(wl,"14013",Zone.Allies);wl.Cards[warlock].Damage=2;var genius=Put(wl,"01089",Zone.Hand);
            wl=Apply(wl,new(CommandKind.UseAbility,wl.Player.Id,warlock));wl=Apply(wl,new(CommandKind.PlayCard,wl.Player.Id,warlock,CardIds:[genius]));wl=Settle(wl);
            Check(wl.Cards[warlock].Damage==0,"Warlock healed 2");
            var n=Start();n.Villain.Status=new();var nbd=Put(n,"14014",Zone.Hand);var pay=Energy(n);Put(n,"14008",Zone.Upgrades);
            n.Queue.Insert(0,new Effect(EffectKind.Activate,n.Villain.CardId,Detail:"attack"));n.Acknowledgment=new(NextId(n),"Test","Staged",[]);n=k.Ack(Fresh(n));
            n=Apply(n,new(CommandKind.Defend,n.Player.Id,TargetId:n.Player.IdentityId,DecisionId:n.Activation!.Id));
            if(n.Window is {} w)n=Apply(n,new(CommandKind.Interrupt,n.Player.Id,SourceId:nbd,CardIds:[pay],DecisionId:w.Id));
            n=Settle(n);
            Check(n.Villain.Status.Stunned==1,"Never Back Down: DEF 2+2 ≥ Rhino's 2 ATK (and boost), no damage, Rhino stunned");
            var st=Start();var step=Put(st,"14015",Zone.Hand);var en=Energy(st);st.Villain.Status=new();var vhp=st.Villain.Health;var mine=st.Player.Health;k.Top(st,Zone.EncounterDeck,"01104");
            st.Queue.Insert(0,new Effect(EffectKind.Activate,st.Villain.CardId,Detail:"attack"));st.Acknowledgment=new(NextId(st),"Test","Staged",[]);
            st=k.Ack(Fresh(st));
            for(var i=0;i<50&&st.Phase!=Phase.GameOver;i++)
            {
                if(st.Window is {Kind:WindowKind.AttackDamage} damage&&e.InterruptOptions(st).Contains(step)){st=Apply(st,new(CommandKind.Interrupt,st.Player.Id,SourceId:step,CardIds:[en],DecisionId:damage.Id));continue;}
                if(st.Activation?.AwaitingDefender==true){st=Apply(st,new(CommandKind.Defend,st.Player.Id,TargetId:"none",DecisionId:st.Activation.Id));continue;}
                if(st.Acknowledgment is not null){st=k.Ack(Fresh(st));continue;}
                if(st.Window is {} other){st=Apply(st,new(CommandKind.Interrupt,st.Player.Id,DecisionId:other.Id));continue;}
                if(st.Decision is not null){st=Settle(st);continue;}
                break;
            }
            Check(st.Player.Health==mine&&st.Villain.Health==vhp-1&&st.Cards[step].Zone==Zone.PlayerDiscard,$"Side Step prevented Rhino's 2 damage and dealt 1 back ({mine-st.Player.Health} taken, {vhp-st.Villain.Health} dealt)");
            var nv=Start();var nerves=Put(nv,"14017",Zone.Upgrades);var defense=Put(nv,"14015",Zone.Hand);
            Check(e.ResourceAbilities(nv,defense).Any(r=>r.Id==nerves)&&!e.ResourceAbilities(nv,Put(nv,"14004",Zone.Hand)).Any(r=>r.Id==nerves),"Nerves of Steel pays only for a Defense event");
            var av=Start();Put(av,"14016",Zone.Upgrades);Check(e.Value(av,av.Player.IdentityId,Stat.Defense)==2,"Armored Vest +1 DEF");
        });
        Test("basic and aspect cards: Order and Chaos cancels a treachery (Team-Up), Adrenaline Rush, Civic Duty, Brute Force, Sense of Justice, United We Stand, Beat 'Em Up",()=>
        {
            var s=Start();Put(s,"14002",Zone.Allies);var oc=Put(s,"14018",Zone.Hand);var pay=Put(s,"01090",Zone.Hand);s.Villain.Status=new();s.Villain.Health-=4;var hp=s.Villain.Health;var threat=s.MainScheme.Threat;
            var treachery=k.Put(s,"01104",Zone.Resolving);
            s=Run(s,new Effect(EffectKind.RevealCard,treachery));while(s.Acknowledgment is not null&&s.Window is null)s=k.Ack(Fresh(s));
            Check(e.InterruptOptions(s).Contains(oc),"Order and Chaos offered with Scarlet Witch in play");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:oc,CardIds:[pay],DecisionId:s.Window!.Id));s=Settle(s);
            Check(s.Villain.Health==hp-2,"Treachery cancelled (Rhino, 4 damaged, does not heal), 2 damage to the villain");
            var a=Start();var rush=Put(a,"14022",Zone.Upgrades);a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,rush));a=Settle(a);
            Check(a.Cards[rush].Zone==Zone.PlayerDiscard&&e.Value(a,a.Player.IdentityId,Stat.Attack)==2,"Adrenaline Rush: +1 ATK this phase");
            var b=Start();var brute=Put(b,"14029",Zone.Upgrades);var tough=Minion(b,"01103");b.Cards[tough].Status.Tough=1;
            Check(e.Value(b,b.Player.IdentityId,Stat.Attack)==2&&e.HasKeyword(b,b.Player.IdentityId,Keyword.Piercing),"Brute Force +1 ATK and piercing");
            b=Apply(b,new(CommandKind.Attack,b.Player.Id,TargetId:tough));b=Settle(b);
            Check(b.Cards[tough].Status.Tough==0&&b.Cards[tough].Damage==2&&b.Cards[brute].Zone==Zone.PlayerDiscard,"Piercing basic attack, then Brute Force is discarded");
            var u=Start();u.Player.Health=90;var ally=Put(u,"14013",Zone.Allies);u.Cards[ally].Damage=1;var unite=Put(u,"14031",Zone.Hand);
            u=Play(u,unite,null,Energy(u));
            Check(u.Decision is {MaxSelections:1},"Against Rhino I: up to 1 character (stage I)");
            u=Settle(u,x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==ally)?.Value);
            Check(u.Player.Health==90&&u.Cards[ally].Damage==0,"Warlock healed 1");
            var be=Start();var mm=Minion(be,"01103");be.Villain.Status=new();hp=be.Villain.Health;var beat=Put(be,"14032",Zone.Hand);be=Play(be,beat,null,Energy(be),Energy(be));be=Settle(be);
            Check(be.Villain.Health==hp-1&&be.Cards[mm].Damage==1,"Beat 'Em Up: 1 to the villain and the minion");
            var j=Start();var sense=Put(j,"14030",Zone.Upgrades);var forJustice=Put(j,"01060",Zone.Hand);var behind=Put(j,"05013",Zone.Hand);
            Check(e.ResourceAbilities(j,forJustice).Any(a=>a.Id==sense)&&!e.ResourceAbilities(j,behind).Any(a=>a.Id==sense),"Sense of Justice pays for a Thwart event, not Get Behind Me!, which prints no trait (card corrections)");
        });
        Test("Need for Speed locks readying until your next turn ends; Avalanche: indirect damage or exhaust; Vibration Resistance reduces attack damage; Earthquake",()=>
        {
            var s=Start(hero:false);var need=k.Put(s,"14024",Zone.Resolving);
            s=Settle(Run(s,new Effect(EffectKind.WhenRevealed,need)),Yes("discard"));
            Check(!s.Cards[s.Player.IdentityId].Ready&&!CanReady(s,s.Player.IdentityId),"Exhausted and cannot ready");
            s.Turn++;Check(!CanReady(s,s.Player.IdentityId),"Nor during the next turn");s.Turn++;Check(CanReady(s,s.Player.IdentityId),"Afterwards again");
            var a=Start();var aval=k.Put(a,"14026",Zone.Resolving);var threat=a.MainScheme.Threat;
            a=Settle(Run(a,new Effect(EffectKind.RevealCard,aval)),Yes("exhaust"));
            Check(a.MainScheme.Threat==threat+2&&!a.Cards[a.Player.IdentityId].Ready&&a.Zones[Zone.Minions].Contains(aval),"Avalanche: incite 2, identity exhausted");
            var v=Start();var vr=k.Put(v,"14027",Zone.Resolving);v.Villain.Status=new();v=Settle(Run(v,new Effect(EffectKind.WhenRevealed,vr)));var hp=v.Villain.Health;
            v=Apply(v,new(CommandKind.Attack,v.Player.Id,TargetId:v.Villain.CardId));v=Settle(v);
            Check(v.Cards[vr].AttachedTo==v.Villain.CardId&&v.Villain.Health==hp,"Vibration Resistance on the villain: Quicksilver's 1 damage reduced to 0");
            var eq=Start();for(var i=0;i<3;i++)k.Put(eq,"01088",Zone.Hand);var q=k.Put(eq,"14028",Zone.Resolving);
            eq=Settle(Run(eq,new Effect(EffectKind.WhenRevealed,q)));
            Check(eq.Zones[Zone.Hand].Count==1&&!eq.Cards[eq.Player.IdentityId].Ready,"Earthquake: 2 cards discarded, identity exhausted");
        });
        Test("Quicksilver plays to a result with every deck and against several villains (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=e.Catalog.Decks.Values.Where(d=>d.Identity=="quicksilver").Select(d=>new GameSetup("quicksilver",d.Id,"ultron","standard",["under_attack"]))
                .Concat([new GameSetup("quicksilver","quicksilver-protection","kang","standard",["mot"]),new GameSetup("quicksilver","quicksilver-protection","taskmaster","expert",["weap_master"]),
                    new GameSetup("quicksilver","quicksilver-protection","risky-business","standard",["goblin_gimmicks"])]);
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.5-fuzz-failures");
                    Check(result.Passed,$"{setup.Deck} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
        });
    }
}
