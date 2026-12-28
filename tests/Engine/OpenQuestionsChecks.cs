using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Q3.3: open rules questions, errata and FAQ on supported content (docs/progress/q3.3-cases.md). Each check names its case.
static class OpenQuestionsChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("Q3.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);

        // Red Skull (E5, E6).
        const string SidePile="sidescheme";
        GameState RedSkull(){var s=k.Start(new("spider-man","spider-man-justice-core","red-skull","standard",["hydra_assault","hydra_patrol"]),7,true);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        List<string> SideDeck(GameState s,Zone zone)=>GameEngine.EncounterPile(s,zone,SidePile).ToList();
        Test("E5 Red Skull's side-scheme deck reshuffles as soon as its last card is revealed, without that card",()=>
        {
            var s=RedSkull();var deck=SideDeck(s,Zone.EncounterDeck);var last=deck.First(c=>e.Definition(s,c).Id!="04140");
            foreach(var c in deck.Where(c=>c!=last))Move(s,c,Zone.EncounterDiscard);
            s=Settle(Run(s,new Effect(EffectKind.VillainPhaseStepOneEnded,s.MainScheme.CardId)));
            Check(s.Cards[last].Zone!=Zone.EncounterDeck&&SideDeck(s,Zone.EncounterDeck).Count==deck.Count-1,"The new deck is the discard pile at the reveal: "+SideDeck(s,Zone.EncounterDeck).Count);
        });
        Test("E6 The Red House and a nemesis side scheme go to the side-scheme discard pile (user's decision, 2026-10-22)",()=>
        {
            var s=RedSkull();var house=s.Zones[Zone.SideSchemes].First(c=>e.Definition(s,c).Id=="04139");s.Cards[house].Counters["threat"]=1;
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,house,1)));
            Check(s.Cards[house].Zone==Zone.EncounterDiscard&&s.Cards[house].Pile==SidePile,"The Red House: "+s.Cards[house].Zone+" "+s.Cards[house].Pile);
            var n=RedSkull();var nemesis=n.Cards.Values.First(c=>c.DefinitionId=="01166").Id;Move(n,nemesis,Zone.SideSchemes);n.Cards[nemesis].Counters["threat"]=1;
            n=Settle(Run(n,new Effect(EffectKind.RemoveThreat,n.Player.IdentityId,nemesis,1)));
            Check(n.Cards[nemesis].Zone==Zone.EncounterDiscard&&n.Cards[nemesis].Pile==SidePile,"Highway Robbery: "+n.Cards[nemesis].Zone+" "+n.Cards[nemesis].Pile);
            var r=k.Start(new("spider-man","spider-man-justice-core","rhino","standard",["bomb_scare"]),7,true);var other=r.Cards.Values.First(c=>c.DefinitionId=="01166").Id;Move(r,other,Zone.SideSchemes);r.Cards[other].Counters["threat"]=1;
            r=Settle(Run(r,new Effect(EffectKind.RemoveThreat,r.Player.IdentityId,other,1)));
            Check(r.Cards[other].Zone==Zone.EncounterDiscard&&r.Cards[other].Pile==null,"Elsewhere the encounter discard pile");
        });
        // Two players (E8 and later multiplayer cases): Spider-Man and She-Hulk, both mulligans kept.
        GameState Two(string scenario="rhino",params string[] modules)
        {
            var s=e.Create("q33",7,setup:new("spider-man","spider-man-justice-core",scenario,"standard",modules.Length>0?[.. modules]:["bomb_scare"],Seats:[new("she-hulk","she-hulk-aggression-core")]));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(Fresh(s),new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);s.MainScheme.Limit=100;return s;
        }
        Test("E8 Hydra Soldier and Goblin Soldier act on the player they were engaged with, not the defeating player (RR When Defeated)",()=>
        {
            var s=Two();var p2=s.Players[1];var soldier=k.Put(s,"01182",Zone.Minions);s.Cards[soldier].AssignedTo=p2.Id;
            bool Dealt(GameState g,string player)=>g.Zones[Zone.DealtEncounter].Any(c=>g.Cards[c].AssignedTo==player);
            Check(!Dealt(s,p2.Id)&&!Dealt(s,s.Players[0].Id),"Nothing dealt yet");
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,soldier,10)));
            Check(s.Cards[soldier].Zone==Zone.EncounterDiscard&&Dealt(s,p2.Id)&&!Dealt(s,s.Players[0].Id),"Hydra Soldier: player 2 is dealt the card");
            var g=Two("mutagen-formula");var q2=g.Players[1];var goblin=k.Put(g,"02023",Zone.Minions);g.Cards[goblin].AssignedTo=q2.Id;
            var h1=g.Players[0].Health;var h2=q2.Health;
            g=Settle(Run(g,new Effect(EffectKind.Damage,g.Player.IdentityId,goblin,10)));
            Check(g.Players[1].Health==h2-1&&g.Players[0].Health==h1,$"Goblin Soldier: player 2 takes 1 ({h2}->{g.Players[1].Health}), player 1 none ({h1}->{g.Players[0].Health})");
        });
        Test("E10 Assault is discarded after the attack it causes, so the reset its boost card causes leaves it out (RR v1.8 FAQ)",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=50;
            foreach(var zone in new[]{Zone.EncounterDeck,Zone.EncounterDiscard})foreach(var c in s.Zones[zone].ToArray())Move(s,c,Zone.SetAside);
            var assault=k.Put(s,"01187",Zone.EncounterDeck);var boost=k.Put(s,"01104",Zone.EncounterDeck);var old=k.Put(s,"01103",Zone.EncounterDiscard);
            s=Settle(e.RevealEncounter(s,assault));
            Check(s.Events.Any(x=>x.Kind=="EncounterDeckReset"),"The boost card emptied the deck");
            Check(!s.Zones[Zone.EncounterDeck].Contains(assault)&&s.Zones[Zone.EncounterDiscard].Contains(assault),"Assault is in the discard pile, not the new deck: deck "+string.Join(",",s.Zones[Zone.EncounterDeck].Select(c=>s.Cards[c].DefinitionId)));
            Check(s.Zones[Zone.EncounterDeck].Contains(old),"The old discard pile became the deck");
        });
        Test("E11 A Cosmic Entity's effect cannot be canceled: no Black Widow ally offer; In-Betweener deals 2 and is removed",()=>
        {
            GameState Acked(GameState g){for(var i=0;i<10&&g.Acknowledgment is not null&&g.Window is null;i++)g=k.Ack(Fresh(g));return g;}
            GameState Ready(){var g=k.Start(new("spider-man","spider-man-justice-core","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(g);var ally=k.Put(g,"01075",Zone.Allies);g.Cards[ally].Ready=true;k.Put(g,"01089",Zone.Hand);return g;}
            var c=Ready();var treachery=k.Put(c,"01104",Zone.EncounterDeck);c=Acked(e.RevealEncounter(Fresh(c),treachery));
            Check(c.Window?.Kind==WindowKind.EncounterReveal,"Control: an ordinary revealed card can be canceled: "+c.Window?.Kind);
            var s=Ready();var widow=s.Zones[Zone.Allies].First(x=>s.Cards[x].DefinitionId=="01075");var health=s.Villain.Health;
            var entity=k.Put(s,"21042",Zone.EncounterDeck);s.Cards[entity]=s.Cards[entity] with{OwnerId=s.Player.Id};
            s=Acked(e.RevealEncounter(Fresh(s),entity));
            Check(s.Window?.Kind!=WindowKind.EncounterReveal,"No cancel window");
            s=Settle(s);Check(s.Villain.Health==health-2&&s.Cards[entity].Zone==Zone.Removed&&s.Cards[widow].Ready,"2 damage, removed from the game, the ally unused");
        });
        Test("E9 At Kang's stage 3, an encounter deck reset's acceleration token goes to The Master of Time (2B), not to the stage 3 scheme",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","kang","standard",["temporal"]),7,true);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=100;
            s.Villain.Status=new();s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,100,Detail:"damage")));
            k.ClearHand(s);s=k.Apply(Fresh(s),new(CommandKind.EndTurn,s.Player.Id));if(s.Phase==Phase.Discard)s=k.Apply(Fresh(s),new(CommandKind.ConfirmDiscard,s.Player.Id));s=Settle(s);
            Check(s.Counters.ContainsKey("kang:stage3"),"Stage 3 reached");
            var held=s.Counters.GetValueOrDefault("kang:held-acceleration");var acceleration=s.Counters.GetValueOrDefault("acceleration");
            foreach(var c in GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).ToArray())Move(s,c,Zone.EncounterDiscard);
            s=Run(s,new Effect(EffectKind.DealEncounters,s.Villain.CardId));
            Check(s.Events.Any(x=>x.Kind=="EncounterDeckReset"),"The deck reset");
            Check(s.Counters.GetValueOrDefault("kang:held-acceleration")==held+1&&s.Counters.GetValueOrDefault("acceleration")==acceleration,$"Held {held}->{s.Counters.GetValueOrDefault("kang:held-acceleration")}, main scheme {acceleration}->{s.Counters.GetValueOrDefault("acceleration")}");
        });
        Test("E2 Overkill excess is damage from an attack: Master of Illusions on Loki answers it (RR Overkill)",()=>
        {
            GameState Loki(bool illusions)
            {
                var s=k.Start(new("spider-man","spider-man-justice-core","loki","standard",["enchantress","frost_giants"]),7,true);k.ClearHand(s);s.MainScheme.Limit=100;
                var old=s.Villain.CardId;if(s.Cards[old].DefinitionId!="21162"){var next=s.Zones[Zone.SetAside].First(c=>s.Cards[c].DefinitionId=="21162");Move(s,next,Zone.Villain);foreach(var c in s.Cards.Values.Where(c=>c.AttachedTo==old))c.AttachedTo=next;Move(s,old,Zone.SetAside);s.Villain.CardId=next;}
                foreach(var c in s.Zones[Zone.SideSchemes].ToList())Move(s,c,Zone.EncounterDiscard);
                if(illusions){var m=k.Put(s,"21173",Zone.Attachments);s.Cards[m].AttachedTo=s.Villain.CardId;}
                k.Top(s,Zone.EncounterDeck,"21174");return s;
            }
            GameState Overkill(GameState s){var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Status=new();return Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,e.HitPoints(s,minion)+3,Detail:"basic-attack-overkill")));}
            var c=Loki(false);var hc=c.Villain.Health;c=Overkill(c);Check(c.Villain.Health==hc-3,"Control: the excess reaches Loki: "+(hc-c.Villain.Health));
            var s=Loki(true);var hp=s.Villain.Health;var mi=s.Cards.Values.First(x=>x.DefinitionId=="21173"&&x.Zone==Zone.Attachments).Id;s=Overkill(s);
            Check(s.Villain.Health==hp&&s.Cards[mi].Zone==Zone.EncounterDiscard,"A treachery on top: the excess is prevented and Master of Illusions discarded");
        });
        Test("E16 Guard stops attacks on the villain only for the player the minion is engaged with (RR Guard)",()=>
        {
            var s=Two();var guard=k.Put(s,"01182",Zone.Minions);s.Cards[guard].AssignedTo=s.Players[0].Id;
            Check(!e.EnemyTargets(s,attack:true).Contains(s.Villain.CardId),"Control: engaged with you, the villain cannot be attacked");
            s.Cards[guard].AssignedTo=s.Players[1].Id;
            Check(e.EnemyTargets(s,attack:true).Contains(s.Villain.CardId),"Engaged with player 2: player 1 can attack the villain");
        });
        Test("Advanced Ultron Drone replacement uses the engaged player's deck after a teammate defeats it",()=>
        {
            var s=Two("ultron","under_attack");
            var target=k.Put(s,"01143",Zone.Minions);
            s.Cards[target].AssignedTo=s.Players[1].Id;
            var top=s.ZonesOf(1)[Zone.PlayerDeck][0];
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,target,4)));
            Check(s.CurrentPlayer==0&&s.Zones[Zone.Minions].Contains(top)&&GameEngine.EngagedPlayer(s,top)==s.Players[1],
                "The second player receives their own replacement Drone");
        });
        Test("Ultron Repair Sequence and Swarm Attack only use the resolving player's Drones",()=>
        {
            var s=Two("ultron","under_attack");
            s=Settle(k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id)));
            Check(s.Zones[Zone.Minions].Count==2,"A starting Drone for each player");
            s.Villain.Health-=10;
            var hp=s.Villain.Health;
            var repair=k.Put(s,"01146",Zone.EncounterDeck);
            s=Settle(e.RevealEncounter(Fresh(s),repair));
            Check(s.Villain.Health==hp+2,"Only the current player's Drone heals on reveal");
            var boost=Fresh(s);
            k.Top(boost,Zone.EncounterDeck,"01146");
            boost=Settle(e.ActivateEnemy(Fresh(boost),boost.Villain.CardId,true));
            Check(boost.Villain.Health==hp+3,"Only one Drone heals on boost");
            var health=s.Players.Select(p=>p.Health).ToArray();
            var swarm=k.Put(s,"01147",Zone.EncounterDeck);
            s=Settle(e.RevealEncounter(Fresh(s),swarm));
            Check(s.Players[0].Health==health[0]-1&&s.Players[1].Health==health[1],"Only one Drone attacks");
        });
        Test("E13 Ultron II counts the Drones engaged with the player he attacks, not every Drone (RR v1.8 FAQ)",()=>
        {
            var s=Two("ultron","under_attack");foreach(var p in s.Players)p.Health=p.MaxHealth=50;
            s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id));s=Settle(s);
            s.Villain.Health=1;s.Cards[s.Player.IdentityId].Ready=true;s=Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Cards[s.Villain.CardId].DefinitionId=="01135","Ultron II");
            foreach(var m in s.Zones[Zone.Minions].ToArray())Move(s,m,Zone.Removed);
            for(var i=0;i<2;i++){var efficiency=k.Put(s,"01144a",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),efficiency));}
            int Drones(GameState g,int p)=>g.Zones[Zone.Minions].Count(m=>g.Cards[m].FacedownSourceId is not null&&GameEngine.EngagedPlayer(g,m)==g.Players[p]);
            Check(Drones(s,0)==2&&Drones(s,1)==2,$"Two Drones engaged with each player: {Drones(s,0)}, {Drones(s,1)}");
            var atk=e.Value(s,s.Villain.CardId,Stat.Attack);var hp=s.Players[0].Health;k.Top(s,Zone.EncounterDeck,"01186");
            var defended=Fresh(s);
            var partner=defended.Players[1];
            partner.Form=Form.Hero;
            defended.Cards[partner.IdentityId]=defended.Cards[partner.IdentityId] with {DefinitionId="01019a",Ready=true};
            var defense=e.Value(defended,partner.IdentityId,Stat.Defense);
            defended=Settle(e.ActivateEnemy(defended,defended.Villain.CardId,true),partner.IdentityId);
            Check(defended.CurrentPlayer==0&&defended.Players[0].Health==hp,"Return to the attacked seat after a cross-seat defense");
            Check(Drones(defended,0)==3&&Drones(defended,1)==2&&50-defended.Players[1].Health==atk+3-defense,
                "Ultron II still counts the original target's Drones when a teammate defends");
            s=Settle(e.ActivateEnemy(Fresh(s),s.Villain.CardId,true));
            Check(Drones(s,0)==3,"His interrupt engaged a third Drone with player 1");
            Check(hp-s.Players[0].Health==atk+3,$"Base {atk} plus player 1's 3 Drones: took {hp-s.Players[0].Health}");
        });
        GameState ToDecision(GameState s){for(var i=0;i<50&&s.Decision is null&&s.Phase!=Phase.GameOver;i++){if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));else if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else break;}return s;}
        Test("E15 The Hulk ally's [energy] result damages each character, another player's identity included",()=>
        {
            var s=Two();var hulk=NextId(s);s.Cards[hulk]=new(hulk,"01050",s.Player.Id,Zone.Allies);s.Zones[Zone.Allies].Add(hulk);s.Cards[hulk].Ready=true;k.Top(s,Zone.PlayerDeck,"01088");
            var p1=s.Players[0].Health;var p2=s.Players[1].Health;
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.AllyAttack,s.Player.Id,hulk,s.Villain.CardId)));
            Check(s.Players[0].Health==p1-1&&s.Players[1].Health==p2-1,$"Both identities take 1: {p1}->{s.Players[0].Health}, {p2}->{s.Players[1].Health}");
        });
        Test("P9 Salvage under the Hulk ally: its controller orders the three effects (RR v1.8 FAQ)",()=>
        {
            var s=k.Start(new("she-hulk","she-hulk-aggression-core","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(s);
            var hulk=k.Put(s,"01050",Zone.Allies);s.Cards[hulk].Ready=true;k.Top(s,Zone.PlayerDeck,"16033");var hp=s.Villain.Health;
            s=ToDecision(k.Apply(Fresh(s),new(CommandKind.AllyAttack,s.Player.Id,hulk,s.Villain.CardId)));
            Check(s.Decision?.Options.Select(o=>o.Value).OrderBy(v=>v).SequenceEqual(new[]{"Energy","Mental","Physical"})==true,"Choose among the three: "+string.Join(",",s.Decision?.Options.Select(o=>o.Value)??[]));
            s=ToDecision(k.Choose(Fresh(s),"Mental"));
            Check(s.Zones[Zone.PlayerDiscard].Contains(hulk)&&s.Decision?.Options.Select(o=>o.Value).OrderBy(v=>v).SequenceEqual(new[]{"Energy","Physical"})==true,"Hulk discarded first, then the other two");
            s=k.Settle(k.Choose(Fresh(s),"Energy"),choose:x=>x.Villain.CardId);
            Check(s.Villain.Health==hp-3-1-2,"3 attack, 1 each character, then 2 to an enemy: "+(hp-s.Villain.Health));
        });
        Test("E17 An eliminated holder's Power Stone attaches to the active villain (Tower Defense)",()=>
        {
            var s=Two("tower-defense","power_stone");Check(s.Villains.Count==2,"Two villains");
            s.ActiveVillain=1;var stone=s.Cards.Values.First(c=>c.DefinitionId=="16149").Id;Move(s,stone,Zone.Attachments);s.Cards[stone].AttachedTo=s.Players[1].IdentityId;
            s.Players[1].Health=1;s=Settle(Run(s,new Effect(EffectKind.SetPlayer,s.Villain.CardId,Amount:1),new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Players[1].IdentityId,5)));
            Check(s.Players[1].Eliminated,"Player 2 eliminated");
            Check(s.Cards[stone].AttachedTo==s.Villains[1].CardId,"The stone attaches to the active villain, "+e.Definition(s,s.Villains[1].CardId).Name);
        });
        string New(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        Test("P5 Superhuman Strength does not resolve against a stalwart enemy (RR v1.8 FAQ)",()=>
        {
            GameState Hit(string minionCode,out string strength,out string minion)
            {
                var s=k.Start(new("she-hulk","she-hulk-aggression-core","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(s);
                strength=New(s,"01028",Zone.Upgrades);s.Cards[strength].AttachedTo=s.Player.IdentityId;minion=New(s,minionCode,Zone.Minions);s.Cards[minion].Status=new();s.Cards[s.Player.IdentityId].Ready=true;
                return k.Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:minion)));
            }
            var c=Hit("01181",out var cs,out var cm);Check(c.Cards[cs].Zone==Zone.PlayerDiscard&&c.Cards[cm].Status.Stunned==1,"Control: discarded, the minion stunned");
            var s=Hit("16133",out var ss,out var sm);Check(s.Cards[ss].Zone==Zone.Upgrades&&s.Cards[sm].Status.Stunned==0,"Stalwart Kree Lieutenant: Superhuman Strength stays");
        });
        Test("P6 Hawkeye's Quiver shuffles the deck after its search, found or not (RR v1.8 FAQ)",()=>
        {
            var s=k.Start(k.Setup("hawkeye","rhino"),7,true);k.ClearHand(s);var quiver=k.Put(s,"04003",Zone.Upgrades);
            var arrow=k.Top(s,Zone.PlayerDeck,"04009");var before=s.Zones[Zone.PlayerDeck].Where(c=>c!=arrow).ToList();
            s=k.Apply(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,quiver));s=k.Choose(Fresh(s),arrow);
            Check(s.Cards[arrow].Zone==Zone.Captured&&!s.Zones[Zone.PlayerDeck].SequenceEqual(before),"Found: the rest of the deck is shuffled");
            var n=k.Start(k.Setup("hawkeye","rhino"),7,true);k.ClearHand(n);var q2=k.Put(n,"04003",Zone.Upgrades);
            foreach(var c in n.Zones[Zone.PlayerDeck].Where(c=>e.Definition(n,c).Traits.Contains("Arrow")).ToArray())Move(n,c,Zone.SetAside);
            var order=n.Zones[Zone.PlayerDeck].ToList();n=Settle(k.Apply(Fresh(n),new(CommandKind.UseAbility,n.Player.Id,q2)));
            Check(!n.Zones[Zone.PlayerDeck].SequenceEqual(order)&&n.Zones[Zone.PlayerDeck].Order().SequenceEqual(order.Order()),"Not found: shuffled too");
        });
        Test("P10 Cosmo discards from a player deck or the encounter deck, not an Invocation deck (RR v1.8 errata)",()=>
        {
            var s=k.Start(k.Setup("doctor-strange","rhino"),7,true);k.ClearHand(s);var cosmo=New(s,"17020",Zone.Allies);s.Cards[cosmo].Ready=true;
            var minion=New(s,"01103",Zone.Minions);s.Cards[minion].Status=new();
            s=k.Apply(Fresh(s),new(CommandKind.AllyAttack,s.Player.Id,SourceId:cosmo,TargetId:minion));
            Check(s.Window is not null,"Cosmo's interrupt is offered");
            s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,SourceId:cosmo,DecisionId:s.Window!.Id));s=k.Choose(Fresh(s),"treachery");
            var options=s.Decision!.Options.Select(o=>o.Value).ToList();
            Check(options.Contains("encounter")&&options.Any(o=>o.StartsWith("player:"))&&!options.Any(o=>o.StartsWith("invocation")),"Decks offered: "+string.Join(",",options));
        });
        Test("P13 Obedience Potion's \"take 1 damage\" is a cost: not payable with a tough status card (RR v1.8 FAQ)",()=>
        {
            var s=k.Start(k.Setup("spider-man","rhino"),7,true);k.ClearHand(s);var potion=New(s,"16123",Zone.Attachments);s.Cards[potion].AttachedTo=s.Player.IdentityId;
            New(s,"01089",Zone.Hand);New(s,"01089",Zone.Hand);
            var c=Fresh(s);c=k.Apply(c,new(CommandKind.UseAbility,c.Player.Id,potion));Check(c.Payment is not null||c.Cards[potion].Zone!=Zone.Attachments,"Control: usable without tough");
            s.Player.Status.Tough=1;k.Reject(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,potion));
        });
        Test("P4 The Gamora ally's dig stops at a deck reset; no event comes from the new deck (RR Player Deck)",()=>
        {
            var s=k.Start(k.Setup("spider-man","rhino"),7,true);k.ClearHand(s);
            foreach(var z in new[]{Zone.PlayerDeck,Zone.PlayerDiscard})foreach(var c in s.Zones[z].ToArray())Move(s,c,Zone.SetAside);
            var gamora=New(s,"19020",Zone.Allies);var last=New(s,"01088",Zone.PlayerDeck);var kick=New(s,"01005",Zone.PlayerDiscard);var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=Settle(Run(s,new Effect(EffectKind.Chosen,gamora,Detail:"dig")));
            Check(!s.Zones[Zone.Hand].Contains(kick)&&s.Zones[Zone.PlayerDeck].Contains(kick)&&s.Zones[Zone.PlayerDeck].Contains(last),"No event in hand; the new deck holds both cards");
            Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"One encounter card dealt for the reset");
        });
        Test("P24 Teen Spirit: a match that was the deck's last card still goes to hand, out of the new deck (user's decision, 2026-10-22)",()=>
        {
            var s=k.Start(k.Setup("ms-marvel","rhino"),13,false);k.ClearHand(s);foreach(var c in s.Zones[Zone.PlayerDeck].ToArray())Move(s,c,Zone.PlayerDiscard);
            var hit=k.Top(s,Zone.PlayerDeck,"05003");var discard=s.Zones[Zone.PlayerDiscard].Count;var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId)));
            Check(s.Cards[hit].Zone==Zone.Hand&&s.Zones[Zone.PlayerDeck].Count==discard&&s.Zones[Zone.DealtEncounter].Count==dealt+1,"In hand; the new deck is the old discard pile; one encounter card dealt");
        });
        Test("P14 Warning protects another player's hero; The Night Nurse heals another player's hero",()=>
        {
            GameState Hurt(bool warning)
            {
                var s=Two();s.Players[1].Form=Form.Hero;if(warning)New(s,"09021",Zone.Hand);
                s.CurrentPlayer=1;return k.Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Players[1].IdentityId,2)),useInterrupt:true);
            }
            var c=Hurt(false);var w=Hurt(true);var full=w.Players[1].MaxHealth;
            Check(full-c.Players[1].Health==2&&full-w.Players[1].Health==1,$"Player 2 takes 2 without Warning ({full-c.Players[1].Health}), 1 with player 1's Warning ({full-w.Players[1].Health})");
            var n=Two();n.Players[0].Form=Form.Hero;n.Players[1].Form=Form.Hero;n.Players[1].Health-=3;n.Players[1].Status.Stunned=1;var nurse=New(n,"09019",Zone.Supports);n.Cards[nurse].Ready=true;n.Cards[nurse].Counters["medical"]=3;
            n=k.Apply(Fresh(n),new(CommandKind.UseAbility,n.Player.Id,nurse));if(n.Decision is not null)n=k.Choose(Fresh(n),n.Players[1].IdentityId);n=Settle(n);
            Check(n.Players[1].Health==n.Players[1].MaxHealth-2&&n.Players[1].Status.Stunned==0,"Player 2's hero healed 1 and unstunned");
        });
        Test("P19 Eros counts a wild resource paid as [mental] (RR Wild Resource)",()=>
        {
            var s=k.Start(k.Setup("spider-man","rhino"),7,true);k.ClearHand(s);var minion=New(s,"01103",Zone.Minions);s.Cards[minion].Status=new();
            var eros=New(s,"22011",Zone.Hand);var wild=New(s,"01044",Zone.Hand);
            Check(e.Definition(s,wild).Resources.Any(r=>r.Symbol=="Wild"),"A wild resource card");
            s=k.Apply(Fresh(s),new(CommandKind.InitiatePlay,s.Player.Id,eros));s=k.Apply(Fresh(s),new(CommandKind.PlayCard,s.Player.Id,eros,CardIds:[wild]));
            s=k.Settle(Fresh(s),choose:x=>x.Decision!.Options.Any(o=>o.Value==minion)?minion:null);
            Check(s.Cards[minion].Status.Confused==1,"The minion is confused");
        });
        Test("P21 Wide Stance reduces an attack before a tough status card, which is kept when no damage is left (RR v1.8 FAQ)",()=>
        {
            GameState Attacked(int atk)
            {
                var s=k.Start(new("nebula","nebula-justice","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(s);s.MainScheme.Limit=100;
                New(s,"22008",Zone.Upgrades);s.Player.Status.Tough=1;k.Top(s,Zone.EncounterDeck,"01186");
                var minion=New(s,"01103",Zone.Minions);s.Cards[minion].Status=new();
                var bonus=atk-e.Value(s,minion,Stat.Attack);
                return k.Settle(Run(s,new Effect(EffectKind.Activate,minion,Amount:bonus,Detail:"attack")),defender:"none");
            }
            var one=Attacked(1);Check(one.Player.Status.Tough==1&&one.Player.Health==one.Player.MaxHealth,"1 damage: Wide Stance leaves none; tough kept");
            var two=Attacked(2);Check(two.Player.Status.Tough==0&&two.Player.Health==two.Player.MaxHealth,"2 damage: 1 left, which the tough card prevents");
        });
        Test("P20 \"Up to N\" in an effect may choose none: Muster Courage and Ancestral Knowledge (user's decision, 2026-10-22)",()=>
        {
            var b=k.Start(k.Setup("black-panther","rhino"),7,false);k.ClearHand(b);New(b,"01088",Zone.PlayerDiscard);var ak=New(b,"01042",Zone.Hand);New(b,"01089",Zone.Hand);New(b,"01089",Zone.Hand);
            b=k.Apply(Fresh(b),new(CommandKind.InitiatePlay,b.Player.Id,ak));if(b.Payment is not null)b=k.Apply(Fresh(b),new(CommandKind.PlayCard,b.Player.Id,ak,CardIds:b.Zones[Zone.Hand].Where(c=>c!=ak).ToList()));
            for(var i=0;i<10&&b.Decision is null&&b.Acknowledgment is not null;i++)b=k.Ack(Fresh(b));
            Check(b.Decision?.Options.Any(o=>o.Value=="done")==true,"Ancestral Knowledge offers choosing none at once");
            var m=k.Start(k.Setup("ant-man","rhino"),7,true);k.ClearHand(m);var mc=New(m,"12032",Zone.Hand);New(m,"01089",Zone.Hand);New(m,"01089",Zone.Hand);
            m=k.Apply(Fresh(m),new(CommandKind.InitiatePlay,m.Player.Id,mc));if(m.Payment is not null)m=k.Apply(Fresh(m),new(CommandKind.PlayCard,m.Player.Id,mc,CardIds:m.Zones[Zone.Hand].Where(c=>c!=mc).ToList()));
            for(var i=0;i<10&&m.Decision is null&&m.Acknowledgment is not null;i++)m=k.Ack(Fresh(m));
            Check(m.Decision is {MinSelections:0},"Muster Courage: none may be chosen");
        });
        Test("P1 Chaos Control answers Taskmaster's count of boost icons, not only the Scarlet Witch pack's and boost cards' (rulesheet)",()=>
        {
            GameState Flip(){var s=k.Start(k.Setup("scarlet-witch","taskmaster"),7,false);k.ClearHand(s);s.TurnUses.Clear();s.RoundUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;
                k.Top(s,Zone.EncounterDeck,"01145");k.Top(s,Zone.EncounterDeck,"01186");s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id));
                for(var i=0;i<20&&s.Window?.Kind!=WindowKind.BoostCounted&&(s.Acknowledgment is not null||s.Window is not null);i++)s=s.Acknowledgment is not null?k.Ack(Fresh(s)):k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));
                return s;}
            var s=Flip();Check(s.Window is {Kind:WindowKind.BoostCounted}&&e.WindowOptions(s).Any(o=>o.CardId==s.Player.IdentityId),"Chaos Control offered on Taskmaster's count");
            var c=Settle(s);Check(c.Player.MaxHealth-c.Player.Health==0,"Passing: Advance's 0 icons, no damage");
            s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,s.Player.IdentityId,DecisionId:s.Window!.Id));s=Settle(s);
            Check(s.Player.MaxHealth-s.Player.Health==2,"Chaos Control: Rage of Ultron's 2 icons instead: "+(s.Player.MaxHealth-s.Player.Health));
        });
        Test("P3 A minion Moondragon makes attack another enemy triggers that enemy's retaliate (RR Retaliate; an attack, not an activation)",()=>
        {
            var s=k.Start(k.Setup("drax","rhino"),7,true);k.ClearHand(s);var moon=New(s,"19013",Zone.Allies);s.Cards[moon].Ready=true;
            var attacker=New(s,"01184",Zone.Minions);var whiplash=New(s,"01172",Zone.Minions);foreach(var m in new[]{attacker,whiplash})s.Cards[m].Status=new();
            s=k.Apply(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,moon));s=k.Choose(Fresh(s),attacker);s=k.Choose(Fresh(s),whiplash);s=Settle(s);
            Check(s.Cards[attacker].Damage==1,"M.O.D.O.K. takes Whiplash's retaliate 1: "+s.Cards[attacker].Damage);
            Check(!s.Zones[Zone.Boost].Any(),"No boost card");
        });
        Test("P7 Finesse pays an aspect card's ability cost: Jarnbjorn is offered with Finesse the only resource (RR v1.8 FAQ)",()=>
        {
            GameState Attack(bool finesse)
            {
                var s=k.Start(new("spider-woman","spider-woman-aggression-justice","rhino","standard",["bomb_scare"]),7,true);k.ClearHand(s);
                foreach(var u in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies]).ToArray())Move(s,u,Zone.SetAside);
                if(finesse){var f=New(s,"04033",Zone.Upgrades);s.Cards[f].Ready=true;}
                var j=New(s,"06019",Zone.Upgrades);s.Cards[s.Player.IdentityId].Ready=true;s.Villain.Status=new();
                s=k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
                for(var i=0;i<20&&s.Window?.Kind!=WindowKind.HeroAttackResolved&&(s.Acknowledgment is not null||s.Window is not null);i++)s=s.Acknowledgment is not null?k.Ack(Fresh(s)):k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));
                return s;
            }
            Check(Attack(false).Window?.Kind!=WindowKind.HeroAttackResolved,"Control: no resource, no Jarnbjorn offer");
            var s=Attack(true);Check(s.Window?.Kind==WindowKind.HeroAttackResolved&&e.WindowOptions(s).Any(o=>s.Cards[o.CardId].DefinitionId=="06019"),"Jarnbjorn offered, payable by Finesse");
        });
        Test("P11 Dive Bomb's 1 damage to each other enemy spares the villain while a Guard minion survives (RR v1.8 FAQ)",()=>
        {
            GameState Bomb(bool tough,out string guard)
            {
                var s=k.Start(k.Setup("star-lord","rhino"),7,true);k.ClearHand(s);s.Player.Status=new();s.Villain.Status=new();
                var g=New(s,"01182",Zone.Minions);s.Cards[g].Status=new(){Tough=tough?1:0};s.Cards[g].AssignedTo=s.Player.Id;guard=g;
                New(s,"17008",Zone.Upgrades);
                var bomb=New(s,"17028",Zone.Hand);for(var i=0;i<3;i++)New(s,"01088",Zone.Hand);
                s=k.Apply(Fresh(s),new(CommandKind.InitiatePlay,s.Player.Id,bomb,g));if(s.Decision is not null)s=k.Choose(Fresh(s),"full");
                s=k.Apply(Fresh(s),new(CommandKind.PlayCard,s.Player.Id,bomb,g,CardIds:s.Zones[Zone.Hand].Where(c=>c!=bomb).ToList()));
                return Settle(s);
            }
            var c=Bomb(false,out var gone);Check(!c.Zones[Zone.Minions].Contains(gone)&&c.Villain.Health==c.Villain.MaxHealth-1,"Control: the guard minion defeated, the villain takes 1");
            var s=Bomb(true,out var kept);Check(s.Zones[Zone.Minions].Contains(kept)&&s.Villain.Health==s.Villain.MaxHealth,"The tough guard minion survives: the villain takes nothing");
        });
        Test("P15 Melee after a non-active villain still offers the active villain as the other enemy (The Wrecking Crew)",()=>
        {
            var s=k.Start(new("ms-marvel","ms-marvel-protection","wrecking-crew","standard",[]),7,true);k.ClearHand(s);foreach(var v in s.Villains)v.Status=new();
            var first=s.Villains.First(v=>v!=s.Villain).CardId;var active=s.Villain.CardId;
            var melee=New(s,"05030",Zone.Hand);for(var i=0;i<3;i++)New(s,"01088",Zone.Hand);
            s=k.Apply(Fresh(s),new(CommandKind.InitiatePlay,s.Player.Id,melee,first));if(s.Payment is not null)s=k.Apply(Fresh(s),new(CommandKind.PlayCard,s.Player.Id,melee,first,CardIds:s.Zones[Zone.Hand].Where(c=>c!=melee).ToList()));
            for(var i=0;i<20&&(s.Decision is null||!s.Decision.Prompt.Contains("another"));i++)s=s.Decision is not null?k.Choose(Fresh(s),s.Decision.Options[0].Value):s.Acknowledgment is not null?k.Ack(Fresh(s)):s.Window is not null?k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window.Id)):s;
            Check(s.Decision?.Prompt.Contains("another")==true&&s.Decision.Options.Any(o=>o.Value==active)&&s.Decision.Options.All(o=>o.Value!=first),"The active villain is offered; the first target is not");
        });
        Test("P17 Cosmo's \"when Cosmo thwarts\" interrupt comes before the threat is removed",()=>
        {
            var s=k.Start(k.Setup("star-lord","rhino"),7,true);k.ClearHand(s);s.MainScheme.Threat=5;var cosmo=New(s,"17020",Zone.Allies);s.Cards[cosmo].Ready=true;
            s=k.Apply(Fresh(s),new(CommandKind.AllyThwart,s.Player.Id,SourceId:cosmo,TargetId:s.MainScheme.CardId));
            for(var i=0;i<10&&s.Decision is null&&s.Acknowledgment is not null;i++)s=k.Ack(Fresh(s));
            Check(s.Decision?.Prompt.Contains("Cosmo")==true&&s.MainScheme.Threat==5,$"Offered while the threat is still 5: {s.MainScheme.Threat}, {s.Decision?.Prompt}");
        });
        Test("P12 Old Rivals: the Gamora minion attacks you in alter-ego too; a stun replaces it and the card surges; a friendly Gamora's attack is an attack (RR v1.8 errata and FAQ)",()=>
        {
            GameState Reveal(bool hero,bool stunned,bool ally,out string? gamoraAlly)
            {
                var s=k.Start(new("nebula","nebula-justice","rhino","standard",["bomb_scare"]),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=50;
                var minion=New(s,"22028",Zone.Minions);s.Cards[minion].Status=new(){Stunned=stunned?1:0};s.Cards[minion].AssignedTo=s.Player.Id;
                gamoraAlly=null;if(ally){gamoraAlly=New(s,"19020",Zone.Allies);s.Cards[gamoraAlly].Ready=true;}
                var rivals=New(s,"22031",Zone.EncounterDeck);s.Cards[rivals]=s.Cards[rivals] with{OwnerId="encounter"};
                return e.RevealEncounter(Fresh(s),rivals);
            }
            var a=Settle(Reveal(false,false,false,out _));
            Check(a.Events.Any(x=>x.Kind=="Activation"&&x.Message.Contains("Gamora"))&&!a.Events.Any(x=>x.Kind=="Surge"),"Alter-ego: the minion attacks; no surge");
            var b=Settle(Reveal(true,true,false,out _));var bm=b.Zones[Zone.Minions].First(m=>b.Cards[m].DefinitionId=="22028");
            Check(b.Cards[bm].Status.Stunned==0&&b.Events.Any(x=>x.Kind=="Surge"),"Stunned: the stun replaces the attack, and the card surges");
            var c=Reveal(true,true,true,out var gam);
            for(var i=0;i<30&&c.Window?.Kind!=WindowKind.AllyAttackResolved&&(c.Acknowledgment is not null||c.Window is not null||c.Decision is not null);i++)
                c=c.Acknowledgment is not null?k.Ack(Fresh(c)):c.Window is not null?k.Apply(Fresh(c),new(CommandKind.Interrupt,c.Player.Id,DecisionId:c.Window.Id)):k.Choose(Fresh(c),c.Decision!.Options[0].Value);
            Check(c.Window?.Kind==WindowKind.AllyAttackResolved&&e.WindowOptions(c).Any(o=>o.CardId==gam),"The Gamora ally's \"after Gamora attacks\" response is offered");
        });
        Test("P8 Giant Wasp's divided attack: all its damage first, then each retaliate in her chosen order (RR v1.8 FAQ)",()=>
        {
            var s=k.Start(k.Setup("wasp","rhino"),7,true);k.ClearHand(s);s.TurnUses.Clear();s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;
            s=k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id,TargetId:"13001c"));while(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
            var whip=New(s,"01172",Zone.Minions);var modok=New(s,"01184",Zone.Minions);foreach(var m in new[]{whip,modok}){s.Cards[m].Status=new();s.Cards[m].AssignedTo=s.Player.Id;}
            s.Cards[s.Player.IdentityId].Ready=true;var hp=s.Player.Health;
            s=k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:whip));while(s.Window is {} w2)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w2.Id));
            var allocation=new Dictionary<string,int>{[whip]=1,[modok]=1};var extra=s.Decision!.IndirectAmount!.Value-2;if(extra>0)allocation[s.Villain.CardId]=extra;
            s=k.Apply(Fresh(s),new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision.Id,ChoiceId:System.Text.Json.JsonSerializer.Serialize(allocation)));
            s=ToDecision(s);
            Check(s.Decision?.Prompt.Contains("retaliate")==true&&s.Cards[whip].Damage==1&&s.Cards[modok].Damage==1&&s.Player.Health==hp,"Both damaged first, then the order is asked");
            var before=s.Events.Count;s=Settle(k.Choose(Fresh(s),modok));
            var hits=s.Events.Skip(before).Where(x=>x.Kind=="Damage"&&x.TargetId==s.Player.IdentityId).Select(x=>x.Amount).ToList();
            Check(s.Player.Health==hp-3&&hits.SequenceEqual([2,1]),"M.O.D.O.K.'s retaliate 2, then Whiplash's 1: "+string.Join(",",hits));
        });
        // Cases that already held, pinned (docs/progress/q3.3-cases.md).
        Test("E1 holds: overkill excess goes to the active villain (The Wrecking Crew)",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","wrecking-crew","standard",[]),7,true);k.ClearHand(s);foreach(var v in s.Villains)v.Status=new();
            s.ActiveVillain=2;var before=s.Villains.Select(v=>v.Health).ToList();var minion=New(s,"01103",Zone.Minions);s.Cards[minion].Status=new();
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,minion,e.HitPoints(s,minion)+3,Detail:"basic-attack-overkill")));
            Check(s.Villains.Select((v,i)=>before[i]-v.Health).SequenceEqual([0,0,3,0]),"Only the active villain takes the 3: "+string.Join(",",s.Villains.Select((v,i)=>before[i]-v.Health)));
        });
        Test("E7 holds: a villain and the last hero defeated together: the players lose (FFG ruling, May 18, 2023)",()=>
        {
            var s=k.Start(k.Setup("she-hulk","rhino"),7,true);k.ClearHand(s);s.Player.Health=1;s.Player.Status=new();s.Villain.Status=new();
            var hulk=New(s,"01050",Zone.Allies);s.Cards[hulk].Ready=true;s.Villain.Health=e.Value(s,hulk,Stat.Attack)+1;k.Top(s,Zone.PlayerDeck,"01088");
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.AllyAttack,s.Player.Id,hulk,s.Villain.CardId)));
            Check(s.Phase==Phase.GameOver&&s.Result=="Defeat","Defeat: "+s.Result);
        });
        Test("P22 holds: Wide Stance and Cutthroat Ambition on Nebula: reduce, then cap (user's decision, 2026-10-22)",()=>
        {
            var s=k.Start(k.Setup("spider-man","nebula"),7,true);k.ClearHand(s);s.Villain.Status=new();s.Villain.Health=s.Villain.MaxHealth=40;
            foreach(var code in new[]{"16098","16094"}){var a=New(s,code,Zone.Attachments);s.Cards[a].AttachedTo=s.Villain.CardId;}
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,8,Detail:"basic-attack")));
            Check(s.Villain.MaxHealth-s.Villain.Health==5,"8 reduced to 7, capped at 5: "+(s.Villain.MaxHealth-s.Villain.Health));
        });
        Test("P23, P25 hold: under patrol with threat only on the main scheme, a confused hero may basic-thwart; Sneak By cannot be played",()=>
        {
            var s=k.Start(k.Setup("ms-marvel","rhino"),13,true);k.ClearHand(s);foreach(var c in s.Zones[Zone.SideSchemes].ToArray())Move(s,c,Zone.Removed);s.MainScheme.Threat=3;
            var patrol=New(s,"20025",Zone.Minions);s.Cards[patrol].AssignedTo=s.Player.Id;s.Cards[patrol].Status=new();
            var sneak=New(s,"05004",Zone.Hand);New(s,"01088",Zone.Hand);Check(!e.CanPlay(s,sneak,out _),"Sneak By cannot be played: no valid target");
            s.Player.Status.Confused=1;s.Cards[s.Player.IdentityId].Ready=true;
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId)));
            Check(s.Player.Status.Confused==0&&s.MainScheme.Threat==3,"The confused card is removed and no threat");
        });
        Test("P26 holds: the Kang (Master of Time) minion enters beside the villain Kang (The Conqueror): different titles",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","kang","standard",["mot"]),7,true);k.ClearHand(s);s.MainScheme.Limit=100;
            Check(s.Cards[s.Villain.CardId].DefinitionId=="11001","Kang (The Conqueror)");
            var minion=k.Put(s,"11047",Zone.EncounterDeck);var dealt=s.Zones[Zone.DealtEncounter].Count;s=Settle(e.RevealEncounter(Fresh(s),minion));
            Check(s.Zones[Zone.Minions].Contains(minion)&&!s.Events.Any(x=>x.Kind=="Unique"),"It enters play; no unique clash");
        });
        Test("Excess: Moment of Triumph heals the excess damage dealt, counted before a reduction (FFG ruling, August 3, 2026; user's decision, 2026-10-22)",()=>
        {
            var s=k.Start(k.Setup("captain-america","rhino"),7,true);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth-5;s.Cards[s.Player.IdentityId].Ready=true;
            var minion=New(s,"01103",Zone.Minions);s.Cards[minion].Status=new();var shield=New(s,"14027",Zone.Attachments);s.Cards[shield].AttachedTo=minion;
            var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);s.Cards[minion].Damage=e.HitPoints(s,minion)-1;New(s,"12030",Zone.Hand);
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:minion)),useInterrupt:true);
            Check(s.Zones[Zone.EncounterDiscard].Contains(minion),"The minion is defeated");
            Check(s.Player.MaxHealth-5+(atk-1)==s.Player.Health,$"Healed the {atk-1} dealt beyond its last hit point, not {atk-2} taken beyond it: {s.Player.Health-(s.Player.MaxHealth-5)}");
        });
    }
}
