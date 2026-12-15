using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Q2: the live game's changelog fixes read as test leads (docs/rules/live-changelog-cases.md). Each check is named by
// its case; the expectation comes from the printed card, the Rules Reference v1.8 and the official rulings, never from
// the live game (D030).
static class LiveCaseChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("Q2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(string identity,string scenario="rhino",bool hero=true){var s=k.Start(k.Setup(identity,scenario),5,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        // Settle, taking the named option whenever a decision offers it (optional responses, a scheme to thwart).
        GameState SettleWith(GameState s,params string[] values)=>k.Settle(Fresh(s),choose:x=>values.FirstOrDefault(v=>x.Decision!.Options.Any(o=>o.Value==v)));
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        GameState Interrupt(GameState s,string? id,List<string>? paid=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id));
        string Card(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        // Core basics, each printing two resources of one type: 01088 energy, 01089 mental, 01090 physical.
        List<string> Pay(GameState s,int n,string code="01090")=>Enumerable.Range(0,n).Select(_=>Card(s,code,Zone.Hand)).ToList();
        string Hero(GameState s)=>s.Player.IdentityId;
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        // Threat on every scheme in play: the main scheme and each side scheme.
        int Threat(GameState s)=>s.MainScheme.Threat+s.Cards.Values.Where(c=>c.Zone==Zone.SideSchemes).Sum(c=>c.Counters.GetValueOrDefault("threat"));

        Test("LC-01 Toe to Toe: the provoked attack stuns you, the 5 damage is still dealt and the stun waits for your next attack",()=>
        {
            var s=Start("hulk");var toe=k.Put(s,"10015",Zone.Hand);var scorpion=k.Put(s,"02038",Zone.Minions);var hp=e.Definition(s,scorpion).Health;
            s=Settle(Play(s,toe,Pay(s,1),scorpion));
            Check(s.Player.Status.Stunned==1,"Scorpion's attack damaged and stunned Hulk");
            Check(s.Cards[scorpion].Zone!=Zone.Minions||s.Cards[scorpion].Damage==5,"Then 5 damage to Scorpion ("+hp+" hit points)");
        });
        Test("LC-02 Heroic Strike and Superhuman Strength stun the next villain stage when the damage defeats a stage (RR Villain Defeat; FFG ruling 34, Nov 2024)",()=>
        {
            var s=Start("captain-america");s.Villain.Health=3;var strike=k.Put(s,"03004",Zone.Hand);var first=s.Villain.CardId;
            s=Settle(Play(s,strike,Pay(s,3),s.Villain.CardId));
            Check(s.Villain.CardId!=first&&s.Villain.Status.Stunned==1,"Rhino II is stunned");
            s=Start("captain-america");var minion=k.Put(s,"01101",Zone.Minions);strike=k.Put(s,"03004",Zone.Hand);
            s=Settle(Play(s,strike,Pay(s,3),minion));Check(s.Cards[minion].Zone!=Zone.Minions&&s.Villain.Status.Stunned==0,"A defeated minion: nothing is stunned");
            s=Start("she-hulk");s.Villain.Health=3;var strength=k.Put(s,"01028",Zone.Upgrades);first=s.Villain.CardId;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.CardId!=first&&s.Villain.Status.Stunned==1&&s.Cards[strength].Zone==Zone.PlayerDiscard,"Superhuman Strength stuns Rhino II");
        });
        Test("LC-03 Brute Force gives piercing to basic attacks only, not to attack events",()=>
        {
            var s=Start("quicksilver");var brute=k.Put(s,"14029",Zone.Upgrades);var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Status.Tough=1;
            var haymaker=k.Put(s,"01087",Zone.Hand);s=Settle(Play(s,haymaker,Pay(s,2),minion));
            Check(s.Cards[minion].Status.Tough==0&&s.Cards[minion].Damage==0&&s.Cards[brute].Zone==Zone.Upgrades,"Tough absorbs Haymaker's damage; Brute Force stays");
        });
        Test("LC-04 Immovable Object gives retaliate to Hulk only",()=>
        {
            var s=Start("hulk");k.Put(s,"10010",Zone.Upgrades);var ally=k.Put(s,"10011",Zone.Allies);
            Check(e.KeywordValue(s,Hero(s),Keyword.Retaliate)==1&&e.KeywordValue(s,ally,Keyword.Retaliate)==0,"Retaliate 1 on Hulk, none on his ally");
        });
        Test("LC-05 Need for Speed: removing it needs a ready Pietro Maximoff, removes it from the game and exhausts him",()=>
        {
            var s=Start("quicksilver",hero:false);var need=k.Put(s,"14024",Zone.Resolving);
            s=Run(s,new Effect(EffectKind.WhenRevealed,need));Check(s.Decision?.Options.Any(o=>o.Value=="remove")==true,"Offered with Pietro ready");
            s=Settle(Choose(s,"remove"));Check(s.Cards[need].Zone==Zone.Removed&&!s.Cards[Hero(s)].Ready,"Removed from the game, Pietro exhausted");
            s=Start("quicksilver",hero:false);s.Cards[Hero(s)].Ready=false;need=k.Put(s,"14024",Zone.Resolving);
            s=Run(s,new Effect(EffectKind.WhenRevealed,need));Check(s.Decision?.Options.All(o=>o.Value!="remove")==true,"An exhausted Pietro cannot be exhausted to remove it");
        });
        Test("LC-07 Covert Ops and the Spider-Woman ally confuse the active villain of The Wrecking Crew; Covert Ops confuses with no threat in play",()=>
        {
            var s=Start("black-widow","wrecking-crew");s.ActiveVillain=2;var ops=k.Put(s,"08003",Zone.Hand);
            s=Settle(Play(s,ops,Pay(s,3)));Check(s.Villains[2].Status.Confused==1&&s.Villains.Where((v,i)=>i!=2).All(v=>v.Status.Confused==0),"Only the active villain is confused");
            s=Start("captain-marvel","wrecking-crew");s.ActiveVillain=1;var woman=k.Put(s,"01011",Zone.Hand);
            s=SettleWith(Play(s,woman,Pay(s,e.Definition(s,woman).Cost)),"use");
            Check(s.Villains[1].Status.Confused==1&&s.Villains.Where((v,i)=>i!=1).All(v=>v.Status.Confused==0),"Spider-Woman confuses the active villain");
        });
        Test("LC-08 Stealth Strike removes 2 threat only when its attack defeats the target, a Wrecking Crew villain included",()=>
        {
            var s=Start("black-widow","wrecking-crew");s.MainScheme.Threat=5;var target=s.Villains[1];target.Health=2;var strike=k.Put(s,"08013",Zone.Hand);
            s=SettleWith(Play(s,strike,Pay(s,3),target.CardId),s.MainScheme.CardId);Check(s.MainScheme.Threat==3,"Defeated: 2 threat removed from the main scheme");
            s=Start("black-widow","wrecking-crew");s.MainScheme.Threat=5;strike=k.Put(s,"08013",Zone.Hand);var before=Threat(s);
            s=Settle(Play(s,strike,Pay(s,3),s.Villains[1].CardId));Check(Threat(s)==before,"Not defeated: no threat removed");
        });
        Test("LC-09 Attacrobatics cancels a boost card's icons while The Red House keeps Red Skull from taking damage, and deals none",()=>
        {
            var s=Start("black-widow","red-skull");var acro=k.Put(s,"08006",Zone.Upgrades);var hp=s.Villain.Health;
            Check(s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="04139"),"The Red House in play");
            k.Top(s,Zone.EncounterDeck,"01101");s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
            Check(s.Window?.Kind==WindowKind.BoostRevealed&&e.InterruptOptions(s).Contains(acro),"Offered on the boost card");
            var attack=s.Activation!.Amount;s=Interrupt(s,acro);Check(s.Villain.Health==hp&&s.Activation!.Amount==attack,"Icons cancelled, no damage to Red Skull");
        });
        Test("LC-10 Rapid Response is a Hero Response: not offered in alter-ego form (the hero-form return: C5.6 Black Widow checks)",()=>
        {
            foreach(var hero in new[]{false,true})
            {
                var s=Start("black-widow",hero:hero);var rapid=k.Put(s,"08031",Zone.Upgrades);var ally=k.Put(s,"08012",Zone.Allies);
                s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,ally,5));
                for(var i=0;i<5&&s.Decision is null&&s.Window is not null;i++)s=Interrupt(s,null);
                Check((s.Decision?.Options.Any(o=>o.Value=="return")==true)==hero,hero?"Offered to Black Widow":"Not offered to Natasha Romanoff");
                if(!hero)Check(s.Cards[rapid].Zone==Zone.Upgrades&&s.Cards[ally].Zone==Zone.PlayerDiscard,"Rapid Response stays; the ally stays defeated");
            }
        });
        Test("LC-11 Counterintelligence prevents the threat Assault on NORAD's Forced Response places",()=>
        {
            var s=Start("black-widow","ultron",hero:false);var counter=k.Put(s,"08017",Zone.Upgrades);
            var old=s.MainScheme.CardId;var norad=k.Put(s,"01138b",Zone.MainScheme);Move(s,old,Zone.Removed);s.MainScheme.CardId=norad;var threat=s.MainScheme.Threat;
            s=Choose(Run(s,new Effect(EffectKind.Chosen,norad,Detail:"choice")),"threat");
            Check(s.Window?.Kind==WindowKind.ThreatPlacement&&e.InterruptOptions(s).Contains(counter),"Offered on NORAD's 2 threat");
            s=Settle(Interrupt(s,counter));Check(s.MainScheme.Threat==threat&&s.Cards[counter].Zone==Zone.PlayerDiscard,"All 2 prevented");
        });
        Test("LC-12 Warning and Energy Barrier answer damage that is not an attack (a treachery's damage, retaliate)",()=>
        {
            var s=Start("ms-marvel");var barrier=k.Put(s,"05017",Zone.Upgrades);s.Cards[barrier].Counters["reflection"]=3;var warning=k.Put(s,"09021",Zone.Hand);
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,Hero(s),3));
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(barrier)&&e.InterruptOptions(s).Contains(warning),"Both offered on direct damage");
            s=Start("ms-marvel");barrier=k.Put(s,"05017",Zone.Upgrades);s.Cards[barrier].Counters["reflection"]=3;var modok=k.Put(s,"01184",Zone.Minions);
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:modok));
            for(var i=0;i<10&&!(s.Window is not null&&e.InterruptOptions(s).Contains(barrier));i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(barrier),"Energy Barrier offered on M.O.D.O.K.'s retaliate");
        });
        Test("LC-13 Side Step's 1 damage goes to the minion whose attack it prevents",()=>
        {
            var s=Start("quicksilver");var step=k.Put(s,"14015",Zone.Hand);var energy=Pay(s,1,"01088")[0];var minion=k.Put(s,"01103",Zone.Minions);var vhp=s.Villain.Health;
            s=e.BeginAttack(Fresh(s),minion,3);
            for(var i=0;i<10&&!(s.Window is {Kind:WindowKind.AttackDamage}&&e.InterruptOptions(s).Contains(step));i++)s=s.Window is not null?Interrupt(s,null):s;
            s=Settle(Interrupt(s,step,[energy]));Check(s.Cards[minion].Damage==1&&s.Villain.Health==vhp,"The attacking minion takes 1, not the villain");
        });
        Test("LC-16 Lockjaw played from the discard pile takes Helicarrier's reduction",()=>
        {
            var s=Start("ms-marvel");var heli=k.Put(s,"01092",Zone.Supports);var dog=k.Put(s,"05018",Zone.PlayerDiscard);var cost=e.Definition(s,dog).Cost;Pay(s,cost);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,heli));s=SettleWith(s,s.Player.Id);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,dog));Check(s.Payment?.Cost==cost-1,"Costs "+(cost-1)+", not "+cost+": "+s.Payment?.Cost);
        });
        Test("LC-15 Pym Particles' and Wiccan's responses can be declined (RR Response)",()=>
        {
            var s=Start("ant-man");var pym=k.Put(s,"12006",Zone.Hand);var haymaker=k.Put(s,"01087",Zone.Hand);s.Villain.Status=new();var deck=s.Zones[Zone.PlayerDeck].Count;var health=s.Player.Health;
            s=Settle(Play(s,haymaker,[pym,Pay(s,1)[0]],s.Villain.CardId));
            Check(s.Zones[Zone.PlayerDeck].Count==deck&&s.Player.Health==health,"Declined: no draw, no heal");
            s=Start("ant-man");pym=k.Put(s,"12006",Zone.Hand);haymaker=k.Put(s,"01087",Zone.Hand);s.Villain.Status=new();deck=s.Zones[Zone.PlayerDeck].Count;
            s=SettleWith(Play(s,haymaker,[pym,Pay(s,1)[0]],s.Villain.CardId),"use");Check(s.Zones[Zone.PlayerDeck].Count==deck-1,"Accepted in Tiny form: drew 1");
            s=Start("scarlet-witch");s.MainScheme.Threat=5;var wiccan=k.Put(s,"15011",Zone.Allies);s.Villain.Status=new();var top=k.Top(s,Zone.EncounterDeck,"01111");
            s=Settle(Apply(s,new(CommandKind.AllyThwart,s.Player.Id,wiccan,s.MainScheme.CardId)));
            Check(s.Cards[top].Zone==Zone.EncounterDeck,"Declined: the encounter deck is untouched");
        });
        Test("LC-17 The Iron Man ally's reduction applies to upgrades played onto him, the player picking the ally",()=>
        {
            var s=Start("ant-man");var iron=k.Put(s,"09039",Zone.Allies);var other=k.Put(s,"12013",Zone.Allies);var suit=k.Put(s,"12018",Zone.Hand);var cost=e.Definition(s,suit).Cost;Pay(s,cost);
            Check(e.PlayTargets(s,suit).Contains(iron)&&e.PlayTargets(s,suit).Contains(other),"Either ally can be chosen");
            var on=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,suit,iron));var off=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,suit,other));
            Check((on.Payment?.Cost??0)==Math.Max(0,cost-1)&&(off.Payment?.Cost??0)==cost,"Onto Iron Man: "+on.Payment?.Cost+"; onto Ronin: "+off.Payment?.Cost);
        });
        Test("LC-18 Jarnbjorn, Mjolnir, Captain America's Shield and Hawkeye's Bow are Restricted; Ronin is unique",()=>
        {
            foreach(var code in new[]{"06019","06009","03009","04002"})Check(e.Catalog.Definitions[code].Rules.Has(Keyword.Restricted),code+" is Restricted");
            Check(e.Catalog.Definitions["12013"].Unique,"Ronin is unique");
        });
        Test("LC-19 Allies with a hero's title but another subtitle do not match that identity (RR Unique Icon) and can be played",()=>
        {
            var w=Start("wasp");var nadia=k.Put(w,"12002",Zone.Hand);Pay(w,2);Check(!e.CanPlay(w,nadia,out _),"Wasp (Nadia Van Dyne) matches Nadia Van Dyne's identity");
            foreach(var (identity,ally) in new[]{("ant-man","12011"),("wasp","13012"),("hawkeye","04011")})
                foreach(var hero in new[]{false,true})
                {
                    var s=Start(identity,hero:hero);var card=k.Put(s,ally,Zone.Hand);Pay(s,e.Definition(s,card).Cost+1);
                    Check(e.CanPlay(s,card,out var why),e.Definition(s,card).Name+" ("+e.Definition(s,card).Subname+") playable beside "+e.Definition(s,Hero(s)).Name+": "+why);
                }
        });
        Test("LC-20 Make the Call can overpay for the Ant-Man ally (FFG ruling, Aug 2022), whose pym counters follow",()=>
        {
            var s=Start("ant-man");var ant=k.Put(s,"12011",Zone.PlayerDiscard);var call=k.Put(s,"01071",Zone.Hand);var paid=Pay(s,1);
            s=Play(s,call,[],ant);Check(s.Payment?.CardId==ant,"Paying Ant-Man's printed cost");
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,ant,CardIds:paid)));
            Check(s.Zones[Zone.Allies].Contains(ant)&&s.Cards[ant].Counters.GetValueOrDefault("pym")==2,"Two pym counters from one Strength (two physical resources)");
        });
        Test("LC-21 Morale Boost lasts until the end of the round through form changes",()=>
        {
            var s=Start("captain-america");var boost=k.Put(s,"05032",Zone.Hand);var atk=e.Value(s,Hero(s),Stat.Attack);
            s=SettleWith(Play(s,boost,Pay(s,e.Definition(s,boost).Cost)),Hero(s));Check(e.Value(s,Hero(s),Stat.Attack)==atk+1,"+1 ATK");
            s.TurnUses.Clear();s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));s.TurnUses.Clear();s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Check(s.Player.Form==Form.Hero&&e.Value(s,Hero(s),Stat.Attack)==atk+1,"Still +1 ATK after changing form and back");
        });
        Test("LC-22 Chase Them Down responds to an attack that defeats a villain stage (FFG ruling: a villain stage is an enemy)",()=>
        {
            var s=Start("she-hulk");s.MainScheme.Threat=5;s.Villain.Health=1;var chase=k.Put(s,"01052",Zone.Hand);Pay(s,1);
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            for(var i=0;i<10&&!(s.Window is not null&&e.InterruptOptions(s).Contains(chase));i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s.Decision is not null?Choose(s,s.Decision.Options[0].Value):s;
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(chase),"Chase Them Down offered");
        });
        Test("LC-25 Baron Mordo's Forced Interrupt resolves on each of his attacks against you",()=>
        {
            var s=Start("doctor-strange");var mordo=Card(s,"09028",Zone.Minions);var deck=s.Zones[Zone.PlayerDeck].Count;
            s=Settle(e.BeginAttack(Fresh(s),mordo,e.Definition(s,mordo).Attack));Check(s.Zones[Zone.PlayerDeck].Count<deck,"The top card of the deck discarded");
        });
        Test("LC-26 The Hawkeye ally responds once to a minion entering play",()=>
        {
            var s=Start("captain-america");var hawk=k.Put(s,"03012",Zone.Allies);s.Cards[hawk].Counters["arrow"]=4;var minion=k.Put(s,"01121",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),minion);var offers=0;
            for(var i=0;i<12&&s.Phase!=Phase.GameOver;i++)
            {
                if(s.Window is not null&&e.InterruptOptions(s).Contains(hawk)){offers++;s=Interrupt(s,hawk);continue;}
                if(s.Decision is not null){s=Choose(s,s.Decision.Options.FirstOrDefault(o=>o.Value==minion)?.Value??s.Decision.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??s.Decision.Options[0].Value);continue;}
                if(s.Window is not null){s=Interrupt(s,null);continue;}
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                break;
            }
            Check(offers==1&&s.Cards[hawk].Counters["arrow"]==3,"One response, one arrow: "+offers);
        });
        Test("LC-28 Sky Cycle gives the attached ally the Aerial trait",()=>
        {
            var s=Start("hawkeye");var ally=k.Put(s,"04012",Zone.Allies);var cycle=k.Put(s,"04015",Zone.Upgrades);s.Cards[cycle].AttachedTo=ally;
            Check(e.HasTrait(s,ally,"Aerial"),"Aerial");
        });
        Test("LC-29 Lie in Wait is offered after a quickstrike minion's attack, also when it was the phase's last encounter card",()=>
        {
            var s=Start("wasp");var wait=k.Put(s,"13017",Zone.Upgrades);var scorpion=k.Put(s,"02038",Zone.EncounterDeck);var attacked=false;var offered=false;
            s=e.RevealEncounter(Fresh(s),scorpion);
            for(var i=0;i<20&&!offered;i++)
            {
                if(s.Activation?.EnemyId==scorpion)attacked=true;
                if(s.Window is not null&&e.InterruptOptions(s).Contains(wait)){offered=true;break;}
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));continue;}
                if(s.Window is not null){s=Interrupt(s,null);continue;}
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                if(s.Decision is not null){s=Choose(s,s.Decision.Options[0].Value);continue;}
                break;
            }
            Check(attacked&&offered,"Scorpion attacked first, then Lie in Wait offered");
        });
        Test("LC-30 Into the Fray removes up to the remaining threat even through tough",()=>
        {
            var s=Start("wasp");s.MainScheme.Threat=5;var minion=k.Put(s,"01101",Zone.Minions);s.Cards[minion].Status.Tough=1;s.Cards[minion].Damage=e.Definition(s,minion).Health-1;
            var fray=k.Put(s,"13013",Zone.Hand);s=Settle(Play(s,fray,Pay(s,e.Definition(s,fray).Cost),minion));
            Check(s.MainScheme.Threat==0&&s.Cards[minion].Status.Tough==0,"Tough absorbed the hit but five excess was dealt");
        });
        Test("LC-32 Electric Whip Attack can discard an upgrade you control that is attached to an enemy",()=>
        {
            var s=Start("iron-man");var minion=k.Put(s,"01101",Zone.Minions);var web=k.Put(s,"01009",Zone.Upgrades);s.Cards[web].AttachedTo=minion;var whip=k.Put(s,"01173",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),whip);for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            if(s.Decision?.Options.Any(o=>o.Value=="discard")==true)s=Choose(s,"discard");
            Check(s.Decision?.Options.Any(o=>o.Value==web)==true,"Webbed Up on the minion can be chosen: "+string.Join(",",s.Decision?.Options.Select(o=>o.Value+"/"+o.Label)??[]));
        });
        Test("LC-33 A hero whose Side Step defeats the attacking minion has still defended and taken no damage: Unflappable",()=>
        {
            var s=Start("quicksilver");var flap=k.Put(s,"09020",Zone.Upgrades);var step=k.Put(s,"14015",Zone.Hand);var energy=Pay(s,1,"01088")[0];
            var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Damage=e.Definition(s,minion).Health-1;
            s=Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack"));
            for(var i=0;i<10&&s.Activation?.AwaitingDefender!=true;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:Hero(s),DecisionId:s.Activation!.Id));
            for(var i=0;i<10&&!(s.Window is {Kind:WindowKind.AttackDamage}&&e.InterruptOptions(s).Contains(step));i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            s=Interrupt(s,step,[energy]);var offered=false;
            for(var i=0;i<15&&!offered;i++)
            {
                if(s.Window is not null&&e.InterruptOptions(s).Contains(flap)){offered=true;break;}
                if(s.Window is not null){s=Interrupt(s,null);continue;}
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                if(s.Decision is not null){s=Choose(s,s.Decision.Options[0].Value);continue;}
                break;
            }
            Check(s.Cards[minion].Zone!=Zone.Minions&&offered,"Minion defeated by Side Step; Unflappable offered (FFG ruling: still a defense)");
        });
        // Pass windows, acknowledge pauses and take first options until the predicate holds (or nothing is pending).
        GameState Until(GameState s,Func<GameState,bool> done,string defender="none")
        {
            for(var i=0;i<40&&!done(s)&&s.Phase!=Phase.GameOver;i++)
            {
                if(s.Activation?.AwaitingDefender==true){s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation.Id));continue;}
                if(s.Decision is {IndirectAmount:not null}){s=k.AllocateIndirect(Fresh(s));continue;}
                if(s.Window is not null){s=Interrupt(s,null);continue;}
                if(s.Acknowledgment is not null){s=k.Ack(Fresh(s));continue;}
                if(s.Decision is not null){s=Choose(s,s.Decision.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??s.Decision.Options[0].Value);continue;}
                break;
            }
            return s;
        }
        // Reveal a card staged now (staged before the state is copied for the reveal).
        GameState RevealNew(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        string Attach(GameState s,string code,string to){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=to;return id;}

        Test("LC-40 Sonic Boom: exhausting each character is a choice while it changes something, even with the resources in hand",()=>
        {
            var s=Start("spider-man","klaw");foreach(var code in new[]{"01088","01089","01090"})Card(s,code,Zone.Hand);var hand=s.Zones[Zone.Hand].Count;
            var boom=Card(s,"01123",Zone.EncounterDeck);s=Until(e.RevealEncounter(Fresh(s),boom),x=>x.Decision?.Options.Any(o=>o.Value=="exhaust")==true);
            Check(s.Decision?.Options.Count>=2,"Spend or exhaust offered");
            s=Settle(Choose(s,"exhaust"));Check(!s.Cards[Hero(s)].Ready&&s.Zones[Zone.Hand].Count==hand,"Exhausted, nothing spent");
        });
        Test("LC-41 Klaw's encounter set holds its printed two Sonic Booms",()=>
        {
            var s=Start("spider-man","klaw");Check(s.Cards.Values.Count(c=>c.DefinitionId=="01123")==e.Catalog.Definitions["01123"].Quantity&&e.Catalog.Definitions["01123"].Quantity==2,"Two Sonic Booms");
        });
        Test("LC-42 Taskmaster's Shield can be paid with a resource ability of a card in play (Super-Soldier Serum)",()=>
        {
            var s=Start("captain-america","taskmaster");var shield=Attach(s,"04103",s.Villain.CardId);var mental=Card(s,"01089",Zone.Hand);var serum=k.Put(s,"03010",Zone.Upgrades);
            Check(e.CanUseAbility(s,shield),"Usable with a mental card and the Serum");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,shield));s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,shield,CardIds:[mental],ResourceAbilityIds:[serum])));
            Check(s.Cards[shield].Zone==Zone.EncounterDiscard&&!s.Cards[serum].Ready,"Discarded, the Serum exhausted");
        });
        Test("LC-43 Exo-Suit and Laser Rifle modify the villain only while attached; Future Weapon gives +2 ATK while attached",()=>
        {
            var s=Start("spider-man","crossbones");var atk=e.Value(s,s.Villain.CardId,Stat.Attack);var sch=e.Value(s,s.Villain.CardId,Stat.Scheme);
            var suit=k.Put(s,"04075",Zone.Boost);var rifle=k.Put(s,"04072",Zone.Boost);
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk&&e.Value(s,s.Villain.CardId,Stat.Scheme)==sch,"As boost cards: no modifier");
            s.Cards[suit].AttachedTo=s.Villain.CardId;Move(s,suit,Zone.Attachments);s.Cards[rifle].AttachedTo=s.Villain.CardId;Move(s,rifle,Zone.Attachments);
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+2&&e.Value(s,s.Villain.CardId,Stat.Scheme)==sch+1,"Attached: +1 ATK each, +1 SCH (Exo-Suit)");
            s=Start("spider-man","kang");atk=e.Value(s,s.Villain.CardId,Stat.Attack);Attach(s,"11015",s.Villain.CardId);
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==atk+2,"Future Weapon: +2 ATK");
        });
        Test("LC-44 Energy Shield's retaliate stays when Crossbones advances to a stage with the same title (RR Villain Defeat)",()=>
        {
            var s=Start("spider-man","crossbones");var shield=Attach(s,"04073",s.Villain.CardId);s.Villain.Health=1;var first=s.Villain.CardId;s.Villain.Status=new();
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.CardId!=first&&s.Cards[shield].AttachedTo==s.Villain.CardId&&e.KeywordValue(s,s.Villain.CardId,Keyword.Retaliate)==1,"Attached to Crossbones II with retaliate 1");
        });
        Test("LC-45 Stampede stuns no one when a tough card absorbs the attack",()=>
        {
            var s=Start("spider-man");s.Player.Status.Tough=1;var stampede=Card(s,"01106",Zone.EncounterDeck);
            s=Until(e.RevealEncounter(Fresh(s),stampede),x=>false);Check(s.Player.Status.Tough==0&&s.Player.Status.Stunned==0,"Tough discarded, not stunned");
        });
        Test("LC-46 Scorpion stuns the character his attack damages, a defending ally included",()=>
        {
            var s=Start("spider-man");var scorpion=k.Put(s,"02038",Zone.Minions);var ally=k.Put(s,"06011",Zone.Allies);
            s=Until(Run(s,new Effect(EffectKind.Activate,scorpion,Detail:"attack")),x=>false,defender:ally);
            Check(s.Cards[ally].Zone==Zone.Allies&&s.Cards[ally].Damage==3&&s.Cards[ally].Status.Stunned==1,"Hercules (4 hit points), damaged 3, is stunned");
            Check(s.Player.Status.Stunned==0,"The hero is not");
        });
        Test("LC-48 Dense Forest's indirect damage, assigned mid-attack, does not cut the attack short",()=>
        {
            var s=Start("spider-man","absorbing-man");foreach(var env in s.Zones[Zone.Environments].ToArray())Move(s,env,Zone.Removed);k.Put(s,"04080",Zone.Environments);
            s.Villain.Status=new();var health=s.Player.Health;var atk=e.Value(s,s.Villain.CardId,Stat.Attack);var undefended=s.Stats?.GetValueOrDefault("attacksUndefended")??0;
            k.Top(s,Zone.EncounterDeck,"01104");s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>false);
            Check(s.Activation is null&&(s.Stats?.GetValueOrDefault("attacksUndefended")??0)==undefended+1,"The attack completed");
            Check(health-s.Player.Health>=atk+1,"ATK plus 1 indirect damage: "+(health-s.Player.Health));
        });
        Test("LC-49 Media Coverage resolves Mind Ray's When Revealed a second time",()=>
        {
            var s=Start("spider-man","zola");Attach(s,"02049",Hero(s));s.Villain.Status=new();var before=s.Stats?.GetValueOrDefault("attacksUndefended")??0;
            var ray=Card(s,"04120",Zone.EncounterDeck);s=Until(e.RevealEncounter(Fresh(s),ray),x=>false);
            Check((s.Stats?.GetValueOrDefault("attacksUndefended")??0)-before==2,"Zola attacked twice");
        });
        Test("LC-53 All Tied Up and Running Interference ask for a mental and a physical resource",()=>
        {
            var s=Start("spider-man","risky-business",hero:false);var tied=Attach(s,"02048",Hero(s));Card(s,"01089",Zone.Hand);Card(s,"01089",Zone.Hand);
            Check(!e.CanUseAbility(s,tied),"Two mental cards cannot pay");Card(s,"01090",Zone.Hand);Check(e.CanUseAbility(s,tied),"Mental and physical can");
            s=Start("spider-man","risky-business");Card(s,"01089",Zone.Hand);Card(s,"01089",Zone.Hand);var side=Card(s,"02046",Zone.EncounterDeck);
            s=Until(e.RevealEncounter(Fresh(s),side),x=>x.Decision is not null&&x.Decision.SourceId==side);
            Check(s.Decision?.Options.All(o=>o.Value!="spend")==true||s.Decision?.Options.Count==1,"Spending needs a physical too: only threat offered");
        });
        Test("LC-55 Damage that flips Norman Osborn resolves the Green Goblin side's When Revealed damage",()=>
        {
            var s=Start("spider-man","risky-business");var env=s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId=="02006a");s.Cards[env].Counters["infamy"]=2;
            var kick=k.Put(s,"01005",Zone.Hand);var health=s.Player.Health;s=Until(Play(s,kick,Pay(s,2),s.Villain.CardId),x=>false);
            Check(s.Cards[s.Villain.CardId].DefinitionId.EndsWith('b'),"Flipped to Green Goblin");
            Check(s.Player.Health<health||s.Zones[Zone.Allies].Any(a=>s.Cards[a].Damage>0),"Its 3 indirect damage was dealt");
        });
        Test("Data: Green Goblin (II), Risky Business, deals the 4 indirect damage it prints (MarvelCDB: 3; D037 correction)",()=>
        {
            Check(e.Catalog.Definitions["02002b"].Text.Contains("Deal 4 indirect damage"),"Corrected text");
            var s=Start("spider-man","risky-business");var id=s.Villain.CardId;s.Cards[id]=s.Cards[id] with {DefinitionId="02002b"};
            s=Run(s,new Effect(EffectKind.StageSetup,id));Check(s.Decision?.IndirectAmount==4,"Stage II's When Revealed: "+s.Decision?.IndirectAmount+" indirect");
        });
        Test("LC-56 Explosion: the players choose how its damage is assigned among heroes and allies, point by point",()=>
        {
            var s=Start("spider-man","rhino");var scare=k.Put(s,"01109",Zone.SideSchemes);s.Cards[scare].Counters["threat"]=3;var ally=k.Put(s,"01058",Zone.Allies);
            var boom=Card(s,"01111",Zone.EncounterDeck);s=e.RevealEncounter(Fresh(s),boom);for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Decision?.Options.Any(o=>o.Value==ally)==true&&s.Decision.Options.Any(o=>o.Value==Hero(s)),"The hero or Daredevil for each point");
            var health=s.Player.Health;for(var n=0;n<3;n++)s=Choose(s,ally);s=Settle(s);Check(s.Player.Health==health&&s.Cards[ally].Zone!=Zone.Allies,"All 3 to Daredevil, by choice");
        });
        Test("LC-57 Shadow of the Past finishes, nemesis side scheme included, before the quickstrike attack resolves (FFG ruling, May 2024: the attack is initiated, then resolves once Shadow of the Past has finished)",()=>
        {
            var s=Start("captain-america");var shadow=Card(s,"01190",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),shadow);for(var i=0;i<20&&s.Activation?.AwaitingDefender!=true;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s.Decision is not null?Choose(s,s.Decision.Options[0].Value):s;
            var zemo=s.Cards.Values.First(c=>c.DefinitionId=="03028").Id;
            Check(s.Activation?.EnemyId==zemo&&s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="03027"),"Zemo's attack awaits a defender with Hit Squad already in play");
        });
        Test("LC-58 A Wrecking Crew side scheme at 0 threat is not defeated: no \"after a side scheme is defeated\" response",()=>
        {
            var s=Start("hawkeye","wrecking-crew");var inv=k.Put(s,"04047",Zone.Upgrades);var scheme=s.Zones[Zone.SideSchemes][0];s.Cards[scheme].Counters["threat"]=1;var hand=s.Zones[Zone.Hand].Count;
            s=Until(Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:scheme)),x=>x.Window is not null&&e.InterruptOptions(x).Contains(inv));
            Check(s.Zones[Zone.SideSchemes].Contains(scheme)&&!(s.Window is not null&&e.InterruptOptions(s).Contains(inv)),"Stays in play; Skilled Investigator not offered");
        });
        Test("LC-59 A defeated Wrecking Crew villain cannot be targeted; Distracting Taunts leaves with Piledriver",()=>
        {
            var s=Start("spider-man","wrecking-crew");var pile=s.Villains.Single(v=>e.Definition(s,v.CardId).Name.StartsWith("Piledriver"));var taunts=Attach(s,"07035",pile.CardId);
            var other=s.Villains.First(v=>v!=pile);Check(!e.EnemyTargets(s,attack:true).Contains(other.CardId),"Taunts: no other villain can be attacked");
            pile.Health=1;s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:pile.CardId)));
            pile=s.Villains.Single(v=>v.Key==pile.Key);Check(pile.Defeated&&!e.EnemyTargets(s).Contains(pile.CardId)&&s.Cards[taunts].Zone!=Zone.Attachments&&e.EnemyTargets(s,attack:true).Contains(other.CardId),"Piledriver gone with his Taunts; the others attackable again");
        });
        Test("LC-60 While Baron Zemo is engaged with you, you cannot thwart (basic thwart or thwart event)",()=>
        {
            var s=Start("captain-america");k.Put(s,"03028",Zone.Minions);s.MainScheme.Threat=5;var covert=k.Put(s,"08003",Zone.Hand);Pay(s,3);
            Check(!e.CanThwart(s)&&!e.CanPlay(s,covert,out _),"No basic thwart, no thwart event");
        });
        Test("LC-61 Caught Off Guard can discard a Hydra tech upgrade, never a Permanent condition upgrade",()=>
        {
            var s=Start("spider-man");var tech=k.Put(s,"04155",Zone.Upgrades);var condition=k.Put(s,"04159a",Zone.Upgrades);var caught=Card(s,"01188",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),caught);for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Decision?.Options.Any(o=>o.Value==tech)==true&&s.Decision.Options.All(o=>o.Value!=condition),"Adrenal Stims offered, the condition upgrade not");
        });
        Test("LC-63 When Kang (I) is defeated, no later Kang stands in for him: he cannot be targeted and the main scheme advances at the end of the phase (Kang insert)",()=>
        {
            var s=Start("spider-man","kang");var first=s.Villain.CardId;s.Villain.Health=1;s.Villain.Status=new();
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(!e.EnemyTargets(s).Contains(first)&&!s.Zones[Zone.Villain].Any(c=>e.Definition(s,c).Stage=="III"),"Kang (I) defeated; no Kang (III) in play");
        });
        Test("LC-131 Crossbones' Armor triggers when Crossbones would take damage: a tough card absorbs the hit first (RR v1.8 Damage, steps 2-3)",()=>
        {
            var s=Start("spider-man","crossbones");var armor=Attach(s,"04065",s.Villain.CardId);s.Villain.Status=new(){Tough=1};var hp=s.Villain.Health;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.Status.Tough==0&&s.Cards[armor].Damage==0&&s.Villain.Health==hp,"Tough discarded, the Armor untouched");
            s=Start("spider-man","rhino");var suit=Attach(s,"01098",s.Villain.CardId);s.Villain.Status=new(){Tough=1};
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.Status.Tough==1&&s.Cards[suit].Damage>0,"Armored Rhino Suit (would be dealt) still before tough");
        });
        // Local multiplayer (M1): two seats, both heroes; player 2 acts (player 1 flipped and ended the turn).
        GameSetup Pair(string a,string b,string scenario="rhino"){var x=k.Setup(a,scenario);var y=k.Setup(b,scenario);return x with {Seats=[new(y.Identity,y.Deck)]};}
        GameState Start2(string a,string b,string scenario="rhino")
        {
            var s=e.Create("lc",5,setup:Pair(a,b,scenario));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=Until(s,x=>x.Phase==Phase.Player&&x.Decision is null&&x.Window is null&&x.Acknowledgment is null);
            s=Until(Apply(s,new(CommandKind.ChangeForm,s.Players[0].Id)),x=>x.Window is null&&x.Decision is null);
            s=Apply(s,new(CommandKind.EndTurn,s.Players[0].Id));s=Until(s,x=>x.CurrentPlayer==1&&x.Phase==Phase.Player&&x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            s=Until(Apply(s,new(CommandKind.ChangeForm,s.Players[1].Id)),x=>x.Window is null&&x.Decision is null);
            foreach(var p in new[]{0,1})AsPlayer(s,p,()=>{k.ClearHand(s);});s.MainScheme.Limit=100;return s;
        }
        string Give(GameState s,int p,string code,Zone zone)=>AsPlayer(s,p,()=>{var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);return id;});
        string Engaged(GameState s,int p,string code){var id=AsPlayer(s,p,()=>Card(s,code,Zone.Minions));s.Cards[id].AssignedTo=s.Players[p].Id;return id;}
        bool Offered(GameState s,string card)=>s.Window is not null&&e.WindowOptions(s).Any(o=>o.CardId==card);

        Test("LC-132 Local multiplayer setup refuses two matching identities (RR Unique Icon; Live differs)",()=>
        {
            string? why=null;try{e.Create("lc",5,setup:Pair("spider-man","spider-man"));}catch(Exception x){why=x.Message;}
            Check(why is not null,"Refused (the engine's seat validation: no hero twice)");
        });
        Test("LC-70 A team-mate's ready hero and ally may defend a minion's attack on another player",()=>
        {
            var s=Start2("spider-man","she-hulk");var minion=Engaged(s,0,"01101");var ally=Give(s,1,"01058",Zone.Allies);s.CurrentPlayer=0;
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            var defenders=e.Defenders(s);Check(defenders.Contains(s.Players[1].IdentityId)&&defenders.Contains(ally),"She-Hulk and her Daredevil may defend: "+defenders.Count);
        });
        Test("LC-71 A player defeated during their own turn: play passes to the next player (RR Player Elimination)",()=>
        {
            var s=Start2("spider-man","she-hulk");Check(s.CurrentPlayer==1,"Player 2's turn");
            s=Until(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Players[1].IdentityId,99)),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Players[1].Eliminated&&s.Phase!=Phase.GameOver&&s.CurrentPlayer==0,"Player 2 eliminated; player 1 acts");
        });
        Test("LC-73 Boost cards dealt for an attack stay with it when a team-mate defends, and are discarded after it",()=>
        {
            var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;s.Villain.Status=new();var boost=k.Top(s,Zone.EncounterDeck,"01101");var hero2=s.Players[1].IdentityId;var health2=s.Players[1].Health;
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:hero2,DecisionId:s.Activation!.Id));var amount=0;
            for(var i=0;i<30&&s.Activation is not null;i++){amount=s.Activation.Amount;s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s.Decision is not null?Choose(s,s.Decision.Options[0].Value):s;}
            s=Until(s,x=>x.Activation is null&&x.Window is null&&x.Acknowledgment is null);
            Check(s.Cards[boost].Zone==Zone.EncounterDiscard&&amount>e.Definition(s,s.Villain.CardId).Attack,"The boost card counted ("+amount+") and was discarded after the attack");
        });
        Test("LC-75 A stunned minion's attack is replaced before anyone is asked to defend",()=>
        {
            var s=Start2("spider-man","she-hulk");var minion=Engaged(s,0,"01101");s.Cards[minion].Status.Stunned=1;s.CurrentPlayer=0;
            s=Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack"));var asked=false;
            s=Until(s,x=>{if(x.Activation?.AwaitingDefender==true)asked=true;return x.Activation is null&&x.Window is null&&x.Acknowledgment is null&&x.Decision is null;});
            Check(!asked&&s.Cards[minion].Status.Stunned==0,"No defender asked; the stun discarded");
        });
        Test("LC-76 After an enemy attacks a team-mate's character during your turn, the turn stays yours",()=>
        {
            var s=Start2("spider-man","she-hulk");var minion=Engaged(s,0,"01101");Check(s.CurrentPlayer==1,"Player 2's turn");
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Activation is null&&x.Window is null&&x.Acknowledgment is null&&x.Decision is null);
            Check(s.CurrentPlayer==1&&s.Phase==Phase.Player,"Still player 2's turn");
        });
        Test("LC-78 Widow's Bite responds to a minion entering play engaged with another player",()=>
        {
            var s=Start2("black-widow","spider-man");var bite=Give(s,0,"08010",Zone.Upgrades);var minion=k.Put(s,"01101",Zone.EncounterDeck);
            s=e.RevealEncounter(Fresh(s),minion);s=Until(s,x=>Offered(x,bite)||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(GameEngine.EngagedPlayer(s,minion)==s.Players[1]&&Offered(s,bite),"Black Widow's Widow's Bite offered on player 2's minion");
        });
        Test("LC-79 \"An enemy\" and \"a minion\" include enemies engaged with team-mates",()=>
        {
            var s=Start2("wasp","spider-man");s.CurrentPlayer=0;var minion=Engaged(s,1,"01101");
            foreach(var code in new[]{"13013","01009"}){var card=Give(s,0,code,Zone.Hand);Check(e.PlayTargets(s,card).Contains(minion),code+" can target player 2's minion");}
            var tac=Give(s,0,"01056",Zone.Supports);s.Cards[tac].Counters["attack"]=3;s=Apply(s,new(CommandKind.UseAbility,s.Players[0].Id,tac));
            for(var i=0;i<5&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Decision?.Options.Any(o=>o.Value==minion)==true,"Tac Team can hit player 2's minion");
            foreach(var code in new[]{"03020","06012"})
            {
                var t=Start2("wasp","spider-man");t.CurrentPlayer=0;var m=Engaged(t,1,"01101");var ally=Give(t,0,code,Zone.Hand);AsPlayer(t,0,()=>Pay(t,e.Definition(t,ally).Cost));
                t=Apply(t,new(CommandKind.InitiatePlay,t.Players[0].Id,ally));t=Apply(t,new(CommandKind.PlayCard,t.Players[0].Id,ally,CardIds:t.ZonesOf(0)[Zone.Hand].Where(c=>c!=ally).ToList()));
                t=Until(t,x=>x.Decision?.Options.Any(o=>o.Value==m)==true||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
                Check(t.Decision?.Options.Any(o=>o.Value==m)==true,code+" can choose player 2's minion");
            }
        });
        Test("LC-80 \"Friendly character\" and \"an ally\" include team-mates' characters (Muster Courage, Inspiring Presence, United We Stand)",()=>
        {
            var s=Start2("captain-america","she-hulk");s.CurrentPlayer=0;var ally=Give(s,1,"01058",Zone.Allies);s.Cards[ally].Damage=1;s.Cards[ally].Ready=false;s.Players[1].Health--;
            var presence=Give(s,0,"10030",Zone.Hand);Check(e.PlayTargets(s,presence).Count==0||e.PlayTargets(s,presence).Contains(ally),"Inspiring Presence may target player 2's ally");
            foreach(var code in new[]{"12032","14031","10030"})
            {
                var t=Fresh(s);var card=Give(t,0,code,Zone.Hand);AsPlayer(t,0,()=>Pay(t,e.Definition(t,card).Cost));
                t=Apply(t,new(CommandKind.InitiatePlay,t.Players[0].Id,card,e.PlayTargets(t,card).Contains(ally)?ally:null));
                if(t.Payment is not null)t=Apply(t,new(CommandKind.PlayCard,t.Players[0].Id,card,e.PlayTargets(t,card).Contains(ally)?ally:null,CardIds:t.ZonesOf(0)[Zone.Hand].Where(c=>c!=card).ToList()));
                t=Until(t,x=>x.Decision?.Options.Any(o=>o.Value==ally||o.Value==x.Players[1].IdentityId||o.Value.Contains(ally))==true||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
                Check(t.Decision?.Options.Any(o=>o.Value==ally||o.Value.Contains(ally))==true||t.Cards[ally].Ready,code+" reaches player 2's Daredevil");
            }
        });
        Test("LC-81 Warp Reality and Magic Shield answer a team-mate's encounter card and damage",()=>
        {
            var s=Start2("spider-man","scarlet-witch");var warp=Give(s,1,"15006",Zone.Hand);AsPlayer(s,1,()=>Pay(s,2));s.CurrentPlayer=0;
            var card=k.Put(s,"01104",Zone.EncounterDeck);s=e.RevealEncounter(Fresh(s),card);s=Until(s,x=>Offered(x,warp)||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(Offered(s,warp),"Warp Reality offered on player 1's reveal");
            s=Start2("spider-man","scarlet-witch");var shield=Give(s,1,"15008",Zone.Upgrades);s.CurrentPlayer=0;
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Players[0].IdentityId,3));s=Until(s,x=>Offered(x,shield)||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(Offered(s,shield),"Magic Shield offered on Spider-Man's damage");
        });
        Test("LC-82 Avengers Assemble! gives +1 ATK to every Avenger in play, team-mates' too, and it ends with the phase",()=>
        {
            var s=Start2("captain-america","she-hulk");s.CurrentPlayer=0;var hero2=s.Players[1].IdentityId;var atk2=AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack));
            var assemble=Give(s,0,"03015",Zone.Hand);AsPlayer(s,0,()=>Pay(s,e.Definition(s,assemble).Cost));
            s=Until(Play(s,assemble,s.ZonesOf(0)[Zone.Hand].Where(c=>c!=assemble).ToList()),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack))==atk2+1,"She-Hulk (Avenger) +1 ATK");
            s=Apply(s,new(CommandKind.EndTurn,s.Players[0].Id));s=Until(s,x=>x.CurrentPlayer==1&&x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack))==atk2+1,"Still +1 during player 2's turn of the same phase");
            s=Apply(s,new(CommandKind.EndTurn,s.Players[1].Id));s=Until(s,x=>x.Phase!=Phase.Player);
            Check(AsPlayer(s,1,()=>e.Value(s,hero2,Stat.Attack))==atk2,"Gone at the end of the phase");
        });
        Test("LC-83 Thomas Edison is protected while his own player is engaged with another minion, whoever attacks him",()=>
        {
            var s=Start2("ms-marvel","spider-man");var edison=Engaged(s,0,"05027");Engaged(s,0,"01101");s.Cards[s.Players[1].IdentityId].Ready=true;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Players[1].Id,TargetId:edison)));Check(s.Cards[edison].Damage==0,"Player 2 cannot damage him while player 1 has another minion");
            s=Start2("ms-marvel","spider-man");edison=Engaged(s,0,"05027");Engaged(s,1,"01101");s.Cards[s.Players[1].IdentityId].Ready=true;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Players[1].Id,TargetId:edison)));Check(s.Cards[edison].Damage>0||s.Cards[edison].Zone!=Zone.Minions,"Player 2's own minion does not protect him");
        });
        Test("LC-84 The Viper lowers only her engaged player's hand size",()=>
        {
            var s=Start2("spider-woman","spider-man");var h1=AsPlayer(s,0,()=>e.HandSize(s));var h2=AsPlayer(s,1,()=>e.HandSize(s));Engaged(s,1,"04054");
            Check(AsPlayer(s,1,()=>e.HandSize(s))==h2-1&&AsPlayer(s,0,()=>e.HandSize(s))==h1,"Player 2 -1, player 1 unchanged");
        });
        Test("LC-86 Skilled Investigator works for its controller when a team-mate defeats a side scheme on their turn",()=>
        {
            var s=Start2("hawkeye","spider-man");var inv=Give(s,0,"04047",Zone.Upgrades);var scheme=k.Put(s,"01107",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=1;
            s=Apply(s,new(CommandKind.Thwart,s.Players[1].Id,TargetId:scheme));s=Until(s,x=>x.Decision?.SourceId==inv||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Decision?.SourceId==inv&&s.Decision.OwnerId==s.Players[0].Id,"Offered to player 1 on player 2's turn");
            var hands=new[]{s.ZonesOf(0)[Zone.Hand].Count,s.ZonesOf(1)[Zone.Hand].Count};s=Until(Choose(s,"draw"),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.ZonesOf(0)[Zone.Hand].Count==hands[0]+1&&s.ZonesOf(1)[Zone.Hand].Count==hands[1]&&s.CurrentPlayer==1,"Player 1 draws; player 2 acts again");
        });
        Test("LC-87 Power Drain makes each player discard resources for its boost icons",()=>
        {
            var s=Start2("spider-man","she-hulk");foreach(var p in new[]{0,1})for(var n=0;n<3;n++)Give(s,p,"01090",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01111");k.Top(s,Zone.EncounterDeck,"01111");
            var drain=k.Put(s,"02041",Zone.SideSchemes);s.Cards[drain].Counters["threat"]=1;var owners=new HashSet<int>();
            s=Apply(s,new(CommandKind.Thwart,s.Players[1].Id,TargetId:drain));
            s=Until(s,x=>{if(x.Decision is not null&&x.Decision.SourceId==drain)owners.Add(x.CurrentPlayer);return x.Window is null&&x.Decision is null&&x.Acknowledgment is null;});
            Check(owners.SetEquals([0,1])||s.ZonesOf(0)[Zone.Hand].Count<3&&s.ZonesOf(1)[Zone.Hand].Count<3,"Both players discarded");
        });
        Test("LC-88 Assault on NORAD: each player makes their own choice, in player order",()=>
        {
            var s=Start2("spider-man","she-hulk","ultron");var old=s.MainScheme.CardId;var norad=k.Put(s,"01138b",Zone.MainScheme);Move(s,old,Zone.Removed);s.MainScheme.CardId=norad;
            var order=new List<int>();s=Apply(s,new(CommandKind.EndTurn,s.Players[1].Id));
            s=Until(s,x=>{if(x.Decision?.Options.Any(o=>o.Value=="drone")==true&&(order.Count==0||order[^1]!=x.Players.FindIndex(p=>p.Id==x.Decision.OwnerId)))order.Add(x.Players.FindIndex(p=>p.Id==x.Decision.OwnerId));return order.Count>=2||x.Phase==Phase.Player&&x.Turn>1;});
            Check(order.Take(2).SequenceEqual([0,1]),"Player 1 then player 2: "+string.Join(",",order));
        });
        Test("LC-90 Full Auto revealed by a player who is not acting: that player assigns their own indirect damage",()=>
        {
            var s=Start2("spider-man","she-hulk","crossbones");var auto=k.Put(s,"04067",Zone.EncounterDeck);for(var n=0;n<6;n++)k.Top(s,Zone.EncounterDeck,"01111");s.CurrentPlayer=0;
            s=e.RevealEncounter(Fresh(s),auto);s=Until(s,x=>x.Decision is {IndirectAmount:not null}||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Decision is {IndirectAmount:>0}&&s.CurrentPlayer==0&&e.AllocationTargets(s,s.Decision).ContainsKey(s.Players[0].IdentityId),"Player 1 assigns among their own characters");
        });
        Test("LC-50/91 Zola (III): each player chooses the minion they search for and reveal",()=>
        {
            var s=Start2("spider-man","she-hulk","zola");var owners=new HashSet<int>();
            s=Run(s,new Effect(EffectKind.StageSetup,k.Put(s,"04111",Zone.Villain)));
            s=Until(s,x=>{if(x.Decision is not null&&x.Decision.Options.Any(o=>x.Cards.ContainsKey(o.Value)&&e.Definition(x,o.Value).Type=="minion"))owners.Add(x.CurrentPlayer);return x.Window is null&&x.Decision is null&&x.Acknowledgment is null;});
            Check(owners.SetEquals([0,1]),"Both players chose: "+string.Join(",",owners));
        });
        Test("LC-51 Hydra Prison returns each ally beneath it to its owner's hand, whoever defeats it",()=>
        {
            var s=Start2("spider-man","she-hulk","zola");var prison=s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="04122")??k.Put(s,"04122",Zone.SideSchemes);
            var beneath=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==prison||true).ToList();var owned=beneath.Select(c=>(c,s.Cards[c].OwnerId)).ToList();
            s.Cards[prison].Counters["threat"]=1;s=Until(Apply(s,new(CommandKind.Thwart,s.Players[1].Id,TargetId:prison)),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(owned.Count>0&&owned.All(o=>s.Cards[o.c].Zone==Zone.Hand&&s.Cards[o.c].OwnerId==o.OwnerId&&s.Players.Single(p=>p.Id==o.OwnerId)==s.Players[s.Players.FindIndex(p=>p.Id==o.OwnerId)]),"Each ally back in its owner's hand: "+owned.Count);
        });
        Test("LC-23 The Black Widow ally cancels a card another player reveals",()=>
        {
            var s=Start2("spider-man","she-hulk");var widow=Give(s,1,"01075",Zone.Allies);Give(s,1,"01089",Zone.Hand);s.CurrentPlayer=0;
            var card=k.Put(s,"01104",Zone.EncounterDeck);s=e.RevealEncounter(Fresh(s),card);s=Until(s,x=>Offered(x,widow)||x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(Offered(s,widow),"Offered on player 1's reveal");
        });
        Test("LC-74 Another player's ability on a minion you defeat resolves (player 2's Spider-Tracer when player 1 defeats its minion)",()=>
        {
            var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;s.MainScheme.Threat=6;var minion=Engaged(s,0,"01101");s.Cards[minion].Damage=e.Definition(s,minion).Health-1;
            var tracer=Give(s,1,"01007",Zone.Upgrades);s.Cards[tracer].AttachedTo=minion;s.Cards[s.Players[0].IdentityId].Ready=true;
            s=Until(Apply(s,new(CommandKind.Attack,s.Players[0].Id,TargetId:minion)),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Cards[minion].Zone!=Zone.Minions&&s.MainScheme.Threat==3,"Spider-Tracer removed 3 threat");
        });
        // Q2 minion audit: minions are shared by the game area, so "engaged with you" and "you" in a minion's text name one player.
        Test("Q2 audit: Heart-Shaped Herb toughens only the minions engaged with the revealing player",()=>
        {
            var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;var mine=Engaged(s,0,"01101");var theirs=Engaged(s,1,"01101");
            s=Until(RevealNew(s,"01158"),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null&&x.Activation is null);
            Check(s.Cards[mine].Status.Tough==1&&s.Cards[theirs].Status.Tough==0,"Player 1's minion tough, player 2's not");
        });
        Test("Q2 audit: Gang-Up makes only the villain and the minions engaged with you attack",()=>
        {
            var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;var mine=Engaged(s,0,"01101");var theirs=Engaged(s,1,"01101");var attackers=new HashSet<string>();
            s=RevealNew(s,"01189");
            s=Until(s,x=>{if(x.Activation is {} a)attackers.Add(a.EnemyId);return x.Window is null&&x.Decision is null&&x.Acknowledgment is null&&x.Activation is null;});
            Check(attackers.Contains(mine)&&!attackers.Contains(theirs),"Player 2's minion does not attack");
        });
        Test("Q2 audit: Beat 'Em Up and Laser Cannon damage only the enemies engaged with you (and the villain)",()=>
        {
            var s=Start2("quicksilver","spider-man");s.CurrentPlayer=0;var mine=Engaged(s,0,"01101");var theirs=Engaged(s,1,"01101");s.Villain.Status=new();
            var beat=Give(s,0,"14032",Zone.Hand);AsPlayer(s,0,()=>Pay(s,e.Definition(s,beat).Cost));
            s=Until(Play(s,beat,s.ZonesOf(0)[Zone.Hand].Where(c=>c!=beat).ToList()),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Cards[mine].Damage==1&&s.Cards[theirs].Damage==0,"Beat 'Em Up: player 1's minion only");
            s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;mine=Engaged(s,0,"01101");theirs=Engaged(s,1,"01101");s.Villain.Status=new();var cannon=Give(s,0,"04158",Zone.Upgrades);
            s=Until(Apply(s,new(CommandKind.UseAbility,s.Players[0].Id,cannon)),x=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null);
            Check(s.Cards[mine].Zone!=Zone.Minions&&s.Cards[theirs].Damage==0,"Laser Cannon: player 1's minion only");
        });
        Test("Q2 audit: Masters of Mayhem: each Masters of Evil minion attacks the hero it is engaged with, as that player",()=>
        {
            var s=Start2("spider-man","she-hulk","klaw");s.CurrentPlayer=0;var mine=Engaged(s,0,"01132");var theirs=Engaged(s,1,"01131");var attacks=new HashSet<(string,int)>();
            s=RevealNew(s,"01133");
            s=Until(s,x=>{if(x.Activation is {AwaitingDefender:true} a)attacks.Add((a.EnemyId,x.Players.FindIndex(p=>p.IdentityId==a.TargetId)));return x.Window is null&&x.Decision is null&&x.Acknowledgment is null&&x.Activation is null;});
            Check(attacks.Where(x=>x.Item1==mine||x.Item1==theirs).ToHashSet().SetEquals([(mine,0),(theirs,1)]),"Melter attacks player 1, Tiger Shark player 2");
        });
        Test("Q2 audit: Yellowjacket, Black Widow's Taskmaster and Kang (Master of Time) read \"you\" as the player they are engaged with",()=>
        {
            var s=Start2("ant-man","spider-man");var jacket=Engaged(s,1,"12027");
            Check(!e.HasTrait(s,jacket,"Giant")&&!e.HasTrait(s,jacket,"Tiny"),"Engaged with Spider-Man: Ant-Man's form does not count");
            s=Start2("black-widow","spider-man");var task=Engaged(s,1,"08026");var atk=e.Definition(s,task).Attack;Give(s,0,"08006",Zone.Upgrades);Give(s,0,"08008",Zone.Upgrades);
            Check(e.Value(s,task,Stat.Attack)==atk,"Black Widow's upgrades do not count while he is engaged with Spider-Man");
            Give(s,1,"01009",Zone.Upgrades);Check(e.Value(s,task,Stat.Attack)==atk+1,"Spider-Man's upgrade does");
            s=Start2("spider-man","she-hulk","kang");var kang=Engaged(s,1,"11047");var kangAtk=e.Definition(s,kang).Attack;AsPlayer(s,0,()=>k.Put(s,"11018",Zone.Supports));
            Check(e.Value(s,kang,Stat.Attack)==kangAtk,"An obligation in player 1's play area does not count while he is engaged with player 2");
        });
        bool Quiet(GameState x)=>x.Window is null&&x.Decision is null&&x.Acknowledgment is null&&x.Activation is null;
        Test("LC-101 A card that enters the hand while a window is open is offered in that window",()=>
        {
            var s=Start("spider-man");var minion=k.Put(s,"01103",Zone.Minions);Card(s,"01003",Zone.Hand);
            s=Until(e.BeginAttack(Fresh(s),minion,2),x=>x.Window is {Kind:WindowKind.AttackDamage});
            var drawn=Card(s,"01003",Zone.Hand);Check(e.InterruptOptions(s).Contains(drawn),"The second Backflip is offered");
        });
        Test("LC-103 Facedown boost cards and status cards stay when Rhino advances to a stage with the same title (RR Villain Defeat)",()=>
        {
            var s=Start("spider-man");var first=s.Villain.CardId;var boost=k.Put(s,"01101",Zone.Boost);s.Cards[boost].AttachedTo=first;
            s.Villain.Status=new(){Confused=1,Stunned=1};s.Villain.Health=1;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:first)));
            Check(s.Villain.CardId!=first&&s.Cards[boost].Zone==Zone.Boost&&s.Cards[boost].AttachedTo==s.Villain.CardId,"The facedown boost card stays with Rhino II");
            Check(s.Villain.Status.Confused==1&&s.Villain.Status.Stunned==1,"The confused and stunned cards stay (attachments: LC-44)");
        });
        Test("LC-104 Overkill spilling from a defending ally to the hero carries no piercing: the hero's tough card absorbs it (RR Piercing: the attacked character; RR Overkill: not an attack against that character)",()=>
        {
            var s=Start("spider-man");var minion=k.Put(s,"01103",Zone.Minions);var ally=k.Put(s,"01058",Zone.Allies);s.Cards[ally].Damage=e.Definition(s,ally).Health-1;s.Player.Status.Tough=1;var health=s.Player.Health;
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);s.Activation!.Overkill=true;s.Activation.Piercing=true;
            s=Until(s,Quiet,defender:ally);
            Check(s.Cards[ally].Zone!=Zone.Allies&&s.Player.Status.Tough==0&&s.Player.Health==health,"Daredevil defeated; the tough card absorbs the excess: "+(health-s.Player.Health)+" damage");
            s=Start("spider-man");minion=k.Put(s,"01103",Zone.Minions);ally=k.Put(s,"01058",Zone.Allies);s.Cards[ally].Status.Tough=1;
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);s.Activation!.Piercing=true;
            s=Until(s,Quiet,defender:ally);Check(s.Cards[ally].Status.Tough==0&&s.Cards[ally].Damage==2,"The defending ally's own tough card is pierced");
        });
        Test("LC-105 Damage that is not an attack (Tac Team) does not trigger M.O.D.O.K.'s retaliate",()=>
        {
            var s=Start("spider-man");var modok=k.Put(s,"01184",Zone.Minions);var tac=k.Put(s,"01056",Zone.Supports);s.Cards[tac].Counters["attack"]=3;var health=s.Player.Health;
            s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,tac)),modok);
            Check(s.Cards[modok].Damage==2&&s.Player.Health==health,"M.O.D.O.K. took 2; Spider-Man took none");
        });
        Test("LC-106 A minion defeated during its attack deals no damage (RR Activation: its activation ends immediately)",()=>
        {
            var s=Start("ms-marvel");var barrier=k.Put(s,"05017",Zone.Upgrades);s.Cards[barrier].Counters["reflection"]=3;var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Damage=e.Definition(s,minion).Health-1;var health=s.Player.Health;
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Window is {Kind:WindowKind.AttackDamage}&&e.InterruptOptions(x).Contains(barrier));
            s=SettleWith(Interrupt(s,barrier),minion);
            Check(s.Cards[minion].Zone!=Zone.Minions&&s.Player.Health==health&&s.Activation is null,"Energy Barrier defeated Shocker; Ms. Marvel took "+(health-s.Player.Health));
            s=Start("spider-man");minion=k.Put(s,"01103",Zone.Minions);var ally=k.Put(s,"01058",Zone.Allies);
            s=Until(Run(s,new Effect(EffectKind.Activate,minion,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            Move(s,minion,Zone.EncounterDiscard);s=Until(s,Quiet,defender:ally);
            Check(s.Cards[ally].Damage==0&&s.Player.Health==e.Definition(s,Hero(s)).Health,"Staged: Shocker gone before damage; Daredevil and Spider-Man undamaged");
        });
        Test("LC-107 A hero brought to 0 hit points by an encounter card is defeated at once",()=>
        {
            var s=Start("spider-man");s.Player.Health=1;s=Until(RevealNew(s,"01103"),x=>x.Phase==Phase.GameOver||Quiet(x));
            Check(s.Phase==Phase.GameOver,"Shocker's When Revealed defeats Spider-Man");
        });
        Test("LC-108 Future Weapon's stun stays after the attack that placed it",()=>
        {
            var s=Start("spider-man","kang");var weapon=Attach(s,"11015",s.Villain.CardId);s.Villain.Status=new();
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),Quiet);
            Check(s.Player.Status.Stunned==1&&s.Cards[weapon].Zone!=Zone.Attachments,"Spider-Man stunned after the attack; Future Weapon discarded");
        });
        Test("LC-109 A quickstrike nemesis entering during the encounter step does not skip the next dealt card",()=>
        {
            var s=Start("captain-america");var shadow=k.Put(s,"01190",Zone.DealtEncounter);var next=k.Put(s,"01103",Zone.DealtEncounter);
            foreach(var c in new[]{shadow,next})s.Cards[c].AssignedTo=s.Player.Id;
            s=Until(Run(s,new Effect(EffectKind.RevealNext,s.Villain.CardId)),x=>Quiet(x)&&x.Zones[Zone.DealtEncounter].Count==0);
            Check(s.Zones[Zone.Minions].Any(c=>s.Cards[c].DefinitionId=="03028")&&s.Zones[Zone.Minions].Contains(next),"Baron Zemo and Shocker both in play");
        });
        Test("LC-112 Never Back Down's +2 DEF ends with its attack",()=>
        {
            var s=Start("quicksilver");var never=k.Put(s,"14014",Zone.Hand);Pay(s,1);var first=Card(s,"01103",Zone.Minions);var second=Card(s,"01103",Zone.Minions);
            var hit=e.Definition(s,second).Attack-e.Value(s,Hero(s),Stat.Defense);var health=s.Player.Health;
            s=Until(Run(s,new Effect(EffectKind.Activate,first,Detail:"attack")),x=>x.Window is not null&&e.InterruptOptions(x).Contains(never),defender:Hero(s));
            Check(s.Window is not null,"Never Back Down offered on defense");s=Interrupt(s,never,s.Zones[Zone.Hand].Where(c=>c!=never).ToList());
            s=Until(s,Quiet);Check(s.Player.Health==health&&s.Cards[first].Status.Stunned==1,"No damage; the first Shocker stunned");s.Cards[Hero(s)].Ready=true;
            s=Until(Run(s,new Effect(EffectKind.Activate,second,Detail:"attack")),Quiet,defender:Hero(s));
            Check(hit>0&&s.Player.Health==health-hit,"The next defense uses Quicksilver's DEF alone: "+(health-s.Player.Health)+" damage");
        });
        Test("LC-114 A stunned Kang's attack is replaced: neither his nor Future Weapon's \"when Kang attacks\" interrupt resolves",()=>
        {
            var s=Start("spider-man","kang");var weapon=Attach(s,"11015",s.Villain.CardId);s.Villain.Status=new(){Stunned=1};var threat=s.MainScheme.Threat;var health=s.Player.Health;var asked=false;
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>{if(x.Decision is not null)asked=true;return Quiet(x);});
            Check(!asked&&s.Villain.Status.Stunned==0&&s.MainScheme.Threat==threat&&s.Player.Health==health&&s.Cards[weapon].Zone==Zone.Attachments,"No choice, no threat, Future Weapon stays");
        });
        Test("LC-116 Morale Boost survives a checkpoint and restore",()=>
        {
            var s=Start("captain-america");var boost=k.Put(s,"05032",Zone.Hand);var atk=e.Value(s,Hero(s),Stat.Attack);
            s=SettleWith(Play(s,boost,Pay(s,1)),Hero(s));s=e.Restore(e.Checkpoint(s));
            Check(e.Value(s,Hero(s),Stat.Attack)==atk+1,"+1 ATK after restore");
        });
        Test("LC-117 Guard stops attack events aimed at the villain, not non-attack damage",()=>
        {
            var s=Start("iron-man");k.Put(s,"01120",Zone.Minions);var blast=k.Put(s,"01031",Zone.Hand);Pay(s,2,"01088");var tac=k.Put(s,"01056",Zone.Supports);s.Cards[tac].Counters["attack"]=3;
            Check(!e.PlayTargets(s,blast).Contains(s.Villain.CardId),"Repulsor Blast cannot target Rhino");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,tac));Check(s.Decision?.Options.Any(o=>o.Value==s.Villain.CardId)==true,"Tac Team can damage Rhino");
            s=Start("scarlet-witch");k.Put(s,"01120",Zone.Minions);var browbeat=k.Put(s,"15028",Zone.Hand);Pay(s,2);
            Check(!e.CanPlay(s,browbeat,out _),"Browbeat, all of it aimed at the villain, cannot be played");
            // FFG ruling (Oct 2024, Covert Ops and Attacrobatics): an attack card can be played while one of its sentences can
            // resolve, so Swift Retribution still makes the villain scheme; the live game blocks it (Live differs).
            s=Start("scarlet-witch");s.Villain.Status=new();k.Put(s,"01120",Zone.Minions);var swift=k.Put(s,"15014",Zone.Hand);var hp=s.Villain.Health;var threat=s.MainScheme.Threat;
            s=Until(Play(s,swift,Pay(s,1)),Quiet);Check(s.MainScheme.Threat>threat&&s.Villain.Health==hp,"Under guard: the villain schemes, no damage");
            // FFG ruling (May 2023, Q5): guard stops initiating an attack, not its damage: a Goblin Thrall that the villain's
            // boost card puts into play does not stop Swift Retribution's 4 damage.
            s=Start("scarlet-witch");s.Villain.Status=new();k.Top(s,Zone.EncounterDeck,"02024");swift=k.Put(s,"15014",Zone.Hand);hp=s.Villain.Health;
            s=Until(Play(s,swift,Pay(s,1)),Quiet);
            Check(s.Zones[Zone.Minions].Any(c=>s.Cards[c].DefinitionId=="02024")&&s.Villain.Health==hp-4,"Goblin Thrall entered; Rhino still took 4: "+(hp-s.Villain.Health));
        });
        Test("LC-118 A card played through Team-Building Exercise also takes Helicarrier's reduction",()=>
        {
            var s=Start("ant-man");var heli=k.Put(s,"01092",Zone.Supports);var team=k.Put(s,"12024",Zone.Supports);var iron=k.Put(s,"09039",Zone.Hand);var cost=e.Definition(s,iron).Cost;Pay(s,2);
            s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,heli)),s.Player.Id);
            s=Choose(Apply(s,new(CommandKind.UseAbility,s.Player.Id,team)),iron);
            Check(s.Payment?.CardId==iron&&s.Payment.Cost==cost-2,"Costs "+(cost-2)+": "+s.Payment?.Cost);
        });
        // Q4, the October–December follow-up. Numbers refer to docs/rules/changelog-2026-12.md.
        void Case(int number,string name,Action run)=>tests.Add(($"Q4 #{number} {name}",()=>{run();return Task.CompletedTask;}));
        Case(1289,"Get Ready can ready another player's ally but never their hero",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,0,"03013",Zone.Allies);var ready=Give(s,1,"01069",Zone.Hand);
            s.Cards[ally].Ready=false;s.Cards[s.Players[0].IdentityId].Ready=false;
            Check(e.PlayTargets(s,ready).SequenceEqual([ally]),"Only the exhausted ally");
            s=Settle(Play(s,ready,target:ally));Check(s.Cards[ally].Ready,"Team-mate's ally readied");
        });
        Case(25,"Power Gloves can attach across seats and enforce max one per ally across seats",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,0,"03013",Zone.Allies);var gloves=Give(s,1,"12017",Zone.Hand);
            Check(e.PlayTargets(s,gloves).Contains(ally),"Another player's Avenger ally");
            s=Settle(Play(s,gloves,Pay(s,1),ally));Check(s.Cards[gloves].AttachedTo==ally,"Gloves attached");
            s.CurrentPlayer=0;var copy=Give(s,0,"12017",Zone.Hand);Check(!e.PlayTargets(s,copy).Contains(ally),"Only one pair per ally");
        });
        Case(248,"Throg can decline his response when engaged",()=>{
            var s=Start("valkyrie");Card(s,"01101",Zone.Minions);var throg=Card(s,"25014",Zone.Hand);
            s=Play(s,throg,Pay(s,1));Check(s.Decision?.Options.Any(o=>o.Value=="pass")==true,"Optional tough");
            s=Choose(s,"pass");Check(s.Cards[throg].Status.Tough==0,"Passed");
        });
        Case(1544,"Mockingbird can pass even with one enemy",()=>{
            var s=Start("spider-man");var bird=Card(s,"01083",Zone.Hand);s=Play(s,bird,Pay(s,2));
            Check(s.Decision?.Options.Any(o=>o.Value=="pass")==true,"Optional stun");
            s=Choose(s,"pass");Check(s.Villain.Status.Stunned==0,"Passed");
        });
        Case(32,"No Quarter counts Follow Through on excess dealt, including through tough",()=>{
            foreach(var tough in new[]{0,1}){
                var s=Start("nova");var m=Card(s,"01101",Zone.Minions);s.Cards[m].Damage=e.HitPoints(s,m)-1;s.Cards[m].Status.Tough=tough;
                Card(s,"16045",Zone.Upgrades);var nq=Card(s,"28013",Zone.Hand);var before=s.Zones[Zone.PlayerDeck].Count;
                s=Settle(Play(s,nq,Pay(s,2),m));Check(before-s.Zones[Zone.PlayerDeck].Count==4,"3 excess + 1 from Follow Through, tough="+tough);
            }
        });
        Case(31,"Into the Fray counts excess dealt even when tough stops damage",()=>{
            var s=Start("wasp");var m=Card(s,"01101",Zone.Minions);s.Cards[m].Damage=e.HitPoints(s,m)-1;s.Cards[m].Status.Tough=1;
            var fray=Card(s,"13013",Zone.Hand);s.MainScheme.Threat=8;s=Settle(Play(s,fray,Pay(s,2),m));
            Check(s.MainScheme.Threat==3&&s.Cards[m].Zone==Zone.Minions,"Five excess dealt, no damage taken");
        });
        Case(324,"RR Piercing applies to the attacked minion only, not the villain receiving overkill",()=>{
            var s=Start("hulk");var m=Card(s,"01101",Zone.Minions);s.Cards[m].Status.Tough=1;s.Villain.Status.Tough=1;var hp=s.Villain.Health;
            s=Settle(Run(s,new Effect(EffectKind.Damage,Hero(s),m,e.HitPoints(s,m)+2,Detail:"basic-attack-overkill-piercing")));
            Check(s.Cards[m].Zone!=Zone.Minions&&s.Villain.Health==hp&&s.Villain.Status.Tough==0,"The villain was not attacked");
        });
        Case(761,"Dauntless survives a checkpoint on the other player's turn and checks its controller's HP",()=>{
            var s=Start2("spider-man","she-hulk");Give(s,0,"16016",Zone.Upgrades);s=Fresh(s);
            var hero=s.Players[0].IdentityId;Check(e.HasKeyword(s,hero,Keyword.Retaliate),"Retaliate for seat 1");
            s.Players[0].Health--;Check(!e.HasKeyword(s,hero,Keyword.Retaliate),"Lost below starting HP");
        });
        Case(21,"The Black Order checks every player's engaged minions",()=>{
            var s=Start2("spider-man","she-hulk");var scheme=Card(s,"21087",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=2;
            Check(e.SchemeTargets(s,Hero(s)).Contains(scheme),"Unblocked");Engaged(s,0,"21090");
            Check(!e.SchemeTargets(s,Hero(s)).Contains(scheme),"Other seat's minion blocks removal");
        });
        Case(353,"Both Gang-Up printings attack with engaged minions after the villain",()=>{
            foreach(var code in new[]{"01189","02039"}){
                var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;var other=Engaged(s,1,"01101");
                s=RevealNew(s,code);var later=Engaged(s,0,"01101");var seen=new List<string>();
                s=Until(s,x=>{if(x.Activation is {} a&&!seen.Contains(a.EnemyId))seen.Add(a.EnemyId);return x.Window is null&&x.Decision is null&&x.Acknowledgment is null&&x.Activation is null;});
                Check(seen.SequenceEqual([s.Villain.CardId,later])&&!seen.Contains(other),code+" checks engagement after the villain");
            }
        });
        Case(13,"Iron Man reduces a teammate's upgrade cost, including Inspired",()=>{
            var s=Start2("spider-man","she-hulk");var iron=Give(s,0,"09039",Zone.Allies);var boost=Give(s,1,"01074",Zone.Hand);
            Check(e.Cost(s,boost,iron)==0,"Iron Man discounts another player's upgrade");
            Check(e.PlayTargets(s,boost).Contains(iron),"Can attach Inspired");
            var atk=AsPlayer(s,0,()=>e.Value(s,iron,Stat.Attack));s=Settle(Play(s,boost,target:iron));
            s.CurrentPlayer=0;Check(e.Value(s,iron,Stat.Attack)==atk+1,"The buff follows the ally");
            var second=Give(s,0,"21057",Zone.Hand);Check(!e.PlayTargets(s,second).Contains(iron),"Max one across printings");
        });
        Case(1269,"Attack Training modifies the other seat's X-Men ally and blocks a second Training",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,0,"32041",Zone.Allies);var training=Give(s,1,"32043",Zone.Hand);
            var atk=e.Value(s,ally,Stat.Attack);var hp=e.HitPoints(s,ally);
            Check(e.PlayTargets(s,training).Contains(ally),"Friendly X-Men ally");
            s=Settle(Play(s,training,Pay(s,1),ally));s.CurrentPlayer=0;
            Check(e.HitPoints(s,ally)==hp+2&&e.Value(s,ally,Stat.Attack)==atk+1,"Training bonus on owner's turn");
            Check(!e.PlayTargets(s,Give(s,0,"32013",Zone.Hand)).Contains(ally),"Max one Training");
        });
        Case(1387,"A dash cannot gain THW from Inspired",()=>{
            var s=Start("spider-man");var ally=Card(s,"01050",Zone.Allies);var upgrade=Card(s,"01074",Zone.Upgrades);
            s.Cards[upgrade].AttachedTo=ally;
            Check(e.AllyThwart(s,ally)==0&&e.Value(s,ally,Stat.Attack)==4,"Dash remains unavailable, attack increased");
        });
        Case(1510,"Double Agent includes the other player's deck and leaves card order unchanged",()=>{
            var s=Start2("spider-man","spider-woman");s.TurnUses.Clear();s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var top=s.ZonesOf(0)[Zone.PlayerDeck][0];s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,Hero(s)));
            var option=s.Decision!.Options.Single(o=>o.Effects?.Any(effect=>effect.TargetId==top)==true);
            s=Choose(s,option.Value);Check(s.ZonesOf(0)[Zone.PlayerDeck][0]==top,"Look only");
        });
        Case(204,"Pheromones can choose a teammate's minion and does not attack past guard",()=>{
            var s=Start2("spider-man","she-hulk");var m=Engaged(s,0,"01101");Engaged(s,1,"01101");var eventId=Give(s,1,"04036",Zone.Hand);
            Check(e.PlayTargets(s,eventId).Contains(m)&&e.PlayTargets(s,eventId).Contains(s.Villain.CardId),"Guard only stops attacks");
        });
        Case(987,"Spider-Ham reserves the toon counter required by an event",()=>{
            var s=Start("spider-ham");Card(s,"01101",Zone.Minions);
            foreach(var code in new[]{"30004","30005"}){
                var id=Card(s,code,Zone.Hand);
                foreach(var n in new[]{1,2}){
                    s.Cards[Hero(s)].Counters["toon"]=n;
                    Check(e.ResourceAbilities(s,id).Count(a=>GameEngine.ResourceCard(a.Id)==Hero(s))==n-1,"Reserve a counter for "+code);
                    Check(e.ResourceAbilities(s).Count(a=>GameEngine.ResourceCard(a.Id)==Hero(s))==n,"Other costs retain all counters");
                }
            }
        });
        Case(1208,"Molecular Decay respects guard, including the last available target",()=>{
            var s=Start("scarlet-witch");var guard=Card(s,"01101",Zone.Minions);var decay=Card(s,"15005",Zone.Hand);
            Check(e.PlayTargets(s,decay).SequenceEqual([guard]),"Cannot attack the villain");
        });
        Case(1132,"Healing as a cost requires the full amount, healing as an effect does not",()=>{
            var s=Start("thor");s.Player.Health=s.Player.MaxHealth-1;Pay(s,2);
            var stamina=Card(s,"25024",Zone.Hand);var shift=Card(s,"09016",Zone.Hand);
            Check(e.CanPlay(s,stamina,out _)&&!e.CanPlay(s,shift,out _),"One damage");s.Player.Health--;
            Check(e.CanPlay(s,shift,out _),"Two damage");
        });
        Case(1109,"Experimental Research can start with an empty hand",()=>{
            var s=Start("hulk",hero:false);var card=s.Zones[Zone.PlayerDeck][0];s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,Hero(s))));
            Check(s.Zones[Zone.PlayerDiscard].Contains(card)&&s.Zones[Zone.Hand].Count==0,"Draw before discarding");
        });
        Case(1099,"A stunned Hulk ally loses his attack without discarding from the deck",()=>{
            var s=Start("spider-man");var h=Card(s,"01050",Zone.Allies);s.Cards[h].Ready=true;s.Cards[h].Status.Stunned=1;
            var top=s.Zones[Zone.PlayerDeck][0];s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,h,s.Villain.CardId)));
            Check(s.Cards[h].Status.Stunned==0&&s.Zones[Zone.PlayerDeck][0]==top,"No attack trigger");
        });
        Case(1168,"A Mess of Things counts stunned characters at both seats",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,0,"01050",Zone.Allies);s.Cards[ally].Status.Stunned=1;s.Player.Status.Stunned=1;
            var plain=Settle(RevealNew(Start2("spider-man","she-hulk"),"02037"));s=Settle(RevealNew(s,"02037"));
            Check(Threat(s)==Threat(plain)+4,"Two stunned characters");
        });
        Case(1169,"Intangible Vision cannot initiate an attack event",()=>{
            var s=Start("vision");var strike=Card(s,"08013",Zone.Hand);Pay(s,2);
            Check(!e.CanPlay(s,strike,out _),"Intangible cannot attack");
        });
        Case(1229,"Vision sets Intangible aside until player setup, after mulligans (RR Appendix II)",()=>{
            var s=e.Create("vision",5,setup:k.Setup("vision","rhino"));
            Check(s.Zones[Zone.Hand].Count==5&&s.Zones[Zone.SetAside].Any(c=>s.Cards[c].DefinitionId.StartsWith("26002")),"Five cards before setup");
            s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[s.Zones[Zone.Hand][0]]));
            Check(s.Zones[Zone.Hand].Count==5&&e.HandSize(s)==6&&s.Zones[Zone.Upgrades].Any(c=>s.Cards[c].DefinitionId=="26002a"),"Intangible changes the next refill");
        });
        Case(3,"Pip the Troll can spend Karmic Staff plus a hand resource during an attack",()=>{
            var s=Start("adam-warlock");var pip=Card(s,"21032",Zone.Hand);var staff=Card(s,"21034",Zone.Upgrades);s.Cards[staff].Ready=true;
            var en=Card(s,"01088",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01104");
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>Offered(x,pip));
            Check(Offered(s,pip),"Pip in hand");
            s=Settle(Apply(s,new(CommandKind.Interrupt,s.Player.Id,pip,CardIds:[en],DecisionId:s.Window!.Id,ResourceAbilityIds:[staff])));
            Check(s.Cards[pip].Zone==Zone.Allies&&!s.Cards[staff].Ready,"Paid the symbols and put Pip in play");
        });
        Case(37,"Lie in Wait and Anticipation are limited to the player a minion engages",()=>{
            var s=Start2("spider-man","she-hulk");var wait=Give(s,0,"13017",Zone.Upgrades);var anticipation=Give(s,0,"25035",Zone.Upgrades);
            s.Cards[s.Players[0].IdentityId].Ready=false;
            s=Until(RevealNew(s,"01101"),x=>{Check(!Offered(x,wait)&&!Offered(x,anticipation)&&x.Decision?.SourceId!=wait&&x.Decision?.SourceId!=anticipation,"Wrong engagement");return false;});
            Check(!s.Cards[s.Players[0].IdentityId].Ready&&s.Cards[wait].Zone==Zone.Upgrades&&s.Cards[anticipation].Zone==Zone.Upgrades,"Both upgrades stay");
        });
        Case(318,"Armor Up can change Colossus before a villain activates against his teammate",()=>{
            var s=Start2("spider-man","colossus");s.TurnUses.Clear();s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var armor=Give(s,1,"32010",Zone.Hand);Give(s,1,"01088",Zone.Hand);s.CurrentPlayer=0;
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>Offered(x,armor));
            Check(Offered(s,armor),"When the villain would activate, no restriction on target");
        });
        Case(913,"Web Binding requires a mental resource before an activation can be interrupted",()=>{
            foreach(var symbol in new[]{"01089","01088"}){
                var s=Start("ghost-spider");var web=Card(s,"27006",Zone.Hand);Pay(s,2,symbol);
                s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>Offered(x,web));
                Check(Offered(s,web)==(symbol=="01089"),"Requirement [mental]");
            }
        });
        Case(800,"Hulk's energy discard defeats another player's last-hit-point ally",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,0,"01058",Zone.Allies);s.Cards[ally].Damage=e.HitPoints(s,ally)-1;
            var h=Give(s,1,"01050",Zone.Allies);s.Cards[h].Ready=true;k.Top(s,Zone.PlayerDeck,"01088");
            s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,h,s.Villain.CardId)));
            Check(s.ZonesOf(0)[Zone.PlayerDiscard].Contains(ally),"Defeated and in its owner's discard");
        });
        Case(879,"Mockingbird only offers undefeated villains and never a stalwart enemy",()=>{
            var s=Start("spider-man");var m=Card(s,"01101",Zone.Minions);s.Cards[m].Counters["stalwart"]=1;
            var bird=Card(s,"01083",Zone.Hand);s=Play(s,bird,Pay(s,2));
            Check(s.Decision!.Options.All(o=>o.Value!=m),"Stalwart is not a stun target");
            s=Start("spider-man","wrecking-crew");var outOfPlay=s.Villains.Single(v=>v.Key=="bulldozer");
            outOfPlay.Health=1;s=Settle(Run(s,new Effect(EffectKind.Damage,Hero(s),outOfPlay.CardId,1)));Check(s.Villains.Single(v=>v.Key=="bulldozer").Defeated,"Bulldozer defeated");bird=Card(s,"01083",Zone.Hand);s=Play(s,bird,Pay(s,2));
            Check(s.Decision!.Options.All(o=>o.Value!=outOfPlay.CardId)&&s.Decision.Options.Any(o=>o.Value==s.Villain.CardId),"Only active enemies can be stunned");
        });
        Case(388,"Identity THW bonuses do not increase event threat removal",()=>{
            var s=Start("spider-man");Card(s,"01065",Zone.Upgrades);s.MainScheme.Threat=8;var justice=Card(s,"01060",Zone.Hand);
            Check(e.ThwartValue(s)==2,"Hero gets +1 THW");s=Settle(Play(s,justice,Pay(s,1),s.MainScheme.CardId));
            Check(s.MainScheme.Threat==5,"Event removes the printed three");
        });
        Case(202,"Futurist looks at a short deck without adding cards from discard",()=>{
            var s=Start("iron-man",hero:false);foreach(var id in s.Zones[Zone.PlayerDeck].Skip(2).ToArray())Move(s,id,Zone.PlayerDiscard);
            var top=s.Zones[Zone.PlayerDeck].ToArray();s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,Hero(s)));
            Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(top),"Only the last two");
        });
        Case(1036,"Confusion does not waive Legal Practice's form requirement",()=>{
            var s=Start("she-hulk");s.Player.Status.Confused=1;var legal=Card(s,"01023",Zone.Hand);Pay(s,2);
            Check(e.Definition(s,legal).Name=="Legal Practice"&&!e.CanPlay(s,legal,out _),"Alter-ego only");
        });
        Case(222,"Intangible Vision cannot play defense events after an attack",()=>{
            var s=Start("vision");var flip=Card(s,"26019",Zone.Hand);Pay(s,1);k.Top(s,Zone.EncounterDeck,"01104");
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>Offered(x,flip));
            Check(!Offered(s,flip),"No defense event while Intangible");
        });
        Case(18,"A stun gained during Karmic Blast's cost does not replace the attack already initiated",()=>{
            var s=Start("adam-warlock");var church=Card(s,"21068",Zone.SideSchemes);s.Cards[church].Counters["threat"]=4;
            foreach(var c in s.Zones[Zone.PlayerDeck].ToArray())Move(s,c,Zone.PlayerDiscard);
            Card(s,"21044",Zone.PlayerDeck);var hp=s.Villain.Health;var blast=Card(s,"21038",Zone.Hand);
            s=SettleWith(Play(s,blast,Pay(s,2),s.Villain.CardId),"1");
            Check(s.Player.Status.Stunned==1&&s.Villain.Health==hp-5,"One aspect discarded, stun waits");
        });
        Case(1246,"Agent of Thanos gains surge if a tough card prevents all damage",()=>{
            var s=Start("spider-man");var spell=Card(s,"21076",Zone.Environments);s.Cards[spell].AssignedTo=s.Player.Id;
            var hp=s.Player.Health;s.Player.Status.Tough=1;var extra=k.Top(s,Zone.EncounterDeck,"01101");
            s=Settle(RevealNew(s,"21080"));Check(s.Player.Health==hp&&s.Player.Status.Tough==0&&s.Cards[extra].Zone==Zone.Minions,"Tough and then surge");
        });
        Case(1069,"A teammate can use Protective Ward to cancel a treachery",()=>{
            var s=Start2("spider-man","she-hulk");var ward=Give(s,0,"09007",Zone.Hand);var energy=Give(s,0,"01088",Zone.Hand);
            s=Until(RevealNew(s,"01186"),x=>Offered(x,ward));Check(Offered(s,ward)&&s.CurrentPlayer==0,"Offer to the other hero");
            var threat=s.MainScheme.Threat;s=Settle(Interrupt(s,ward,[energy]));Check(s.MainScheme.Threat==threat&&s.CurrentPlayer==1,"No scheme, original seat restored");
        });
        Case(1123,"Counterspell cancels an interrupt event only for its attached hero",()=>{
            foreach(var seat in new[]{0,1}){
                var s=Start2("spider-man","she-hulk");var ward=Give(s,1,"09007",Zone.Hand);var energy=Give(s,1,"01088",Zone.Hand);
                var curse=Attach(s,"09030",s.Players[seat].IdentityId);k.Top(s,Zone.EncounterDeck,"01104");
                s=Until(RevealNew(s,"01186"),x=>Offered(x,ward));var threat=s.MainScheme.Threat;
                s=Settle(Interrupt(s,ward,[energy]));
                Check((s.Cards[curse].Zone==Zone.EncounterDiscard)==(seat==1)&&(s.MainScheme.Threat>threat)==(seat==1),"Curse on seat "+seat);
            }
        });
        Case(1341,"Overwatch counts actual threat removed, not thwart strength",()=>{
            var s=Start("spider-ham");s.MainScheme.Threat=1;var side=Card(s,"01113",Zone.SideSchemes);s.Cards[side].Counters["threat"]=7;
            var watch=Card(s,"30019",Zone.Upgrades);s.Cards[watch].AttachedTo=s.MainScheme.CardId;
            var justice=Card(s,"01060",Zone.Hand);s=SettleWith(Play(s,justice,Pay(s,1),s.MainScheme.CardId),side);
            Check(s.MainScheme.Threat==0&&s.Cards[side].Counters["threat"]==6,"One copied threat");
        });
        Case(1203,"Clea can interrupt her consequential defeat",()=>{
            var s=Start("spider-man");var clea=Card(s,"09013",Zone.Allies);s.Cards[clea].Damage=e.HitPoints(s,clea)-1;s.Cards[clea].Ready=true;
            s=Until(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,clea,s.Villain.CardId)),x=>Offered(x,clea));
            Check(Offered(s,clea),"Clea offered");s=Settle(Interrupt(s,clea));Check(s.Zones[Zone.PlayerDeck].Contains(clea),"Shuffled back");
        });
        Case(406,"Serval Industries can shuffle just one available Quicksilver card",()=>{
            var s=Start("quicksilver",hero:false);var serval=Card(s,"14007",Zone.Supports);s.Cards[serval].Ready=true;
            foreach(var c in s.Zones[Zone.PlayerDiscard].ToArray())Move(s,c,Zone.PlayerDeck);
            var lone=Card(s,"14002",Zone.PlayerDiscard);s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,serval)),lone);
            Check(s.Zones[Zone.PlayerDeck].Contains(lone),"One available");
        });
        Case(429,"Avengers Assemble applies to an Avenger entering later in the phase",()=>{
            var s=Start2("captain-america","she-hulk");s.CurrentPlayer=0;var assemble=Give(s,0,"03015",Zone.Hand);
            s=Settle(Play(s,assemble,Pay(s,2)));var ally=Give(s,1,"03013",Zone.Allies);s.CurrentPlayer=1;
            Check(e.Value(s,ally,Stat.Attack)==e.Definition(s,ally).Attack+1&&e.AllyThwart(s,ally)==e.Definition(s,ally).Thwart+1,"Both stats for the other seat's new ally");
        });
        Case(1121,"Blaze of Glory applies to a late Guardian at another seat",()=>{
            var s=Start2("spider-man","she-hulk");var eventId=Give(s,1,"17015",Zone.Hand);
            s=Settle(Play(s,eventId,Pay(s,1)));var ally=Give(s,0,"16047",Zone.Allies);s.CurrentPlayer=0;
            Check(e.Value(s,ally,Stat.Attack)==e.Definition(s,ally).Attack+2,"Guardian at seat one");
        });
        Case(1549,"Drax's Other Knife grants retaliate only in hero form",()=>{
            foreach(var hero in new[]{true,false}){
                var s=Start("drax",hero:hero);Card(s,"19009",Zone.Upgrades);Check(e.HasKeyword(s,Hero(s),Keyword.Retaliate)==hero,"Knife form check");
            }
        });
        Case(201,"An exhausted ally cannot be declared as a defender",()=>{
            var s=Start("she-hulk");var ally=Card(s,"01050",Zone.Allies);s.Cards[ally].Ready=false;
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            Check(!e.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:ally,DecisionId:s.Activation!.Id)).Accepted,"Invalid defender refused");
        });
        Case(1389,"R&D Facility can boost a teammate's character for the phase",()=>{
            var s=Start2("spider-man","she-hulk");var hero=s.Players[0].IdentityId;var before=e.Value(s,hero,Stat.Attack);
            var rd=Give(s,1,"29020",Zone.Supports);s.Cards[rd].Ready=true;s.Cards[rd].Counters["research"]=3;
            s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,rd)),hero);
            Check(e.Value(s,hero,Stat.Attack)==before+1&&s.Cards[rd].Counters["research"]==2,"Another player's attack increased");
        });
        Case(982,"C.I.T.T. can ready another player's Guardian",()=>{
            var s=Start2("drax","she-hulk");var hero=s.Players[0].IdentityId;s.Cards[hero].Ready=false;
            var citt=Give(s,1,"17021",Zone.Supports);s.Cards[citt].Ready=true;var paid=Pay(s,2);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,citt));s=SettleWith(Apply(s,new(CommandKind.PlayCard,s.Player.Id,citt,CardIds:paid)),hero);
            Check(s.Cards[hero].Ready&&!s.Cards[citt].Ready,"Drax readied");
        });
        Case(1457,"Mantis can heal a teammate's identity",()=>{
            var s=Start2("spider-man","she-hulk");var ally=Give(s,1,"19002",Zone.Allies);s.Cards[ally].Ready=true;
            var hp=s.Players[0].Health;s.Players[0].Health-=4;
            s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,ally)),s.Players[0].IdentityId);
            Check(s.Players[0].Health==hp-1&&s.Cards[ally].Damage==1,"Mantis paid one and healed three");
        });
        Case(1413,"Piotr loses the extra tough card when he leaves hero form",()=>{
            var s=Start("colossus");s.TurnUses.Clear();s.Player.Status.Tough=2;
            s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Check(s.Player.Form==Form.AlterEgo&&s.Player.Status.Tough==1,"Only one tough without Steel Skin");
        });
        Case(1244,"Declining Kaluu leaves the deck in order",()=>{
            var s=Start("adam-warlock");var top=s.Zones[Zone.PlayerDeck].ToArray();var kaluu=Card(s,"21014",Zone.Hand);
            s=Play(s,kaluu,Pay(s,1));Check(s.Decision?.Options.Any(o=>o.Value=="pass")==true,"Optional search");
            s=Settle(Choose(s,"pass"));Check(s.Zones[Zone.PlayerDeck].SequenceEqual(top),"No shuffle");
        });
        Case(827,"Turn the Tide drawn by Clear the Area responds to that thwart",()=>{
            var s=Start("spider-man");s.MainScheme.Threat=2;var tide=k.Top(s,Zone.PlayerDeck,"15015");var clear=Card(s,"04049",Zone.Hand);
            s=Until(Play(s,clear,Pay(s,1),s.MainScheme.CardId),x=>Offered(x,tide));
            Check(Offered(s,tide)&&s.MainScheme.Threat==0,"Newly drawn response is available");
        });
        Case(1104,"Spider-Sense can draw Grasping Tendrils for the initiating attack",()=>{
            var s=Start("venom");var sense=Card(s,"20009",Zone.Upgrades);var tendrils=k.Top(s,Zone.PlayerDeck,"20003");Pay(s,2);
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>Offered(x,sense));
            Check(Offered(s,sense),"Spider-Sense offered");s=Until(Interrupt(s,sense),x=>Offered(x,tendrils));
            Check(Offered(s,tendrils),"Newly drawn interrupt is available");
        });
        Case(1070,"Foiled can cancel a boost on another player's scheme activation",()=>{
            var s=Start2("spider-man","she-hulk");var foiled=Give(s,0,"09038",Zone.Hand);
            k.Top(s,Zone.EncounterDeck,"01107");var before=s.MainScheme.Threat;
            s=Until(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"scheme")),x=>Offered(x,foiled));
            Check(Offered(s,foiled),"Offered at the other seat");
            s=Settle(Apply(s,new(CommandKind.Interrupt,s.Players[0].Id,foiled,DecisionId:s.Window!.Id)));
            Check(s.MainScheme.Threat==before+e.Value(s,s.Villain.CardId,Stat.Scheme),"Only base SCH");
        });
        Case(1353,"Agatha Harkness looks at the final three cards without resetting the deck",()=>{
            var s=Start("scarlet-witch",hero:false);var agatha=Card(s,"15007",Zone.Supports);s.Cards[agatha].Ready=true;
            foreach(var id in s.Zones[Zone.PlayerDeck].Skip(3).ToArray())Move(s,id,Zone.PlayerDiscard);
            var discard=s.Zones[Zone.PlayerDiscard].ToArray();
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,agatha)));
            Check(s.Zones[Zone.PlayerDeck].Count==2&&s.Zones[Zone.Hand].Count==1&&s.Zones[Zone.PlayerDiscard].SequenceEqual(discard),"One to hand and two to bottom");
        });
        Case(1308,"Avengers Tower discounts the next Avenger ally at either seat",()=>{
            var s=Start2("spider-man","she-hulk");var tower=Give(s,1,"03024",Zone.Supports);s.Cards[tower].Ready=true;
            var ally=Give(s,0,"03013",Zone.Hand);var before=e.Cost(s,ally);
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,tower)));s.CurrentPlayer=0;
            Check(e.Cost(s,ally)==before-1,"Teammate gets the reduction");
        });
        Case(1173,"Welcome Aboard can discount another player's ally with no ally in your hand",()=>{
            var s=Start2("spider-man","drax");var welcome=Give(s,1,"20027",Zone.Hand);
            var ally=Give(s,0,"03013",Zone.Hand);var before=e.Cost(s,ally);
            s=Settle(Play(s,welcome));s.CurrentPlayer=0;
            Check(e.Cost(s,ally)==before-2,"Teammate gets the reduction");
        });
        Case(911,"Spider-Woman's four aspect events are identity-specific for Induced Panic",()=>{
            foreach(var code in new[]{"04035","04036","04037","04038"}){
                var s=Start("spider-woman",hero:false);var panic=Card(s,"27153",Zone.Attachments);s.Cards[panic].AttachedTo=Hero(s);
                var card=Card(s,code,Zone.Hand);s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,panic)));
                Check(s.Cards[card].Zone==Zone.PlayerDiscard&&s.Cards[panic].Zone==Zone.EncounterDiscard,code+" discarded");
            }
        });
        Case(988,"Shoulder Cannon cannot ready again with zero ammo",()=>{
            var s=Start("war-machine");s.Cards[Hero(s)].Counters["ammo"]=0;var cannon=Card(s,"23007",Zone.Upgrades);s.Cards[cannon].Ready=true;
            var hp=s.Villain.Health;s=SettleWith(Apply(s,new(CommandKind.UseAbility,s.Player.Id,cannon)),s.Villain.CardId,"ready");
            Check(!s.Cards[cannon].Ready&&s.Villain.Health==hp-1,"Fired once, remained exhausted");
        });
        Case(1390,"Library Labyrinth's once per round limit is per player",()=>{
            var s=Start2("spider-man","she-hulk");var lab=Card(s,"16085a",Zone.Environments);s.MainScheme.Threat=12;
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,lab)));
            Check(!e.CanUseAbility(s,lab),"Used at this seat");s.CurrentPlayer=0;
            Check(e.CanUseAbility(s,lab),"Still available to the teammate");
        });
        Case(953,"Height Advantage is discarded when seat two begins its turn",()=>{
            var s=Start2("spider-man","she-hulk");s.CurrentPlayer=0;
            var height=Give(s,1,"28027",Zone.Upgrades);
            s=Settle(Apply(s,new(CommandKind.EndTurn,s.Player.Id)));
            Check(s.CurrentPlayer==1&&s.Cards[height].Zone==Zone.PlayerDiscard,"Second seat's turn began");
        });
        Case(951,"Surprise Attack includes the event damage modifier when changing form",()=>{
            var s=Start("spider-man",hero:false);var surprise=Card(s,"13014",Zone.Hand);var paid=Pay(s,1);var hp=s.Villain.Health;
            s.Cards[surprise].Counters["event:damage"]=2;
            s=Until(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)),x=>Offered(x,surprise));
            s=SettleWith(Interrupt(s,surprise,paid),s.Villain.CardId);
            Check(s.Villain.Health==hp-6,"Physical plus two bonus damage");
        });
        GameState DefeatFirstHero(GameState s)=>Settle(Run(s,
            new Effect(EffectKind.SetPlayer,s.Villain.CardId,Amount:0,Detail:"perspective"),
            new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Players[0].IdentityId,99),
            new Effect(EffectKind.SetPlayer,s.Villain.CardId,Detail:"perspective-end")));
        Case(183,"Defeating the other hero does not end the active player's turn",()=>{
            var s=Start2("spider-man","she-hulk");var turn=s.Turn;
            s=DefeatFirstHero(s);
            Check(s.Players[0].Eliminated&&s.CurrentPlayer==1&&s.Turn==turn&&s.Phase==Phase.Player,"Active player keeps the turn");
        });
        Case(456,"An eliminated player's obligation leaves the game and reveals a replacement",()=>{
            var s=Start2("spider-man","she-hulk");
            s=DefeatFirstHero(s);
            var obligation=k.Top(s,Zone.EncounterDeck,"01165");
            s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")));
            Check(s.Cards[obligation].Zone==Zone.EncounterDiscard,"Obligation discarded as a boost");
            Move(s,obligation,Zone.EncounterDeck);
            var minion=k.Top(s,Zone.EncounterDeck,"01101");
            s=Settle(e.RevealEncounter(Fresh(s),obligation));
            Check(s.Cards[obligation].Zone==Zone.Removed&&s.Cards[minion].Zone==Zone.Minions&&s.Player.Form==Form.Hero,"Replace without flipping the surviving hero");
        });
        Case(1174,"Surge on an obligation resolves for the player who received it",()=>{
            var s=Start2("spider-man","she-hulk");Give(s,0,"01090",Zone.Hand);
            var minion=k.Top(s,Zone.EncounterDeck,"01101");
            s=SettleWith(RevealNew(s,"01165"),"stay","discard");
            Check(s.Cards[minion].Zone==Zone.Minions&&GameEngine.EngagedPlayer(s,minion)==s.Players[0]&&s.CurrentPlayer==1,"Minion engages Peter, return to She-Hulk");
        });
        Case(197,"Business Problems exhausts non-Tech upgrades too",()=>{
            var s=Start("iron-man");var upgrade=Card(s,"01065",Zone.Upgrades);s.Cards[upgrade].Ready=true;
            s=SettleWith(RevealNew(s,"01170"),"stay","discard");
            Check(!s.Cards[upgrade].Ready,"Heroic Intuition exhausted");
        });
        Case(323,"Restrained compares ATK across both seats",()=>{
            var s=Start2("she-hulk","spider-man");var target=s.Players[0].IdentityId;
            var restrained=Card(s,"21083",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),restrained));
            Check(s.Cards[restrained].AttachedTo==target&&!s.Cards[target].Ready,"Highest ATK is at seat one");
        });
        Case(703,"Highway Robbery returns the captured cards to their individual owners",()=>{
            var s=Start2("spider-man","she-hulk");var a=Give(s,0,"01090",Zone.Hand);var b=Give(s,1,"01088",Zone.Hand);
            var side=Card(s,"01166",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),side));
            Check(s.Cards[a].AttachedTo==side&&s.Cards[b].AttachedTo==side,"Both cards captured");
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,Hero(s),side,20)));
            Check(s.ZonesOf(0)[Zone.Hand].Contains(a)&&s.ZonesOf(1)[Zone.Hand].Contains(b),"One returned to each player");
        });
        Case(1171,"Seek and Destroy finds the revealing player's nemesis",()=>{
            var s=Start2("spider-man","she-hulk");var set=e.Identity(s).NemesisSet;
            s=Settle(RevealNew(s,"24031"));
            Check(s.Zones[Zone.Minions].Any(m=>e.Definition(s,m).SetCode==set&&GameEngine.EngagedPlayer(s,m)==s.Player),"She-Hulk's nemesis engages her");
        });
        Case(1534,"An exhausted alter-ego can reload Compact Darts",()=>{
            var s=Start("spider-man",hero:false);var darts=Card(s,"27182a",Zone.Upgrades);s.Cards[Hero(s)].Ready=false;Pay(s,1);
            Check(e.CanUseAbility(s,darts),"Reload does not require exhausting the alter-ego");
        });
        Case(1499,"Mighty Avengers still boosts an Avenger ally after a checkpoint",()=>{
            var s=Start("captain-america");var ally=Card(s,"03013",Zone.Allies);var atk=e.Value(s,ally,Stat.Attack);
            Card(s,"21015",Zone.Supports);s=Fresh(s);
            Check(e.Value(s,ally,Stat.Attack)==atk+1,"Restored static modifier");
        });
        Case(944,"Helicarrier discounts the event stored under the Black Panther ally",()=>{
            var s=Start("war-machine");var panther=Card(s,"23012",Zone.Allies);var save=Card(s,"23018",Zone.Captured);
            s.Cards[save].AttachedTo=panther;var heli=Card(s,"01092",Zone.Supports);s.Cards[heli].Ready=true;
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,heli)));
            Check(e.Cost(s,save)==e.Definition(s,save).Cost-1&&e.CanPlay(s,save,out _),"Discounted event playable from storage");
        });
        Case(1352,"Both Goblin Gliders lose their ATK bonus when discarded",()=>{
            foreach(var code in new[]{"02019","02033"}){
                var s=Start("spider-man");var atk=e.VillainAttack(s);var glider=Card(s,code,Zone.Attachments);s.Cards[glider].AttachedTo=s.Villain.CardId;
                Check(e.VillainAttack(s)==atk+1,"Attached bonus");var pay=Pay(s,1,"01088");
                s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,glider));s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,glider,CardIds:pay)));
                Check(e.VillainAttack(s)==atk&&s.Cards[glider].Zone==Zone.EncounterDiscard,"Printed ATK restored");
            }
        });
        Case(398,"Pumpkin Bombs waits for the villain it is attached to",()=>{
            var s=Start("spider-man","wrecking-crew");var bombs=Card(s,"02021",Zone.Attachments);var other=s.Villains.First(v=>v!=s.Villain).CardId;
            s.Cards[bombs].AttachedTo=other;s.Player.Health=s.Player.MaxHealth=40;
            s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack-noboost")));
            Check(s.Cards[bombs].Zone==Zone.Attachments,"Wait for the attached villain");
            s=Settle(Run(s,new Effect(EffectKind.Activate,other,Detail:"attack-noboost")));
            Check(s.Cards[bombs].Zone==Zone.EncounterDiscard,"Discarded after that villain attacks");
        });
        Case(257,"An ally retaliates after tough absorbs the attack",()=>{
            var s=Start("spider-man");var ally=Card(s,"04014",Zone.Allies);s.Cards[ally].Ready=true;s.Cards[ally].Status.Tough=1;var hp=s.Villain.Health;
            s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack-noboost")),ally);
            Check(s.Cards[ally].Damage==0&&s.Cards[ally].Status.Tough==0&&s.Villain.Health==hp-1,"No damage taken, retaliate 1");
        });
        Case(635,"Zone of Silence includes a thwart event bonus",()=>{
            var s=Start("adam-warlock");var zone=Card(s,"21050",Zone.Hand);s.MainScheme.Threat=7;s.Cards[zone].Counters["event:threat"]=1;
            s=SettleWith(Play(s,zone,Pay(s,e.Definition(s,zone).Cost),s.MainScheme.CardId),"2");
            Check(s.MainScheme.Threat==4,"Two cards plus one bonus threat");
        });
        Case(858,"Riri can overpay a mental cost but receives only one progress counter (RR Cost)",()=>{
            var s=Start("ironheart",hero:false);var paid=Pay(s,2,"01089");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,Hero(s)));
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,Hero(s),CardIds:paid)));
            Check(paid.All(c=>s.Cards[c].Zone==Zone.PlayerDiscard)&&s.Cards[Hero(s)].Counters.GetValueOrDefault("progress")==1,"Excess resources are lost");
        });
    }
}
