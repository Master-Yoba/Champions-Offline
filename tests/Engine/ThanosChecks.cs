using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.3: The Mad Titan's Shadow scenario #3, Thanos, with the Infinity Gauntlet and Children of Thanos. Rules: the rulebook
// (docs/rules/mad-titans-shadow-rules.md: the Infinity Gauntlet encounter set and the Infinity Stone deck), RR v1.8 and the
// printed cards; FFG rulings on the Gauntlet (a cancelled attack does not trigger it; the defender's player resolves it), the
// Space Stone (placed in its discard pile either way), Master of the Stones (discarded when a cancelled attack ends),
// "I Am Inevitable" (the stone counts as a boost card), Sanctuary (its When Defeated resolves), Thanos's Helmet (no retaliate
// for a stage I defeat), Collector (a stone placed into its discard pile goes into The Collection).
static class ThanosChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        const string DeckPile="infinity-stones",DiscardPile="infinity-stones-discard";
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Thanos(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","thanos",difficulty,["black_order","children_of_thanos"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Thanos(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Two(){var s=e.Create("mp",7,setup:Thanos(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));return k.Settle(s);}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s)=>k.Settle(Fresh(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        List<string> Deck(GameState s)=>s.Zones[Zone.SetAside].Where(c=>s.Cards[c].Pile==DeckPile).ToList();
        List<string> Discarded(GameState s)=>s.Zones[Zone.SetAside].Where(c=>s.Cards[c].Pile==DiscardPile).ToList();
        List<string> InPlay(GameState s)=>s.Zones[Zone.Environments].Where(c=>e.Definition(s,c).SetCode=="infinity_gauntlet").ToList();
        void NoStones(GameState s){foreach(var c in InPlay(s)){Move(s,c,Zone.SetAside);s.Cards[c].Pile=DeckPile;}}
        // Only this stone in play; the others back in the deck.
        string Stone(GameState s,string code)
        {
            NoStones(s);var id=s.Cards.Values.First(c=>c.DefinitionId==code).Id;
            Move(s,id,Zone.Environments);s.Cards[id].Pile=null;return id;
        }
        GameState Special(GameState s,string stone)=>Settle(Run(s,new Effect(EffectKind.Chosen,stone,Detail:"special"),new Effect(EffectKind.Chosen,stone,Detail:"placed")));
        GameState ThanosActivates(GameState s,string detail="attack",string boost="01104"){k.Top(s,Zone.EncounterDeck,boost);return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:detail)));}
        string? Sanctuary(GameState s)=>s.Zones[Zone.SideSchemes].FirstOrDefault(c=>Code(s,c)=="21116");
        void NoSanctuary(GameState s){if(Sanctuary(s) is {} c)Move(s,c,Zone.EncounterDiscard);}
        string Attach(GameState s,string code){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=s.Villain.CardId;return id;}
        int FacedownBoosts(GameState s)=>s.Zones[Zone.Boost].Count(c=>s.Cards[c].AttachedTo==s.Villain.CardId);
        GameState EncounterDamage(GameState s,int amount)=>Settle(Run(s,new Effect(EffectKind.Damage,k.Put(s,"01104",Zone.Removed),s.Villain.CardId,amount,Detail:"damage")));
        // Step (passing windows, no defender, first choice) until a window of this kind is open.
        GameState UntilWindow(GameState s,WindowKind kind)
        {
            for(var n=0;n<60&&s.Window?.Kind!=kind;n++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else if(s.Decision is {} d)s=k.Choose(Fresh(s),d.Options[0].Value);
                else break;
            }
            return s;
        }

        Test("setup: the Infinity Gauntlet on Thanos I; the Infinity Stone deck set aside; 1B puts its top stone into play and reveals Sanctuary; expert's Thanos II finds his Helmet",()=>
        {
            var s=Start();var gauntlet=s.Cards.Values.Single(c=>c.DefinitionId=="21129");
            Check(Code(s,s.Villain.CardId)=="21111"&&gauntlet.Zone==Zone.Attachments&&gauntlet.AttachedTo==s.Villain.CardId,"Thanos I with the Infinity Gauntlet attached");
            Check(InPlay(s).Count==1&&Deck(s).Count==5&&Discarded(s).Count==0,"One stone in play, five in the Infinity Stone deck");
            Check(!s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Any(c=>e.Definition(s,c).SetCode=="infinity_gauntlet"),"No Gauntlet card left in the encounter deck");
            Check(Sanctuary(s) is {} sanctuary&&s.Cards[sanctuary].Counters.GetValueOrDefault("threat")==4,"Sanctuary: 3 threat and hinder 1");
            Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Stalwart),"Thanos is stalwart");
            var x=Start(difficulty:"expert");
            Check(Code(x,x.Villain.CardId)=="21112"&&x.Zones[Zone.Attachments].Any(c=>Code(x,c)=="21118"&&x.Cards[c].AttachedTo==x.Villain.CardId),"Expert: Thanos II with Thanos's Helmet");
            var two=Two();Check(InPlay(two).Count==1&&Deck(two).Count==5&&two.Cards[Sanctuary(two)!].Counters.GetValueOrDefault("threat")==5,"Two players: one stone; Sanctuary's hinder 1 per player");
        });
        Test("the Infinity Gauntlet: after Thanos activates against you, each stone in play resolves its Special and goes to the Infinity Stone discard pile; with none, the top stone enters play",()=>
        {
            var s=Start();var mind=Stone(s,"21130");s=ThanosActivates(s);
            Check(s.Player.Status.Confused>0&&s.Cards[mind].Pile==DiscardPile&&InPlay(s).Count==0,"After Thanos attacks: the Mind Stone confuses Spider-Man and is placed in its discard pile");
            var n=Start(false);NoStones(n);var top=Deck(n)[0];n=ThanosActivates(n,"scheme");
            Check(InPlay(n).SequenceEqual([top]),"No stone in play: after Thanos schemes, the top stone enters play");
            var t=Start(false);var soul=Stone(t,"21133");var space=t.Cards.Values.First(c=>c.DefinitionId=="21134").Id;Move(t,space,Zone.Environments);t.Cards[space].Pile=null;
            k.Top(t,Zone.EncounterDeck,"01104");var minion=k.Put(t,"21089",Zone.EncounterDeck);t.Zones[Zone.EncounterDeck].Remove(minion);t.Zones[Zone.EncounterDeck].Insert(1,minion);
            t=Settle(Run(t,new Effect(EffectKind.Activate,t.Villain.CardId,Detail:"scheme")));
            Check(t.Cards[soul].Pile==DiscardPile&&t.Cards[space].Pile==DiscardPile&&t.Cards[minion].Zone==Zone.Boost&&t.Zones[Zone.Minions].Any(c=>t.Cards[c].AssignedTo==t.Player.Id),"Two stones in entry order: the Soul Stone (its facedown boost card is the top encounter card), then the Space Stone (the next minion engages)");
        });
        Test("the six Specials: Mind, Power, Reality, Soul, Space and Time",()=>
        {
            var m=Start();var mind=Stone(m,"21130");m.Player.Status.Confused=1;k.Put(m,"01088",Zone.Hand);m=Special(m,mind);
            Check(m.Zones[Zone.Hand].Count==0&&m.Cards[mind].Pile==DiscardPile,"Mind Stone, already confused: a random discard");
            var p=Start();var power=Stone(p,"21131");p=Special(p,power);Check(p.Player.Status.Stunned>0,"Power Stone: stunned");
            var hp=p.Player.Health;var again=Stone(p,"21131");p=Special(p,again);Check(hp-p.Player.Health==3,"Already stunned: 3 damage");
            var r=Start();var reality=Stone(r,"21132");var ally=k.Put(r,"01083",Zone.Allies);r=Special(r,reality);
            Check(r.Cards[ally].Zone==Zone.PlayerDiscard&&r.Cards[reality].Pile==DiscardPile,"Reality Stone: an ally discarded");
            var so=Start();var soul=Stone(so,"21133");so.Villain.Health-=5;var vh=so.Villain.Health;var boosts=FacedownBoosts(so);so=Special(so,soul);
            Check(so.Villain.Health==vh+3&&FacedownBoosts(so)==boosts+1,"Soul Stone: Thanos heals 3 and gets a facedown boost card");
            var sp=Start();var space=Stone(sp,"21134");k.Top(sp,Zone.EncounterDeck,"01104");var minion=k.Put(sp,"21089",Zone.EncounterDeck);sp.Zones[Zone.EncounterDeck].Remove(minion);sp.Zones[Zone.EncounterDeck].Insert(1,minion);
            sp=Special(sp,space);Check(sp.Zones[Zone.Minions].Contains(minion)&&sp.Cards[minion].AssignedTo==sp.Player.Id&&sp.Cards[space].Pile==DiscardPile,"Space Stone: the first minion discarded engages you");
            var ti=Start();var time=Stone(ti,"21135");foreach(var c in new[]{"01090","01088","01087","01083"})k.Top(ti,Zone.PlayerDeck,c);var th=ti.MainScheme.Threat;ti=Special(ti,time);
            Check(ti.MainScheme.Threat==th+3&&ti.Cards[time].Pile==DiscardPile,"Time Stone: ally, event and resource discarded, 3 threat");
        });
        Test("the Infinity Stone deck: running out gives Thanos a facedown boost card and reshuffles its discard pile; an empty deck takes the next discarded stone",()=>
        {
            var s=Start();foreach(var c in Deck(s).Skip(1))s.Cards[c].Pile=DiscardPile;var boosts=FacedownBoosts(s);
            s=Reveal(s,"21123");
            Check(InPlay(s).Count==2&&Deck(s).Count==4&&Discarded(s).Count==0&&FacedownBoosts(s)==boosts+1,"The Mad Titan takes the last stone: Thanos gets a facedown boost card, the discard pile is the new deck");
            var x=Start();foreach(var c in Deck(x)){Move(x,c,Zone.Environments);x.Cards[c].Pile=null;}var mind=InPlay(x).First(c=>Code(x,c)=="21130");
            x=Reveal(x,"21123");Check(Deck(x).Count==0&&InPlay(x).Count==6,"All six in play: nothing more enters");
            x=Special(x,mind);Check(Deck(x).SequenceEqual([mind]),"A stone placed in the discard pile of an empty deck becomes the deck");
        });
        Test("Sanctuary: Thanos takes no damage from player cards while it is in play; when defeated each player spends up to 3 [physical] for 2 damage each, ignoring tough; victory display",()=>
        {
            var s=Start();var hp=s.Villain.Health;s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.Health==hp,"Spider-Man's attack deals Thanos no damage");
            s=EncounterDamage(s,2);Check(s.Villain.Health==hp-2,"An encounter card's damage is dealt");
            var d=Start();var sanctuary=Sanctuary(d)!;d.Cards[sanctuary].Counters["threat"]=1;var strength=k.Put(d,"01090",Zone.Hand);var bird=k.Put(d,"01083",Zone.Hand);var genius=k.Put(d,"01089",Zone.Hand);
            d.Villain.Status.Tough=1;var vh=d.Villain.Health;d=Settle(Apply(d,new(CommandKind.Thwart,d.Player.Id,TargetId:sanctuary)));
            Check(d.Cards[sanctuary].Zone==Zone.VictoryDisplay,"Defeated Sanctuary goes to the victory display");
            Check(d.Villain.Health==vh-6&&d.Villain.Status.Tough==1,"Strength (2) and Mockingbird (1): 6 damage, the tough status card stays");
            Check(d.Cards[strength].Zone==Zone.PlayerDiscard&&d.Cards[bird].Zone==Zone.PlayerDiscard&&d.Cards[genius].Zone==Zone.Hand,"The spent cards are discarded; Genius has no [physical]");
        });
        Test("Thanos's Armor, Thanos's Helmet and Master of the Stones",()=>
        {
            var s=Start();NoSanctuary(s);Attach(s,"21117");var hp=s.Villain.Health;s=EncounterDamage(s,3);
            Check(s.Villain.Health==hp-2,"Armor: 3 damage reduced by 1");
            var a=Start();NoSanctuary(a);var armor=Attach(a,"21117");var energy=k.Put(a,"01088",Zone.Hand);var strength=k.Put(a,"01090",Zone.Hand);
            a=UntilWindow(Apply(a,new(CommandKind.Attack,a.Player.Id,TargetId:a.Villain.CardId)),WindowKind.HeroAttackResolved);
            Check(e.InterruptOptions(a).Contains(armor),"After a basic attack against Thanos the Armor's response is offered");
            a=Settle(Apply(a,new(CommandKind.Interrupt,a.Player.Id,armor,CardIds:[energy,strength],DecisionId:a.Window!.Id)));
            Check(a.Cards[armor].Zone==Zone.EncounterDiscard,"Spending [energy][physical] discards the Armor");
            var h=Start();NoSanctuary(h);var helmet=Attach(h,"21118");var own=h.Player.Health;h=Settle(Apply(h,new(CommandKind.Attack,h.Player.Id,TargetId:h.Villain.CardId)));
            Check(own-h.Player.Health==1,"Helmet: retaliate 1");
            var r=Start();NoSanctuary(r);r.Villain.Health=1;var mine=r.Player.Health;r=Settle(Apply(r,new(CommandKind.Attack,r.Player.Id,TargetId:r.Villain.CardId)));
            Check(Code(r,r.Villain.CardId)=="21112"&&r.Zones[Zone.Attachments].Any(c=>Code(r,c)=="21118"&&r.Cards[c].AttachedTo==r.Villain.CardId)&&r.Player.Health==mine,"Thanos II reveals his Helmet; no retaliate for the attack that defeated stage I (ruling 220)");
            var m=Start();var atk=e.Value(m,m.Villain.CardId,Stat.Attack);var master=Attach(m,"21119");NoStones(m);var top=Deck(m)[0];
            Check(e.Value(m,m.Villain.CardId,Stat.Attack)==atk+1,"Master of the Stones: +1 ATK");
            m=ThanosActivates(m);
            Check(m.Cards[master].Zone==Zone.EncounterDiscard&&m.Cards[top].Pile==DiscardPile,"When Thanos activates the top stone enters play (then resolves through the Gauntlet); Master of the Stones is discarded at the end");
        });
        Test("Thanos's treacheries and the Children of Thanos",()=>
        {
            var a=Start();a.Player.Status.Tough=1;var hp=a.Player.Health;a=Reveal(a,"21120");
            Check(a.Player.Status.Tough==0&&a.Player.Health<hp&&a.Events.Any(x=>x.Message.StartsWith("Avatar of Death: the attack gains overkill and piercing")),"Avatar of Death (hero): an attack with overkill and piercing");
            var ae=Start(false);var th=ae.MainScheme.Threat;ae=Reveal(ae,"21120");Check(ae.MainScheme.Threat>th,"Avatar of Death (alter-ego): Thanos schemes");
            var d=Start();var dt=d.MainScheme.Threat;d=Reveal(d,"21121");Check(d.Villain.Status.Tough==1&&d.MainScheme.Threat==dt+1,"Deviant Syndrome: tough (incite 1)");
            d=Reveal(d,"21121");Check(d.MainScheme.Threat==dt+1+3,"Already tough: 2 threat (and incite 1)");
            var i=Start();var boosts=FacedownBoosts(i);i=Reveal(i,"21122");Check(FacedownBoosts(i)==boosts+1,"\"I Am Inevitable\": a facedown boost card");
            var ib=Start();NoSanctuary(ib);NoStones(ib);var stone=Deck(ib)[0];var icons=e.Definition(ib,stone).Boost;ib=ThanosActivates(ib,boost:"21122");
            Check(ib.Events.Any(x=>x.Message.StartsWith(e.Definition(ib,stone).Name+": "+icons+" boost icon")),"Its boost: the top stone is discarded and counted as a boost card");
            var mt=Start();NoStones(mt);var top=Deck(mt)[0];mt=Reveal(mt,"21123");Check(InPlay(mt).SequenceEqual([top]),"The Mad Titan: the top stone enters play");
            var t=Start();var reality=Stone(t,"21132");t=Reveal(t,"21124");Check(t.Cards[reality].Pile==DiscardPile,"The Titan's Throne: a stone in play discarded");
            var tr=Start();var tribute=k.Put(tr,"21128",Zone.SideSchemes);tr.Cards[tribute].Counters["threat"]=1;var dealt=tr.Zones[Zone.DealtEncounter].Count;
            tr=Settle(Apply(tr,new(CommandKind.Thwart,tr.Player.Id,TargetId:tribute)));Check(tr.Zones[Zone.DealtEncounter].Count==dealt+1,"Tribute defeated: its defeater is dealt an encounter card");
            var p=Start();var proxima=k.Put(p,"21126",Zone.Minions);p.Cards[proxima].AssignedTo=p.Player.Id;Check(e.KeywordValue(p,proxima,Keyword.Piercing)>0||e.HasKeyword(p,proxima,Keyword.Piercing),"Proxima Midnight's attacks gain piercing");
            var c=Start();NoSanctuary(c);var ally=k.Put(c,"01083",Zone.Allies);c=ThanosActivates(c,boost:"21125");Check(c.Cards[ally].Zone==Zone.PlayerDiscard,"Corvus Glaive's boost: an ally discarded");
            var mw=Start();NoSanctuary(mw);k.Top(mw,Zone.EncounterDeck,"01104");k.Top(mw,Zone.EncounterDeck,"21127");mw=Settle(Run(mw,new Effect(EffectKind.Activate,mw.Villain.CardId,Detail:"attack")));
            Check(mw.Events.Count(x=>x.Kind=="Boost"&&x.Message.Contains("boost icon"))>=2,"Ebony Maw's boost: another boost card");
        });
        Test("Balance the Scales: each player shuffles their discard pile into their deck and removes the top half from the game",()=>
        {
            var s=Start();foreach(var c in s.Zones[Zone.PlayerDeck].Take(4).ToArray())Move(s,c,Zone.PlayerDiscard);
            var total=s.Zones[Zone.PlayerDeck].Count+s.Zones[Zone.PlayerDiscard].Count;var removed=s.Zones[Zone.Removed].Count;
            s.MainScheme.Threat=s.MainScheme.Limit-1;s=Settle(Run(s,new Effect(EffectKind.AddThreat,k.Put(s,"01104",Zone.Removed),s.MainScheme.CardId,1)));
            Check(Code(s,s.MainScheme.CardId)=="21115b","The Infinity Stones completed: Balance the Scales");
            Check(s.Zones[Zone.PlayerDiscard].Count==0&&s.Zones[Zone.PlayerDeck].Count==total-total/2&&s.Zones[Zone.Removed].Count==removed+2+total/2,"Discard shuffled in; half the deck removed from the game (beside the completed stage and the staged card)");
        });
        Test("the Infinity Gauntlet as a modular set: attached to another villain, no stone at setup; offered only with one villain (not Tower Defense, not Kang); Collector takes its discarded stones",()=>
        {
            var s=k.Start(new GameSetup("spider-man","spider-man-justice-core","rhino","standard",["infinity_gauntlet"]),7,true);k.ClearHand(s);
            Check(s.Zones[Zone.Attachments].Any(c=>Code(s,c)=="21129"&&s.Cards[c].AttachedTo==s.Villain.CardId)&&Deck(s).Count==6&&InPlay(s).Count==0,"Rhino gets the Gauntlet; six stones set aside");
            var top=Deck(s)[0];s=ThanosActivates(s);Check(InPlay(s).SequenceEqual([top]),"Rhino's activation puts the top stone into play");
            Check(!e.Catalog.Setups.Any(x=>x.Scenario is "tower-defense" or "kang"&&x.Modules.Contains("infinity_gauntlet"))&&e.Catalog.Setups.Any(x=>x.Scenario=="rhino"&&x.Modules.Contains("infinity_gauntlet")),"Not offered with Tower Defense or Kang");
            Check(e.Catalog.Setups.Where(x=>x.Scenario=="thanos").All(x=>!x.Modules.Contains("infinity_gauntlet")&&x.Modules.Count==2),"Thanos: two modular sets besides the Gauntlet");
            var c=k.Start(new GameSetup("spider-man","spider-man-justice-core","collector-infiltrate","standard",["infinity_gauntlet"]),7,true);k.ClearHand(c);
            var mind=Stone(c,"21130");c=Special(c,mind);Check(c.Cards[mind].Zone==Zone.Collection,"With Collector, the stone goes into The Collection");
        });
        Test("Thanos plays to a result: solo standard and expert, two and three players, and the Gauntlet with Rhino (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var she=new SeatSetup("she-hulk","she-hulk-aggression-core");var groot=new SeatSetup("groot","groot-protection");
            foreach(var setup in new[]{Thanos(),Thanos("expert"),Thanos(seats:she),Thanos("standard",she,groot),new GameSetup("hulk","hulk-aggression","rhino","standard",["infinity_gauntlet"])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.3-fuzz-failures");Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");}
            Check(new[]{"21111","21129","21116"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Thanos, the Gauntlet and Sanctuary were seen");
        });
    }
}
