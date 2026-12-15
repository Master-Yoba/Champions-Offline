using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.6: Hawkeye, his nemesis set and obligation, and The Rise of Red Skull's aspect and basic player cards.
// Rules: RR v1.8 (Piercing, Ranged, Unique Icon, Ownership and Control), FFG rulings 72 (cards on the Quiver are
// out of play), May 2025 (searches need no known target), February 2026 (Marked for Death tucks only Hawkeye's
// Mockingbird), and the rulebook's Hawkeye starter deck.
static class HawkeyeChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.6 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Start(bool hero=true,string scenario="rhino",string identity="hawkeye"){var s=k.Start(k.Setup(identity,scenario),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        string Put(GameState s,string code,Zone zone){var id=k.Put(s,code,zone);s.Cards[id].Ready=true;return id;}
        string Bow(GameState s)=>Put(s,"04002",Zone.Upgrades);
        GameState Play(GameState s,string card,string? target=null,params string[] pay)
        {s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:pay.ToList()));}
        GameState Attack(GameState s,string? boost=null,string defender="none")
        {k.Top(s,Zone.EncounterDeck,boost??"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),defender);}
        string Energy(GameState s)=>Put(s,"01088",Zone.Hand);

        Test("decks: the 40-card Leadership precon with Kate Bishop; other heroes' set cards are refused",()=>
        {
            var precon=e.Catalog.Decks["hawkeye-leadership"];
            Check(DeckRules.Validate(e.Catalog,"hawkeye","leadership",precon.Cards) is {IsValid:true,Count:40},"The printed precon is legal: "+string.Join("; ",DeckRules.Validate(e.Catalog,"hawkeye","leadership",precon.Cards).Errors));
            Check(e.Catalog.Setups.Where(x=>x.Identity=="hawkeye").Select(x=>x.Deck).Distinct().Count()==1,"One Hawkeye deck: the official precon (C10.6b)");
            var clint=new Dictionary<string,int>(precon.Cards);clint.Remove("04011");clint["01066"]=1;
            Check(DeckRules.Validate(e.Catalog,"hawkeye","leadership",clint).Errors.Any(x=>x.Contains("matches the identity")),"The Core Hawkeye (Clint Barton) ally matches the identity");
            var venom=new Dictionary<string,int>(e.Catalog.Decks["hulk-aggression"].Cards){["04035"]=1};
            Check(DeckRules.Validate(e.Catalog,"hulk","aggression",venom).Errors.Any(x=>x.Contains("Venom Blast")),"Spider-Woman's Venom Blast belongs to her deck only");
            var dupe=new Dictionary<string,int>(precon.Cards);dupe.Remove("01070");dupe["04018"]=2;
            Check(DeckRules.Validate(e.Catalog,"hawkeye","leadership",dupe).IsValid,"The box's reprint codes are accepted too");
        });
        Test("Hawkeye's Bow: +1 ATK; Arrow events need and exhaust a ready Bow; Quick Draw readies it; Weapon of Choice fetches it once per phase",()=>
        {
            var s=Start();var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);var bow=Bow(s);Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==atk+1,"+1 ATK");
            var arrow=Put(s,"04009",Zone.Hand);Energy(s);Energy(s);Check(e.CanPlay(s,arrow,out _),"Playable with a ready Bow");
            s.Cards[bow].Ready=false;Check(!e.CanPlay(s,arrow,out _),"Not with an exhausted Bow");
            Check(e.CanUseAbility(s,s.Player.IdentityId),"Quick Draw available");s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            Check(s.Cards[bow].Ready&&!s.Cards[s.Player.IdentityId].Ready,"Quick Draw: Hawkeye exhausted, Bow ready");
            var vh=s.Villain.Health;s=Settle(Play(s,arrow,s.Villain.CardId,s.Zones[Zone.Hand].Where(c=>c!=arrow).ToArray()));Check(!s.Cards[bow].Ready&&s.Villain.Health<vh,"The Arrow exhausted the Bow and hit");
            var c=Start(false);var inDeck=Put(c,"04002",Zone.PlayerDeck);var pay=Energy(c);
            c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,c.Player.IdentityId));c=Settle(Apply(c,new(CommandKind.PlayCard,c.Player.Id,c.Player.IdentityId,CardIds:[pay])));
            Check(c.Zones[Zone.Hand].Any(x=>c.Cards[x].DefinitionId=="04002"),"Weapon of Choice: Bow into hand");Energy(c);Check(!e.CanUseAbility(c,c.Player.IdentityId),"Once per phase");
        });
        Test("Arrow attacks: ranged through the Bow ignores retaliate; Vibranium Arrow's piercing discards tough; Sonic and Electric Arrows add status and deal 3, or 5 if already",()=>
        {
            var s=Start();Bow(s);var shield=k.Put(s,"04073",Zone.Attachments);s.Cards[shield].AttachedTo=s.Villain.CardId;var arrow=Put(s,"04009",Zone.Hand);Energy(s);Energy(s);var hp=s.Player.Health;
            s=Settle(Play(s,arrow,s.Villain.CardId,s.Zones[Zone.Hand].Where(c=>c!=arrow).ToArray()));Check(s.Player.Health==hp,"Ranged: no retaliate from Energy Shield");
            var t=Start();Bow(t);t.Villain.Status.Tough=1;var va=Put(t,"04009",Zone.Hand);Energy(t);Energy(t);var tv=t.Villain.Health;
            t=Settle(Play(t,va,t.Villain.CardId,t.Zones[Zone.Hand].Where(c=>c!=va).ToArray()));Check(t.Villain.Status.Tough==0&&t.Villain.Health==tv-6,"Piercing: tough discarded and 6 damage");
            var n=Start();n.Villain.Status.Tough=1;var strike=Put(n,"04044",Zone.Hand);Energy(n);Energy(n);var nv=n.Villain.Health;
            n=Settle(Play(n,strike,n.Villain.CardId,n.Zones[Zone.Hand].Where(c=>c!=strike).ToArray()));Check(n.Villain.Status.Tough==0&&n.Villain.Health==nv-3,"Piercing Strike too");
            foreach(var (code,stun) in new[]{("04005",false),("04007",true)})foreach(var already in new[]{false,true})
            {
                var a=Start();Bow(a);var st=a.Villain.Status;if(stun)st.Stunned=already?1:0;else st.Confused=already?1:0;var card=Put(a,code,Zone.Hand);Energy(a);Energy(a);var av=a.Villain.Health;
                a=Settle(Play(a,card,a.Villain.CardId,a.Zones[Zone.Hand].Where(c=>c!=card).ToArray()));
                Check(a.Villain.Health==av-(already?5:3)&&(stun?a.Villain.Status.Stunned:a.Villain.Status.Confused)==1,code+" already "+already);
            }
        });
        Test("Explosive Arrow damages the villain and each engaged minion; Cable Arrow ignores crisis icons",()=>
        {
            var s=Start();Bow(s);var m=k.Put(s,"01101",Zone.Minions);var card=Put(s,"04006",Zone.Hand);Energy(s);var vh=s.Villain.Health;
            s=Settle(Play(s,card,null,s.Zones[Zone.Hand].Where(c=>c!=card).ToArray()));Check(s.Villain.Health==vh-3&&s.Cards[m].Zone!=Zone.Minions,"3 to the villain and the Mercenary (3 HP)");
            var c=Start();Bow(c);var crisis=k.Put(c,"04154",Zone.SideSchemes);c.Cards[crisis].Counters["threat"]=3;c.MainScheme.Threat=5;var cable=Put(c,"04008",Zone.Hand);Energy(c);
            Check(!e.SchemeTargets(c,c.Player.IdentityId).Contains(c.MainScheme.CardId)&&e.PlayTargets(c,cable).Contains(c.MainScheme.CardId),"Crisis blocks others, not Cable Arrow");
            c=Settle(Play(c,cable,c.MainScheme.CardId,c.Zones[Zone.Hand].Where(x=>x!=cable).ToArray()));Check(c.MainScheme.Threat==2,"3 threat removed from the main scheme");
        });
        Test("Hawkeye's Quiver: searches the top 5 for an Arrow and holds it faceup; held Arrows play as if in hand while the Quiver is in play; Expert Marksman pays only Arrows",()=>
        {
            var s=Start();var quiver=Put(s,"04003",Zone.Upgrades);Bow(s);var arrow=k.Top(s,Zone.PlayerDeck,"04009");for(var i=0;i<2;i++)k.Top(s,Zone.PlayerDeck,"01088");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,quiver));Check(s.Decision is {} d&&d.Options.Any(o=>o.Value==arrow)&&d.Options.All(o=>s.Zones[Zone.PlayerDeck].Take(5).Contains(o.Value)),"The Arrows in the top 5 are offered");
            s=k.Choose(Fresh(s),arrow);Check(s.Cards[arrow].Zone==Zone.Captured&&s.Cards[arrow].AttachedTo==quiver&&e.HeldFaceUp(s,arrow)&&!s.Cards[quiver].Ready,"Held faceup; Quiver exhausted");
            Check(e.DiscardPlayCards(s).Contains(arrow)&&e.CanPlay(s,arrow,out _)==false,"Offered as a phantom card; 2 resources needed");
            Energy(s);Energy(s);Check(e.CanPlay(s,arrow,out _),"Playable from the Quiver");var vh=s.Villain.Health;
            s=Settle(Play(s,arrow,s.Villain.CardId,s.Zones[Zone.Hand].ToArray()));Check(s.Cards[arrow].Zone==Zone.PlayerDiscard&&s.Cards[arrow].AttachedTo is null&&s.Villain.Health==vh-6,"Played from the Quiver");
            var gone=Start();var q2=Put(gone,"04003",Zone.Upgrades);Bow(gone);var held=k.Put(gone,"04005",Zone.Captured);gone.Cards[held].AttachedTo=q2;Energy(gone);Energy(gone);
            Check(e.CanPlay(gone,held,out _),"Held Arrow playable");Move(gone,q2,Zone.PlayerDiscard);Check(!e.CanPlay(gone,held,out _),"Not once the Quiver left play");
            var none=Start();var q3=Put(none,"04003",Zone.Upgrades);for(var i=0;i<5;i++)k.Top(none,Zone.PlayerDeck,"01088");none=Settle(Apply(none,new(CommandKind.UseAbility,none.Player.Id,q3)));
            Check(!none.Cards[q3].Ready&&none.Decision is null,"A search may find nothing (FFG ruling)");
            var em=Start();var marksman=Put(em,"04010",Zone.Upgrades);Bow(em);var sonic=Put(em,"04005",Zone.Hand);Energy(em);Check(e.CanPlay(em,sonic,out _),"Expert Marksman adds a wild for an Arrow");
            var other=Put(em,"01087",Zone.Hand);Check(e.ResourceAbilities(em,sonic).Any(a=>a.Id==marksman)&&!e.ResourceAbilities(em,other).Any(a=>a.Id==marksman),"Not for another event");
        });
        Test("Mockingbird: when the villain initiates an attack against you, spend 1 resource and return her to hand to prevent all its damage",()=>
        {
            var s=Start();var bird=Put(s,"04004",Zone.Allies);var pay=Energy(s);var hp=s.Player.Health;k.Top(s,Zone.EncounterDeck,"01104");
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            for(var i=0;i<10&&s.Window?.Kind!=WindowKind.AttackInitiated;i++)s=s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Window?.Kind==WindowKind.AttackInitiated&&e.InterruptOptions(s).Contains(bird),"Offered at attack initiation");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,SourceId:bird,DecisionId:s.Window!.Id,CardIds:[pay]));s=Settle(s);
            Check(s.Zones[Zone.Hand].Contains(bird)&&s.Player.Health==hp,"Back in hand; no damage");
            var m=Start();var b2=Put(m,"04004",Zone.Allies);Energy(m);var mercenary=k.Put(m,"01101",Zone.Minions);k.Top(m,Zone.EncounterDeck,"01104");
            m=Run(m,new Effect(EffectKind.Activate,mercenary,Detail:"attack"));Check(m.Window is null||!e.InterruptOptions(m).Contains(b2),"Not against a minion's attack");
        });
        Test("Criminal Past: flip, then exhaust Clint Barton to remove it or discard Hawkeye's Bow",()=>
        {
            var s=Start();var bow=Bow(s);var obligation=k.Put(s,"04026",Zone.EncounterDeck);s=e.RevealEncounter(Fresh(s),obligation);
            for(var i=0;i<10&&s.Decision is null;i++)s=s.Window is {} w?Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id)):s.Acknowledgment is not null?k.Ack(Fresh(s)):s;
            Check(s.Decision?.Options.Any(o=>o.Value=="flip")==true,"May flip");s=k.Choose(Fresh(s),"stay");
            Check(s.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{"discard"}),"In hero form only the consequence");s=Settle(k.Choose(Fresh(s),"discard"));
            Check(s.Cards[bow].Zone==Zone.PlayerDiscard&&s.Cards[obligation].Zone==Zone.EncounterDiscard,"Bow and obligation discarded");
            var r=Start();var ob=k.Put(r,"04026",Zone.EncounterDeck);r=e.RevealEncounter(Fresh(r),ob);
            for(var i=0;i<10&&r.Decision is null;i++)r=r.Window is {} w?Apply(r,new(CommandKind.Interrupt,r.Player.Id,DecisionId:w.Id)):r.Acknowledgment is not null?k.Ack(Fresh(r)):r;
            r=Settle(k.Choose(Fresh(k.Choose(Fresh(r),"flip")),"remove"));Check(r.Cards[ob].Zone==Zone.Removed&&r.Player.Form==Form.AlterEgo&&!r.Cards[r.Player.IdentityId].Ready,"Flipped, exhausted, removed");
        });
        Test("Nemesis: Crossfire's piercing and piercing boost; Marked for Death tucks Hawkeye's Mockingbird from play and returns her; the Rifle attaches to Crossfire, else the villain; Sniper Shot",()=>
        {
            var s=Start();var cf=k.Put(s,"04027",Zone.Minions);Check(e.HasKeyword(s,cf,Keyword.Piercing)&&e.HasKeyword(s,cf,Keyword.Quickstrike),"Crossfire: piercing and quickstrike");
            var b=Start();b.Player.Status.Tough=1;var hp=b.Player.Health;b=Attack(b,"04027");Check(b.Player.Status.Tough==0&&b.Player.Health<hp,"Boost: the villain's attack gains piercing");
            var m=Start();var bird=Put(m,"04004",Zone.Allies);m=Settle(Run(m,new Effect(EffectKind.RevealCard,k.Put(m,"04028",Zone.Resolving))));
            var mark=m.Zones[Zone.SideSchemes].Single(c=>e.Definition(m,c).Id=="04028");
            Check(m.Cards[bird].Zone==Zone.Captured&&m.Cards[bird].AttachedTo==mark&&e.HeldFaceUp(m,bird),"Mockingbird tucked faceup from play");
            m.Cards[mark].Counters["threat"]=1;m=Settle(Run(m,new Effect(EffectKind.RemoveThreat,m.Player.IdentityId,mark,1)));
            Check(m.Cards[bird].Zone==Zone.Hand&&m.Cards[mark].Zone==Zone.EncounterDiscard,"Defeated: Mockingbird back in hand");
            var core=Start();var basic=Put(core,"01083",Zone.Allies);core=Settle(Run(core,new Effect(EffectKind.RevealCard,k.Put(core,"04028",Zone.Resolving))));Check(core.Zones[Zone.Allies].Contains(basic),"The Core Mockingbird is not taken");
            var r=Start();var rifle=k.Put(r,"04029",Zone.EncounterDeck);r=Settle(e.RevealEncounter(Fresh(r),rifle));Check(r.Cards[rifle].AttachedTo==r.Villain.CardId,"No Crossfire: the villain");
            var rc=Start();var cross=k.Put(rc,"04027",Zone.Minions);var rifle2=k.Put(rc,"04029",Zone.EncounterDeck);rc=Settle(e.RevealEncounter(Fresh(rc),rifle2));Check(rc.Cards[rifle2].AttachedTo==cross,"Crossfire takes it");
            var sn=Start();var sh=sn.Player.Health;sn=Settle(e.RevealEncounter(Fresh(sn),k.Put(sn,"04030",Zone.EncounterDeck)));Check(sn.Player.Health==sh-3,"Sniper Shot: 3 damage");
            var sa=Start(false);var st=sa.MainScheme.Threat;sa=Settle(e.RevealEncounter(Fresh(sa),k.Put(sa,"04030",Zone.EncounterDeck)));Check(sa.MainScheme.Threat==st+3,"Alter-ego: 3 threat");
        });
        Test("Leadership: Kate Bishop, Black Knight's piercing, Goliath, U.S. Agent, Sky Cycle, Team Training, Ready for Action",()=>
        {
            var s=Start();var kate=Put(s,"04011",Zone.Allies);var card=Put(s,"01074",Zone.Hand);var x=e.Definition(s,card).Resources.Sum(r=>r.Amount);var vh=s.Villain.Health;
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,kate));s=k.Choose(Fresh(s),card);s=k.Settle(Fresh(s),choose:st=>st.Decision!.Options.Any(o=>o.Value==st.Villain.CardId)?st.Villain.CardId:null);
            Check(s.Villain.Health==vh-x&&!s.Cards[kate].Ready,"Kate Bishop: X printed resources as damage");
            var b=Start();var knight=Put(b,"04012",Zone.Allies);b.Villain.Status.Tough=1;var bv=b.Villain.Health;b=Settle(Apply(b,new(CommandKind.AllyAttack,b.Player.Id,knight,b.Villain.CardId)));
            Check(b.Villain.Status.Tough==0&&b.Villain.Health<bv,"Black Knight's basic attack pierces");
            var g=Start();var goliath=Put(g,"04013",Zone.Allies);var ga=e.Value(g,goliath,Stat.Attack);g=Apply(g,new(CommandKind.UseAbility,g.Player.Id,goliath));
            Check(e.Value(g,goliath,Stat.Attack)==ga+4&&!e.CanUseAbility(g,goliath),"+4 ATK, once");g=k.Settle(k.EndTurn(Fresh(g)));Check(g.Cards[goliath].Zone==Zone.PlayerDiscard,"Discarded at the end of the phase");
            var u=Start();var agent=Put(u,"04014",Zone.Allies);Check(e.KeywordValue(u,agent,Keyword.Retaliate)==1,"U.S. Agent: retaliate 1");
            var c=Start();var avenger=Put(c,"04012",Zone.Allies);var cycle=Put(c,"04015",Zone.Hand);Energy(c);Check(e.PlayTargets(c,cycle).SequenceEqual(new[]{avenger}),"Only Avenger allies");
            c=Settle(Play(c,cycle,avenger,c.Zones[Zone.Hand].Where(z=>z!=cycle).ToArray()));Check(c.Cards[cycle].AttachedTo==avenger&&e.HasTrait(c,avenger,"Aerial"),"Attached; Aerial");
            c.Cards[avenger].Ready=false;c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,cycle));Check(c.Cards[avenger].Ready&&!c.Cards[cycle].Ready,"Sky Cycle readies the ally");
            var t=Start();var ally=Put(t,"04014",Zone.Allies);var hp=e.HitPoints(t,ally);Put(t,"04016",Zone.Supports);Check(e.HitPoints(t,ally)==hp+1,"Team Training: +1 hit point");
            var r=Start();var tgt=Put(r,"04014",Zone.Allies);var rfa=Put(r,"04017",Zone.Hand);Energy(r);r=Settle(Play(r,rfa,tgt,r.Zones[Zone.Hand].Where(z=>z!=rfa).ToArray()));Check(r.Cards[tgt].Status.Tough==1,"Ready for Action: tough");
        });
        Test("Basic: War Machine's toughness and ranged basic attack; Earth's Mightiest Heroes exhausts one Avenger to ready another",()=>
        {
            var s=Start();var wm=k.Put(s,"04020",Zone.Hand);s.Cards[wm].Ready=true;foreach(var _ in Enumerable.Range(0,4))Energy(s);
            s=Settle(Play(s,wm,null,s.Zones[Zone.Hand].Where(z=>z!=wm).ToArray()));Check(s.Cards[wm].Status.Tough==1,"Toughness");
            var shield=k.Put(s,"04073",Zone.Attachments);s.Cards[shield].AttachedTo=s.Villain.CardId;s=Settle(Apply(s,new(CommandKind.AllyAttack,s.Player.Id,wm,s.Villain.CardId)));
            Check(s.Cards[wm].Damage==0,"Ranged: no retaliate");
            var m=Start();var knight=Put(m,"04012",Zone.Allies);m.Cards[knight].Ready=false;var emh=Put(m,"04022",Zone.Hand);
            m=Play(m,emh);Check(m.Decision!.Options.Select(o=>o.Value).SequenceEqual(new[]{m.Player.IdentityId}),"Exhaust the ready Avenger (Hawkeye)");
            m=Settle(k.Choose(Fresh(m),m.Player.IdentityId));Check(!m.Cards[m.Player.IdentityId].Ready&&m.Cards[knight].Ready,"Hawkeye exhausted, Black Knight readied");
            var n=Start();Check(!e.CanPlay(n,Put(n,"04022",Zone.Hand),out _),"Nothing to ready: not playable");
        });
        Test("Aggression and Justice: Spider-Girl, Press the Advantage, Spider-Man, Skilled Investigator, Clear the Area",()=>
        {
            var g=Start();var minion=k.Put(g,"01101",Zone.Minions);var girl=Put(g,"04040",Zone.Hand);Energy(g);Energy(g);g=Play(g,girl,null,g.Zones[Zone.Hand].Where(z=>z!=girl).ToArray());
            Check(g.Window?.Kind==WindowKind.AllyPlayed&&e.InterruptOptions(g).Contains(girl),"Spider-Girl's response");
            g=Settle(k.Choose(Fresh(Apply(g,new(CommandKind.Interrupt,g.Player.Id,SourceId:girl,DecisionId:g.Window!.Id))),minion));
            Check(g.Cards[minion].Status.Stunned==1&&g.Cards[minion].Status.Confused==1,"Stunned and confused");
            foreach(var dazed in new[]{false,true})
            {
                var p=Start();p.Villain.Status.Confused=dazed?1:0;var press=Put(p,"04043",Zone.Hand);Energy(p);var hand=p.Zones[Zone.Hand].Count;
                p=Settle(Play(p,press,p.Villain.CardId,p.Zones[Zone.Hand].Where(z=>z!=press).ToArray()));Check(p.Zones[Zone.Hand].Count==hand-2+(dazed?1:0),"Press the Advantage draws only when "+(dazed?"confused":"never"));
            }
            var sm=Start();var side=k.Put(sm,"04143",Zone.SideSchemes);sm.Cards[side].Counters["threat"]=5;var spidey=Put(sm,"04045",Zone.Hand);for(var i=0;i<5;i++)Energy(sm);
            sm=Play(sm,spidey,null,sm.Zones[Zone.Hand].Where(z=>z!=spidey).ToArray());sm=Apply(sm,new(CommandKind.Interrupt,sm.Player.Id,SourceId:spidey,DecisionId:sm.Window!.Id));
            sm=Settle(k.Choose(Fresh(sm),side));Check(sm.Cards[side].Counters["threat"]==2,"Spider-Man removes 3 from a side scheme");
            var si=Start();var inv=Put(si,"04047",Zone.Upgrades);var sch=k.Put(si,"04143",Zone.SideSchemes);si.Cards[sch].Counters["threat"]=1;var hand2=si.Zones[Zone.Hand].Count;
            si=Run(si,new Effect(EffectKind.RemoveThreat,si.Player.IdentityId,sch,1));si=k.Settle(Fresh(si),choose:st=>st.Decision!.Options.Any(o=>o.Value=="draw")?"draw":null);
            Check(si.Zones[Zone.Hand].Count==hand2+1&&!si.Cards[inv].Ready,"Skilled Investigator draws");
            foreach(var threat in new[]{2,3})
            {
                var c=Start();c.MainScheme.Threat=threat;var clear=Put(c,"04049",Zone.Hand);Energy(c);var h=c.Zones[Zone.Hand].Count;
                c=Settle(Play(c,clear,c.MainScheme.CardId,c.Zones[Zone.Hand].Where(z=>z!=clear).ToArray()));Check(c.MainScheme.Threat==threat-2&&c.Zones[Zone.Hand].Count==h-2+(threat==2?1:0),"Clear the Area draws only for the last threat");
            }
        });
        Test("Hawkeye plays to a result in Standard and Expert against Rhino and Crossbones (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var (scenario,modules) in new[]{("rhino",new List<string>{"bomb_scare"}),("crossbones",new List<string>{"hydra_assault","weap_master","legions_of_hydra"})})
                foreach(var difficulty in new[]{"standard","expert"})foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(new("hawkeye","hawkeye-leadership",scenario,difficulty,modules),seed,coverage,failureDirectory:".local/evidence/c6.6-fuzz-failures");Check(result.Passed,$"{scenario} {difficulty} seed {seed}: {result.Failure}");}
        });
        Test("Imported pack stress decks: every Rise of Red Skull aspect and basic card with Hawkeye and Captain America in all four aspects (20 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var hero in new[]{"hawkeye","captain-america"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="trors"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")&&DeckRules.Validate(e.Catalog,hero,aspect,new Dictionary<string,int>(cards){[d.Id]=1}).Errors.All(x=>x.StartsWith("A deck has "))).OrderBy(d=>d.Id).ToList();
                foreach(var d in pack)if(!cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))cards[d.Id]=d.Unique?1:Math.Min(d.DeckLimit,d.Quantity>0?d.Quantity:1);
                foreach(var d in e.Catalog.Definitions.Values.Where(d=>d.Aspect==aspect||d.Aspect=="basic").OrderBy(d=>d.Id))
                {
                    if(cards.Values.Sum()>=50)break;
                    if(cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name))continue;
                    cards[d.Id]=Math.Min(d.Unique?1:d.DeckLimit,50-cards.Values.Sum());
                    if(DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors.Any(error=>!error.StartsWith("A deck has ")))cards.Remove(d.Id);
                }
                while(cards.Values.Sum()>50){var trim=cards.Keys.Where(c=>e.Catalog.Definitions[c].PackCode!="trors"&&cards[c]>0).Last();if(--cards[trim]==0)cards.Remove(trim);}
                Check(DeckRules.Validate(e.Catalog,hero,aspect,cards) is {IsValid:true},hero+" "+aspect+" stress deck: "+string.Join("; ",DeckRules.Validate(e.Catalog,hero,aspect,cards).Errors));
                Check(pack.All(d=>cards.Keys.Any(code=>e.Catalog.Definitions[code].Name==d.Name)),"All pack cards for this aspect included");
                var setup=k.Setup(hero,"ultron") with {Deck="2000000108",DeckList=new("Rise of Red Skull pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,20).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c6.6-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
        });
    }
}
