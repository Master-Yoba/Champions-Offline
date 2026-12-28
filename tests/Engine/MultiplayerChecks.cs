using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// M1.1: local multiplayer in the engine. Each player has an identity, deck, hand, discard pile and play area; mulligans,
// turns and the discard step go in player order; in the villain phase the villain and each player's minions activate
// against each player in turn, and each player is dealt and reveals encounter cards (Rules Reference: Player Phase,
// Villain Phase; the order observed on the live server, docs/progress/m1.1.md).
static class MultiplayerChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("M1.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameSetup Two(string scenario="rhino",params string[] modules)=>new("spider-man","spider-man-justice-core",scenario,"standard",modules.Length>0?[.. modules]:["bomb_scare"],Seats:[new("she-hulk","she-hulk-aggression-core")]);
        // Both mulligans kept: the first player's turn.
        GameState Start(GameSetup? setup=null){var s=e.Create("mp",7,setup:setup??Two());for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));return k.Settle(s);}
        string Name(GameState s,int p)=>e.Definition(s,s.Players[p].IdentityId).Name;
        string JsonSetup(GameSetup setup)=>System.Text.Json.JsonSerializer.Serialize(setup);

        Test("First Aid heals another seat's identity or ally in the same game area",()=>
        {
            var s=Start();
            var partner=s.Players[1];
            var ally=s.Cards.Values.First(c=>c.OwnerId==partner.Id&&c.DefinitionId=="01020").Id;
            AsPlayer(s,1,()=>Move(s,ally,Zone.Allies));
            s.Cards[ally].Damage=1;
            partner.Health--;
            var aid=s.Cards.Values.First(c=>c.OwnerId==s.Player.Id&&c.DefinitionId=="01086").Id;
            if(!s.Zones[Zone.Hand].Contains(aid)) Move(s,aid,Zone.Hand);
            var cost=s.Zones[Zone.Hand].First(id=>id!=aid);
            foreach(var target in new[]{partner.IdentityId,ally})
            {
                Check(e.PlayTargets(s,aid).Contains(target),"Partner target missing");
                var play=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,aid,target));
                var healed=k.Settle(Apply(play,new(CommandKind.PlayCard,s.Player.Id,aid,CardIds:[cost])));
                Check(healed.Players[1].Health==partner.MaxHealth-(target==ally?1:0)
                    &&healed.Cards[ally].Damage==(target==ally?0:1),"Only the chosen character heals, capped at max");
                Check(healed.CurrentPlayer==0&&healed.Player.Health==s.Player.Health,"Acting seat unchanged");
            }
            partner.Area=1;
            Check(!e.HealTargets(s).Contains(ally)&&!e.HealTargets(s).Contains(partner.IdentityId),"Other area excluded");
            partner.Area=null;partner.Eliminated=true;
            Check(!e.HealTargets(s).Contains(ally)&&!e.HealTargets(s).Contains(partner.IdentityId),"Eliminated seat excluded");
        });
        Test("setup: each player's identity, deck and hand are their own; both obligations in the encounter deck, both nemesis sets aside; hit points and threat limits per player",()=>
        {
            var s=e.Create("mp",7,setup:Two());
            Check(s.Players.Count==2&&Name(s,0)=="Peter Parker"&&Name(s,1)=="Jennifer Walters","Two players, alter-ego faces");
            Check(s.ZonesOf(0)[Zone.Identity].SequenceEqual([s.Players[0].IdentityId])&&s.ZonesOf(1)[Zone.Identity].SequenceEqual([s.Players[1].IdentityId]),"Each identity in its own zone");
            for(var p=0;p<2;p++)
            {
                var z=s.ZonesOf(p);
                Check(z[Zone.PlayerDeck].Concat(z[Zone.Hand]).All(c=>s.Cards[c].OwnerId==s.Players[p].Id)&&z[Zone.PlayerDeck].Count+z[Zone.Hand].Count==40,$"Player {p+1}: 40 own cards between deck and hand");
            }
            Check(s.ZonesOf(0)[Zone.Hand].Count==6&&s.ZonesOf(1)[Zone.Hand].Count==6,"Opening hands by alter-ego hand size");
            Check(new[]{"spider-man","she-hulk"}.Select(i=>e.Catalog.Identities[i].Obligation).All(o=>s.Zones[Zone.EncounterDeck].Any(c=>s.Cards[c].DefinitionId==o)),"Both obligations shuffled in");
            Check(s.Zones[Zone.SetAside].Any(c=>e.Definition(s,c).SetCode=="spider_man_nemesis")&&s.Zones[Zone.SetAside].Any(c=>e.Definition(s,c).SetCode=="she_hulk_nemesis"),"Both nemesis sets aside");
            var solo=e.Create("solo",7,setup:GameSetup.Default);
            Check(s.MainScheme.Limit==2*solo.MainScheme.Limit&&s.Villain.MaxHealth==2*solo.Villain.MaxHealth,"Threat limit and villain hit points per player");
            Check(s.Phase==Phase.Mulligan&&s.CurrentPlayer==0,"Player 1 mulligans first");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            Check(!e.Checkpoint(solo).Contains("\"Seats\"")&&e.Checkpoint(s).Contains("\"Seats\""),"A solo checkpoint carries no seats");
        });
        Test("mulligans and turns in player order; each player's commands, hand and limits are their own",()=>
        {
            var s=e.Create("mp",7,setup:Two());var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            s=Apply(s,new(CommandKind.Mulligan,p1,CardIds:[]));
            Check(s.Phase==Phase.Mulligan&&s.CurrentPlayer==1,"Then player 2 mulligans");
            k.Reject(s,new(CommandKind.Mulligan,p1,CardIds:[]));
            var replaced=s.ZonesOf(1)[Zone.Hand].Take(2).ToList();
            s=Apply(s,new(CommandKind.Mulligan,p2,CardIds:replaced));
            Check(replaced.All(c=>s.Cards[c].Zone==Zone.PlayerDiscard&&s.ZonesOf(1)[Zone.PlayerDiscard].Contains(c))&&s.ZonesOf(1)[Zone.Hand].Count==6,"Player 2 replaced 2 cards from their own deck");
            s=k.Settle(s);
            Check(s.Phase==Phase.Player&&s.CurrentPlayer==0,"Player 1's turn");
            s=Apply(s,new(CommandKind.ChangeForm,p1));while(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,p1,DecisionId:w.Id));
            Check(s.Players[0].Form==Form.Hero&&s.Players[1].Form==Form.AlterEgo,"Player 1 changed form");
            s=Apply(s,new(CommandKind.EndTurn,p1));s=k.Settle(s);
            Check(s.Phase==Phase.Player&&s.CurrentPlayer==1&&s.TurnUses.Count==0,"Player 2's turn, with fresh turn limits");
            Check(e.LegalActions(s).Any(a=>a.Kind==CommandKind.ChangeForm),"Player 2 may change form");
            Check(s.Zones[Zone.Hand].All(c=>s.Cards[c].OwnerId==p2),"Player 2 sees their own hand");
            k.Reject(s,new(CommandKind.EndTurn,p1));
            s=Apply(s,new(CommandKind.EndTurn,p2));
            Check(s.Phase==Phase.Discard&&s.CurrentPlayer==0,"Then the discard step, player 1 first");
        });
        Test("the first player chosen at setup (I9; RR Appendix II, step 3) mulligans and takes the first turn, then player order follows",()=>
        {
            var s=e.Create("mp",7,setup:Two() with {FirstPlayer=1});var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            Check(s.FirstPlayer==1&&s.Phase==Phase.Mulligan&&s.CurrentPlayer==1,"Player 2 holds the first player token and mulligans first");
            k.Reject(s,new(CommandKind.Mulligan,p1,CardIds:[]));
            s=Apply(s,new(CommandKind.Mulligan,p2,CardIds:[]));
            Check(s.Phase==Phase.Mulligan&&s.CurrentPlayer==0,"Then player 1");
            s=k.Settle(Apply(s,new(CommandKind.Mulligan,p1,CardIds:[])));
            Check(s.Phase==Phase.Player&&s.CurrentPlayer==1,"Player 2's turn first");
            s=k.Settle(Apply(s,new(CommandKind.EndTurn,p2)));
            Check(s.Phase==Phase.Player&&s.CurrentPlayer==0,"Then player 1's");
            Check(e.Checkpoint(s).Contains("\"FirstPlayer\":1")&&e.Checkpoint(Fresh(s))==e.Checkpoint(s),"The choice is saved with the setup");
            Check(!e.Checkpoint(e.Create("mp",7,setup:Two())).Contains("\"FirstPlayer\":1")&&!JsonSetup(Two()).Contains("FirstPlayer"),"The default (player 1) leaves the setup unchanged");
            try{e.Create("mp",7,setup:Two() with {FirstPlayer=2});Check(false,"A first player beyond the seats is refused");}catch(RuleViolation){}
            // Random: drawn from the seed after the shuffles, so the same seed draws the same player and the decks match.
            var drawn=Enumerable.Range(1,12).Select(seed=>e.Create("mp",(uint)seed,setup:Two() with {FirstPlayer=GameSetup.RandomFirstPlayer})).ToList();
            Check(drawn.All(r=>r.CurrentPlayer==r.FirstPlayer)&&drawn.Select(r=>r.FirstPlayer).Distinct().Count()==2,"A random first player, each seat drawn over 12 seeds, mulligans first");
            var again=e.Create("mp",3,setup:Two() with {FirstPlayer=GameSetup.RandomFirstPlayer});
            Check(again.FirstPlayer==drawn[2].FirstPlayer&&again.ZonesOf(0)[Zone.PlayerDeck].SequenceEqual(e.Create("mp",3,setup:Two()).ZonesOf(0)[Zone.PlayerDeck]),"The same seed draws the same first player, with the same deck order");
        });
        Test("discard step and villain phase per player: the villain and each player's minions activate against each player; one encounter card each; the first player token passes",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].AssignedTo=p2;s.Cards[minion].Status=new();
            s=Apply(s,new(CommandKind.EndTurn,p1));s=Apply(s,new(CommandKind.EndTurn,p2));
            var targets=new List<string>();var dealt=new List<string?>();var events=s.Events.Count;
            for(var i=0;i<400&&s.Phase!=Phase.GameOver&&!(s.Phase==Phase.Player&&s.Turn==2);i++)
            {
                if(s.Activation is {} a&&!targets.Contains(a.EnemyId+">"+a.TargetId))targets.Add(a.EnemyId+">"+a.TargetId);
                foreach(var c in s.Zones[Zone.DealtEncounter])if(!dealt.Contains(c+":"+s.Cards[c].AssignedTo))dealt.Add(c+":"+s.Cards[c].AssignedTo);
                if(s.Phase==Phase.Discard){s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));continue;}
                if(s.Acknowledgment is {} ack){if(ack.Kind=="EncounterCard")dealt.Add(ack.Cards.LastOrDefault()+":"+s.Player.Id);s=k.Ack(Fresh(s));continue;}
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));continue;}
                if(s.Window is {} w){s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));continue;}
                if(s.Decision is {IndirectAmount:not null}){s=k.AllocateIndirect(Fresh(s));continue;}
                if(s.Decision is {MinSelections:>1} multiple){s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:multiple.Id,ChoiceId:string.Join(',',multiple.Options.Take(multiple.MinSelections).Select(o=>o.Id))));continue;}
                if(s.Decision is {} d){s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:(d.Options.FirstOrDefault(o=>o.Value=="pass")??d.Options[0]).Id));continue;}
                break;
            }
            Check(s.Phase==Phase.Player&&s.Turn==2,"Round 2: "+s.Phase);
            var villain=s.Villain.CardId;
            Check(s.Events.Skip(events).Count(x=>x.Kind=="Activation"&&x.SourceId==villain)==2,"The villain activated once against each player");
            Check(targets.Any(t=>t.StartsWith(minion)&&t.EndsWith(s.Players[1].IdentityId))&&!targets.Any(t=>t.StartsWith(minion)&&t.EndsWith(s.Players[0].IdentityId)),"Shocker activated against player 2 only");
            Check(dealt.Count(x=>x!.EndsWith(":"+p1))>=1&&dealt.Count(x=>x!.EndsWith(":"+p2))>=1,"Each player revealed an encounter card as that player: "+string.Join(", ",dealt));
            Check(s.FirstPlayer==1&&s.CurrentPlayer==1,"The first player token passed to player 2, whose turn it is");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("each player's cards: costs paid from their own hand, allies in their own play area, readying in the discard step",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            s=Apply(s,new(CommandKind.EndTurn,p1));
            // From player 2's own deck: an ally and two cards to pay with.
            var deck=s.ZonesOf(1)[Zone.PlayerDeck];
            var ally=deck.First(c=>e.Definition(s,c).Type=="ally");var pay=deck.Where(c=>c!=ally&&e.Definition(s,c).Resources.Length>0).Take(e.Definition(s,ally).Cost).ToList();
            foreach(var c in pay.Prepend(ally))Move(s,c,Zone.Hand);
            Check(s.Cards[ally].OwnerId==p2&&s.ZonesOf(1)[Zone.Hand].Contains(ally)&&!s.ZonesOf(0)[Zone.Hand].Contains(ally),"Staged into player 2's hand");
            s=Apply(s,new(CommandKind.InitiatePlay,p2,ally));s=Apply(s,new(CommandKind.PlayCard,p2,ally,CardIds:pay));s=k.Settle(s);
            Check(s.ZonesOf(1)[Zone.Allies].Contains(ally)&&!s.ZonesOf(0)[Zone.Allies].Contains(ally)&&pay.All(c=>s.ZonesOf(1)[Zone.PlayerDiscard].Contains(c)),"The ally in player 2's play area, paid from player 2's hand");
            Exhaust(s,ally);
            s=Apply(s,new(CommandKind.EndTurn,p2));
            for(var i=0;i<4&&s.Phase==Phase.Discard;i++)s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));
            Check(s.Cards[ally].Ready,"Readied in player 2's discard step");
        });
        // M1.3: between players.
        void Test3(string name,Action run)=>tests.Add(("M1.3 "+name,()=>{run();return Task.CompletedTask;}));
        // A new card of player p (Kit.Put may move another player's copy).
        var staged=new HashSet<string>();
        string Give(GameState s,int p,string code,Zone zone)=>AsPlayer(s,p,()=>{var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);staged.Add(id);return id;});
        GameState Pass(GameState s){while(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));return s;}
        // Simple defaults (keep, pass, no defender, first option) until the condition holds; observe sees each state.
        GameState Until(GameState s,Func<GameState,bool> done,Action<GameState>? observe=null)
        {
            for(var i=0;i<400&&s.Phase!=Phase.GameOver;i++)
            {
                observe?.Invoke(s);
                if(done(s))return s;
                if(s.Phase==Phase.Discard&&s.Zones[Zone.Hand].Count>e.HandSize(s)){s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,s.Zones[Zone.Hand].First(c=>!staged.Contains(c))));continue;}
                if(s.Phase==Phase.Discard){s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));continue;}
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));continue;}
                if(s.Window is {} w){s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));continue;}
                if(s.Decision is {IndirectAmount:not null}){s=k.AllocateIndirect(Fresh(s));continue;}
                if(s.Decision is {MinSelections:>1} multiple){s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:multiple.Id,ChoiceId:string.Join(',',multiple.Options.Take(multiple.MinSelections).Select(o=>o.Id))));continue;}
                if(s.Decision is {} d){s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:(d.Options.FirstOrDefault(o=>o.Value=="pass")??d.Options[0]).Id));continue;}
                break;
            }
            Check(done(s),"Condition not reached: "+s.Phase);return s;
        }
        Test3("another player's hero or ally may defend: the attack resolves against the defender as that player, then play returns; responses after defending are the defender's",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;var hero1=s.Players[0].IdentityId;var hero2=s.Players[1].IdentityId;
            s=Pass(Apply(s,new(CommandKind.ChangeForm,p1)));s=Apply(s,new(CommandKind.EndTurn,p1));s=Pass(Apply(s,new(CommandKind.ChangeForm,p2)));
            var punch=Give(s,1,"01077",Zone.Hand);var ally=Give(s,1,"01075",Zone.Allies);
            s=Apply(s,new(CommandKind.EndTurn,p2));
            // Rhino attacks player 1: player 2's hero and ally may defend.
            s=Until(s,x=>x.Activation is {AwaitingDefender:true} a&&a.EnemyId==x.Villain.CardId);
            Check(s.CurrentPlayer==0,"The attack is against player 1");
            var defenders=e.Defenders(s);
            Check(defenders.IndexOf(hero1)==0&&defenders.Contains(hero2)&&defenders.Contains(ally)&&defenders[^1]=="none","Player 1's hero first, then player 2's ally and hero: "+string.Join(",",defenders));
            var health1=s.Players[0].Health;var health2=s.Players[1].Health;var attack=s.Activation!.Id;
            s=Apply(s,new(CommandKind.Defend,p1,TargetId:hero2,DecisionId:attack));
            Check(s.Activation?.DefenderId==hero2&&!s.Cards[hero2].Ready&&s.Cards[hero1].Ready,"She-Hulk defends and exhausts; Spider-Man stays ready");
            int amount=0,defense=0;var punchOffered=false;
            s=Until(s,x=>x.Activation?.Id!=attack,x=>{
                if(x.Activation is {} a&&a.Id==attack){amount=a.Amount;defense=a.Defense;Check(x.CurrentPlayer==1,"The defended attack resolves as player 2");}
            });
            Check(defense==2&&s.Players[1].Health==health2-Math.Max(0,amount-2)&&s.Players[0].Health==health1,$"Damage went to She-Hulk ({amount} - DEF 2), none to Spider-Man");
            // Then the villain attacks player 2: play returned to player 1 for the rest of their activation first.
            var otherPunch=false;
            void Punch(GameState x){if(x.Window is {Kind:WindowKind.HeroDefended}&&e.WindowOptions(x).Any(o=>o.CardId==punch)){if(x.CurrentPlayer==1)punchOffered=true;else otherPunch=true;}}
            s=Until(s,x=>x.Activation is {AwaitingDefender:true} a&&a.EnemyId==x.Villain.CardId,Punch);
            Check(punchOffered,"Player 2's Counter-Punch is offered after she defends");
            Check(s.CurrentPlayer==1&&e.Defenders(s).Contains(hero1)&&!e.Defenders(s).Contains(hero2),"The attack against player 2: Spider-Man may defend, the exhausted She-Hulk not");
            Check(s.Events.Count(x=>x.Kind=="Activation"&&x.SourceId==s.Villain.CardId)>=2,"The villain activated against player 1, then player 2");
            health1=s.Players[0].Health;health2=s.Players[1].Health;attack=s.Activation!.Id;
            s=Apply(s,new(CommandKind.Defend,p2,TargetId:hero1,DecisionId:attack));
            s=Until(s,x=>x.Activation?.Id!=attack,x=>{if(x.Activation is {} a&&a.Id==attack)amount=a.Amount;Punch(x);});
            Check(s.Players[0].Health==health1-Math.Max(0,amount-3)&&s.Players[1].Health==health2,$"Damage went to Spider-Man ({amount} - DEF 3)");
            s=Until(s,x=>x.Phase==Phase.Player&&x.Turn==2,Punch);
            Check(!otherPunch,"Player 2's Counter-Punch is not offered after Spider-Man defends");
            Check(s.CurrentPlayer==1&&s.FirstPlayer==1,"Round 2 begins with player 2");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test3("another player's events and abilities: offered in windows and resolved as that player; their forced abilities trigger; friendly bonuses stay with their player",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            var emergency=Give(s,1,"01085",Zone.Hand);var fury=Give(s,1,"01084",Zone.Allies);
            s=Apply(s,new(CommandKind.EndTurn,p1));s=Apply(s,new(CommandKind.EndTurn,p2));
            // Rhino schemes against player 1 (in alter-ego form): player 2's Emergency is offered.
            // The window asks player 1 first (who has nothing), then player 2, as player 2.
            s=Until(s,x=>x.Window is {Kind:WindowKind.VillainScheme}&&e.WindowOptions(x).Any(o=>o.CardId==emergency));
            var threat=s.Window!.Amount;
            Check(s.CurrentPlayer==1&&s.Window.Home==0&&e.WindowOptions(s).Single(o=>o.CardId==emergency).FromHand,"Player 2 is asked, with Emergency from their hand");
            var events=s.Events.Count;
            s=Apply(s,new(CommandKind.Interrupt,p2,emergency,DecisionId:s.Window.Id));
            Check(s.ZonesOf(1)[Zone.PlayerDiscard].Contains(emergency)&&!s.ZonesOf(0)[Zone.PlayerDiscard].Contains(emergency),"Played from player 2's hand to their discard pile");
            s=Until(s,x=>x.Events.Skip(events).Any(v=>v.Kind=="Threat"&&v.TargetId==x.MainScheme.CardId));
            Check(s.Events.Skip(events).First(v=>v.Kind=="Threat"&&v.TargetId==s.MainScheme.CardId).Amount==Math.Max(0,threat-1),$"1 less threat than {threat}");
            Check(s.CurrentPlayer==0||s.Activation is null,"Play returned to player 1");
            // Player 2's Nick Fury: "at the end of the round, discard him", as player 2.
            s=Until(s,x=>x.Phase==Phase.Player&&x.Turn==2);
            Check(s.ZonesOf(1)[Zone.PlayerDiscard].Contains(fury)&&!s.ZonesOf(1)[Zone.Allies].Contains(fury),"Player 2's Nick Fury discarded at the end of the round");
            // Lead from the Front: player 1's characters get +1 ATK, player 2's do not.
            var lead=Give(s,0,"01070",Zone.PlayerDiscard);var hero1=s.Players[0].IdentityId;var hero2=s.Players[1].IdentityId;
            var before1=AsPlayer(s,0,()=>e.Value(s,hero1,Stat.Attack));var before2=AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack));
            s.LastingEffects.Add(new(LastingKind.StatModifier,lead,1,Expiry.EndOfPhase,Stat:Stat.Attack,FriendlyCharacters:true));
            Check(AsPlayer(s,0,()=>e.Value(s,hero1,Stat.Attack))==before1+1&&AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack))==before2,"Lead from the Front: only the chosen player's characters (\"friendly\" itself reaches every player: D039)");
        });
        // M1.4: card text naming players.
        void Test4(string name,Action run)=>tests.Add(("M1.4 "+name,()=>{run();return Task.CompletedTask;}));
        GameState Reveal(GameState s,string code)=>e.RevealEncounter(s,s.Zones[Zone.EncounterDeck].FirstOrDefault(id=>s.Cards[id].DefinitionId==code)??k.Put(s,code,Zone.EncounterDeck));
        Test4("encounter cards: each player in player order as that player, each player's choice in turn, the first player, an obligation given to its player",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            s=Pass(Apply(s,new(CommandKind.ChangeForm,p1)));s=Apply(s,new(CommandKind.EndTurn,p1));s=Pass(Apply(s,new(CommandKind.ChangeForm,p2)));
            Check(s.CurrentPlayer==1&&s.FirstPlayer==0,"Player 2's turn");
            // Shocker: 1 damage to each hero.
            var health=s.Players.Select(p=>p.Health).ToList();
            s=k.Settle(Reveal(s,"01103"));
            Check(s.Players[0].Health==health[0]-1&&s.Players[1].Health==health[1]-1&&s.CurrentPlayer==1,"Shocker damaged each hero; play stays with player 2");
            // Invasive AI: each player discards the top 3 cards of their own deck.
            var decks=new[]{s.ZonesOf(0)[Zone.PlayerDeck].Count,s.ZonesOf(1)[Zone.PlayerDeck].Count};var discards=new[]{s.ZonesOf(0)[Zone.PlayerDiscard].Count,s.ZonesOf(1)[Zone.PlayerDiscard].Count};
            s=k.Settle(Reveal(s,"01149"));
            for(var i=0;i<2;i++)Check(s.ZonesOf(i)[Zone.PlayerDeck].Count==decks[i]-3&&s.ZonesOf(i)[Zone.PlayerDiscard].Count==discards[i]+3&&s.ZonesOf(i)[Zone.PlayerDiscard].All(c=>s.Cards[c].OwnerId==s.Players[i].Id),$"Player {i+1} discarded 3 of their own");
            // Under Attack: each player chooses, player 1 first, as that player; then play returns to player 2.
            s=Reveal(s,"01151");while(s.Decision is null&&(s.Window is not null||s.Acknowledgment is not null))s=s.Window is not null?Pass(s):k.Ack(Fresh(s));
            var scheme=s.Zones[Zone.SideSchemes].Single(c=>s.Cards[c].DefinitionId=="01151");var threat=s.Cards[scheme].Counters["threat"];
            Check(s.Decision is {} d1&&s.CurrentPlayer==0&&d1.OwnerId==p1,"Player 1 chooses first");s=k.Choose(s,"threat");
            Check(s.Decision is {} d2&&s.CurrentPlayer==1&&d2.OwnerId==p2,"Then player 2");s=k.Choose(s,"damage");
            s=k.Settle(s);
            Check(s.Cards[scheme].Counters["threat"]==threat+2&&s.Players[1].Health==health[1]-1-3&&s.CurrentPlayer==1,"2 threat from player 1, 3 damage to She-Hulk; player 2's turn again");
            // Player 1's obligation revealed on player 2's turn is resolved by player 1.
            var obligation=e.Catalog.Identities["spider-man"].Obligation;
            s=Reveal(s,obligation);while(s.Decision is null&&(s.Window is not null||s.Acknowledgment is not null))s=s.Window is not null?Pass(s):k.Ack(Fresh(s));
            Check(s.Decision is {} d3&&d3.OwnerId==p1&&s.CurrentPlayer==0,"Spider-Man's obligation asks player 1");
            s=k.Settle(s);Check(s.CurrentPlayer==1,"Then play returns to player 2");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            // The Masters of Evil: its minion engages the first player, whoever reveals it.
            var t=Start(Two("klaw","masters_of_evil"));t=Apply(t,new(CommandKind.EndTurn,t.Players[0].Id));
            Check(t.CurrentPlayer==1,"Player 2's turn");var before=t.Zones[Zone.Minions].ToList();
            t=k.Settle(Reveal(t,"01128"));
            var minion=t.Zones[Zone.Minions].Except(before).Single();
            Check(GameEngine.EngagedPlayer(t,minion)==t.Players[0],"The Masters of Evil's minion is engaged with the first player");
        });
        Test4("player cards: choose a player, under any player's control, an ally from another player's discard pile, a discount for one player",()=>
        {
            var s=Start();var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            // Avengers Mansion: player 1 chooses player 2, who draws.
            var mansion=Give(s,0,"01091",Zone.Supports);var hands=new[]{s.ZonesOf(0)[Zone.Hand].Count,s.ZonesOf(1)[Zone.Hand].Count};
            s=Apply(s,new(CommandKind.UseAbility,p1,mansion));
            Check(s.Decision is {} d&&d.Options.Select(o=>o.Value).SequenceEqual(["player:1","player:2"]),"Choose a player");
            s=k.Settle(k.Choose(s,"player:2"));
            Check(s.ZonesOf(0)[Zone.Hand].Count==hands[0]&&s.ZonesOf(1)[Zone.Hand].Count==hands[1]+1&&s.CurrentPlayer==0,"Player 2 drew; player 1 acts");
            // Helicarrier: player 2's next card costs 1 less, not player 1's.
            var heli=Give(s,0,"01092",Zone.Supports);
            s=k.Settle(k.Choose(Apply(s,new(CommandKind.UseAbility,p1,heli)),"player:2"));
            var mine=s.ZonesOf(0)[Zone.Hand].First(c=>e.Definition(s,c).Cost>0);var theirs=s.ZonesOf(1)[Zone.Hand].First(c=>e.Definition(s,c).Cost>0);
            Check(e.Cost(s,mine)==e.Definition(s,mine).Cost&&AsPlayer(s,1,()=>e.Cost(s,theirs))==e.Definition(s,theirs).Cost-1,"The discount is player 2's");
            // Combat Training, played by player 1 under player 2's control.
            var training=Give(s,0,"01057",Zone.Hand);var pay=new[]{Give(s,0,"01088",Zone.Hand),Give(s,0,"01088",Zone.Hand)}.ToList();
            var attack2=AsPlayer(s,1,()=>e.Value(s,s.Players[1].IdentityId,Stat.Attack));var attack1=e.Value(s,s.Players[0].IdentityId,Stat.Attack);
            s=Apply(Apply(s,new(CommandKind.InitiatePlay,p1,training)),new(CommandKind.PlayCard,p1,training,CardIds:pay));
            Check(s.Decision is {} c&&c.Options.Select(o=>o.Value).SequenceEqual(["player:1","player:2"]),"Choose the player who controls it");
            s=k.Settle(k.Choose(s,"player:2"));
            Check(s.ZonesOf(1)[Zone.Upgrades].Contains(training)&&s.Cards[training].OwnerId==p1&&s.Cards[training].ControllerId==p2,"In player 2's play area, owned by player 1");
            Check(AsPlayer(s,1,()=>e.Value(s,s.Players[1].IdentityId,Stat.Attack))==attack2+1&&e.Value(s,s.Players[0].IdentityId,Stat.Attack)==attack1,"Player 2's hero gets +1 ATK");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
            Move(s,training,Zone.PlayerDiscard);
            Check(s.ZonesOf(0)[Zone.PlayerDiscard].Contains(training)&&s.Cards[training].ControllerId is null,"Discarded to its owner's discard pile");
            // Make the Call: an ally from player 2's discard pile, put into play under player 1's control.
            var widow=Give(s,1,"01075",Zone.PlayerDiscard);var call=Give(s,0,"01071",Zone.Hand);var cost=new[]{Give(s,0,"01088",Zone.Hand),Give(s,0,"01088",Zone.Hand),Give(s,0,"01088",Zone.Hand)}.ToList();
            s=Apply(s,new(CommandKind.PlayCard,p1,call,widow));
            s=Apply(s,new(CommandKind.PlayCard,p1,widow,CardIds:cost));s=k.Settle(s);
            Check(s.ZonesOf(0)[Zone.Allies].Contains(widow)&&s.Cards[widow].ControllerId==p1&&s.Cards[widow].OwnerId==p2,"Black Widow under player 1's control");
            Move(s,widow,Zone.PlayerDiscard);
            Check(s.ZonesOf(1)[Zone.PlayerDiscard].Contains(widow),"She returns to player 2's discard pile");
        });
        // M1.5: Kang's separate game areas.
        GameState EndPhaseOf(GameState x){for(var i=0;i<4&&x.Phase==Phase.Player;i++){x=Until(x,y=>y.Window is null&&y.Decision is null&&y.Acknowledgment is null);if(x.Phase==Phase.Player)x=Apply(x,new(CommandKind.EndTurn,x.Player.Id));}return x;}
        void Test5(string name,Action run)=>tests.Add(("M1.5 "+name,()=>{run();return Task.CompletedTask;}));
        Test5("Kang: an environment is in every player's game area while they are split (RR v1.8 FAQ; Q3.3 E14)",()=>
        {
            var s=Start(Two("kang","streets_of_mayhem"));foreach(var p in s.Players){p.MaxHealth=60;p.Health=60;}
            s=Pass(Apply(s,new(CommandKind.ChangeForm,s.Players[0].Id)));AsPlayer(s,0,()=>{s.Villain.Health=0;});
            s.Counters["kang:advance-at-end"]=1;s=Until(EndPhaseOf(s),x=>x.Areas is not null);
            Check(s.Areas is {Count:2}&&s.Players[0].Area!=s.Players[1].Area,"Split into two areas");
            var environment=AsPlayer(s,0,()=>{var id=NextId(s);var code=e.Catalog.Definitions.Values.First(d=>d.Type=="environment"&&d.SetCode=="streets_of_mayhem").Id;s.Cards[id]=new(id,code,"encounter",Zone.Environments);s.Zones[Zone.Environments].Add(id);return id;});
            Check(AsPlayer(s,1,()=>s.Zones[Zone.Environments].Contains(environment)),"Player 2 sees player 1's environment");
        });
        Test5("Kang: each player's own game area with stage 3B and Kang (II); areas join when a Kang (II) falls; Kang (III) once all have joined",()=>
        {
            var s=Start(Two("kang","temporal"));var p1=s.Players[0].Id;var p2=s.Players[1].Id;
            // Undefended attacks for several rounds: the heroes are staged with plenty of hit points.
            foreach(var p in s.Players){p.MaxHealth=60;p.Health=60;}
            GameState Defeat(GameState x,int player)
            {
                // The player's villain at 1 hit point, without tough; their hero attacks it.
                AsPlayer(x,player,()=>{x.Villain.Health=1;x.Villain.Status.Tough=0;});
                for(var i=0;i<12;i++)
                {
                    x=Until(x,y=>y.Phase==Phase.Player&&y.Window is null&&y.Decision is null&&y.Acknowledgment is null);
                    if(x.CurrentPlayer==player)break;
                    x=Apply(x,new(CommandKind.EndTurn,x.Player.Id));
                }
                Check(x.Phase==Phase.Player&&x.CurrentPlayer==player,"Player "+(player+1)+"'s turn");
                if(x.Players[player].Form!=Form.Hero)x=Pass(Apply(x,new(CommandKind.ChangeForm,x.Player.Id)));
                // Ready, without statuses, and the villain without tough (staged).
                x.Cards[x.Player.IdentityId].Ready=true;x.Player.Status=new();x.Villain.Status.Tough=0;x.Villain.Health=1;
                return Until(Apply(x,new(CommandKind.Attack,x.Player.Id,TargetId:x.Villain.CardId)),y=>y.Window is null&&y.Decision is null&&y.Acknowledgment is null&&y.Activation is null);
            }
            GameState EndPhase(GameState x){for(var i=0;i<4&&x.Phase==Phase.Player;i++){x=Until(x,y=>y.Window is null&&y.Decision is null&&y.Acknowledgment is null);if(x.Phase==Phase.Player)x=Apply(x,new(CommandKind.EndTurn,x.Player.Id));}return x;}
            // Kang (I) falls on player 1's turn; at the end of the phase each player reveals their own stage 3A.
            s=Defeat(s,0);Check(s.Villain.Health==0&&s.Areas is null,"Kang (I) stays, defeated, until the end of the phase");
            s=EndPhase(s);s=Until(s,x=>x.Areas is not null);
            Check(s.Areas!.Count==2&&s.Players[0].Area==0&&s.Players[1].Area==1,"Two game areas, one for each player");
            var schemes=new[]{AsPlayer(s,0,()=>s.MainScheme.CardId),AsPlayer(s,1,()=>s.MainScheme.CardId)};var kangs=new[]{AsPlayer(s,0,()=>s.Villain.CardId),AsPlayer(s,1,()=>s.Villain.CardId)};
            Check(schemes.Distinct().Count()==2&&schemes.All(c=>e.Definition(s,c).Stage=="3B")&&kangs.All(c=>e.Definition(s,c).Stage=="II"),"Each area: its own stage 3B and Kang (II)");
            Check(AsPlayer(s,0,()=>s.Villain.MaxHealth)==e.Definition(s,kangs[0]).Health&&AsPlayer(s,0,()=>s.MainScheme.Limit)==e.Definition(s,schemes[0]).TargetThreat,"Hit points and threat limit for one player");
            Check(s.StoredMainScheme.CardId is {} central&&e.Definition(s,central).Id=="11008b","The Master of Time stays central");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip with game areas");
            // Each area is its own: minions, side schemes and villain.
            Check(!AsPlayer(s,0,()=>s.Zones[Zone.Minions].Intersect(s.ZonesOf(1)[Zone.Minions]).Any()),"Separate minions");
            // The villain phase: threat on each area's scheme; each Kang (II) activates against his own player.
            var threat=new[]{AsPlayer(s,0,()=>s.MainScheme.Threat),AsPlayer(s,1,()=>s.MainScheme.Threat)};var attackers=new HashSet<string>();
            s=Until(s,x=>x.Phase==Phase.Player&&x.Turn==2,x=>{if(x.Activation is {} a&&kangs.Contains(a.EnemyId))attackers.Add(a.EnemyId+">"+x.CurrentPlayer);});
            if(s.Areas is not null)Check(AsPlayer(s,0,()=>s.MainScheme.Threat)>threat[0]||AsPlayer(s,0,()=>s.MainScheme.CardId)!=schemes[0],"Threat on player 1's stage 3B");
            Check(!attackers.Any(a=>a==kangs[0]+">1"||a==kangs[1]+">0"),"Each Kang (II) activates only against his own player: "+string.Join(",",attackers));
            // Player 1 defeats their Kang (II): at the end of the phase they join player 2's game area.
            Check(s.Areas is {Count:2}&&s.Players.All(p=>!p.Eliminated),"Both still in their areas");
            s=Defeat(s,0);
            s=EndPhase(s);
            s=Until(s,x=>x.Players[0].Area!=0);
            Check(s.Players[0].Area==1&&s.Players[1].Area==1&&s.Areas![0].Closed&&s.Cards[kangs[0]].Zone==Zone.Removed&&s.Cards[schemes[0]].Zone==Zone.Removed,"Player 1 joined player 2's game area");
            Check(GameEngine.PlayerCount(s)==2,"Two players in that area");
            // Player 2's Kang (II) falls: everyone joins The Master of Time's area, which advances to Kang's Wrath.
            s=Defeat(s,1);s=EndPhase(s);s=Until(s,x=>x.Areas is null);
            Check(s.Players.All(p=>p.Area is null)&&e.Definition(s,s.MainScheme.CardId).Id=="11013b"&&e.Definition(s,s.Villain.CardId).Stage=="III","Kang's Wrath with Kang (III)");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip after joining");
        });
        Test5("Kang: when every player in a game area is defeated, its stage 3B is completed and the area joins another",()=>
        {
            var s=Start(Two("kang","temporal"));
            foreach(var p in s.Players){p.MaxHealth=60;p.Health=60;}
            s=Pass(Apply(s,new(CommandKind.ChangeForm,s.Players[0].Id)));
            AsPlayer(s,0,()=>{s.Villain.Health=0;});
            // Straight to stage 2A, as the end of the phase after Kang (I) falls would.
            s.Counters["kang:advance-at-end"]=1;s=Until(EndPhaseOf(s),x=>x.Areas is not null);
            var scheme=AsPlayer(s,0,()=>s.MainScheme.CardId);var dominions=s.Zones[Zone.SetAside].Count(c=>s.Cards[c].Counters.ContainsKey("kang:under-4a"));
            // The first Kang (II) attack against player 1, at 1 hit point, undefended.
            var kang=AsPlayer(s,0,()=>s.Villain.CardId);
            s=Until(s,x=>x.Activation is {AwaitingDefender:true} a&&a.EnemyId==kang);
            s.Players[0].Health=1;s.Players[0].Status=new();
            s=Until(Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id)),x=>x.Players[0].Eliminated);
            Check(s.Players[0].Eliminated&&s.Players[0].Area==1&&s.Areas![0].Closed&&s.Cards[scheme].Zone==Zone.Removed,"Player 1's area joined player 2's");
            Check(s.Zones[Zone.SetAside].Count(c=>s.Cards[c].Counters.ContainsKey("kang:under-4a"))==dominions+1,"Its stage 3B was completed: a Kang's Dominion under stage 4A");
        });
        Test5("Kang with two, three and four heroes plays through separate game areas (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            // Kang (I) already defeated: the end of the first phase sends each player to a game area of their own.
            GameState Prepare(GameState x){x.Villain.Health=0;x.Counters["kang:advance-at-end"]=1;return x;}
            foreach(var count in new[]{1,2,3})
                foreach(var difficulty in new[]{"standard","expert"})
                    foreach(var seed in Enumerable.Range(1,4).Select(i=>(uint)i))
                    {
                        var setup=new GameSetup("spider-man","spider-man-justice-core","kang",difficulty,["temporal"],Seats:[.. seats.Take(count)]);
                        var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/m1.5-fuzz-failures",prepare:Prepare);
                        Check(result.Passed,$"Kang +{count} {difficulty} seed {seed}: {result.Failure}");
                    }
        });
        Test("local multiplayer plays to a result with two, three and four heroes (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=new[]{
                Two(),Two("klaw","masters_of_evil"),Two("ultron","under_attack"),Two("wrecking-crew"),Two("kang","temporal"),Two("red-skull","hydra_assault","hydra_patrol"),
                new GameSetup("ant-man","ant-man-leadership","crossbones","standard",["hydra_assault","weap_master","legions_of_hydra"],Seats:[new("wasp","wasp-aggression"),new("scarlet-witch","scarlet-witch-justice")]),
                new GameSetup("thor","thor-aggression","zola","expert",["under_attack"],Seats:[new("doctor-strange","doctor-strange-protection"),new("hawkeye","hawkeye-leadership"),new("quicksilver","quicksilver-protection")])};
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/m1.1-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats!.Count} vs {setup.Scenario} seed {seed}: {result.Failure}");
                }
        });
    }
}
