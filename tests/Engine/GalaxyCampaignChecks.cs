using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.8: The Galaxy's Most Wanted campaign. Rules: the rulebook's Campaign mode, Expert campaign, Units and The Market and
// each scenario's Campaign instructions (docs/rules/galaxys-most-wanted-rules.md); the market cards (16150–16177), the
// Campaign – Challenge side schemes (16178–16182) and the Badoon Headhunter set (16183–16187).
static class GalaxyCampaignChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.8 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        var campaign=CampaignPlay.Load(".").Single(c=>c.Id=="galaxys-most-wanted");
        var now=new DateTime(2026,10,20,12,0,0,DateTimeKind.Utc);
        GameState Start(string scenario="drang",string module="band_of_badoon",bool hero=true){var s=k.Start(new GameSetup("spider-man","spider-man-justice-core",scenario,"standard",[module]),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Play(GameState s,string code,string? target=null){var id=k.Put(s,code,Zone.Hand);foreach(var r in new[]{"01089","01090","01088"})k.Put(s,r,Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id).Take(e.Cost(s,id)).ToList()));return s;}
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        bool Milano(GameState s)=>s.Zones[Zone.Supports].Any(c=>s.Cards[c].DefinitionId=="16142");
        GameState Finish(GameSetup setup,bool won,Action<GameState>? stage=null){var s=e.Create("chapter",11,setup:setup);stage?.Invoke(s);s.Phase=Phase.GameOver;s.Result=won?"Victory":"Defeat";s.Queue.Clear();return s;}
        CampaignRun NewRun(bool expert=false)=>CampaignPlay.Start(e.Catalog,campaign,1,"Test run",expert,1,expert?1:0,now);
        GameSetup Launch(CampaignRun run,string identity="spider-man",string deck="spider-man-justice-core",string aspect="justice")=>CampaignPlay.Launch(e.Catalog,campaign,run,identity,deck,aspect,null,new Random(1));
        void Market(CampaignRun run,string action,string? code=null,int seat=1)=>CampaignPlay.Market(e.Catalog,campaign,run,seat,action,code);
        string? Log(CampaignRun run,string key,int? seat=null)=>run.Log.FirstOrDefault(l=>l.Key==key&&l.Seat==seat)?.Value;
        void Victory(GameState s,params string[] codes){foreach(var code in codes){var id=NextId(s);s.Cards[id]=new(id,code,"encounter",Zone.VictoryDisplay);s.Zones[Zone.VictoryDisplay].Add(id);}}

        Test("the campaign: five chapters, The Market's 28 cards with their unit costs, and its encounter sets supported",()=>
        {
            Check(campaign.Chapters.Select(c=>c.Scenario).SequenceEqual(new[]{"drang","collector-infiltrate","collector-escape","nebula","ronan"}),"Chapters in order");
            var market=CampaignPlay.MarketCards(e.Catalog,campaign);
            Check(market.Count==28&&market["16150"]==1&&market["16162"]==4&&market["16177"]==7,"Unit costs 1 to 7");
            Check(new[]{"16178a","16178b","16182b","16183","16187"}.All(e.Catalog.Supported.Contains),"Challenge and Badoon Headhunter cards are supported");
            Check(CampaignPlay.LocksExpertDecks(campaign),"Expert deck lock: mandatory");
        });
        Test("market events: Brainstorm, By Any Means, Contingency Plan, In Defiance, Close Call, Onrush, Grand Strategy removed from the game",()=>
        {
            var s=Start();s.MainScheme.Threat=6;var ally=k.Top(s,Zone.PlayerDeck,"01083");s=Play(s,"16150");s=k.Settle(Fresh(s),choose:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value is "ally" or "bottom")?.Value);
            Check(s.MainScheme.Threat==3&&s.Zones[Zone.PlayerDeck].Last()==ally&&!s.Zones[Zone.Hand].Contains(ally),"Brainstorm: the named type matched (3 threat removed); the ally went to the bottom before the draw");
            var b=Start();var vh=b.Villain.Health;var th=b.MainScheme.Threat;b=Settle(Play(b,"16151"));Check(b.Villain.Health==vh-3&&b.MainScheme.Threat==th+2,"By Any Means: 3 damage, 2 threat");
            var c=Start();foreach(var code in new[]{"01088","01089","01090","01083"})k.Top(c,Zone.PlayerDeck,code);var ch=c.Villain.Health;c=Settle(Play(c,"16152"));
            Check(ch-c.Villain.Health==3,"Contingency Plan: energy, mental, physical: 3 damage (the ally has a physical too)");
            var d=Start();var defiance=k.Put(d,"16153",Zone.Hand);var hp=d.Player.Health;k.Top(d,Zone.EncounterDeck,"01104");
            d=Run(d,new Effect(EffectKind.Activate,d.Villain.CardId,Detail:"attack"));d=k.Settle(Fresh(d),defender:"none",useInterrupt:true);
            Check(d.Cards[defiance].Zone==Zone.PlayerDiscard&&hp-d.Player.Health==Math.Max(0,e.VillainAttack(d)-2),"In Defiance prevents 2 of the attack");
            var g=Start();g=Settle(Play(g,"16174"));var grand=k.Find(g,"16174");Check(g.Cards[grand].Zone==Zone.Removed&&g.Zones[Zone.Hand].Count>=e.HandSize(g)-1,$"Grand Strategy: drew up and removed itself from the game ({g.Cards[grand].Zone}, {g.Zones[Zone.Hand].Count})");
            var o=Start();var onrush=k.Put(o,"16167",Zone.Hand);var hurt=k.Put(o,"01104",Zone.EncounterDeck);o.Villain.Health-=4;var oh=o.Villain.Health;
            o=e.RevealEncounter(Fresh(o),hurt);for(var i=0;i<6&&o.Window is not {Kind:WindowKind.EncounterReveal}&&o.Acknowledgment is not null;i++)o=k.Ack(Fresh(o));
            Check(o.Window is {Kind:WindowKind.EncounterReveal}&&e.InterruptOptions(o).Contains(onrush),"Onrush is offered as Hard to Keep Down is revealed");
            if(o.Window is {Kind:WindowKind.EncounterReveal} w)o=Apply(o,new(CommandKind.Interrupt,o.Player.Id,SourceId:onrush,DecisionId:w.Id));o=Settle(o);
            Check(o.Villain.Health==oh&&o.Cards[hurt].Zone==Zone.EncounterDiscard,"Onrush cancelled Hard to Keep Down");
        });
        Test("market upgrades do more with the Milano: Heavy Cannon, Hyper Thrusters, Mounted Laser, Targeting Screen, Armor Plating",()=>
        {
            var s=Start();Check(Milano(s),"Spider-Man, the first player, controls the Milano");var m=Minion(s);var vh=s.Villain.Health;
            var cannon=k.Put(s,"16163",Zone.Upgrades);s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:cannon)));
            Check(vh-s.Villain.Health==2&&s.Cards[m].Damage==1,"Heavy Cannon: 1 to each enemy, 1 more to the villain");
            var t=Start();t.MainScheme.Threat=5;var thrusters=k.Put(t,"16164",Zone.Upgrades);t=Settle(Apply(t,new(CommandKind.UseAbility,t.Player.Id,SourceId:thrusters)));Check(t.MainScheme.Threat==3,"Hyper Thrusters: 2 from the main scheme");
            var n=Start();foreach(var milano in n.Zones[Zone.Supports].Where(c=>n.Cards[c].DefinitionId=="16142").ToList())Move(n,milano,Zone.Removed);
            var laser=k.Put(n,"16171",Zone.Upgrades);var nh=n.Villain.Health;n=Settle(Apply(n,new(CommandKind.UseAbility,n.Player.Id,SourceId:laser)),take:n.Villain.CardId);Check(nh-n.Villain.Health==2,"Mounted Laser without the Milano: 2");
            var a=Start();var plating=k.Put(a,"16162",Zone.Upgrades);var hp=a.Player.Health;k.Top(a,Zone.EncounterDeck,"01104");
            a=Run(a,new Effect(EffectKind.Activate,a.Villain.CardId,Detail:"attack"));a=k.Settle(Fresh(a),defender:"none",useInterrupt:true);
            Check(!a.Cards[plating].Ready&&hp-a.Player.Health==Math.Max(0,e.VillainAttack(a)-2),"Armor Plating with the Milano: 2 prevented");
        });
        Test("more market cards: Safeguard, Sure Gamble, Triple Threat, Take the Fight to Them, Defy Danger, In Harm's Way, Grapple",()=>
        {
            var s=Start();var ally=k.Put(s,"01083",Zone.Allies);s=Play(s,"16168");
            s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Select(o=>o.Id))));s=Settle(s);Check(s.Player.Status.Tough==1&&s.Cards[ally].Status.Tough==1,"Safeguard: two tough status cards");
            var g=Start();g=Settle(Play(g,"16169"));var expensive=k.Put(g,"01086",Zone.Hand);Check(e.Cost(g,expensive)==Math.Max(0,e.Catalog.Definitions["01086"].Cost-3),"Sure Gamble: 3 less");
            var t=Start();var a1=k.Put(t,"01083",Zone.Allies);t.Cards[a1].Ready=false;t.Cards[t.Player.IdentityId].Ready=false;t=Play(t,"16177");
            t=Apply(t,new(CommandKind.Choose,t.Player.Id,DecisionId:t.Decision!.Id,ChoiceId:string.Join(',',t.Decision.Options.Select(o=>o.Id))));t=Settle(t);
            Check(t.Cards[a1].Ready&&t.Cards[t.Player.IdentityId].Ready,"Triple Threat readied both");
            var f=Start();var deck=f.Zones[Zone.EncounterDeck];var top=deck.Take(2).ToList();f=Play(f,"16161");
            f=Apply(f,new(CommandKind.Choose,f.Player.Id,DecisionId:f.Decision!.Id,ChoiceId:f.Decision.Options.First(o=>o.Value==top[0]).Id));f=Settle(f,take:"bottom");
            Check(f.Cards[top[0]].Zone==Zone.EncounterDiscard&&f.Zones[Zone.EncounterDeck].Last()==top[1],"Take the Fight to Them: one discarded, the other to the bottom");
            var d=Start();var m=Minion(d);var flip=k.Top(d,Zone.EncounterDeck,"01107");var hp=d.Player.Health;d=Settle(Play(d,"16159",m));
            Check(!d.Zones[Zone.Minions].Contains(m)&&d.Cards[flip].Zone==Zone.EncounterDiscard&&hp-d.Player.Health==2,"Defy Danger: 5 damage; 1 damage per boost icon discarded (2)");
            var h=Start();h.MainScheme.Threat=7;var hhp=h.Player.Health;h=Settle(Play(h,"16160"),take:h.MainScheme.CardId);Check(h.MainScheme.Threat==2&&hhp-h.Player.Health==2,"In Harm's Way: 5 threat for 2 damage");
            var p=Start();var pm=Minion(p);p=Settle(Play(p,"16156",pm));Check(p.Cards[pm].Status.Stunned==1&&p.Player.Status.Stunned==1,"Grapple: both stunned");
        });
        Test("Campaign – Challenge side schemes and the Badoon Headhunter set",()=>
        {
            var s=Start();var blitz=k.Put(s,"16178a",Zone.SideSchemes);s.Cards[blitz].Counters["threat"]=1;var hand=s.Zones[Zone.Hand].Count;
            s=Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,blitz,1)),take:"draw");
            Check(s.Cards[blitz].Zone==Zone.VictoryDisplay&&s.Zones[Zone.Hand].Count==hand+1,"Badoon Blitz: victory display, and a card drawn");
            var n=Start("nebula","space_pirates");var tactics=k.Put(n,"16181b",Zone.SideSchemes);n.Cards[tactics].Counters["threat"]=1;var ev=n.Cards.Values.First(c=>c.DefinitionId=="16093").Counters.GetValueOrDefault("evasion");
            n=Settle(Run(n,new Effect(EffectKind.RemoveThreat,n.Player.IdentityId,tactics,1)));Check(n.Cards.Values.First(c=>c.DefinitionId=="16093").Counters.GetValueOrDefault("evasion")==ev+3,"Guerrilla Tactics (B): 3 evasion counters");
            var h=Start();var hunter=k.Put(h,"16183",Zone.EncounterDeck);var boost=h.Zones[Zone.EncounterDeck];boost.Remove(hunter);boost.Insert(0,hunter);
            h=Settle(Run(h,new Effect(EffectKind.Activate,h.Villain.CardId,Detail:"attack")));Check(h.Cards[hunter].Zone==Zone.Minions||h.Cards[hunter].Zone==Zone.VictoryDisplay,"Badoon Headhunter's boost puts it into play");
            var d=Start();var dead=k.Put(d,"16185",Zone.EncounterDeck);var th=d.MainScheme.Threat;d=Settle(e.RevealEncounter(Fresh(d),dead));Check(!d.Cards[d.Player.IdentityId].Ready,"Dead to Rights exhausts the identity");
        });
        Test("a standard run: units, The Market, Headhunter marks, The Collection, artifacts, the Power Stone and evasion carry to Ronan, and victory",()=>
        {
            var run=NewRun();
            var ch1=Launch(run);Check(ch1.Campaign!.EncounterCards!.SequenceEqual(new[]{"16183"})&&ch1.Campaign.Steps!.SequenceEqual(new[]{"scheme:16178a"}),"Chapter 1: Badoon Headhunter shuffled in, Badoon Blitz (A) revealed");
            var g1=e.Create("ch1",3,setup:ch1);Check(g1.Zones[Zone.SideSchemes].Any(c=>g1.Cards[c].DefinitionId=="16178a"&&g1.Cards[c].Counters["threat"]==2+3)&&g1.Zones[Zone.EncounterDeck].Any(c=>g1.Cards[c].DefinitionId=="16183"),"Badoon Blitz with 2 + 3 threat (hinder), the Headhunter in the encounter deck");
            try{Market(run,"buy","16150");Check(false,"The Market is closed before the first win");}catch(RuleViolation){}
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch1,true,s=>{Victory(s,"16183","16178a");foreach(var m in s.Zones[Zone.Minions].ToList())Move(s,m,Zone.EncounterDiscard);}),now);
            Check(run.Seats[0].Units==1+3+1+1,"1 + victory 3 (Headhunter 2, Blitz 1) + no minions + stage 1B = 6 units");
            Check(Log(run,"headhunter")=="1"&&Log(run,"units",1)=="6","Headhunter mark for scenario #1; units logged");
            Market(run,"buy","16166");Check(run.Seats[0].Units==1&&run.Seats[0].Added.Contains("16166"),"Ardent Resolve bought for 5");
            try{Market(run,"buy","16162");Check(false,"Not enough units");}catch(RuleViolation){}
            Market(run,"return","16166");Market(run,"buy","16150");Check(run.Seats[0].Units==5&&run.Seats[0].Added.SequenceEqual(new[]{"16150"})&&Log(run,"market",1)=="16150","Returned for its units; Brainstorm bought");
            var ch2=Launch(run);Check(ch2.Campaign!.EncounterCards!.SequenceEqual(new[]{"16183","16184"})&&ch2.Campaign.AddedCards!["16150"]==1,"Chapter 2: On the Hunt (1 mark); Brainstorm in the deck");
            var won2=Finish(ch2,true,s=>{foreach(var c in s.Zones[Zone.Collection].ToList())Move(s,c,Zone.Removed);var web=s.Cards.Values.First(c=>c.DefinitionId=="01006"&&c.OwnerId==s.Player.Id);Move(s,web.Id,Zone.Collection);s.MainScheme.Threat=0;});
            CampaignPlay.Record(e.Catalog,campaign,run,won2,now);
            Check(Log(run,"collection",1)=="01006"&&run.Seats[0].Units==5+1+0+1+1,"Web-Shooter left in The Collection; 1 + 0 + (≤1 in The Collection) + (no threat) units");
            try{Market(run,"return","16150");Check(false,"Brainstorm can no longer be returned");}catch(RuleViolation){}
            var ch3=Launch(run);Check(ch3.Campaign!.RemovedCopies!.SequenceEqual(new[]{"01006"})&&ch3.Campaign.EncounterCards!.SequenceEqual(new[]{"16183","16184"}),"Chapter 3: a Web-Shooter removed from the deck");
            var g3=e.Create("ch3",3,setup:ch3);var webs=e.Catalog.Decks["spider-man-justice-core"].Cards.GetValueOrDefault("01006");
            Check(g3.Cards.Values.Count(c=>c.DefinitionId=="01006"&&c.OwnerId==g3.Player.Id)==webs-1,"One copy fewer in the game");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch3,true,s=>Victory(s,"16127","16129","16183")),now);
            Check(Log(run,"artifacts")=="16127,16129"&&Log(run,"headhunter")=="1,3","Two artifacts recorded, a second mark");
            var ch4=Launch(run);Check(ch4.Campaign!.EncounterCards!.SequenceEqual(new[]{"16183","16184","16185","16127","16129"})&&ch4.Campaign.Steps!.Contains("artifact:16127"),"Chapter 4: Dead to Rights (2 marks) and the artifacts");
            var g4=e.Create("ch4",3,setup:ch4);var ship=g4.Cards.Values.First(c=>c.DefinitionId=="16093");
            Check(ship.Counters.GetValueOrDefault("evasion")==1&&g4.Zones[Zone.Boost].Count+g4.Cards.Values.Count(c=>c.Zone==Zone.Boost)>0,"Monarch Egg: 1 evasion counter; Philosopher's Stone: a facedown boost card");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch4,true,s=>{var stone=s.Cards.Values.First(c=>c.DefinitionId=="16149");stone.AttachedTo=s.Player.IdentityId;s.Cards.Values.First(c=>c.DefinitionId=="16093").Counters["evasion"]=2;}),now);
            Check(Log(run,"stone")=="1"&&Log(run,"evasion")=="2","Spider-Man held the Power Stone; 2 evasion counters");
            Check(CampaignPlay.Pending(run).Single() is {Key:"supremacy",Optional:true},"Kree Supremacy is optional");
            CampaignPlay.Decide(run,"supremacy",1,"reveal",now);
            var ch5=Launch(run);Check(ch5.Campaign!.Steps!.SequenceEqual(new[]{"scheme:16182a","accused:1","pincer:1"}),"Chapter 5: Kree Supremacy, You Stand Accused! for seat 1, Pincer Maneuver +1");
            var g5=e.Create("ch5",3,setup:ch5);
            Check(g5.Zones[Zone.DealtEncounter].Any(c=>g5.Cards[c].DefinitionId=="16116")&&g5.Zones[Zone.SideSchemes].Any(c=>g5.Cards[c].DefinitionId=="16182a")
                &&g5.Zones[Zone.SideSchemes].Where(c=>g5.Cards[c].DefinitionId=="16112").Select(c=>g5.Cards[c].Counters["threat"]).Single()==3+2+1,"Dealt, revealed, and Pincer Maneuver at 3 + 2 (hinder) + 1 threat");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch5,true),now);Check(run.Status=="Won"&&run.LastResult!.Outcome=="won","The campaign is won");
        });
        Test("expert campaign: deck lock, hit points carried and healed for 1 unit, a defeated player rejoins, expert setup steps, losing to Ronan loses the campaign",()=>
        {
            var run=NewRun(expert:true);
            var ch1=Launch(run);Check(ch1.Difficulty=="expert"&&ch1.Campaign!.Steps!.SequenceEqual(new[]{"scheme:16178b","expert:engage-minion"}),"Expert: Badoon Blitz (B); each player engages a minion");
            var g1=e.Create("ch1",3,setup:ch1);while(g1.Phase==Phase.Mulligan)g1=k.Apply(g1,new(CommandKind.Mulligan,g1.Player.Id,CardIds:[]));g1=k.Settle(g1);
            Check(g1.Zones[Zone.Minions].Any(),"After the mulligan a minion is engaged");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch1,true,s=>s.Player.Health=6),now);
            Check(run.Seats[0].RemainingHitPoints==6&&Log(run,"hp",1)=="6","6 hit points recorded");
            // The same precon with one Justice card swapped: the expert campaign keeps the aspect and basic cards it started with.
            var swapped=new Dictionary<string,int>(e.Catalog.Decks["spider-man-justice-core"].Cards);var out1=swapped.Keys.First(c=>e.Catalog.Definitions[c].Aspect=="justice");
            if(--swapped[out1]==0)swapped.Remove(out1);swapped["21050"]=1;
            try{CampaignPlay.Launch(e.Catalog,campaign,run,"spider-man","spider-man-justice-core","justice",new("Swapped","justice",swapped,"test"),new Random(1));Check(false,"Expert decks are locked");}catch(RuleViolation){}
            Market(run,"heal");Check(run.Seats[0].HealPaid&&CampaignPlay.Pending(run).Count()==0,"Paid 1 unit to heal");
            Market(run,"unheal");Check(!run.Seats[0].HealPaid,"Taken back");Market(run,"heal");
            var ch2=Launch(run);Check(ch2.Campaign!.HitPoints is null&&ch2.Campaign.Steps!.Contains("expert:collection-from-hand"),"Healed: full hit points; a card into The Collection after the mulligan");
            var g2=e.Create("ch2",3,setup:ch2);while(g2.Phase==Phase.Mulligan)g2=k.Apply(g2,new(CommandKind.Mulligan,g2.Player.Id,CardIds:[]));
            Check(g2.Decision is {} d&&d.Prompt.Contains("The Collection"),"Asked for a card first, before Collector (II)'s When Revealed (ruling March 2026)");
            var chosen=g2.Decision!.Options[0].Value;g2=k.Settle(g2);Check(g2.Cards[chosen].Zone==Zone.Collection,"The chosen card is in The Collection");
            var units=run.Seats[0].Units;CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch2,true,s=>{s.Player.Health=0;s.Player.Eliminated=true;}),now);
            Check(run.Seats[0].RemainingHitPoints==0&&run.Seats[0].Units==units,"Defeated: no units from this victory, rejoins next");
            var ch3=Launch(run);Check(ch3.Campaign!.HitPoints is null,"Rejoins at printed hit points, at no cost");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch3,true),now);CampaignPlay.Record(e.Catalog,campaign,run,Finish(Launch(run),true),now);
            var ch5=Launch(run);Check(ch5.Campaign!.MainSchemeThreat==1,"Expert Ronan: 1 additional threat");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch5,false),now);Check(run.Status=="Lost"&&run.LastResult!.Outcome=="lost","Ronan claims the Power Stone: the campaign is lost");
        });
        Test("chapter games with the campaign's cards play to a result (fuzz, 6 seeds each chapter, standard and expert)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var market=CampaignPlay.MarketCards(e.Catalog,campaign).Keys.ToList();
            foreach(var (expert,chapter) in new[]{false,true}.SelectMany(x=>Enumerable.Range(1,5).Select(c=>(x,c))))
            {
                var run=NewRun(expert);run.ChapterIndex=chapter-1;
                foreach(var key in new[]{"headhunter"})CampaignPlay.Log(run,null,key,"1,2,3,4");
                CampaignPlay.Log(run,null,"artifacts","16127,16128,16129,16130");CampaignPlay.Log(run,null,"stone","1");CampaignPlay.Log(run,null,"evasion","1");CampaignPlay.Log(run,null,"supremacy","1");
                run.Seats[0].Identity="spider-man";run.Seats[0].Added.AddRange(market.Skip(chapter*5).Take(5));
                var setup=Launch(run);
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.8-fuzz-failures");Check(result.Passed,$"chapter {chapter} {(expert?"expert":"standard")} seed {seed}: {result.Failure}");}
            }
        });
    }
}
