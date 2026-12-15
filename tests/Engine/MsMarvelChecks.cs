using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Rules Reference v1.8: Event, Defense, Villain Defeat, Resources, Uses and Overkill.
static class MsMarvelChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true,string identity="ms-marvel"){var s=k.Start(k.Setup(identity,"rhino"),13,hero);k.ClearHand(s);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Choose(GameState s,string v)=>k.Choose(e.Restore(e.Checkpoint(s)),v);
        GameState Settle(GameState s)=>k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Use(GameState s,string id,int? index=null)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id,AbilityIndex:index));
        GameState Interrupt(GameState s,string? id,List<string>? paid=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        List<string> Pay(GameState s,int n,string code="05021")=>Enumerable.Range(0,n).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        Test("identity values, complete printed precon and Teen Spirit stops at a reset",()=>
        {
            var s=Start(false);Check(s.Player.Health==10&&e.HandSize(s)==6&&e.IdentityRecovery(s)==5,"Alter ego values");
            var hit=k.Top(s,Zone.PlayerDeck,"05003");var miss=k.Top(s,Zone.PlayerDeck,"05019");s=Use(s,s.Player.IdentityId);Check(s.Cards[hit].Zone==Zone.Hand&&s.Cards[miss].Zone==Zone.PlayerDiscard&&!e.CanUseAbility(s,s.Player.IdentityId),"Discard until signature, once round");
            s=Start(false);foreach(var c in s.Zones[Zone.PlayerDeck].ToArray())Move(s,c,Zone.PlayerDiscard);miss=k.Top(s,Zone.PlayerDeck,"05019");s=Use(s,s.Player.IdentityId);Check(s.Zones[Zone.Hand].Count==0&&s.Zones[Zone.DealtEncounter].Count==1,"Stop at deck reset");
            Check(e.Catalog.Decks["ms-marvel-protection"].Cards.Values.Sum()==40,"40 printed cards");
        });
        Test("Big Hands amplifies before damage then Morphogenetics returns the resolved event",()=>
        {
            var s=Start();var amp=k.Put(s,"05010",Zone.Upgrades);var card=k.Put(s,"05003",Zone.Hand);var pay=Pay(s,1);
            s=Play(s,card,pay,s.Villain.CardId);Check(s.Window?.Kind==WindowKind.EventPlaying&&s.Cards[card].Zone==Zone.Resolving&&s.Villain.Health==14,"Event interrupt before damage");
            s=Interrupt(s,amp);s=SettleUntil(s,WindowKind.EventPlayed);Check(s.Villain.Health==8&&!s.Cards[amp].Ready&&s.Cards[card].Zone==Zone.PlayerDiscard,"Amplified damage before response");
            s=Interrupt(s,s.Player.IdentityId);Check(s.Cards[card].Zone==Zone.Hand&&!s.Cards[s.Player.IdentityId].Ready,"Return costs exhaust");
            s.Cards[s.Player.IdentityId].Ready=true;s.Player.Status.Stunned=1;pay=Pay(s,1);s=Play(s,card,pay,s.Villain.CardId);s=Settle(s);Check(s.Villain.Health==8&&s.Player.Status.Stunned==0,"Stun replaces ability");
        });
        GameState SettleUntil(GameState s,WindowKind kind)
        {
            for(var i=0;i<40&&s.Window?.Kind!=kind;i++)
            {if(s.Decision is {} d)s=Choose(s,d.Options[0].Value);else if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Interrupt(s,null);else throw new Exception("Expected "+kind);}
            return s;
        }
        Test("Shrink increases Sneak By and confused replaces its thwart",()=>
        {
            var s=Start();s.MainScheme.Threat=6;var amp=k.Put(s,"05011",Zone.Upgrades);var card=k.Put(s,"05004",Zone.Hand);s=Play(s,card,Pay(s,1),s.MainScheme.CardId);s=Settle(Interrupt(s,amp));Check(s.MainScheme.Threat==1,"Remove 5");
            s=Start();s.MainScheme.Threat=6;s.Player.Status.Confused=1;card=k.Put(s,"05004",Zone.Hand);s=Settle(Play(s,card,Pay(s,1),s.MainScheme.CardId));Check(s.MainScheme.Threat==6&&s.Player.Status.Confused==0,"Confused replacement");
        });
        Test("Wiggle Room prevents damage, draws, and can be returned during the same damage window",()=>
        {
            var s=Start();var card=k.Put(s,"05005",Zone.Hand);s=e.BeginAttack(s,s.Villain.CardId,5);s=Interrupt(s,card);Check(s.Window?.Kind==WindowKind.EventPlayed&&s.Player.Health==10&&s.Zones[Zone.Hand].Count==1,"Damage suspended through draw and response");s=Interrupt(s,s.Player.IdentityId);Check(s.Window?.Kind==WindowKind.AttackDamage,"Resume original damage");s=Settle(Interrupt(s,card));Check(s.Player.Health==10&&s.Zones[Zone.Hand].Count==2,"Second play prevents rest and draws");
            s=Start(false);card=k.Put(s,"05005",Zone.Hand);s=e.BeginAttack(s,s.Villain.CardId,2);Check(s.Player.Health==8&&s.Window is null,"Hero only");
        });
        Test("Aamir puts a selected discard on the bottom before drawing",()=>
        {
            var s=Start(false);var aamir=k.Put(s,"05006",Zone.Supports);var card=k.Put(s,"05003",Zone.PlayerDiscard);var top=s.Zones[Zone.PlayerDeck][0];s=Choose(Use(s,aamir),card);Check(s.Zones[Zone.PlayerDeck][^1]==card&&s.Cards[top].Zone==Zone.Hand&&!s.Cards[aamir].Ready,"Bottom then draw");
        });
        Test("Bruno stores facedown and returns up to three in either form; leaving play discards attachments",()=>
        {
            var s=Start(false);var bruno=k.Put(s,"05007",Zone.Supports);var card=k.Put(s,"05003",Zone.Hand);s=Choose(Use(s,bruno,0),card);Check(s.Cards[card].Zone==Zone.Captured&&s.Cards[card].AttachedTo==bruno,"Stored");
            s.Cards[bruno].Ready=true;s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));s=Choose(Use(s,bruno,1),card);Check(s.Cards[card].Zone==Zone.Hand&&s.Cards[card].AttachedTo is null,"Return in hero form with single choice");
            Move(s,card,Zone.Captured);s.Cards[card].AttachedTo=bruno;s=Run(s,new Effect(EffectKind.Discard,bruno,bruno));Check(s.Cards[card].Zone==Zone.PlayerDiscard,"Host leaving discards captured card");
        });
        Test("Nakia discount survives form change and cancellation, then expires or is consumed",()=>
        {
            var s=Start(false);var nakia=k.Put(s,"05008",Zone.Supports);s=Use(s,nakia);s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));var card=k.Put(s,"05003",Zone.Hand);Pay(s,1);Check(e.Cost(s,card)==1,"Cost reduced after flip");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(e.Cost(s,card)==1,"Cancel retains");s=Settle(Play(s,card,[s.Zones[Zone.Hand].First(c=>c!=card)],s.Villain.CardId));Check(e.Cost(s,card)==2,"Consumed once");
        });
        Test("Polymer Suit pays only events in hero form and rejects an ally payment atomically",()=>
        {
            var s=Start();var suit=k.Put(s,"05009",Zone.Upgrades);var card=k.Put(s,"05003",Zone.Hand);var ally=k.Put(s,"05018",Zone.Hand);Check(e.ResourceAbilities(s,card).Any(a=>a.Id==suit)&&!e.ResourceAbilities(s,ally).Any(a=>a.Id==suit)&&!e.ResourceAbilities(s).Any(a=>a.Id==suit),"Contextual availability");
            var pay=Pay(s,2);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));k.Reject(s,new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:pay,ResourceAbilityIds:[suit]));Check(s.Cards[suit].Ready,"Invalid payment preserves exhaust");
        });
        Test("Red Dagger requires different resources, deals damage before returning, and supports pass",()=>
        {
            var s=Start();var dagger=k.Put(s,"05002",Zone.Allies);var same=Pay(s,1);var other=Pay(s,1,"05019");s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,dagger,3));Check(s.Window?.Kind==WindowKind.CharacterDefeat,"Defeat interrupt");
            k.Reject(s,new(CommandKind.Interrupt,s.Player.Id,dagger,CardIds:same,DecisionId:s.Window!.Id));s=Interrupt(s,dagger,[same[0],other[0]]);Check(s.Decision is not null&&s.Cards[dagger].Zone==Zone.Allies,"Choose damage before return");s=Settle(Choose(s,s.Villain.CardId));Check(s.Villain.Health==12&&s.Cards[dagger].Zone==Zone.Hand&&s.Cards[dagger].Damage==0,"Damage and reset return");
            s=Start();dagger=k.Put(s,"05002",Zone.Allies);Pay(s,1);Pay(s,1,"05019");s=Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,dagger,3)));Check(s.Cards[dagger].Zone==Zone.PlayerDiscard,"Pass permits defeat");
        });
        Test("Nova damages at attack initiation and defeating the attacker cancels its attack",()=>
        {
            var s=Start();var nova=k.Put(s,"05012",Zone.Allies);var enemy=k.Put(s,"01121",Zone.Minions);var energy=Pay(s,1,"05019");s=Run(s,new Effect(EffectKind.Activate,enemy,Detail:"attack"));Check(s.Window?.Kind==WindowKind.AttackInitiated&&s.Activation?.AwaitingDefender==false,"Before defender");s=Settle(Interrupt(s,nova,energy));Check(s.Player.Health==10&&s.Cards[enemy].Zone==Zone.EncounterDiscard&&s.Activation is null,"Killed attacker cannot attack");
        });
        Test("Preemptive Strike cancels icons but resolves the boost star and survives an event response",()=>
        {
            var s=Start();var card=k.Put(s,"05014",Zone.Hand);var energy=Pay(s,1);var boost=k.Top(s,Zone.EncounterDeck,"01158");s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            Check(s.Window?.Kind==WindowKind.BoostRevealed,"Per-boost interrupt");var icons=e.Definition(s,boost).Boost;s=Interrupt(s,card,energy);s=Settle(s);Check(s.Villain.Health==14-icons&&s.Cards[boost].Zone!=Zone.Boost&&s.Villain.Status.Tough==1,"Icons reflected; boost completed");
        });
        Test("Energy Barrier prevents one, targets damage, uses one counter per instance, and discards at zero",()=>
        {
            var s=Start(false);var barrier=k.Put(s,"05017",Zone.Upgrades);s.Cards[barrier].Counters["reflection"]=1;s=e.BeginAttack(s,s.Villain.CardId,3);s=Interrupt(s,barrier);Check(s.Decision is not null&&s.Player.Health==10,"Damage waits for reflection target");s=Settle(Choose(s,s.Villain.CardId));Check(s.Player.Health==8&&s.Villain.Health==13&&s.Cards[barrier].Zone==Zone.PlayerDiscard,"Counter removed, prevent and deal");
        });
        foreach(var code in new[]{"05015","05031"})Test(code+" paid Physical or Wild enables damage; stun replaces entire attack",()=>
        {
            foreach(var resource in new[]{"05019","05021","01062"})
            {var s=Start();var card=k.Put(s,code,Zone.Hand);s=Settle(Play(s,card,Pay(s,3,resource),s.Villain.CardId));Check((code=="05015"?s.Villain.Status.Stunned:s.Villain.Status.Confused)==1&&s.Villain.Health==(resource=="05019"?14:11),"Paid symbol branch");}
            var t=Start();t.Player.Status.Stunned=1;var c=k.Put(t,code,Zone.Hand);t=Settle(Play(t,c,Pay(t,2),t.Villain.CardId));Check(t.Villain.Status.Stunned==0&&t.Villain.Status.Confused==0&&t.Villain.Health==14,"Stun replaces event");
        });
        Test("Lockjaw plays from discard, cancellation leaves him there and uniqueness spans zones",()=>
        {
            var s=Start();var dog=k.Put(s,"05018",Zone.PlayerDiscard);var pay=Pay(s,2);Check(e.CanPlay(s,dog,out _)&&e.LegalActions(s).Any(a=>a.SourceId==dog&&a.Kind==CommandKind.InitiatePlay),"Discard play exposed");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,dog));s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.Cards[dog].Zone==Zone.PlayerDiscard,"Cancel stays discarded");s=Settle(Play(s,dog,pay));Check(s.Cards[dog].Zone==Zone.Allies,"Paid play enters");var duplicate=Fresh(s,"05018",Zone.PlayerDiscard);Pay(s,2);Check(!e.CanPlay(s,duplicate,out _),"Unique");
        });
        Test("Endurance preserves damage while adding HP, Down Time modifies AE recovery only",()=>
        {
            var s=Start(false);s.Player.Health=5;var end=k.Put(s,"05023",Zone.Hand);s=Play(s,end,Pay(s,1));Check(s.Player.Health==8&&s.Player.MaxHealth==13,"HP added");var down=k.Put(s,"05033",Zone.Hand);s=Play(s,down,Pay(s,1));Check(e.Value(s,s.Player.IdentityId,Stat.Recovery)==7&&e.IdentityRecovery(s)==7,"Recovery 7");s=Run(s,new Effect(EffectKind.Discard,end,end));Check(s.Player.Health==5&&s.Player.MaxHealth==10,"Damage retained");
        });
        Test("Enhanced Reflexes generates Energy three times only in hero form",()=>
        {
            var s=Start();var card=k.Put(s,"05024",Zone.Hand);s=Play(s,card,Pay(s,1));Check(s.Cards[card].Counters["energy"]==3,"Uses initialized");
            for(var i=0;i<3;i++){var eventId=k.Put(s,"05004",Zone.Hand);s.MainScheme.Threat=3;var extra=Pay(s,1,"01062");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,eventId));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,eventId,TargetId:s.MainScheme.CardId,CardIds:extra,ResourceAbilityIds:[card]));s=Settle(s);s.Cards[card].Ready=true;}
            Check(s.Cards[card].Zone==Zone.PlayerDiscard,"Last use discards");
        });
        Test("Melee amplifies both packets and cannot attack the same enemy twice",()=>
        {
            var s=Start();var amp=k.Put(s,"05010",Zone.Upgrades);var enemy=k.Put(s,"05028",Zone.Minions);Move(s,enemy,Zone.EncounterDiscard);enemy=k.Put(s,"03028",Zone.Minions);var card=k.Put(s,"05030",Zone.Hand);s=Play(s,card,Pay(s,2),s.Villain.CardId);s=Interrupt(s,amp);s=Choose(s,s.Villain.CardId);Check(s.Decision!.Options.All(o=>o.Value!=s.Villain.CardId),"Second target distinct");s=Settle(Choose(s,enemy));Check(s.Villain.Health==9&&(s.Cards[enemy].Damage==5||s.Cards[enemy].Zone==Zone.EncounterDiscard),"Both packets increased");
        });
        Test("Morale Boost remains through the villain phase and expires at round end",()=>
        {
            var s=Start();var card=k.Put(s,"05032",Zone.Hand);s=Play(s,card,Pay(s,1));Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==2,"DEF increased");s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==2,"End of player turn retains");s=Settle(s);Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==1,"Round expiry");
        });
        Test("Home by Dawn discards a Persona or surges; Generation Why counts allies and Personas",()=>
        {
            var s=Start(false);var persona=k.Put(s,"05006",Zone.Supports);var card=k.Put(s,"05025",Zone.EncounterDeck);s=k.Ack(e.RevealEncounter(s,card));s=Choose(s,"discard");s=Settle(Choose(s,persona));Check(s.Cards[persona].Zone==Zone.PlayerDiscard,"Persona discarded");
            s=Start();k.Put(s,"05006",Zone.Supports);k.Put(s,"05002",Zone.Allies);card=k.Put(s,"05026",Zone.EncounterDeck);var before=s.Zones[Zone.PlayerDeck].Count;s=Settle(e.RevealEncounter(s,card));Check(s.Zones[Zone.PlayerDeck].Count==before-2,"Count ally and Persona");
        });
        Test("Edison and Giant Robot immunity, paid blanking and phase expiry",()=>
        {
            var s=Start();var edison=k.Put(s,"05027",Zone.Minions);var robot=k.Put(s,"05028",Zone.Minions);s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,edison,2),new Effect(EffectKind.Damage,s.Player.IdentityId,robot,3));Check(s.Cards[edison].Damage==0&&s.Cards[robot].Damage==0,"Both immune");var mental=Pay(s,1,"05020");s=Use(s,robot);s=Apply(s,new(CommandKind.CancelPayment,s.Player.Id));Check(s.Cards[robot].Ready,"Cancellation");s=Use(s,robot);s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,robot,CardIds:mental));s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,robot,3));Check(s.Cards[robot].Damage==3,"Blanked immunity");s=Settle(k.EndTurn(s));Check(!s.LastingEffects.Any(l=>l.SourceId==robot),"Phase expiry");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with new and earlier heroes",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"ms-marvel","spider-man"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="msm"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000103",DeckList=new("Ms. Marvel pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.3-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
        Test("A lethal event interrupt cannot restore continuations after game over (import seed 7)",()=>
        {
            var s=Start();s.Player.Health=1;var card=k.Put(s,"01061",Zone.Hand);s=e.BeginThreat(s,s.MainScheme.CardId,1);s=Interrupt(s,card);Check(s.Phase==Phase.GameOver&&s.Queue.Count==0&&s.Window is null,"Terminal state is clean");e.Restore(e.Checkpoint(s));
        });
        Test("Red Dagger defeat interrupt preserves later overkill damage",()=>
        {
            var s=Start();var dagger=k.Put(s,"05002",Zone.Allies);var a=Pay(s,1);var b=Pay(s,1,"05019");var charge=k.Put(s,"01099",Zone.Attachments);s.Cards[charge].AttachedTo=s.Villain.CardId;
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:dagger,DecisionId:s.Activation!.Id));
            s=SettleUntil(s,WindowKind.CharacterDefeat);var hp=s.Player.Health;s=Settle(Interrupt(s,dagger,[a[0],b[0]]));Check(s.Cards[dagger].Zone==Zone.Hand&&s.Player.Health<hp,"Return does not erase overflow");
        });
        Test("Red Dagger damaging Rhino armor cannot reopen the suspended defeat (fuzz seed 88)",()=>
        {
            var s=Start();var dagger=k.Put(s,"05002",Zone.Allies);var armor=k.Put(s,"01098",Zone.Attachments);s.Cards[armor].AttachedTo=s.Villain.CardId;s.Cards[armor].Damage=3;var a=Pay(s,1);var b=Pay(s,1,"05019");
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,dagger,3));s=Interrupt(s,dagger,[a[0],b[0]]);s=Choose(s,s.Villain.CardId);e.Restore(e.Checkpoint(s));s=Settle(s);Check(s.Cards[dagger].Zone==Zone.Hand&&s.Cards[armor].Zone==Zone.EncounterDiscard,"One defeat, one return after armor discard");
        });
        Test("Harvest at full villain health still exhausts Personas without healing or surge",()=>
        {
            var s=Start();var persona=k.Put(s,"05006",Zone.Supports);var card=k.Put(s,"05029",Zone.EncounterDeck);var deck=s.Zones[Zone.EncounterDeck].Count;s=Settle(e.RevealEncounter(s,card));Check(!s.Cards[persona].Ready&&s.Villain.Health==14&&s.Zones[Zone.EncounterDeck].Count==deck-1,"No heal is needed, no surge");
        });
        Test("Home by Dawn removal and no-Persona surge, Harvest exhausted-Persona surge",()=>
        {
            var s=Start(false);var card=k.Put(s,"05025",Zone.EncounterDeck);s=k.Ack(e.RevealEncounter(s,card));s=Settle(Choose(s,"remove"));Check(s.Cards[card].Zone==Zone.Removed&&!s.Cards[s.Player.IdentityId].Ready,"Exhaust removal");
            foreach(var code in new[]{"05025","05029"}){
                s=Start(false);if(code=="05029"){var persona=k.Put(s,"05006",Zone.Supports);s.Cards[persona].Ready=false;}var follow=k.Top(s,Zone.EncounterDeck,"01109");card=k.Put(s,code,Zone.EncounterDeck);s=k.Ack(e.RevealEncounter(s,card));if(code=="05025")s=Choose(s,"discard");s=Settle(s);Check(s.Cards[follow].Zone==Zone.SideSchemes,"Surge reveals the next card");
            }
        });
        Test("Bruno caps returns at three and accepts zero; duplicate choices are atomic",()=>
        {
            var s=Start();var bruno=k.Put(s,"05007",Zone.Supports);foreach(var card in Pay(s,4)){Move(s,card,Zone.Captured);s.Cards[card].AttachedTo=bruno;}
            s=Use(s,bruno,1);var d=s.Decision!;Check(d.MinSelections==0&&d.MaxSelections==3,"Up to three");k.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:d.Options[0].Id+","+d.Options[0].Id));s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:d.Id,ChoiceId:""));Check(s.Zones[Zone.Captured].Count==4,"Zero selected");
            s.Cards[bruno].Ready=true;s=Use(s,bruno,1);s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(",",s.Decision.Options.Take(3).Select(o=>o.Id))));Check(s.Zones[Zone.Hand].Count==3&&s.Zones[Zone.Captured].Count==1,"Three returned");
        });
        Test("Polymer Suit spends its event-only Wild resource and stays unavailable in alter ego",()=>
        {
            var s=Start();var suit=k.Put(s,"05009",Zone.Upgrades);var card=k.Put(s,"05003",Zone.Hand);var pay=Pay(s,1,"01062");s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,TargetId:s.Villain.CardId,CardIds:pay,ResourceAbilityIds:[suit]));s=Settle(s);Check(!s.Cards[suit].Ready&&s.Villain.Health==10,"Suit spent for event");s.Cards[suit].Ready=true;s.TurnUses.Clear();s=Apply(s,new(CommandKind.ChangeForm,s.Player.Id));Check(!e.ResourceAbilities(s,card).Any(a=>a.Id==suit),"Hero resource only");
        });
        Test("Ms. Marvel reprints retain their Core rules and Edison loses immunity alone",()=>
        {
            var s=Start();var edison=k.Put(s,"05027",Zone.Minions);s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,edison,2));Check(s.Cards[edison].Damage==2,"No other minion");var power=k.Put(s,"05016",Zone.Hand);var tackle=k.Put(s,"05015",Zone.Hand);var basic=k.Put(s,"05023",Zone.Hand);Check(e.ResourceValue(s,power,tackle)==2&&e.ResourceValue(s,power,basic)==1,"Power doubles only Protection");
            var mansion=k.Put(s,"05022",Zone.Supports);s=Use(s,mansion);Check(s.Zones[Zone.Hand].Count==4&&!s.Cards[mansion].Ready,"Mansion draw");
            foreach(var code in new[]{"05019","05020","05021"})Check(e.Catalog.Definitions[code].Resources.Sum(r=>r.Amount)==2,"Printed double resource");
        });
        Test("Nova and Spider-Sense share an ordered interrupt window, including draw-funded Nova",()=>
        {
            foreach(var novaFirst in new[]{false,true}){
                var s=Start(true,"spider-man");var nova=k.Put(s,"05012",Zone.Allies);var energy=Pay(s,1,"05019");s=e.ActivateEnemy(s,s.Villain.CardId,true);Check(s.Decision is null&&s.Window?.Kind==WindowKind.AttackInitiated&&e.WindowOptions(s).Count==2,"One window, both choices");
                s=Interrupt(s,novaFirst?nova:s.Player.IdentityId,novaFirst?energy:null);s=Interrupt(s,novaFirst?s.Player.IdentityId:nova,novaFirst?null:energy);Check(s.Villain.Health==12&&s.Activation?.AwaitingDefender==true,"Both orders resolve before defender");
            }
            var t=Start(true,"spider-man");var ally=k.Put(t,"05012",Zone.Allies);k.Top(t,Zone.PlayerDeck,"05019");t=e.ActivateEnemy(t,t.Villain.CardId,true);Check(e.WindowOptions(t).Count==1,"No energy yet");t=Interrupt(t,t.Player.IdentityId);Check(e.WindowOptions(t).Any(o=>o.CardId==ally),"Draw enables Nova in same window");
        });
        Test("Forced Ultron entry and Hawkeye response finish before Nova and Spider-Sense",()=>
        {
            var s=k.Start(k.Setup("spider-man","ultron") with {Difficulty="expert"},13,true);k.ClearHand(s);var nova=k.Put(s,"05012",Zone.Allies);var hawk=k.Put(s,"01066",Zone.Allies);s.Cards[hawk].Counters["arrow"]=4;Pay(s,1,"05019");
            s=e.ActivateEnemy(s,s.Villain.CardId,true);Check(s.Window?.Kind==WindowKind.MinionEntered&&s.Decision is null,"Forced entry response remains pending");s=Interrupt(s,null);Check(s.Window?.Kind==WindowKind.AttackInitiated&&e.WindowOptions(s).Count==2,"Then simultaneous attack interrupts");
        });
        Test("Nova advancing a villain stage resumes the attack with the new stage ATK (RR Villain Defeat)",()=>
        {
            var s=Start();s.Villain.Health=1;var nova=k.Put(s,"05012",Zone.Allies);var energy=Pay(s,1,"05019");k.Top(s,Zone.EncounterDeck,"01109");s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Interrupt(s,nova,energy);
            while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Villain.Stage==2&&s.Activation?.EnemyId==s.Villain.CardId&&s.Activation.Amount==3,"Next stage resumes at ATK 3");
        });
        Test("Defense events defend without exhausting or applying basic DEF, preserving ally defense",()=>
        {
            foreach(var allyDefends in new[]{false,true}){
                var s=Start();var strike=k.Put(s,"05014",Zone.Hand);var counter=k.Put(s,"01077",Zone.Hand);var energy=Pay(s,1,"05019");var ally=allyDefends?k.Put(s,"05002",Zone.Allies):null;k.Top(s,Zone.EncounterDeck,"01158");s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:ally??"none",DecisionId:s.Activation!.Id));s=Interrupt(s,strike,energy);s=Interrupt(s,null);
                Check(s.Activation!.DefenderId==(ally??s.Player.IdentityId)&&s.Activation.Defense==0&&s.Cards[s.Player.IdentityId].Ready,"Event defense does not exhaust or add DEF");
                while(s.Acknowledgment is not null)s=k.Ack(s);
                Check(allyDefends?s.Window is null:s.Window?.Kind==WindowKind.HeroDefended&&e.WindowOptions(s).Any(o=>o.CardId==counter),"Only hero defense offers Counter-Punch");
            }
        });
        Test("Event defense offers Expert Defense without applying basic DEF to an undefended attack",()=>
        {
            var s=Start();var strike=k.Put(s,"05014",Zone.Hand);var expert=k.Put(s,"03033",Zone.Hand);var energy=Pay(s,1,"05019");k.Top(s,Zone.EncounterDeck,"01158");s=e.ActivateEnemy(s,s.Villain.CardId,true);s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));s=Interrupt(s,strike,energy);
            Check(s.Window?.Kind==WindowKind.HeroDefending&&s.Villain.Health==14,"Defend interrupt precedes event effect");s=Interrupt(s,expert);Check(e.Value(s,s.Player.IdentityId,Stat.Defense)==4&&s.Activation!.Defense==0,"DEF increases without a basic defense");s=Settle(s);Check(s.Player.Health==8&&e.Value(s,s.Player.IdentityId,Stat.Defense)==1,"Attack uses no basic DEF and bonus expires");
        });
        Test("Harvest counts only Personas actually exhausted and surges if none",()=>
        {
            var s=Start();var ready=k.Put(s,"05006",Zone.Supports);var spent=k.Put(s,"05008",Zone.Supports);s.Cards[spent].Ready=false;s.Villain.Health=10;var card=k.Put(s,"05029",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,card));Check(!s.Cards[ready].Ready&&s.Villain.Health==11,"Only newly exhausted heals");
        });
    }
}
