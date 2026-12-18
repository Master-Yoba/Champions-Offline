using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.3: The Hood. Rules: The Hood insert (seven set-aside modular sets, Standard II and Expert II, Steady), its cards, RR
// v1.8, and the FFG rulings recorded in docs/rules/rulings.md (Steady, Self-Experimentation, Mister Hyde, Controller,
// Mister Fear, setup cards of set-aside sets).
static class HoodChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        var c=e.Catalog;
        string[] Seven=["beasty_boys","brothers_grimm","crossfire_crew","mister_hyde","bomb_scare","masters_of_evil","under_attack"];
        GameSetup Listed(string scenario,string difficulty,string identity="spider-man")=>c.Setups.First(x=>x.Identity==identity&&x.Scenario==scenario&&x.Difficulty==difficulty);
        GameSetup Hood(string difficulty="standard",string[]? modules=null,string[]? alternatives=null,params SeatSetup[] seats)=>
            (c.WithChoices(Listed("hood",difficulty),modules??Seven,alternatives??[])??throw new Exception("Not offered"))with{Seats=seats.Length>0?[.. seats]:null};
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(GameSetup? setup=null,bool hero=true,uint seed=7){var s=k.Start(setup??Hood(),seed,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command cmd)=>k.Apply(Fresh(s),cmd);
        GameState Settle(GameState s,string? take=null,string defender="none")=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value==take||o.Value.Contains(take,StringComparison.Ordinal)||o.Label.Contains(take,StringComparison.OrdinalIgnoreCase))?.Value,defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code,string? take=null){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id),take);}
        List<string> SetAsideSets(GameState s)=>s.Setup.Modules.Where(m=>s.Zones[Zone.SetAside].Any(x=>e.Definition(s,x).SetCode==m)).ToList();
        int Dealt(GameState s)=>s.Zones[Zone.DealtEncounter].Count(x=>s.Cards[x].AssignedTo==s.Player.Id);
        // Clear the encounter deck down to these cards, top first.
        void Deck(GameState s,params string[] codes){foreach(var x in s.Zones[Zone.EncounterDeck].ToArray())Move(s,x,Zone.EncounterDiscard);foreach(var code in codes.Reverse())k.Top(s,Zone.EncounterDeck,code);}
        string Minion(GameState s,string code){var id=k.Put(s,code,Zone.Minions);s.Cards[id]=s.Cards[id] with{AssignedTo=s.Player.Id};return id;}
        string Mine(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id]=s.Cards[id] with{ControllerId=s.Player.Id};s.Cards[id].Ready=true;return id;}

        Test("catalog: The Hood lists its default seven sets; any seven distinct pool sets are offered by rule, without the Infinity Gauntlet",()=>
        {
            Check(c.ScenarioModules["hood"] is [var d]&&d.Count==7,"One listed choice: the default seven");
            Check(c.Setups.Count(x=>x.Scenario=="hood")==c.Setups.Select(x=>x.Deck).Distinct().Count()*2,"One listed setup per deck and difficulty");
            var other=Hood(modules:["power_drain","the_doomsday_chair","goblin_gimmicks","hydra_patrol","temporal","ship_command","enchantress"]);
            Check(c.Offers(other)&&other.Modules.SequenceEqual(c.ModulePool(c.SupportedScenarios["hood"]).Where(other.Modules.Contains)),"Another seven: offered, in pool order");
            Check(c.WithChoices(Listed("hood","standard"),Seven.Take(6).ToList(),[]) is null,"Six sets: refused");
            Check(c.WithChoices(Listed("hood","standard"),[.. Seven.Take(6),"infinity_gauntlet"],[]) is null,"The Infinity Gauntlet is excluded");
            Check(c.WithChoices(Listed("hood","standard"),[.. Seven.Take(6),"the_hood"],[]) is null,"Its own set is not a choice");
            Check(c.Refuses(Listed("rhino","standard") with{Modules=["beasty_boys","bomb_scare"]}) is not null,"Other scenarios keep their listed choices");
            Check(c.Setups.Any(x=>x.Scenario=="rhino"&&x.Modules.SequenceEqual(["mister_hyde"])),"The pack's sets join every scenario's pool");
        });
        Test("catalog: Standard II and Expert II replace Standard and Expert where a scenario requires them",()=>
        {
            Check(c.AlternativeChoices("rhino","standard").Select(a=>string.Join("+",a)).SequenceEqual(["","standard_ii","standard_iii"]),"Standard mode: Standard or Standard II or III");
            Check(c.AlternativeChoices("rhino","expert").Count==6,"Expert mode: one edition of each");
            Check(c.AlternativeChoices("wrecking-crew","standard") is [[]],"The Wrecking Crew uses neither set");
            Check(c.WithChoices(Listed("rhino","standard"),["bomb_scare"],["expert_ii"]) is null,"Expert II needs expert mode");
            var std=c.WithChoices(Listed("rhino","standard"),["bomb_scare"],["standard_ii"])!;var (_,enc,_)=c.Recipes(std);
            Check(enc.ContainsKey("24049a")&&!enc.ContainsKey("24049")&&!enc.ContainsKey("24049b")&&!enc.ContainsKey("01186")&&enc["24050"]==2,"Standard II's recipe: Formidable Foe's Standard side, no Standard cards");
            var exp=c.WithChoices(Listed("rhino","expert"),["bomb_scare"],["standard_ii","expert_ii"])!;var (_,enc2,_)=c.Recipes(exp);
            Check(enc2.ContainsKey("24049b")&&!enc2.ContainsKey("24049a")&&enc2.ContainsKey("24030")&&!enc2.ContainsKey("01191"),"Expert: Formidable Foe's Expert side; Expert II instead of Expert");
            Check(Kit.FromName(c,Kit.Name(exp)) is {} named&&named.AlternativeSets!.SequenceEqual(["standard_ii","expert_ii"])&&Kit.Name(exp).Contains("/expert+standard_ii+expert_ii/"),"Setup names carry the alternative sets");
            var (_,hood,_)=c.Recipes(Hood());Check(!hood.ContainsKey("24014")&&hood.ContainsKey("24013")&&hood["24009"]==2,"The Hood's modular sets are not in its encounter recipe");
        });
        Test("setup: the seven sets are set aside and one is shuffled in at random; Making Connections deals Foul Play; expert's Hood (II) shuffles in a second",()=>
        {
            var s=k.Start(Hood(),7);
            Check(s.Villain.CardId is var v&&e.Definition(s,v).Id=="24001"&&e.Definition(s,s.MainScheme.CardId).Id=="24004b","The Hood (I) on Making Connections");
            Check(SetAsideSets(s).Count==6,"Six sets still set aside: "+string.Join(",",SetAsideSets(s)));
            var added=Seven.Except(SetAsideSets(s)).Single();
            Check(s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.DealtEncounter]).Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Minions]).Any(x=>e.Definition(s,x).SetCode==added),"The chosen set is in the encounter deck");
            Check(s.Events.Any(x=>x.Kind=="Discard"&&x.Message.StartsWith("Foul Play")),"Making Connections 1B: each player resolved Foul Play");
            var x2=k.Start(Hood("expert"),7);Check(e.Definition(x2,x2.Villain.CardId).Id=="24002"&&SetAsideSets(x2).Count==5,"Expert: The Hood (II) shuffles in a second set");
            var a=k.Start(Hood(),8);var b=k.Start(Hood(),9);Check(SetAsideSets(a).Count==6&&SetAsideSets(b).Count==6,"Every seed sets six aside");
        });
        Test("Foul Play by stage: (I) the top card unless The Hood's; (II) the first of two not The Hood's; (III) each of two",()=>
        {
            var s=Start();Deck(s,"01186","01187","01188");s=Run(s,new Effect(EffectKind.Chosen,k.Put(s,"24013",Zone.Removed),Detail:"foul-play"));
            Check(Dealt(s)==1&&s.Cards[s.Zones[Zone.DealtEncounter].Single(x=>s.Cards[x].AssignedTo==s.Player.Id)].DefinitionId=="01186","Stage I deals the Advance");
            var h=Start();Deck(h,"24013","01187");h=Run(h,new Effect(EffectKind.Chosen,k.Put(h,"24013",Zone.Removed),Detail:"foul-play"));Check(Dealt(h)==0,"The Hood's own card is not dealt");
            var ii=Start();Move(ii,ii.Villain.CardId,Zone.SetAside);var two=k.Put(ii,"24002",Zone.Villain);ii.Villains[0].CardId=two;Deck(ii,"24013","01187","01188","01189","01186");
            ii=Run(ii,new Effect(EffectKind.Chosen,k.Put(ii,"24013",Zone.Removed),Detail:"foul-play"));
            Check(Dealt(ii)==1&&ii.Cards[ii.Zones[Zone.DealtEncounter].Single(x=>ii.Cards[x].AssignedTo==ii.Player.Id)].DefinitionId=="01187","Stage II: the first not The Hood's");
            var iii=Start();Move(iii,iii.Villain.CardId,Zone.SetAside);var three=k.Put(iii,"24003",Zone.Villain);iii.Villains[0].CardId=three;Deck(iii,"01186","01187","01188","01189","24009");
            iii=Run(iii,new Effect(EffectKind.Chosen,k.Put(iii,"24013",Zone.Removed),Detail:"foul-play"));Check(Dealt(iii)==2,"Stage III: each of the two");
        });
        Test("main schemes: 2A shuffles in a set and adds acceleration; 2B places 2 threat per player dealt nothing; Crime State's Foul Play after step one",()=>
        {
            GameState Advance(GameState s){s.MainScheme.Threat=s.MainScheme.Limit-1;return Settle(Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,s.MainScheme.CardId,1)));}
            var a=k.Start(Hood(),7);k.ClearHand(a);var sets=SetAsideSets(a).Count;var acc=a.Counters.GetValueOrDefault("acceleration");a=Advance(a);
            Check(e.Definition(a,a.MainScheme.CardId).Id=="24005b","Promised Prosperity");
            Check(SetAsideSets(a).Count==sets-1&&a.Counters.GetValueOrDefault("acceleration")==acc+1,"2A: a set shuffled in, 1 acceleration token");
            // Every set already in (nothing reshuffles the deck): Foul Play discards only The Hood's cards and deals nothing.
            var s=k.Start(Hood(),7);k.ClearHand(s);foreach(var x in s.Zones[Zone.SetAside].Where(x=>s.Setup.Modules.Contains(e.Definition(s,x).SetCode)).ToList())Move(s,x,Zone.Removed);
            Deck(s,"24013","24013","24013","24009");s=Advance(s);
            // Foul Play discarded only The Hood's cards, so no card was dealt: 2 threat beyond the starting 2.
            Check(s.MainScheme.Threat==2+2,"2B: dealt nothing, 2 threat placed beyond its starting threat ("+s.MainScheme.Threat+")");
            var cs=Start();var crime=k.Put(cs,"24006b",Zone.Removed);Move(cs,cs.MainScheme.CardId,Zone.Removed);Move(cs,crime,Zone.MainScheme);cs.MainScheme.CardId=crime;cs.MainScheme.Limit=100;
            Deck(cs,"01186","01187","01188","01189","01186","01187");var before=cs.Events.Count;cs=k.EndTurn(cs);cs=Settle(cs);
            Check(cs.Events.Skip(before).Any(x=>x.Kind=="Discard"&&x.Message.StartsWith("Foul Play")),"Crime State: Foul Play after step one");
        });
        Test("steady: Formidable Foe gives the villain steady; a first stun is held, a second stuns, a replaced activation removes both; its Expert side gives every enemy steady",()=>
        {
            var s=Start(Hood(alternatives:["standard_ii"]));
            Check(s.Zones[Zone.Environments].Any(x=>s.Cards[x].DefinitionId=="24049a"),"Formidable Foe (Standard side) begins in play");
            Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Steady),"The villain is steady");
            s=Run(s,new Effect(EffectKind.Stun,s.Player.IdentityId,s.Villain.CardId));
            Check(s.Villain.Status.Stunned==0&&s.Villain.Status.HeldStun==1&&s.Villain.Status.StunCards==1,"One stunned card: not stunned");
            s=Run(s,new Effect(EffectKind.Stun,s.Player.IdentityId,s.Villain.CardId));
            Check(s.Villain.Status.Stunned==1&&s.Villain.Status.StunCards==2,"Two stunned cards: stunned");
            var hp=s.Player.Health;s=Settle(e.ActivateEnemy(Fresh(s),s.Villain.CardId,attack:true));
            Check(s.Player.Health==hp&&s.Villain.Status.StunCards==0,"The stun replaces the attack and both cards are removed");
            var x=Start(Hood("expert",alternatives:["standard_ii"]));var m=Minion(x,"24025");
            Check(x.Zones[Zone.Environments].Any(y=>x.Cards[y].DefinitionId=="24049b")&&e.HasKeyword(x,m,Keyword.Steady),"Expert: each enemy is steady");
            var n=Start();Check(!e.HasKeyword(n,n.Villain.CardId,Keyword.Steady),"Standard I: no steady");
            n=Run(n,new Effect(EffectKind.Stun,n.Player.IdentityId,n.Villain.CardId));Check(n.Villain.Status.Stunned==1,"Without steady, one card stuns");
            var lose=Start();var mantle=k.Put(lose,"24008",Zone.Attachments);lose.Cards[mantle].AttachedTo=lose.Villain.CardId;
            lose=Run(lose,new Effect(EffectKind.Stun,lose.Player.IdentityId,lose.Villain.CardId));Check(lose.Villain.Status.HeldStun==1,"The Mantle's steady holds the card");
            Move(lose,mantle,Zone.EncounterDiscard);lose.Cards[mantle].AttachedTo=null;lose=Run(lose);
            Check(lose.Villain.Status.Stunned==1&&lose.Villain.Status.HeldStun==0,"Losing steady with one card: stunned (ruling, Mar 2025)");
        });
        Test("The Hood's cards: Mantle, Pistol, Established Dominance, Madame Masque, Unbridled Ambition, Field Recruitment, Upper Hand",()=>
        {
            var s=Start();var mantle=k.Put(s,"24008",Zone.Attachments);s.Cards[mantle].AttachedTo=s.Villain.CardId;
            Check(e.KeywordValue(s,s.Villain.CardId,Keyword.Retaliate)==1&&e.HasKeyword(s,s.Villain.CardId,Keyword.Steady),"Mantle: retaliate 1 and steady");
            var p=Start();var atk=e.Value(p,p.Villain.CardId,Stat.Attack);var sch=e.Value(p,p.Villain.CardId,Stat.Scheme);var pistol=k.Put(p,"24009",Zone.Attachments);p.Cards[pistol].AttachedTo=p.Villain.CardId;
            Check(e.Value(p,p.Villain.CardId,Stat.Attack)==atk+1&&e.Value(p,p.Villain.CardId,Stat.Scheme)==sch+1,"Pistol: +1 ATK, +1 SCH");
            var d=Start(hero:false);d=Reveal(d,"24007");var dom=d.Zones[Zone.Attachments].Single(x=>d.Cards[x].DefinitionId=="24007");
            Check(d.Cards[dom].AttachedTo==d.Player.IdentityId,"Established Dominance attaches to your identity");
            Deck(d,"01186","01187","01188");var dealt=Dealt(d);d=Settle(e.ActivateEnemy(Fresh(d),d.Villain.CardId,attack:false));Check(Dealt(d)>dealt,"After The Hood activates against you: Foul Play");
            var th=d.MainScheme.Threat;d=Settle(Apply(d,new(CommandKind.UseAbility,d.Player.Id,dom)));
            Check(!d.Zones[Zone.Attachments].Contains(dom)&&d.MainScheme.Threat==th+2&&!d.Cards[d.Player.IdentityId].Ready,"Alter-Ego Action: exhaust, 2 threat, discard it");
            var mm=Start();Deck(mm,"01186","01187","01188");mm=Reveal(mm,"24010");Check(Dealt(mm)==1&&mm.Zones[Zone.Minions].Any(x=>mm.Cards[x].DefinitionId=="24010"),"Madame Masque: Foul Play when revealed");
            var ua=Start();ua=Reveal(ua,"24011");var amb=ua.Zones[Zone.SideSchemes].Single(x=>ua.Cards[x].DefinitionId=="24011");Check(ua.Cards[amb].Counters["threat"]==2+2,"Unbridled Ambition: its 2 threat, and hinder 2 per hero");
            var fr=Start();var sets=SetAsideSets(fr).Count;Deck(fr,"01186","01187");fr=Reveal(fr,"24012");
            Check(SetAsideSets(fr).Count==sets-1&&fr.Zones[Zone.Removed].Any(x=>fr.Cards[x].DefinitionId=="24012"),"Field Recruitment: a set shuffled in, removed from the game");
            var uh=Start();Deck(uh,"01186","01187","01188");var hp=uh.Player.Health;uh=Reveal(uh,"24013");Check(uh.Player.Health<hp&&Dealt(uh)==1,"Upper Hand (hero): The Hood attacks, then Foul Play");
            var ue=Start(hero:false);Deck(ue,"01186","01187","01188");var t=ue.MainScheme.Threat;ue=Reveal(ue,"24013");Check(ue.MainScheme.Threat>t&&Dealt(ue)==1,"Upper Hand (alter-ego): The Hood schemes, then Foul Play");
        });
        Test("Standard II and Expert II cards",()=>
        {
            var std=Hood(alternatives:["standard_ii"]);var exp=Hood("expert",alternatives:["standard_ii","expert_ii"]);
            var dd=Start(std,false);k.Top(dd,Zone.EncounterDeck,"01186");var t=dd.MainScheme.Threat;dd=Reveal(dd,"24050");Check(dd.MainScheme.Threat==t+e.Value(dd,dd.Villain.CardId,Stat.Scheme)+1,"Dark Dealings: schemes with +1 (a 0-icon boost)");
            var mob=Start(std,false);Deck(mob,"01186","24010","01187","01188","01189","24050","24050","24054");mob=Reveal(mob,"24051");Check(mob.Zones[Zone.Minions].Any(x=>mob.Cards[x].DefinitionId=="24010"),"Mob Mentality (alter-ego): the first minion of 7 engages you");
            var of=Start(std);var cheap=Mine(of,"01063",Zone.Supports);var dear=Mine(of,"01092",Zone.Supports);of=Reveal(of,"24052");
            Check(of.Zones[Zone.PlayerDiscard].Contains(dear)&&of.Zones[Zone.Supports].Contains(cheap),"Overwhelming Force: the highest-cost support");
            var ta=Start(std);var hp=ta.Player.Health;ta=Reveal(ta,"24054");Check(ta.Player.Health<hp,"Total Annihilation: the villain attacks you");
            var ci=Start(exp);var d0=Dealt(ci);ci=Reveal(ci,"24029");Check(Dealt(ci)>d0,"Cruel Intentions: a facedown encounter card for each player");
            var ru=Start(exp);Deck(ru,"01186","01108","01187");var r0=ru.MainScheme.Threat;ru=Reveal(ru,"24030");
            Check(ru.Zones[Zone.SideSchemes].Any(x=>ru.Cards[x].DefinitionId=="01108")&&ru.MainScheme.Threat>=r0+2,"Ruination: a side scheme revealed, 2 threat on each scheme");
            var sd=Start(exp);sd=Reveal(sd,"24031");var nemesis=e.Catalog.Identities["spider-man"].NemesisSet;
            Check(sd.Zones[Zone.Minions].Any(x=>e.Definition(sd,x).SetCode==nemesis),"Seek and Destroy: your nemesis minion engages you");
            var so=Start(exp);var shp=so.Player.Health;so=Reveal(so,"24032");Check(!so.Cards[so.Player.IdentityId].Ready&&so.Player.Health<=shp-2,"Slug It Out: exhausted and 2 damage");
        });
        Test("Beasty Boys: Beast Mode, Griffin, Mandrill, Double Trouble",()=>
        {
            var s=Start();var bm=k.Put(s,"24014",Zone.SideSchemes);s.Cards[bm].Counters["threat"]=3;s.Player.Status.Stunned=1;var hp=s.Player.Health;
            s=Run(s,new Effect(EffectKind.DamageFriendly,bm,s.Player.IdentityId,2));Check(s.Player.Health==hp-3,"Beast Mode: a stunned character takes 1 more");
            var g=Start();var griffin=Minion(g,"24015");var ghp=g.Player.Health;g=Settle(e.ActivateEnemy(Fresh(g),griffin,attack:true));
            Check(g.Player.Health<ghp&&g.Player.Status.Stunned==1,"Griffin stuns the character he damaged");
            var m=Start();var ally=Mine(m,"01059",Zone.Allies);m=Reveal(m,"24016");var mandrill=m.Zones[Zone.Minions].Single(x=>m.Cards[x].DefinitionId=="24016");
            Check(m.Player.Status.Confused==1&&m.Cards[ally].Status.Confused==1&&e.KeywordValue(m,mandrill,Keyword.Retaliate)==2,"Mandrill confuses your characters; retaliate 2");
            var dt=Start();dt=Reveal(dt,"24017");Check(dt.Player.Status.Stunned==1&&dt.Player.Status.Confused==1,"Double Trouble: stunned and confused");
        });
        Test("Brothers Grimm: the minion hunts attachments; its Items attach to a Mystic minion and fire after it activates",()=>
        {
            var s=Start();var grimm=Minion(s,"24018");Deck(s,"01186","24020","01187");var egg0=Dealt(s);s=Settle(e.ActivateEnemy(Fresh(s),grimm,attack:true));
            // The bomb attaches to the Mystic Brothers Grimm during his activation, then fires as it ends.
            Check(s.Events.Any(x=>x.Kind=="Attach"&&x.Message.StartsWith("Corrosive Egg Bomb attached to Brothers Grimm"))&&Dealt(s)==egg0+1,"Corrosive Egg Bomb found, attached to the Mystic minion, then discarded for a facedown card");
            var n=Start();var egg=Reveal(n,"24021");Check(egg.Zones[Zone.Attachments].Any(x=>egg.Cards[x].DefinitionId=="24021"&&egg.Cards[x].AttachedTo==egg.Villain.CardId),"No Mystic minion: the villain");
            var st=egg;Deck(st,"01186","01187","01188");var d0=Dealt(st);st=Settle(e.ActivateEnemy(Fresh(st),st.Villain.CardId,attack:false));
            Check(st.Player.Status.Stunned==1&&Dealt(st)==d0+1&&!st.Zones[Zone.Attachments].Any(x=>st.Cards[x].DefinitionId=="24021"),"Paralytic Stardust: discarded, stuns you, a facedown card");
        });
        Test("Crossfire's Crew: Out for Blood, Controller, Corruptor, Crossfire, Caught in the Crossfire",()=>
        {
            var s=Start();var weak=Mine(s,"01059",Zone.Allies);s.Cards[weak].Damage=e.HitPoints(s,weak)-1;s=Reveal(s,"24023");
            Check(!s.Zones[Zone.Allies].Contains(weak)&&s.Player.Health<e.Catalog.Definitions["01001a"].Health,"Out for Blood: the weakest ally defeated, then repeated on the hero");
            var ct=Start();var ctrl=Minion(ct,"24024");var atk=e.Value(ct,ct.Player.IdentityId,Stat.Attack);ct=Settle(e.ActivateEnemy(Fresh(ct),ctrl,attack:true));
            Check(ct.Events.Any(x=>x.Kind=="Increase"&&x.Amount==atk),"Controller: + the hero's ATK ("+atk+")");
            var co=Start();var a1=Mine(co,"01059",Zone.Allies);var t=co.MainScheme.Threat;co=Reveal(co,"24025");Check(!co.Cards[a1].Ready&&co.MainScheme.Threat==t+1,"Corruptor: allies exhausted, 1 threat each");
            var cf=Start();var ally=Mine(cf,"01059",Zone.Allies);cf.Cards[ally].Damage=e.HitPoints(cf,ally)-1;var cross=Minion(cf,"24026");cf=Settle(e.ActivateEnemy(Fresh(cf),cross,attack:true));
            Check(!cf.Zones[Zone.Allies].Contains(ally)&&cf.Player.Health<e.Catalog.Definitions["01001a"].Health,"Crossfire attacks the weakest character with overkill");
            var cc=Start();Deck(cc,"01186","24025","01187");cc=Reveal(cc,"24028");Check(cc.Zones[Zone.Minions].Any(x=>cc.Cards[x].DefinitionId=="24025"),"Caught in the Crossfire reveals a Crew minion");
        });
        Test("Mister Fear: readying a hero or ally costs a [mental] resource, or it stays exhausted (ruling, Apr 2025)",()=>
        {
            var s=Start();var fear=Minion(s,"24027");Exhaust(s,s.Player.IdentityId);var mental=k.Put(s,"01089",Zone.Hand);
            s=k.EndTurn(s);while(s.Acknowledgment is not null)s=k.Ack(s);
            Check(s.Decision is {} d&&d.Options.Any(o=>o.Value=="leave")&&d.Options.Any(o=>o.Value=="spend:"+mental),"Asked at the ready step: spend the card or leave the hero exhausted");
            var paid=k.Choose(Fresh(s),"spend:"+mental);Check(paid.Cards[paid.Player.IdentityId].Ready&&paid.Zones[Zone.PlayerDiscard].Contains(mental),"Spent: the hero readies");
            var left=k.Choose(Fresh(s),"leave");Check(!left.Cards[left.Player.IdentityId].Ready&&left.Zones[Zone.Hand].Contains(mental),"Left exhausted, nothing spent");
            // Two cards owe the cost and one card can pay it: the second question comes after the first payment.
            var two=Start();Minion(two,"24027");Exhaust(two,two.Player.IdentityId);var jj=Mine(two,"01059",Zone.Allies);Exhaust(two,jj);var only=k.Put(two,"01089",Zone.Hand);
            two=k.EndTurn(two);while(two.Acknowledgment is not null)two=k.Ack(two);two=k.Choose(Fresh(two),"spend:"+only);while(two.Acknowledgment is not null)two=k.Ack(two);
            Check(two.Decision is {} next&&next.Options.All(o=>o.Value!="spend:"+only)&&next.Options.Any(o=>o.Value=="leave"),"The second question no longer offers the spent card");
            var ae=Start(hero:false);Minion(ae,"24027");Exhaust(ae,ae.Player.IdentityId);ae=k.EndTurn(ae);while(ae.Acknowledgment is not null)ae=k.Ack(ae);Check(ae.Decision is null||!ae.Decision.Prompt.Contains("Mister Fear"),"An alter-ego is not a hero: no cost");
        });
        Test("Mister Hyde: Self-Experimentation, Calvin Zabo, Mister Hyde, Hyde Formula",()=>
        {
            var s=Start();k.Put(s,"24035",Zone.EncounterDeck);s=Reveal(s,"24033");var scheme=s.Zones[Zone.SideSchemes].Single(x=>s.Cards[x].DefinitionId=="24033");
            var hyde=s.Zones[Zone.Minions].Single(x=>s.Cards[x].DefinitionId=="24035");Check(s.Cards[scheme].Counters["threat"]==5,"Self-Experimentation finds and reveals Mister Hyde");
            s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,hyde,3));Check(s.Cards[hyde].Damage==0&&s.Cards[scheme].Counters["threat"]==2,"A Brute's damage removes threat instead");
            var z=Start();var zabo=Minion(z,"24034");var hy=k.Put(z,"24035",Zone.EncounterDeck);z=Run(z,new Effect(EffectKind.Damage,z.Player.IdentityId,zabo,10));
            Check(z.Zones[Zone.Minions].Contains(hy),"Calvin Zabo defeated: Mister Hyde engages his player");
            var h=Start();var ally=Mine(h,"01059",Zone.Allies);var zb=Minion(h,"24034");var ahp=h.Cards[ally].Damage;h=Reveal(h,"24035");var mh=h.Zones[Zone.Minions].Single(x=>h.Cards[x].DefinitionId=="24035");
            Check(!h.Zones[Zone.Minions].Contains(zb)&&h.Cards[mh].Status.Tough==1&&h.Cards[ally].Damage==ahp+1,"Mister Hyde discards Calvin Zabo, is tough, 1 damage to each hero and ally");
            var f=Start();f=Reveal(f,"24036");Check(f.Events.Any(x=>x.Kind=="Surge"),"Hyde Formula with neither: surge");
            var fh=Start(hero:false);var m2=Minion(fh,"24035");var fhp=fh.Player.Health;fh=Reveal(fh,"24036");Check(fh.Cards[m2].Status.Tough==1&&fh.Events.Any(x=>x.Kind=="Activation"&&x.Message=="Mister Hyde attacks."),"Hyde Formula: tough, and he attacks you even in alter-ego form");
        });
        Test("fuzz: random seven-set choices, Standard II and Expert II, and three players",()=>
        {
            var pool=c.ModulePool(c.SupportedScenarios["hood"]);var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var setups=new List<GameSetup>();var rng=new Random(11);
            for(var i=0;i<3;i++)setups.Add(Hood(i==2?"expert":"standard",[.. pool.OrderBy(_=>rng.Next()).Take(7)],i==0?["standard_ii"]:i==2?["standard_ii","expert_ii"]:[]));
            setups.Add(Hood(seats:[new SeatSetup("war-machine","war-machine-leadership"),new SeatSetup("nebula","nebula-justice")]));
            setups.Add(c.WithChoices(Listed("klaw","expert"),["mister_hyde"],["standard_ii","expert_ii"])!);
            foreach(var setup in setups)for(uint seed=1;seed<=6;seed++){var r=fuzzer.Play(setup,seed,coverage);Check(r.Passed,$"{Kit.Name(setup)} seed {seed}: {r.Failure}");}
        });
    }
}
