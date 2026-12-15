using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.4: The Galaxy's Most Wanted scenario #4, Nebula, with Power Stone and Space Pirates. Rules: the printed cards, RR v1.8
// and FFG rulings (Power Stone: "deals" damage, Dec 2022 / May 2023 / March 2026; Pirate boosts, Feb 2026; Honor Among
// Thieves, Dec 2025).
static class NebulaChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Nebula(string difficulty="standard",params SeatSetup[] seats)=>new("spider-man","spider-man-justice-core","nebula",difficulty,["space_pirates"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Nebula(difficulty),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;foreach(var t in s.Zones[Zone.Attachments].Where(c=>e.Definition(s,c).Traits.Contains("Technique")).ToList()){s.Cards[t].AttachedTo=null;Move(s,t,Zone.EncounterDiscard);}return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        string Ship(GameState s)=>s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId=="16093");
        int Evasion(GameState s)=>s.Cards[Ship(s)].Counters.GetValueOrDefault("evasion");
        string Stone(GameState s)=>s.Cards.Values.Single(c=>c.DefinitionId=="16149").Id;
        string Attach(GameState s,string code){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=s.Villain.CardId;return id;}
        GameState Activate(GameState s,string enemy,string detail,string defender="none")=>Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:detail)),defender);

        Test("setup: Nebula's Ship and the Milano in play, the Power Stone on Nebula with its modifiers, the discarded Techniques attached",()=>
        {
            var s=k.Start(Nebula(),7,true);
            Check(s.Zones[Zone.Environments].Any(c=>s.Cards[c].DefinitionId=="16093")&&s.Zones[Zone.Supports].Any(c=>s.Cards[c].DefinitionId=="16142"),"Nebula's Ship and the Milano");
            var stone=Stone(s);Check(s.Cards[stone].AttachedTo==s.Villain.CardId,"The Power Stone on Nebula");
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==2+1&&e.Value(s,s.Villain.CardId,Stat.Scheme)==1+1,"+1 ATK, +1 SCH");
            Check(s.Zones[Zone.Attachments].Where(c=>c!=stone).All(c=>e.Definition(s,c).Traits.Contains("Technique")&&s.Cards[c].AttachedTo==s.Villain.CardId),"Only Techniques from the discarded cards, attached to Nebula");
            Check(s.MainScheme.Threat==2,"2 threat solo");
            var r=k.Start(new("spider-man","spider-man-justice-core","rhino","standard",["power_stone"]),7);Check(r.Cards[Stone(r)].AttachedTo==r.Villain.CardId,"As a modular set: the Power Stone begins on Rhino");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("evasion: Nebula's Ship gains a counter as the villain phase begins; acceleration is X per player; Shoot the Thrusters! removes up to 2",()=>
        {
            var s=Start();var before=s.MainScheme.Threat;
            s=Run(s,new Effect(EffectKind.StartVillainPhase,s.Villain.CardId));
            for(var n=0;n<6&&!s.Events.Any(x=>x.Kind=="Threat");n++){if(s.Acknowledgment is not null)s=k.Ack(s);else break;}
            Check(Evasion(s)==1,"1 evasion counter");
            Check(e.Value(s,s.MainScheme.CardId,Stat.EscalationThreat)==1,"The Art of Evasion: +1 acceleration");
            var t=Start();t.Cards[Ship(t)].Counters["evasion"]=3;foreach(var r in new[]{"01089","01090","01092"})k.Put(t,r,Zone.Hand);
            t=Apply(t,new(CommandKind.UseAbility,t.Player.Id,SourceId:Ship(t)));
            t=Apply(t,new(CommandKind.PlayCard,t.Player.Id,SourceId:Ship(t),CardIds:t.Zones[Zone.Hand].Where(c=>t.Cards[c].DefinitionId is "01089" or "01090").ToList()));t=Settle(t);
            Check(Evasion(t)==1&&!t.Cards[t.Zones[Zone.Supports].Single(c=>t.Cards[c].DefinitionId=="16142")].Ready,"2 resources: 2 counters removed; the Milano exhausted");
        });
        Test("Nebula resolves each Technique's Special as she activates against you, then discards them (I) or one (II); the first Technique each round surges",()=>
        {
            var s=Start();var thr=s.MainScheme.Threat;var amb=Attach(s,"16094");var ws=Attach(s,"16097");var hp=s.Player.Health;Boost(s,"01104");var sch=e.Value(s,s.Villain.CardId,Stat.Scheme);
            s=Activate(s,s.Villain.CardId,"scheme");
            Check(s.Cards[amb].Zone==Zone.EncounterDiscard&&s.Cards[ws].Zone==Zone.EncounterDiscard,"Nebula (I) discards both");
            Check(s.Player.Health==hp-1&&s.MainScheme.Threat==thr+sch+1,$"Weapon Mastery: 1 damage; Cutthroat Ambition: 1 threat besides the scheme ({sch}): {s.MainScheme.Threat-thr}");
            var t=Start();t=Run(t,new Effect(EffectKind.Damage,t.Player.IdentityId,t.Villain.CardId,t.Villain.Health));t=Settle(t);
            var a=Attach(t,"16094");var b=Attach(t,"16098");Boost(t,"01104");t=Run(t,new Effect(EffectKind.Activate,t.Villain.CardId,Detail:"scheme"));
            for(var n=0;n<20&&t.Decision is null;n++){if(t.Acknowledgment is not null)t=k.Ack(t);else if(t.Window is {} w)t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,DecisionId:w.Id));else break;}
            Check(t.Decision is {} d&&d.Options.Count==2,"Nebula (II): choose one");t=Choose(t,a);t=Settle(t);
            Check(t.Cards[a].Zone==Zone.EncounterDiscard&&t.Cards[b].Zone==Zone.Attachments,"One discarded, one stays");
            var r=Start();r=Settle(Reveal(r,"16097"));Check(r.Events.Any(x=>x.Kind=="Surge"),"The first Technique this round surges");
            var r2=Settle(Reveal(r,"16098"));Check(r2.Events.Count(x=>x.Kind=="Surge")==1,"Not the second");
        });
        Test("Technique constants: no more than 5 damage from one attack, 1 less from each attack, stalwart, retaliate",()=>
        {
            var s=Start();Attach(s,"16094");var hp=s.Villain.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,8,Detail:"basic-attack")));
            Check(s.Villain.Health==hp-5,"Cutthroat Ambition: 8 attack damage becomes 5");
            var n=Start();Attach(n,"16094");var nh=n.Villain.Health;n=Settle(Run(n,new Effect(EffectKind.Damage,n.Player.IdentityId,n.Villain.CardId,8)));
            Check(n.Villain.Health==nh-8,"Not a single attack: not capped");
            var w=Start();Attach(w,"16098");Attach(w,"16095");Attach(w,"16097");
            Check(e.HasKeyword(w,w.Villain.CardId,Keyword.Stalwart)&&e.HasKeyword(w,w.Villain.CardId,Keyword.Retaliate),"Stalwart and retaliate");
            var vh=w.Villain.Health;var ph=w.Player.Health;w=Settle(Apply(w,new(CommandKind.Attack,w.Player.Id,TargetId:w.Villain.CardId)));
            Check(w.Villain.Health==vh-1&&w.Player.Health==ph-1,"Spider-Man's 2 ATK: 1 after Wide Stance; retaliate 1");
        });
        Test("Power Stone: 3 or more damage dealt by one attack moves it to the attacker, even if Wide Stance lets Nebula take less; Nebula's attack takes it back; an eliminated holder's returns to the villain",()=>
        {
            var s=Start();var stone=Stone(s);Attach(s,"16098");var hp=s.Villain.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,3,Detail:"basic-attack")));
            Check(s.Villain.Health==hp-2&&s.Cards[stone].AttachedTo==s.Player.IdentityId,"3 dealt, 2 taken: the Power Stone moves to Spider-Man (FFG ruling, May 2023)");
            var two=Start();var st2=Stone(two);two=Settle(Run(two,new Effect(EffectKind.Damage,two.Player.IdentityId,two.Villain.CardId,2,Detail:"basic-attack")));
            Check(two.Cards[st2].AttachedTo==two.Villain.CardId,"2 damage: it stays");
            var ally=Start();var sa=Stone(ally);var a=k.Put(ally,"01083",Zone.Allies);ally=Settle(Run(ally,new Effect(EffectKind.Damage,a,ally.Villain.CardId,3,Detail:"ally-attack")));
            Check(ally.Cards[sa].AttachedTo==ally.Villain.CardId,"An ally is not a hero: it stays");
            var h=Start();var hs=Stone(h);h.Cards[hs].AttachedTo=h.Player.IdentityId;
            Check(e.Value(h,h.Player.IdentityId,Stat.Thwart)==1+1&&e.Value(h,h.Player.IdentityId,Stat.Attack)==2+1,"Held by Spider-Man: +1 THW, +1 ATK");
            Boost(h,"16101");var php=h.Player.Health;h=Activate(h,h.Villain.CardId,"attack");
            Check(php-h.Player.Health>=3&&h.Cards[hs].AttachedTo==h.Villain.CardId,"Nebula's attack dealt 3 or more: back to Nebula");
            var mp=e.Create("mp",7,setup:Nebula(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));
            for(var i=0;i<4&&mp.Phase==Phase.Mulligan;i++)mp=k.Apply(mp,new(CommandKind.Mulligan,mp.Player.Id,CardIds:[]));mp=k.Settle(mp);
            var ts=Stone(mp);mp.Cards[ts].AttachedTo=mp.Players[1].IdentityId;mp.Players[1].Health=1;
            mp.CurrentPlayer=1;mp=Run(mp,new Effect(EffectKind.DamageFriendly,mp.Villain.CardId,mp.Players[1].IdentityId,5));mp=k.Settle(mp);
            Check(mp.Players[1].Eliminated&&mp.Cards[ts].Zone==Zone.Attachments&&mp.Cards[ts].AttachedTo==mp.Villain.CardId,"Eliminated: it resolves its \"attach to\" text (FFG ruling, March 2026)");
        });
        Test("Warp Drive Initiated: 2 evasion counters, then 2 cards of each deck per counter; Lethal Intent, Barrel Roll, Combat Ready and Ruthless",()=>
        {
            var s=Start();var deck=s.Zones[Zone.PlayerDeck].Count;var enc=s.Zones[Zone.EncounterDeck].Count;
            s=Settle(Run(s,new Effect(EffectKind.CompleteScheme,s.MainScheme.CardId)));
            Check(s.Cards[s.MainScheme.CardId].DefinitionId=="16092b"&&Evasion(s)==2,"Stage 2, 2 evasion counters");
            Check(deck-s.Zones[Zone.PlayerDeck].Count==4,"4 cards from your deck");
            var l=Start();l=Settle(Reveal(l,"16099"));Check(l.Zones[Zone.Attachments].Any(c=>e.Definition(l,c).Traits.Contains("Technique")),"Lethal Intent reveals a Technique");
            var b=Start();b=Settle(Reveal(b,"16100"));Check(Evasion(b)==1,"Barrel Roll: 1 evasion");
            var c=Start();var thr=c.MainScheme.Threat;var merc=k.Top(c,Zone.EncounterDeck,"01101");k.Top(c,Zone.EncounterDeck,"16094");var advance=k.Top(c,Zone.EncounterDeck,"01186");c=Settle(Reveal(c,"16101"));
            // Advance is discarded on the way to the Technique; the Technique's first-of-round surge reveals Hydra Mercenary (no threat).
            Check(c.Zones[Zone.Attachments].Any(x=>c.Cards[x].DefinitionId=="16094")&&c.Cards[advance].Zone==Zone.EncounterDiscard&&c.Zones[Zone.Minions].Contains(merc)&&c.MainScheme.Threat==thr+1,$"Combat Ready: Cutthroat Ambition revealed and its Special resolved: {c.MainScheme.Threat-thr}");
            var r=Start(hero:false);Boost(r,"01104");r=Settle(Reveal(r,"16102"));Check(Evasion(r)==1,"Ruthless: threat placed, 1 evasion");
        });
        Test("Space Pirates: a damaging attack removes a card from the game; the boost gives only the villain another boost card; Sound the Alarms; Honor Among Thieves",()=>
        {
            var s=Start();var hand=k.Put(s,"01089",Zone.Hand);var lack=k.Put(s,"16138",Zone.Minions);s.Cards[lack].AssignedTo=s.Player.Id;
            s=Activate(s,lack,"attack");Check(s.Cards[hand].Zone==Zone.Removed,"Pirate Commander: your one card in hand removed from the game");
            var d=Start();var top=d.Zones[Zone.PlayerDeck][0];var p=k.Put(d,"16139",Zone.Minions);d.Cards[p].AssignedTo=d.Player.Id;d=Activate(d,p,"attack");
            Check(d.Cards[top].Zone==Zone.Removed,"Pirate Lackey: the top card of your deck");
            var b=Start();Boost(b,"01104");Boost(b,"16139");var seen=b.Events.Count;b=Activate(b,b.Villain.CardId,"attack");Check(b.Events.Skip(seen).Count(x=>x.Kind=="Boost")>=2,"Two boost cards for Nebula: "+string.Join(" / ",b.Events.Skip(seen).Select(x=>x.Kind+":"+x.Message)));
            var a=Start();var atk=e.Value(a,a.Villain.CardId,Stat.Attack);a=Settle(Reveal(a,"16140"));Check(e.Value(a,a.Villain.CardId,Stat.Attack)==atk+1,"Sound the Alarms: +1 ATK");
            var h=Start();foreach(var m in h.Zones[Zone.Minions].ToList())Move(h,m,Zone.EncounterDiscard);k.Top(h,Zone.EncounterDeck,"16139");h=Settle(Reveal(h,"16141"));
            var lackey=h.Zones[Zone.Minions].Single(c=>h.Cards[c].DefinitionId=="16139");Check(h.Cards[lackey].Status.Tough==1&&h.Zones[Zone.Boost].Any(c=>h.Cards[c].AttachedTo==h.Villain.CardId),"Honor Among Thieves: the Criminal minion revealed and tough; a facedown boost card");
        });
        Test("Nebula with two, three and four heroes, and the Power Stone and Space Pirates with other villains, play to a result (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            var setups=new List<GameSetup>();
            foreach(var count in new[]{0,1,3})foreach(var difficulty in new[]{"standard","expert"})setups.Add(Nebula(difficulty,[.. seats.Take(count)]));
            setups.Add(new("thor","thor-aggression","drang","standard",["power_stone"],Seats:[new("wasp","wasp-aggression")]));
            setups.Add(new("hulk","hulk-aggression","collector-infiltrate","expert",["space_pirates"]));
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.4-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats?.Count??0} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");
                }
        });
    }
}
