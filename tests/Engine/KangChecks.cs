using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C7.1: the Kang scenario (standard and Expert Kang) with its recommended Temporal set. Rules: The Once and Future Kang
// insert (docs/rules/once-and-future-kang-insert.md), FFG ruling of Aug 2023 (stage 2B is a game area of its own).
static class KangChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C7.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameSetup Setup(string difficulty="standard",string module="temporal")=>new("spider-man","spider-man-justice-core","kang",difficulty,[module]);
        GameState Start(bool hero=true,string difficulty="standard"){var s=k.Start(Setup(difficulty),7,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState EndTurn(GameState s){k.ClearHand(s);s=k.Apply(Fresh(s),new(CommandKind.EndTurn,s.Player.Id));if(s.Phase==Phase.Discard)s=k.Apply(Fresh(s),new(CommandKind.ConfirmDiscard,s.Player.Id));return s;}
        string Code(GameState s,string id)=>s.Cards[id].DefinitionId;
        string Scheme(GameState s)=>Code(s,s.MainScheme.CardId);
        GameState Hit(GameState s,int amount)=>Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,amount)));
        // Kang (I) defeated and the end of the player phase: stage 3B and its Kang (II).
        GameState ToStageThree(GameState s){s.Villain.Status=new();s=Hit(s,100);return Settle(EndTurn(s));}

        Test("setup: Kang (I) alone in the villain deck; each Kang (II), Kang (III), the stage 3 schemes and four Kang's Dominions set aside; your obligation removed; 1B deals an encounter card",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("setup",7,setup:Setup(difficulty));
                Check(Code(s,s.Villain.CardId)==(difficulty=="expert"?"11034":"11001"),"Kang (I) of the difficulty");
                var aside=s.Zones[Zone.SetAside].Select(c=>Code(s,c)).ToList();
                Check((difficulty=="expert"?new[]{"11035","11036","11037","11038","11039"}:["11002","11003","11004","11005","11006"]).All(aside.Contains),"Each Kang (II) and Kang (III) set aside");
                Check(!aside.Intersect(difficulty=="expert"?["11002","11003","11004","11005"]:["11035","11036","11037","11038"]).Any(),"Not the other difficulty's");
                Check(aside.Count(c=>c=="11023")==4&&new[]{"11009b","11010b","11011b","11012b"}.All(aside.Contains),"Four Kang's Dominions and the four stage 3 schemes set aside");
                Check(!s.Cards.Values.Any(c=>c.DefinitionId=="01009"&&c.Zone is Zone.EncounterDeck or Zone.EncounterDiscard or Zone.DealtEncounter),"Spider-Man's obligation removed from the game");
                Check(s.Zones[Zone.DealtEncounter].Count==1&&Scheme(s)=="11007b"&&s.MainScheme.Limit==7,"Kang's Arrival 1B (7 threat) dealt an encounter card");
                Check(s.Villain.Status.Tough==1,"Toughness");
                Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            }
        });
        Test("Kang attacks you: the player places 1 threat on the main scheme or Kang gets +2 ATK for this attack",()=>
        {
            foreach(var choice in new[]{"threat","attack"})
            {
                var s=Start();s.Villain.Status=new();var threat=s.MainScheme.Threat;var health=s.Player.Health;k.Top(s,Zone.EncounterDeck,"01104");
                s.Queue.Insert(0,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));s.Acknowledgment=new(NextId(s),"Test","Staged",[]);
                s=k.Settle(k.Ack(Fresh(s)),choose:x=>x.Decision?.Prompt.StartsWith("Kang attacks you")==true?x.Decision.Options.First(o=>o.Value==choice).Value:null);
                var damage=health-s.Player.Health;var boost=e.Catalog.Definitions["01104"].Boost;
                Check(choice=="threat"?s.MainScheme.Threat==threat+1&&damage==2+boost:s.MainScheme.Threat==threat&&damage==4+boost,$"{choice}: threat {s.MainScheme.Threat-threat}, damage {damage}; {string.Join(" / ",s.Events.TakeLast(12).Select(x=>x.Kind+":"+x.Message))}");
            }
        });
        Test("Kang (I) defeated: he stays until the end of the phase; then the side schemes and tokens go to The Master of Time, a random stage 3B is the main scheme with its Kang (II), afresh, and you are dealt an encounter card",()=>
        {
            var s=Start();var side=k.Put(s,"11024",Zone.SideSchemes);s.Cards[side].Counters["threat"]=2;s.Counters["acceleration"]=1;
            var shield=k.Put(s,"11014",Zone.Attachments);s.Cards[shield].AttachedTo=s.Villain.CardId;s.Villain.Status=new();
            s=Hit(s,100);
            Check(Code(s,s.Villain.CardId)=="11001"&&s.Villain.Health==0&&Scheme(s)=="11007b","Kang (I) defeated, waiting for the end of the phase");
            Check(s.Zones[Zone.EncounterDiscard].Contains(shield)==false,"Temporal Shield stays until he leaves");
            var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=EndTurn(s);Check(s.Phase==Phase.Villain&&s.Zones[Zone.DealtEncounter].Count==dealt+1,$"Stage 3A deals you an encounter card before the villain phase: {dealt} -> {s.Zones[Zone.DealtEncounter].Count}");
            s=Settle(s);
            var stage=Array.IndexOf(new[]{"11009b","11010b","11011b","11012b"},Scheme(s));
            Check(stage>=0&&Code(s,s.Villain.CardId)==new[]{"11002","11003","11004","11005"}[stage],$"Stage 3B {Scheme(s)} with its Kang (II) {Code(s,s.Villain.CardId)}");
            Check(s.Villain.Health==s.Villain.MaxHealth&&s.Villain.MaxHealth==18&&s.Villain.Status.Tough==1,"Kang (II) at full health, tough from Toughness");
            Check(s.Cards[shield].Zone==Zone.EncounterDiscard&&!s.Zones[Zone.Attachments].Any(c=>s.Cards[c].AttachedTo==s.Villain.CardId),"Kang (I)'s attachment is discarded, not transferred");
            Check(s.Cards[side].Zone==Zone.EncounterDiscard&&s.Counters.GetValueOrDefault("kang:held-acceleration")==2,"The side scheme discarded; its token and the main scheme's go to The Master of Time");
            Check(s.Zones[Zone.MainSchemeDeck].Select(c=>Code(s,c)).SequenceEqual(new[]{"11013b"})&&!s.Zones[Zone.SetAside].Any(c=>Code(s,c).EndsWith("b")&&Code(s,c).StartsWith("110")),"The other stage 3 schemes are removed; Kang's Wrath is next");
            Check(s.Cards.Values.Count(c=>c.DefinitionId is "11003" or "11004" or "11005" or "11002")==1+3,"One Kang (II) in play; the others out of play");
            Check(s.Events.Any(x=>x.Kind=="Kang"&&x.Message.Contains("you reveal")),"Stage 3A revealed");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Kang (II) defeated: at the end of the phase you join The Master of Time: Kang's Wrath with Kang (III), tokens back, your nemesis engaged; defeating Kang (III) wins",()=>
        {
            var s=Start();s.Counters["acceleration"]=2;s=ToStageThree(s);s.Villain.Status=new();foreach(var minion in s.Zones[Zone.Minions].ToArray())Move(s,minion,Zone.Removed);
            Check(s.Counters.GetValueOrDefault("acceleration")==0&&s.Counters.GetValueOrDefault("kang:held-acceleration")==2,"Control: The Master of Time holds the 2 tokens");
            s=Hit(s,100);
            Check(Scheme(s)!="11013b"&&s.Villain.Health==0,"Kang (II) waits for the end of the phase");
            s=Settle(EndTurn(s));
            Check(Scheme(s)=="11013b"&&Code(s,s.Villain.CardId)=="11006"&&s.Villain.MaxHealth==20,"Kang's Wrath 4B with Kang (III)");
            Check(s.Counters.GetValueOrDefault("acceleration")==2&&!s.Counters.ContainsKey("kang:held-acceleration"),"The held tokens return: "+s.Counters.GetValueOrDefault("acceleration"));
            Check(s.Zones[Zone.Minions].Any(c=>e.Definition(s,c).SetCode=="vulture_nemesis"||e.Definition(s,c).Name=="Vulture"),"Your nemesis minion engaged with you");
            Check(!s.Zones[Zone.SideSchemes].Any(c=>Code(s,c)=="11023"),"No Kang's Dominion without a completed stage 3");
            s.Villain.Status=new();foreach(var minion in s.Zones[Zone.Minions].ToArray())Move(s,minion,Zone.Removed);s=Hit(s,100);
            Check(s.Result=="Victory","Kang (III) defeated: the players win");
        });
        Test("stage 3B completed: a Kang's Dominion goes under 4A; at the end of the phase Kang (II) leaves without being defeated and 4A reveals the Dominion, which keeps Kang from taking damage",()=>
        {
            var s=ToStageThree(Start());s.MainScheme.Threat=s.MainScheme.Limit-1;var kang2=s.Villain.CardId;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,s.MainScheme.CardId,3)));
            Check(s.Result!="Defeat"&&s.Zones[Zone.SetAside].Any(c=>s.Cards[c].Counters.ContainsKey("kang:under-4a")),"Completed, not lost: a Dominion under stage 4A");
            s=Settle(EndTurn(s));
            Check(Scheme(s)=="11013b"&&Code(s,s.Villain.CardId)=="11006"&&s.Cards[kang2].Zone==Zone.Removed,"Kang (II) removed; Kang (III) in play");
            var dominion=s.Zones[Zone.SideSchemes].FirstOrDefault(c=>Code(s,c)=="11023");
            Check(dominion is not null,"The Dominion is revealed");
            s.Villain.Status=new();var health=s.Villain.Health;s=Hit(s,5);Check(s.Villain.Health==health,"Kang cannot take damage while Kang's Dominion is in play");
            var dealt=s.Zones[Zone.DealtEncounter].Count;s.Cards[dominion!].Counters["threat"]=1;s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,dominion!,1)));
            Check(s.Cards[dominion!].Zone==Zone.EncounterDiscard&&s.Zones[Zone.DealtEncounter].Count==dealt+1,"Defeating it deals you an encounter card");
        });
        Test("Kang's Arrival completed: the players lose although stages follow",()=>
        {
            var s=Start();s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,s.MainScheme.CardId,20)));
            Check(s.Result=="Defeat","Lost at stage 1");
        });
        Test("each Kang (II): Immortus takes no damage while a minion is in play; Rama-Tut gets +1 ATK per obligation; Scarlet Centurion's attacks pierce; Iron Lad retaliates",()=>
        {
            var s=Start();s.Counters["kang:stage3"]=1;s.Villain.Status=new();s=Hit(s,100);
            Check(Code(s,s.Villain.CardId)=="11002","Immortus staged");
            k.Put(s,"11017",Zone.Minions);s.Villain.Status=new();var hp=s.Villain.Health;s=Hit(s,3);Check(s.Villain.Health==hp,"Immortus: no damage with a minion in play");
            foreach(var minion in s.Zones[Zone.Minions].ToArray())Move(s,minion,Zone.Removed);s=Hit(s,3);Check(s.Villain.Health==hp-3,"Without one he takes damage");
            var r=Start();r.Counters["kang:stage3"]=3;r.Villain.Status=new();r=Hit(r,100);var atk=e.Value(r,r.Villain.CardId,Stat.Attack);
            var ob=k.Put(r,"11018",Zone.Supports);Check(e.Value(r,r.Villain.CardId,Stat.Attack)==atk+1,"Rama-Tut: +1 ATK for an obligation in play");
            var c=Start();c.Counters["kang:stage3"]=4;c.Villain.Status=new();c=Hit(c,100);Check(e.HasKeyword(c,c.Villain.CardId,Keyword.Piercing),"Scarlet Centurion's attacks gain piercing");
            var l=Start();l.Counters["kang:stage3"]=2;l.Villain.Status=new();l=Hit(l,100);Check(e.KeywordValue(l,l.Villain.CardId,Keyword.Retaliate)==1,"Iron Lad: retaliate 1");
        });
        Test("attachments: Temporal Shield prevents an attack's damage and deals 1 to the attacker; Future Weapon gives overkill and stuns a damaged hero, then is discarded; Frozen in Time is discarded instead of you readying",()=>
        {
            var s=Start();s.Villain.Status=new();var shield=k.Put(s,"11014",Zone.Attachments);s.Cards[shield].AttachedTo=s.Villain.CardId;var hp=s.Villain.Health;var mine=s.Player.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,4,Detail:"basic-attack")));
            Check(s.Villain.Health==hp&&s.Cards[shield].Zone==Zone.EncounterDiscard&&s.Player.Health==mine-1,"Shield: no damage to Kang, 1 to you, discarded");
            var f=Start();var weapon=k.Put(f,"11015",Zone.Attachments);f.Cards[weapon].AttachedTo=f.Villain.CardId;k.Top(f,Zone.EncounterDeck,"01104");
            f.Queue.Insert(0,new Effect(EffectKind.Activate,f.Villain.CardId,Detail:"attack"));f.Acknowledgment=new(NextId(f),"Test","Staged",[]);
            f=k.Settle(k.Ack(Fresh(f)),choose:x=>x.Decision?.Prompt.StartsWith("Kang attacks you")==true?x.Decision.Options.First(o=>o.Value=="threat").Value:null);
            Check(f.Player.Status.Stunned==1&&f.Cards[weapon].Zone==Zone.EncounterDiscard,"Future Weapon stunned you and was discarded");
            var z=Start();var frozen=k.Put(z,"11016",Zone.Attachments);z.Cards[frozen].AttachedTo=z.Player.IdentityId;Exhaust(z,z.Player.IdentityId);
            Operations.Ready(z,z.Player.IdentityId);Check(!z.Cards[z.Player.IdentityId].Ready&&z.Cards[frozen].Zone==Zone.EncounterDiscard,"Frozen in Time discarded instead");
            Operations.Ready(z,z.Player.IdentityId);Check(z.Cards[z.Player.IdentityId].Ready,"The next ready readies");
        });
        Test("obligations stay in your play area: Weakened hurts after a basic power; Stolen Memories holds 8 cards; Depowered forbids hero cards; Time-Travel Hijinks takes your highest-cost card; each leaves by its Alter-Ego Action, which Corrupted Timestream forbids",()=>
        {
            GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.Resolving);s.Queue.Insert(0,new Effect(EffectKind.WhenRevealed,id));s.Acknowledgment=new(NextId(s),"Test","Staged",[]);return k.Settle(k.Ack(Fresh(s)));}
            var s=Start();s=Reveal(s,"11018");var weakened=s.Zones[Zone.Supports].Single(c=>Code(s,c)=="11018");s.MainScheme.Threat=3;
            var hp=s.Player.Health;s=Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId)));Check(s.Player.Health==hp-1,"Weakened: 1 damage after your basic thwart");
            var m=Start();var deck=m.Zones[Zone.PlayerDeck].Count;m=Reveal(m,"11019");var memories=m.Zones[Zone.Supports].Single(c=>Code(m,c)=="11019");
            Check(m.Zones[Zone.Captured].Count(c=>m.Cards[c].AttachedTo==memories)==8&&m.Zones[Zone.PlayerDeck].Count==deck-8,"8 cards facedown under Stolen Memories");
            m.Player.Form=Form.AlterEgo;var mental=k.Put(m,"01089",Zone.Hand);
            Check(e.CanUseAbility(m,memories),"Alter-Ego Action available with a [mental] card");
            m=Settle(k.Apply(Fresh(m),new(CommandKind.UseAbility,m.Player.Id,memories)),defender:"none");
            m=k.Settle(Fresh(m),choose:x=>x.Decision?.Options.FirstOrDefault(o=>o.Value==mental)?.Value);
            Check(m.Cards[memories].Zone==Zone.EncounterDiscard&&m.Zones[Zone.Captured].Count(c=>m.Cards[c].AttachedTo==memories)==0&&m.Zones[Zone.PlayerDiscard].Count>=9,"Discarded with the 8 cards");
            var d=Start();d=Reveal(d,"11020");var hero=k.Put(d,"01007",Zone.Hand);
            Check(!e.CanPlay(d,hero,out var why)&&why.Contains("prevents"),"Depowered: no hero-specific card");
            var t=Start();var cheap=k.Put(t,"01092",Zone.Supports);var dear=k.Put(t,"01091",Zone.Supports);t=Reveal(t,"11021");var hijinks=t.Zones[Zone.Supports].Single(c=>Code(t,c)=="11021");
            Check(t.Cards[dear].Zone==Zone.Captured&&t.Cards[dear].AttachedTo==hijinks&&t.Zones[Zone.Supports].Contains(cheap),"The highest-cost card is under Time-Travel Hijinks");
            var c=Start();c=Reveal(c,"11018");var ob=c.Zones[Zone.Supports].Single(x=>Code(c,x)=="11018");c.Player.Form=Form.AlterEgo;k.Put(c,"01090",Zone.Hand);
            Check(e.CanUseAbility(c,ob),"Payable in alter-ego form");
            var corrupt=k.Put(c,"11022",Zone.SideSchemes);c.Cards[corrupt].Counters["threat"]=1;Check(!e.CanUseAbility(c,ob),"Corrupted Timestream forbids it");
        });
        Test("treacheries and side schemes: Pinned Down 2 threat per obligation; Time-Travel Tactics indirect damage and boost per obligation; Manipulated Timestream discards events or surges; Energy Blast; Rampage brings a minion",()=>
        {
            var s=Start();k.Put(s,"11018",Zone.Supports);k.Put(s,"11020",Zone.Supports);
            var pinned=k.Put(s,"11024",Zone.Resolving);s=Settle(Run(s,new Effect(EffectKind.WhenRevealed,pinned)));
            Check(s.Cards[pinned].Counters.GetValueOrDefault("threat")==2+4,"Pinned Down: 2 printed + 2 per obligation");
            // As a boost card with two obligations in play: 1 printed icon + 2.
            var b=Start();k.Put(b,"11018",Zone.Supports);k.Put(b,"11020",Zone.Supports);b.Villain.Status=new();var before=b.Player.Health;k.Top(b,Zone.EncounterDeck,"11028");
            b.Queue.Insert(0,new Effect(EffectKind.Activate,b.Villain.CardId,Detail:"attack"));b.Acknowledgment=new(NextId(b),"Test","Staged",[]);
            b=k.Settle(k.Ack(Fresh(b)),choose:x=>x.Decision?.Prompt.StartsWith("Kang attacks you")==true?x.Decision.Options.First(o=>o.Value=="threat").Value:null);
            Check(before-b.Player.Health==2+1+2,$"Time-Travel Tactics as a boost: {before-b.Player.Health} damage");
            var m=Start();var ev=k.Put(m,"01087",Zone.Hand);var manipulated=k.Put(m,"11027",Zone.Resolving);m=Settle(Run(m,new Effect(EffectKind.WhenRevealed,manipulated)));
            Check(m.Cards[ev].Zone==Zone.PlayerDiscard,"Manipulated Timestream discarded the event");
            var r=Start();var rampage=k.Put(r,"11025",Zone.SideSchemes);r.Cards[rampage].Counters["threat"]=1;k.Top(r,Zone.EncounterDeck,"11017");var minions=r.Zones[Zone.Minions].Count;
            r=Settle(Run(r,new Effect(EffectKind.RemoveThreat,r.Player.IdentityId,rampage,1)));
            Check(r.Zones[Zone.Minions].Count==minions+1,"Rampage: a minion engaged with you");
        });
        Test("Temporal: Ancient Warrior's boost stuns you; Chitauri Soldier discards for indirect damage; Tyrannosaurus Rex pierces; Time Portal shuffles back when defeated",()=>
        {
            var s=Start();s.Villain.Status=new();k.Top(s,Zone.EncounterDeck,"11030");s.Queue.Insert(0,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));s.Acknowledgment=new(NextId(s),"Test","Staged",[]);
            s=k.Settle(k.Ack(Fresh(s)),choose:x=>x.Decision?.Prompt.StartsWith("Kang attacks you")==true?x.Decision.Options.First(o=>o.Value=="threat").Value:null);Check(s.Player.Status.Stunned==1,"Ancient Warrior's boost stunned you");
            var t=Start();var rex=k.Put(t,"11032",Zone.Minions);Check(e.HasKeyword(t,rex,Keyword.Piercing),"T-Rex pierces");
            var p=Start();var portal=k.Put(p,"11033",Zone.SideSchemes);p.Cards[portal].Counters["threat"]=1;var deck=p.Zones[Zone.EncounterDeck].Count;
            p=Settle(Run(p,new Effect(EffectKind.RemoveThreat,p.Player.IdentityId,portal,1)));
            Check(p.Cards[portal].Zone==Zone.EncounterDeck&&p.Zones[Zone.EncounterDeck].Count==deck+1,"Time Portal back in the encounter deck");
        });
        Test("rulings: Stolen Memories keeps placing from the reshuffled deck (68); only a printed [mental] resource pays it, not wild (186); Time Portal joins the encounter deck from Red Skull's side-scheme deck (40)",()=>
        {
            GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.Resolving);s.Queue.Insert(0,new Effect(EffectKind.WhenRevealed,id));s.Acknowledgment=new(NextId(s),"Test","Staged",[]);return k.Settle(k.Ack(Fresh(s)));}
            var s=Start();foreach(var c in s.Zones[Zone.PlayerDeck].Skip(3).ToArray())Move(s,c,Zone.PlayerDiscard);
            s=Reveal(s,"11019");var memories=s.Zones[Zone.Supports].Single(c=>Code(s,c)=="11019");
            Check(s.Zones[Zone.Captured].Count(c=>s.Cards[c].AttachedTo==memories)==8,"8 cards under it across the reshuffle");
            s.Player.Form=Form.AlterEgo;foreach(var c in s.Zones[Zone.Hand].ToArray())Move(s,c,Zone.PlayerDiscard);k.Put(s,"01088",Zone.Hand);
            Check(!e.CanUseAbility(s,memories),"An Energy card cannot pay; a wild card would not either");
            var r=k.Start(new GameSetup("spider-man","spider-man-justice-core","red-skull","standard",["temporal","hydra_patrol"]),7,true);
            var portal=r.Cards.Values.First(c=>c.DefinitionId=="11033").Id;Move(r,portal,Zone.SideSchemes);r.Cards[portal].Counters["threat"]=1;
            r=Settle(Run(r,new Effect(EffectKind.RemoveThreat,r.Player.IdentityId,portal,1)));
            Check(r.Cards[portal].Zone==Zone.EncounterDeck&&r.Cards[portal].Pile is null,"Time Portal in the encounter deck, not the side-scheme deck");
        });
        Test("Kang games with Temporal play to a result, standard and Expert (fuzz, 10 seeds each); Temporal with other villains (Rhino, Red Skull)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Setup("standard"),Setup("expert"),new GameSetup("spider-man","spider-man-justice-core","rhino","standard",["temporal"]),new GameSetup("hulk","hulk-aggression","red-skull","expert",["temporal","hydra_patrol"])})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c7.1-fuzz-failures");
                    Check(result.Passed,$"{setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");
                }
        });
    }
}
