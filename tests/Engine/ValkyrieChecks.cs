using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.5: Valkyrie. Rules: her cards, the rulesheet (Alliance, Hinder), RR v1.8 (errata: Aragorn, Shieldmaiden; Villain
// Defeat), and the FFG rulings recorded in docs/rules/rulings.md (Death-Glow, Have at Thee!, Shieldmaiden, The Bifrost,
// Chooser of the Slain).
static class ValkyrieChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.5 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Valk(params SeatSetup[] seats)=>new("valkyrie","valkyrie-aggression","rhino","standard",["bomb_scare"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true){var s=k.Start(Valk(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        string? Pick(GameState x,string take)=>x.Decision!.Options.FirstOrDefault(o=>o.Value==take||o.Value.Contains(take,StringComparison.Ordinal)||o.Label.Contains(take,StringComparison.OrdinalIgnoreCase))?.Value;
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>Pick(x,take),useInterrupt:use);
        // Accept every optional ability offered.
        GameState Accept(GameState s)=>k.Settle(Fresh(s),choose:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value!="pass")?.Value);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);if(zone is Zone.Upgrades or Zone.Supports or Zone.Allies)s.Cards[id].Ready=true;return id;}
        string Minion(GameState s,string code="01110"){var m=k.Put(s,code,Zone.Minions);s.Cards[m].AssignedTo=s.Player.Id;return m;}
        string Glow(GameState s)=>k.Find(s,"25002");
        string Attach(GameState s,string enemy){var g=Glow(s);if(s.Cards[g].Zone!=Zone.Upgrades)Move(s,g,Zone.Upgrades);s.Cards[g].AttachedTo=enemy;return g;}
        List<string> Res(GameState s,int n,string code="01089")=>Enumerable.Range(0,n).Select(_=>NewCard(s,code,Zone.Hand)).ToList();
        GameState PlayCard(GameState s,string id,string? target=null,string? take=null)
        {
            var res=Res(s,4);
            Check(e.CanPlay(s,id,out var why),s.Cards[id].DefinitionId+" playable: "+why);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:res.Take(p.Cost).ToList()));
            return Settle(s,take);
        }
        GameState Play(GameState s,string code,string? target=null,string? take=null)=>PlayCard(s,NewCard(s,code,Zone.Hand),target,take);
        GameState Attack(GameState s,string target)=>Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:target));
        GameState VillainAttacks(GameState s){k.Top(s,Zone.EncounterDeck,"01104");return Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));}

        Test("her printed Aggression starter (MarvelCDB 41073) is legal; Brunnhilde's Setup sets Death-Glow aside after the mulligan",()=>
        {
            var deck=e.Catalog.Decks["valkyrie-aggression"];
            Check(deck.MarvelCdbDeckId==41073&&DeckRules.Validate(e.Catalog,"valkyrie","aggression",deck.Cards) is {IsValid:true,Count:40},"40 cards, legal");
            foreach(var seed in new uint[]{1,2,3,4,5})
            {
                var s=k.Start(Valk(),seed);
                Check(s.Cards[Glow(s)].Zone==Zone.SetAside&&s.Zones[Zone.Hand].Count+s.Zones[Zone.PlayerDeck].Count==39,"Death-Glow set aside wherever it was (from the opening hand too)");
            }
        });
        Test("Death Perception plays the set-aside Death-Glow in hero form only, onto an enemy; Not this Day. sets it aside from play or the discard pile",()=>
        {
            var a=Start(false);var glow=Glow(a);
            Check(!e.DiscardPlayCards(a).Contains(glow)&&!e.CanPlay(a,glow,out _),"Brunnhilde cannot play it");
            var s=Start();var m=Minion(s);glow=Glow(s);Res(s,1);
            Check(e.DiscardPlayCards(s).Contains(glow)&&e.LegalActions(s).Any(x=>x.Kind==CommandKind.InitiatePlay&&x.SourceId==glow),"Valkyrie can, as if in hand");
            s=PlayCard(s,glow,m);
            Check(s.Cards[glow].Zone==Zone.Upgrades&&s.Cards[glow].AttachedTo==m,"Attached to the minion");
            Check(!e.DiscardPlayCards(s).Contains(glow),"In play, it is no longer offered");
            var b=Start(false);var g=Attach(b,Minion(b));
            b=Apply(b,new(CommandKind.UseAbility,b.Player.Id,b.Player.IdentityId));
            Check(b.Cards[g].Zone==Zone.SetAside&&b.Cards[g].AttachedTo is null,"Not this Day. detaches it and sets it aside");
            var c=Start(false);g=Glow(c);Move(c,g,Zone.PlayerDiscard);
            Check(e.CanUseAbility(c,c.Player.IdentityId),"From her discard pile too (ruling, July 20, 2023)");
            c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,c.Player.IdentityId));Check(c.Cards[g].Zone==Zone.SetAside,"Set aside");
            var d=Start(false);Check(!e.CanUseAbility(d,d.Player.IdentityId),"Already set aside: nothing to do");
        });
        Test("Have at Thee! gains overkill against the Death-Glow enemy (ruling, June 16, 2022); Death-Glow is set aside and readies Valkyrie, who defeated it",()=>
        {
            var s=Start();var m=Minion(s);var g=Attach(s,m);Exhaust(s,s.Player.IdentityId);var vh=s.Villain.Health;
            s=Play(s,"25012",m);
            Check(s.Cards[m].Zone!=Zone.Minions&&s.Villain.Health==vh-5,"7 damage to a 2-hit-point minion: 5 overkill to the villain");
            Check(s.Cards[g].Zone==Zone.SetAside&&s.Cards[s.Player.IdentityId].Ready,"Death-Glow set aside; Valkyrie readied");
            var c=Start();var other=Minion(c);Attach(c,Minion(c,"01102"));Exhaust(c,c.Player.IdentityId);vh=c.Villain.Health;
            c=Play(c,"25012",other);
            Check(c.Cards[other].Zone!=Zone.Minions&&c.Villain.Health==vh&&!c.Cards[c.Player.IdentityId].Ready,"Without Death-Glow: no overkill, no ready");
            var ally=Start();var am=Minion(ally);g=Attach(ally,am);Exhaust(ally,ally.Player.IdentityId);var mock=NewCard(ally,"01083",Zone.Allies);
            ally.Cards[am].Damage=1;ally=Settle(Apply(ally,new(CommandKind.AllyAttack,ally.Player.Id,mock,am)));
            Check(ally.Cards[g].Zone==Zone.SetAside&&!ally.Cards[ally.Player.IdentityId].Ready,"An ally defeated it: set aside, Valkyrie stays exhausted");
        });
        Test("Valhalla and Flight of the Valkyrior respond to the Death-Glow enemy's defeat; Valhalla only after Valkyrie attacks",()=>
        {
            var s=Start();var m=Minion(s);Attach(s,m);var val=NewCard(s,"25004",Zone.Supports);var flight=NewCard(s,"25008",Zone.Upgrades);
            s.Player.Health-=3;var hp=s.Player.Health;s.MainScheme.Threat=10;var hand=s.Zones[Zone.Hand].Count;
            s=Accept(Attack(s,m));
            Check(s.Zones[Zone.Hand].Count==hand+1&&s.Player.Health==hp+1&&!s.Cards[val].Ready,"Valhalla: draw 1, heal 1, exhausted");
            Check(s.Cards[flight].Zone==Zone.PlayerDiscard&&s.MainScheme.Threat==5,"Flight: discarded, 5 threat removed");
            Check(s.Cards[s.Player.IdentityId].Ready,"Death-Glow readied her");
            var a=Start();m=Minion(a);Attach(a,m);val=NewCard(a,"25004",Zone.Supports);flight=NewCard(a,"25008",Zone.Upgrades);var mock=NewCard(a,"01083",Zone.Allies);a.Cards[m].Damage=1;
            a=Apply(a,new(CommandKind.AllyAttack,a.Player.Id,mock,m));
            Check(a.Decision is {} d&&d.Options.Any(o=>o.Value=="flight")&&!d.Options.Any(o=>o.Value=="valhalla"),"An ally's attack: Flight is offered, Valhalla is not");
            var n=Start();var plain=Minion(n);NewCard(n,"25004",Zone.Supports);NewCard(n,"25008",Zone.Upgrades);Attach(n,Minion(n,"01102"));
            n=Attack(n,plain);Check(n.Decision is null,"Another minion's defeat offers neither");
        });
        Test("a villain stage with Death-Glow attached is defeated: Death-Glow is set aside before the next stage, and readies Valkyrie",()=>
        {
            var s=Start();var g=Attach(s,s.Villain.CardId);s.Villain.Health=1;var stage=s.Villain.Stage;
            s=Settle(Attack(s,s.Villain.CardId));
            Check(s.Villain.Stage==stage+1&&s.Cards[g].Zone==Zone.SetAside&&s.Cards[s.Player.IdentityId].Ready,"Next stage; Death-Glow set aside; Valkyrie ready");
        });
        Test("Dragonfang: +2 ATK against the Death-Glow enemy, +1 otherwise; Valkyrie's Spear: +2 DEF defending against it",()=>
        {
            var s=Start();NewCard(s,"25006",Zone.Upgrades);Attach(s,s.Villain.CardId);var vh=s.Villain.Health;
            Check(e.Value(s,s.Player.IdentityId,Stat.Attack)==3,"+1 ATK outside an attack");
            s=Settle(Attack(s,s.Villain.CardId));Check(s.Villain.Health==vh-4,"Basic attack against the Death-Glow villain: 4");
            var o=Start();NewCard(o,"25006",Zone.Upgrades);Attach(o,Minion(o));vh=o.Villain.Health;
            o=Settle(Attack(o,o.Villain.CardId));Check(o.Villain.Health==vh-3,"Against another enemy: 3");
            var q=Start();NewCard(q,"25006",Zone.Upgrades);var m=Minion(q,"01102");q.Cards[m].Status.Tough=0;Attach(q,m);
            q=Play(q,"25018",m);Check(q.Cards[m].Zone!=Zone.Minions,"Quick Strike against the 4-hit-point Death-Glow minion deals 4");
            var d=Start();NewCard(d,"25005",Zone.Upgrades);Check(e.Value(d,d.Player.IdentityId,Stat.Defense)==2,"+1 DEF");
            Attach(d,d.Villain.CardId);var hp=d.Player.Health;d=VillainAttacks(d);d=k.Settle(Fresh(d),defender:d.Player.IdentityId);
            Check(d.Player.Health==hp,"Defending against the Death-Glow villain: DEF 3 stops its 2 ATK");
        });
        Test("Shieldmaiden: Valkyrie defends without exhausting, with +2 DEF (ruling, August 26, 2022); only against the Death-Glow enemy",()=>
        {
            var s=Start();Attach(s,s.Villain.CardId);var shield=NewCard(s,"25011",Zone.Hand);var r=Res(s,1)[0];var hp=s.Player.Health;
            s=VillainAttacks(s);
            Check(s.Window?.Kind==WindowKind.AttackInitiated&&e.InterruptOptions(s).Contains(shield),"Offered as the attack is initiated");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,shield,CardIds:[r],DecisionId:s.Window!.Id));s=Settle(s);
            Check(s.Player.Health==hp&&s.Cards[s.Player.IdentityId].Ready&&s.Cards[shield].Zone==Zone.PlayerDiscard,"Defended for 3, still ready");
            var n=Start();Attach(n,Minion(n));var other=NewCard(n,"25011",Zone.Hand);Res(n,1);n=VillainAttacks(n);
            Check(n.Window is null||!e.InterruptOptions(n).Contains(other),"Not offered against another enemy");
        });
        Test("Trouble in Otherworld: Valkyrie cannot attack the Death-Glow enemy (her allies can); Brunnhilde removes it with [energy][mental]",()=>
        {
            var s=Start();var ob=k.Put(s,"25028",Zone.Supports);var m=Minion(s);Attach(s,m);var mock=NewCard(s,"01083",Zone.Allies);
            Check(!e.EnemyTargets(s,true).Contains(m)&&e.AllyAttackTargets(s,mock).Contains(m),"Valkyrie cannot; Mockingbird can");
            k.Reject(s,new(CommandKind.Attack,s.Player.Id,TargetId:m));
            Check(e.EnemyTargets(s,true).Contains(s.Villain.CardId),"Other enemies stay targets");
            var a=Start(false);ob=k.Put(a,"25028",Zone.Supports);var en=NewCard(a,"01088",Zone.Hand);var me=NewCard(a,"01089",Zone.Hand);
            Check(e.CanUseAbility(a,ob),"Alter-Ego Action available");
            a=Apply(a,new(CommandKind.UseAbility,a.Player.Id,ob));a=Apply(a,new(CommandKind.PlayCard,a.Player.Id,SourceId:ob,CardIds:[en,me]));
            Check(a.Cards[ob].Zone==Zone.Removed,"Removed from the game");
        });
        Test("her nemesis set: Enchantress (reprint) attaches the reprinted Seduced; Powerful Enchantments stops discarding attachments on friendly characters",()=>
        {
            var s=Start(false);var sed=k.Put(s,"25032",Zone.EncounterDeck);var ench=k.Top(s,Zone.EncounterDeck,"25029");
            s=Settle(Run(s,new Effect(EffectKind.RevealCard,ench)));
            Check(s.Cards[sed].Zone==Zone.Attachments&&s.Cards[sed].AttachedTo==s.Player.IdentityId,"Seduced attached to Brunnhilde");
            Res(s,1,"01088");Res(s,1,"01089");
            Check(e.CanUseAbility(s,sed),"Seduced can be discarded");
            var pe=k.Put(s,"25030",Zone.SideSchemes);s.Cards[pe].Counters["threat"]=3;
            Check(!e.CanUseAbility(s,sed)&&!e.LegalActions(s).Any(x=>x.Kind==CommandKind.UseAbility&&x.SourceId==sed),"Not while Powerful Enchantments is in play");
            k.Reject(s,new(CommandKind.UseAbility,s.Player.Id,sed));
            var h=Start();var gl=k.Put(h,"02019",Zone.Attachments);h.Cards[gl].AttachedTo=h.Villain.CardId;k.Put(h,"25030",Zone.SideSchemes);Res(h,2,"01088");
            Check(e.CanUseAbility(h,gl),"An attachment on an enemy is not affected");
        });
        Test("Aragorn: +4 hit points and Aerial in both forms (RR v1.8 errata)",()=>
        {
            var s=Start(false);var max=s.Player.MaxHealth;var hp=s.Player.Health;
            s=Play(s,"25007");Check(s.Player.MaxHealth==max+4&&s.Player.Health==hp+4&&e.HasTrait(s,s.Player.IdentityId,"Aerial"),"Brunnhilde: +4, Aerial");
            s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Check(s.Player.MaxHealth==max+4&&e.HasTrait(s,s.Player.IdentityId,"Aerial"),"Valkyrie keeps them");
        });
        Test("Annabelle Riggs, Visit Valhalla and Chooser of the Slain",()=>
        {
            var s=Start(false);var ann=NewCard(s,"25003",Zone.Allies);var hat=k.Top(s,Zone.PlayerDeck,"25012");
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,ann)),hat);
            Check(s.Zones[Zone.Hand].Contains(hat)&&!s.Cards[ann].Ready,"Annabelle: a Valkyrie card from the top 5");
            var v=Start(false);var fang=k.Put(v,"25006",Zone.PlayerDiscard);v=Play(v,"25009");
            Check(v.Zones[Zone.Hand].Contains(fang),"Visit Valhalla returns a Valkyrie card");
            var c=Start();foreach(var id in c.Zones[Zone.EncounterDeck].Where(x=>e.Definition(c,x).Type=="minion").ToList())Move(c,id,Zone.Removed);
            var sand=k.Put(c,"01102",Zone.EncounterDiscard);var deck=c.Zones[Zone.PlayerDeck].Count;
            c=Play(c,"25010");
            Check(c.Zones[Zone.Minions].Contains(sand)&&GameEngine.EngagedPlayer(c,sand)==c.Player&&c.Zones[Zone.PlayerDeck].Count==deck-2,"From the discard pile, engaged; draw 2");
            var none=Start();foreach(var id in none.Zones[Zone.EncounterDeck].Concat(none.Zones[Zone.EncounterDiscard]).Where(x=>e.Definition(none,x).Type=="minion").ToList())Move(none,id,Zone.Removed);
            deck=none.Zones[Zone.PlayerDeck].Count;none=Play(none,"25010");Check(none.Zones[Zone.PlayerDeck].Count==deck,"No minion: no draw (ruling, April 2025)");
        });
        Test("Quick Strike, Smash the Problem and The Best Defense… read your hero's ATK",()=>
        {
            var q=Start();var vh=q.Villain.Health;q=Play(q,"25018",q.Villain.CardId);Check(q.Villain.Health==vh-2,"Quick Strike: 2");
            var t=Start();t.MainScheme.Threat=10;NewCard(t,"25006",Zone.Upgrades);t=Play(t,"25019",take:t.MainScheme.CardId);
            Check(t.MainScheme.Threat==7&&!t.Cards[t.Player.IdentityId].Ready,"Smash the Problem: ATK 3 threat, hero exhausted");
            var x=Start();Exhaust(x,x.Player.IdentityId);Check(!e.CanPlay(x,NewCard(x,"25019",Zone.Hand),out _),"An exhausted hero cannot pay its cost");
            var b=Start();NewCard(b,"25020",Zone.Hand);var hp=b.Player.Health;b=VillainAttacks(b);b=k.Settle(Fresh(b),defender:b.Player.IdentityId,useInterrupt:true);
            Check(b.Player.Health==hp,"Defending with ATK 2 against 2");
            var n=Start();hp=n.Player.Health;n=VillainAttacks(n);n=k.Settle(Fresh(n),defender:n.Player.IdentityId);Check(n.Player.Health==hp-1,"With DEF 1: 1 damage");
        });
        Test("Thor (Odinson): for [energy], his attack resolves against each minion engaged with that player; Throg gains a tough card when you are engaged",()=>
        {
            var s=Start();var thor=NewCard(s,"25013",Zone.Allies);var ms=new[]{Minion(s),Minion(s),Minion(s)};var en=NewCard(s,"01088",Zone.Hand);
            s=Apply(s,new(CommandKind.AllyAttack,s.Player.Id,thor,ms[0]));
            Check(s.Window?.Kind==WindowKind.AllyAttacking&&e.InterruptOptions(s).Contains(thor),"Thor's interrupt is offered");
            s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,thor,CardIds:[en],DecisionId:s.Window!.Id));s=Settle(s,ms[2]);
            Check(ms.All(m=>s.Cards[m].Zone!=Zone.Minions),"All three minions defeated");
            var p=Start();thor=NewCard(p,"25013",Zone.Allies);var two=new[]{Minion(p),Minion(p)};p=Settle(Apply(p,new(CommandKind.AllyAttack,p.Player.Id,thor,two[0])));
            Check(p.Cards[two[0]].Zone!=Zone.Minions&&p.Cards[two[1]].Zone==Zone.Minions,"Passed: only the target");
            var g=Start();Minion(g);var throg=NewCard(g,"25014",Zone.Hand);g=PlayCard(g,throg,take:"tough");Check(g.Cards[throg].Status.Tough==1,"Throg: tough while engaged");
            var f=Start();throg=NewCard(f,"25014",Zone.Hand);f=PlayCard(f,throg);Check(f.Cards[throg].Zone==Zone.Allies&&f.Cards[throg].Status.Tough==0,"Throg: none without a minion");
        });
        Test("The Bifrost plays an Asgard ally from the deck, paying its cost, not from hand (ruling, July 6, 2022); a cancelled payment returns it",()=>
        {
            var s=Start(false);var bif=NewCard(s,"25023",Zone.Supports);var jane=k.Put(s,"13011",Zone.PlayerDeck);Res(s,4);var vh=s.Villain.Health;
            s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,bif)),jane);
            Check(s.Payment?.CardId==jane&&e.DiscardPlayCards(s).Contains(jane),"Paying for the ally, shown in hand");
            s=Settle(Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:jane,CardIds:s.Zones[Zone.Hand].Take(4).ToList())));
            Check(s.Zones[Zone.Allies].Contains(jane)&&s.Villain.Health==vh&&!s.Cards[bif].Ready,"In play; her from-hand response does not resolve");
            var h=Start();vh=h.Villain.Health;h=Play(h,"13011");Check(h.Villain.Health==vh-2,"Played from hand, she deals 2");
            var c=Start(false);bif=NewCard(c,"25023",Zone.Supports);jane=k.Put(c,"13011",Zone.PlayerDeck);Res(c,4);
            c=Apply(Settle(Apply(c,new(CommandKind.UseAbility,c.Player.Id,bif)),jane),new(CommandKind.CancelPayment,c.Player.Id));
            Check(c.Zones[Zone.PlayerDeck].Contains(jane)&&c.Payment is null,"Cancelled: back in the deck");
            var no=Start(false);Res(no,1);Check(e.CanPlay(no,NewCard(no,"25023",Zone.Hand),out _),"Brunnhilde is Asgard: playable");
        });
        Test("Godlike Stamina, Anticipation, Problem Solvers, Cosmic Alliance and Leadership Training",()=>
        {
            var s=Start();s.Player.Health-=3;var hp=s.Player.Health;s.Player.Status.Stunned=1;s=Play(s,"25024",take:"stunned");
            Check(s.Player.Health==hp+2&&s.Player.Status.Stunned==0,"Godlike Stamina: heal 2, discard stunned");
            var a=Start();var ant=NewCard(a,"25035",Zone.Upgrades);Exhaust(a,a.Player.IdentityId);var m=k.Top(a,Zone.EncounterDeck,"01102");
            a=Run(a,new Effect(EffectKind.RevealCard,m));while(a.Acknowledgment is not null)a=k.Ack(a);
            Check(a.Window?.Kind==WindowKind.MinionEngaging&&e.InterruptOptions(a).Contains(ant),"Anticipation offered as the minion engages");
            a=Settle(Apply(a,new(CommandKind.Interrupt,a.Player.Id,ant,DecisionId:a.Window!.Id)));
            Check(a.Cards[a.Player.IdentityId].Ready&&a.Cards[ant].Zone==Zone.PlayerDiscard,"Hero readied, Anticipation discarded");
            var p=Start();var angela=NewCard(p,"18011",Zone.Allies);var side=k.Put(p,"01109",Zone.SideSchemes);p.Cards[side].Counters["threat"]=3;p.MainScheme.Threat=5;
            p=Play(p,"25033");
            Check(p.MainScheme.Threat==4&&p.Cards[side].Counters["threat"]==2&&!p.Cards[angela].Ready&&!p.Cards[p.Player.IdentityId].Ready,"Problem Solvers: X=1 from each scheme");
            var c=Start();angela=NewCard(c,"18011",Zone.Allies);Exhaust(c,angela);Exhaust(c,c.Player.IdentityId);c=Play(c,"25036");
            Check(c.Cards[angela].Ready&&c.Cards[c.Player.IdentityId].Ready,"Cosmic Alliance readies both");
            var t=Start(false);var lt=NewCard(t,"25034",Zone.Hand);t=PlayCard(t,lt);Check(t.Cards[lt].Counters.GetValueOrDefault("training")==2,"Leadership Training: 2 training counters");
        });
        Test("a checkpoint keeps Death-Glow set aside and playable; the Bifrost payment survives a restart",()=>
        {
            var s=Start();var r=Fresh(s);Check(e.DiscardPlayCards(r).Contains(Glow(r))&&e.Checkpoint(r)==e.Checkpoint(s),"Restored identically");
            var b=Start(false);var bif=NewCard(b,"25023",Zone.Supports);var jane=k.Put(b,"13011",Zone.PlayerDeck);Res(b,4);
            b=Settle(Apply(b,new(CommandKind.UseAbility,b.Player.Id,bif)),jane);var rb=Fresh(b);Check(rb.Payment?.CardId==jane&&e.CanPlay(rb,jane,out _,true),"Payment restored");
        });
        Test("an upgrade another player attached to an enemy is discarded with it to that player's discard pile (Spider-Tracer)",()=>
        {
            var s=e.Create("two",7,setup:Valk(new SeatSetup("spider-man","spider-man-justice-core")));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);
            if(s.Player.Form!=Form.Hero)s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var m=Minion(s);var other=s.Players[1];
            var tracer=NextId(s);s.Cards[tracer]=new(tracer,"01007",other.Id,Zone.Upgrades);s.ZonesOf(1)[Zone.Upgrades].Add(tracer);s.Cards[tracer].AttachedTo=m;
            s=k.Settle(Fresh(Attack(s,m)));
            Check(s.Cards[m].Zone!=Zone.Minions&&s.Cards[tracer].Zone==Zone.PlayerDiscard&&s.ZonesOf(1)[Zone.PlayerDiscard].Contains(tracer),"Spider-Tracer is in Peter Parker's discard pile");
        });
        Test("Valkyrie plays to a result; her pack's aspect and basic cards with Valkyrie and Thor (stress decks, fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Valk(),new GameSetup("valkyrie","valkyrie-aggression","ultron","standard",["under_attack"]),new GameSetup("valkyrie","valkyrie-aggression","loki","standard",["enchantress"]),
                new GameSetup("valkyrie","valkyrie-aggression","klaw","standard",["masters_of_evil"],Seats:[new("thor","thor-aggression")])})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.5-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            foreach(var hero in new[]{"valkyrie","thor"})foreach(var aspect in DeckRules.Aspects)
            {
                var cards=DeckRules.Signature(e.Catalog,hero);
                var pack=e.Catalog.Definitions.Values.Where(d=>d.PackCode=="valk"&&(d.Aspect==aspect||d.Aspect=="basic")&&d.Type is not ("hero" or "alter_ego")&&d.SetCode!="valk"
                    &&!(hero=="thor"&&d.Id=="25013")).OrderBy(d=>d.Id).ToList();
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
                var setup=k.Setup(hero,"ultron") with {Deck="2000000251",DeckList=new("Valkyrie pack stress",aspect,cards,"test")};
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.5-import-failures");Check(result.Passed,hero+" "+aspect+" seed "+seed+": "+result.Failure);}
            }
            Check(new[]{"25002","25012","25013","25023","25033","25035"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Death-Glow, Have at Thee!, Thor, The Bifrost, Problem Solvers and Anticipation were seen: "+string.Join(",",new[]{"25002","25012","25013","25023","25033","25035"}.Where(c=>!coverage.DefinitionsSeen.ContainsKey(c))));
        });
    }
}
