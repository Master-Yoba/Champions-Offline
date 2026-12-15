using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.2: the Master of Time and Anachronauts modular sets and the Villainous keyword. Rules: RR v1.8 Villainous and Attack
// (Enemy Activation), The Once and Future Kang insert; FFG rulings 65 and 270 (Fear of Kang, Kang (Master of Time)) and of
// Feb 2026 (a boost giving "the villain" another boost card does nothing while a minion activates).
static class MasterOfTimeChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(string villain="rhino",string module="mot",bool hero=true){var s=k.Start(new("spider-man","spider-man-justice-core",villain,"standard",[module]),7,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.Resolving);return Settle(Run(s,new Effect(EffectKind.WhenRevealed,id)));}
        // A minion attacks you undefended with the given cards on top of the encounter deck.
        GameState Attack(GameState s,string minion,params string[] top)
        {foreach(var code in top.Reverse())k.Top(s,Zone.EncounterDeck,code);return Settle(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")));}
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id].Status=new();return id;}

        Test("Villainous: a minion with villainous is given a boost card when it activates (attack and scheme); a minion without it is not",()=>
        {
            var s=Start();var kang=Minion(s,"11047");var hp=s.Player.Health;var boost=e.Catalog.Definitions["01111"].Boost;
            s=Attack(s,kang,"01111");
            Check(boost==2&&hp-s.Player.Health==1+boost&&s.Zones[Zone.EncounterDiscard].Any(c=>Code(s,c)=="01111"),$"Kang (Master of Time) attack: 1 + {boost} boost icon(s); took {hp-s.Player.Health}");
            Check(s.Zones[Zone.Boost].Count==0,"The boost card is discarded after the activation");
            var t=Start(hero:false);var kt=Minion(t,"11047");var threat=t.MainScheme.Threat;k.Top(t,Zone.EncounterDeck,"01111");
            t=Settle(Run(t,new Effect(EffectKind.Activate,kt,Detail:"scheme")));
            Check(t.MainScheme.Threat==threat+1+boost,$"Kang (Master of Time) schemes for 1 + {boost}: {t.MainScheme.Threat-threat}");
            var p=Start();var soldier=Minion(p,"11048");hp=p.Player.Health;
            p=Attack(p,soldier,"01111");
            Check(hp-p.Player.Health==2&&p.Cards.Values.Single(c=>c.DefinitionId=="01111").Zone==Zone.EncounterDeck,"Time-Displaced Soldier (no villainous): 2 damage, no boost card");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Villainous boosts: Anachronauts give this enemy more boost cards; Deathunt 9000's boost makes it tough; a boost giving the villain another boost card does nothing for a minion (ruling Feb 2026)",()=>
        {
            var s=Start("rhino","anachronauts");var deathunt=Minion(s,"11041");var hp=s.Player.Health;var boost=e.Catalog.Definitions["01111"].Boost;
            s=Attack(s,deathunt,"11043","01111","01111","01111");
            // Terminatrix (0 icons) gives 2 more boost cards; each 01104 adds its icons.
            Check(hp-s.Player.Health==1+2*boost,$"Terminatrix as a boost: 2 more boost cards ({hp-s.Player.Health} damage)");
            var d=Start("rhino","anachronauts");var dh=Minion(d,"11047");hp=d.Player.Health;
            d=Attack(d,dh,"11041","01111");
            Check(d.Cards[dh].Status.Tough==1&&hp-d.Player.Health==1+boost,"Deathunt 9000 as a boost: the minion is tough and gets another boost card");
            var x=Start("red-skull","mot");var kx=Minion(x,"11047");hp=x.Player.Health;
            x=Attack(x,kx,"04131","01111");
            Check(x.Villain.Status.Tough==1&&hp-x.Player.Health==1&&x.Cards.Values.Single(c=>c.DefinitionId=="01111").Zone==Zone.EncounterDeck,$"Hydra Exo-Soldier on a minion: the villain is tough, no other boost card ({hp-x.Player.Health} damage)");
        });
        Test("Master of Time: Kang (Master of Time) gets +1 ATK and SCH per obligation; Fear of Kang stops your identity, not allies, attacking Kang and leaves by discarding a random card; Ancient Grudge activates him or brings him in",()=>
        {
            var s=Start("kang");var kang=Minion(s,"11047");var atk=e.Value(s,kang,Stat.Attack);var sch=e.Value(s,kang,Stat.Scheme);
            k.Put(s,"11018",Zone.Supports);
            Check(e.Value(s,kang,Stat.Attack)==atk+1&&e.Value(s,kang,Stat.Scheme)==sch+1,"+1 ATK and +1 SCH for an obligation");
            Check(e.HasKeyword(s,kang,Keyword.Villainous)&&e.HasKeyword(s,kang,Keyword.Toughness),"Toughness and villainous");
            var f=Start("kang");var fk=Minion(f,"11047");f=Reveal(f,"11049");var fear=f.Zones[Zone.Supports].Single(c=>Code(f,c)=="11049");
            Check(!e.EnemyTargets(f,true).Contains(f.Villain.CardId)&&!e.EnemyTargets(f,true).Contains(fk),"Your identity cannot attack Kang or Kang (Master of Time)");
            Check(e.EnemyTargets(f,true,byAlly:true).Contains(f.Villain.CardId),"An ally can (ruling 65)");
            var rhino=Start("rhino");rhino=Reveal(rhino,"11049");Check(e.EnemyTargets(rhino,true).Contains(rhino.Villain.CardId),"Rhino is not Kang");
            f.Player.Form=Form.AlterEgo;Check(!e.CanUseAbility(f,fear),"No card in hand: no Alter-Ego Action");
            var card=k.Put(f,"01087",Zone.Hand);Check(e.CanUseAbility(f,fear),"Alter-Ego Action with a card in hand");
            f=Settle(k.Apply(Fresh(f),new(CommandKind.UseAbility,f.Player.Id,fear)));
            Check(f.Cards[fear].Zone==Zone.EncounterDiscard&&f.Cards[card].Zone==Zone.PlayerDiscard,"A random card discarded; Fear of Kang discarded");
            var g=Start();var hp=g.Player.Health;var deck=g.Zones[Zone.EncounterDeck].Count;
            g=Reveal(g,"11051");var gk=g.Zones[Zone.Minions].SingleOrDefault(c=>Code(g,c)=="11047");
            Check(gk is not null&&hp==g.Player.Health,"Ancient Grudge: Kang (Master of Time) searched out and engaged with you, no attack");
            hp=g.Player.Health;g.Cards[gk!].Status=new();g=Reveal(g,"11051");
            Check(g.Player.Health<hp,"Ancient Grudge with him in play: he attacks you");
            var t=Start(hero:false);var tk=Minion(t,"11047");var threat=t.MainScheme.Threat;t=Reveal(t,"11051");
            Check(t.MainScheme.Threat>threat,"In alter-ego form he schemes");
        });
        Test("Master of Time: Time-Displaced Soldier's boost deals you an encounter card; Light of Centuries Sphere brings a minion when defeated",()=>
        {
            var s=Start();var kang=Minion(s,"11047");var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=Attack(s,kang,"11048","01111");
            Check(s.Zones[Zone.DealtEncounter].Count==dealt+1||s.Events.Any(x=>x.Message.Contains("Time-Displaced Soldier: you are dealt")),"Time-Displaced Soldier's boost dealt you an encounter card");
            var r=Start();var sphere=k.Put(r,"11050",Zone.SideSchemes);r.Cards[sphere].Counters["threat"]=1;k.Top(r,Zone.EncounterDeck,"11048");var minions=r.Zones[Zone.Minions].Count;
            r=Settle(Run(r,new Effect(EffectKind.RemoveThreat,r.Player.IdentityId,sphere,1)));
            Check(r.Zones[Zone.Minions].Count==minions+1,"Light of Centuries Sphere: a minion engaged with you");
        });
        Test("Anachronauts: Apocryphus discards an ally or support and its boost exhausts; Wildrun discards at random; Sir Raston guards and retaliates; Terminatrix quickstrikes and pierces; Kang's Chosen reveals a Temporal minion; The Anachronauts shuffles the Temporal cards back",()=>
        {
            var s=Start("rhino","anachronauts");var support=k.Put(s,"01092",Zone.Supports);s=Reveal(s,"11040");
            Check(s.Cards[support].Zone==Zone.PlayerDiscard&&s.Zones[Zone.Minions].Any(c=>Code(s,c)=="11040"),$"Apocryphus: your support discarded; {string.Join(" / ",s.Events.TakeLast(10).Select(x=>x.Kind+":"+x.Message))}");
            var b=Start("rhino","anachronauts");var kang=Minion(b,"11047");b=Attack(b,kang,"11040","01111");
            Check(!b.Cards[b.Player.IdentityId].Ready,"Apocryphus as a boost: your hero is exhausted");
            var w=Start("rhino","anachronauts");var c1=k.Put(w,"01087",Zone.Hand);w=Reveal(w,"11044");Check(w.Cards[c1].Zone==Zone.PlayerDiscard,"Wildrun: a random card discarded");
            var r=Start("rhino","anachronauts");var raston=Minion(r,"11042");
            Check(e.HasKeyword(r,raston,Keyword.Guard)&&e.KeywordValue(r,raston,Keyword.Retaliate)==1&&!e.EnemyTargets(r,true).Contains(r.Villain.CardId),"Sir Raston: guard and retaliate 1");
            var t=Start("rhino","anachronauts");var term=Minion(t,"11043");Check(e.HasKeyword(t,term,Keyword.Quickstrike)&&e.HasKeyword(t,term,Keyword.Piercing),"Terminatrix: quickstrike and piercing");
            var c=Start("rhino","anachronauts");k.Top(c,Zone.EncounterDeck,"11042");var threat=c.MainScheme.Threat;c=Reveal(c,"11046");
            Check(c.Zones[Zone.Minions].Any(x=>Code(c,x)=="11042")&&c.MainScheme.Threat==threat+1,"Kang's Chosen: incite 1, Sir Raston revealed");
            var a=Start("rhino","anachronauts");var side=k.Put(a,"11045",Zone.SideSchemes);a.Cards[side].Counters["threat"]=1;
            var temporal=k.Put(a,"11043",Zone.EncounterDiscard);var other=k.Put(a,"01111",Zone.EncounterDiscard);
            a=Settle(Run(a,new Effect(EffectKind.RemoveThreat,a.Player.IdentityId,side,1)));
            Check(a.Cards[temporal].Zone==Zone.EncounterDeck&&a.Cards[other].Zone==Zone.EncounterDiscard,"The Anachronauts: Temporal cards back in the encounter deck, others stay");
        });
        Test("Master of Time and Anachronauts play to a result with Kang and other villains (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{new GameSetup("spider-man","spider-man-justice-core","kang","standard",["mot"]),new GameSetup("hulk","hulk-aggression","kang","expert",["anachronauts"]),
                new GameSetup("spider-man","spider-man-justice-core","rhino","standard",["mot"]),new GameSetup("captain-marvel","captain-marvel-leadership-core","ultron","standard",["anachronauts"]),
                new GameSetup("hulk","hulk-aggression","red-skull","standard",["anachronauts","mot"])})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.2-fuzz-failures");
                    Check(result.Passed,$"{setup.Scenario} {string.Join("+",setup.Modules)} seed {seed}: {result.Failure}");
                }
        });
    }
}
