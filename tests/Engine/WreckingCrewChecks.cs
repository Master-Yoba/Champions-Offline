using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C5.4: The Wrecking Crew (docs/rules/wrecking-crew-insert.md and printed card text).
static class WreckingCrewChecks
{
    static readonly string[] Keys = ["wrecker", "thunderball", "piledriver", "bulldozer"];
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(string difficulty="standard",string identity="spider-man",bool hero=true,uint seed=7)
        {var s=k.Start(k.Setup(identity,"wrecking-crew") with {Difficulty=difficulty},seed,hero);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=40;return s;}
        GameState Run(GameState s,params Effect[] effects)
        {s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Settle(GameState s,string defender="none")=>k.Settle(e.Restore(e.Checkpoint(s)),defender:defender);
        GameState Choose(GameState s,string value)=>k.Choose(e.Restore(e.Checkpoint(s)),value);
        EnemyState V(GameState s,string key)=>s.Villains.Single(v=>v.Key==key);
        string Scheme(GameState s,string key)=>s.Cards.Values.Single(c=>e.Definition(s,c.Id).Type=="side_scheme"&&e.Definition(s,c.Id).SetCode==key).Id;
        int Threat(GameState s,string key)=>s.Cards[Scheme(s,key)].Counters.GetValueOrDefault("threat");
        void SetThreat(GameState s,string key,int n)=>s.Cards[Scheme(s,key)].Counters["threat"]=n;
        // A card of this code from its villain's deck, keeping its deck tag.
        string Deck(GameState s,string code)=>s.Cards.Values.First(c=>c.DefinitionId==code&&c.Zone is Zone.EncounterDeck or Zone.EncounterDiscard).Id;
        string OnTop(GameState s,string code){var id=Deck(s,code);if(s.Cards[id].Zone!=Zone.EncounterDeck)Move(s,id,Zone.EncounterDeck);s.Zones[Zone.EncounterDeck].Remove(id);s.Zones[Zone.EncounterDeck].Insert(0,id);return id;}
        GameState Reveal(GameState s,string code)=>e.RevealEncounter(s,Deck(s,code));
        GameState Attack(GameState s,string target){s.Cards[s.Player.IdentityId].Ready=true;return Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target)));}
        const string Quiet="07008"; // Corrupt Prison Guard: no boost icons, no boost ability

        Test("setup: four villains by difficulty, signature side schemes in play, a deck each, no obligation or nemesis",()=>
        {
            foreach(var (difficulty,version) in new[]{("standard","A"),("expert","B")})
            {
                var s=Start(difficulty);
                Check(s.Villains.Select(v=>v.Key).SequenceEqual(Keys)&&s.Villain.Key=="wrecker","Villains in activation order; Wrecker active");
                Check(s.Villains.All(v=>e.Definition(s,v.CardId).Stage==version&&v.Health==e.Definition(s,v.CardId).Health&&s.Zones[Zone.Villain].Contains(v.CardId)),"Version "+version+" villains at full health");
                Check(Keys.Select(key=>Threat(s,key)).SequenceEqual([6,5,3,4])&&s.Zones[Zone.SideSchemes].Count==4,"Side schemes with printed starting threat");
                Check(Keys.All(key=>GameEngine.EncounterPile(s,Zone.EncounterDeck,key).Count()==15)&&GameEngine.EncounterPile(s,Zone.EncounterDeck,null).Count()==0,"Four 15-card decks and nothing else");
                Check(!s.Zones[Zone.SetAside].Any(id=>e.Definition(s,id).SetCode==e.Catalog.Identities["spider-man"].NemesisSet),"No nemesis set aside");
                Check(s.MainScheme.Threat==0&&s.MainScheme.Limit==6,"Breakout: 0 of 6 threat");
                e.Restore(e.Checkpoint(s));
            }
        });
        Test("a villain schemes onto his side scheme; Breakout adds 1 to each and moves the counter to the most threat",()=>
        {
            var s=Start(hero:false);OnTop(s,Quiet);
            s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,false));
            Check(Threat(s,"wrecker")==8&&s.MainScheme.Threat==0,"Wrecker's 2 threat on Day of Reckoning, none on Breakout");
            s=Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,s.MainScheme.CardId,1,Detail:"phase-start"));s=Settle(s);
            Check(s.MainScheme.Threat==1&&Keys.Select(key=>Threat(s,key)).SequenceEqual([9,6,4,5])&&s.Villain.Key=="wrecker","Each scheme +1; Wrecker has the most");
            SetThreat(s,"bulldozer",9);s=Run(s,new Effect(EffectKind.Chosen,s.MainScheme.CardId,Detail:"most"));
            Check(s.Decision is {} tie&&tie.Options.Count==2,"A tie asks the first player");
            s=Choose(s,V(s,"bulldozer").CardId);Check(s.Villain.Key=="bulldozer","Counter moved to the chosen villain");
        });
        Test("signature side schemes: at 10 or more threat the payoff resolves, then all but 3; they stay at 0 threat",()=>
        {
            var s=Start();var ally=k.Put(s,"01083",Zone.Allies);var hp=s.Player.Health;
            SetThreat(s,"wrecker",9);s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,Scheme(s,"wrecker"),1)));
            Check(s.Player.Health==hp-2&&s.Cards[ally].Damage==2&&s.Zones[Zone.Allies].Contains(ally),"Hard Hitter: 2 damage to each friendly character");Check(Threat(s,"wrecker")==3,"All but 3 removed");
            s=Start();SetThreat(s,"thunderball",8);s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,Scheme(s,"thunderball"),3)));
            Check(s.Player.Status.Stunned==1&&Threat(s,"thunderball")==3,"Gamma Blast stuns");
            s=Start();var cheap=k.Put(s,"01090",Zone.Supports);var pricey=k.Put(s,"01034",Zone.Supports);SetThreat(s,"piledriver",9);
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,Scheme(s,"piledriver"),1)));
            Check(s.Cards[pricey].Zone==Zone.PlayerDiscard&&s.Cards[cheap].Zone!=Zone.PlayerDiscard,"Pile Drive discards the highest cost");
            s=Start();var deck=s.Zones[Zone.PlayerDeck].Count;SetThreat(s,"bulldozer",9);s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.MainScheme.CardId,Scheme(s,"bulldozer"),1)));
            Check(s.Zones[Zone.PlayerDeck].Count==deck-10&&Threat(s,"bulldozer")==3,"Charge! discards the top 10");
            s=Start();SetThreat(s,"piledriver",1);s.Cards[s.Player.IdentityId].Ready=true;s=Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:Scheme(s,"piledriver"))));
            Check(Threat(s,"piledriver")==0&&s.Zones[Zone.SideSchemes].Contains(Scheme(s,"piledriver")),"Stays in play at 0 threat while Piledriver is in play");
        });
        Test("a defeated villain leaves with his side scheme; the counter goes to the most threat; defeating all four wins",()=>
        {
            var s=Start();var hostage=Deck(s,"07005");s=Settle(e.RevealEncounter(s,hostage));Check(s.Cards[hostage].AttachedTo==Scheme(s,"wrecker"),"Held Hostage on Wrecker's scheme");
            var wreckerScheme=Scheme(s,"wrecker");V(s,"wrecker").Health=1;s=Attack(s,V(s,"wrecker").CardId);
            Check(V(s,"wrecker").Defeated&&s.Cards[wreckerScheme].Zone==Zone.Removed&&s.Cards[hostage].Zone==Zone.EncounterDiscard,"Wrecker and Day of Reckoning leave; attachment discarded");
            Check(s.Villain.Key=="thunderball"&&s.Phase!=Phase.GameOver,"Counter to Thunderball (5 threat, the most)");
            e.Restore(e.Checkpoint(s));
            foreach(var key in new[]{"thunderball","piledriver","bulldozer"}){V(s,key).Health=1;s=Attack(s,V(s,key).CardId);if(key!="bulldozer")Check(V(s,key).Defeated&&s.Phase!=Phase.GameOver,key+" defeated");}
            Check(s.Phase==Phase.GameOver&&s.Result=="Victory","All four defeated: victory");
        });
        Test("villains: Wrecker +2 ATK undefended, Thunderball hits each character, Piledriver retaliates, Bulldozer's overkill",()=>
        {
            var s=Start();var hp=s.Player.Health;OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,true));
            Check(s.Player.Health==hp-4,"Undefended: 2 + 2");
            s=Start();hp=s.Player.Health;OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,true),defender:s.Player.IdentityId);
            Check(s.Player.Health==hp,"Defended by the hero (DEF 3): no bonus, no damage");
            s=Start();var ally=k.Put(s,"01083",Zone.Allies);hp=s.Player.Health;OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"thunderball").CardId,true));
            Check(s.Player.Health==hp-2&&s.Cards[ally].Damage==1,"Thunderball: 1 ATK, then 1 damage to each character you control");
            s=Start();hp=s.Player.Health;s=Attack(s,V(s,"piledriver").CardId);Check(s.Player.Health==hp-1&&V(s,"piledriver").Health==V(s,"piledriver").MaxHealth-2,"Retaliate 1");
            s=Start();ally=k.Put(s,"01002",Zone.Allies);hp=s.Player.Health;OnTop(s,Quiet);var allyHp=e.HitPoints(s,ally);
            s=Settle(e.ActivateEnemy(s,V(s,"bulldozer").CardId,true),defender:ally);
            Check(!s.Zones[Zone.Allies].Contains(ally)&&s.Player.Health==hp-(3-allyHp),$"Overkill: excess damage from the defending ally to the hero (allyHp={allyHp} inPlay={s.Zones[Zone.Allies].Contains(ally)} hp={s.Player.Health} was {hp})");
        });
        Test("Held Hostage: on the active villain's scheme, no thwarting it; its Hero Action makes that villain attack, then discards",()=>
        {
            var s=Start();s.Villain.Status.Tough=0;s.ActiveVillain=2;var hostage=Deck(s,"07021");s=Settle(e.RevealEncounter(s,hostage));
            var pile=Scheme(s,"piledriver");Check(s.Cards[hostage].AttachedTo==pile,"Attached to the active villain's (Piledriver's) scheme");
            var ally=k.Put(s,"01083",Zone.Allies);
            var thwart=e.LegalActions(s).Single(a=>a.Kind==CommandKind.Thwart);var allyThwart=e.LegalActions(s).Single(a=>a.Kind==CommandKind.AllyThwart);
            Check(!thwart.Targets!.Contains(pile)&&!allyThwart.Targets!.Contains(pile)&&thwart.Targets.Contains(Scheme(s,"wrecker")),"Hero and ally thwarts cannot target it");
            var rejected=e.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:pile));Check(!rejected.Accepted,"Direct thwart rejected");
            var hp=s.Player.Health;OnTop(s,"07037");s=Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,hostage)));
            Check(s.Player.Health==hp-2&&s.Cards[hostage].Zone==Zone.EncounterDiscard&&GameEngine.EncounterPile(s,Zone.EncounterDiscard,"thunderball").Contains(hostage),$"Piledriver attacks (2); card to Thunderball's discard pile (hp {s.Player.Health} was {hp}, zone {s.Cards[hostage].Zone}, pile {s.Cards[hostage].Pile}, events {string.Join(";",s.Events.TakeLast(8).Select(x=>x.Message))})");
        });
        Test("Escaped Convict boost moves the counter to the least threat; that villain attacks after, without a boost",()=>
        {
            var s=Start();var convict=OnTop(s,"07009");var boosts=s.Zones[Zone.EncounterDeck].Count;var hp=s.Player.Health;
            s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,true));
            Check(s.Villain.Key=="piledriver","Counter to Piledriver (3 threat, the least)");
            Check(s.Player.Health==hp-4-2&&s.Events.Count(x=>x.Kind=="Activation"&&x.SourceId==V(s,"piledriver").CardId)==1,"Wrecker's attack (2+2), then Piledriver's (2)");
            Check(s.Cards[convict].Zone==Zone.EncounterDiscard,"Boost card discarded");
        });
        Test("Buddy System reveals the top of the least-threat villain's deck, two cards for the last villain",()=>
        {
            var s=Start();var top=GameEngine.EncounterPile(s,Zone.EncounterDeck,"piledriver").First();s=Settle(Reveal(s,"07010"));
            Check(s.EncounterReveals.Contains(top)||s.Cards[top].Zone!=Zone.EncounterDeck,"Piledriver's top card revealed");
            s=Start();foreach(var key in new[]{"wrecker","thunderball","bulldozer"}){V(s,key).Health=1;s=Attack(s,V(s,key).CardId);}
            var two=GameEngine.EncounterPile(s,Zone.EncounterDeck,"piledriver").Take(2).ToList();s=Settle(Reveal(s,"07039"));
            Check(two.All(c=>s.Cards[c].Zone!=Zone.EncounterDeck),"Only villain left: top 2 revealed");
        });
        Test("Chaos in the Prison, Get Wrecked! and I've Been Waiting For This!",()=>
        {
            var s=Start();var chaos=Deck(s,"07011");s=Settle(e.RevealEncounter(s,chaos));Check(s.Events.Any(x=>x.Kind=="Surge"&&x.SourceId==chaos),"No upgrades: surge");
            s=Start();k.Put(s,"01008",Zone.Upgrades);k.Put(s,"01007",Zone.Upgrades);s=e.RevealEncounter(s,Deck(s,"07026"));while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Decision is {} d&&d.Options.Count==3,$"Discard either upgrade or place 2 threat ({s.Decision?.Options.Count} {s.Decision?.Prompt} surge={s.Events.Any(x=>x.Kind=="Surge")} window={s.Window?.Kind} ack={s.Acknowledgment?.Kind})");s=Settle(Choose(s,"threat"));Check(Threat(s,"wrecker")==8,"2 threat on the active villain's scheme");
            s=Start();var hp=s.Player.Health;OnTop(s,Quiet);s=Settle(Reveal(s,"07013"));Check(s.Events.Any(x=>x.Kind=="Activation"&&x.SourceId==V(s,"piledriver").CardId)&&s.Player.Health==hp-2,"Hero: the least-threat villain attacks");
            s=Start(hero:false);OnTop(s,Quiet);s=Settle(Reveal(s,"07028"));Check(Threat(s,"wrecker")==8,"Alter-ego: the most-threat villain (Wrecker) schemes");
            s=Start();V(s,"wrecker").Health-=5;s=Settle(Reveal(s,"07014"));Check(V(s,"wrecker").Health==V(s,"wrecker").MaxHealth-2&&V(s,"wrecker").Status.Tough==1,"Heals 3, tough");
            s=Start();OnTop(s,"07014");var pileBefore=Threat(s,"piledriver");s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,true));
            Check(s.Villain.Key=="piledriver"&&Threat(s,"piledriver")>pileBefore,"Boost: counter to Piledriver, who schemes");
        });
        Test("Wrecker's cards: Magic Crowbar, Wrecker's Command, Crowbar Toss, Mystical Link, You're Dead Meat!",()=>
        {
            var s=Start();s=Settle(Reveal(s,"07006"));var crowbar=s.Cards.Values.Single(c=>c.DefinitionId=="07006").Id;
            Check(s.Cards[crowbar].AttachedTo==V(s,"wrecker").CardId&&e.Value(s,V(s,"wrecker").CardId,Stat.Attack)==3,"Attached to Wrecker: +1 ATK");
            OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,true),defender:s.Player.IdentityId);Check(Threat(s,"piledriver")==4,"After Wrecker attacks: 1 threat on the least-threat scheme");
            k.Put(s,"01090",Zone.Hand);s.Cards[s.Player.IdentityId].Ready=true;s=Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,crowbar)));
            Check(s.Cards[crowbar].Zone==Zone.EncounterDiscard&&!s.Cards[s.Player.IdentityId].Ready,"Hero Action: exhaust and random discard remove it");
            s=Start(hero:false);s=Settle(Reveal(s,"07007"));OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"wrecker").CardId,false));
            Check(Threat(s,"wrecker")==9&&Threat(s,"thunderball")==6&&Threat(s,"piledriver")==4&&Threat(s,"bulldozer")==5,"Wrecker's Command: SCH +1, then 1 on each other scheme");
            s=Start();var hp=s.Player.Health;OnTop(s,Quiet);s=Settle(Reveal(s,"07012"));Check(s.Player.Health==hp-4&&s.Villain.Key=="piledriver","Crowbar Toss: Wrecker attacks, counter to the least");
            s=Start();s=Settle(Reveal(s,"07015"));Check(Keys.Select(key=>Threat(s,key)).SequenceEqual([8,7,5,6]),"Mystical Link: 2 on each scheme");
            s=Start();OnTop(s,"07015");s=e.ActivateEnemy(s,V(s,"wrecker").CardId,true);while(s.Activation?.AwaitingDefender!=true)s=s.Decision is not null?Choose(s,"pass"):k.Ack(s);s=k.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            while(s.Decision is null&&s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Decision?.Options.Count==2,"Boost: +3 ATK or 2 threat on Wrecker's scheme");hp=s.Player.Health;s=Settle(Choose(s,"threat"));Check(Threat(s,"wrecker")==8&&s.Player.Health==hp-4,"Threat chosen: no ATK bonus");
            s=Start();var weak=k.Put(s,"01002",Zone.Allies);s.Cards[weak].Damage=e.HitPoints(s,weak)-1;s=Settle(Reveal(s,"07016"));
            Check(!s.Zones[Zone.Allies].Contains(weak)&&Threat(s,"wrecker")==9,"Dead Meat defeats the weakest; 3 threat on Wrecker's scheme");
        });
        Test("Thunderball's cards: Ball and Chain, Radioactive Buildup, Energy Projectiles, Lightning Blast, Tactical Prowess",()=>
        {
            var s=Start();s=Settle(Reveal(s,"07020"));OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"thunderball").CardId,true),defender:s.Player.IdentityId);
            Check(s.MainScheme.Threat==1,"Ball and Chain: 1 threat on the main scheme after Thunderball attacks");
            s=Start();var ally=k.Put(s,"01002",Zone.Allies);s=Settle(Reveal(s,"07022"));var buildup=s.Cards.Values.Single(c=>c.DefinitionId=="07022").Id;
            OnTop(s,Quiet);var allyHp=e.HitPoints(s,ally);s=Settle(e.ActivateEnemy(s,V(s,"thunderball").CardId,true),defender:ally);
            Check(Threat(s,"thunderball")==5+(4-allyHp)&&s.Cards[buildup].Zone==Zone.EncounterDiscard,"Excess damage becomes threat on Thunderstruck; then discarded");
            s=Start();ally=k.Put(s,"01083",Zone.Allies);var hp=s.Player.Health;s=Settle(Reveal(s,"07027"));Check(s.Player.Health==hp-1&&s.Cards[ally].Damage==1,"Energy Projectiles: 1 to each");
            s=Start(hero:false);s=Settle(Reveal(s,"07030"));Check(Threat(s,"wrecker")==9,"Lightning Blast AE: 3 on the most-threat scheme");
            s=Start();hp=s.Player.Health;OnTop(s,Quiet);s=Settle(Reveal(s,"07030"));Check(s.Player.Health==hp-2&&Threat(s,"thunderball")==8,"Hero: Thunderball attacks undefended (1, then 1 to each character), 3 on his scheme");
            s=Start();var prowess=Deck(s,"07031");s=Settle(e.RevealEncounter(s,prowess));
            Check(Threat(s,"piledriver")==0&&Threat(s,"wrecker")==9&&s.Events.Any(x=>x.Kind=="Surge"&&x.SourceId==prowess),"3 moved from Pile It On! to Day of Reckoning (9 < 10): surge");
            s=Start();SetThreat(s,"wrecker",8);var hp2=s.Player.Health;prowess=Deck(s,"07031");s=Settle(e.RevealEncounter(s,prowess));
            Check(Threat(s,"wrecker")==3&&s.Player.Health==hp2-2&&!s.Events.Any(x=>x.Kind=="Surge"&&x.SourceId==prowess),"11 threat triggers Hard Hitter: no surge");
        });
        Test("Piledriver's cards: Distracting Taunts, Oversized Hands, Escape Plan, Pummel, Uncanny Resilience",()=>
        {
            var s=Start();var max=V(s,"piledriver").MaxHealth;s=Settle(Reveal(s,"07035"));var taunts=s.Cards.Values.First(c=>c.DefinitionId=="07035"&&c.Zone==Zone.Attachments).Id;
            Check(V(s,"piledriver").MaxHealth==max+3&&V(s,"piledriver").Health==max+3,"+3 hit points");
            Check(e.EnemyTargets(s,true).Where(id=>GameEngine.IsVillain(s,id)).SequenceEqual([V(s,"piledriver").CardId]),"Only Piledriver can be attacked");
            var p1=k.Put(s,"01090",Zone.Hand);var p2=k.Put(s,"01088",Zone.Hand);s=k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:V(s,"piledriver").CardId));
            while(s.Window is null&&s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.HeroAttackResolved&&e.InterruptOptions(s).Contains(taunts),"Response offered after attacking Piledriver");
            var one=k.Put(s,"06003",Zone.Hand);// one physical: with an energy card, only one of the two resources is physical
            k.Reject(s,new(CommandKind.Interrupt,s.Player.Id,taunts,CardIds:[one,p2],DecisionId:s.Window!.Id));
            s=Settle(k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,taunts,CardIds:[p1,p2],DecisionId:s.Window!.Id)));
            Check(s.Cards[taunts].Zone==Zone.EncounterDiscard&&V(s,"piledriver").MaxHealth==max,"Discarded; hit points back");
            s=Start();var cheap=k.Put(s,"01090",Zone.Supports);var pricey=k.Put(s,"01034",Zone.Supports);s=Settle(Reveal(s,"07042"));Check(s.Cards[pricey].Zone==Zone.PlayerDiscard&&s.Cards[cheap].Zone==Zone.Supports,"Oversized Hands: highest-cost support");
            s=Start();s=Settle(Reveal(s,"07042"));Check(Threat(s,"wrecker")==8,"No support: 2 threat on the active villain's scheme");
            s=Start();s=Settle(Reveal(s,"07043"));Check(s.Player.Status.Confused==1,"Escape Plan: confused");
            s.Player.Status.Confused=1;OnTop(s,Quiet);s=Settle(Reveal(s,"07043"));Check(Threat(s,"piledriver")==5,"Already confused: Piledriver schemes (boost from the active villain's deck)");
            s=Start();V(s,"piledriver").Status.Tough=1;var hp=s.Player.Health;OnTop(s,Quiet);s=Settle(Reveal(s,"07044"));Check(s.Player.Health==hp-4,"Pummel: tough Piledriver attacks for 2+2");
            s=Start();V(s,"bulldozer").Status.Stunned=1;s=Settle(Reveal(s,"07045"));Check(V(s,"bulldozer").Status.Stunned==0,"Uncanny Resilience clears statuses");
            s=Start();var resilience=Deck(s,"07045");s=Settle(e.RevealEncounter(s,resilience));Check(s.Events.Any(x=>x.Kind=="Surge"&&x.SourceId==resilience),"Nothing removed: surge");
        });
        Test("Bulldozer's cards: Helmet, Ramming Speed, Bull Rush, Headbutt, Leading the Charge",()=>
        {
            var s=Start();s=Settle(Reveal(s,"07049"));var deck=s.Zones[Zone.PlayerDeck].Count;OnTop(s,Quiet);s=Settle(e.ActivateEnemy(s,V(s,"bulldozer").CardId,true));
            Check(s.Zones[Zone.PlayerDeck].Count==deck-4,"Helmet: ATK 4 undefended, discard 4 from the deck");
            s=Start();var ally=k.Put(s,"01083",Zone.Allies);s=Settle(Reveal(s,"07051"));OnTop(s,Quiet);s=e.ActivateEnemy(s,V(s,"bulldozer").CardId,true);
            Check(e.Defenders(s).SequenceEqual([ally]),"Ramming Speed: must defend with an ally");
            s=Start(hero:false);deck=s.Zones[Zone.PlayerDeck].Count;OnTop(s,Quiet);s=Settle(Reveal(s,"07055"));Check(Threat(s,"bulldozer")==5&&s.Zones[Zone.PlayerDeck].Count==deck-1,"Bull Rush AE: 1 threat, discard 1");
            s=Start();var card=k.Put(s,"01034",Zone.Hand);var hp=s.Player.Health;s=Settle(Reveal(s,"07058"));Check(s.Player.Health==hp-e.Definition(s,card).Cost,"Headbutt: damage equal to the printed cost");
            s=Start();deck=s.Zones[Zone.PlayerDeck].Count;s=Settle(Reveal(s,"07059"));Check(s.Zones[Zone.PlayerDeck].Count==deck-3&&Threat(s,"bulldozer")>4,"Leading the Charge: discard 3 (Bulldozer's ATK), threat per card type");
        });
        Test("a tied counter move survives checkpoint restore",()=>
        {
            var s=Start();SetThreat(s,"thunderball",6);s=Run(s,new Effect(EffectKind.Chosen,s.MainScheme.CardId,Detail:"most"));
            var restored=e.Restore(e.Checkpoint(s));Check(e.Checkpoint(restored)==e.Checkpoint(s)&&restored.Decision?.Options.Count==2,"Pending tie restored");
            Check(Choose(restored,V(s,"thunderball").CardId).Villain.Key=="thunderball","Restored choice moves the counter");
        });
    }
}
