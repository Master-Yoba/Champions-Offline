using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Rules Reference v1.8: Engage, Restricted, Attack, Thwart, Interrupt, Response, Tough, Uses,
// Main Scheme (attachments discarded as it advances) and Obligation.
static class ThorChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C5.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true){var s=k.Start(k.Setup("thor","rhino"),5,hero);k.ClearHand(s);return s;}
        GameState Restored(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Restored(s),c);
        GameState Choose(GameState s,string v)=>k.Choose(Restored(s),v);
        GameState Settle(GameState s)=>k.Settle(Restored(s));
        GameState Flip(GameState s){s.TurnUses.Clear();return Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));}
        GameState Use(GameState s,string id)=>Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Interrupt(GameState s,string? id,List<string>? paid=null)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,id,CardIds:paid,DecisionId:s.Window!.Id));
        GameState Play(GameState s,string id,List<string>? paid=null,string? target=null){s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,target));return Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,target,CardIds:paid??[]));}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string Fresh(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        // One printed resource each: 06005 energy, 06003 physical, 06006 mental, 06002 wild.
        List<string> Pay(GameState s,int n,string code="06003")=>Enumerable.Range(0,n).Select(_=>Fresh(s,code,Zone.Hand)).ToList();
        string Minion(GameState s,string code="01121")=>Fresh(s,code,Zone.Minions);

        Test("identity values, MarvelCDB precon 31397 and Worthy once per round",()=>
        {
            var s=Start();Check(s.Player.Health==14&&e.HandSize(s)==4&&e.Value(s,s.Player.IdentityId,Stat.Attack)==2&&e.ThwartValue(s)==1,"Thor values");
            s=Start(false);Check(e.HandSize(s)==5&&e.IdentityRecovery(s)==4,"Odinson values");
            var deck=e.Catalog.Decks["thor-aggression"];Check(deck.Cards.Values.Sum()==40&&deck.MarvelCdbDeckId==31397,"Printed precon");
            Check(!e.CanUseAbility(s,s.Player.IdentityId)||s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Any(c=>s.Cards[c].DefinitionId=="06009"),"Worthy needs Mjolnir");
            var hammer=k.Put(s,"06009",Zone.PlayerDiscard);s=Use(s,s.Player.IdentityId);Check(s.Cards[hammer].Zone==Zone.Hand&&!e.CanUseAbility(s,s.Player.IdentityId),"Search the discard, once per round");
            Check(s.Cards[s.Player.IdentityId].Ready,"Worthy does not exhaust");
        });
        Test("Have at thee! draws 2 after a minion engages, once per phase (RR Engage)",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var defender=k.Put(s,"06003",Zone.Hand);
            foreach(var c in s.Zones[Zone.EncounterDeck].ToArray())Move(s,c,Zone.Removed);
            var first=Fresh(s,"01121",Zone.EncounterDeck);var treachery=k.Top(s,Zone.EncounterDeck,"01186");var second=Fresh(s,"01121",Zone.EncounterDeck);
            s=Play(s,defender);Check(s.Cards[treachery].Zone==Zone.EncounterDiscard&&s.Cards[first].Zone==Zone.Minions&&s.Window?.Kind==WindowKind.MinionEntered,"Discard until a minion, which engages");
            var hand=s.Zones[Zone.Hand].Count;s=Interrupt(s,s.Player.IdentityId);Check(s.Zones[Zone.Hand].Count==hand+2,"Draw 2");
            s=Choose(s,s.MainScheme.CardId);Check(s.MainScheme.Threat==2,"Then remove 3 threat");
            defender=k.Put(s,"06003",Zone.Hand);s=Play(s,defender);Check(s.Cards[second].Zone==Zone.Minions&&s.Window is null,"Limit once per phase");
            s=Start(false);s.Player.Status.Confused=0;Check(!e.CanPlay(s,k.Put(s,"06003",Zone.Hand),out _),"Hero Action");
            // FFG rulings (Jul 2023, Apr 2026): the minion is the cost; confused is checked after it and
            // replaces only the threat removal; without a minion nothing else happens.
            s=Start();s.MainScheme.Threat=5;s.Player.Status.Confused=1;var engaged=k.Top(s,Zone.EncounterDeck,"01101");defender=k.Put(s,"06003",Zone.Hand);s=Settle(Play(s,defender));
            Check(s.Player.Status.Confused==0&&s.Cards[engaged].Zone==Zone.Minions&&s.MainScheme.Threat==5,"Confused: the minion still enters, confused replaces the threat removal");
        });
        Test("Defender of the Nine Realms stops discarding at the encounter deck's reset (RR Encounter Deck)",()=>
        {
            var s=Start();s.MainScheme.Threat=5;foreach(var c in s.Zones[Zone.EncounterDeck].ToArray())Move(s,c,Zone.Removed);
            var only=Fresh(s,"01186",Zone.EncounterDeck);var waiting=Fresh(s,"01121",Zone.EncounterDiscard);var defender=k.Put(s,"06003",Zone.Hand);
            s.Player.Status.Confused=1;s=Settle(Play(s,defender));Check(!s.Zones[Zone.Minions].Contains(waiting)&&s.Cards[only].Zone!=Zone.Resolving&&s.MainScheme.Threat==5&&s.Player.Status.Confused==1,"No minion before the reset: nothing else happens, confused stays (FFG ruling)");
        });
        Test("Mjolnir gives Thor +1 ATK and Aerial only in hero form; Restricted",()=>
        {
            var s=Start();var hammer=k.Put(s,"06009",Zone.Hand);s=Play(s,hammer,Pay(s,1));Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==3&&e.HasTrait(s,s.Player.IdentityId,"Aerial")&&e.Definition(s,hammer).Rules.Has(Keyword.Restricted),"Hero bonus");
            s=Flip(s);Check(!e.HasTrait(s,s.Player.IdentityId,"Aerial")&&e.Value(s,s.Player.IdentityId,Stat.Attack)==0,"Odinson is not Thor");
        });
        Test("Hammer Throw exhausts Mjolnir, deals 8 with overkill and returns Mjolnir; stunned still pays",()=>
        {
            var s=Start();var hammer=k.Put(s,"06009",Zone.Upgrades);var minion=Minion(s);var card=k.Put(s,"06005",Zone.Hand);
            s=Settle(Play(s,card,Pay(s,3),minion));Check(s.Cards[minion].Zone!=Zone.Minions&&s.Villain.Health==8&&s.Cards[hammer].Zone==Zone.Hand,"8 damage, 6 overkill, Mjolnir to hand");
            s=Start();card=k.Put(s,"06005",Zone.Hand);Pay(s,3);Check(!e.CanPlay(s,card,out _),"Needs Mjolnir in play");
            hammer=k.Put(s,"06009",Zone.Upgrades);s.Cards[hammer].Ready=false;Check(!e.CanPlay(s,card,out _),"Needs a ready Mjolnir");
            s.Cards[hammer].Ready=true;s.Player.Status.Stunned=1;s=Settle(Play(s,card,s.Zones[Zone.Hand].Where(c=>c!=card).ToList(),s.Villain.CardId));Check(s.Villain.Health==14&&!s.Cards[hammer].Ready&&s.Cards[hammer].Zone==Zone.Upgrades&&s.Player.Status.Stunned==0,"Stun replaces the attack, not the cost");
        });
        Test("Lightning Strike: X from extra energy, villain and engaged minions, tough ignored with Aerial",()=>
        {
            var s=Start();var minion=Minion(s,"01102");s.Cards[minion].Status.Tough=1;var card=k.Put(s,"06006",Zone.Hand);var pay=Pay(s,3,"06005");
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));Check(s.Payment is {Variable:true,Cost:1},"Variable payment");
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:pay)));Check(s.Villain.Health==12&&s.Cards[minion].Damage==0&&s.Cards[minion].Status.Tough==0,"X=2; tough absorbs without Aerial");
            s=Start();k.Put(s,"06009",Zone.Upgrades);minion=Minion(s,"01102");s.Cards[minion].Status.Tough=1;s.Villain.Status.Tough=1;card=k.Put(s,"06006",Zone.Hand);
            s=Settle(Play(s,card,Pay(s,2,"06005").Concat(Pay(s,1,"06003")).ToList()));Check(s.Villain.Health==12&&s.Villain.Status.Tough==1&&s.Cards[minion].Damage==2&&s.Cards[minion].Status.Tough==1,"Aerial ignores tough; physical is not X");
            s=Start();card=k.Put(s,"06006",Zone.Hand);s=Settle(Play(s,card,Pay(s,1,"06005")));Check(s.Villain.Health==14,"Paying only the cost makes X zero");
        });
        Test("Asgard, Thor's Helmet and God of Thunder",()=>
        {
            var s=Start();k.Put(s,"06007",Zone.Supports);Check(e.HandSize(s)==5,"Hand size");
            s=Settle(Play(s,k.Put(s,"06010",Zone.Hand),Pay(s,2)));Check(s.Player.MaxHealth==19,"Helmet +5 hit points");
            var god=k.Put(s,"06008",Zone.Upgrades);Check(e.ResourceAbilities(s).Any(a=>a.Id==god&&a.Symbol=="Energy"),"Hero resource");
            s=Flip(s);Check(!e.ResourceAbilities(s).Any(a=>a.Id==god),"Hero form only");
        });
        Test("Lady Sif readies an exhausted identity, offered only when exhausted",()=>
        {
            var s=Start();s.Cards[s.Player.IdentityId].Ready=false;var sif=k.Put(s,"06002",Zone.Hand);s=Play(s,sif,Pay(s,4));Check(s.Decision is not null,"Response offered");s=Choose(s,"ready");Check(s.Cards[s.Player.IdentityId].Ready,"Readied");
            s=Start();sif=k.Put(s,"06002",Zone.Hand);s=Play(s,sif,Pay(s,4));Check(s.Decision is null,"Nothing to ready");
        });
        Test("For Asgard! finds an Asgard card in alter-ego form",()=>
        {
            var s=Start(false);var target=k.Put(s,"06007",Zone.PlayerDiscard);var card=k.Put(s,"06004",Zone.Hand);s=Play(s,card,Pay(s,1));
            Check(s.Decision is {} d&&d.Options.All(o=>e.HasTrait(s,o.Value,"Asgard")),"Asgard cards only");s=Choose(s,target);Check(s.Cards[target].Zone==Zone.Hand,"Added to hand");
            s=Start();Check(!e.CanPlay(s,k.Put(s,"06004",Zone.Hand),out _),"Alter-Ego Action");
        });
        Test("Hercules costs 1 less per engaged minion; Valkyrie deals 3 when paid with energy",()=>
        {
            var s=Start();var herc=k.Put(s,"06011",Zone.Hand);Minion(s);Minion(s);Check(e.Cost(s,herc)==4,"Two minions");
            var valk=k.Put(s,"06012",Zone.Hand);var minion=Minion(s,"01102");s=Play(s,valk,Pay(s,3));Check(s.Decision is not null,"Optional response");s=Settle(Choose(s,minion));Check(s.Cards[minion].Damage==2,"2 damage");
            s=Start();minion=Minion(s,"01102");s.Cards[minion].Status.Tough=0;valk=k.Put(s,"06012",Zone.Hand);s=Settle(Choose(Play(s,valk,Pay(s,2).Concat(Pay(s,1,"06005")).ToList()),minion));Check(s.Cards[minion].Damage==3,"3 with energy");
        });
        Test("Get Over Here! attacks a minion for 1 and cannot target the villain",()=>
        {
            var s=Start();var minion=Minion(s);var card=k.Put(s,"06014",Zone.Hand);Check(!e.PlayTargets(s,card).Contains(s.Villain.CardId),"Minions only");
            s=Settle(Play(s,card,[],minion));Check(s.Cards[minion].Damage==1,"1 damage");
        });
        Test("Mean Swing adds 3 to a basic attack by exhausting a Weapon; Teamwork adds an ally's power",()=>
        {
            var s=Start();var hammer=k.Put(s,"06009",Zone.Upgrades);var swing=k.Put(s,"06015",Zone.Hand);s.Villain.Health=s.Villain.MaxHealth=30;
            s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Window is {Kind:WindowKind.BasicPower,Amount:3},"Basic power window with Mjolnir's ATK");
            s=Settle(Interrupt(s,swing));Check(s.Villain.Health==24&&!s.Cards[hammer].Ready,"+3 ATK");
            s=Start();s.Villain.Health=s.Villain.MaxHealth=30;Check(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)).Window is null,"No window without an interrupt");
            s=Start();s.MainScheme.Threat=9;var team=k.Put(s,"06032",Zone.Hand);var sif=k.Put(s,"06002",Zone.Allies);var herc=k.Put(s,"06011",Zone.Allies);Pay(s,1,"06005");
            s=Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId));s=Interrupt(s,team,[s.Zones[Zone.Hand].First(c=>c!=team)]);Check(s.Decision is not null,"Choose an ally");
            s=Restored(s);s=Settle(Choose(s,sif));Check(s.MainScheme.Threat==6&&!s.Cards[sif].Ready&&s.Cards[herc].Ready&&s.Cards[sif].Damage==0,"Thwart 3; no consequential damage");
            s=Start();k.Put(s,"06015",Zone.Hand);k.Put(s,"06009",Zone.Upgrades);s.Player.Status.Stunned=1;s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Window is null&&s.Player.Status.Stunned==0,"Stunned replaces the attack before interrupts");
        });
        Test("Hall of Heroes gains glory automatically when you defeat a minion; three glory draw 3",()=>
        {
            var s=Start();var hall=k.Put(s,"06017",Zone.Supports);var minion=Minion(s);s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion));
            s=Settle(s);Check(s.Cards[hall].Counters["glory"]==1,"Glory placed without asking");
            s.Cards[hall].Counters["glory"]=3;s=Flip(s);var hand=s.Zones[Zone.Hand].Count;s=Use(s,hall);Check(s.Zones[Zone.Hand].Count==hand+3&&s.Cards[hall].Counters["glory"]==0&&!s.Cards[hall].Ready,"Draw 3");
        });
        Test("Battle Fury readies the hero after a basic attack defeats a minion",()=>
        {
            var s=Start();var fury=k.Put(s,"06018",Zone.Upgrades);var minion=Minion(s);s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:minion));
            Check(s.Window?.Kind==WindowKind.HeroAttackResolved,"After window");s=Settle(Interrupt(s,fury));Check(s.Cards[s.Player.IdentityId].Ready&&s.Player.Health==13&&s.Cards[fury].Zone==Zone.PlayerDiscard,"Damage, discard, ready");
            s=Start();fury=k.Put(s,"06018",Zone.Upgrades);s.Villain.Health=s.Villain.MaxHealth=30;s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));Check(s.Window is null,"Not after attacking the villain");
        });
        Test("Jarnbjorn: after your hero attacks, spend a physical resource to deal 2",()=>
        {
            var s=Start();var axe=k.Put(s,"06019",Zone.Upgrades);var pay=Pay(s,1);s.Villain.Health=s.Villain.MaxHealth=30;s=Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            k.Reject(s,new(CommandKind.Interrupt,s.Player.Id,axe,CardIds:Pay(s,1,"06006"),DecisionId:s.Window!.Id));
            s=Interrupt(s,axe,pay);s=Settle(Choose(s,s.Villain.CardId));Check(s.Villain.Health==26,"2 + 2");
        });
        Test("Heimdall looks at 3, discards one and orders the rest; the pause survives restore",()=>
        {
            var s=Start();var c=k.Top(s,Zone.EncounterDeck,"01186");var b=k.Top(s,Zone.EncounterDeck,"01101");var a=k.Top(s,Zone.EncounterDeck,"01104");
            var heimdall=k.Put(s,"06020",Zone.Hand);s=Play(s,heimdall,Pay(s,5));s=Choose(s,"look");s=Restored(s);Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{a,b,c}),"Top 3 in order");
            s=Choose(s,b);Check(s.Cards[b].Zone==Zone.EncounterDiscard,"Discarded");s=Choose(s,c);Check(s.Zones[Zone.EncounterDeck].Take(2).SequenceEqual(new[]{c,a}),"Chosen card on top");
        });
        Test("Invulnerability, Second Wind and Enhanced Physique",()=>
        {
            var s=Start();s=Settle(Play(s,k.Put(s,"06021",Zone.Hand),Pay(s,3)));Check(s.Player.Status.Tough==1,"Tough");
            s=Start();var wind=k.Put(s,"06033",Zone.Hand);Pay(s,3);Check(!e.CanPlay(s,wind,out _),"Needs damage");s.Player.Health=6;s=Settle(Play(s,wind,s.Zones[Zone.Hand].Where(x=>x!=wind).ToList()));Check(s.Player.Health==10,"Heal 4");
            s=Start();s.Player.Health=6;wind=k.Put(s,"06033",Zone.Hand);s=Settle(Play(s,wind,Pay(s,2).Concat(Pay(s,1,"06006")).ToList()));Check(s.Player.Health==11,"5 with mental");
            s=Start();var physique=k.Put(s,"06034",Zone.Hand);s=Play(s,physique,Pay(s,2));Check(s.Cards[physique].Counters["physical"]==3&&e.ResourceAbilities(s).Any(x=>x.Id==physique&&x.Symbol=="Physical"),"Uses 3");
        });
        Test("Under Surveillance adds 4 target threat, one per scheme, and is discarded as the stage advances",()=>
        {
            // Klaw's main scheme has a second stage; Rhino's single stage would end the game.
            var s=k.Start(k.Setup("thor","klaw"),5,true);k.ClearHand(s);var limit=e.MainSchemeLimit(s);var card=k.Put(s,"06031",Zone.Hand);s=Settle(Play(s,card,Pay(s,2),s.MainScheme.CardId));
            Check(s.Cards[card].AttachedTo==s.MainScheme.CardId&&e.MainSchemeLimit(s)==limit+4,"Attached, +4");
            Check(e.PlayTargets(s,Fresh(s,"06031",Zone.Hand)).Count==0,"Max 1 per scheme");
            s.MainScheme.Threat=limit;s=Settle(e.BeginThreat(s,s.MainScheme.CardId,1));Check(s.Cards[card].Zone==Zone.Upgrades&&s.MainScheme.Threat==limit+1,"Old limit no longer completes");
            s=Settle(e.BeginThreat(s,s.MainScheme.CardId,3));Check(s.Cards[card].Zone==Zone.PlayerDiscard&&e.MainSchemeLimit(s)==s.MainScheme.Limit,"Discarded with the completed stage");
        });
        Test("Odin's Anger: flip, then remove by exhausting Odinson or discard Mjolnir and be stunned",()=>
        {
            GameState Reveal(GameState s,string card){s=e.RevealEncounter(s,card);return s.Acknowledgment is null?s:k.Ack(s);}
            var s=Start();var hammer=k.Put(s,"06009",Zone.Upgrades);var anger=k.Put(s,"06026",Zone.EncounterDeck);s=Reveal(s,anger);
            s=Choose(s,"stay");s=Settle(Choose(s,"discard"));Check(s.Cards[hammer].Zone==Zone.PlayerDiscard&&s.Player.Status.Stunned==1&&s.Cards[anger].Zone==Zone.EncounterDiscard,"Discard Mjolnir, stunned");
            s=Start();anger=k.Put(s,"06026",Zone.EncounterDeck);s=Reveal(s,anger);s=Choose(s,"flip");s=Settle(Choose(s,"remove"));Check(s.Player.Form==Form.AlterEgo&&s.Cards[anger].Zone==Zone.Removed&&!s.Cards[s.Player.IdentityId].Ready,"Remove by exhausting Odinson");
        });
        Test("Loki heals instead of being defeated when a treachery is discarded, and then passes no overkill",()=>
        {
            var s=Start();var loki=Minion(s,"06028");k.Top(s,Zone.EncounterDeck,"01186");s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,loki,4,Detail:"damage")));
            Check(s.Cards[loki].Zone==Zone.Minions&&s.Cards[loki].Damage==0,"Healed");
            var minion=k.Top(s,Zone.EncounterDeck,"01101");s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,loki,4,Detail:"damage")));Check(s.Cards[loki].Zone==Zone.EncounterDiscard&&s.Cards[minion].Zone==Zone.EncounterDiscard,"Defeated after a minion is discarded");
            // Overkill: the interrupt comes first; healed means not defeated, so nothing carries over.
            s=Start();loki=Minion(s,"06028");k.Top(s,Zone.EncounterDeck,"01186");s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,loki,8,Detail:"attack-overkill")));
            Check(s.Cards[loki].Zone==Zone.Minions&&s.Villain.Health==14,"Healed Loki passes no overkill");
            s=Start();loki=Minion(s,"06028");k.Top(s,Zone.EncounterDeck,"01101");s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,loki,8,Detail:"attack-overkill")));
            Check(s.Cards[loki].Zone==Zone.EncounterDiscard&&s.Villain.Health==10,"Defeated Loki passes 4 overkill");
        });
        Test("Family Feud, Trickster and Frost Giant",()=>
        {
            var s=Start();k.Put(s,"06009",Zone.Upgrades);k.Put(s,"06007",Zone.Supports);var feud=k.Put(s,"06027",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,feud));
            Check(s.Cards[feud].Counters["threat"]==2+3&&e.Acceleration(s)>=1,"Base 2 + Thor, Mjolnir, Asgard; acceleration icon");
            s=Start();var threat=s.MainScheme.Threat;foreach(var code in new[]{"06005","06002","06005"})k.Top(s,Zone.PlayerDeck,code);var trick=k.Put(s,"06030",Zone.EncounterDeck);s=Settle(e.RevealEncounter(s,trick));Check(s.MainScheme.Threat==threat+2,"Event and ally");
            s=Start();var giant=Minion(s,"06029");Check(e.Definition(s,giant).Rules.Has(Keyword.Toughness)&&e.Definition(s,giant).BoostStar,"Toughness and boost ability");
            k.Top(s,Zone.EncounterDeck,"06029");s=Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")));Check(s.Player.Status.Stunned==1,"Villain attack damage stuns");
        });
        Test("Imported maximum-size pack decks cover every aspect and basic card with Thor and an earlier hero",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"thor","spider-man"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="thor"&&(d.Aspect==aspect||d.Aspect=="basic")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000104",DeckList=new("Thor pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c5.5-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
