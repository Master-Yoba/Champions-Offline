using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CaptainAmericaChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true,string identity="captain-america")
        {var s=k.Start(k.Setup(identity,"rhino"),13,hero);k.ClearHand(s);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Choose(GameState s,string value)=>k.Choose(e.Restore(e.Checkpoint(s)),value);
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Interrupt(GameState s,string? id)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,DecisionId:s.Window!.Id));
        GameState Play(GameState s,string id,List<string>? pay=null,string? target=null)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:pay??[]));}
        GameState Run(GameState s,params Effect[] effects)
        {s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Fresh(GameState s,string code,Zone zone)
        {var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        List<string> Pay(GameState s,int count,string code="01090")=>Enumerable.Range(0,count).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        string Top(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        Test("setup searches Shield after mulligan, preserves identity values and precon recipe",()=>
        {
            for(uint seed=1;seed<=10;seed++)
            {
                var s=e.Create("cap",seed,setup:k.Setup("captain-america"));
                Check(s.Player.Health==11&&e.HandSize(s)==6&&e.IdentityRecovery(s)==3,"Steve values");
                s=Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:s.Zones[Zone.Hand].ToList()));
                Check(s.Zones[Zone.Hand].Count(id=>s.Cards[id].DefinitionId=="03009")==1,"Shield after mulligan");
                s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==2&&e.ThwartValue(s)==2&&e.HandSize(s)==5,"Hero values");
            }
            var d=e.Catalog.Decks["captain-america-leadership"];Check(d.MarvelCdbDeckId==51373&&d.Cards.Values.Sum()==40,"Published printed precon");
        });
        Test("Living Legend discounts only the first played ally, across forms and put-into-play",()=>
        {
            var s=Start(false);var ally=k.Put(s,"03013",Zone.Hand);var resource=Fresh(s,"01088",Zone.Hand);
            Check(e.Cost(s,ally)==1,"First ally discount");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(e.Cost(s,ally)==1,"Cancel retains discount");
            s=Settle(Play(s,ally,[resource]));var another=k.Put(s,"03002",Zone.Hand);Check(e.Cost(s,another)==3,"Discount spent on actual play");
            s=Start(false);var jet=k.Put(s,"03019",Zone.Supports);s.Cards[jet].Counters["time"]=3;ally=k.Put(s,"03013",Zone.Hand);
            s=Settle(Choose(Use(s,jet),ally));another=k.Put(s,"03002",Zone.Hand);Check(e.Cost(s,another)==2,"Putting ally into play does not consume discount");
            s=Start();ally=k.Put(s,"03013",Zone.Hand);s=Settle(Play(s,ally,Pay(s,1)));s.TurnUses.Clear();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));another=k.Put(s,"03002",Zone.Hand);Check(e.Cost(s,another)==3,"Earlier hero-form ally still counts");
        });
        Test("I Can Do This All Day pays a chosen discard, readies once and respects All Tied Up",()=>
        {
            var s=Start();s.Cards[s.Player.IdentityId].Ready=false;var card=Fresh(s,"01088",Zone.Hand);
            s=Use(s,s.Player.IdentityId);Check(!s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.Hand].Contains(card),"Cost waits for choice");s=Choose(s,card);
            Check(s.Cards[s.Player.IdentityId].Ready&&s.Cards[card].Zone==Zone.PlayerDiscard,"Ready and discard");s.Cards[s.Player.IdentityId].Ready=false;Fresh(s,"01089",Zone.Hand);Check(!e.CanUseAbility(s,s.Player.IdentityId),"Once per round");
            s.RoundUses.Clear();var tied=k.Put(s,"02048",Zone.Attachments);s.Cards[tied].AttachedTo=s.Player.IdentityId;Check(!e.CanUseAbility(s,s.Player.IdentityId),"Cannot pay for prohibited ready");
        });
        Test("Agent 13 optional entry response removes threat without thwarting",()=>
        {
            var s=Start(false);s.MainScheme.Threat=3;var id=k.Put(s,"03002",Zone.Hand);s=Play(s,id,Pay(s,1));Check(s.Decision is not null,"Optional response");
            s=Choose(s,s.MainScheme.CardId);Check(s.MainScheme.Threat==1,"Remove 2");
        });
        Test("Fearless Determination draws and its THW bonus expires with the phase",()=>
        {
            var s=Start();var id=k.Put(s,"03003",Zone.Hand);s=Play(s,id);Check(e.ThwartValue(s)==3&&s.Zones[Zone.Hand].Count==1,"Draw and THW");s=Settle(k.EndTurn(s));Check(e.ThwartValue(s)==2,"Phase expiry");
            s=Start(false);id=k.Put(s,"03003",Zone.Hand);Check(!e.CanPlay(s,id,out _),"Hero only");
        });
        foreach(var symbol in new[]{"01090","01088","01000"})Test("Heroic Strike damage, paid-symbol stun and Tough: "+symbol,()=>
        {
            var s=Start();s.Villain.Health=s.Villain.MaxHealth=30;var id=k.Put(s,"03004",Zone.Hand);var code=symbol=="01000"?"01062":symbol;
            var pay=Pay(s,3,code);s=Settle(Play(s,id,pay,s.Villain.CardId));Check(s.Villain.Health==24&&s.Villain.Status.Stunned==(symbol=="01088"?0:1),"Damage and paid symbol");
            s=Start();s.Villain.Status.Tough=1;id=k.Put(s,"03004",Zone.Hand);s=Settle(Play(s,id,Pay(s,2),s.Villain.CardId));Check(s.Villain.Health==14&&s.Villain.Status.Tough==0&&s.Villain.Status.Stunned==1,"Tough does not prevent stun");
        });
        Test("Shield Block prevents direct or attack damage in either form and exhausts Shield",()=>
        {
            foreach(var hero in new[]{false,true})foreach(var attack in new[]{false,true})
            {
                var s=Start(hero);var shield=k.Put(s,"03009",Zone.Upgrades);var block=k.Put(s,"03005",Zone.Hand);
                s=attack?e.BeginAttack(s,s.Villain.CardId,5):Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,s.Player.IdentityId,5));
                s=Interrupt(s,block);s=Settle(s);Check(s.Player.Health==11&&!s.Cards[shield].Ready,"Prevents full packet");
                block=k.Put(s,"03005",Zone.Hand);s=e.BeginAttack(s,s.Villain.CardId,1);Check(s.Window is null,"Exhausted Shield not eligible");
            }
        });
        Test("Shield Block against an undefended attack makes Captain America the defender (RR Defense)",()=>
        {
            var s=Start();k.Put(s,"03009",Zone.Upgrades);var block=k.Put(s,"03005",Zone.Hand);var counter=k.Put(s,"01077",Zone.Hand);Top(s,"01158");
            s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.AttackDamage&&s.Activation!.DefenderId is null,"Undefended attack offers Shield Block");
            s=Interrupt(s,block);
            for(var n=0;n<20&&s.Acknowledgment is not null;n++)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.HeroDefended&&s.Cards[s.Player.IdentityId].Ready,"Hero defended without exhausting");
            Check(s.Player.Health==11&&e.WindowOptions(s).Any(o=>o.CardId==counter),"Hero defense offers Counter-Punch");
        });
        Test("Backflip against an undefended minion attack defends and keeps the prevented narration (D11)",()=>
        {
            var s=Start(identity:"spider-man");var back=k.Put(s,"01003",Zone.Hand);var minion=k.Put(s,"01102",Zone.Minions);
            s=e.ActivateEnemy(s,minion,true);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Window?.Kind==WindowKind.AttackDamage&&e.InterruptOptions(s).Contains(back),"Backflip offered");
            var health=s.Player.Health;s=Interrupt(s,back);var kinds=new List<string>();
            for(var n=0;n<20&&(s.Acknowledgment is not null||s.Window is not null);n++){if(s.Acknowledgment is {} a){kinds.Add(a.Kind);s=k.Ack(s);}else s=Interrupt(s,null);}
            Check(s.Player.Health==health&&!kinds.Contains("MinionComplete")&&s.Events.Any(x=>x.Kind=="Interrupt"&&x.SourceId==back),"Prevented attack has no completion notice");
        });
        Test("Shield Toss pays selected discards, returns Shield, selects distinct enemies and survives reload",()=>
        {
            var s=Start();var shield=k.Put(s,"03009",Zone.Upgrades);var toss=k.Put(s,"03006",Zone.Hand);var cards=Pay(s,2);var minion=k.Put(s,"01102",Zone.Minions);
            s=Play(s,toss);k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options[0].Id+","+s.Decision.Options[0].Id));
            s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision.Id,ChoiceId:string.Join(',',s.Decision.Options.Select(o=>o.Id))));
            Check(cards.All(c=>s.Cards[c].Zone==Zone.PlayerDiscard)&&s.Cards[shield].Zone==Zone.Hand,"Costs committed");
            s=Choose(s,minion);Check(s.Decision!.Options.All(o=>o.Value!=minion),"Distinct targets");s=Settle(Choose(s,s.Villain.CardId));Check(s.Villain.Health==10&&s.Cards[minion].Zone==Zone.EncounterDiscard,"Two 4-damage targets");
        });
        Test("Shield Toss with one discard completes, and Stunned replaces damage after costs",()=>
        {
            foreach(var stunned in new[]{false,true})
            {
                var s=Start();s.Player.Status.Stunned=stunned?1:0;var shield=k.Put(s,"03009",Zone.Upgrades);var toss=k.Put(s,"03006",Zone.Hand);var card=Pay(s,1)[0];
                s=Play(s,toss);s=Choose(s,card);s=Settle(s);Check(s.Cards[shield].Zone==Zone.Hand&&s.Player.Status.Stunned==0&&s.Villain.Health==(stunned?14:10),"Single selection completes and pays costs");
            }
        });
        Test("Steve's Apartment draws and heals only in alter ego",()=>
        {
            var s=Start(false);s.Player.Health=9;var id=k.Put(s,"03007",Zone.Supports);s=Use(s,id);Check(s.Player.Health==10&&s.Zones[Zone.Hand].Count==1&&!s.Cards[id].Ready,"Draw heal exhaust");
            s=Start();id=k.Put(s,"03007",Zone.Supports);Check(!e.CanUseAbility(s,id),"Alter ego only");
        });
        Test("Helmet can replace hero defeat at one HP, pass loses, and alter ego has no interrupt",()=>
        {
            foreach(var use in new[]{true,false})
            {
                var s=Start();var id=k.Put(s,"03008",Zone.Upgrades);s=e.BeginAttack(s,s.Villain.CardId,20);
                Check(s.Window?.Kind==WindowKind.CharacterDefeat&&s.Player.Health==0&&s.Result=="InProgress","Defeat is pending");s=Settle(Interrupt(s,use?id:null));
                Check(use?s.Player.Health==1&&s.Cards[id].Zone==Zone.PlayerDiscard:s.Result=="Defeat","Use/pass branches");
            }
            var ae=Start(false);k.Put(ae,"03008",Zone.Upgrades);ae=e.BeginAttack(ae,ae.Villain.CardId,20);Check(ae.Result=="Defeat","Captain America only");
        });
        Test("Shield grants hero DEF and Retaliate; Restricted discards to two",()=>
        {
            var s=Start();k.Put(s,"03009",Zone.Upgrades);Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==3&&e.KeywordValue(s,s.Player.IdentityId,Keyword.Retaliate)==1,"Hero bonuses");
            // Controlled duplicate instances exercise the generic keyword limit, independently of uniqueness.
            Fresh(s,"03009",Zone.Upgrades);var third=Fresh(s,"03009",Zone.Upgrades);s=Run(s,new Effect(EffectKind.RestrictedLimit,third));s=Choose(s,third);Check(s.Zones[Zone.Upgrades].Count==2,"Restricted limit");
            s.TurnUses.Clear();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(e.KeywordValue(s,s.Player.IdentityId,Keyword.Retaliate)==0,"Hero named bonuses absent in AE");
        });
        Test("Serums generate Physical in either form; Enhanced Awareness uses three Mental counters in hero form",()=>
        {
            foreach(var hero in new[]{false,true})
            {
                var s=Start(hero);var serum=k.Put(s,"03010",Zone.Upgrades);Check(e.ResourceAbilities(s).Any(a=>a.Id==serum&&a.Symbol=="Physical"),"Serum resource");
            }
            var x=Start();x.Player.Health=1;var aware=k.Put(x,"03034",Zone.Hand);x=Settle(Play(x,aware,Pay(x,1)));Check(x.Cards[aware].Counters["mental"]==3,"Uses initialized");
            for(var n=3;n>0;n--){x.Cards[aware].Ready=true;var eventId=k.Put(x,"01086",Zone.Hand);x=Apply(x,new(CommandKind.InitiatePlay,x.Player.Id,eventId));x=Settle(Apply(x,new(CommandKind.PlayCard,x.Player.Id,eventId,ResourceAbilityIds:[aware])));}
            Check(x.Cards[aware].Zone==Zone.PlayerDiscard,"Discard depleted Uses");
        });
        Test("Falcon looks without reordering, then removes one threat per treachery with separate choices",()=>
        {
            var s=Start();s.MainScheme.Threat=2;var side=k.Put(s,"01109",Zone.SideSchemes);s.Cards[side].Counters["threat"]=2;
            Top(s,"01186");Top(s,"01187");Top(s,"01101");var deck=s.Zones[Zone.EncounterDeck].ToArray();var id=k.Put(s,"03011",Zone.Hand);s=Play(s,id,Pay(s,2));s=Choose(s,"look");Check(s.Acknowledgment is not null&&s.Zones[Zone.EncounterDeck].SequenceEqual(deck),"Look without rearrange");
            s=k.Ack(s);s=Choose(s,side);s=Choose(s,s.MainScheme.CardId);Check(s.Cards[side].Counters["threat"]==1&&s.MainScheme.Threat==1,"Separate scheme choices");
        });
        Test("Squirrel Girl damages every enemy through Guard and Tough independently",()=>
        {
            var s=Start();var guard=k.Put(s,"01101",Zone.Minions);s.Cards[guard].Status.Tough=1;var id=k.Put(s,"03013",Zone.Hand);s=Play(s,id,Pay(s,1));s=Settle(Choose(s,"damage"));Check(s.Villain.Health==13&&s.Cards[guard].Status.Tough==0&&s.Cards[guard].Damage==0,"Each enemy packet");
        });
        Test("Wonder Man requires a discard before exhausting, even when Stunned",()=>
        {
            foreach(var stunned in new[]{false,true})
            {
                var s=Start();var id=k.Put(s,"03014",Zone.Allies);Check(!e.CanAllyAttack(s,id),"No hand cannot attack");var card=Pay(s,1)[0];s.Cards[id].Status.Stunned=stunned?1:0;
                s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,id,s.Villain.CardId));Check(s.Cards[id].Ready,"Await cost before exhaust");s=Settle(Choose(s,card));
                Check(!s.Cards[id].Ready&&s.Cards[card].Zone==Zone.PlayerDiscard&&s.Villain.Health==(stunned?14:11)&&s.Cards[id].Damage==(stunned?0:1),"Cost and status replacement");
            }
        });
        Test("Avengers Assemble readies Avengers, limits one per round and affects later entrants until phase end",()=>
        {
            var s=Start();s.Cards[s.Player.IdentityId].Ready=false;var avenger=k.Put(s,"03014",Zone.Allies);s.Cards[avenger].Ready=false;var agent=k.Put(s,"03002",Zone.Allies);s.Cards[agent].Ready=false;
            var id=k.Put(s,"03015",Zone.Hand);s=Settle(Play(s,id,Pay(s,2)));Check(s.Cards[avenger].Ready&&!s.Cards[agent].Ready&&e.Value(s,s.Player.IdentityId,Stat.Attack)==3,"Trait filter and ready");
            var later=k.Put(s,"03013",Zone.Allies);Check(e.Value(s,later,Stat.Attack)==2,"Later entrant receives lasting bonus");id=k.Put(s,"03015",Zone.Hand);Pay(s,2);Check(!e.CanPlay(s,id,out _),"Once per round");
            s=Settle(k.EndTurn(s));if(s.Result=="InProgress")Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==2,"Phase expiry");
        });
        Test("Strength In Numbers handles zero, one and multiple selected allies without consequences",()=>
        {
            foreach(var count in new[]{0,1,2})
            {
                var s=Start();var a=k.Put(s,"03002",Zone.Allies);var b=k.Put(s,"03014",Zone.Allies);var id=k.Put(s,"03017",Zone.Hand);s=Play(s,id);
                s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Take(count).Select(o=>o.Id))));
                Check(s.Zones[Zone.Hand].Count==count&&new[]{a,b}.Count(x=>!s.Cards[x].Ready)==count&&s.Cards[a].Damage==0&&s.Cards[b].Damage==0,"Selected allies and draw");
            }
        });
        Test("Quinjet responses can be ordered, skipped, checkpointed and used without exhausting",()=>
        {
            var s=Start(false);var a=k.Put(s,"03019",Zone.Supports);var b=Fresh(s,"03019",Zone.Supports);s.Phase=Phase.VillainBoundary;s=e.CompleteRound(s);
            Check(s.Decision?.Options.Count==3,"Two responses and pass");s=Choose(s,"1");s=Choose(s,"pass");Check(s.Cards[b].Counters["time"]==1&&!s.Cards[a].Counters.ContainsKey("time"),"Chosen order and pass rest");
            s.Cards[b].Counters["time"]=2;s.Cards[b].Ready=false;var ally=k.Put(s,"03013",Zone.Hand);s=Settle(Choose(Use(s,b),ally));Check(s.Cards[b].Zone==Zone.PlayerDiscard&&s.Cards[ally].Zone==Zone.Allies,"Put then discard jet");
        });
        Test("Avengers Tower filters and preserves its discount through another card and cancel",()=>
        {
            var s=Start();var tower=k.Put(s,"03024",Zone.Supports);Check(e.AllyLimit(s)==4,"No allies qualifies");var agent=k.Put(s,"03002",Zone.Allies);Check(e.AllyLimit(s)==3,"Non-Avenger breaks limit");Move(s,agent,Zone.PlayerDiscard);
            var ally=k.Put(s,"03013",Zone.Hand);s=Use(s,tower);Check(e.Cost(s,ally)==1,"Avenger discount");var eventId=k.Put(s,"03003",Zone.Hand);s=Play(s,eventId);Check(e.Cost(s,ally)==1,"Other play preserves discount");
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(e.Cost(s,ally)==1,"Cancel preserves discount");s=Settle(Play(s,ally,Pay(s,1)));Check(e.Cost(s,ally)==2,"Qualifying play consumes");
        });
        Test("Honorary Avenger adds trait and HP, enforces target limit and cleans up when removed",()=>
        {
            var s=Start();var ally=k.Put(s,"03002",Zone.Allies);var card=k.Put(s,"03025",Zone.Hand);s=Settle(Play(s,card,target:ally));Check(e.HasTrait(s,ally,"Avenger")&&e.HitPoints(s,ally)==4,"Trait and HP");var copy=Fresh(s,"03025",Zone.Hand);Check(!e.PlayTargets(s,copy).Contains(ally),"One per character");
            s.Cards[ally].Damage=3;s=Settle(Run(s,new Effect(EffectKind.Discard,card,card)));Check(s.Cards[ally].Zone==Zone.PlayerDiscard,"Lost HP can defeat attached ally");
            s=Start(false,identity:"spider-man");card=k.Put(s,"03025",Zone.Hand);Check(!e.CanPlay(s,card,out _),"Identity requires Avenger");
        });
        Test("Enraged adds attack and consequential damage only after a completed attack",()=>
        {
            var s=Start();var ally=k.Put(s,"03002",Zone.Allies);var card=k.Put(s,"03031",Zone.Hand);s=Settle(Play(s,card,Pay(s,1),ally));s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)));Check(s.Villain.Health==11&&s.Cards[ally].Damage==2,"ATK +2 and consequence +1");
        });
        Test("Followed interrupts side-scheme defeat before the scheme and attachment leave play",()=>
        {
            var s=Start();var side=k.Put(s,"01109",Zone.SideSchemes);s.Cards[side].Counters["threat"]=1;var followed=k.Put(s,"03032",Zone.Hand);s=Settle(Play(s,followed,Pay(s,1),side));s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:side));
            Check(s.Cards[side].Zone==Zone.SideSchemes&&s.Cards[followed].Zone==Zone.Upgrades&&s.Decision is not null,"Interrupt before discard");s=Settle(Choose(s,"damage"));Check(s.Villain.Health==10&&s.Cards[side].Zone==Zone.EncounterDiscard&&s.Cards[followed].Zone==Zone.PlayerDiscard,"Damage then defeat cleanup");
        });
        Test("Expert Defense is offered before boost reveal and modifies only this defense",()=>
        {
            var s=Start();var id=k.Put(s,"03033",Zone.Hand);Top(s,"01118");s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:s.Player.IdentityId,DecisionId:s.Activation!.Id));Check(s.Window?.Kind==WindowKind.HeroDefending&&s.Activation!.Defense==2,"Defense interrupt timing");
            s=Settle(Interrupt(s,id));Check(s.Player.Health==11&&e.Value(s,s.Player.IdentityId,Stat.Defense)==2,"This attack only: 2 ATK + 3 boost icons against 2+3 DEF");
        });
        Test("Man Out of Time supports exhaust removal and rounded-down discard choice",()=>
        {
            var s=Start(false);var obligation=k.Put(s,"03026",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,obligation));Check(s.Cards[obligation].Zone==Zone.Removed,"Exhaust removal");
            s=Start(false);s.Cards[s.Player.IdentityId].Ready=false;Pay(s,3);obligation=k.Put(s,"03026",Zone.EncounterDeck);s=e.RevealEncounter(s,obligation);s=Settle(s);Check(s.Zones[Zone.Hand].Count==2,"Half rounded down, single selection");
        });
        Test("Hit Squad deals printed boost icons; Zemo blocks hero thwart but permits allies",()=>
        {
            var s=Start();Top(s,"01118");var id=k.Put(s,"03027",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,id));Check(s.Player.Health==8,"Three boost icons");
            var zemo=k.Put(s,"03028",Zone.Minions);s.MainScheme.Threat=3;Check(!e.CanThwart(s),"Identity cannot thwart");var eventId=k.Put(s,"01060",Zone.Hand);Pay(s,2);Check(!e.CanPlay(s,eventId,out _),"Thwart event prohibited");var ally=k.Put(s,"03002",Zone.Allies);s=Settle(Apply(s,new(CommandKind.AllyThwart,s.Player.Id,ally,s.MainScheme.CardId)));Check(s.MainScheme.Threat==1,"Ally unaffected");
        });
        Test("Hydra Soldier reprint Guard and defeat response; Hail Hydra attacks or searches",()=>
        {
            var s=Start();var soldier=k.Put(s,"03029",Zone.Minions);Check(!e.EnemyTargets(s,true).Contains(s.Villain.CardId),"Guard");var dealt=s.Zones[Zone.DealtEncounter].Count;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,soldier,4)));Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"Defeat encounter");
            s=Start();soldier=k.Put(s,"03029",Zone.Minions);var hail=k.Put(s,"03030",Zone.EncounterDeck);var hp=s.Player.Health;s=Settle(e.RevealEncounter(s,hail));Check(s.Player.Health==hp-2,"Hydra attack");
            s=Start(false);soldier=k.Put(s,"03029",Zone.EncounterDeck);hail=k.Put(s,"03030",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,hail));Check(s.Zones[Zone.Minions].Any(id=>e.HasTrait(s,id,"Hydra")),"Search without hero attack");
        });
        Test("New ally entry responses wait for the ally-limit discard",()=>
        {
            foreach(var code in new[]{"03002","03011","03013"})
            {
                var s=Start();s.MainScheme.Threat=2;k.Put(s,"01066",Zone.Allies);k.Put(s,"01083",Zone.Allies);k.Put(s,"03014",Zone.Allies);
                var id=k.Put(s,code,Zone.Hand);s=Play(s,id,Pay(s,2));Check(s.Decision!.Prompt.StartsWith("Choose an ally to discard"),"Limit before entry response");
                s=Settle(Choose(s,id));Check(s.Cards[id].Zone==Zone.PlayerDiscard&&s.MainScheme.Threat==2&&s.Villain.Health==14,"Discarded ally cannot offer its response");
            }
        });
        Test("Single-card Legal Practice still resolves its multi-selection continuation",()=>
        {
            var s=Start(false,"she-hulk");s.MainScheme.Threat=3;var eventId=k.Put(s,"01023",Zone.Hand);var card=Pay(s,1)[0];
            s=Choose(Play(s,eventId),card);s=Settle(s);Check(s.MainScheme.Threat==2,"Single discard removes one threat");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with new and earlier heroes",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"captain-america","spider-man"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="cap"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)cards[d.Id]=d.Unique?1:d.DeckLimit;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Values.Sum()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Values.Sum());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true,Count:50},hero+" "+aspect+" stress deck");
                Check(pack.All(d=>cards.ContainsKey(d.Id)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000102",DeckList=new("Captain America pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.2-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
        Test("Core reprints share resources, entry responses and uniqueness across codes",()=>
        {
            var s=Start();var old=k.Put(s,"01083",Zone.Allies);var copy=k.Put(s,"03020",Zone.Hand);Pay(s,2);Check(!e.CanPlay(s,copy,out _),"Unique title across printings");Move(s,old,Zone.PlayerDiscard);s=Settle(Play(s,copy,Pay(s,2)));Check(s.Cards[copy].Zone==Zone.Allies,"Reprinted Mockingbird enters");
            s=Start();var hawk=k.Put(s,"03012",Zone.Hand);s=Settle(Play(s,hawk,Pay(s,2)));Check(s.Cards[hawk].Counters["arrow"]==4,"Reprinted Hawkeye counters");
            foreach(var code in new[]{"03021","03022","03023"})Check(e.Catalog.Definitions[code].Resources.Sum(r=>r.Amount)==2,"Double resources");
        });
    }
}
