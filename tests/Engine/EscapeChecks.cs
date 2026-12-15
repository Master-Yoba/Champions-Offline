using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.3: The Galaxy's Most Wanted scenario #3, Escape the Museum. Rules: RR v1.8 (Hit Points: infinite, Indirect Damage among
// players, Acceleration), the rulebook (infinite hit points) and the printed cards; FFG ruling (Nov 2024) on Library
// Labyrinth and crisis.
static class EscapeChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Escape(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","collector-escape",difficulty,["menagerie_medley"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Escape(difficulty),7,hero);k.ClearHand(s);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        GameState Clear(GameState s)=>Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.MainScheme.CardId,s.MainScheme.CardId,s.MainScheme.Threat,Detail:GameEngine.ByEncounterCard)));
        string? Labyrinth(GameState s)=>s.Zones[Zone.Environments].FirstOrDefault(c=>Code(s,c) is "16085a" or "16085b");

        Test("setup: Library Labyrinth in play, Ship Command set aside and not a module choice; starting threat; Collector +X SCH and ATK by stage",()=>
        {
            var s=Start();
            Check(Labyrinth(s) is {} l&&Code(s,l)=="16085a","Library Labyrinth");
            Check(s.Zones[Zone.SetAside].Count(c=>e.Definition(s,c).SetCode=="ship_command")==7&&!s.Zones[Zone.EncounterDeck].Any(c=>e.Definition(s,c).SetCode=="ship_command"),"Ship Command (7 cards with the Milano) set aside");
            Check(!s.Zones[Zone.Supports].Any(c=>Code(s,c)=="16142"),"The Milano does not begin in play here");
            Check(e.Catalog.ScenarioModules["collector-escape"].All(m=>!m.Contains("ship_command")&&!m.Contains("galactic_artifacts")),"Neither is a module choice");
            Check(s.MainScheme.Threat==7,"The Missing Milano: 7 threat solo");
            Check(e.Value(s,s.Villain.CardId,Stat.Scheme)==2&&e.Value(s,s.Villain.CardId,Stat.Attack)==2,"Collector A1: 1+1 SCH and ATK at stage 1");
            var x=Start(difficulty:"expert");Check(Code(x,x.Villain.CardId)=="16081a"&&e.Value(x,x.Villain.CardId,Stat.Attack)==3,"Expert: Collector B1, 2+1 ATK");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Collector flips instead of being defeated, removing 3 per player threat; A2 has infinite hit points; as the round ends he flips back with his printed hit points",()=>
        {
            var s=Start();s.MainScheme.Threat=10;var hp=s.Villain.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,hp)));
            Check(Code(s,s.Villain.CardId)=="16080b"&&s.Phase!=Phase.GameOver&&s.MainScheme.Threat==7,"Flipped to A2; 3 threat removed; not defeated");
            Check(s.Villain.MaxHealth==GameEngine.InfiniteHitPoints,"Infinite hit points");
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,50)));Check(s.Phase!=Phase.GameOver&&Code(s,s.Villain.CardId)=="16080b","Damage is dealt but cannot defeat him");
            Check(e.Value(s,s.Villain.CardId,Stat.Scheme)==0&&e.Value(s,s.Villain.CardId,Stat.Attack)==0,"A2 prints SCH 0, ATK 0");
            s.Phase=Phase.VillainBoundary;s=e.CompleteRound(s);s=Settle(s);
            Check(Code(s,s.Villain.CardId)=="16080a"&&s.Villain.Health==hp&&s.Villain.MaxHealth==hp,"Flipped back to A1 with his printed hit points");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("the players win by advancing: clearing 1B and 2B advances (the Milano arrives; then Museum Ship, an acceleration token and Ship Command), clearing 3B wins; completing a stage loses",()=>
        {
            var s=Start();s=Clear(s);
            Check(Code(s,s.MainScheme.CardId)=="16083b"&&s.Zones[Zone.Supports].Any(c=>Code(s,c)=="16142"),"Lost in the Museum; the Milano under the first player's control");
            Check(s.MainScheme.Threat==11,"11 threat solo");
            s=Clear(s);
            Check(Code(s,s.MainScheme.CardId)=="16084b"&&Code(s,Labyrinth(s)!)=="16085b"&&s.Counters.GetValueOrDefault("acceleration")==1,"The Great Escape; Museum Ship; 1 acceleration token");
            Check(s.Zones[Zone.EncounterDeck].Count(c=>e.Definition(s,c).SetCode=="ship_command")==6&&!s.Zones[Zone.SetAside].Any(c=>e.Definition(s,c).SetCode=="ship_command"),"The other 6 Ship Command cards shuffled in");
            s=Clear(s);Check(s.Phase==Phase.GameOver&&s.Result=="Victory","No threat on The Great Escape: the players win");
            var l=Start();l=Settle(Run(l,new Effect(EffectKind.AddThreat,l.Villain.CardId,l.MainScheme.CardId,20)));
            Check(l.Phase==Phase.GameOver&&l.Result=="Defeat","Completing The Missing Milano loses");
        });
        Test("Library Labyrinth: a facedown encounter card for 5 threat, once per round per player, even under crisis",()=>
        {
            var s=Start();var l=Labyrinth(s)!;var dealt=s.Zones[Zone.DealtEncounter].Count;
            k.Put(s,"16066",Zone.SideSchemes);s.Cards[s.Zones[Zone.SideSchemes].Last()].Counters["threat"]=4;
            Check(e.CanUseAbility(s,l),"Offered under Blockade's crisis");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:l));s=Settle(s);
            Check(s.MainScheme.Threat==2&&s.Zones[Zone.DealtEncounter].Count==dealt+1,"5 threat removed; an encounter card dealt");
            Check(!e.CanUseAbility(s,l),"Once per round");
            var ae=Start(hero:false);Check(!e.CanUseAbility(ae,Labyrinth(ae)!),"A Hero Action");
        });
        Test("Museum Ship: as the villain phase begins, exhaust the Milano for 2 per player indirect damage or take 3 per player, among the players",()=>
        {
            var s=Start();s=Clear(s);s=Clear(s);var hp=s.Player.Health;
            s=Run(s,new Effect(EffectKind.StartVillainPhase,s.Villain.CardId));
            for(var n=0;n<10&&s.Decision is null;n++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else break;}
            Check(s.Decision is {} d&&d.Options.Any(o=>o.Value=="milano")&&d.Options.Any(o=>o.Value=="three"),"The choice");
            s=Choose(s,"milano");s=k.AllocateIndirect(Fresh(s));Check(s.Player.Health==hp-2,"2 indirect damage");
            var two=e.Create("mp",7,setup:Escape(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));
            for(var i=0;i<4&&two.Phase==Phase.Mulligan;i++)two=k.Apply(two,new(CommandKind.Mulligan,two.Player.Id,CardIds:[]));two=k.Settle(two);
            var ship=Labyrinth(two)!;two.Cards[ship]=two.Cards[ship] with {DefinitionId="16085b"};
            two=Run(two,new Effect(EffectKind.IndirectDamage,ship,Amount:6,Detail:GameEngine.AmongPlayers));
            Check(two.Decision is {IndirectAmount:6} g&&g.Options.Any(o=>o.Value==two.Players[1].IdentityId),"Two players: the other player's identity can take some");
            var she=two.Players[1].Health;
            two=k.Apply(two,new(CommandKind.Choose,two.Player.Id,DecisionId:two.Decision!.Id,ChoiceId:System.Text.Json.JsonSerializer.Serialize(new Dictionary<string,int>{[two.Players[1].IdentityId]=6})));two=k.Settle(two);
            Check(two.Players[1].Health==she-6,"Assigned to She-Hulk, dealt to her");
        });
        Test("I Have You Now! and Impossible Geometry",()=>
        {
            var s=Start(hero:false);var before=s.MainScheme.Threat;Boost(s,"01104");s=Settle(Reveal(s,"16086"));
            Check(!s.Cards[s.Player.IdentityId].Ready&&s.MainScheme.Threat>before,"Alter-ego: exhausted; Collector schemes");
            var h=Start();var hp=h.Player.Health;Boost(h,"01104");h=Settle(Reveal(h,"16086"));Check(h.Player.Health<hp,"Hero: Collector attacks");
            var b=Start();Boost(b,"16086");b=Settle(Run(b,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"scheme")));Check(b.Villain.Status.Tough==1,"Boost: Collector is tough");
            var g=Start();g=Settle(Reveal(g,"16087"));Check(g.Player.Status.Confused==1,"Confused");
            var up=k.Put(g,"01093",Zone.Upgrades);g=Reveal(g,"16087");
            for(var n=0;n<10&&g.Decision is null;n++){if(g.Acknowledgment is not null)g=k.Ack(g);else if(g.Window is {} w)g=Apply(g,new(CommandKind.Interrupt,g.Player.Id,DecisionId:w.Id));else break;}
            g=Choose(g,up);g=Settle(g);Check(g.Cards[up].Zone==Zone.PlayerDiscard,"Already confused: discard a card you control");
        });
        Test("Escape the Museum with two, three and four heroes plays to a result (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            foreach(var count in new[]{0,1,3})foreach(var difficulty in new[]{"standard","expert"})
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var setup=Escape(difficulty,[.. seats.Take(count)]);
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.3-fuzz-failures");
                    Check(result.Passed,$"+{count} {difficulty} seed {seed}: {result.Failure}");
                }
        });
    }
}
