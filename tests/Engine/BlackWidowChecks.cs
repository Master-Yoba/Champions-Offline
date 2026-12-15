using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Rules Reference v1.8: Cancel, Boost, Surge, Interrupt and Response, errata (Widowmaker and
// Synth-Suit: "resolve"), FAQ (Dance of Death, Attacrobatics, Widow's Bite).
static class BlackWidowChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true){var s=k.Start(k.Setup("black-widow","rhino"),5,hero);k.ClearHand(s);return s;}
        GameState Restored(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Restored(s),c);
        GameState Choose(GameState s,string v)=>k.Choose(Restored(s),v);
        GameState Settle(GameState s)=>k.Settle(Restored(s));
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Interrupt(GameState s,string? id,List<string>? paid=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string card){s=e.RevealEncounter(Restored(s),card);return s;}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        // One printed resource each: 08010 energy, 08006 physical, 08008 mental, 08002 wild.
        List<string> Pay(GameState s,int n,string code="08006")=>Enumerable.Range(0,n).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        string Minion(GameState s,string code="01101")=>Fresh(s,code,Zone.Minions);
        // Acknowledge notices and pass other windows until a window of this kind opens.
        GameState Until(GameState s,WindowKind kind){for(var i=0;i<20&&s.Window?.Kind!=kind;i++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Interrupt(s,null);else break;}return s;}
        // A villain activation paused at its first boost card (no defender).
        GameState Boosted(GameState s,string boost,bool attack=true)
        {
            k.Top(s,Zone.EncounterDeck,boost);s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:attack?"attack":"scheme"));
            if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
            return s;
        }

        Test("identity values and MarvelCDB precon 31398",()=>
        {
            var s=Start();Check(s.Player.Health==9&&e.HandSize(s)==5&&e.Value(s,s.Player.IdentityId,Stat.Attack)==2&&e.ThwartValue(s)==2,"Black Widow values");
            s=Start(false);Check(e.HandSize(s)==6&&e.IdentityRecovery(s)==3,"Natasha values");
            var deck=e.Catalog.Decks["black-widow-justice"];Check(deck.Cards.Values.Sum()==40&&deck.MarvelCdbDeckId==31398,"Printed precon");
        });
        Test("Widow's Bite, then Synth-Suit and Widowmaker respond after the Preparation resolves (RR errata)",()=>
        {
            var s=Start();var bite=k.Put(s,"08010",Zone.Upgrades);var suit=k.Put(s,"08009",Zone.Upgrades);s.Cards[s.Player.IdentityId].Ready=false;
            Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==3,"Synth-Suit +1 DEF");
            var minion=k.Put(s,"01101",Zone.EncounterDeck);s=Until(Reveal(s,minion),WindowKind.MinionEntered);Check(s.Window?.Kind==WindowKind.MinionEntered,"Minion entered");
            s=Interrupt(s,bite);Check(s.Cards[minion].Damage==2&&s.Cards[minion].Status.Stunned==1&&s.Cards[bite].Zone==Zone.PlayerDiscard,"2 damage and stun");
            Check(s.Window?.Kind==WindowKind.PreparationResolved&&e.InterruptOptions(s).Contains(suit)&&e.InterruptOptions(s).Contains(s.Player.IdentityId),"Both responses offered");
            s=Interrupt(s,suit);Check(s.Cards[s.Player.IdentityId].Ready&&!s.Cards[suit].Ready,"Synth-Suit readies Black Widow");
            s=Interrupt(s,s.Player.IdentityId);s=Settle(Choose(s,minion));Check(s.Cards[minion].Zone==Zone.EncounterDiscard,"Widowmaker's 1 damage defeats it");
        });
        Test("Mission Prep draws after playing a Preparation card, once per phase",()=>
        {
            var s=Start(false);var first=k.Put(s,"08010",Zone.Hand);var second=Fresh(s,"08010",Zone.Hand);var hand=s.Zones[Zone.Hand].Count;
            s=Play(s,first,Pay(s,1));Check(s.Decision is not null,"Offered");s=Settle(Choose(s,"draw"));Check(s.Zones[Zone.Hand].Count==hand-1+1,"Drew 1 (spent 1 to pay)");
            s=Play(s,second,Pay(s,1));Check(s.Decision is null,"Limit once per phase");
            s=Start();Play(s,k.Put(s,"08010",Zone.Hand),Pay(s,1));Check(Play(s,Fresh(s,"08010",Zone.Hand),Pay(s,1)).Decision is null,"Hero form has no Mission Prep");
        });
        Test("Winter Soldier costs 1 less per Preparation card; Covert Ops removes 4 and confuses the villain",()=>
        {
            var s=Start();var ws=k.Put(s,"08002",Zone.Hand);k.Put(s,"08010",Zone.Upgrades);Fresh(s,"08024",Zone.Upgrades);Check(e.Cost(s,ws)==2,"Two Preparation cards");
            s=Start();s.MainScheme.Threat=6;var ops=k.Put(s,"08003",Zone.Hand);s=Settle(Choose(Play(s,ops,Pay(s,3)),s.MainScheme.CardId));Check(s.MainScheme.Threat==2&&s.Villain.Status.Confused==1,"Remove 4, villain confused");
            s=Start();s.MainScheme.Threat=0;ops=k.Put(s,"08003",Zone.Hand);Pay(s,3);Check(e.CanPlay(s,ops,out _),"Playable with no threat anywhere (FFG ruling)");s=Settle(Play(s,ops,s.Zones[Zone.Hand].Where(c=>c!=ops).ToList()));Check(s.Villain.Status.Confused==1,"Confuses the villain alone");
            s=Start(false);s.MainScheme.Threat=6;s.Player.Status.Confused=1;ops=k.Put(s,"08003",Zone.Hand);s=Settle(Play(s,ops,Pay(s,3)));Check(s.MainScheme.Threat==6&&s.Villain.Status.Confused==0&&s.Player.Status.Confused==0,"Confused replaces the thwart, either form");
        });
        Test("Dance of Death makes three attacks; stunned loses only the first (RR FAQ)",()=>
        {
            var s=Start();s.Villain.Health=s.Villain.MaxHealth=30;var dance=k.Put(s,"08004",Zone.Hand);s=Play(s,dance,Pay(s,3));
            for(var i=0;i<3;i++)s=Choose(s,s.Villain.CardId);s=Settle(s);Check(s.Villain.Health==24,"1+2+3");
            s=Start();s.Villain.Health=s.Villain.MaxHealth=30;s.Player.Status.Stunned=1;dance=k.Put(s,"08004",Zone.Hand);s=Play(s,dance,Pay(s,3));
            for(var i=0;i<2;i++)s=Choose(s,s.Villain.CardId);s=Settle(s);Check(s.Villain.Health==25&&s.Player.Status.Stunned==0,"2+3 after the stun");
        });
        Test("Safe House #29 returns a Preparation card from the discard pile in alter-ego form",()=>
        {
            var s=Start(false);var house=k.Put(s,"08005",Zone.Supports);var prep=k.Put(s,"08024",Zone.PlayerDiscard);k.Put(s,"08003",Zone.PlayerDiscard);
            s=Use(s,house);Check(s.Decision!.Options.All(o=>e.HasTrait(s,o.Value,"Preparation")),"Preparation cards only");s=Choose(s,prep);Check(s.Cards[prep].Zone==Zone.Hand&&!s.Cards[house].Ready,"Returned");
        });
        Test("Attacrobatics cancels boost icons and damages the villain, on attacks and schemes; not a card without icons",()=>
        {
            var s=Start();var acro=k.Put(s,"08006",Zone.Upgrades);s=Boosted(s,"01101");
            Check(s.Window?.Kind==WindowKind.BoostRevealed,"Offered on the attack's boost card");var icons=e.Definition(s,s.Window!.SourceId).Boost;var attack=s.Activation!.Amount;
            s=Interrupt(s,acro);if(s.Window?.Kind==WindowKind.HeroAttackResolved)s=Interrupt(s,null);
            Check(s.Villain.Health==14-icons,"1 damage per icon");s=Settle(s);Check(s.Player.Health==9-attack,"Icons added nothing to the attack");
            s=Start(false);acro=k.Put(s,"08006",Zone.Upgrades);s.Player.Form=Form.Hero;s.Cards[s.Player.IdentityId]=s.Cards[s.Player.IdentityId] with {DefinitionId="08001a"};
            s=Boosted(s,"01101",attack:false);Check(s.Window?.Kind==WindowKind.BoostRevealed&&s.Window.Detail=="scheme","Offered on a scheme's boost card too");
            s=Start();k.Put(s,"08006",Zone.Upgrades);var blank=e.Catalog.Definitions.Values.First(d=>d.Type=="treachery"&&d.Boost==0&&!d.BoostStar&&e.Catalog.Supported.Contains(d.Id)).Id;
            s=Boosted(s,blank);Check(s.Window?.Kind!=WindowKind.BoostRevealed,"No icons: not a target");
        });
        Test("FFG rulings: Grappling Hook cancels surge; Attacrobatics under Guard cancels icons only; a stun stops Widowmaker",()=>
        {
            var s=Start();var hook=k.Put(s,"08008",Zone.Upgrades);var next=k.Top(s,Zone.EncounterDeck,"01186");var exhaustion=k.Put(s,"01191",Zone.EncounterDeck);s=Until(Reveal(s,exhaustion),WindowKind.Treachery);
            s=Settle(Interrupt(s,hook));Check(s.Cards[s.Player.IdentityId].Ready&&s.Cards[exhaustion].Zone==Zone.EncounterDiscard&&s.Cards[next].Zone==Zone.EncounterDeck,"Exhaustion cancelled, surge included");
            s=Start();var acro=k.Put(s,"08006",Zone.Upgrades);Minion(s,"08028");s=Boosted(s,"01101");Check(s.Window?.Kind==WindowKind.BoostRevealed,"Offered under Guard");
            var attack=s.Activation!.Amount;s=Interrupt(s,acro);Check(s.Villain.Health==14&&s.Activation!.Amount==attack,"Icons cancelled, no damage to the guarded villain");
            s=Start();acro=k.Put(s,"08006",Zone.Upgrades);s.Player.Status.Stunned=1;s=Boosted(s,"01101");s=Interrupt(s,acro);Check(s.Window?.Kind!=WindowKind.PreparationResolved&&s.Player.Status.Stunned==0&&s.Cards[acro].Zone==Zone.PlayerDiscard,"Stun replaced it: no Widowmaker");
        });
        Test("Target Acquired cancels a boost ability (Frost Giant's stun) but not its icons",()=>
        {
            var s=Start();var target=k.Put(s,"08024",Zone.Upgrades);s=Boosted(s,"06029");Check(s.Window?.Kind==WindowKind.BoostRevealed,"Offered");
            s=Settle(Interrupt(s,target));Check(s.Player.Status.Stunned==0&&s.Player.Health==9-3,"No stun; the icon still counts");
            s=Start();s=Settle(Boosted(s,"06029"));Check(s.Player.Status.Stunned==1,"Without it the boost stuns");
        });
        Test("Black Widow's Gauntlet pays only for Preparation cards; Quincarrier needs an Avenger identity",()=>
        {
            var s=Start();var gauntlet=k.Put(s,"08007",Zone.Upgrades);var prep=k.Put(s,"08024",Zone.Hand);var ops=k.Put(s,"08003",Zone.Hand);
            Check(e.ResourceAbilities(s,prep).Any(a=>a.Id==gauntlet&&a.Symbol=="Wild")&&!e.ResourceAbilities(s,ops).Any(a=>a.Id==gauntlet),"Preparation only");
            var carrier=k.Put(s,"08023",Zone.Hand);Pay(s,3);Check(e.CanPlay(s,carrier,out _),"Black Widow is an Avenger");
            s=Start(false);carrier=k.Put(s,"08023",Zone.Hand);Pay(s,3);Check(!e.CanPlay(s,carrier,out _),"Natasha Romanoff is not");
        });
        Test("Grappling Hook cancels a treachery; Counterintelligence prevents 3 main-scheme threat",()=>
        {
            var s=Start();var hook=k.Put(s,"08008",Zone.Upgrades);var threat=s.MainScheme.Threat;var advance=k.Put(s,"01186",Zone.EncounterDeck);s=Until(Reveal(s,advance),WindowKind.Treachery);
            Check(s.Window?.Kind==WindowKind.Treachery,"Treachery window");s=Settle(Interrupt(s,hook));Check(s.MainScheme.Threat==threat&&s.Cards[advance].Zone==Zone.EncounterDiscard,"Advance cancelled and discarded");
            s=Start(false);var counter=k.Put(s,"08017",Zone.Upgrades);threat=s.MainScheme.Threat;s=e.BeginThreat(s,s.MainScheme.CardId,5);s=Settle(Interrupt(s,counter));Check(s.MainScheme.Threat==threat+2,"5 - 3");
        });
        Test("Spycraft discards the revealed card and reveals another; needs a Spy",()=>
        {
            var s=Start();var spy=k.Put(s,"08018",Zone.Upgrades);var next=k.Top(s,Zone.EncounterDeck,"01186");var card=k.Put(s,"01101",Zone.EncounterDeck);
            s=Until(Reveal(s,card),WindowKind.EncounterReveal);Check(s.Window?.Kind==WindowKind.EncounterReveal,"Reveal interrupt");s=Interrupt(s,spy);
            Check(s.Cards[card].Zone==Zone.EncounterDiscard&&s.Cards[next].Zone!=Zone.EncounterDeck,"Discarded; the next card revealed");
            var t=k.Setup("thor","rhino");s=k.Start(t,5,true);k.ClearHand(s);var craft=k.Put(s,"08018",Zone.Hand);Pay(s,1);Check(!e.CanPlay(s,craft,out _),"Thor controls no Spy");
        });
        Test("Agent Coulson finds a Preparation card; Quake damages a minion after it schemes",()=>
        {
            var s=Start();k.Put(s,"08024",Zone.PlayerDiscard);var coulson=k.Put(s,"08011",Zone.Hand);s=Play(s,coulson,Pay(s,3));Check(s.Decision?.Options.Any(o=>o.Value=="search")==true,"Coulson: "+s.Decision?.Prompt+" "+string.Join(",",s.Decision?.Options.Select(o=>o.Value)??[]));s=Choose(s,"search");var found=s.Decision!.Options.First(o=>s.Cards[o.Value].DefinitionId=="08024").Value;s=Settle(Choose(s,found));Check(s.Cards[found].Zone==Zone.Hand,"Found");
            s=Start(false);var quake=k.Put(s,"08012",Zone.Allies);var minion=Minion(s,"01102");s.Cards[minion].Status.Tough=0;s=Run(s,new Effect(EffectKind.Activate,minion,Detail:"scheme"));
            for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(s):s;
            Check(s.Decision is not null,"Quake offered");s=Settle(Choose(s,"damage"));Check(s.Cards[minion].Damage==2&&!s.Cards[quake].Ready,"2 damage, exhausted");
        });
        Test("Stealth Strike removes 2 threat only when its attack defeats the enemy",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var minion=Minion(s,"01121");var strike=k.Put(s,"08013",Zone.Hand);s=Play(s,strike,Pay(s,3),minion);s=Settle(s);Check(s.MainScheme.Threat==3,"Defeated: 2 threat removed");
            s=Start();s.MainScheme.Threat=5;strike=k.Put(s,"08013",Zone.Hand);s=Settle(Play(s,strike,Pay(s,3),s.Villain.CardId));Check(s.MainScheme.Threat==5&&s.Villain.Health==10,"Not defeated: no threat removed");
        });
        Test("Counterattack, Defensive Stance and Rapid Response",()=>
        {
            var s=Start();var counter=k.Put(s,"08030",Zone.Upgrades);s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")));
            s=Start();counter=k.Put(s,"08030",Zone.Upgrades);k.Top(s,Zone.EncounterDeck,"01186");s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(s):s;
            var taken=9-s.Player.Health;Check(s.Decision is not null&&taken>0,"Counterattack offered after damage");s=Settle(Choose(s,"counter"));Check(s.Villain.Health==14-taken&&s.Cards[counter].Zone==Zone.PlayerDiscard,"Equal damage back");
            s=Start();var stance=k.Put(s,"08032",Zone.Upgrades);s=e.BeginAttack(s,s.Villain.CardId,5);s=Settle(Interrupt(s,stance));Check(s.Player.Health==7,"Prevent 3 of 5");
            s=Start();var rapid=k.Put(s,"08031",Zone.Upgrades);var ally=k.Put(s,"08012",Zone.Allies);s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,ally,5));
            for(var i=0;i<5&&s.Decision is null&&s.Window is not null;i++)s=Interrupt(s,null);
            Check(s.Decision is not null,"Offered after the ally is defeated");s=Settle(Choose(s,"return"));Check(s.Cards[ally].Zone==Zone.Allies&&s.Cards[ally].Damage==1&&s.Cards[rapid].Zone==Zone.PlayerDiscard,"Back in play with 1 damage");
        });
        Test("Espionage draws 2 when surge would resolve",()=>
        {
            var s=Start();var spy=k.Put(s,"08033",Zone.Upgrades);var hand=s.Zones[Zone.Hand].Count;var surge=k.Put(s,"01121",Zone.EncounterDeck);s=Reveal(s,surge);
            for(var i=0;i<5&&s.Window?.Kind!=WindowKind.Surge;i++)s=s.Window is not null?Interrupt(s,null):s.Acknowledgment is not null?k.Ack(s):s;
            Check(s.Window?.Kind==WindowKind.Surge,"Surge interrupt");s=Interrupt(s,spy);Check(s.Zones[Zone.Hand].Count==hand+2,"Drew 2");
        });
        Test("Burn Notice, Taskmaster, Killer for Hire and Deadly Shot",()=>
        {
            var s=Start();var cheap=k.Put(s,"08024",Zone.Upgrades);var dear=k.Put(s,"08008",Zone.Upgrades);var notice=k.Put(s,"08025",Zone.EncounterDeck);s=e.RevealEncounter(s,notice);if(s.Acknowledgment is not null)s=k.Ack(s);
            s=Settle(Choose(Choose(s,"stay"),"discard"));Check(s.Cards[dear].Zone==Zone.PlayerDiscard&&s.Cards[cheap].Zone==Zone.Upgrades,"Highest cost discarded");
            s=Start();notice=k.Put(s,"08025",Zone.EncounterDeck);s=e.RevealEncounter(s,notice);if(s.Acknowledgment is not null)s=k.Ack(s);s=Choose(Choose(s,"stay"),"discard");Check(s.Events.Any(x=>x.Kind=="Surge"&&x.SourceId==notice),"No Preparation: surge");
            s=Start();var task=Minion(s,"08026");k.Put(s,"08024",Zone.Upgrades);k.Put(s,"08008",Zone.Upgrades);Check(e.Value(s,task,Stat.Attack)==2&&e.Value(s,task,Stat.Scheme)==2,"+1 per upgrade");
            s=Start();var killer=k.Put(s,"08027",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,killer));Check(s.Cards[killer].Counters["threat"]==4,"3 + 1 per player");
            s=Start();var up=k.Put(s,"08024",Zone.Upgrades);var shot=k.Put(s,"08029",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,shot));Check(s.Cards[up].Zone==Zone.PlayerDiscard&&s.Player.Health==8,"Hero: discard and 1 damage");
            s=Start(false);var threat=s.MainScheme.Threat;shot=k.Put(s,"08029",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,shot));Check(s.MainScheme.Threat==threat+1,"Alter-ego: 1 threat");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with Black Widow and an earlier hero",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"black-widow","spider-man"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="bkw"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000105",DeckList=new("Black Widow pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.6-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
