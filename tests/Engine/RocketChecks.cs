using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.7: Rocket Raccoon. Rules: the printed cards; the rulebook FAQ (charge counters without uses stay; Shadow of the Past);
// FFG rulings on "Murdered You!" (excess dealt, not taken: January 2026; with tough: June 2023; each target and sentence:
// June 2022; damage a scheme makes a player deal is not Rocket's: November 2023).
static class RocketChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.7 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Rocket(string scenario="rhino",string deck="rocket-aggression",string? module=null)=>new("rocket",deck,scenario,"standard",[module??(scenario=="rhino"?"bomb_scare":"masters_of_evil")]);
        GameState Start(bool hero=true,string scenario="rhino",string? module=null){var s=k.Start(Rocket(scenario,module:module),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        int Charge(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault("charge");
        void Pay(GameState s,int n){foreach(var r in new[]{"01089","01090","01088"}.Take(n))k.Put(s,r,Zone.Hand);}
        GameState Play(GameState s,string code,string? target=null){var id=k.Put(s,code,Zone.Hand);Pay(s,3);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id).Take(e.Cost(s,id)).ToList()));return s;}
        string Upgrade(ref GameState s,string code){var x=Settle(Play(s,code));s=x;var id=x.Zones[Zone.Upgrades].Last(c=>x.Cards[c].DefinitionId==code);x.Cards[id].Ready=true;return id;}
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:id));
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        bool Offered(GameState s,string value)=>s.Decision?.Options.Any(o=>o.Value==value)==true;

        Test("setup: the printed Rocket Raccoon Aggression starter (40 cards)",()=>
        {
            Check(e.Catalog.Decks["rocket-aggression"].Cards.Values.Sum()==40,"40 cards");
            Check(e.Catalog.Decks.Values.Count(d=>d.Identity=="rocket")==1,"Only the official precon is offered (C10.6b)");
            var s=Start(false);Check(e.Definition(s,s.Player.IdentityId).Name=="Rocket Raccoon"&&s.Player.MaxHealth==9,"Rocket Raccoon, 9 hit points");
        });
        Test("charge counters: his weapons enter play with them and stay in play with none left (no uses keyword)",()=>
        {
            var s=Start();var pistol=Upgrade(ref s,"16038");Check(Charge(s,pistol)==3,"Rocket's Pistol: 3 charge counters");
            s.Cards[pistol].Counters["charge"]=1;var hp=s.Villain.Health;s=Settle(Use(s,pistol));
            Check(s.Villain.Health==hp-2&&s.Zones[Zone.Upgrades].Contains(pistol)&&Charge(s,pistol)==0&&!s.Cards[pistol].Ready,"2 damage; the empty pistol stays, exhausted");
            s.Cards[pistol].Ready=true;Check(!e.CanUseAbility(s,pistol),"No charge counter: no attack");
            var h=Start();var cannon=k.Put(h,"16046",Zone.Upgrades);h.Cards[cannon].Counters["charge"]=1;var m=Minion(h);
            h=Apply(h,new(CommandKind.Attack,h.Player.Id,TargetId:m));h=Apply(h,new(CommandKind.Interrupt,h.Player.Id,SourceId:cannon,DecisionId:h.Window!.Id));h=Settle(h);
            Check(h.Cards[cannon].Zone==Zone.PlayerDiscard,"Hand Cannon has uses: discarded with its last counter");
        });
        Test("Particle Cannon (overkill, ranged), Rocket Launcher (the villain and the chosen player's minions; not an attack)",()=>
        {
            var s=Start();var cannon=Upgrade(ref s,"16036");Check(Charge(s,cannon)==2,"2 charge counters");
            var m=Minion(s);s.Cards[m].Counters.Clear();var hp=s.Villain.Health;var mhp=e.HitPoints(s,m);
            s=Settle(Use(s,cannon),take:m);Check(s.Villain.Health==hp-(4-mhp)&&!s.Zones[Zone.Minions].Contains(m),"4 damage; the excess goes to the villain");
            var r=Start();var shocker=Minion(r);var sandman=Minion(r,"01102");r.Cards[sandman].Status.Tough=0;var rl=Upgrade(ref r,"16037");r.Player.Status.Stunned=1;var vh=r.Villain.Health;
            r=Settle(Use(r,rl));Check(r.Villain.Health==vh-2&&r.Cards[shocker].Damage==2&&r.Cards[sandman].Damage==2&&r.Player.Status.Stunned==1,"2 damage to the villain and each engaged minion; stunned is not spent");
        });
        Test("Battery Pack, Reload and Flora and Fauna's Rocket half keep the weapons charged and ready",()=>
        {
            var s=Start();var pack=Upgrade(ref s,"16034");var pistol=Upgrade(ref s,"16038");s.Cards[pistol].Counters["charge"]=0;
            s=Settle(Use(s,pack));Check(Charge(s,pistol)==1&&Charge(s,pack)==1&&!s.Cards[pack].Ready,"Battery Pack moved a charge counter");
            s.Cards[pistol].Ready=false;s=Settle(Play(s,"16031"));Check(s.Cards[pistol].Ready&&s.Cards[pack].Ready,"Reload readied each Tech upgrade");
            s.Cards[pistol].Ready=false;var f=k.Put(s,"16048",Zone.Hand);Pay(s,1);Check(!e.CanPlay(s,f,out _),"Team-Up: not without Groot in play");
            k.Put(s,"16047",Zone.Allies);s=Settle(Play(s,"16048"),take:pistol);Check(Charge(s,pistol)==3&&s.Cards[pistol].Ready,"With the Groot ally: 2 charge counters and ready");
        });
        Test("\"Murdered You!\": after Rocket deals excess damage, draw 1; dealt not taken, through tough, once per target",()=>
        {
            var s=Start();var m=Minion(s);var deck=s.Zones[Zone.PlayerDeck].Count;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:m));for(var i=0;i<6&&s.Window is {} w;i++)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
            Check(!Offered(s,"draw"),"1 ATK into 3 hit points: no excess");
            var x=Start();var mx=Minion(x);x.Cards[mx].Status.Tough=1;var dx=x.Zones[Zone.Hand].Count;
            x=Settle(Run(x,new Effect(EffectKind.Damage,x.Player.IdentityId,mx,5,Detail:"attack")),take:"draw");
            Check(x.Zones[Zone.Hand].Count==dx+1&&x.Cards[mx].Status.Tough==0&&x.Zones[Zone.Minions].Contains(mx),"Tough took the damage, yet 2 excess was dealt: draw 1 (ruling June 2023)");
            var l=Start();Minion(l);Minion(l,"01102");var rl=Upgrade(ref l,"16037");foreach(var mm in l.Zones[Zone.Minions])l.Cards[mm].Status.Tough=0;foreach(var mm in l.Zones[Zone.Minions])l.Cards[mm].Damage=e.HitPoints(l,mm)-1;
            var dl=l.Zones[Zone.Hand].Count;l=Settle(Use(l,rl),take:"draw");Check(l.Zones[Zone.Hand].Count==dl+2,"Rocket Launcher: excess on two minions, 2 cards");
            var a=Start();var ally=k.Put(a,"16047",Zone.Allies);var ma=Minion(a);var da=a.Zones[Zone.Hand].Count;
            a=Settle(Run(a,new Effect(EffectKind.Damage,ally,ma,9,Detail:"ally-attack")),take:"draw");Check(a.Zones[Zone.Hand].Count==da,"An ally's excess is not Rocket's");
            var v=Start();v.Villain.Health=1;var dv=v.Zones[Zone.Hand].Count;v=Settle(Run(v,new Effect(EffectKind.Damage,v.Player.IdentityId,v.Villain.CardId,3,Detail:"attack")),take:"draw");
            Check(v.Zones[Zone.Hand].Count==dv+1,"Excess on a villain stage counts too (ruling 103)");
        });
        Test("Tinkering discards a Tech upgrade to draw 2, once per round, even when The Collection takes it",()=>
        {
            var s=Start(false);var pistol=k.Put(s,"16038",Zone.Upgrades);var hand=s.Zones[Zone.Hand].Count;
            s=Settle(Use(s,s.Player.IdentityId));Check(s.Cards[pistol].Zone==Zone.PlayerDiscard&&s.Zones[Zone.Hand].Count==hand+2,"Discarded, 2 drawn");
            k.Put(s,"16039",Zone.Upgrades);Check(!e.CanUseAbility(s,s.Player.IdentityId),"Once per round");
            var c=k.Start(Rocket("collector-infiltrate",module:"menagerie_medley"),7,false);k.ClearHand(c);var boots=k.Put(c,"16039",Zone.Upgrades);
            c=Settle(Use(c,c.Player.IdentityId));Check(c.Cards[boots].Zone==Zone.Collection&&c.Zones[Zone.Hand].Count==2,"The Collection took it; still 2 drawn");
        });
        Test("I've Got a Plan, Schadenfreude, Salvage, Cybernetic Skeleton and Thruster Boots",()=>
        {
            var s=Start();var plan=k.Put(s,"16030",Zone.Hand);Pay(s,1);s.MainScheme.Threat=5;var thw=e.ThwartValue(s);
            s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));
            Check(s.Window is {Kind:WindowKind.HeroThwartResolved}&&e.InterruptOptions(s).Contains(plan),"After the basic thwart: I've Got a Plan is offered");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:plan,DecisionId:s.Window!.Id,CardIds:s.Zones[Zone.Hand].Where(c=>c!=plan).Take(1).ToList()));s=Settle(s);
            Check(s.Cards[s.Player.IdentityId].Ready&&e.ThwartValue(s)==thw+1,"Rocket readied, +1 THW this phase");
            var h=Start();h.Player.Health=5;h=Settle(Play(h,"16032"));var m=Minion(h);h=Settle(Run(h,new Effect(EffectKind.Damage,h.Player.IdentityId,m,1,Detail:"attack")));
            Check(h.Player.Health==7,"Schadenfreude: 2 healed after damaging a minion");
            h=Settle(Run(h,new Effect(EffectKind.Damage,h.Player.IdentityId,h.Villain.CardId,1,Detail:"attack")));Check(h.Player.Health==9,"And again for the villain");
            var g=Start();var pistol=k.Put(g,"16038",Zone.PlayerDiscard);var salvage=k.Put(g,"16033",Zone.Hand);var bug=k.Put(g,"16040",Zone.Hand);k.Put(g,"01090",Zone.Hand);
            g=Apply(g,new(CommandKind.InitiatePlay,g.Player.Id,SourceId:bug));g=Apply(g,new(CommandKind.PlayCard,g.Player.Id,SourceId:bug,CardIds:[salvage]));
            g=Settle(g,take:pistol);Check(g.Zones[Zone.PlayerDeck][0]==pistol,"Salvage: Rocket's Pistol on top of the deck");
            var c=Start();var hp=c.Player.MaxHealth;var atk=e.Value(c,c.Player.IdentityId,Stat.Attack);Upgrade(ref c,"16035");
            Check(c.Player.MaxHealth==hp+3&&e.Value(c,c.Player.IdentityId,Stat.Attack)==atk+1,"Cybernetic Skeleton: +3 hit points, +1 ATK");
            var b=Start();var t=e.ThwartValue(b);Upgrade(ref b,"16039");Check(e.ThwartValue(b)==t+1&&e.HasTrait(b,b.Player.IdentityId,"Aerial"),"Thruster Boots: +1 THW, Aerial");
        });
        Test("Crisis on Halfworld and Rocket's nemesis: Blackjack's Bazooka, Planetary Invasion",()=>
        {
            var s=Start();var cheap=k.Put(s,"16039",Zone.Upgrades);var dear=k.Put(s,"16036",Zone.Upgrades);var crisis=k.Put(s,"16053",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),crisis);s=Settle(s,take:"stay");s=Settle(s,take:"discard");
            Check(s.Cards[dear].Zone==Zone.PlayerDiscard&&s.Cards[cheap].Zone==Zone.Upgrades,"The highest cost upgrade is discarded");
            var b=Start();var blackjack=Minion(b,"16055");var bazooka=k.Put(b,"16056",Zone.EncounterDeck);b=Settle(e.RevealEncounter(Fresh(b),bazooka));
            Check(b.Cards[bazooka].AttachedTo==blackjack,"Blackjack's Bazooka attaches to Blackjack O'Hare");
            var mental=Enumerable.Range(0,3).Select(_=>k.Put(b,"01089",Zone.Hand)).ToList();
            b=Use(b,bazooka);b=Apply(b,new(CommandKind.PlayCard,b.Player.Id,SourceId:bazooka,CardIds:mental));b=Settle(b);
            Check(b.Cards[bazooka].Zone!=Zone.Attachments,"3 mental resources discard it");
            var p=Start();k.Top(p,Zone.EncounterDeck,"01104");k.Put(p,"01103",Zone.EncounterDeck);var deck=p.Zones[Zone.EncounterDeck];deck.Remove(deck.Last());deck.Insert(1,p.Cards.Values.Last(c=>c.DefinitionId=="01103").Id);
            var inv=k.Put(p,"16057",Zone.EncounterDeck);p=Settle(e.RevealEncounter(Fresh(p),inv));
            Check(p.Zones[Zone.Minions].Any(c=>p.Cards[c].DefinitionId=="01103"&&p.Cards[c].Status.Tough>0),"Planetary Invasion: Shocker revealed with a tough status card");
        });
        Test("Rocket Raccoon plays to a result alone and with others (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=new List<GameSetup>{Rocket(),Rocket("klaw","rocket-aggression"),new("rocket","rocket-aggression","ronan","expert",["kree_militant"],Seats:[new("groot","groot-protection")]),
                new("groot","groot-protection","nebula","standard",["space_pirates"],Seats:[new("rocket","rocket-aggression"),new("she-hulk","she-hulk-aggression-core")])};
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.7-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
            Check(new[]{"16036","16037","16038"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Rocket's weapons were seen");
        });
    }
}
