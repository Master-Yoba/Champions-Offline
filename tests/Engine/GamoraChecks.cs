using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C9.2: Gamora and her pack's aspect and basic cards. Rules: the printed cards; Skilled Tactician's off-aspect events
// (deckbuilding), Finesse and Precision (each once per phase; an event with both traits triggers both), "the first card you
// have played this round" (Clobber, Impede: the card itself counts as played), In a Bind (her text box is blank, traits
// kept), Sibling Rivalry and Waylay (they name Gamora, whoever reveals them).
static class GamoraChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C9.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Gamora(string scenario="rhino",string deck="gamora-aggression")=>new("gamora",deck,scenario,"standard",[scenario=="rhino"?"bomb_scare":"masters_of_evil"]);
        GameState Start(bool hero=true,GameSetup? setup=null){var s=k.Start(setup??Gamora(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;foreach(var d in s.Zones[Zone.DealtEncounter].ToList())Move(s,d,Zone.EncounterDeck);return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.Any(o=>o.Value==take)?take:null,useInterrupt:use);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        // A new copy, whatever copies the game already has.
        string Card(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        void Pay(GameState s,int n){foreach(var r in new[]{"01089","01090","01088","01088","01090"}.Take(n))Card(s,r,Zone.Hand);}
        string last="";
        GameState Play(GameState s,string code,string? target=null,int resources=3){var id=last=Card(s,code,Zone.Hand);Pay(s,resources);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is not null)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(s.Payment.Cost).ToList()));return s;}
        GameState Respond(GameState s,string source)=>Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:source,DecisionId:s.Window!.Id));
        // Step until a window offers the card, then play it from hand paying with resource cards.
        GameState PlayInWindow(GameState s,string card,string defender="none")
        {
            for(var n=0;n<200&&!(s.Window is not null&&e.InterruptOptions(s).Contains(card));n++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Decision is {} d)s=k.Choose(Fresh(s),d.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??d.Options[0].Value);
                else if(s.Activation?.AwaitingDefender==true)s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:defender,DecisionId:s.Activation.Id));
                else if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else break;
            }
            Check(s.Window is not null&&e.InterruptOptions(s).Contains(card),e.Definition(s,card).Name+" offered");
            return Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:card,CardIds:s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="resource").Take(e.Cost(s,card)).ToList(),DecisionId:s.Window!.Id));
        }
        string Ally(GameState s,string code){var a=Card(s,code,Zone.Allies);s.Cards[a].Ready=true;return a;}
        string Minion(GameState s,string code="01103"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}

        Test("Skilled Tactician: the printed Gamora Aggression starter (40 cards, 6 off-aspect events); at most 6 attack or thwart events from other aspects",()=>
        {
            var c=e.Catalog;var precon=c.Decks["gamora-aggression"].Cards;
            Check(precon.Values.Sum()==40&&DeckRules.Validate(c,"gamora","aggression",precon) is {IsValid:true},"The precon is legal: "+string.Join("; ",DeckRules.Validate(c,"gamora","aggression",precon).Errors));
            Check(c.Decks.Values.Count(d=>d.Identity=="gamora")==1,"Only the official precon is offered (C10.6b)");
            var seven=new Dictionary<string,int>(precon){["18029"]=1};
            Check(DeckRules.Validate(c,"gamora","aggression",seven).Errors.Any(x=>x.Contains("up to 6 attack and/or thwart events")),"A seventh is refused");
            var upgrade=new Dictionary<string,int>(precon){["18030"]=1};
            Check(!DeckRules.Validate(c,"gamora","aggression",upgrade).IsValid,"An off-aspect upgrade is refused");
            var quill=new Dictionary<string,int>(c.Decks["star-lord-leadership"].Cards){["18015"]=1};
            Check(!DeckRules.Validate(c,"star-lord","leadership",quill).IsValid,"Other heroes get no exception");
            var s=k.Start(Gamora(),7);Check(s.Player.MaxHealth==10,"10 hit points");
        });
        Test("Finesse and Precision: after an attack event remove 1 threat, after a thwart event deal 1 damage, each once per phase; Hit and Run triggers both",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var id=s.Player.IdentityId;s=Play(s,"18003",s.Villain.CardId);
            Check(s.Window is {Kind:WindowKind.EventPlayed}&&e.InterruptOptions(s).Contains(id),"Finesse offered after Acrobatic Move");
            s=Settle(Respond(s,id),take:s.MainScheme.CardId);Check(s.MainScheme.Threat==4,"1 threat removed");
            s=Play(s,"18003",s.Villain.CardId);Check(s.Window is null||!e.InterruptOptions(s).Contains(id),"Once per phase");s=Settle(s);
            var p=Start();p.MainScheme.Threat=5;var pv=p.Villain.Health;p=Play(p,"18005");p=k.Choose(Fresh(p),p.MainScheme.CardId);
            Check(p.Window is {Kind:WindowKind.EventPlayed}&&e.InterruptOptions(p).Contains(p.Player.IdentityId),"Precision offered after Set the Pace");
            p=Settle(Respond(p,p.Player.IdentityId),take:p.Villain.CardId);Check(pv-p.Villain.Health==1,"1 damage");
            var h=Start();h.MainScheme.Threat=6;var hv=h.Villain.Health;h=Play(h,"18020");h=k.Choose(Fresh(h),h.Villain.CardId);h=k.Choose(Fresh(h),h.MainScheme.CardId);
            Check(h.MainScheme.Threat==4&&hv-h.Villain.Health==2,"Hit and Run: 2 damage, 2 threat");
            h=Respond(h,h.Player.IdentityId);h=k.Choose(Fresh(h),"finesse");h=k.Choose(Fresh(h),h.MainScheme.CardId);
            Check(h.MainScheme.Threat==3&&h.Window is {Kind:WindowKind.EventPlayed}&&e.InterruptOptions(h).Contains(h.Player.IdentityId),"Finesse used; Precision still offered");
            h=Settle(Respond(h,h.Player.IdentityId),take:h.Villain.CardId);Check(hv-h.Villain.Health==3,"Precision too");
            // RR Labeled Ability: stunned and confused cancel all of Hit and Run, removing both; Finesse and Precision still
            // follow (an attack and a thwart event were played).
            var c=Start();c.MainScheme.Threat=6;c.Player.Status.Stunned=1;c.Player.Status.Confused=1;var cv=c.Villain.Health;c=Play(c,"18020");
            Check(c.Player.Status.Stunned==0&&c.Player.Status.Confused==0&&c.Villain.Health==cv&&c.MainScheme.Threat==6,"Hit and Run cancelled: both status cards removed, nothing else");
            Check(c.Window is {Kind:WindowKind.EventPlayed}&&e.InterruptOptions(c).Contains(c.Player.IdentityId),"Finesse and Precision still offered");
        });
        Test("Gamora's alter-ego action draws the top card only if it is an attack or thwart event, once per round",()=>
        {
            var s=Start(false);var top=k.Top(s,Zone.PlayerDeck,"18003");s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:s.Player.IdentityId));
            Check(s.Zones[Zone.Hand].Contains(top),"Acrobatic Move drawn");Check(!e.CanUseAbility(s,s.Player.IdentityId),"Once per round");
            var t=Start(false);var res=Card(t,"01088",Zone.PlayerDeck);t.Zones[Zone.PlayerDeck].Remove(res);t.Zones[Zone.PlayerDeck].Insert(0,res);
            t=Apply(t,new(CommandKind.UseAbility,t.Player.Id,SourceId:t.Player.IdentityId));Check(t.Zones[Zone.PlayerDeck][0]==res,"A resource stays on top");
        });
        Test("the first card played this round: Clobber and Impede return to hand; Decisive Blow and Forward Momentum count this turn's events",()=>
        {
            var s=Start();var vh=s.Villain.Health;s=Settle(Play(s,"18012",s.Villain.CardId));var clobber=last;
            Check(vh-s.Villain.Health==3&&s.Zones[Zone.Hand].Contains(clobber),"Clobber (the first card): 3 damage, back to hand");
            Pay(s,2);Check(e.CanPlay(s,clobber,out var why),"Clobber playable again: "+why);s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:clobber,TargetId:s.Villain.CardId));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:clobber,TargetId:s.Villain.CardId,CardIds:s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="resource").Take(s.Payment!.Cost).ToList()));s=Settle(s);
            Check(s.Cards[clobber].Zone==Zone.PlayerDiscard,"The second card: discarded");
            var u=Start();u=Play(u,"18012");Check(u.Decision is not null,"Clobber played without a target asks for one: "+string.Join(" | ",u.Events.TakeLast(6).Select(x=>x.Message)));
            var i=Start();i.MainScheme.Threat=6;i=Settle(Play(i,"18016"));Check(i.MainScheme.Threat==3&&i.Zones[Zone.Hand].Contains(last),"Impede: 3 threat, back to hand");
            var d=Start();var dv=d.Villain.Health;d=Settle(Play(d,"18006",d.Villain.CardId));Check(dv-d.Villain.Health==4,"Decisive Blow: 4");
            d.MainScheme.Threat=5;d=Settle(Play(d,"18005"),take:d.MainScheme.CardId);dv=d.Villain.Health;d=Settle(Play(d,"18006",d.Villain.CardId));Check(dv-d.Villain.Health==7,"After a thwart event this turn: 7");
            var f=Start();f.MainScheme.Threat=10;f=Settle(Play(f,"18007"),take:f.MainScheme.CardId);Check(f.MainScheme.Threat==7,"Forward Momentum: 3");
            f=Settle(Play(f,"18003",f.Villain.CardId));f=Settle(Play(f,"18007"),take:f.MainScheme.CardId);Check(f.MainScheme.Threat==2,"After an attack event this turn: 5");
        });
        Test("interrupts and responses: Crosscounter, First Hit (both abilities), True Grit",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var cross=Card(s,"18004",Zone.Hand);Pay(s,1);var hp=s.Player.Health;var vh=s.Villain.Health;k.Top(s,Zone.EncounterDeck,"01109");
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));s=PlayInWindow(s,cross);s=Settle(s,take:s.Villain.CardId);
            Check(hp-s.Player.Health==1&&vh-s.Villain.Health==1&&s.MainScheme.Threat==4,"Crosscounter: 3 of 4 (2 ATK + 2 boost icons) prevented, 1 damage, 1 threat");
            var x=Start();x.Player.Status.Stunned=1;var xc=Card(x,"18004",Zone.Hand);Pay(x,1);var xh=x.Player.Health;k.Top(x,Zone.EncounterDeck,"01104");
            x=Run(x,new Effect(EffectKind.Activate,x.Villain.CardId,Detail:"attack"));x=PlayInWindow(x,xc);
            Check(x.Activation?.DefenderId!=x.Player.IdentityId,"Stunned: Crosscounter does not make her the defender");x=Settle(x);
            Check(x.Player.Status.Stunned==0&&xh-x.Player.Health==e.VillainAttack(x),"Stunned: Crosscounter only removes the stun, nothing is prevented");
            var f=Start();var m=Minion(f);var first=Card(f,"18015",Zone.Hand);Pay(f,1);f=Run(f,new Effect(EffectKind.Activate,m,Detail:"attack"));
            Check(f.Window is {Kind:WindowKind.AttackInitiated},"First Hit opens the attack-initiation window from hand");f=Settle(PlayInWindow(f,first));
            Check(f.Cards[m].Damage==2||!f.Zones[Zone.Minions].Contains(m),"First Hit: 2 damage to the attacking minion");
            var a=Start();var av=a.Villain.Health;a=Settle(Play(a,"18015"));Check(av-a.Villain.Health==2,"First Hit's action: 2 damage to the villain");
            var t=Start();t.MainScheme.Threat=5;var grit=Card(t,"18031",Zone.Hand);Pay(t,1);k.Top(t,Zone.EncounterDeck,"01104");
            t=Run(t,new Effect(EffectKind.Activate,t.Villain.CardId,Detail:"attack"));t=PlayInWindow(t,grit,defender:t.Player.IdentityId);t=Settle(t,take:t.MainScheme.CardId);
            Check(t.MainScheme.Threat==5-e.ThwartValue(t),"True Grit: threat equal to THW");
        });
        Test("upgrades, supports and allies: Keen Instincts, Gamora's Sword, Godslayer, Conditioning Room, Drax, Comms Implant, Angela, Nebula, Plan of Attack",()=>
        {
            var s=Start();Card(s,"18009",Zone.Upgrades);var room=Card(s,"18008",Zone.Hand);Check(!e.CanPlay(s,room,out _),"Keen Instincts does not pay for a support");
            Move(s,room,Zone.PlayerDiscard);var hit=Card(s,"18015",Zone.Hand);Check(e.CanPlay(s,hit,out var why),"Keen Instincts pays for an attack event: "+why);
            var w=Start();Card(w,"18010",Zone.Upgrades);var wv=w.Villain.Health;w=Play(w,"18003",w.Villain.CardId);w=Settle(w,take:w.Villain.CardId,use:true);
            Check(wv-w.Villain.Health>=3,"Gamora's Sword: 1 more damage after an attack event");
            var g=Start();var slayer=Card(g,"18018",Zone.Upgrades);var gv=g.Villain.Health;g=Apply(g,new(CommandKind.Attack,g.Player.Id,TargetId:g.Villain.CardId));
            Check(g.Window is {Kind:WindowKind.BasicPower}&&e.InterruptOptions(g).Contains(slayer),"Godslayer offered against the (unique) villain");g=Settle(Respond(g,slayer));
            Check(gv-g.Villain.Health==e.Definition(g,g.Player.IdentityId).Attack+2,"+2 ATK");
            var gm=Start();var merc=Minion(gm,"01101");Card(gm,"18018",Zone.Upgrades);Check(!e.Definition(gm,merc).Unique,"Hydra Mercenary is not unique");
            gm=Apply(gm,new(CommandKind.Attack,gm.Player.Id,TargetId:merc));Check(gm.Window is null||!e.InterruptOptions(gm).Any(c=>gm.Cards[c].DefinitionId=="18018"),"Not against a non-unique minion");
            var r=Start(false);var cr=Card(r,"18008",Zone.Supports);r.Cards[cr].Ready=true;var ally=Card(r,"18011",Zone.PlayerDiscard);var pace=Card(r,"18005",Zone.PlayerDiscard);Card(r,"18003",Zone.PlayerDiscard);r.Player.Health=r.Player.MaxHealth-2;
            r=Apply(r,new(CommandKind.UseAbility,r.Player.Id,SourceId:cr));Check(r.Zones[Zone.Hand].Contains(pace)&&r.Player.Health==r.Player.MaxHealth-1&&!r.Cards[cr].Ready,"Conditioning Room: the bottommost attack or thwart event (Set the Pace), heal 1");
            var r2=Start(false);var cr2=Card(r2,"18008",Zone.Supports);r2.Cards[cr2].Ready=true;r2=Apply(r2,new(CommandKind.UseAbility,r2.Player.Id,SourceId:cr2));Check(!r2.Cards[cr2].Ready,"Conditioning Room is usable undamaged");
            var d=Start();var drax=Ally(d,"18019");var mn=Minion(d);Check(!e.AllyAttackTargets(d,drax).Contains(mn)&&e.AllyAttackTargets(d,drax).Contains(d.Villain.CardId),"Drax cannot attack minions");
            var dq=Start(false);var dh=Card(dq,"18019",Zone.Hand);Pay(dq,3);Check(!e.CanPlay(dq,dh,out _),"Drax needs a Guardian identity (her alter-ego is an Outlaw)");
            var c=Start();var neb=Ally(c,"18002");var thw=e.Value(c,neb,Stat.Thwart);c=Settle(Play(c,"18030",neb));Check(e.Value(c,neb,Stat.Thwart)==thw+1&&e.HitPoints(c,neb)==e.Definition(c,neb).Health+1,"Comms Implant: +1 THW, +1 hit point");
            var an=Start();var top=k.Top(an,Zone.EncounterDeck,"01103");an=Settle(Play(an,"18011"));Check(an.Zones[Zone.Minions].Contains(top)&&an.Zones[Zone.Allies].Any(x=>an.Cards[x].DefinitionId=="18011"),"Angela brings a minion from the top 10");
            var an2=Start();foreach(var x in an2.Zones[Zone.EncounterDeck].Where(x=>e.Definition(an2,x).Type=="minion").ToList())Move(an2,x,Zone.EncounterDiscard);an2=Settle(Play(an2,"18011"));
            Check(!an2.Zones[Zone.Allies].Any(x=>an2.Cards[x].DefinitionId=="18011")&&an2.Zones[Zone.Minions].Count==0,"No minion: Angela is discarded");
            var n=Start();var hand=n.Zones[Zone.Hand].Count;n=Settle(Play(n,"18002",resources:2),take:"search");
            Check(n.Zones[Zone.Hand].Any(x=>n.Cards[x].Zone==Zone.Hand&&e.Definition(n,x).Type=="event"&&(e.HasTrait(n,x,"Attack")||e.HasTrait(n,x,"Thwart"))),"Nebula found an attack or thwart event");
            foreach(var hero in new[]{true,false})
            {
                var p=Start(hero);foreach(var x in p.Zones[Zone.PlayerDeck].ToList())Move(p,x,Zone.Removed);
                for(var j=0;j<5;j++)Card(p,"01088",Zone.PlayerDeck);var move=Card(p,"18003",Zone.PlayerDeck);for(var j=0;j<3;j++)Card(p,"01088",Zone.PlayerDeck);
                p=Settle(Play(p,"18013",resources:0));Check(p.Zones[Zone.Hand].Contains(move)==!hero,"Plan of Attack: the sixth card is found only in alter-ego form (top 7)");
            }
        });
        Test("obligation and nemesis: Unfulfilled Destiny, Sibling Rivalry, Nebula, In a Bind, Waylay",()=>
        {
            var o=Start();var events=new[]{"18003","18005","18012"}.Select(c=>Card(o,c,Zone.Hand)).ToList();var ob=k.Put(o,"18024",Zone.EncounterDeck);o=e.RevealEncounter(Fresh(o),ob);while(o.Acknowledgment is not null&&o.Decision is null)o=k.Ack(Fresh(o));
            o=k.Choose(Fresh(o),"stay");o=Settle(k.Choose(Fresh(o),"discard"));Check(events.Count(c=>o.Cards[c].Zone==Zone.PlayerDiscard)==2,"Unfulfilled Destiny: 2 events discarded");
            var m=e.Create("mp",7,setup:Gamora() with {Seats=[new("star-lord","star-lord-leadership")]});
            for(var i=0;i<4&&m.Phase==Phase.Mulligan;i++)m=k.Apply(m,new(CommandKind.Mulligan,m.Player.Id,CardIds:[]));m=k.Settle(m);var rivalry=k.Put(m,"18025",Zone.SideSchemes);m.Cards[rivalry].Counters["threat"]=3;
            Check(e.SchemeTargets(m,m.Player.IdentityId).Contains(rivalry)&&!AsPlayer(m,1,()=>e.SchemeTargets(m,m.Player.IdentityId).Contains(rivalry)),"Only Gamora removes threat from Sibling Rivalry");
            var v=Start();var sr=k.Put(v,"18025",Zone.SideSchemes);v.Cards[sr].Counters["threat"]=3;v=k.EndTurn(Fresh(v));v=Settle(v);
            Check(v.Events.Any(x=>x.Message=="Sibling Rivalry deals Gamora a facedown encounter card."),"Sibling Rivalry deals her an encounter card as the villain phase begins");
            var n=Start();var neb=Ally(n,"18002");var minion=k.Put(n,"18026",Zone.EncounterDeck);n=Settle(e.RevealEncounter(Fresh(n),minion));
            Check(n.Cards[neb].Zone==Zone.PlayerDiscard&&n.Zones[Zone.Minions].Contains(minion),"Nebula (minion) discards the Nebula ally");
            var b=Start();var bind=k.Put(b,"18027",Zone.EncounterDeck);b=Settle(e.RevealEncounter(Fresh(b),bind));
            Check(b.Cards[bind].AttachedTo==b.Player.IdentityId&&e.HasTrait(b,b.Player.IdentityId,"Guardian"),"In a Bind attaches to Gamora; her traits stay");
            b.MainScheme.Threat=5;b=Play(b,"18003",b.Villain.CardId);Check(b.Window is null||!e.InterruptOptions(b).Contains(b.Player.IdentityId),"Her text box is blank: no Finesse");b=Settle(b);
            Card(b,"18012",Zone.Hand);var hp=b.Player.Health;b=Apply(b,new(CommandKind.UseAbility,b.Player.Id,SourceId:bind));b=Settle(b);
            Check(b.Cards[bind].Zone==Zone.EncounterDiscard&&b.Player.Health==hp-1,"In a Bind's action: discard an attack event, 1 damage, then it is discarded");
            var wl=Start();var way=k.Put(wl,"18028",Zone.EncounterDeck);wl=Settle(e.RevealEncounter(Fresh(wl),way));
            Check(wl.Player.Status.Stunned>0&&wl.Player.Status.Confused>0&&!wl.Events.Any(x=>x.Message=="Waylay gains surge."),"Waylay stuns and confuses Gamora (no surge)");
            var way2=k.Put(wl,"18028",Zone.EncounterDeck);wl=Settle(e.RevealEncounter(Fresh(wl),way2));
            Check(wl.Events.Any(x=>x.Message=="Waylay gains surge."),"Already stunned: surge");
        });
        Test("Gamora plays to a result; her pack's aspect and basic cards with Gamora and Star-Lord (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Gamora(),Gamora("klaw","gamora-aggression"),new GameSetup("gamora","gamora-aggression","drang","expert",["band_of_badoon"],Seats:[new("star-lord","star-lord-leadership")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.2-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"gamora","star-lord"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="gam"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")).OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)cards[d.Id]=d.Unique?1:d.DeckLimit;
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Values.Sum()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Values.Sum());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true,Count:50},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.ContainsKey(d.Id)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000181",DeckList=new("Gamora pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c9.2-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"18002","18010","18012"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Gamora's cards were seen");
        });
    }
}
