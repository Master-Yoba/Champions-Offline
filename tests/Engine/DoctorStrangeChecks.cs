using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Doctor Strange rulesheet ("The Invocation Deck"), Rules Reference v1.8 (Cancel, Attachment,
// Costs, Defense), errata (Iron Fist, Warning) and the FFG rulings in docs/rules/rulings.md.
static class DoctorStrangeChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.7 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true,string identity="doctor-strange"){var s=k.Start(k.Setup(identity,"rhino"),5,hero);k.ClearHand(s);return s;}
        GameState Restored(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Restored(s),c);
        GameState Choose(GameState s,string v)=>k.Choose(Restored(s),v);
        GameState ChooseMany(GameState s,params string[] values)=>Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Where(o=>values.Contains(o.Value)).Select(o=>o.Id))));
        GameState Settle(GameState s)=>k.Settle(Restored(s));
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Pay(GameState s,List<string> paid)=>Apply(s,new(CommandKind.PlayCard,s.Player.Id,s.Payment!.CardId,CardIds:paid));
        GameState Interrupt(GameState s,string? id,List<string>? paid=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        // One printed resource each: 08010 energy, 08006 physical, 08008 mental, 08002 wild.
        List<string> Resources(GameState s,int n,string code="08006")=>Enumerable.Range(0,n).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        string Deck(GameState s,string code)=>k.Top(s,Zone.PlayerDeck,code);
        // Put the Invocation card with this code on top of the Invocation deck.
        string Invocation(GameState s,string code){var deck=s.Zones[Zone.InvocationDeck];var id=s.Cards.Values.First(c=>c.DefinitionId==code).Id;
            if(s.Cards[id].Zone!=Zone.InvocationDeck)Move(s,id,Zone.InvocationDeck);deck.Remove(id);deck.Insert(0,id);return id;}
        string Hero(GameState s)=>s.Player.IdentityId;
        GameState Until(GameState s,WindowKind kind){for(var i=0;i<20&&s.Window?.Kind!=kind;i++){if(s.Acknowledgment is not null)s=k.Ack(s);else if(s.Window is not null)s=Interrupt(s,null);else break;}return s;}
        GameState Attacked(GameState s,string defender){s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));return Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation!.Id));}

        Test("identity values, MarvelCDB precon 31399 and a shuffled five-card Invocation deck",()=>
        {
            var s=Start();Check(s.Player.Health==10&&e.HandSize(s)==5&&e.Value(s,Hero(s),Stat.Attack)==1&&e.ThwartValue(s)==2&&e.Value(s,Hero(s),Stat.Defense)==2,"Doctor Strange values");
            s=Start(false);Check(e.HandSize(s)==6&&e.IdentityRecovery(s)==3,"Stephen Strange values");
            var deck=e.Catalog.Decks["doctor-strange-protection"];Check(deck.Cards.Values.Sum()==40&&deck.MarvelCdbDeckId==31399,"Printed precon");
            Check(s.Zones[Zone.InvocationDeck].Select(c=>s.Cards[c].DefinitionId).Order().SequenceEqual(["09032","09033","09034","09035","09036"])&&s.Zones[Zone.InvocationDiscard].Count==0,"Five Invocation cards");
            Check(!s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Any(c=>s.Cards[c].DefinitionId.StartsWith("0903")),"Not in the player deck");
            var orders=Enumerable.Range(1,6).Select(seed=>k.Start(k.Setup("doctor-strange","rhino"),(uint)seed)).Select(g=>string.Join(",",g.Zones[Zone.InvocationDeck].Select(c=>g.Cards[c].DefinitionId))).Distinct().Count();
            Check(orders>1,"Shuffled by seed");
            Check(Start(identity:"black-widow").Zones[Zone.InvocationDeck].Count==0,"Other heroes have none");
        });
        Test("Spell Mastery resolves a free Invocation card without payment, then the next card is on top",()=>
        {
            var s=Start();var winds=Invocation(s,"09036");var next=s.Zones[Zone.InvocationDeck][1];var hand=s.Zones[Zone.Hand].Count;
            Check(e.LegalActions(s).Any(a=>a.Kind==CommandKind.UseAbility&&a.SourceId==Hero(s)),"Offered");
            s=Settle(Use(s,Hero(s)));
            Check(!s.Cards[Hero(s)].Ready&&s.Zones[Zone.Hand].Count==hand+3&&s.Cards[winds].Zone==Zone.InvocationDiscard&&e.InvocationTop(s)==next,"Drew 3; Winds in the Invocation discard");
            Check(!e.CanUseAbility(s,Hero(s)),"Exhausted");
        });
        Test("Spell Mastery pays the top card's cost: Crimson Bands stuns an enemy and deals 7 damage",()=>
        {
            var s=Start();Invocation(s,"09032");Check(!e.CanUseAbility(s,Hero(s)),"Cannot afford 2");
            var paid=Resources(s,2);var health=s.Villain.Health;
            s=Use(s,Hero(s));Check(s.Payment is {Ability:true,Cost:2}&&s.Cards[Hero(s)].Ready,"Payment of 2 opens before exhausting");
            k.Reject(Restored(s),new(CommandKind.PlayCard,s.Player.Id,Hero(s),CardIds:paid.Take(1).ToList()));
            s=Pay(s,paid);Check(s.Decision is not null&&!s.Cards[Hero(s)].Ready,"Choose an enemy");
            s=Settle(Choose(s,s.Villain.CardId));Check(s.Villain.Health==health-7&&s.Villain.Status.Stunned==1,"Stunned, 7 damage");
        });
        // The resolved card is in the new deck (FFG ruling, September 15, 2025); the April 30, 2026 event ruling does not
        // apply to Invocation cards (user's decision, 2026-10-22; docs/rules/rulings.md, Deck resets).
        Test("an emptied Invocation deck is reshuffled from its discard pile once the last card resolves",()=>
        {
            var s=Start();foreach(var c in s.Zones[Zone.InvocationDeck].Skip(1).ToArray())Move(s,c,Zone.InvocationDiscard);
            var last=s.Zones[Zone.InvocationDeck][0];Move(s,last,Zone.InvocationDiscard);var winds=Invocation(s,"09036");
            s.Zones[Zone.InvocationDiscard].Remove(winds);
            s=Settle(Use(s,Hero(s)));Check(s.Zones[Zone.InvocationDeck].Count==5&&s.Zones[Zone.InvocationDiscard].Count==0,"Reshuffled after it resolved: "+s.Zones[Zone.InvocationDeck].Count);
        });
        Test("Master of the Mystic Arts pays 1 plus the top card's cost, reveals the next card while resolving, then returns it to the top",()=>
        {
            var s=Start();var images=Invocation(s,"09033");var master=k.Put(s,"09005",Zone.Hand);s.MainScheme.Threat=6;
            Check(e.Cost(s,master)==2,"1 + Images of Ikonn's 1");
            s=Play(s,master,Resources(s,2));Check(s.Decision is not null&&s.Cards[images].Zone==Zone.Resolving&&e.InvocationTop(s)!=images,"The next card is revealed while it resolves");
            s=Settle(Choose(s,s.MainScheme.CardId));
            Check(s.MainScheme.Threat==2&&s.Villain.Status.Confused==1&&e.InvocationTop(s)==images&&s.Zones[Zone.InvocationDiscard].Count==0,"Resolved, then back on top");
            // The last card: the deck is reshuffled first, then the card goes back on top (FFG ruling, Sep 2025).
            s=Start();foreach(var c in s.Zones[Zone.InvocationDeck].ToArray())Move(s,c,Zone.InvocationDiscard);var winds=Invocation(s,"09036");
            s=Settle(Play(s,k.Put(s,"09005",Zone.Hand),Resources(s,1)));
            Check(s.Zones[Zone.InvocationDeck].Count==5&&e.InvocationTop(s)==winds,"Reshuffled, Winds on top");
        });
        Test("Natural Talent discards the top Invocation card once per phase; Wong heals or discards",()=>
        {
            var s=Start(false);var top=e.InvocationTop(s)!;
            s=Use(s,Hero(s));Check(s.Cards[top].Zone==Zone.InvocationDiscard&&s.Cards[Hero(s)].Ready,"Discarded, no exhaust");
            Check(!e.CanUseAbility(s,Hero(s)),"Limit once per phase");
            s=Start();var wong=k.Put(s,"09002",Zone.Allies);top=e.InvocationTop(s)!;
            s=Use(s,wong);Check(s.Decision is null&&s.Cards[top].Zone==Zone.InvocationDiscard,"Undamaged: only the discard option");
            s=Start();wong=k.Put(s,"09002",Zone.Allies);s.Player.Health-=2;s=Choose(Use(s,wong),"heal");Check(s.Player.Health==s.Player.MaxHealth-1,"Healed 1");
        });
        Test("Seven Rings gives up to 3 tough status cards; Vapors of Valtorr swaps a status card and resolves with none in play",()=>
        {
            var s=Start();Invocation(s,"09034");var ally=k.Put(s,"09002",Zone.Allies);
            var paid=Resources(s,1);s=Settle(ChooseMany(Pay(Use(s,Hero(s)),paid),Hero(s),ally,s.Villain.CardId));
            Check(s.Player.Status.Tough==1&&s.Cards[ally].Status.Tough==1&&s.Villain.Status.Tough==1,"Three tough status cards");
            s=Start();var vapors=Invocation(s,"09035");s=Settle(Use(s,Hero(s)));Check(s.Cards[vapors].Zone==Zone.InvocationDiscard,"No status card: it still resolves (FFG ruling, May 2024)");
            s=Start();Invocation(s,"09035");s.Villain.Status.Tough=1;s.Villain.Status.Stunned=1;
            s=Use(s,Hero(s));var values=s.Decision!.Options.Select(o=>o.Value).ToList();
            Check(values.Contains(s.Villain.CardId+":tough:confused")&&!values.Contains(s.Villain.CardId+":tough:stunned"),"Only a status card it does not have");
            s=Settle(Choose(s,s.Villain.CardId+":tough:confused"));Check(s.Villain.Status.Tough==0&&s.Villain.Status.Confused==1&&s.Villain.Status.Stunned==1,"Tough became confused");
        });
        Test("a checkpoint taken while an Invocation card waits for its target resumes to the same result",()=>
        {
            var s=Start();Invocation(s,"09032");var paid=Resources(s,2);s=Pay(Use(s,Hero(s)),paid);
            var direct=e.Checkpoint(k.Settle(k.Choose(s,s.Villain.CardId)));var resumed=e.Checkpoint(k.Settle(k.Choose(Restored(s),s.Villain.CardId)));
            Check(direct==resumed,"Same outcome");
        });
        Test("Astral Projection removes 1 more threat per boost icon on the top encounter card",()=>
        {
            var s=Start();s.MainScheme.Threat=10;k.Top(s,Zone.EncounterDeck,"01107");var icons=e.Catalog.Definitions["01107"].Boost;
            s=Settle(Play(s,k.Put(s,"09003",Zone.Hand),Resources(s,2),s.MainScheme.CardId));Check(s.MainScheme.Threat==10-3-icons,"3 + "+icons);
        });
        Test("Magic Blast: 5 damage, then the discarded card's resource — a wild stuns, confuses and deals 2 more",()=>
        {
            var s=Start();var health=s.Villain.Health;Deck(s,"08002");
            s=Settle(Play(s,k.Put(s,"09004",Zone.Hand),Resources(s,3),s.Villain.CardId));
            Check(s.Villain.Health==health-7&&s.Villain.Status.Stunned==1&&s.Villain.Status.Confused==1,"Wild: all of the above");
            s=Start();health=s.Villain.Health;Deck(s,"09021");
            s=Settle(Play(s,k.Put(s,"09004",Zone.Hand),Resources(s,3),s.Villain.CardId));Check(s.Villain.Health==health-5&&s.Villain.Status.Stunned==1&&s.Villain.Status.Confused==0,"Physical: stun only");
            s=Start();s.Player.Status.Stunned=1;health=s.Villain.Health;var top=Deck(s,"08010");
            s=Settle(Play(s,k.Put(s,"09004",Zone.Hand),Resources(s,3),s.Villain.CardId));Check(s.Villain.Health==health&&s.Player.Status.Stunned==0&&s.Cards[top].Zone==Zone.PlayerDeck,"Stunned replaces the whole attack");
        });
        Test("Protective Ward cancels a treachery and its surge",()=>
        {
            var s=Start();var ward=k.Put(s,"09007",Zone.Hand);var paid=Resources(s,1);var boom=k.Put(s,"01123",Zone.EncounterDeck);s.Cards[boom].Counters["surge"]=1;
            s=Until(e.RevealEncounter(Restored(s),boom),WindowKind.Treachery);Check(e.InterruptOptions(s).Contains(ward),"Offered");
            s=Settle(Interrupt(s,ward,paid));Check(s.Cards[boom].Zone==Zone.EncounterDiscard&&s.EncounterReveals.Count==1,"Cancelled, no surge");
        });
        Test("Counterspell cancels the next event you play, not while a status card replaces it, and is discarded in alter-ego",()=>
        {
            var s=Start();var spell=k.Put(s,"09030",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Restored(s),spell));
            Check(s.Cards[spell].Zone==Zone.Attachments&&s.Cards[spell].AttachedTo==Hero(s),"Attached to the hero");
            s.Player.Status.Stunned=1;var health=s.Villain.Health;
            s=Settle(Play(s,k.Put(s,"09004",Zone.Hand),Resources(s,3),s.Villain.CardId));
            Check(s.Player.Status.Stunned==0&&s.Cards[spell].Zone==Zone.Attachments,"The stun is removed; Counterspell stays (FFG ruling, Oct 2024)");
            s=Settle(Play(s,k.Put(s,"09004",Zone.Hand),Resources(s,3),s.Villain.CardId));
            Check(s.Villain.Health==health&&s.Cards[spell].Zone==Zone.EncounterDiscard,"Cancelled, then discarded");
            s=Start();spell=k.Put(s,"09030",Zone.EncounterDeck);var warning=k.Put(s,"09021",Zone.Hand);s=Settle(e.RevealEncounter(Restored(s),spell));
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,Hero(s),3));Check(s.Window?.Kind==WindowKind.CharacterDamage,"Damage window");
            health=s.Player.Health;s=Settle(Interrupt(s,warning));Check(s.Player.Health==health-3&&s.Cards[spell].Zone==Zone.EncounterDiscard,"An interrupt event is cancelled too");
            s=Start(false);spell=k.Put(s,"09030",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Restored(s),spell));
            Check(s.Cards[spell].Zone==Zone.EncounterDiscard&&s.EncounterReveals.Count==1,"No hero: discarded without surge (FFG ruling, Apr 2025)");
        });
        Test("Physical Toll makes the next event cost 3 more, until an event is played",()=>
        {
            var s=Start(false);var toll=k.Put(s,"09027",Zone.EncounterDeck);s.Cards[Hero(s)].Ready=false;
            s=Settle(e.RevealEncounter(Restored(s),toll));var studies=k.Put(s,"09006",Zone.Hand);
            Check(e.Cost(s,studies)==4&&e.Cost(s,k.Put(s,"09008",Zone.Hand))==1,"Events only");
            s=Settle(Play(s,studies,Resources(s,4)));Check(e.Cost(s,k.Put(s,"09006",Zone.Hand))==1,"Consumed by the event");
        });
        Test("Baron Mordo discards the top of your deck: a wild card stuns, confuses and deals 2 damage",()=>
        {
            var s=Start();var mordo=Fresh(s,"09028",Zone.Minions);Deck(s,"08002");var health=s.Player.Health;
            s=Run(s,new Effect(EffectKind.Activate,mordo,Detail:"attack"));s=Settle(s);
            Check(s.Player.Status.Stunned==1&&s.Player.Status.Confused==1&&s.Player.Health==health-4,"All of the above: 2 damage plus the undefended attack's 2");
        });
        Test("Open the Dark Dimension holds the top Invocation card until it leaves play",()=>
        {
            var s=Start();var top=e.InvocationTop(s)!;var scheme=k.Put(s,"09029",Zone.EncounterDeck);
            s=Settle(e.RevealEncounter(Restored(s),scheme));Check(s.Cards[top].Zone==Zone.Captured&&s.Cards[top].AttachedTo==scheme&&s.Zones[Zone.InvocationDeck].Count==4,"Facedown under the scheme");
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,Hero(s),scheme,99)));
            Check(s.Cards[scheme].Zone==Zone.EncounterDiscard&&s.Cards[top].Zone==Zone.InvocationDeck&&s.Zones[Zone.InvocationDeck].Count==5,"Shuffled back");
        });
        Test("Thoughtcasting discards the highest cost card: damage in hero form, threat in alter-ego",()=>
        {
            var s=Start();k.Put(s,"09014",Zone.Hand);k.Put(s,"09021",Zone.Hand);var health=s.Player.Health;
            s=Settle(e.RevealEncounter(Restored(s),k.Put(s,"09031",Zone.EncounterDeck)));Check(s.Player.Health==health-4&&s.Zones[Zone.Hand].Count==1,"4 damage");
            s=Start(false);k.Put(s,"09012",Zone.Hand);var threat=s.MainScheme.Threat;
            s=Settle(e.RevealEncounter(Restored(s),k.Put(s,"09031",Zone.EncounterDeck)));Check(s.MainScheme.Threat==threat+3,"3 threat");
        });
        Test("Desperate Defense: +2 DEF and a ready hero after an attack that deals no damage; Unflappable draws",()=>
        {
            var s=Start();var defense=k.Put(s,"09015",Zone.Hand);var paid=Resources(s,1);var unflappable=k.Put(s,"09020",Zone.Upgrades);var hand=s.Zones[Zone.Hand].Count;
            s=Until(Attacked(s,Hero(s)),WindowKind.HeroDefending);Check(e.InterruptOptions(s).Contains(defense),"Offered");
            s=Interrupt(s,defense,paid);s=Until(s,WindowKind.HeroDefended);
            Check(s.Player.Health==s.Player.MaxHealth&&s.Cards[Hero(s)].Ready&&e.InterruptOptions(s).Contains(unflappable),"No damage: ready, Unflappable offered");
            s=Settle(Interrupt(s,unflappable));Check(s.Zones[Zone.Hand].Count==hand-2+1&&!s.Cards[unflappable].Ready,"Drew 1 (Desperate Defense and its resource left)");
            s=Start();unflappable=k.Put(s,"09020",Zone.Upgrades);s.Villain.Status.Tough=0;s=Settle(Attacked(s,Hero(s)));
            Check(s.Player.Health<s.Player.MaxHealth&&s.Cards[unflappable].Ready,"Damaged: no draw");
        });
        Test("Warning reduces any damage to a hero by 1; Momentum Shift must heal 2 damage",()=>
        {
            var s=Start();var warning=k.Put(s,"09021",Zone.Hand);s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,Hero(s),3));
            var health=s.Player.Health;s=Settle(Interrupt(s,warning));Check(s.Player.Health==health-2,"Reduced to 2");
            // RR v1.8 errata: Warning lost "(defense)" and the Defense trait, so it neither defends nor pays as a Defense event.
            s=Start();warning=k.Put(s,"09021",Zone.Hand);s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            s=Until(Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id)),WindowKind.AttackDamage);
            var undefended=s.Window!.Amount;health=s.Player.Health;Check(e.InterruptOptions(s).Contains(warning),"Offered against an undefended attack");
            s=Settle(Interrupt(s,warning));Check(s.Player.Health==health-(undefended-1),"Only 1 less: playing Warning does not make the hero defend");
            var n=Start();var nerves=k.Put(n,"14017",Zone.Upgrades);n.Cards[nerves].Ready=true;var defense=k.Put(n,"09015",Zone.Hand);warning=k.Put(n,"09021",Zone.Hand);
            Check(e.ResourceAbilities(n,defense).Any(a=>a.Id==nerves)&&!e.ResourceAbilities(n,warning).Any(a=>a.Id==nerves),"Nerves of Steel pays for Desperate Defense, not Warning");
            s=Start();var shift=k.Put(s,"09016",Zone.Hand);Resources(s,2);s.Player.Health-=1;Check(!e.CanPlay(s,shift,out _),"1 damage is not enough");
            s.Player.Health-=1;health=s.Villain.Health;s=Settle(Play(s,shift,s.Zones[Zone.Hand].Where(c=>c!=shift).ToList(),s.Villain.CardId));
            Check(s.Player.Health==s.Player.MaxHealth&&s.Villain.Health==health-2,"Healed 2, dealt 2");
        });
        Test("Iron Fist's interrupt stuns and damages; a minion it defeats cancels the attack and its consequential damage",()=>
        {
            var s=Start();var fist=Fresh(s,"09014",Zone.Allies);s.Cards[fist].Counters["mystic"]=2;var health=s.Villain.Health;
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,fist,s.Villain.CardId));s=Settle(Choose(s,"use"));
            Check(s.Villain.Health==health-3&&s.Villain.Status.Stunned==1&&s.Cards[fist].Counters["mystic"]==1&&s.Cards[fist].Damage==1,"1 + 2 damage, stunned, consequential damage");
            s=Start();fist=Fresh(s,"09014",Zone.Allies);s.Cards[fist].Counters["mystic"]=1;var minion=Fresh(s,"01101",Zone.Minions);s.Cards[minion].Damage=e.HitPoints(s,minion)-1;
            s=Settle(Choose(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,fist,minion)),"use"));
            Check(s.Cards[minion].Zone==Zone.EncounterDiscard&&s.Cards[fist].Damage==0,"No attack, no consequential damage (FFG ruling, Jan 2024)");
            s=Start();fist=Fresh(s,"09014",Zone.Allies);s.Cards[fist].Counters["mystic"]=0;s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,fist,s.Villain.CardId));Check(s.Decision is null,"No counters, no offer");
        });
        Test("Iron Fist enters play with 2 mystic counters; Clea shuffles into the deck when defeated; Brother Voodoo finds an event",()=>
        {
            var s=Start();var fist=k.Put(s,"09014",Zone.Hand);s=Settle(Play(s,fist,Resources(s,4)));Check(s.Cards[fist].Counters.GetValueOrDefault("mystic")==2,"2 mystic counters");
            s=Start();var clea=Fresh(s,"09013",Zone.Allies);var deck=s.Zones[Zone.PlayerDeck].Count;
            s=Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,clea,5));Check(s.Window?.Kind==WindowKind.CharacterDefeat,"Interrupt offered");
            s=Settle(Interrupt(s,clea));Check(s.Cards[clea].Zone==Zone.PlayerDeck&&s.Zones[Zone.PlayerDeck].Count==deck+1,"In the deck");
            s=Start();var voodoo=k.Put(s,"09012",Zone.Hand);var ward=Deck(s,"09007");Deck(s,"09021");
            s=Play(s,voodoo,Resources(s,3));s=Choose(s,"search");s=Settle(Choose(s,ward));Check(s.Cards[ward].Zone==Zone.Hand,"Found Protective Ward");
        });
        Test("The Night Nurse heals 1 and discards a status card, tough included",()=>
        {
            var s=Start();var nurse=k.Put(s,"09019",Zone.Hand);s=Settle(Play(s,nurse,Resources(s,1)));Check(s.Cards[nurse].Counters.GetValueOrDefault("medical")==3,"Uses (3)");
            s.Player.Health-=2;s.Player.Status.Tough=1;Check(e.CanUseAbility(s,nurse),"Usable");
            s=Settle(Use(s,nurse));Check(s.Player.Health==s.Player.MaxHealth-1&&s.Player.Status.Tough==0&&s.Cards[nurse].Counters["medical"]==2,"Healed 1, tough discarded");
        });
        Test("Cloak of Levitation readies and grants Aerial; Magical Enhancements until the round ends; the Eye and Sorcerer Supreme",()=>
        {
            var s=Start();var cloak=k.Put(s,"09009",Zone.Upgrades);Check(e.HasTrait(s,Hero(s),"Aerial"),"Aerial");
            s.Cards[Hero(s)].Ready=false;s=Use(s,cloak);Check(s.Cards[Hero(s)].Ready&&!s.Cards[cloak].Ready,"Readied");
            s=Start();k.Put(s,"09010",Zone.Upgrades);Fresh(s,"09010",Zone.Upgrades);
            Check(e.Value(s,Hero(s),Stat.Attack)==3&&e.ThwartValue(s)==4&&e.Value(s,Hero(s),Stat.Defense)==4,"+1 each, per copy");
            var eye=k.Put(s,"09011",Zone.Upgrades);Check(e.ResourceAbilities(s).Any(a=>a.Id==eye&&a.Symbol=="Wild"),"Wild resource");
            var supreme=k.Put(s,"09026",Zone.Hand);Resources(s,2);Check(e.CanPlay(s,supreme,out _),"Doctor Strange is Mystic");
            s=Settle(Play(s,supreme,s.Zones[Zone.Hand].Where(c=>c!=supreme).ToList()));Check(e.HandSize(s)==6,"+1 hand size");
            var w=Start(identity:"black-widow");var other=k.Put(w,"09026",Zone.Hand);Resources(w,2);Check(!e.CanPlay(w,other,out _),"Black Widow is not Mystic");
        });
        Test("Magical Enhancements are discarded when the round ends",()=>
        {
            var s=Start();var boost=k.Put(s,"09010",Zone.Upgrades);s=k.Settle(k.EndTurn(s));
            if(s.Phase==Phase.VillainBoundary)s=e.CompleteRound(s);Check(s.Cards[boost].Zone==Zone.PlayerDiscard,"Discarded");
        });
        Test("Sanctum Sanctorum shuffles a Spell back and draws; Mystical Studies finds a Doctor Strange card",()=>
        {
            var s=Start(false);var sanctum=k.Put(s,"09008",Zone.Supports);var spell=k.Put(s,"09007",Zone.PlayerDiscard);var hand=s.Zones[Zone.Hand].Count;
            s=Use(s,sanctum);Check(s.Cards[spell].Zone!=Zone.PlayerDiscard&&s.Zones[Zone.Hand].Count==hand+1,"Shuffled and drew");
            s=Start(false);var cloak=k.Put(s,"09009",Zone.PlayerDiscard);s=Play(s,k.Put(s,"09006",Zone.Hand),Resources(s,1));s=Settle(Choose(s,cloak));
            Check(s.Cards[cloak].Zone==Zone.Hand,"Found in the discard pile");
        });
        Test("Skilled Strike adds 2 to a basic attack; Foiled! cancels a scheme activation's boost icons",()=>
        {
            var s=Start();var strike=k.Put(s,"09037",Zone.Hand);var health=s.Villain.Health;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(e.InterruptOptions(s).Contains(strike),"Offered");
            s=Settle(Interrupt(s,strike));Check(s.Villain.Health==health-3,"1 + 2");
            s=Start(false);var foiled=k.Put(s,"09038",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01107");var threat=s.MainScheme.Threat;
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"scheme"));s=Until(s,WindowKind.BoostRevealed);
            Check(e.InterruptOptions(s).Contains(foiled),"Offered on a scheme");s=Settle(Interrupt(s,foiled));
            Check(s.MainScheme.Threat==threat+e.Value(s,s.Villain.CardId,Stat.Scheme),"No boost icons");
        });
        Test("Upgrades played on the Iron Man ally cost 1 less; the target is chosen before paying",()=>
        {
            var s=Start();var ironMan=Fresh(s,"09039",Zone.Allies);var wong=Fresh(s,"09002",Zone.Allies);var inspired=k.Put(s,"01074",Zone.Hand);
            Check(e.Cost(s,inspired,ironMan)==0&&e.Cost(s,inspired,wong)==1,"Discount on Iron Man only");
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,inspired));Check(s.Decision is not null&&s.Payment is null,"Choose where first");
            s=Choose(s,ironMan);Check(s.Payment is {Cost:0}&&s.Payment.TargetId==ironMan,"Pay 0 for Iron Man");
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,inspired,CardIds:[])));Check(s.Cards[inspired].AttachedTo==ironMan,"Attached");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with Doctor Strange and an earlier hero",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"doctor-strange","spider-man"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="drs"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000106",DeckList=new("Doctor Strange pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.7-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
