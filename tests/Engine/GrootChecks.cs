using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.6: Groot and every aspect and basic card of The Galaxy's Most Wanted. Rules: the printed cards, the rulebook FAQ (Flora
// Colossus after tough, as much as it can; unique allies across players), FFG ruling (March 2026: "to a maximum of 10" per
// ability).
static class GrootChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Groot(string scenario="rhino",string deck="groot-protection")=>new("groot",deck,scenario,"standard",[scenario=="rhino"?"bomb_scare":"masters_of_evil"]);
        GameState Start(bool hero=true){var s=k.Start(Groot(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        int Growth(GameState s)=>s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("growth");
        void SetGrowth(GameState s,int n)=>s.Cards[s.Player.IdentityId].Counters["growth"]=n;
        GameState Play(GameState s,string code,string? target=null){var id=k.Put(s,code,Zone.Hand);foreach(var r in new[]{"01089","01090","01088"})k.Put(s,r,Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id).Take(e.Cost(s,id)).ToList()));return s;}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);

        Test("setup: the printed Groot Protection starter (40 cards); Groot vs Rhino",()=>
        {
            Check(e.Catalog.Decks["groot-protection"].Cards.Values.Sum()==40,"40 cards");
            Check(e.Catalog.Decks.Values.Count(d=>d.Identity=="groot")==1,"Only the official precon is offered (C10.6b)");
            var s=Start(false);Check(e.Definition(s,s.Player.IdentityId).Name=="Groot"&&s.Player.MaxHealth==10,"Groot, 10 hit points");
        });
        Test("growth: Growth Spurt (once per round), Fruition and Fertile Ground place counters up to 10; the counters stay across forms",()=>
        {
            var s=Start(false);var me=s.Player.IdentityId;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:me));Check(Growth(s)==2,"Growth Spurt: 2");
            Check(!e.CanUseAbility(s,me),"Once per round");
            SetGrowth(s,9);s=Play(s,"16002");s=Settle(s);Check(Growth(s)==10,"Fruition: up to 10");
            var g=k.Put(s,"16007",Zone.Supports);s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:g));s=Settle(s);Check(Growth(s)==10,"At 10: no more");
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));s=Settle(s);Check(Growth(s)==10,"Hero form keeps them");
            var x=Start(false);x.Cards[x.Player.IdentityId].Counters["growth"]=12;
            Check(!e.CanUseAbility(x,x.Player.IdentityId),"At or above 10: Growth Spurt would place none");
            var fg=k.Put(x,"16007",Zone.Supports);x=Settle(Apply(x,new(CommandKind.UseAbility,x.Player.Id,SourceId:fg)));Check(Growth(x)==12,"Fertile Ground still draws; the counters are not lowered to 10");
        });
        Test("Flora Colossus: growth counters prevent damage one for one, as much as there are; a tough status card comes first",()=>
        {
            var s=Start();SetGrowth(s,3);var hp=s.Player.Health;s=Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Player.IdentityId,5)));
            Check(Growth(s)==0&&s.Player.Health==hp-2,"3 counters prevent 3 of 5 (rulebook FAQ)");
            var t=Start();SetGrowth(t,3);t.Player.Status.Tough=1;var th=t.Player.Health;t=Settle(Run(t,new Effect(EffectKind.DamageFriendly,t.Villain.CardId,t.Player.IdentityId,4)));
            Check(Growth(t)==3&&t.Player.Health==th&&t.Player.Status.Tough==0,"Tough prevents it all; no counters removed");
            var a=Start(false);SetGrowth(a,3);var ah=a.Player.Health;a=Settle(Run(a,new Effect(EffectKind.DamageFriendly,a.Villain.CardId,a.Player.IdentityId,2)));
            Check(a.Player.Health==ah-2&&Growth(a)==3,"Alter-ego: no Flora Colossus");
        });
        Test("Groot's events and upgrades: \"I am Groot\", \"I. AM. GROOT!\", Root Stomp, \"We Are Groot\" and the Vines",()=>
        {
            var s=Start();SetGrowth(s,4);s.MainScheme.Threat=6;s=Play(s,"16003",s.MainScheme.CardId);s=Settle(s);Check(s.MainScheme.Threat==2,"\"I am Groot\": 4 threat");
            var a=Start();SetGrowth(a,4);var hp=a.Villain.Health;a=Play(a,"16004",a.Villain.CardId);a=Settle(a);Check(a.Villain.Health==hp-4,"\"I. AM. GROOT!\": 4 damage");
            var r=Start();var m=k.Put(r,"01103",Zone.Minions);r.Cards[m].AssignedTo=r.Player.Id;r=Play(r,"16005",m);r=Settle(r);Check(Growth(r)==1,"Root Stomp defeats a minion: 1 growth counter");
            var w=Start();SetGrowth(w,3);var ally=k.Put(w,"01083",Zone.Allies);w=Play(w,"16006");
            Check(w.Decision is {MaxSelections:2}||w.Decision is {MaxSelections:3},"Choose up to 3 (Groot and an ally)");
            w=Apply(w,new(CommandKind.Choose,w.Player.Id,DecisionId:w.Decision!.Id,ChoiceId:string.Join(',',w.Decision.Options.Select(o=>o.Id))));w=Settle(w);
            Check(w.Player.Status.Tough==1&&w.Cards[ally].Status.Tough==1&&Growth(w)==1,"Both tough; 2 counters removed");
            var v=Start();SetGrowth(v,2);var spikes=k.Put(v,"16011",Zone.Upgrades);var vh=v.Villain.Health;
            v=Apply(v,new(CommandKind.Attack,v.Player.Id,TargetId:v.Villain.CardId));
            Check(v.Window is {Kind:WindowKind.BasicPower}&&e.InterruptOptions(v).Contains(spikes),"Vine Spikes offered on a basic attack");
            v=Apply(v,new(CommandKind.Interrupt,v.Player.Id,SourceId:spikes,DecisionId:v.Window!.Id));v=Settle(v);
            Check(v.Villain.Health==vh-4&&Growth(v)==1&&!v.Cards[spikes].Ready,"2+2 ATK; 1 counter removed; exhausted");
            var sh=Start();SetGrowth(sh,1);var shield=k.Put(sh,"16010",Zone.Upgrades);var shp=sh.Player.Health;Boost(sh,"01118");
            sh=Run(sh,new Effect(EffectKind.Activate,sh.Villain.CardId,Detail:"attack"));
            // 2 ATK + 3 boost icons: without the shield 2 damage gets past DEF 3 and the one growth counter prevents only 1.
            sh=k.Settle(Fresh(sh),defender:sh.Player.IdentityId,useInterrupt:true);Check(sh.Player.Health==shp&&Growth(sh)==0&&!sh.Cards[shield].Ready,"Vine Shield: +3 DEF absorbs Rhino's attack; its counter removed; exhausted");
        });
        Test("Wilt: flip or remove 3 growth counters (surge if none); Groot's nemesis: Blazing Inferno, Furnax, Fan the Flames",()=>
        {
            var s=Start(false);SetGrowth(s,4);var w=k.Put(s,"16025",Zone.EncounterDeck);s=e.RevealEncounter(Fresh(s),w);
            for(var n=0;n<10&&s.Decision is null;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is {} win)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:win.Id));else break;}
            s=Choose(s,"discard");s=Settle(s);Check(Growth(s)==1,"3 growth counters removed");
            var f=Start();var hp=f.Player.Health;k.Put(f,"16026",Zone.SideSchemes);f.Cards[f.Zones[Zone.SideSchemes].Last()].Counters["threat"]=3;
            var fan=k.Put(f,"16028",Zone.EncounterDeck);f=e.RevealEncounter(Fresh(f),fan);f=k.Settle(Fresh(f));Check(hp-f.Player.Health==3,"Fan the Flames: 2 + 1 with Blazing Inferno");
        });
        Test("aspect and basic cards: Starhawk, Fighting Fit, Dauntless, Hard to Ignore, the Rocket Raccoon and Groot allies, Deft Focus",()=>
        {
            var s=Start();var hawk=k.Put(s,"16012",Zone.Allies);s=Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,hawk,3)));
            Check(s.Cards[hawk].Zone==Zone.Hand,"Starhawk takes exactly his remaining hit points: back to hand");
            var f=Start();var fh=f.Villain.Health;f=Play(f,"16014");f=Settle(f);Check(f.Villain.Health==fh-5,"Fighting Fit at full health: 5");
            var g=Start();g.Player.Health-=1;var gh=g.Villain.Health;g=Play(g,"16014");g=Settle(g);Check(g.Villain.Health==gh-2,"Below starting hit points: 2");
            var d=Start();var dauntless=k.Put(d,"16016",Zone.Upgrades);Check(e.HasKeyword(d,d.Player.IdentityId,Keyword.Retaliate),"Dauntless: retaliate 1 at full health");
            d.Player.Health-=1;Check(!e.HasKeyword(d,d.Player.IdentityId,Keyword.Retaliate),"Not below it");
            var r=Start(false);Check(!e.CanPlay(r,k.Put(r,"16019",Zone.Hand),out _),"Rocket Raccoon ally: not for an Outlaw alter-ego");
            var h=Start();k.Put(h,"16017",Zone.Upgrades);h.MainScheme.Threat=5;Boost(h,"01104");h=Run(h,new Effect(EffectKind.Activate,h.Villain.CardId,Detail:"attack"));
            h=k.Settle(Fresh(h),defender:h.Player.IdentityId,useInterrupt:true);Check(h.MainScheme.Threat==4,"Hard to Ignore: defended without damage, 1 threat removed");
            var df=Start();var focus=k.Put(df,"16024",Zone.Upgrades);df=Apply(df,new(CommandKind.UseAbility,df.Player.Id,SourceId:focus));
            var shout=k.Put(df,"16004",Zone.Hand);Check(e.Cost(df,shout)==1,"Deft Focus: the next Superpower card costs 1 less");
        });
        Test("Hand Cannon, Follow Through, Booster Boots, Bug and Looking for Trouble",()=>
        {
            var p=Play(Start(),"16046");var played=p.Zones[Zone.Upgrades].Single(c=>p.Cards[c].DefinitionId=="16046");Check(p.Cards[played].Counters.GetValueOrDefault("charge")==3,"Hand Cannon enters play with 3 charge counters");
            var s=Start();var cannon=k.Put(s,"16046",Zone.Upgrades);
            s.Cards[cannon].Counters["charge"]=1;var m=k.Put(s,"01103",Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;k.Put(s,"16045",Zone.Upgrades);
            var vh=s.Villain.Health;var mh=e.HitPoints(s,m)-s.Cards[m].Damage;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m));s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:cannon,DecisionId:s.Window!.Id));s=Settle(s);
            Check(s.Cards[cannon].Zone==Zone.PlayerDiscard,"Hand Cannon used up (Uses): discarded");
            Check(vh-s.Villain.Health==e.Definition(s,s.Player.IdentityId).Attack+2-mh+1,"Overkill excess to the villain, +1 from Follow Through");
            var b=Start();var boots=k.Put(b,"16052",Zone.Upgrades);var bh=b.Player.Health;Boost(b,"01104");b=Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack"));
            b=k.Settle(Fresh(b),useInterrupt:true);Check(!b.Cards[boots].Ready,"Booster Boots used against the attack");
            var bug=Start();var bugAlly=k.Put(bug,"16040",Zone.Allies);bug.Cards[bugAlly].Damage=1;bug=Apply(bug,new(CommandKind.Attack,bug.Player.Id,TargetId:bug.Villain.CardId));bug=k.Settle(Fresh(bug),useInterrupt:true);
            Check(bug.Cards[bugAlly].Damage==0,"Bug heals after a basic attack");
            var l=Start();l.MainScheme.Threat=5;foreach(var c in l.Zones[Zone.Minions].ToList())Move(l,c,Zone.EncounterDiscard);k.Top(l,Zone.EncounterDeck,"01103");l=Play(l,"16043");l=Settle(l);
            Check(l.Zones[Zone.Minions].Any(c=>l.Cards[c].DefinitionId=="01103")&&l.MainScheme.Threat==2,"Looking for Trouble: the minion engages, 3 threat removed");
            // C12.2 gate fuzz: a patrol minion found this way stops the thwart (Symbiotic Strength's Enraged Symbiote).
            var pt=Start();pt.MainScheme.Threat=5;foreach(var c in pt.Zones[Zone.Minions].ToList())Move(pt,c,Zone.EncounterDiscard);k.Top(pt,Zone.EncounterDeck,"27167");pt=Play(pt,"16043");pt=Settle(pt);
            Check(pt.Zones[Zone.Minions].Any(c=>pt.Cards[c].DefinitionId=="27167")&&pt.MainScheme.Threat==5&&pt.Phase!=Phase.GameOver,"Looking for Trouble: a patrol minion engages and no threat is removed");
        });
        Test("unique: the Groot ally cannot enter play while another player's Groot hero is in play (rulebook FAQ)",()=>
        {
            var s=e.Create("mp",7,setup:new GameSetup("groot","groot-protection","rhino","standard",["bomb_scare"],Seats:[new("she-hulk","she-hulk-aggression-core")]));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);
            s.CurrentPlayer=1;var ally=k.Put(s,"16047",Zone.Hand);foreach(var r in new[]{"01089","01090","01088"})k.Put(s,r,Zone.Hand);
            Check(!e.CanPlay(s,ally,out var why),"She-Hulk cannot play the Groot ally: "+why);
        });
        Test("Groot plays to a result alone and with others; the box's aspect cards with other heroes (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=new List<GameSetup>{Groot(),Groot("klaw","groot-protection"),new("groot","groot-protection","drang","expert",["band_of_badoon"],Seats:[new("she-hulk","she-hulk-aggression-core"),new("wasp","wasp-aggression")]),
                new("groot","groot-protection","collector-escape","standard",["menagerie_medley"])};
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.6-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
            Check(new[]{"16005","16010","16011"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Groot's cards were seen");
        });
    }
}
