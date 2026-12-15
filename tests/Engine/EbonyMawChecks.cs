using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.1: The Mad Titan's Shadow scenario #1, Ebony Maw, with Black Order and Armies of Titan. Rules: the rulebook
// (docs/rules/mad-titans-shadow-rules.md: Spell environments and invocation counters, the two clarifications), RR v1.8 and the
// printed cards; FFG rulings on Restrained (an alter-ego has no ATK; any player may use its action), Ebony Maw II (a search
// that empties the deck ends for that player), Black Order Infantry (tough after the overkill damage), Pacification.
static class EbonyMawChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Maw(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","ebony-maw",difficulty,["armies_of_titan","black_order"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Maw(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Two(){var s=e.Create("mp",7,setup:Maw(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));return k.Settle(s);}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        List<string> Spells(GameState s,string player)=>s.Zones[Zone.Environments].Where(c=>s.Cards[c].AssignedTo==player&&e.HasTrait(s,c,"Spell")).ToList();
        int Invocations(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault("invocation");
        // Clear the setup's Spells, then put one Spell with `left` counters in the player acting now's area.
        string Spell(GameState s,string code,int left)
        {
            foreach(var c in s.Zones[Zone.Environments].Where(c=>e.HasTrait(s,c,"Spell")).ToList())Move(s,c,Zone.EncounterDiscard);
            var id=k.Put(s,code,Zone.Environments);s.Cards[id].AssignedTo=s.Player.Id;s.Cards[id].Counters["invocation"]=left;return id;
        }
        GameState MawActivates(GameState s,string detail="attack"){k.Top(s,Zone.EncounterDeck,"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:detail)));}
        string Minion(GameState s,string code){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        // Step (passing windows, no defender) until a decision is pending or the game waits for an action.
        GameState ToDecision(GameState s)
        {
            for(var n=0;n<100&&s.Decision is null;n++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else break;
            }
            return s;
        }

        Test("setup: stage 1B gives each player a Spell in their own play area with its invocation counters (no surge); expert's Ebony Maw II a second",()=>
        {
            var s=Start();var mine=Spells(s,s.Player.Id);
            Check(s.Villain.CardId is not null&&s.Cards[s.Villain.CardId].DefinitionId=="21071"&&mine.Count==1,"Ebony Maw I; one Spell in Spider-Man's area");
            Check(Invocations(s,mine[0])==e.Definition(s,mine[0]).Name switch{"Fireball"=>4,"Manipulation"=>2,_=>3},"It enters with its printed invocation counters");
            Check(s.Zones[Zone.EncounterDiscard].Count==0,"The encounter discard pile is shuffled back");
            var x=Start(difficulty:"expert");Check(x.Cards[x.Villain.CardId].DefinitionId=="21072"&&Spells(x,x.Player.Id).Count==2,"Expert: Ebony Maw II's When Revealed adds a second Spell");
            var two=Two();Check(Spells(two,two.Players[0].Id).Count==1&&Spells(two,two.Players[1].Id).Count==1,"Two players: one Spell each, in their own areas");
        });
        Test("invocation counters: Ebony Maw's activation against you removes one from each of your Spells, not another player's; not when stunned; the last one resolves the Spell",()=>
        {
            var s=Start();var fire=Spell(s,"21076",2);var hp=s.Player.Health;s=MawActivates(s);
            Check(Invocations(s,fire)==1&&s.Zones[Zone.Environments].Contains(fire),"Fireball: 2 → 1");
            s=MawActivates(s);Check(s.Cards[fire].Zone==Zone.EncounterDiscard&&hp-s.Player.Health>=4,"The last counter: Fireball is discarded and deals 4 damage to Spider-Man");
            var st=Start();var f2=Spell(st,"21076",2);st.Villain.Status.Stunned=1;st=MawActivates(st);Check(Invocations(st,f2)==2,"Stunned: no counter removed (rulebook clarification)");
            var sc=Start(false);var f3=Spell(sc,"21076",2);sc=MawActivates(sc,"scheme");Check(Invocations(sc,f3)==1,"A scheme activation removes one too");
            var two=Two();var a=Spell(two,"21078",3);var b=AsPlayer(two,1,()=>{var id=k.Put(two,"21079",Zone.Environments);two.Cards[id].AssignedTo=two.Player.Id;two.Cards[id].Counters["invocation"]=3;return id;});
            two=MawActivates(two);Check(Invocations(two,a)==2&&Invocations(two,b)==3,"Only the Spells of the player activated against");
        });
        Test("the four Spells: Fireball, Manipulation, Pacification, Rubblestorm",()=>
        {
            var m=Start();var man=Spell(m,"21077",1);k.Put(m,"01088",Zone.Hand);m=MawActivates(m);
            Check(m.Cards[man].Zone==Zone.EncounterDiscard&&m.Zones[Zone.Hand].Count==0&&m.Player.Status.Confused>0,"Manipulation: a random discard, confused");
            var p=Start();var pac=Spell(p,"21078",1);var up=k.Put(p,"01008",Zone.Upgrades);p.Cards[up].Ready=true;p=MawActivates(p);
            Check(p.Cards[pac].Zone==Zone.EncounterDiscard&&!p.Cards[up].Ready&&p.Player.Status.Stunned>0,"Pacification: upgrades exhausted, stunned");
            var r=Start();var rub=Spell(r,"21079",1);var ally=k.Put(r,"01083",Zone.Allies);r=MawActivates(r);
            Check(r.Cards[rub].Zone==Zone.EncounterDiscard&&(r.Cards[ally].Damage==2||r.Cards[ally].Zone!=Zone.Allies),"Rubblestorm: 2 damage to each character (the ally)");
            var v=Start();Spell(v,"21076",4);var revealed=k.Put(v,"21077",Zone.EncounterDeck);v=Settle(e.RevealEncounter(Fresh(v),revealed));
            Check(v.Zones[Zone.Environments].Contains(revealed)&&v.Cards[revealed].AssignedTo==v.Player.Id&&v.Events.Count(x=>x.Message.StartsWith("Revealed "))>=2,"A Spell revealed from the encounter deck enters the revealer's area, and surges (another card is revealed)");
        });
        Test("encounter cards: Agent of Thanos, Channeling Trance, Abjuration, Restrained, Reactor Overload; The Power Stone",()=>
        {
            var a=Start();Spell(a,"21076",4);var hp=a.Player.Health;a=Reveal(a,"21080");Check(hp-a.Player.Health==1,"Agent of Thanos (hero): 1 damage per Spell");
            var ae=Start(false);Spell(ae,"21076",4);var th=ae.MainScheme.Threat;ae=Reveal(ae,"21080");Check(ae.MainScheme.Threat==th+1,"Agent of Thanos (alter-ego): 1 threat per Spell");
            var c=Start();var sp=Spell(c,"21076",3);c=Reveal(c,"21081");Check(Invocations(c,sp)==2&&Spells(c,c.Player.Id).Count==1,"Channeling Trance: one counter removed");
            var c2=Start();foreach(var x in c2.Zones[Zone.Environments].Where(x=>e.HasTrait(c2,x,"Spell")).ToList())Move(c2,x,Zone.EncounterDiscard);c2=Reveal(c2,"21081");
            Check(Spells(c2,c2.Player.Id).Count==1,"With no Spell: one is found and put into play");
            var b=Start();var abj=k.Put(b,"21082",Zone.EncounterDeck);b=Settle(e.RevealEncounter(Fresh(b),abj));var vh=b.Villain.Health;
            b=Settle(Apply(b,new(CommandKind.Attack,b.Player.Id,TargetId:b.Villain.CardId)));
            Check(b.Villain.Health==vh&&b.Cards[abj].Zone==Zone.EncounterDiscard,"Abjuration prevents Spider-Man's 2-damage attack, then is discarded");
            var r=Start();var ally=k.Put(r,"01083",Zone.Allies);r.Cards[ally].Ready=true;var res=k.Put(r,"21083",Zone.EncounterDeck);r=e.RevealEncounter(Fresh(r),res);
            r=Settle(r);var host=r.Cards[res].AttachedTo!;Check(e.Value(r,host,Stat.Attack)>=e.Value(r,host==ally?r.Player.IdentityId:ally,Stat.Attack)&&!r.Cards[host].Ready,"Restrained: on the highest ATK, exhausted");
            Check(!CanReady(r,host),"It cannot ready");
            var r2=Start(false);var res2=k.Put(r2,"21083",Zone.EncounterDeck);r2=Settle(e.RevealEncounter(Fresh(r2),res2));Check(r2.Cards[res2].Zone==Zone.EncounterDiscard,"Alone in alter-ego: no target (an alter-ego has no ATK)");
            var o=Two();var ro=k.Put(o,"21084",Zone.EncounterDeck);o=e.RevealEncounter(Fresh(o),ro);
            o=k.Choose(Fresh(ToDecision(o)),"threat");o=k.Choose(Fresh(ToDecision(o)),"damage");o=Settle(o);
            Check(o.Cards[ro].Counters.GetValueOrDefault("threat")>=e.Definition(o,ro).BaseThreat+2,"Reactor Overload: one player places 2 threat, the other takes 2 damage");
            var ps=Start();ps.MainScheme.Limit=1;foreach(var x in ps.Zones[Zone.Environments].Where(x=>e.HasTrait(ps,x,"Spell")).ToList())Move(ps,x,Zone.EncounterDiscard);
            ps=Settle(Run(ps,new Effect(EffectKind.AddThreat,ps.Villain.CardId,ps.MainScheme.CardId,5)));
            Check(ps.Cards[ps.MainScheme.CardId].DefinitionId=="21075b"&&Spells(ps,ps.Player.Id).Count==1,"Stage 2A: a Spell again; stage 2B is in play");
        });
        Test("Black Order and Armies of Titan: Black Dwarf, Supergiant, The Black Order, Blood to Spare, Black Order Infantry, Outrider, Landing Craft",()=>
        {
            var s=Start();var dwarf=Minion(s,"21085");Check(e.HasKeyword(s,dwarf,Keyword.Overkill),"Black Dwarf's attacks gain overkill");
            var g=Start();var giant=k.Put(g,"21086",Zone.EncounterDeck);var ghp=g.Player.Health;g=e.RevealEncounter(Fresh(g),giant);g=Settle(g);Check(g.Player.Status.Stunned==1&&g.Player.Health==ghp-2,"Supergiant: quickstrike (2, undefended), and a character it damages is stunned");
            var bo=Start();var side=k.Put(bo,"21087",Zone.SideSchemes);bo.Cards[side].Counters["threat"]=2;Check(e.SchemeTargets(bo,bo.Player.IdentityId).Contains(side),"The Black Order: removable with no Black Order minion");
            Minion(bo,"21090");Check(!e.SchemeTargets(bo,bo.Player.IdentityId).Contains(side),"Not while a Black Order minion is in play");
            var bl=Two();var blood=k.Put(bl,"21088",Zone.EncounterDeck);foreach(var m in bl.Zones[Zone.Minions].ToList())Move(bl,m,Zone.EncounterDiscard);bl=Settle(e.RevealEncounter(Fresh(bl),blood));
            Check(bl.Players.All(p=>bl.Zones[Zone.Minions].Any(m=>GameEngine.EngagedPlayer(bl,m)==p&&e.HasTrait(bl,m,"Black Order"))),"Blood to Spare: each player not engaged with a minion gets a Black Order minion");
            var i=Start();var inf=Minion(i,"21089");i.Cards[inf].Damage=3;i=Settle(Apply(i,new(CommandKind.Attack,i.Player.Id,TargetId:inf)));Check(i.Villain.Status.Tough>0,"Black Order Infantry defeated: the villain is tough");
            var o=Start();k.Put(o,"01088",Zone.Hand);var rider=k.Put(o,"21090",Zone.EncounterDeck);o=Settle(e.RevealEncounter(Fresh(o),rider));Check(o.Zones[Zone.Hand].Count==0,"Outrider: a random discard");
            var l=Start();var craft=k.Put(l,"21091",Zone.SideSchemes);l.Cards[craft].Counters["threat"]=1;var minions=l.Zones[Zone.Minions].Count;
            l=Settle(Apply(l,new(CommandKind.Thwart,l.Player.Id,TargetId:craft)));Check(l.Cards[craft].Zone!=Zone.SideSchemes&&l.Zones[Zone.Minions].Count==minions+1,"Landing Craft defeated: a minion engages the player who defeated it");
        });
        Test("Ebony Maw and the new modular sets play to a result: solo, expert, multi-handed, and the sets with an earlier villain (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Maw(),Maw("expert"),Maw(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")),new GameSetup("hulk","hulk-aggression","rhino","standard",["black_order"]),new GameSetup("iron-man","iron-man-aggression-core","klaw","expert",["armies_of_titan"])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.1-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");}
            Check(new[]{"21071","21076","21085"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Ebony Maw, a Spell and Black Dwarf were seen");
        });
    }
}
