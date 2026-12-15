using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.4: The Mad Titan's Shadow scenario #4, Hela, with Legions of Hel and Frost Giants. Rules: the rulebook
// (docs/rules/mad-titans-shadow-rules.md: infinite hit points, Journey through Hel), RR v1.8 and the printed cards; FFG rulings
// on Garm and Odin following the first player (47), Odin on the main scheme (not friendly, no attachments), Hela's stage
// numbers.
static class HelaChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Hela(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","hela",difficulty,["legions_of_hel","frost_giants"],Seats:seats.Length>0?[.. seats]:null);
        // Solo, after the mulligan and the deferred reveals (Gnipahellir, Garm).
        GameState Start(bool hero=true,string difficulty="standard")
        {
            var s=e.Create("kit",7,setup:Hela(difficulty));s=k.Settle(k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[])));
            if(hero){s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id));if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));}
            k.ClearHand(s);s.MainScheme.Limit=100;return s;
        }
        GameState Two(){var s=e.Create("mp",7,setup:Hela(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);s.MainScheme.Limit=100;return s;}
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        string Card(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code).Id;
        string? InZone(GameState s,string code,Zone zone)=>s.Zones[zone].FirstOrDefault(c=>Code(s,c)==code);
        GameState EncounterDamage(GameState s,string target,int amount)=>Settle(Run(s,new Effect(EffectKind.Damage,k.Put(s,"01104",Zone.Removed),target,amount,Detail:"damage")));
        // Defeat a minion with encounter damage, then a side scheme by thwarting it down from 1 threat.
        GameState Kill(GameState s,string minion){s.Cards[minion].Status.Tough=0;return EncounterDamage(s,minion,99);}
        GameState Thwart(GameState s,string scheme){s.Cards[scheme].Counters["threat"]=1;return Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,1)));}
        GameState HelaActivates(GameState s,string detail="attack",string boost="01104"){k.Top(s,Zone.EncounterDeck,boost);return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:detail)));}

        Test("setup: Hela A1; Odin a Captive on Odin's Torment; Gnipahellir and Garm revealed after the mulligan; the rest of the path set aside; expert Hela B1",()=>
        {
            var s=Start();var odin=Card(s,"21139a");
            Check(Code(s,s.Villain.CardId)=="21136a"&&s.Villain.MaxHealth==8,"Hela A1 (Mystic), 8 hit points solo");
            Check(s.Cards[odin].Zone==Zone.Attachments&&s.Cards[odin].AttachedTo==s.MainScheme.CardId,"Odin attached to the main scheme");
            Check(InZone(s,"21140",Zone.SideSchemes) is {} g&&s.Cards[g].Counters.GetValueOrDefault("threat")==3,"Gnipahellir: 2 threat and hinder 1");
            Check(InZone(s,"21143",Zone.Minions) is {} garm&&s.Cards[garm].AssignedTo==s.Player.Id,"Garm engaged");
            Check(new[]{"21141","21142","21144","21145"}.All(c=>s.Zones[Zone.SetAside].Count(x=>Code(s,x)==c)==1&&!s.Zones[Zone.EncounterDeck].Any(x=>Code(s,x)==c)),"Gjallerbru, Skurge, Hall of Nastrond and Nidhogg set aside, not in the deck");
            var x=Start(difficulty:"expert");Check(Code(x,x.Villain.CardId)=="21137a"&&x.Villain.MaxHealth==9,"Expert: Hela B1, 9 hit points solo");
            var two=Two();var garm2=InZone(two,"21143",Zone.Minions)!;
            Check(two.Cards[garm2].AssignedTo==two.Players[two.FirstPlayer].Id&&two.Cards[InZone(two,"21140",Zone.SideSchemes)!].Counters.GetValueOrDefault("threat")==4,"Two players: Garm engages the first player; hinder 1 per player");
        });
        Test("Hela flips: with Odin captive, defeating Mystic Hela discards her attachments and flips her to Wounded (infinite hit points, statuses kept); a defeated side scheme flips her back with her hit points reset",()=>
        {
            var s=Start();var hela=s.Villain.CardId;var sword=k.Put(s,"21146",Zone.Attachments);s.Cards[sword].AttachedTo=hela;s.Villain.Status.Confused=1;
            s=EncounterDamage(s,hela,99);
            Check(Code(s,s.Villain.CardId)=="21136b"&&s.Villain.MaxHealth==GameEngine.InfiniteHitPoints&&s.Phase!=Phase.GameOver,"Wounded side, infinite hit points, the game goes on");
            Check(s.Cards[sword].Zone==Zone.EncounterDiscard&&s.Villain.Status.Confused==1,"Nightsword discarded; the confused card stays");
            s=EncounterDamage(s,s.Villain.CardId,30);Check(Code(s,s.Villain.CardId)=="21136b"&&s.Phase!=Phase.GameOver,"Wounded Hela cannot be defeated");
            var legions=k.Put(s,"21155",Zone.SideSchemes);s=Thwart(s,legions);
            Check(Code(s,s.Villain.CardId)=="21136a"&&s.Villain.Health==8&&s.Villain.MaxHealth==8,"A side scheme defeated: Mystic again, 8 hit points");
        });
        Test("the path to Odin: guardians block threat removal; each defeated scheme reveals the next pair and deals the other players a card; Hall of Nastrond frees Odin; Hela grows with the victory display; defeated without Odin captive, the players win",()=>
        {
            var s=Two();var p0=s.Players[0].Id;var gnip=InZone(s,"21140",Zone.SideSchemes)!;var garm=InZone(s,"21143",Zone.Minions)!;
            Check(!e.SchemeTargets(s,s.Player.IdentityId).Contains(gnip),"Garm in play: Gnipahellir is no target for threat removal");
            var atk=e.Value(s,s.Villain.CardId,Stat.Attack);var hp=s.Villain.MaxHealth;int Dealt(GameState x,int p)=>x.Zones[Zone.DealtEncounter].Count(c=>x.Cards[c].AssignedTo==x.Players[p].Id);var dealt=Dealt(s,1);var own=Dealt(s,0);
            s=Kill(s,garm);Check(s.Cards[garm].Zone==Zone.VictoryDisplay,"Garm: victory display");
            s=Thwart(s,gnip);
            Check(s.Cards[gnip].Zone==Zone.VictoryDisplay&&InZone(s,"21142",Zone.SideSchemes) is not null&&InZone(s,"21144",Zone.Minions) is {} skurge&&s.Cards[skurge].AssignedTo==s.Players[s.FirstPlayer].Id,"Gnipahellir defeated: Gjallerbru and Skurge (engaged with the first player) revealed");
            Check(Dealt(s,1)==dealt+1&&Dealt(s,0)==own,"The other player is dealt an encounter card, the first player none");
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+1&&s.Villain.MaxHealth==hp+2*2,"Hela: +1 ATK and +2 per player hit points for the scheme in the victory display");
            s=Kill(s,InZone(s,"21144",Zone.Minions)!);s=Thwart(s,InZone(s,"21142",Zone.SideSchemes)!);
            Check(InZone(s,"21141",Zone.SideSchemes) is not null&&InZone(s,"21145",Zone.Minions) is not null,"Gjallerbru defeated: Hall of Nastrond and Nidhogg");
            s=Kill(s,InZone(s,"21145",Zone.Minions)!);var hall=InZone(s,"21141",Zone.SideSchemes)!;s=Thwart(s,hall);
            var odin=Card(s,"21139a");
            Check(s.Cards[odin].Zone==Zone.Allies&&s.Cards[odin].ControllerId==s.Players[s.FirstPlayer].Id,"Hall of Nastrond defeated: the first player controls Odin");
            s=EncounterDamage(s,s.Villain.CardId,99);
            Check(s.Phase==Phase.GameOver&&s.Result=="Victory","Hela defeated with Odin freed: the players win");
        });
        Test("Odin: not attached by encounter cards, following the first player; his leaving play loses; Garm follows the first player too",()=>
        {
            var s=Start();var odin=Card(s,"21139a");var restrained=k.Put(s,"21083",Zone.EncounterDeck);
            s=Settle(e.RevealEncounter(Fresh(s),restrained));Check(s.Cards[restrained].AttachedTo!=odin,"Restrained does not attach to the captive Odin");
            var t=Two();var o2=Card(t,"21139a");t.Cards[o2].AttachedTo=null;AsPlayer(t,0,()=>Move(t,o2,Zone.Allies));t.Cards[o2]=t.Cards[o2] with {ControllerId=t.Players[0].Id};
            var r=k.Put(t,"21083",Zone.EncounterDeck);t=Settle(e.RevealEncounter(Fresh(t),r));Check(t.Cards[r].AttachedTo!=o2,"Nor to Odin in play (his ATK 3 is the highest)");
            for(var n=0;n<12&&t.FirstPlayer==0&&t.Phase!=Phase.GameOver;n++)t=Settle(t.Phase==Phase.Player?k.EndTurn(Fresh(t)):t.Phase==Phase.Discard?k.Apply(Fresh(t),new(CommandKind.ConfirmDiscard,t.Player.Id)):t);
            Check(t.Phase==Phase.Player&&t.FirstPlayer==1&&t.Cards[o2].ControllerId==t.Players[1].Id,"Odin follows the first player token to She-Hulk");
            Check(InZone(t,"21143",Zone.Minions) is {} garm&&t.Cards[garm].AssignedTo==t.Players[1].Id,"Garm engages the new first player");
            var l=Start();var lo=Card(l,"21139a");l.Cards[lo].AttachedTo=null;Move(l,lo,Zone.Allies);l.Cards[lo]=l.Cards[lo] with {ControllerId=l.Player.Id};
            Check(l.Zones[Zone.Allies].Contains(lo),"Odin in play");
            l=Settle(Run(l,new Effect(EffectKind.Discard,k.Put(l,"01104",Zone.Removed),lo)));
            Check(l.Phase==Phase.GameOver&&l.Result=="Defeat","Odin leaving play loses the game");
        });
        Test("Hela's attachments and treacheries",()=>
        {
            var n=Start();var hela=n.Villain.CardId;n=HelaActivates(n,boost:"21146");Check(InZone(n,"21146",Zone.Attachments) is {} sw&&n.Cards[sw].AttachedTo==hela&&e.KeywordValue(n,hela,Keyword.Piercing)>0,"Nightsword's boost attaches it: piercing");
            var c=Start(false);var crown=k.Put(c,"21147",Zone.Attachments);c.Cards[crown].AttachedTo=c.Villain.CardId;var boosts=c.Zones[Zone.Boost].Count(b=>c.Cards[b].AttachedTo==c.Villain.CardId);
            c=HelaActivates(c,"scheme");Check(c.Zones[Zone.Boost].Count(b=>c.Cards[b].AttachedTo==c.Villain.CardId)==boosts+1,"Hela's Crown: a facedown boost card after she schemes");
            var cl=Start();var cloak=k.Put(cl,"21148",Zone.Attachments);cl.Cards[cloak].AttachedTo=cl.Villain.CardId;Check(e.KeywordValue(cl,cl.Villain.CardId,Keyword.Stalwart)>0||e.HasKeyword(cl,cl.Villain.CardId,Keyword.Stalwart),"Hela's Cloak: stalwart");
            var d=Start();Move(d,InZone(d,"21140",Zone.SideSchemes)!,Zone.VictoryDisplay);var th=d.MainScheme.Threat;d=Reveal(d,"21149");Check(d.MainScheme.Threat==th+2,"Hela's Domain: 1 threat and 1 per victory display side scheme");
            var q=Start(false);var gnip=InZone(q,"21140",Zone.SideSchemes)!;var gt=q.Cards[gnip].Counters["threat"];q=Reveal(q,"21150");Check(q.Cards[gnip].Counters["threat"]==gt+1,"The Queen of Hel: 1 threat on each side scheme (after Hela schemes)");
            var w=Start();Move(w,InZone(w,"21140",Zone.SideSchemes)!,Zone.VictoryDisplay);var hp=w.Player.Health;w=Reveal(w,"21151");Check(hp-w.Player.Health==2,"The Wastes of Niffleheim: 2 indirect damage with one scheme in the victory display");
        });
        Test("Legions of Hel: Draugr, Fallen Warrior (an ally from your deck as an Undead minion), No Place for the Living, Legions of Hel",()=>
        {
            var d=Start();var hp=d.Player.Health;d=Reveal(d,"21152","damage");Check(hp-d.Player.Health==1,"Draugr: 1 damage chosen");
            var f=Start();foreach(var c in new[]{"01083","01087","01088"})k.Top(f,Zone.PlayerDeck,c);var ally=f.Zones[Zone.PlayerDeck][2];var fw=k.Put(f,"21153",Zone.EncounterDeck);f=Settle(e.RevealEncounter(Fresh(f),fw));
            Check(f.Zones[Zone.Minions].Contains(ally)&&f.Cards[ally].AssignedTo==f.Player.Id&&f.Cards[fw].AttachedTo==ally,"Mockingbird rises as a minion engaged with Spider-Man, Fallen Warrior attached");
            Check(e.Definition(f,ally).Type=="minion"&&e.HasTrait(f,ally,"Undead")&&e.Value(f,ally,Stat.Scheme)==1&&f.Zones[Zone.PlayerDiscard].Count==2,"An Undead minion with SCH = her printed THW; the two cards above her discarded");
            f=Kill(f,ally);Check(f.Cards[ally].Zone==Zone.PlayerDiscard&&f.Cards[fw].Zone==Zone.EncounterDiscard,"Defeated: Mockingbird to her owner's discard pile, Fallen Warrior to the encounter discard pile");
            var np=Start();var up=k.Put(np,"01008",Zone.Upgrades);k.Put(np,"01091",Zone.Supports);var nh=np.Player.Health;np=Reveal(np,"21154","damage");
            Check(nh-np.Player.Health==2&&np.Cards[up].Zone==Zone.Upgrades,"No Place for the Living: damage equal to the upgrades and supports chosen");
            var l=Start();var lg=k.Put(l,"21155",Zone.EncounterDeck);l=Settle(e.RevealEncounter(Fresh(l),lg));Check(l.Cards[lg].Counters["threat"]==2&&l.Events.Any(x=>x.Message.Contains("surge")||x.Kind=="Surge"),"Legions of Hel without Undead: surge");
            var l2=Start();var draugr=k.Put(l2,"21152",Zone.Minions);l2.Cards[draugr].AssignedTo=l2.Player.Id;var lg2=k.Put(l2,"21155",Zone.EncounterDeck);l2=Settle(e.RevealEncounter(Fresh(l2),lg2));
            Check(l2.Cards[lg2].Counters["threat"]==4,"With one Undead minion: 2 more threat");
        });
        Test("Frost Giants: Laufey, Frost Giant, Frozen, Unnatural Storm",()=>
        {
            var l=Start();var laufey=k.Put(l,"21156",Zone.Minions);l.Cards[laufey].AssignedTo=l.Player.Id;k.Top(l,Zone.EncounterDeck,"01104");l=Settle(Run(l,new Effect(EffectKind.Activate,laufey,Detail:"attack")));
            Check(l.Player.Status.Stunned>0,"Laufey damages and stuns Spider-Man");
            var g=Start();g=HelaActivates(g,boost:"21157");Check(g.Player.Health<g.Player.MaxHealth&&g.Player.Status.Stunned>0,"Frost Giant's boost: Hela's attack damages Spider-Man, who is stunned");
            var z=Start();var frozen=k.Put(z,"21158",Zone.EncounterDeck);z=Settle(e.RevealEncounter(Fresh(z),frozen));
            Check(z.Cards[frozen].AttachedTo==z.Player.IdentityId&&!CanReady(z,z.Player.IdentityId),"Frozen on Spider-Man: he cannot ready");
            var u=Start();var ally=k.Put(u,"01083",Zone.Allies);u.Cards[ally].Ready=true;var storm=k.Put(u,"21159",Zone.EncounterDeck);u=Settle(e.RevealEncounter(Fresh(u),storm));
            Check(!u.Cards[ally].Ready&&!CanReady(u,ally)&&CanReady(u,ally,byRules:true),"Unnatural Storm: allies exhausted; effects cannot ready them, the ready step can");
        });
        Test("Hela plays to a result: solo standard and expert, two and three players, and the new modular sets elsewhere (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var she=new SeatSetup("she-hulk","she-hulk-aggression-core");var groot=new SeatSetup("groot","groot-protection");
            foreach(var setup in new[]{Hela(),Hela("expert"),Hela(seats:she),Hela("standard",she,groot),new GameSetup("hulk","hulk-aggression","rhino","standard",["legions_of_hel"]),new GameSetup("thor","thor-aggression","klaw","expert",["frost_giants"])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.4-fuzz-failures");Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");}
            Check(new[]{"21136a","21143","21140"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Hela, Garm and Gnipahellir were seen");
        });
    }
}
