using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C10.8: The Mad Titan's Shadow campaign. Rules: the rulebook's Campaign mode rules, Expert campaign rules and each
// scenario's Campaign instructions (docs/rules/mad-titans-shadow-rules.md); the campaign set (21180–21193) and Odin's King
// side (21139b).
static class MadTitanCampaignChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C10.8 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        var campaign=CampaignPlay.Load(".").Single(c=>c.Id=="mad-titans-shadow");
        var now=new DateTime(2026,10,21,12,0,0,DateTimeKind.Utc);
        GameState Start(string scenario="ebony-maw",string module="black_order",bool hero=true,string identity="spider-man",string deck="spider-man-justice-core")
        {var s=k.Start(new GameSetup(identity,deck,scenario,"standard",[module]),7,hero);s.MainScheme.Limit=100;return s;}
        string Scheme(GameState s,string code,int threat=1){var id=k.Put(s,code,Zone.SideSchemes);s.Cards[id].Counters["threat"]=threat;return id;}
        GameState Clear(GameState s,string scheme,string? take=null)=>Settle(Run(s,new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,scheme,s.Cards[scheme].Counters["threat"])),take);
        string? Of(GameState s,string code,Zone zone)=>s.Cards.Values.FirstOrDefault(c=>c.DefinitionId==code&&c.Zone==zone)?.Id;
        GameState Finish(GameSetup setup,bool won,Action<GameState>? stage=null){var s=e.Create("chapter",11,setup:setup);stage?.Invoke(s);s.Phase=Phase.GameOver;s.Result=won?"Victory":"Defeat";s.Queue.Clear();return s;}
        CampaignRun NewRun(bool expert=false)=>CampaignPlay.Start(e.Catalog,campaign,1,"Test run",expert,1,expert?1:0,now);
        GameSetup Launch(CampaignRun run,string identity="spider-man",string deck="spider-man-justice-core",string aspect="justice")=>CampaignPlay.Launch(e.Catalog,campaign,run,identity,deck,aspect,null,new Random(1));
        string? Log(CampaignRun run,string key,int? seat=null)=>run.Log.FirstOrDefault(l=>l.Key==key&&l.Seat==seat)?.Value;
        string Created(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,"encounter",zone);s.Zones[zone].Add(id);return id;}
        void Flip(GameState s,string id,string face)=>s.Cards[id]=s.Cards[id] with {DefinitionId=face};
        GameState Mulligan(GameState s){while(s.Phase==Phase.Mulligan)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));return s;}

        Test("the campaign: five chapters in order, the campaign set and Odin's King side supported, losing to Loki in expert loses it",()=>
        {
            Check(campaign.Chapters.Select(c=>c.Scenario).SequenceEqual(new[]{"ebony-maw","tower-defense","thanos","hela","loki"}),"Chapters in order");
            Check(new[]{"21180a","21180b","21181","21182b","21185","21187b","21189b","21193"}.All(e.Catalog.Supported.Contains),"The campaign set is supported");
            Check(campaign.Chapters.All(c=>c.Prologue.Length>100&&c.SetupInstructions.Count>0&&c.VictoryInstructions.Count>0),"Each chapter has the rulebook's prologue and instructions");
        });
        Test("Secure the Landing Pad flips to Cosmo; Security Breach takes a random card and gives it back; Save the Shawarma Place flips to Black Swan",()=>
        {
            var s=Start();var pad=Scheme(s,"21180a");s=Clear(s,pad);
            Check(s.Cards[pad].DefinitionId=="21180b"&&s.Zones[Zone.Allies].Contains(pad)&&s.Cards[pad].ControllerId==s.Players[s.FirstPlayer].Id,"Cosmo is in play under the first player's control");
            s=Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,pad,5)));Check(s.Cards[pad].Zone==Zone.Removed,"Cosmo leaving play is removed from the game");
            var b=Start();var hand=b.Zones[Zone.Hand].Count;var breach=k.Put(b,"21181",Zone.EncounterDeck);b=Settle(e.RevealEncounter(Fresh(b),breach));
            var held=b.Zones[Zone.Captured].Where(c=>b.Cards[c].AttachedTo==breach).ToList();
            Check(b.Zones[Zone.SideSchemes].Contains(breach)&&held.Count==1&&b.Zones[Zone.Hand].Count==hand-1&&b.Cards[breach].Counters["threat"]==2+2,"Security Breach: a random card facedown on it, 2 + 2 (hinder) threat");
            b=Clear(b,breach);Check(b.Cards[breach].Zone==Zone.VictoryDisplay&&b.Zones[Zone.Hand].Contains(held[0]),"Defeated: the card returns to its owner's hand; Victory 2");
            var w=Start();var place=Scheme(w,"21182a");var deck=w.Zones[Zone.PlayerDeck].Count;hand=w.Zones[Zone.Hand].Count;w=Clear(w,place);
            Check(w.Zones[Zone.PlayerDeck].Count==deck+1&&w.Zones[Zone.PlayerDeck].Any(c=>w.Cards[c].DefinitionId=="21183"),"Shawarma shuffled into the deck");
            Check(w.Cards[place].DefinitionId=="21182b"&&w.Zones[Zone.Minions].Contains(place)&&w.Cards[place].Status.Tough==1&&w.Zones[Zone.Hand].Count==hand-1,"Black Swan engages the first player with a tough card; 1 card discarded");
        });
        Test("Hack Sanctuary's Computer: a card searched to hand, then Defensive Protocols; two crash counters give System Shock; System Shock's rules",()=>
        {
            var s=Start("thanos","black_order");var hack=Scheme(s,"21184a");var wanted=k.Put(s,"01088",Zone.PlayerDiscard);s=Clear(s,hack,take:wanted);
            Check(s.Zones[Zone.Hand].Contains(wanted)&&s.Cards[hack].DefinitionId=="21184b"&&s.Zones[Zone.SideSchemes].Contains(hack)&&s.Cards[hack].Counters["threat"]==2+2,"Searched to hand; Defensive Protocols with 2 + 2 threat");
            s=Settle(k.EndTurn(Fresh(s)));Check(s.Cards[hack].Counters.GetValueOrDefault("crash")==1,"The player phase ended: 1 crash counter");s=Settle(k.EndTurn(Fresh(s)));
            var shock=Of(s,"21185",Zone.Hand);Check(shock is not null&&s.Cards[hack].Zone==Zone.Removed,"System Shock added to the hand; Defensive Protocols removed from the game");
            Check(!e.Discardable(s,shock!)&&!e.LegalActions(s).Any(a=>a.Kind==CommandKind.DiscardCard&&a.SourceId==shock),"It cannot be chosen to be discarded");
            Check(!e.CanPlay(s,shock!,out _),"Hero form: its alter-ego action is not available");
            var a=Start("thanos","black_order",hero:false);var shock2=k.Put(a,"21185",Zone.Hand);var phys=k.Put(a,"01090",Zone.Hand);var mental=k.Put(a,"01089",Zone.Hand);
            Check(e.CanPlay(a,shock2,out var why),"Alter-ego: spend a mental resource → remove it: "+why);
            a=Apply(a,new(CommandKind.InitiatePlay,a.Player.Id,SourceId:shock2));
            var refused=e.Apply(Fresh(a),new(CommandKind.PlayCard,a.Player.Id,SourceId:shock2,CardIds:[phys]));Check(!refused.Accepted,"A physical resource is refused");
            a=Settle(Apply(a,new(CommandKind.PlayCard,a.Player.Id,SourceId:shock2,CardIds:[mental])));Check(a.Cards[shock2].Zone==Zone.Removed&&GameEngine.CardsPlayedThisRound(a)==0,"Removed from the game; not a card played");
            var d=Start("thanos","black_order",hero:false);k.ClearHand(d);var drawn=k.Top(d,Zone.PlayerDeck,"21185");d=Settle(Run(d,new Effect(EffectKind.Draw,d.Player.IdentityId,Amount:1)));
            Check(d.Zones[Zone.Hand].Contains(drawn),"Drawn, it stays in hand (not put into play like an expert campaign obligation)");
        });
        Test("Find the Norn Stones, Norn Stone, Retrieve Odin's Armor and Odin's King side; Summoned Back",()=>
        {
            var s=Start("hela","legions_of_hel");var norn=Scheme(s,"21186a",3);            bool Thwartable(GameState x,string scheme)=>e.LegalActions(x).Any(a=>a.Kind==CommandKind.Thwart&&a.Targets?.Contains(scheme)==true);
            Check(!Thwartable(s,norn),"No threat can be removed while Hela is not Wounded");
            Flip(s,s.Villain.CardId,s.Cards[s.Villain.CardId].DefinitionId[..^1]+"b");s=Clear(s,norn);
            var stone=Of(s,"21187a",Zone.Upgrades);var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);
            Check(stone is not null&&s.Cards[norn].DefinitionId=="21186b"&&s.Zones[Zone.SideSchemes].Contains(norn),"Wounded: defeated; a Norn Stone in play; Retrieve Odin's Armor next");
            s.Cards[s.Player.IdentityId].Ready=false;s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:stone)));
            Check(s.Cards[s.Player.IdentityId].Ready&&s.Cards[stone!].DefinitionId=="21187b"&&e.Value(s,s.Player.IdentityId,Stat.Attack)==atk,"Norn Stone readies the hero and flips; still +1 ATK");
            s.Cards[s.Player.IdentityId].Ready=true;Check(!Thwartable(s,norn),"Odin's Armor: blocked while Odin is a captive");
            var odin=k.Find(s,"21139a");s.Cards[odin].AttachedTo=null;Move(s,odin,Zone.Allies);ZoneList(s,s.Cards[odin]).Remove(odin);s.Cards[odin]=s.Cards[odin] with {ControllerId=s.Player.Id};ZoneList(s,s.Cards[odin]).Add(odin);s.Cards[odin].Damage=2;
            s=Clear(s,norn);Check(s.Cards[norn].Zone==Zone.VictoryDisplay&&s.Cards[odin].DefinitionId=="21139b"&&s.Cards[odin].Damage==0,"Defeated with Odin controlled: Odin healed and on his King side");
            var t=Start("hela","legions_of_hel");var nemesis=t.Zones[Zone.SetAside].First(c=>e.Definition(t,c).Type=="minion"&&e.Definition(t,c).SetCode==e.Identity(t).NemesisSet);
            var summoned=k.Put(t,"21188",Zone.EncounterDeck);t=Settle(e.RevealEncounter(Fresh(t),summoned));Check(t.Zones[Zone.Minions].Contains(nemesis),"Summoned Back: the set-aside nemesis minion engages");
        });
        Test("Open the Dungeons: each player frees a Captive ally, then Jormungand on Loki, removed when Loki is defeated; the Asgardian allies",()=>
        {
            var s=Start("loki","enchantress");foreach(var code in new[]{"21190","21191","21192","21193"})Created(s,code,Zone.SetAside);
            var open=Scheme(s,"21189a");var health=s.Villain.MaxHealth;s=Clear(s,open,take:Of(s,"21192",Zone.SetAside));
            var hogun=Of(s,"21192",Zone.Allies);Check(hogun is not null&&s.Cards[open].DefinitionId=="21189b"&&s.Cards[open].AttachedTo==s.Villain.CardId&&s.Villain.MaxHealth==health+4,"Hogun freed; Jormungand gives Loki +4 hit points");
            Check(e.HasKeyword(s,hogun!,Keyword.Piercing),"Hogun's attacks gain piercing");
            s.Villain.Health=1;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,5)));
            Check(s.Cards[open].Zone==Zone.Removed,"Loki defeated: Jormungand is removed from the game");
            s=Start("loki","enchantress");var sif=k.Put(s,"21190",Zone.Allies);s.Cards[sif].Ready=false;k.Put(s,"01090",Zone.Hand);
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:sif));if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:sif,CardIds:s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Name=="Strength").Take(1).ToList()));
            Check(Settle(s).Cards[sif].Ready,"Lady Sif: spend a physical resource to ready");
        });
        Test("a standard run: the campaign pool carries Cosmo, Security Breach, Shawarma, Black Swan, System Shock, Norn Stone and Odin into later setups",()=>
        {
            var run=NewRun();
            var ch1=Launch(run);Check(ch1.Campaign!.EncounterCards!.SequenceEqual(new[]{"21181"})&&ch1.Campaign.Steps!.SequenceEqual(new[]{"scheme:21180a"}),"Chapter 1: Security Breach shuffled in, Secure the Landing Pad");
            var g1=e.Create("ch1",3,setup:ch1);Check(g1.Zones[Zone.SideSchemes].Any(c=>g1.Cards[c].DefinitionId=="21180a"&&g1.Cards[c].Counters["threat"]==2+1),"Secure the Landing Pad with 2 + 1 threat");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch1,true,s=>{Flip(s,s.Zones[Zone.SideSchemes].First(c=>s.Cards[c].DefinitionId=="21180a"),"21180b");s.MainScheme.CardId=k.Put(s,"21075b",Zone.MainScheme);}),now);
            Check(Log(run,"cosmo")=="1"&&Log(run,"breach")=="1","Cosmo and Security Breach added");
            var ch2=Launch(run);Check(ch2.Campaign!.EncounterCards!.SequenceEqual(new[]{"21181"})&&ch2.Campaign.Steps!.SequenceEqual(new[]{"scheme:21182a"}),"Chapter 2: Save the Shawarma Place; Security Breach again");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch2,true,s=>{Flip(s,s.Zones[Zone.SideSchemes].First(c=>s.Cards[c].DefinitionId=="21182a"),"21182b");var tower=s.Zones[Zone.Environments].FirstOrDefault(c=>s.Cards[c].DefinitionId=="21100a");if(tower is not null)Flip(s,tower,"21100b");}),now);
            Check(Log(run,"shawarma")=="1"&&Log(run,"swan")=="1"&&Log(run,"damaged")=="1","Shawarma; Black Swan (not in the victory display); Avengers Tower damaged");
            var ch3=Launch(run);Check(ch3.Campaign!.Steps!.SequenceEqual(new[]{"scheme:21184a","cosmo","swan","damaged"})&&ch3.Campaign.AddedCards!["21183"]==1,"Chapter 3: Hack Sanctuary's Computer, Cosmo, Black Swan, the Tower's damage; Shawarma in the deck");
            var g3=Mulligan(e.Create("ch3",3,setup:ch3));
            Check(g3.Zones[Zone.Allies].Any(c=>g3.Cards[c].DefinitionId=="21180b")&&g3.Zones[Zone.Minions].Any(c=>g3.Cards[c].DefinitionId=="21182b")&&g3.Zones[Zone.EncounterDeck].Any(c=>g3.Cards[c].DefinitionId=="21181"),"Cosmo controlled, Black Swan engaged, Security Breach in the deck");
            g3=k.Settle(g3);Check(g3.Player.Health==g3.Player.MaxHealth-3,"Avengers Tower was damaged: 3 damage to each identity");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch3,true,s=>s.MainScheme.CardId=k.Put(s,"21115b",Zone.MainScheme)),now);
            Check(Log(run,"shock")=="1"&&Log(run,"stones")=="1","System Shock (Defensive Protocols not in the victory display); The Infinity Stones 1B completed");
            var ch4=Launch(run);Check(ch4.Campaign!.Steps!.SequenceEqual(new[]{"scheme:21186a","half"})&&ch4.Campaign.EncounterCards!.SequenceEqual(new[]{"21188"})&&ch4.Campaign.AddedCards!["21185"]==1,"Chapter 4: Find the Norn Stones, Summoned Back, half the deck discarded, System Shock in the deck");
            var g4=e.Create("ch4",3,setup:ch4);var cards=e.Catalog.Decks["spider-man-justice-core"].Cards.Values.Sum()+2;
            Check(g4.Zones[Zone.PlayerDiscard].Count==cards/2,$"The top half of the deck discarded ({g4.Zones[Zone.PlayerDiscard].Count} of {cards})");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch4,true,s=>{var scheme=s.Zones[Zone.SideSchemes].First(c=>s.Cards[c].DefinitionId=="21186a");Flip(s,scheme,"21186b");Move(s,scheme,Zone.VictoryDisplay);}),now);
            Check(Log(run,"norn")=="1"&&Log(run,"odin")=="1","Norn Stone and Odin added");
            var ch5=Launch(run);var g5=Mulligan(e.Create("ch5",3,setup:ch5));
            Check(g5.Zones[Zone.Upgrades].Any(c=>g5.Cards[c].DefinitionId=="21187a")&&g5.Zones[Zone.Allies].Any(c=>g5.Cards[c].DefinitionId=="21139b")&&g5.Zones[Zone.SideSchemes].Any(c=>g5.Cards[c].DefinitionId=="21189a")
                &&g5.Zones[Zone.SetAside].Count(c=>g5.Cards[c].DefinitionId is "21190" or "21191" or "21192" or "21193")==4,"Chapter 5: a Norn Stone each, Odin (King), Open the Dungeons, the captives set aside");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch5,true),now);Check(run.Status=="Won"&&run.LastResult!.Outcome=="won","The campaign is won");
        });
        Test("expert campaign: hit points carried, an acceleration token heals (on the chosen main scheme in Tower Defense), a defeated player rejoins, losing to Loki loses the campaign",()=>
        {
            var run=NewRun(expert:true);
            var ch1=Launch(run);Check(ch1.Difficulty=="expert","Expert");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch1,true,s=>s.Player.Health=6),now);Check(run.Seats[0].RemainingHitPoints==6&&Log(run,"hp",1)=="6","6 hit points recorded");
            var ch2=Launch(run);Check(ch2.Campaign!.HitPoints==6&&ch2.Campaign.Steps!.Contains("heal"),"Chapter 2 at 6 hit points, a heal offered");
            var g2=Mulligan(e.Create("ch2",3,setup:ch2));
            Check(g2.Player.Health==6&&g2.Decision is {} d&&d.Options.Count==3,"After the mulligan: either main scheme, or keep 6");
            var other=g2.OtherMainScheme!.CardId;var global=g2.Counters.GetValueOrDefault("acceleration");
            g2=k.Choose(g2,other);Check(g2.Player.Health==g2.Player.MaxHealth&&g2.Cards[other].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration)==1&&g2.Counters.GetValueOrDefault("acceleration")==global,"Healed to full; the token is on the chosen main scheme only");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch2,true,s=>{s.Player.Health=0;s.Player.Eliminated=true;}),now);
            var ch3=Launch(run);Check(ch3.Campaign!.HitPoints is null&&ch3.Campaign.Steps!.Contains("rejoin"),"Defeated: rejoins");
            var g3=k.Settle(Mulligan(e.Create("ch3",3,setup:ch3)));Check(g3.Counters.GetValueOrDefault("acceleration")==1&&g3.Player.Health==g3.Player.MaxHealth,"Rejoined at full hit points for an acceleration token");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch3,true),now);
            var ch4=Launch(run);Check(!ch4.Campaign!.Steps!.Contains("heal"),"At full hit points: nothing to heal");
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(ch4,true),now);
            CampaignPlay.Record(e.Catalog,campaign,run,Finish(Launch(run),false),now);Check(run.Status=="Lost"&&run.LastResult!.Outcome=="lost","Loki rules the universe: the campaign is lost");
        });
        Test("chapter games with the full campaign pool play to a result (fuzz, 6 seeds each chapter, standard and expert, and two players)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var (expert,chapter,players) in new[]{false,true}.SelectMany(x=>Enumerable.Range(1,5).Select(c=>(x,c,1))).Concat([(false,3,2),(true,5,2)]))
            {
                var run=NewRun(expert);run.ChapterIndex=chapter-1;
                foreach(var key in new[]{"cosmo","breach","shawarma","swan","shock","norn","odin","damaged","stones"})CampaignPlay.Log(run,null,key,"1");
                run.Seats=Enumerable.Range(1,players).Select(n=>new CampaignSeat{Number=n,Identity=n==1?"spider-man":"captain-marvel",RemainingHitPoints=expert&&chapter>1?(n==1?5:0):null}).ToList();
                var seats=new List<CampaignLaunchSeat>{new("spider-man","spider-man-justice-core","justice",null)};
                if(players==2)seats.Add(new("captain-marvel","captain-marvel-leadership-core","leadership",null));
                var setup=CampaignPlay.Launch(e.Catalog,campaign,run,seats,new Random(1));
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c10.8-fuzz-failures");Check(result.Passed,$"chapter {chapter} {(expert?"expert":"standard")} {players}p seed {seed}: {result.Failure}");}
            }
            Check(new[]{"21180a","21182a","21184a","21186a","21189a"}.All(coverage.DefinitionsSeen.ContainsKey),"Every campaign side scheme was seen");
        });
    }
}
