using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.4: The Hood pack's other modular sets. Rules: their cards, The Hood insert, RR v1.8, and the FFG rulings recorded in
// docs/rules/rulings.md (unique clash, December 2025; Citywide Crisis; Jetpack; Flamethrower).
static class HoodModularChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        var c=e.Catalog;
        GameSetup Listed(string scenario,string difficulty="standard",string identity="spider-man")=>c.Setups.First(x=>x.Identity==identity&&x.Scenario==scenario&&x.Difficulty==difficulty);
        GameSetup With(string scenario,string module,string identity="spider-man")=>c.WithChoices(Listed(scenario,"standard",identity),[module],[])??throw new Exception("Not offered");
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup=null,bool hero=true){var s=k.Start(setup??With("rhino","sinister_syndicate"),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command cmd)=>k.Apply(Fresh(s),cmd);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        void Deck(GameState s,params string[] codes){foreach(var x in s.Zones[Zone.EncounterDeck].ToArray())Move(s,x,Zone.EncounterDiscard);foreach(var code in codes.Reverse())k.Top(s,Zone.EncounterDeck,code);}
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id]=s.Cards[id] with{AssignedTo=s.Player.Id};s.Cards[id].Damage=0;s.Cards[id].Status=new();return id;}
        string Mine(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id]=s.Cards[id] with{ControllerId=s.Player.Id};s.Cards[id].Ready=true;return id;}
        string Attach(GameState s,string code,string host){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=host;return id;}
        int Dealt(GameState s)=>s.Zones[Zone.DealtEncounter].Count(x=>s.Cards[x].AssignedTo==s.Player.Id);
        GameState Attack(GameState s,string target)=>Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target)));

        Test("catalog: the five sets join every scenario's pool; Wrecking Crew (modular) keeps its client label; The Hood's default is the insert's sets ranked 1–7",()=>
        {
            foreach(var set in new[]{"ransacked_armory","sinister_syndicate","state_of_emergency","streets_of_mayhem","wrecking_crew_modular"})
                Check(c.Setups.Any(x=>x.Scenario=="klaw"&&x.Modules.SequenceEqual([set])),set+" with Klaw");
            Check(c.ClientModuleIds["wrecking_crew_modular"]=="wrecking-crew"&&c.ClientModuleNames["wrecking_crew_modular"]=="Wrecking Crew (modular)","The client's id and label");
            Check(c.ScenarioModules["hood"][0].SequenceEqual(["streets_of_mayhem","brothers_grimm","ransacked_armory","state_of_emergency","beasty_boys","mister_hyde","sinister_syndicate"]),"The Hood's default: ranked 1–7");
            Check(c.ScenarioModules["wrecking-crew"] is [[]],"The Wrecking Crew scenario still takes none (its villains share the set's titles)");
        });
        Test("unique clash: a unique minion revealed while one of its name is in play is discarded and its player dealt a facedown card (FFG ruling, December 2025)",()=>
        {
            var s=Start();var theirs=Minion(s,"01103");var d0=Dealt(s);s=Reveal(s,"24045");
            Check(s.Zones[Zone.Minions].Count(x=>e.Definition(s,x).Name=="Shocker")==1&&s.Zones[Zone.EncounterDiscard].Any(x=>s.Cards[x].DefinitionId=="24045")&&Dealt(s)==d0+1,"Sinister Syndicate's Shocker beside Rhino's: discarded, a facedown card");
            var h=k.Start(With("rhino","crossfire_crew","hawkeye"),7,true);h.MainScheme.Limit=100;Minion(h,"04027");var h0=Dealt(h);h=Reveal(h,"24026");
            Check(h.Zones[Zone.EncounterDiscard].Any(x=>h.Cards[x].DefinitionId=="24026")&&Dealt(h)==h0+1,"Crossfire's Crew's Crossfire beside Hawkeye's nemesis Crossfire");
            var w=k.Start(With("rhino","sinister_syndicate","wasp"),7,true);w.MainScheme.Limit=100;Minion(w,"24043");var nemesis=w.Cards.Values.First(x=>x.DefinitionId=="13028").Id;
            w=Reveal(w,"01190");Check(w.Cards[nemesis].Zone==Zone.EncounterDiscard&&w.Events.Any(x=>x.Kind=="Unique")&&!w.Events.Any(x=>x.Kind=="Surge"),"Shadow of the Past: Wasp's nemesis Beetle discarded beside the Syndicate's, without surge");
        });
        Test("Ransacked Armory: attached to the minion with the most hit points left; the Flamethrower and the Holoshield find one; the Jetpack and the Tech Gauntlets surge without one",()=>
        {
            var s=Start(With("rhino","ransacked_armory"));var big=Minion(s,"24041");var small=Minion(s,"24041");s.Cards[small].Damage=2;
            s=Reveal(s,"24040");var gauntlets=s.Zones[Zone.Attachments].Single(x=>s.Cards[x].DefinitionId=="24040");
            Check(s.Cards[gauntlets].AttachedTo==big&&e.HitPoints(s,big)==6&&e.HasKeyword(s,big,Keyword.Overkill),"Tech Gauntlets: on the healthiest minion, +3 hit points and overkill");
            var n=Start(With("rhino","ransacked_armory"));Deck(n,"01186","24041","01187");n=Reveal(n,"24038");
            var holo=n.Zones[Zone.Attachments].Single(x=>n.Cards[x].DefinitionId=="24038");var guard=n.Cards[holo].AttachedTo!;
            Check(n.Zones[Zone.Minions].Contains(guard)&&e.HitPoints(n,guard)==7&&e.KeywordValue(n,guard,Keyword.Retaliate)==2,"Holoshield: no minion, so it finds one; +4 hit points, retaliate 2");
            var j=Start(With("rhino","ransacked_armory"));j=Reveal(j,"24039");Check(j.Events.Any(x=>x.Kind=="Surge"),"Jetpack without a minion: surge");
            var jp=Start(With("rhino","ransacked_armory"));var m=Minion(jp,"24066");Attach(jp,"24039",m);Deck(jp,"24070","01186");
            jp=Attack(jp,m);Check(jp.Cards[m].Damage==Math.Max(0,e.Value(jp,jp.Player.IdentityId,Stat.Attack)-2),"Jetpack: the damage less the discarded card's 2 boost icons ("+jp.Cards[m].Damage+")");
            var f=Start(With("rhino","ransacked_armory"));var fm=Minion(f,"24066");Attach(f,"24037",fm);var x=e.ActivateEnemy(Fresh(f),fm,attack:true);
            for(var step=0;step<20&&x.Decision is not {IndirectAmount:not null};step++){if(x.Activation?.AwaitingDefender==true)x=Apply(x,new(CommandKind.Defend,x.Player.Id,TargetId:"none",DecisionId:x.Activation.Id));else if(x.Acknowledgment is not null)x=k.Ack(x);else if(x.Window is {} w)x=Apply(x,new(CommandKind.Interrupt,x.Player.Id,DecisionId:w.Id));else break;}
            Check(x.Decision is {IndirectAmount:>0},"Flamethrower: its minion's attack deals indirect damage, which the player assigns");
        });
        Test("Sinister Syndicate: Crime Pays, Beetle, Boomerang, Shocker, Speed Demon, White Rabbit, Sinister Onslaught",()=>
        {
            var cp=Start();Deck(cp,"01186","24046","01187");cp=Reveal(cp,"24042");Check(cp.Zones[Zone.Minions].Any(x=>e.HasTrait(cp,x,"Criminal")),"Crime Pays: a Criminal minion engages you");
            var b=Start();var beetle=Minion(b,"24043");var cheap=Mine(b,"01008",Zone.Upgrades);var dear=Mine(b,"01093",Zone.Upgrades);b=Settle(e.ActivateEnemy(Fresh(b),beetle,attack:true));
            Check(b.Zones[Zone.PlayerDiscard].Contains(cheap)&&b.Zones[Zone.Upgrades].Contains(dear),"Beetle: your lowest-cost upgrade after he damages you");
            var bo=Start();var boom=Minion(bo,"24044");var ally=Mine(bo,"01059",Zone.Allies);bo=Settle(e.ActivateEnemy(Fresh(bo),boom,attack:true));Check(bo.Cards[ally].Damage==1,"Boomerang: 1 damage to each ally you control");
            var sh=Start();var shocker=Minion(sh,"24045");sh=Attack(sh,shocker);Check(sh.Player.Status.Stunned==1,"Shocker: the attacking hero is stunned");
            var sd=Start();var demon=Minion(sd,"24046");var hp=sd.Player.Health;sd=Attack(sd,demon);
            var first=sd.Events.FindIndex(x=>x.Kind=="Activation"&&x.Message=="Speed Demon attacks.");var hit=sd.Events.FindIndex(x=>x.Kind=="Damage"&&x.Message.StartsWith("Speed Demon took"));
            Check(first>=0&&(hit<0||first<hit)&&sd.Player.Health<hp,"Speed Demon attacks the attacker first, then takes the attack");
            var wr=Start();var rabbit=Minion(wr,"24047");k.Put(wr,"01089",Zone.Hand);wr=Settle(e.ActivateEnemy(Fresh(wr),rabbit,attack:true));Check(wr.Zones[Zone.Hand].Count==0,"White Rabbit: a random card discarded from your hand");
            var so=Start();Minion(so,"24046");var t=so.MainScheme.Threat;var so2=Start(hero:false);Minion(so2,"24046");var t2=so2.MainScheme.Threat;so2=Reveal(so2,"24048");
            Check(so2.MainScheme.Threat>t2,"Sinister Onslaught (alter-ego): each Criminal enemy schemes");
        });
        Test("State of Emergency: its side schemes' When Revealed, and Citywide Crisis resolving them again",()=>
        {
            var fh=Start();var low=k.Put(fh,"01089",Zone.Hand);var high=k.Put(fh,"01005",Zone.Hand);fh=Reveal(fh,"24055");Check(fh.Zones[Zone.PlayerDiscard].Contains(high)&&fh.Zones[Zone.Hand].Contains(low),"Feisty Heist: the highest-cost card in hand");
            var dd=Start();var hp=dd.Player.Health;dd=Reveal(dd,"24056");Check(dd.Player.Health==hp-3,"Disaster at the Docks: 3 indirect damage");
            var oi=Start();var cheap=Mine(oi,"01008",Zone.Upgrades);var dear=Mine(oi,"01092",Zone.Supports);oi=Reveal(oi,"24057");Check(oi.Zones[Zone.PlayerDiscard].Contains(cheap)&&oi.Zones[Zone.Supports].Contains(dear),"Offshore Inferno: the lowest-cost card you control");
            var hp2=Start();Deck(hp2,"01186","24041","01187");hp2=Reveal(hp2,"24058");Check(hp2.Zones[Zone.Minions].Any(x=>hp2.Cards[x].DefinitionId=="24041"),"Hot Pursuit: the first minion engages you");
            var cc=Start();cc=Reveal(cc,"24056");var h1=cc.Player.Health;cc=Reveal(cc,"24059");Check(cc.Player.Health==h1-3,"Citywide Crisis: Disaster at the Docks deals 3 indirect damage again");
            var none=Start();var th=none.MainScheme.Threat;none=Reveal(none,"24059");Check(none.MainScheme.Threat==th+2,"No side scheme: 2 threat on each scheme");
        });
        Test("Streets of Mayhem: one Setting at a time; +1 ATK, acceleration and +1 THW, retaliate 1, steady",()=>
        {
            var s=Start(With("rhino","streets_of_mayhem"));var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);var vatk=e.Value(s,s.Villain.CardId,Stat.Attack);s=Reveal(s,"24060");
            Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==atk+1&&e.Value(s,s.Villain.CardId,Stat.Attack)==vatk+1,"Back-Alley Enclave: +1 ATK for every character");
            var acc=e.Acceleration(s);var thw=e.Value(s,s.Player.IdentityId,Stat.Thwart);s=Reveal(s,"24061");
            Check(!s.Zones[Zone.Environments].Any(x=>s.Cards[x].DefinitionId=="24060"),"Secret Lair discards Back-Alley Enclave");
            Check(e.Acceleration(s)==acc+e.EnemyTargets(s).Count&&e.Value(s,s.Player.IdentityId,Stat.Thwart)==thw+1,"Secret Lair: an acceleration icon per enemy; +1 THW for heroes");
            s=Reveal(s,"24062");Check(e.KeywordValue(s,s.Player.IdentityId,Keyword.Retaliate)>=1&&e.KeywordValue(s,s.Villain.CardId,Keyword.Retaliate)>=1,"Sewer Tunnels: retaliate 1 for every character");
            s=Reveal(s,"24063");s=Run(s);s.Player.Status.Stunned=1;s=Run(s);Check(s.Player.Status.Stunned==0&&s.Player.Status.HeldStun==1,"Warehouse District: your hero is steady too");
        });
        Test("Wrecking Crew (modular): Top Talent, Wrecker, Bulldozer, Thunderball, Combined Effort, Magic Muscle",()=>
        {
            var s=Start(With("rhino","wrecking_crew_modular"));var wrecker=Minion(s,"24065");s=Reveal(s,"24064");
            Check(e.KeywordValue(s,s.Villain.CardId,Keyword.Retaliate)>=1&&e.KeywordValue(s,wrecker,Keyword.Retaliate)>=1,"Top Talent: the villain and Elite minions gain retaliate 1");
            var bd=Start(With("rhino","wrecking_crew_modular"));var dozer=Minion(bd,"24066");Check(e.HasKeyword(bd,dozer,Keyword.Overkill),"Bulldozer: overkill");
            var w=Start(With("rhino","wrecking_crew_modular"));var wk=Minion(w,"24065");k.Top(w,Zone.EncounterDeck,"01186");var whp=w.Player.Health;w=Settle(e.ActivateEnemy(Fresh(w),wk,attack:true));
            Check(w.Player.Health==whp-4,"Wrecker: +2 ATK undefended (2+2, a 0-icon boost)");
            var tb=Start(With("rhino","wrecking_crew_modular"));var ball=Minion(tb,"24068");var ally=Mine(tb,"01059",Zone.Allies);tb=Settle(e.ActivateEnemy(Fresh(tb),ball,attack:true));
            Check(tb.Cards[ally].Damage>=1,"Thunderball: 1 damage to each character you control");
            var ce=Start(With("rhino","wrecking_crew_modular"));Minion(ce,"24067");var hp=ce.Player.Health;ce=Reveal(ce,"24069");Check(ce.Player.Health<hp,"Combined Effort: Piledriver activates against you");
            var mm=Start(With("rhino","wrecking_crew_modular"));var pd=Minion(mm,"24067");mm=Reveal(mm,"24070");Check(mm.Cards[pd].Status.Tough==1&&mm.Villain.Status.Tough==1,"Magic Muscle: each Brute enemy (Rhino too) is tough");
        });
        Test("fuzz: The Hood with its default sets and with the new sets, and each new set against other villains",()=>
        {
            var pool=c.ModulePool(c.SupportedScenarios["hood"]);var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=new List<GameSetup>{c.Setups.First(x=>x.Scenario=="hood"&&x.Identity=="hulk"),
                c.WithChoices(Listed("hood","expert","venom"),["ransacked_armory","sinister_syndicate","state_of_emergency","streets_of_mayhem","wrecking_crew_modular","crossfire_crew","beasty_boys"],["standard_ii","expert_ii"])!};
            foreach(var (set,villain) in new[]{("ransacked_armory","klaw"),("sinister_syndicate","rhino"),("state_of_emergency","ultron"),("streets_of_mayhem","zola"),("wrecking_crew_modular","absorbing-man")})setups.Add(With(villain,set,"wasp"));
            foreach(var setup in setups)for(uint seed=1;seed<=6;seed++){var r=fuzzer.Play(setup,seed,coverage);Check(r.Passed,$"{Kit.Name(setup)} seed {seed}: {r.Failure}");}
        });
    }
}
