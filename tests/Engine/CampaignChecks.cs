using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// G2: campaign mode for The Rise of Red Skull — the Setup and Permanent keywords, the Hydra Campaign and Expert
// Campaign cards, and a run through all five chapters (rulebook Campaign Instructions).
static class CampaignChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("G2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Settle(GameState s)=>k.Settle(Fresh(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        var campaign=CampaignPlay.Load(".").Single(c=>c.Id=="rise-of-red-skull");
        var now=new DateTime(2026,9,30,12,0,0,DateTimeKind.Utc);
        GameSetup With(Dictionary<string,int> added,string scenario="rhino",string modules="bomb_scare")=>new("spider-man","spider-man-justice-core",scenario,"standard",[modules],null,new CampaignSetup("rise-of-red-skull",2,added));
        GameState Start(Dictionary<string,int> added,bool hero=true){var s=k.Start(With(added),7,hero);s.MainScheme.Limit=100;return s;}
        string In(GameState s,string code)=>s.Cards.Values.Single(c=>c.DefinitionId==code).Id;

        Test("Setup and Permanent: campaign cards begin the game in play; a Basic Condition adds hit points and a stat; it cannot be discarded",()=>
        {
            var plain=k.Start(GameSetup.Default,7,true);
            var s=Start(new(){["04159a"]=1,["04155"]=1});
            Check(s.Zones[Zone.Upgrades].Contains(In(s,"04159a"))&&s.Zones[Zone.Upgrades].Contains(In(s,"04155")),"Both begin in play");
            Check(s.Player.MaxHealth==plain.Player.MaxHealth+2&&s.Player.Health==s.Player.MaxHealth,"+2 hit points, at full health");
            Check(e.Value(s,s.Player.IdentityId,Stat.Thwart)==e.Value(plain,plain.Player.IdentityId,Stat.Thwart)+1,"+1 THW in hero form");
            var cond=In(s,"04159a");
            s.Queue.Insert(0,new Effect(EffectKind.Discard,s.Player.IdentityId,cond));s.Acknowledgment=new(NextId(s),"Test","Staged",[]);s=k.Ack(Fresh(s));
            Check(s.Zones[Zone.Upgrades].Contains(cond),"Permanent: not discarded");
            var r=Start(new(){["04162a"]=1},hero:false);var plainAe=k.Start(GameSetup.Default,7,false);
            Check(e.Value(r,r.Player.IdentityId,Stat.Recovery)==e.Value(plainAe,plainAe.Player.IdentityId,Stat.Recovery)+1&&r.Player.MaxHealth==plainAe.Player.MaxHealth+4,"Recovery: +4 hit points, +1 REC in alter-ego");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("TECH upgrades: each Hero Action discards the card, logs its removal from the campaign and resolves",()=>
        {
            var a=Start(new(){["04155"]=1});a.Player.Health-=6;a.Cards[a.Player.IdentityId].Ready=false;var hp=a.Player.Health;
            a=Settle(Apply(a,new(CommandKind.UseAbility,a.Player.Id,In(a,"04155"))));
            Check(a.Cards[a.Player.IdentityId].Ready&&a.Player.Health==hp+5&&a.Events.Any(x=>x.Kind=="CampaignRemove"),"Adrenal Stims: ready and heal 5; logged");
            var t=Start(new(){["04156"]=1});var hand=t.Zones[Zone.Hand].Count;t=Settle(Apply(t,new(CommandKind.UseAbility,t.Player.Id,In(t,"04156"))));Check(t.Zones[Zone.Hand].Count==hand+5,"Tactical Scanner: draw 5");
            var tp=Start(new(){["04157"]=1});tp=Apply(tp,new(CommandKind.UseAbility,tp.Player.Id,In(tp,"04157")));var ally=tp.Decision!.Options[0].Value;tp=Settle(k.Choose(Fresh(tp),ally));
            Check(tp.Zones[Zone.Allies].Contains(ally)&&tp.Cards[ally].Status.Tough==1,"Emergency Teleporter: ally in play, tough");
            var lc=Start(new(){["04158"]=1});var m=k.Put(lc,"01101",Zone.Minions);var vh=lc.Villain.Health;lc=Settle(Apply(lc,new(CommandKind.UseAbility,lc.Player.Id,In(lc,"04158"))));
            Check(lc.Villain.Health==vh-5&&lc.Cards[m].Zone!=Zone.Minions,"Laser Cannon: 5 to the villain and each engaged minion");
            var ae=Start(new(){["04156"]=1},hero:false);Check(!e.CanUseAbility(ae,In(ae,"04156")),"Hero form only");
        });
        Test("Improved Conditions draw after their trigger; Expert Campaign obligations enter play when drawn and are discarded by their Alter-Ego Action",()=>
        {
            var t=Start(new(){["04159b"]=1});var side=k.Put(t,"01107",Zone.SideSchemes);t.Cards[side].Counters["threat"]=1;var hand=t.Zones[Zone.Hand].Count;
            t=Apply(t,new(CommandKind.Thwart,t.Player.Id,TargetId:side));t=k.Settle(Fresh(t),choose:st=>st.Decision!.Options.Any(o=>o.Value=="draw")?"draw":null);
            Check(t.Zones[Zone.Hand].Count==hand+1&&!t.Cards[In(t,"04159b")].Ready,"Improved Thwart: draw after defeating a side scheme");
            var r=Start(new(){["04162b"]=1},hero:false);r.Player.Health-=3;var rh=r.Zones[Zone.Hand].Count;
            r=Apply(r,new(CommandKind.Recover,r.Player.Id));r=k.Settle(Fresh(r),choose:st=>st.Decision!.Options.Any(o=>o.Value=="draw")?"draw":null);Check(r.Zones[Zone.Hand].Count==rh+1,"Improved Recovery: draw after recovering");
            var o=Start(new(){["04165"]=1},hero:false);var ob=In(o,"04165");Move(o,ob,Zone.PlayerDeck);o.Zones[Zone.PlayerDeck].Remove(ob);o.Zones[Zone.PlayerDeck].Insert(0,ob);
            var hs=e.HandSize(o);var before=o.Zones[Zone.Hand].Count;
            o.Queue.Insert(0,new Effect(EffectKind.Draw,o.Player.IdentityId,Amount:1));o.Acknowledgment=new(NextId(o),"Test","Staged",[]);o=k.Ack(Fresh(o));
            Check(o.Zones[Zone.Supports].Contains(ob)&&o.Zones[Zone.Hand].Count==before&&e.HandSize(o)==hs-1,"Martial Law: drawn into play, not replaced; hand size -1");
            k.Put(o,"01088",Zone.Hand);Check(e.CanUseAbility(o,ob),"Its Alter-Ego Action is available");
            var dealt=o.Zones[Zone.DealtEncounter].Count;o=Apply(o,new(CommandKind.UseAbility,o.Player.Id,ob));o=Settle(Apply(o,new(CommandKind.PlayCard,o.Player.Id,ob,CardIds:[o.Zones[Zone.Hand].First(c=>e.Definition(o,c).Id=="01088")])));
            Check(o.Cards[ob].Zone==Zone.PlayerDiscard&&o.Zones[Zone.DealtEncounter].Count==dealt+1,"Discarded after dealing an encounter card and spending energy");
            var p=Start(new(){["04166"]=1});var prop=In(p,"04166");Move(p,prop,Zone.Supports);var atk=e.Value(p,p.Player.IdentityId,Stat.Attack);
            Check(atk==e.Definition(p,p.Player.IdentityId).Attack-1,"Anti-Hero Propaganda: -1 ATK");
        });

        // A chapter game's final state: a real game of the chapter's setup, ended as the test needs.
        GameState Finish(GameSetup setup,bool won,Action<GameState>? stage=null){var s=e.Create("chapter",11,setup:setup);stage?.Invoke(s);s.Phase=Phase.GameOver;s.Result=won?"Victory":"Defeat";s.Queue.Clear();return s;}
        CampaignRun NewRun(bool expert=false)=>CampaignPlay.Start(e.Catalog,campaign,1,"Test run",expert,1,0,now);
        GameSetup Launch(CampaignRun run,string identity="spider-man",string deck="spider-man-justice-core")=>CampaignPlay.Launch(e.Catalog,campaign,run,identity,deck,"justice",null,new Random(1));
        void Decide(CampaignRun run,string key,string? value)=>CampaignPlay.Decide(run,key,1,value,now);

        Test("A standard run through all five chapters: TECH choice, Experimental attachments, delay, Condition, rescued allies, Hydra Prison, Red Skull's threat, victory",()=>
        {
            var run=NewRun();
            var ch1=Launch(run);Check(ch1.Scenario=="crossbones"&&ch1.Modules.SequenceEqual(new[]{"hydra_assault","weap_master","legions_of_hydra"})&&ch1.Campaign!.Chapter==1,"Chapter 1: Crossbones with its recommended sets");
            Check(run.Log.Any(l=>l.Key=="identity"&&l.Value=="spider-man"),"The identity is recorded");
            // A loss replays the chapter.
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch1,won:false),now);Check(run.ChapterIndex==0&&run.Attempts==1&&run.LastResult!.Outcome=="replay","Lost: replay with no penalty");
            var won1=Finish(Launch(run),true,s=>{var laser=s.Cards.Values.First(c=>c.DefinitionId=="04072");laser.Pile=null;});
            CampaignPlay.Record(e.Catalog,campaign,run,won1,now);
            Check(run.ChapterIndex==1&&run.Attempts==1&&run.LastResult!.Outcome=="advanced"&&run.Log.Single(l=>l.Key=="experimental").Value=="04072","Laser Rifle recorded as having entered play; a win is not an attempt");
            Check(CampaignPlay.Pending(run).Single().Key=="tech","A TECH upgrade to choose");
            try{Launch(run);Check(false,"Launch waits for the choice");}catch(RuleViolation){}
            // A decision may change or be taken back until the next chapter launches, which applies it.
            Decide(run,"tech","04155");Decide(run,"tech",null);Check(CampaignPlay.Required(run).Any()&&run.Seats[0].Added.Count==0,"Taken back: still to decide");
            Decide(run,"tech","04156");Check(run.Seats[0].Added.Count==0,"Not applied before the launch");
            try{Launch(run,"hulk","hulk-aggression");Check(false,"The identity is fixed");}catch(RuleViolation){}
            var ch2=Launch(run);Check(run.Seats[0].Added.SequenceEqual(new[]{"04156"})&&run.Choices.Count==0,"Tactical Scanner added at the launch");Check(ch2.Scenario=="absorbing-man"&&ch2.Campaign!.EncounterCards!.SequenceEqual(new[]{"04072"})&&ch2.Campaign.AddedCards!["04156"]==1,"Chapter 2: Laser Rifle shuffled in, Tactical Scanner added");
            var g2=e.Create("ch2",3,setup:ch2);Check(g2.Zones[Zone.EncounterDeck].Any(c=>g2.Cards[c].DefinitionId=="04072")&&g2.Zones[Zone.Upgrades].Any(c=>g2.Cards[c].DefinitionId=="04156"),"The Laser Rifle is in the encounter deck; Tactical Scanner begins in play");
            Check(g2.Events.Any(x=>x.Message=="Laser Rifle shuffled into the encounter deck."),"The game log says so, as live");
            var won2=Finish(ch2,true,s=>s.Cards[s.MainScheme.CardId].Counters["delay"]=4);
            CampaignPlay.Record(e.Catalog,campaign,run,won2,now);Check(run.Log.Single(l=>l.Key=="delay").Value=="4","Four delay counters recorded");
            Check(run.LastResult!.DeckChanges.Any(d=>d.Kind=="added"&&d.Card=="04156")&&run.Log.Single(l=>l.Key=="tech").Label=="Tactical Scanner","As live: the chapter the TECH upgrade was played in reports it added; the log names the card chosen");
            Check(CampaignPlay.Pending(run).Single() is {Key:"condition",Optional:true} c&&c.Options.Count==4,"An optional Basic Condition");
            Decide(run,"condition","04161a");
            var ch3=Launch(run);var won3=Finish(ch3,true,s=>{var ally=s.Cards.Values.First(c=>c.DefinitionId=="04100");s.Cards[ally.Id]=ally with{OwnerId=s.Player.Id};});
            CampaignPlay.Record(e.Catalog,campaign,run,won3,now);Check(run.Seats[0].Added.Contains("04100")&&run.Log.Any(l=>l.Key=="rescued"&&l.Value=="04100"),"Rescued Elektra added to the deck");
            var ch4=Launch(run);Check(ch4.Campaign!.AddedCards!.ContainsKey("04100")&&ch4.Campaign.AddedCards.ContainsKey("04161a"),"Chapter 4 deck: Elektra and the Defense Upgrade");
            var won4=Finish(ch4,true,s=>{foreach(var p in s.Zones[Zone.SideSchemes].Where(c=>s.Cards[c].DefinitionId=="04122").ToArray())Move(s,p,Zone.Removed);s.Player.Form=Form.Hero;});
            CampaignPlay.Record(e.Catalog,campaign,run,won4,now);
            Check(!CampaignPlay.Pending(run).Any()&&run.Seats[0].Added.Contains("04161b")&&run.LastResult!.DeckChanges.Any(d=>d.Kind=="added"&&d.Card=="04161b")&&run.Log.Single(l=>l.Key=="condition").Value=="04161b",
                "Hydra Prison gone, in hero form: the Condition improves at once, as live");
            var ch5=Launch(run);Check(run.Seats[0].Added.Contains("04161b")&&!run.Seats[0].Added.Contains("04161a")&&ch5.Campaign!.AddedCards!.ContainsKey("04161b"),"Improved Defense Upgrade replaces the Basic side");Check(ch5.Scenario=="red-skull"&&ch5.Campaign!.MainSchemeThreat==4,"Red Skull: 4 threat from the delay counters");
            var g5=e.Create("ch5",3,setup:ch5);Check(g5.MainScheme.Threat==e.Catalog.Definitions[g5.Cards[g5.MainScheme.CardId].DefinitionId].BaseThreat+4,"The threat is placed at setup");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch5,true),now);Check(run.Status=="Won"&&run.Completed&&run.LastResult!.Outcome=="won","The campaign is won");
        });
        Test("Zola: Hydra Prison still in play bans its allies from the campaign; an engaged player is recorded",()=>
        {
            var run=NewRun();run.ChapterIndex=3;run.Seats[0].Identity="spider-man";
            var ch4=Launch(run);var won=Finish(ch4,true,s=>{k.Put(s,"01101",Zone.Minions);});
            CampaignPlay.Record(e.Catalog,campaign,run,won,now);
            Check(run.Seats[0].Banned.SequenceEqual(new[]{"01002"})&&run.Log.Any(l=>l.Key=="engaged"&&l.Value=="1"),"Black Cat banned; engaged recorded (1, as live)");
            var ch5=Launch(run);Check(ch5.Campaign!.RemovedCards!.SequenceEqual(new[]{"01002"}),"Black Cat is left out of the deck");
            var g5=e.Create("ch5",3,setup:ch5);Check(!g5.Cards.Values.Any(c=>c.DefinitionId=="01002"),"Not in the chapter 5 game");
        });
        Test("Expert campaign: hit points carry over, an obligation heals to full, the used TECH upgrade leaves the log, losing Red Skull loses the campaign",()=>
        {
            var run=NewRun(expert:true);run.Seats[0].Added.Add("04155");
            var ch1=Launch(run);var won=Finish(ch1,true,s=>{s.Player.Health=6;Emit(s,"CampaignRemove","Adrenal Stims is removed from the campaign log.",s.Cards.Values.First(c=>c.DefinitionId=="04155").Id);});
            CampaignPlay.Record(e.Catalog,campaign,run,won,now);
            Check(run.Seats[0].RemainingHitPoints==6&&!run.Seats[0].Added.Contains("04155"),"6 hit points recorded; the used Adrenal Stims removed");
            Check(run.Log.Single(l=>l.Key=="removed").Label=="Adrenal Stims","As live: logged as removed from the campaign log");
            Check(CampaignPlay.Pending(run).Select(c=>c.Key).Order().SequenceEqual(new[]{"heal","tech"}),"TECH choice and the expert heal offer");
            Check(CampaignPlay.Required(run).Single().Key=="tech","Only the TECH choice is required");
            // An undecided heal offer is declined: chapter 2 starts at 6 hit points.
            var run2=NewRun(expert:true);var w=Finish(Launch(run2),true,s=>s.Player.Health=6);CampaignPlay.Record(e.Catalog,campaign,run2,w,now);Decide(run2,"tech","04155");
            var g2=e.Create("x",1,setup:Launch(run2));Check(g2.Player.Health==6,"Declined: 6 hit points");
            var run3=NewRun(expert:true);var w3=Finish(Launch(run3),true,s=>s.Player.Health=6);CampaignPlay.Record(e.Catalog,campaign,run3,w3,now);Decide(run3,"tech","04155");Decide(run3,"heal","heal");
            var g3=e.Create("y",1,setup:Launch(run3));
            Check(run3.Seats[0].Added.Any(c=>new[]{"04163","04164","04165","04166"}.Contains(c))&&run3.Seats[0].RemainingHitPoints is null,"An expert obligation added");Check(g3.Player.Health==g3.Player.MaxHealth,"Healed to full");
            var red=NewRun(expert:true);red.ChapterIndex=4;red.Seats[0].Identity="spider-man";CampaignPlay.Record(e.Catalog,campaign,red,Finish(Launch(red),false),now);
            Check(red.Status=="Lost"&&red.LastResult!.Outcome=="lost","Red Skull conquers the world");
            var std=NewRun();std.ChapterIndex=4;std.Seats[0].Identity="spider-man";CampaignPlay.Record(e.Catalog,campaign,std,Finish(Launch(std),false),now);Check(std.Status=="Active","Standard: replay");
        });
        // M1.6: multi-handed campaign runs.
        void Test6(string name,Action run)=>tests.Add(("M1.6 "+name,()=>{run();return Task.CompletedTask;}));
        GameSetup LaunchSeats(CampaignRun run,params (string Identity,string Deck,string Aspect)[] seats)=>CampaignPlay.Launch(e.Catalog,campaign,run,seats.Select(x=>new CampaignLaunchSeat(x.Identity,x.Deck,x.Aspect,null)).ToList(),new Random(1));
        var spidey=("spider-man","spider-man-justice-core","justice");var shulk=("she-hulk","she-hulk-aggression-core","aggression");
        Test6("a multi-handed run: seats fixed by the first chapter, each player's choices, deck changes and rescued allies",()=>
        {
            var run=NewRun();
            var setup=LaunchSeats(run,spidey,shulk);
            Check(run.Seats.Count==2&&run.Seats.Select(x=>x.Identity).SequenceEqual(new[]{"spider-man","she-hulk"})&&setup.Seats is {Count:1},"Two seats: Spider-Man first, She-Hulk second");
            Check(run.Log.Count(l=>l.Key=="identity")==2,"Each player records their identity");
            var game=e.Create("c1",3,setup:setup);Check(game.Players.Count==2,"A two-player chapter game");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(setup,true),now);
            Check(CampaignPlay.Required(run).Select(c=>(c.Key,c.Seat)).Order().SequenceEqual(new[]{("tech",1),("tech",2)}),"A TECH choice for each player");
            CampaignPlay.Decide(run,"tech",1,"04156",now);
            try{CampaignPlay.Decide(run,"tech",2,"04156",now);Check(false,"Two players cannot take the same TECH upgrade");}catch(RuleViolation){}
            CampaignPlay.Decide(run,"tech",2,"04158",now);
            try{LaunchSeats(run,shulk,spidey);Check(false,"The seats keep their heroes");}catch(RuleViolation){}
            try{LaunchSeats(run,spidey);Check(false,"The seats stay");}catch(RuleViolation){}
            var ch2=LaunchSeats(run,spidey,shulk);
            Check(run.Seats[0].Added.SequenceEqual(new[]{"04156"})&&run.Seats[1].Added.SequenceEqual(new[]{"04158"}),"Each seat's own TECH upgrade");
            var g2=e.Create("c2",3,setup:ch2);
            Check(g2.ZonesOf(0)[Zone.Upgrades].Any(c=>g2.Cards[c].DefinitionId=="04156")&&g2.ZonesOf(1)[Zone.Upgrades].Any(c=>g2.Cards[c].DefinitionId=="04158"),"Each begins in its own player's play area");
            Check(e.Checkpoint(g2)==e.Checkpoint(Fresh(g2)),"Checkpoint roundtrip");
            // Chapter 3: an ally rescued by player 2 joins seat 2's deck.
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch2,true),now);CampaignPlay.Decide(run,"condition",1,"none",now);CampaignPlay.Decide(run,"condition",2,"none",now);
            var ch3=LaunchSeats(run,spidey,shulk);
            var won3=Finish(ch3,true,x=>{var id=NextId(x);x.Cards[id]=new(id,"04100",x.Players[1].Id,Zone.Removed);x.StoredZones[Zone.Removed].Add(id);});
            Check(e.Catalog.Definitions["04100"].Traits.Contains("Captive"),"04100 is a Captive ally");
            CampaignPlay.Record(e.Catalog,campaign,run,won3,now);
            Check(run.Seats[1].Added.Contains("04100")&&!run.Seats[0].Added.Contains("04100"),"The rescued ally joins player 2's deck");
        });
        Test6("expert: a player defeated while their teammates win heals with an obligation from their own set to rejoin",()=>
        {
            var run=NewRun(expert:true);var setup=LaunchSeats(run,spidey,shulk);
            var won=Finish(setup,true,x=>{x.Players[0].Health=5;x.Players[1].Health=0;x.Players[1].Eliminated=true;});
            CampaignPlay.Record(e.Catalog,campaign,run,won,now);
            Check(run.Seats[0].RemainingHitPoints==5&&run.Seats[1].RemainingHitPoints==0,"Hit points recorded for each seat; the defeated player at 0");
            Check(CampaignPlay.Required(run).Any(c=>c.Key=="tech"&&c.Seat==1)&&!CampaignPlay.Pending(run).Any(c=>c.Key=="tech"&&c.Seat==2),"The defeated player takes no part in the victory steps");
            Check(CampaignPlay.Required(run).Any(c=>c.Key=="heal"&&c.Seat==2)&&CampaignPlay.Pending(run).Any(c=>c.Key=="heal"&&c.Seat==1&&c.Optional),"Healing is required to rejoin, optional for the other player");
            CampaignPlay.Decide(run,"tech",1,"04156",now);CampaignPlay.Decide(run,"heal",2,"heal",now);
            var g=e.Create("x2",1,setup:LaunchSeats(run,spidey,shulk));
            Check(run.Seats[1].Added.Count(c=>new[]{"04163","04164","04165","04166"}.Contains(c))==1&&g.Players[1].Health==AsPlayer(g,1,()=>g.Player.MaxHealth),"Player 2 rejoins at full hit points with one obligation");
            Check(g.Players[0].Health==5,"Player 1 keeps 5 hit points");
        });
        Test("Conceding ends the game in defeat at any point, and a conceded chapter replays",()=>
        {
            var run=NewRun();var g=e.Create("concede",5,setup:Launch(run));
            var t=e.Apply(g,new(CommandKind.Concede,g.Player.Id));Check(t.Accepted&&t.State.Phase==Phase.GameOver&&t.State.Result=="Defeat","Conceded during the mulligan");
            Check(!e.Apply(t.State,new(CommandKind.Concede,g.Player.Id)).Accepted,"Not twice");
            CampaignPlay.Record(e.Catalog,campaign,run,t.State,now);Check(run.LastResult!.Outcome=="replay"&&run.ChapterIndex==0,"Replay");
        });
        Test("Chapter games with campaign cards play to a result (fuzz, 10 seeds each chapter)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var added=new Dictionary<string,int>{["04155"]=1,["04156"]=1,["04157"]=1,["04158"]=1,["04161b"]=1,["04164"]=1,["04166"]=1,["04100"]=1};
            foreach(var chapter in campaign.Chapters)
            {
                var scenario=e.Catalog.Scenarios[chapter.Scenario];
                var setup=new GameSetup("spider-man","spider-man-justice-core",chapter.Scenario,"standard",[..scenario.DefaultModules],null,new CampaignSetup("rise-of-red-skull",1,added,["04072","04074"],2,18,true));
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/g2-fuzz-failures");Check(result.Passed,$"{chapter.Id} seed {seed}: {result.Failure}");}
            }
        });
    }
}
