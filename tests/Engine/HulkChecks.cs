using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C5.8. RR v1.8: Attack (Enemy Activation), Labeled Ability, Move, Printed, Status Cards,
// Retaliate, Costs and Inner Demons errata. FFG rulings: docs/rules/rulings.md#hulk-c58.
static class HulkChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.8 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true,string identity="hulk"){var s=k.Start(k.Setup(identity,"rhino"),5,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Choose(GameState s,string v)=>k.Choose(e.Restore(e.Checkpoint(s)),v);
        GameState ChooseMany(GameState s,params string[] ids)=>Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Where(o=>ids.Contains(o.Value)).Select(o=>o.Id))));
        GameState Use(GameState s,string id,int? index=null)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id,AbilityIndex:index));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null,List<string>? abilities=null)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[],ResourceAbilityIds:abilities));}
        GameState Interrupt(GameState s,string? id,List<string>? paid=null,List<string>? abilities=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id,ResourceAbilityIds:abilities));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(e.Restore(e.Checkpoint(s)),id);}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        List<string> Resources(GameState s,int n,string code="08006")=>Enumerable.Range(0,n).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        string Hero(GameState s)=>s.Player.IdentityId;
        GameState Until(GameState s,WindowKind kind)
        {for(var i=0;i<30&&s.Window?.Kind!=kind;i++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Interrupt(s,null);else break;}return s;}
        GameState Attack(GameState s,string enemy,string defender="none")
        {s=Run(s,new Effect(EffectKind.Activate,enemy,Detail:"attack"));while(s.Acknowledgment is not null||s.Decision is not null){if(s.Acknowledgment is not null)s=k.Ack(s);else s=Choose(s,"pass");}return Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation!.Id));}

        Test("identity values, published precon 31400",()=>
        {
            var s=Start();Check(s.Player.Health==18&&e.HandSize(s)==4&&e.ThwartValue(s)==0&&e.Value(s,Hero(s),Stat.Attack)==3&&e.Value(s,Hero(s),Stat.Defense)==3,"Hulk values");
            s=Start(false);Check(e.HandSize(s)==5&&e.IdentityRecovery(s)==4,"Banner values");
            var d=e.Catalog.Decks["hulk-aggression"];Check(d.MarvelCdbDeckId==31400&&d.Cards.Values.Sum()==40,"Printed precon");
            Check(e.Catalog.Decks.Values.Count(d=>d.Identity=="hulk")==1,"Only the official precon is offered (C10.6b)");
            Check(e.Catalog.Definitions.Values.Count(d=>d.PackCode=="hlk")==33,"Every pack row");
        });
        Test("Enraged discards the whole hand before drawing four, without discarding the new hand",()=>
        {
            var s=Start();var held=Resources(s,6);var top=k.Top(s,Zone.PlayerDeck,"10003");
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));
            Check(s.Phase!=Phase.Discard&&held.All(c=>s.Cards[c].Zone==Zone.PlayerDiscard),"Six discarded automatically");
            Check(s.Zones[Zone.Hand].Count==4&&s.Cards[top].Zone==Zone.Hand&&s.Cards[Hero(s)].Ready,"Four fresh cards, hero ready");
        });
        Test("Banner keeps cards at turn end and Experimental Research draws then discards once per round",()=>
        {
            var s=Start(false);var kept=Resources(s,2);var top=k.Top(s,Zone.PlayerDeck,"10007");
            s=Use(s,Hero(s));Check(s.Decision is not null&&s.Cards[top].Zone==Zone.Hand&&s.Zones[Zone.Hand].Count==3,"Draw before choice");
            k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:"bad"));
            s=Choose(s,top);Check(!e.CanUseAbility(s,Hero(s))&&s.Cards[top].Zone==Zone.PlayerDiscard&&s.Cards[Hero(s)].Ready,"Once per round without exhaust");
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));Check(s.Phase==Phase.Discard&&kept.All(c=>s.Cards[c].Zone==Zone.Hand),"AE keeps hand");
            s=Settle(Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id)));Check(s.Round==2&&e.CanUseAbility(s,Hero(s)),"Resets next round");
        });
        Test("Crushing Blow uses modified ATK, physical or wild only, including overpayment",()=>
        {
            var s=Start();k.Put(s,"01057",Zone.Upgrades);var blow=k.Put(s,"10002",Zone.Hand);var mental=Resources(s,1,"08008");
            Check(!e.CanPlay(s,blow,out _),"Mental cannot fund it");var physical=Resources(s,1);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,blow));
            k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,blow,CardIds:mental));
            k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,blow,CardIds:physical.Concat(mental).ToList()));
            var hp=s.Villain.Health;s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,blow,CardIds:physical)));Check(s.Villain.Health==hp-4,"ATK plus Combat Training");
            s=Start();blow=k.Put(s,"10002",Zone.Hand);hp=s.Villain.Health;s=Settle(Play(s,blow,Resources(s,1,"08002")));Check(s.Villain.Health==hp-3,"Wild substitutes");
        });
        Test("Crushing Blow can be discounted to zero, is replaced by stun and obeys Guard",()=>
        {
            var s=Start();var blow=k.Put(s,"10002",Zone.Hand);s=Use(s,k.Put(s,"01092",Zone.Supports));var hp=s.Villain.Health;
            s=Settle(Play(s,blow));Check(s.Villain.Health==hp-3,"No resources required at cost zero (FFG)");
            s=Start();blow=k.Put(s,"10002",Zone.Hand);s.Player.Status.Stunned=1;hp=s.Villain.Health;s=Settle(Play(s,blow,Resources(s,1)));Check(s.Player.Status.Stunned==0&&s.Villain.Health==hp,"Stun replaces attack");
            s=Start();blow=k.Put(s,"10002",Zone.Hand);var guard=k.Put(s,"01101",Zone.Minions);Check(e.PlayTargets(s,blow).SequenceEqual([guard]),"Guard excludes villain");
        });
        Test("Hulk Smash adds ten to a basic attack with physical overkill and survives its window",()=>
        {
            var s=Start();var smash=k.Put(s,"10003",Zone.Hand);var strength=k.Put(s,"10007",Zone.Hand);var minion=k.Put(s,"01101",Zone.Minions);var hp=s.Villain.Health;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion));Check(e.InterruptOptions(s).Contains(smash),"Offered only on basic attack");
            k.Reject(s,new(CommandKind.Interrupt,s.Player.Id,smash,DecisionId:s.Window!.Id,CardIds:[]));
            s=Settle(Interrupt(s,smash,[strength]));Check(s.Cards[minion].Zone==Zone.EncounterDiscard&&s.Villain.Health==hp-(13-e.Catalog.Definitions["01101"].Health),"Excess to active villain");
            Check(!s.Cards[Hero(s)].Ready,"Basic attack exhausts");
        });
        Test("Hulk Smash mixed resources omit overkill; Tough and Stunned keep their priority",()=>
        {
            var s=Start();var smash=k.Put(s,"10003",Zone.Hand);var paid=Resources(s,2);paid.AddRange(Resources(s,1,"08008"));var minion=k.Put(s,"01101",Zone.Minions);var hp=s.Villain.Health;
            s=Settle(Interrupt(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion)),smash,paid));Check(s.Villain.Health==hp,"No overkill with mixed payment");
            s=Start();smash=k.Put(s,"10003",Zone.Hand);var strength=k.Put(s,"10007",Zone.Hand);s.Villain.Status.Tough=1;hp=s.Villain.Health;
            s=Settle(Interrupt(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)),smash,[strength]));Check(s.Villain.Status.Tough==0&&s.Villain.Health==hp,"Tough prevents all damage");
            s=Start();smash=k.Put(s,"10003",Zone.Hand);Resources(s,3);s.Player.Status.Stunned=1;s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Window is null&&s.Cards[smash].Zone==Zone.Hand&&s.Player.Status.Stunned==0,"Stun before interrupt");
        });
        Test("Hulk Smash preserves symbols through event timing, accepts wild and can stack",()=>
        {
            var s=Start();k.Put(s,"08001a",Zone.Removed);k.Put(s,"08004",Zone.Upgrades); // Preparation makes event timing active.
            var smash=k.Put(s,"10003",Zone.Hand);var second=Fresh(s,"10003",Zone.Hand);var paid=Resources(s,3,"08002");var paid2=Resources(s,3);s.Villain.Health=1;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));s=Interrupt(s,smash,paid);
            Check(s.Window?.Amount==13&&s.Window.Overkill,"Wild resources preserved through ResolveEvent");
            s=Interrupt(s,second,paid2);Check(s.Phase==Phase.Player||s.Phase==Phase.GameOver,"Stack resolved");s=Settle(s);Check(s.Villain.Stage==2,"Thirteen-plus damage advances stage");
        });
        Test("Sub-Orbital Leap removes three or five; no-resource play gives three and confusion replaces it",()=>
        {
            foreach(var symbol in new[]{"08006","08008","08002"})
            {var s=Start();s.MainScheme.Threat=8;var leap=k.Put(s,"10004",Zone.Hand);s=Settle(Play(s,leap,Resources(s,3,symbol),s.MainScheme.CardId));Check(s.MainScheme.Threat==(symbol=="08008"?5:3),"Printed branch "+symbol);}
            var free=Start();free.MainScheme.Threat=8;k.Put(free,"01092",Zone.Supports);free.LastingEffects.Add(new(LastingKind.CostReduction,Hero(free),3,Expiry.NextPaidCard));
            free=Settle(Play(free,k.Put(free,"10004",Zone.Hand),target:free.MainScheme.CardId));Check(free.MainScheme.Threat==5,"Free is not physical-only");
            var confused=Start();confused.Player.Status.Confused=1;confused.MainScheme.Threat=6;confused=Settle(Play(confused,k.Put(confused,"10004",Zone.Hand),Resources(confused,3),confused.MainScheme.CardId));Check(confused.Player.Status.Confused==0&&confused.MainScheme.Threat==6,"Confusion");
        });
        Test("Thunderclap selects distinct enemies including a guarded villain, bypasses stun and does not retaliate",()=>
        {
            var s=Start();var guard=k.Put(s,"01101",Zone.Minions);var other=k.Put(s,"18026",Zone.Minions);Check(e.KeywordValue(s,other,Keyword.Retaliate)==2,"Control: Nebula has retaliate 2");s.Player.Status.Stunned=1;s.Cards[guard].Status.Tough=1;
            var hp=s.Villain.Health;var health=s.Player.Health;s=Play(s,k.Put(s,"10005",Zone.Hand),Resources(s,3));
            Check(s.Decision is {MinSelections:0,MaxSelections:3},"Up to three");
            k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options[0].Id+","+s.Decision.Options[0].Id));
            s=Settle(ChooseMany(s,s.Villain.CardId,guard,other));Check(s.Villain.Health==hp-3&&s.Cards[guard].Damage==0&&s.Cards[guard].Status.Tough==0&&s.Cards[other].Damage==3&&s.Player.Health==health&&s.Player.Status.Stunned==1,"Direct damage, Tough, no attack (Nebula's retaliate 2 does not trigger)");
            s=Start();s=Play(s,k.Put(s,"10005",Zone.Hand),Resources(s,3));hp=s.Villain.Health;s=Settle(ChooseMany(s));Check(s.Villain.Health==hp,"Zero targets allowed");
        });
        Test("Unstoppable Force readies and draws only after a nonempty physical or wild payment",()=>
        {
            foreach(var symbol in new[]{"08006","08008","08002"})
            {var s=Start();s.Cards[Hero(s)].Ready=false;var force=k.Put(s,"10006",Zone.Hand);s=Settle(Play(s,force,Resources(s,2,symbol)));Check(s.Cards[Hero(s)].Ready&&s.Zones[Zone.Hand].Count==(symbol=="08008"?0:1),"Ready/draw "+symbol);}
            var free=Start();free.Cards[Hero(free)].Ready=false;free.LastingEffects.Add(new(LastingKind.CostReduction,Hero(free),2,Expiry.NextPaidCard));free=Settle(Play(free,k.Put(free,"10006",Zone.Hand)));Check(free.Cards[Hero(free)].Ready&&free.Zones[Zone.Hand].Count==0,"Free readies without draw");
        });
        Test("Limitless Strength generates three only in hero form and illegal spending rolls back",()=>
        {
            var s=Start(false);var strength=k.Put(s,"10007",Zone.Hand);var mansion=k.Put(s,"01091",Zone.Hand);var rest=Resources(s,4);
            Check(e.ResourceValue(s,strength,mansion)==0,"Unavailable in AE");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,mansion));
            k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,mansion,CardIds:rest.Take(1).Append(strength).ToList()));
            s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(e.ResourceValue(s,strength,mansion)==3,"Three physical in hero");
        });
        Test("Banner's Laboratory gives two REC and an alter-ego mental resource, exhausted only after payment",()=>
        {
            var s=Start(false);var lab=k.Put(s,"10008",Zone.Hand);s=Settle(Play(s,lab,Resources(s,2)));Check(e.IdentityRecovery(s)==6&&e.ResourceAbilities(s).Any(a=>a.Id==lab&&a.Symbol=="Mental"),"REC and resource");
            var resourceful=k.Put(s,"10032",Zone.Hand);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,resourceful));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.Cards[lab].Ready,"Cancel preserves resource");
            s=Settle(Play(s,resourceful,abilities:[lab]));Check(!s.Cards[lab].Ready,"Spent lab");
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));s.Cards[lab].Ready=true;Check(!e.ResourceAbilities(s).Any(a=>a.Id==lab),"Not in hero form");
        });
        Test("Boundless Rage requires hero form, grants one ATK and leaves after either kind of form change",()=>
        {
            var s=Start(false);var rage=k.Put(s,"10009",Zone.Hand);Resources(s,1);Check(!e.CanPlay(s,rage,out _),"Hero form only");
            s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));s=Settle(Play(s,rage,s.Zones[Zone.Hand].Where(c=>c!=rage).ToList()));Check(e.Value(s,Hero(s),Stat.Attack)==4,"+1 ATK");
            s.TurnUses.Remove("change-form");s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(s.Cards[rage].Zone==Zone.PlayerDiscard,"Basic flip discards");
            s=Start();rage=k.Put(s,"10009",Zone.Upgrades);s=Settle(Reveal(s,"10025"));Check(s.Cards[rage].Zone==Zone.PlayerDiscard,"Effect flip discards");
        });
        Test("Immovable Object adds four HP in both forms, retaliates only as Hulk and loss can defeat Hulk",()=>
        {
            var s=Start();var obj=k.Put(s,"10010",Zone.Hand);s=Settle(Play(s,obj,Resources(s,3)));Check(s.Player.MaxHealth==22&&s.Player.Health==22,"HP raised keeping damage");
            Check(e.KeywordValue(s,Hero(s),Keyword.Retaliate)==1,"Hero retaliate");var hp=s.Villain.Health;s=Settle(Attack(s,s.Villain.CardId));Check(s.Villain.Health==hp-1,"Undefended retaliate");
            s.TurnUses.Remove("change-form");s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(s.Player.MaxHealth==22&&e.KeywordValue(s,Hero(s),Keyword.Retaliate)==0,"AE HP only");
            s.Player.Health=3;s=Run(s,new Effect(EffectKind.Discard,Hero(s),obj));Check(s.Phase==Phase.GameOver&&s.Result=="Defeat","Losing HP modifier defeats");
        });
        Test("Brawn offers optional threat removal after attacking, including Tough, before consequential damage",()=>
        {
            var s=Start();var brawn=k.Put(s,"10011",Zone.Allies);s.MainScheme.Threat=2;s.Villain.Status.Tough=1;
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,brawn,s.Villain.CardId));Check(e.InterruptOptions(s).Contains(brawn)&&s.Cards[brawn].Damage==0,"Offered before consequence");
            s=Settle(Interrupt(s,brawn));Check(s.MainScheme.Threat==1&&s.Cards[brawn].Damage==1,"Threat and consequence");
            s=Start();brawn=k.Put(s,"10011",Zone.Allies);s.MainScheme.Threat=2;s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,brawn,s.Villain.CardId)));Check(s.MainScheme.Threat==2,"Pass");
        });
        Test("Sentry deals an encounter card on play and put-into-play, even after the encounter deck resets",()=>
        {
            var s=Start();var sentry=k.Put(s,"10012",Zone.Hand);var top=k.Top(s,Zone.EncounterDeck,"01107");s=Settle(Play(s,sentry,Resources(s,4)));Check(s.Cards[top].Zone==Zone.DealtEncounter&&s.Zones[Zone.Allies].Contains(sentry),"Dealt on entry");
            s=Start();sentry=k.Put(s,"10012",Zone.PlayerDiscard);var call=k.Put(s,"01071",Zone.Hand);Resources(s,4);s=Play(s,call,target:sentry);s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,sentry,CardIds:s.Zones[Zone.Hand].ToList()));Check(s.Zones[Zone.DealtEncounter].Count==1,"Make the Call entry");
        });
        Test("She-Hulk ally has ATK equal to one plus damage, and shares unique identity restrictions",()=>
        {
            var s=Start();var ally=k.Put(s,"10013",Zone.Allies);s.Cards[ally].Damage=2;Check(e.Value(s,ally,Stat.Attack)==3,"Damage increases ATK");var hp=s.Villain.Health;s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)));Check(s.Villain.Health==hp-3&&s.Cards[ally].Damage==3&&e.Value(s,ally,Stat.Attack)==4,"Before consequence");
            s=Start(identity:"she-hulk");ally=k.Put(s,"10013",Zone.Hand);Resources(s,4);Check(!e.CanPlay(s,ally,out _),"Cannot coexist with Jennifer Walters identity");
        });
        Test("Drop Kick deals four, stuns and draws for physical or wild, including against Tough",()=>
        {
            foreach(var symbol in new[]{"08006","08008","08002"})
            {var s=Start();s.Villain.Status.Tough=1;var kick=k.Put(s,"10014",Zone.Hand);var hp=s.Villain.Health;s=Settle(Play(s,kick,Resources(s,3,symbol),s.Villain.CardId));Check(s.Villain.Health==hp&&s.Villain.Status.Tough==0&&s.Villain.Status.Stunned==(symbol=="08008"?0:1)&&s.Zones[Zone.Hand].Count==(symbol=="08008"?0:1),"Conditional branch "+symbol);}
            var stunned=Start();stunned.Player.Status.Stunned=1;stunned=Settle(Play(stunned,k.Put(stunned,"10014",Zone.Hand),Resources(stunned,3),stunned.Villain.CardId));Check(stunned.Player.Status.Stunned==0&&stunned.Villain.Status.Stunned==0&&stunned.Zones[Zone.Hand].Count==0,"Stun replaces entire attack");
        });
        Test("Drop Kick draws even if its damage defeats a minion",()=>
        {var s=Start();var minion=k.Put(s,"01101",Zone.Minions);s=Settle(Play(s,k.Put(s,"10014",Zone.Hand),Resources(s,3),minion));Check(s.Cards[minion].Zone==Zone.EncounterDiscard&&s.Zones[Zone.Hand].Count==1,"Draw independent of surviving target");});
        Test("Toe to Toe enemy attack precedes five damage, and enemy stun does not cancel that damage",()=>
        {
            var s=Start();var toe=k.Put(s,"10015",Zone.Hand);var minion=k.Put(s,"01101",Zone.Minions);var health=s.Player.Health;
            s=Play(s,toe,Resources(s,1),minion);Check(s.Activation?.AwaitingDefender==true&&s.Cards[minion].Damage==0,"Attack before damage");s=Settle(s);Check(s.Player.Health==health-e.Catalog.Definitions["01101"].Attack&&s.Cards[minion].Zone==Zone.EncounterDiscard,"Attack then five");
            s=Start();toe=k.Put(s,"10015",Zone.Hand);minion=k.Put(s,"01101",Zone.Minions);s.Cards[minion].Status.Stunned=1;health=s.Player.Health;s=Settle(Play(s,toe,Resources(s,1),minion));Check(s.Player.Health==health&&s.Cards[minion].Zone==Zone.EncounterDiscard,"Enemy stun only prevents enemy attack (FFG)");
        });
        Test("Toe to Toe hero stun replaces the whole ability and permits ally defense",()=>
        {
            var s=Start();s.Player.Status.Stunned=1;var toe=k.Put(s,"10015",Zone.Hand);var hp=s.Villain.Health;var health=s.Player.Health;s=Settle(Play(s,toe,Resources(s,1),s.Villain.CardId));Check(s.Player.Health==health&&s.Villain.Health==hp&&s.Player.Status.Stunned==0,"Whole labeled ability replaced");
            s=Start();toe=k.Put(s,"10015",Zone.Hand);var minion=k.Put(s,"01101",Zone.Minions);var ally=k.Put(s,"10011",Zone.Allies);health=s.Player.Health;s=k.Settle(Play(s,toe,Resources(s,1),minion),defender:ally);Check(s.Player.Health==health&&s.Cards[ally].Damage>0&&s.Cards[minion].Zone==Zone.EncounterDiscard,"Ally can defend");
        });
        Test("You'll Pay for That uses identity damage, capped at five, and confusion replaces the thwart",()=>
        {
            foreach(var confused in new[]{false,true})
            {var s=Start();s.MainScheme.Threat=9;s.Player.Status.Confused=confused?1:0;var pay=k.Put(s,"10016",Zone.Hand);var resource=Resources(s,1);k.Top(s,Zone.EncounterDeck,"10026");s=Until(Attack(s,s.Villain.CardId),WindowKind.EnemyAttackResolved);Check(s.Window?.Amount==5&&e.InterruptOptions(s).Contains(pay),"Damage captured");s=Settle(Interrupt(s,pay,resource));Check(s.MainScheme.Threat==(confused?9:4)&&s.Player.Status.Confused==0,"Thwart or confusion");}
            var allyState=Start();allyState.MainScheme.Threat=9;var allyPay=k.Put(allyState,"10016",Zone.Hand);Resources(allyState,1);var ally=k.Put(allyState,"10011",Zone.Allies);allyState=Until(Attack(allyState,allyState.Villain.CardId,ally),WindowKind.EnemyAttackResolved);Check(allyState.Window?.Kind!=WindowKind.EnemyAttackResolved&&allyState.Cards[allyPay].Zone==Zone.Hand,"Ally damage does not count, so it is not offered");
        });
        Test("Martial Prowess pays only for Attack trait events and Resourceful discards to generate wild",()=>
        {
            var s=Start();var prowess=k.Put(s,"10018",Zone.Upgrades);var res=k.Put(s,"10032",Zone.Upgrades);s.Cards[res].Ready=false;var blow=k.Put(s,"10002",Zone.Hand);var smash=k.Put(s,"10003",Zone.Hand);
            Check(e.ResourceAbilities(s,blow).Any(a=>a.Id==prowess)&&!e.ResourceAbilities(s,smash).Any(a=>a.Id==prowess),"Attack trait, not basic attack modifier");
            s=Settle(Play(s,blow,abilities:[prowess]));Check(!s.Cards[prowess].Ready,"Prowess exhausts");
            var rescue=k.Put(s,"10019",Zone.Hand);s.MainScheme.Threat=2;s=Settle(Play(s,rescue,Resources(s,1),s.MainScheme.CardId,[res]));Check(s.Cards[res].Zone==Zone.PlayerDiscard&&s.MainScheme.Threat==0,"Exhausted Resourceful still generates, discarded on spend");
        });
        Test("To the Rescue removes two and confusion replaces it; basic and Aggression reprints work",()=>
        {
            var s=Start();s.MainScheme.Threat=3;s=Settle(Play(s,k.Put(s,"10019",Zone.Hand),Resources(s,2),s.MainScheme.CardId));Check(s.MainScheme.Threat==1,"Two removed");
            s=Start();s.MainScheme.Threat=3;s.Player.Status.Confused=1;s=Settle(Play(s,k.Put(s,"10019",Zone.Hand),Resources(s,2),s.MainScheme.CardId));Check(s.MainScheme.Threat==3&&s.Player.Status.Confused==0,"Confusion");
            s=Start();var power=k.Put(s,"10017",Zone.Hand);var kick=k.Put(s,"10014",Zone.Hand);var mansion=k.Put(s,"10023",Zone.Hand);Check(e.ResourceValue(s,power,kick)==2&&e.ResourceValue(s,power,mansion)==1,"Power bonus");
            foreach(var code in new[]{"10020","10021","10022"})Check(e.ResourceValue(s,k.Put(s,code,Zone.Hand),mansion)==2,"Double resource");
            var carrier=k.Put(s,"10024",Zone.Supports);s=Use(s,carrier);Check(e.Cost(s,mansion)==3,"Carrier reprint");var support=k.Put(s,"10023",Zone.Supports);var hand=s.Zones[Zone.Hand].Count;s=Use(s,support);Check(s.Zones[Zone.Hand].Count==hand+1,"Mansion reprint");
        });
        Test("Beat Cop moves threat with two selectable actions, bypasses confusion and stores typed threat",()=>
        {
            var s=Start();s.MainScheme.Threat=2;s.Player.Status.Confused=1;var cop=k.Put(s,"10029",Zone.Hand);s=Settle(Play(s,cop,Resources(s,3)));
            s=Settle(Use(s,cop));Check(s.MainScheme.Threat==1&&s.Cards[cop].Counters["threat"]==1&&s.Player.Status.Confused==1&&!s.Cards[cop].Ready,"Moved non-thwart threat");
            s.Cards[cop].Ready=true;var minion=k.Put(s,"01103",Zone.Minions);s.Cards[minion].Status.Tough=1;
            Check(e.LegalActions(s).Count(a=>a.SourceId==cop&&a.Kind==CommandKind.UseAbility)==2,"Both actions offered");
            s=Use(s,cop,1);Check(s.Cards[cop].Zone==Zone.PlayerDiscard,"Discard is cost before target choice");s=Settle(Choose(s,minion));Check(s.Cards[minion].Status.Tough==0&&s.Cards[minion].Damage==0,"Tough blocks stored damage");
        });
        Test("Beat Cop respects crisis and cannot-remove, but moves from Held Hostage since it is not thwarting",()=>
        {
            var s=Start();s.MainScheme.Threat=2;var cop=k.Put(s,"10029",Zone.Supports);var scheme=k.Put(s,"07013",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=1;var hostage=k.Put(s,"07005",Zone.Attachments);s.Cards[hostage].AttachedTo=scheme;
            // Stage the printed Held Hostage attachment (rather than depending on a particular Crew deck).
            var held=e.Catalog.Definitions["07005"];s.Cards[hostage]=s.Cards[hostage] with {DefinitionId=held.Id};
            s=Settle(Choose(Use(s,cop),scheme));Check(s.Cards[cop].Counters["threat"]==1&&s.Cards[scheme].Zone==Zone.EncounterDiscard,"Non-thwart move defeats scheme");
        });
        Test("Inspiring Presence requires Avenger identity and can heal, ready, or do both",()=>
        {
            foreach(var injured in new[]{false,true})foreach(var ready in new[]{false,true})
            {var s=Start();var ally=k.Put(s,"10011",Zone.Allies);s.Cards[ally].Damage=injured?1:0;s.Cards[ally].Ready=ready;var eventId=k.Put(s,"10030",Zone.Hand);var paid=Resources(s,1);Check(e.CanPlay(s,eventId,out _)==(injured||!ready),"Must change game");if(injured||!ready){s=Settle(Play(s,eventId,paid,ally));Check(s.Cards[ally].Damage==0&&s.Cards[ally].Ready,"Heal and ready");}}
            var spider=Start(identity:"spider-man");k.Put(spider,"10011",Zone.Allies);var presence=k.Put(spider,"10030",Zone.Hand);Resources(spider,1);Check(!e.CanPlay(spider,presence,out _),"No Avenger trait");
        });
        Test("Electrostatic Armor offers after hero defense, including zero damage and defense events",()=>
        {
            var s=Start();var armor=k.Put(s,"10031",Zone.Upgrades);s.Player.Status.Tough=1;var hp=s.Villain.Health;s=Until(Attack(s,s.Villain.CardId,Hero(s)),WindowKind.HeroDefended);Check(e.InterruptOptions(s).Contains(armor),"Tough defense qualifies");s=Settle(Interrupt(s,armor));Check(s.Villain.Health==hp-1,"One damage");
            s=Start(identity:"spider-man");armor=k.Put(s,"10031",Zone.Upgrades);var backflip=k.Put(s,"01003",Zone.Hand);s=Until(Attack(s,s.Villain.CardId),WindowKind.AttackDamage);s=Interrupt(s,backflip);s=Until(s,WindowKind.HeroDefended);Check(e.InterruptOptions(s).Contains(armor),"Backflip counts as defense (RR Defense)");
        });
        Test("Inner Demons flips either way, discards up to two available cards or exhausts the hero",()=>
        {
            var s=Start();var cards=Resources(s,3);s=Reveal(s,"10025");while(s.Acknowledgment is not null)s=k.Ack(s);Check(s.Player.Form==Form.AlterEgo&&s.Decision is {MinSelections:2,MaxSelections:2},"Two-card choice after flip");
            k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:s.Decision.Options[0].Id));s=Settle(ChooseMany(s,cards[0],cards[1]));Check(s.Zones[Zone.Hand].Count==1&&s.Cards[Hero(s)].Ready,"Exactly two discarded");
            s=Start(false);s=Settle(Reveal(s,"10025"));Check(s.Player.Form==Form.Hero&&!s.Cards[Hero(s)].Ready,"Flips to exhausted hero");
            s=Start();Resources(s,1);s=Settle(Reveal(s,"10025"));Check(s.Zones[Zone.Hand].Count==0,"Only available card discarded");
        });
        Test("Inner Demons errata resolves its branch even if All Tied Up prevents changing form",()=>
        {
            var s=Start();var tied=k.Put(s,"02048",Zone.Attachments);s.Cards[tied].AttachedTo=Hero(s);Check(!GameEngine.CanChangeFormByEffect(s),"Locked");s=Settle(Reveal(s,"10025"));Check(s.Player.Form==Form.Hero&&!s.Cards[Hero(s)].Ready,"Hero branch despite failed flip, RR errata");
        });
        Test("Abomination checks printed physical once, ignores wild, triggers after ally defense, and Tough prevents extra damage",()=>
        {
            foreach(var top in new[]{"01090","01089","08002"})
            {var s=Start();var abom=k.Put(s,"10026",Zone.Minions);var ally=k.Put(s,"10011",Zone.Allies);k.Top(s,Zone.PlayerDeck,top);var health=s.Player.Health;s=Settle(Attack(s,abom,ally));Check(s.Player.Health==health-(top=="01090"?2:0),"Printed resource after ally defends: "+top);}
            var tough=Start();var minion=k.Put(tough,"10026",Zone.Minions);var defender=k.Put(tough,"10011",Zone.Allies);k.Top(tough,Zone.PlayerDeck,"10007");tough.Player.Status.Tough=1;var hp=tough.Player.Health;tough=Settle(Attack(tough,minion,defender));Check(tough.Player.Health==hp&&tough.Player.Status.Tough==0,"Separate damage consumes Tough");
        });
        Test("Total Destruction cannot lose threat while Abomination is in play, then becomes removable",()=>
        {
            var s=Start();var abom=k.Put(s,"10026",Zone.Minions);var scheme=k.Put(s,"10027",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,scheme));Check(s.Cards[scheme].Counters["threat"]==2&&!e.SchemeTargets(s).Contains(scheme),"Blocked");
            var cop=k.Put(s,"10029",Zone.Supports);s.MainScheme.Threat=0;Check(!e.CanUseAbility(s,cop),"Move counts as removal");
            s=Settle(Run(s,new Effect(EffectKind.Damage,Hero(s),abom,6,Detail:"damage")));Check(e.SchemeTargets(s).Contains(scheme),"Unblocked");
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,Hero(s),scheme,2)));Check(s.Cards[scheme].Zone==Zone.EncounterDiscard,"Defeated");
        });
        Test("Clash of the Titans attacks an exhausted ally directly and checkpoints the defense choice",()=>
        {
            var s=Start(false);var ally=k.Put(s,"10013",Zone.Allies);s.Cards[ally].Damage=1;s.Cards[ally].Ready=false;var hp=s.Player.Health;s=Reveal(s,"10028");while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Activation?.TargetId==ally&&s.Activation.AwaitingDefender,"Direct ally target even in AE, exhausted");
            s=Settle(s);Check(s.Player.Health==hp&&(s.Cards[ally].Damage>1||s.Cards[ally].Zone==Zone.PlayerDiscard),"Undefended damage stays on ally (FFG)");
        });
        // RR v1.8 Attacks Against Allies: the ally's controller is the attacked player, and "attacks you" abilities resolve
        // against that player (Q3.4 a; this check asserted the earlier local reading).
        Test("Clash of the Titans at an ally is an attack against its controller (Abomination, Radioactive Man, Ramming Speed)",()=>
        {
            foreach(var (top,damage) in new[]{("01090",2),("01089",0)})
            {var s=Start(false);var abom=k.Put(s,"10026",Zone.Minions);var ally=k.Put(s,"10012",Zone.Allies);k.Top(s,Zone.PlayerDeck,top);var hp=s.Player.Health;var deck=s.Zones[Zone.PlayerDeck].Count;
                s=Reveal(s,"10028");while(s.Acknowledgment is not null)s=k.Ack(s);Check(s.Activation?.EnemyId==abom&&s.Activation.TargetId==ally&&s.Activation.AtAlly,"Abomination attacks the ally");
                s=Settle(s);Check(s.Player.Health==hp-damage&&s.Zones[Zone.PlayerDeck].Count==deck-1,$"Abomination's response: discard {top}, take {damage}");}
            var r=Start(false);var man=k.Put(r,"01129",Zone.Minions);var target=k.Put(r,"10012",Zone.Allies);var held=Resources(r,2);
            r=Settle(Run(r,new Effect(EffectKind.Activate,man,Detail:"attack",Cards:[target])));Check(held.Count(c=>r.Cards[c].Zone==Zone.Hand)==1,"Radioactive Man discards 1 card at random");
            var hero=Start();var villain=hero.Villain.CardId;var speed=k.Put(hero,"07051",Zone.Attachments);hero.Cards[speed].AttachedTo=villain;var sentry=k.Put(hero,"10012",Zone.Allies);var brawn=k.Put(hero,"10011",Zone.Allies);
            hero=Run(hero,new Effect(EffectKind.Activate,villain,Detail:"attack",Cards:[sentry]));while(hero.Acknowledgment is not null||hero.Decision is not null){if(hero.Acknowledgment is not null)hero=k.Ack(hero);else hero=Choose(hero,"pass");}
            Check(!e.Defenders(hero).Contains("none")&&e.Defenders(hero).Contains(brawn),"Ramming Speed forces an ally defender");
            hero=Settle(Apply(hero,new(CommandKind.Defend,hero.Player.Id,TargetId:brawn,DecisionId:hero.Activation!.Id)));Check(hero.Cards[speed].Zone!=Zone.Attachments,"Ramming Speed is discarded after the attack");
        });
        Test("Clash of the Titans resolves highest modified ATK and lets the player decide ties",()=>
        {
            var s=Start();k.Put(s,"10009",Zone.Upgrades);var abom=k.Put(s,"10026",Zone.Minions);s=Reveal(s,"10028");while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Activation?.EnemyId==abom&&s.Activation.TargetId==Hero(s),"3 ATK Abomination attacks 4 ATK Hulk");
            s=Start();var sentry=k.Put(s,"10012",Zone.Allies);s=Reveal(s,"10028");while(s.Acknowledgment is not null)s=k.Ack(s);Check(s.Decision?.Options.Count==2,"Tie Hulk/Sentry at three");s=Settle(Choose(s,s.Villain.CardId+":"+sentry));Check(s.Cards[sentry].Damage>0,"Chose Sentry");
        });
        Test("Clash of the Titans surges with no hero or ally, or if the chosen enemy is stunned",()=>
        {
            var s=Start(false);k.Top(s,Zone.EncounterDeck,"01101");s=Settle(Reveal(s,"10028"));Check(s.EncounterReveals.Count==2,"No target: surge");
            s=Start();s.Villain.Status.Stunned=1;k.Top(s,Zone.EncounterDeck,"01101");s=Settle(Reveal(s,"10028"));Check(s.EncounterReveals.Count==2&&s.Villain.Status.Stunned==0,"No attack: surge");
        });
        Test("Limitless Strength is excluded from encounter payments in alter-ego form",()=>
        {
            var s=Start(false);var strength=k.Put(s,"10007",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01144c");
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"scheme"));while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Decision is not null&&s.Decision.Options.All(o=>o.Value!=strength),"Android Efficiency cannot spend it");
            s=Start(false);strength=k.Put(s,"10007",Zone.Hand);Resources(s,1,"08008");Resources(s,1,"08010");s=Reveal(s,"01123");while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Decision is null&&!s.Cards[Hero(s)].Ready&&s.Cards[strength].Zone==Zone.Hand,"Sonic Boom exhausts without offering a payment missing physical");
        });
        Test("uniqueness matches identity alter-ego titles in both forms and deck import",()=>
        {
            foreach(var hero in new[]{true,false})
            {var s=Start(hero);var ally=k.Put(s,"01050",Zone.Hand);Resources(s,2);Check(!e.CanPlay(s,ally,out _),"Bruce Banner cannot play his ally in either form");
                var cards=new Dictionary<string,int>(e.Catalog.Decks["hulk-aggression"].Cards){["01050"]=1};Check(DeckRules.Validate(e.Catalog,"hulk","aggression",cards).Errors.Any(error=>error.Contains("matches the identity")),"Import rejects matching subtitle");}
            var heroDef=e.Catalog.Definitions["10001a"];var cho=e.Catalog.Definitions["01050"] with {Subname="Amadeus Cho"};Check(!DeckRules.MatchesUnique(heroDef,cho,leftAlterEgo:"Bruce Banner"),"Different people with the same title may coexist");
        });
        Test("Hulk can use zero THW, including removing confusion, and Hulk Smash can win the final stage",()=>
        {
            var s=Start();s.MainScheme.Threat=1;s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));Check(s.MainScheme.Threat==1&&!s.Cards[Hero(s)].Ready,"Zero THW basic power is legal (FFG)");
            s=Start();s.Player.Status.Confused=1;s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));Check(s.Player.Status.Confused==0,"Clears confusion");
            s=e.CreateSandbox("hulk-victory",new("hulk","Hulk","",new("hulk","rhino"),VillainStage:2,VillainDamage:2,Hand:["10003","10007"]));
            var smash=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="10003");var strength=s.Zones[Zone.Hand].Single(id=>s.Cards[id].DefinitionId=="10007");
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));s=Settle(Interrupt(s,smash,[strength]));Check(s.Result=="Victory","Thirteen damage defeats final Rhino");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with Hulk and an earlier hero",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"hulk","captain-america"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="hlk"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)if(!cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))cards[d.Id]=d.Unique?1:d.DeckLimit;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Values.Sum()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Values.Sum());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true,Count:50},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000107",DeckList=new("Hulk pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.8-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
