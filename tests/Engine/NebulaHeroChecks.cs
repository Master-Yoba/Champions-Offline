using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.1: Nebula. Rules: her cards (Combat Protocols, the Technique upgrades' Specials), the rulesheet, RR v1.8 (Piercing,
// Overkill, Stalwart, Guard, Patrol, Crisis), and the FFG rulings recorded in docs/rules/rulings.md.
static class NebulaHeroChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Nebula(string scenario="rhino",string module="bomb_scare",params SeatSetup[] seats)=>new("nebula","nebula-justice",scenario,"standard",[module],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string scenario="rhino",string module="bomb_scare"){var s=k.Start(Nebula(scenario,module),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value==take||o.Value.StartsWith(take+":",StringComparison.Ordinal))?.Value,useInterrupt:use);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);if(zone is Zone.Upgrades or Zone.Supports or Zone.Allies)s.Cards[id].Ready=true;return id;}
        GameState Play(GameState s,string code,string? target=null,string? take=null,int pay=-1,string resource="01089")
        {
            var id=NewCard(s,code,Zone.Hand);for(var i=0;i<4;i++)NewCard(s,resource,Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:s.Zones[Zone.Hand].Where(c=>c!=id&&e.Definition(s,c).Type=="resource").Take(pay>=0?pay:Math.Max(1,p.Cost)).ToList()));
            return Settle(s,take);
        }
        GameState TurnBegins(GameState s){s.Queue.Insert(0,new Effect(EffectKind.Chosen,s.Player.IdentityId,Detail:"protocols"));s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}

        Test("her printed Justice starter (MarvelCDB 34680) is legal; MarvelCDB lacked Lethal Weapon's +1 ATK",()=>
        {
            var deck=e.Catalog.Decks["nebula-justice"];
            Check(deck.MarvelCdbDeckId==34680&&DeckRules.Validate(e.Catalog,"nebula","justice",deck.Cards) is {IsValid:true,Count:40},"40 cards, legal");
            Check(e.Catalog.Definitions["22030"].Attack==1,"Lethal Weapon prints +1 ATK");
        });
        Test("Combat Protocols: each Technique's Special at the start of her turn, in the order chosen; resolved ones are discarded, replaced or impossible ones stay",()=>
        {
            var s=Start();var wm=NewCard(s,"22007",Zone.Upgrades);var up=NewCard(s,"22006",Zone.Upgrades);var vh=s.Villain.Health;
            s=Settle(TurnBegins(s),s.Villain.CardId);
            Check(s.Villain.Health==vh-4&&s.Player.Status.Tough==1&&s.Cards[wm].Zone==Zone.PlayerDiscard&&s.Cards[up].Zone==Zone.PlayerDiscard,"Weapons Master's 4 damage, Unyielding Persistence's tough card; both discarded");
            var t=Start();t.Player.Status.Tough=1;var up2=NewCard(t,"22006",Zone.Upgrades);t=Settle(TurnBegins(t));
            Check(t.Cards[up2].Zone==Zone.Upgrades,"Already tough: Unyielding Persistence stays (ruling 71)");
            var f=Start();f.Player.Status.Confused=1;var ca=NewCard(f,"22004",Zone.Upgrades);f.MainScheme.Threat=5;f=Settle(TurnBegins(f));
            Check(f.Cards[ca].Zone==Zone.Upgrades&&f.Player.Status.Confused==0&&f.MainScheme.Threat==5,"Confused replaces Cutthroat's thwart; it stays (ruling, October 2024)");
            var w=Start();w.MainScheme.Threat=2;var ca2=NewCard(w,"22004",Zone.Upgrades);w=Settle(TurnBegins(w));
            Check(w.MainScheme.Threat==0&&w.Cards[ca2].Zone==Zone.PlayerDiscard,"Cutthroat removes as much threat as there is and is discarded (ruling 71)");
        });
        Test("Technique constants in hero form: piercing and overkill, +1 THW and ATK with stalwart, retaliate 1, 1 less attack damage after tough, guard and crisis ignored",()=>
        {
            var s=Start();var me=s.Player.IdentityId;var atk=e.Value(s,me,Stat.Attack);var thw=e.Value(s,me,Stat.Thwart);
            NewCard(s,"22004",Zone.Upgrades);NewCard(s,"22006",Zone.Upgrades);NewCard(s,"22007",Zone.Upgrades);
            Check(e.HasKeyword(s,me,Keyword.Piercing)&&e.HasKeyword(s,me,Keyword.Overkill)&&e.HasKeyword(s,me,Keyword.Retaliate)&&e.HasKeyword(s,me,Keyword.Stalwart),"Piercing, overkill, retaliate, stalwart");
            Check(e.Value(s,me,Stat.Attack)==atk+1&&e.Value(s,me,Stat.Thwart)==thw+1,"+1 ATK and +1 THW");
            s.Player.Status.Stunned=1;s=Settle(Run(s,new Effect(EffectKind.Draw,me,Amount:0)));Check(s.Player.Status.Stunned==0,"Stalwart: her stun card is removed");
            var a=Start(false);NewCard(a,"22004",Zone.Upgrades);Check(!e.HasKeyword(a,a.Player.IdentityId,Keyword.Piercing),"Alter-ego: no constant");
            var g=Start();var guard=k.Put(g,"01120",Zone.Minions);g.Cards[guard].AssignedTo=g.Player.Id;Check(!e.EnemyTargets(g,true).Contains(g.Villain.CardId),"A guard minion protects the villain");
            NewCard(g,"22005",Zone.Upgrades);Check(e.EnemyTargets(g,true).Contains(g.Villain.CardId),"Evasive Maneuvering: guard ignored");
            var c=Start();c.MainScheme.Threat=3;var crisis=k.Put(c,"01108",Zone.SideSchemes);c.Cards[crisis].Counters["threat"]=2;
            var before=e.SchemeTargets(c,c.Player.IdentityId).Contains(c.MainScheme.CardId);NewCard(c,"22005",Zone.Upgrades);
            Check(!before&&e.SchemeTargets(c,c.Player.IdentityId).Contains(c.MainScheme.CardId),"Evasive Maneuvering: the crisis icon ignored");
            var d=Start();NewCard(d,"22008",Zone.Upgrades);var hp=d.Player.Health;k.Top(d,Zone.EncounterDeck,"01104");
            d=Run(d,new Effect(EffectKind.Activate,d.Villain.CardId,Detail:"attack"));d=k.Settle(Fresh(d),defender:"none");
            Check(hp-d.Player.Health==Math.Max(0,e.VillainAttack(d)-1),$"Wide Stance: 1 less damage from the attack ({hp-d.Player.Health})");
        });
        Test("Lethal Intent (X), Combat Ready, the Gamora ally, Cybernetic Upgrades",()=>
        {
            var s=Start();var wm=NewCard(s,"22007",Zone.Upgrades);var up=NewCard(s,"22006",Zone.Upgrades);var vh=s.Villain.Health;
            // "Up to X" asks even when X covers every Technique, since none may be chosen (Q3.3 P20).
            var li=NewCard(s,"22010",Zone.Hand);for(var i=0;i<4;i++)NewCard(s,"01089",Zone.Hand);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:li));s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:li,CardIds:s.Zones[Zone.Hand].Where(c=>c!=li&&e.Definition(s,c).Type=="resource").Take(2).ToList()));
            for(var i=0;i<10&&s.Decision is null&&s.Acknowledgment is not null;i++)s=k.Ack(Fresh(s));
            Check(s.Decision is {MinSelections:0} pick&&pick.Options.Count==2,"Choose up to 2 of the 2 Techniques, or none");
            s=Apply(s,new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision!.Id,ChoiceId:string.Join(',',s.Decision.Options.Select(o=>o.Id))));
            s=Settle(s,s.Villain.CardId);
            Check(s.Villain.Health==vh-4&&s.Player.Status.Tough==1&&s.Cards[wm].Zone==Zone.Upgrades&&s.Cards[up].Zone==Zone.Upgrades,"X=2: both Specials resolve; the Techniques stay");
            var a=Start(false);foreach(var c in a.Zones[Zone.PlayerDeck].Where(c=>e.HasTrait(a,c,"Technique")).ToList())Move(a,c,Zone.PlayerDiscard);var tech=k.Top(a,Zone.PlayerDeck,"22006");k.Top(a,Zone.PlayerDeck,"01088");
            a=Play(a,"22009",take:"dig");Check(a.Cards[tech].Zone==Zone.Upgrades&&a.Player.Status.Tough==1,"Combat Ready: discarded to a Technique, put into play, its Special resolved");
            var g=Start();var up2=NewCard(g,"22006",Zone.Upgrades);g=Play(g,"22002",take:"special");Check(g.Player.Status.Tough==1&&g.Cards[up2].Zone==Zone.Upgrades,"Gamora: a Technique's Special resolved, the Technique stays");
            var c2=Start(false);var hand=c2.Zones[Zone.Hand].Count;c2=Play(c2,"22004",take:"draw");Check(c2.Zones[Zone.Hand].Count==hand+3+2,"Cybernetic Upgrades: 2 cards drawn after playing a Technique (3 unspent resources left in hand)");
        });
        Test("the Justice cards: Eros, Wraith, Venom, Justice Served, One Way or Another, Brains Over Brawn",()=>
        {
            var s=Start();var m1=k.Put(s,"01103",Zone.Minions);s.Cards[m1].AssignedTo=s.Player.Id;var m2=k.Put(s,"01104",Zone.Minions);
            s=Play(s,"22011",pay:3,resource:"01089");Check(s.Cards[m1].Status.Confused==1,"Eros: minions confused, one per [mental] paid (rulings 9, 19)");
            var o=Start();var deck=o.Zones[Zone.EncounterDeck].Count;var hand=o.Zones[Zone.Hand].Count;k.Put(o,"01107",Zone.EncounterDeck);var schemes=o.Zones[Zone.SideSchemes].Count;o=Play(o,"22015",pay:0);
            Check(o.Zones[Zone.SideSchemes].Count>schemes&&o.Zones[Zone.Hand].Count==hand+4+3,"One Way or Another: a side scheme revealed, 3 cards drawn (4 unspent resources left in hand)");
            var n=Start();foreach(var c in n.Zones[Zone.EncounterDeck].Where(c=>e.Definition(n,c).Type=="side_scheme").ToList())Move(n,c,Zone.Removed);var owa=NewCard(n,"22015",Zone.Hand);
            Check(!e.CanPlay(n,owa,out _),"No side scheme to find: it cannot be played (ruling 29)");
            var j=Start();var served=NewCard(j,"22014",Zone.Upgrades);j.Cards[j.Player.IdentityId].Ready=true;var side=k.Put(j,"01107",Zone.SideSchemes);j.Cards[side].Counters["threat"]=1;
            j=Apply(j,new(CommandKind.Thwart,j.Player.Id,TargetId:side));j=Settle(j,use:true);
            Check(j.Cards[served].Zone==Zone.PlayerDiscard&&j.Cards[j.Player.IdentityId].Ready,"Justice Served readies her after she thwarts the last threat");
            var b=Start();b.MainScheme.Threat=5;var bvh=b.Villain.Health;var bob=NewCard(b,"22018",Zone.Hand);for(var i=0;i<3;i++)NewCard(b,"01089",Zone.Hand);var thw=e.Value(b,b.Player.IdentityId,Stat.Thwart);
            b=Apply(b,new(CommandKind.Thwart,b.Player.Id,TargetId:b.MainScheme.CardId));
            for(var i=0;i<6&&b.Window is not {Kind:WindowKind.HeroThwartResolved};i++)b=b.Acknowledgment is not null?k.Ack(Fresh(b)):b;
            Check(b.Window is {Kind:WindowKind.HeroThwartResolved}&&e.InterruptOptions(b).Contains(bob),"Brains Over Brawn is offered after a basic thwart");
            b=Apply(b,new(CommandKind.Interrupt,b.Player.Id,SourceId:bob,CardIds:b.Zones[Zone.Hand].Where(c=>c!=bob).Take(2).ToList(),DecisionId:b.Window!.Id));b=Settle(b,b.Villain.CardId);
            Check(bvh-b.Villain.Health==thw,$"Brains Over Brawn: damage equal to her THW ({bvh-b.Villain.Health})");
            var v=Start();var venom=NewCard(v,"22013",Zone.Allies);v.MainScheme.Threat=0;var vt=k.Put(v,"01107",Zone.SideSchemes);v.Cards[vt].Counters["threat"]=1;
            v=Settle(Apply(v,new(CommandKind.AllyThwart,v.Player.Id,venom,vt)));Check(v.Cards[venom].Damage==Math.Max(0,e.Catalog.Definitions["22013"].ThwartConsequence-1),"Venom: 1 less consequential damage with no threat on the main scheme");
        });
        Test("her nemesis set and obligation: Gamora, Self-Preservation, Lethal Weapon, Old Rivals, Inferiority Complex",()=>
        {
            var s=Start();var ally=NewCard(s,"22002",Zone.Allies);var gamora=k.Put(s,"22028",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),gamora));
            Check(s.Cards[ally].Zone==Zone.PlayerDiscard&&s.Zones[Zone.Minions].Contains(gamora),"Gamora (the minion) discards the Gamora ally as she enters play");
            var p=Start();var me=p.Player.IdentityId;var atk=e.Value(p,me,Stat.Attack);var sp=k.Put(p,"22029",Zone.SideSchemes);p.Cards[sp].Counters["threat"]=2;var gm=k.Put(p,"22028",Zone.Minions);p.Cards[gm].AssignedTo=p.Player.Id;
            Check(e.Value(p,me,Stat.Attack)==atk-1&&e.Value(p,gm,Stat.Attack)==e.Catalog.Definitions["22028"].Attack+1&&e.HasKeyword(p,gm,Keyword.Piercing),"Self-Preservation: Nebula -1, Gamora +1 ATK and piercing");
            var lw=k.Put(p,"22030",Zone.EncounterDeck);var before=e.Value(p,gm,Stat.Attack);p=Settle(e.RevealEncounter(Fresh(p),lw));
            Check(p.Cards[lw].AttachedTo==gm&&e.Value(p,gm,Stat.Attack)==before+1,"Lethal Weapon attaches to Gamora: +1 ATK");
            var r=Start();var ga=NewCard(r,"22002",Zone.Allies);var hp=r.Player.Health;var rivals=k.Put(r,"22031",Zone.EncounterDeck);r=Settle(e.RevealEncounter(Fresh(r),rivals));
            Check(hp-r.Player.Health==e.Value(r,ga,Stat.Attack)&&r.Cards[ga].Ready,"Old Rivals: the Gamora ally attacks you without exhausting");
            var none=Start();var rv=k.Put(none,"22031",Zone.EncounterDeck);none=Settle(e.RevealEncounter(Fresh(none),rv));Check(none.Events.Any(x=>x.Kind=="Surge"),"No Gamora: Old Rivals gains surge");
            var o=Start(false);var t1=NewCard(o,"22004",Zone.Upgrades);var ic=k.Put(o,"22027",Zone.EncounterDeck);o=Settle(e.RevealEncounter(Fresh(o),ic),"consequence");
            Check(o.Cards[t1].Zone==Zone.PlayerDiscard||o.Cards[ic].Zone==Zone.Removed,"Inferiority Complex: its Techniques discarded (or Nebula exhausts)");
        });
        Test("the other cards of the pack: Energy Spear, Guardians of the Galaxy, Defensive Training, Honorary Guardian, Daughters of Thanos",()=>
        {
            var s=Start();var cosmo=NewCard(s,"17020",Zone.Allies);var atk=e.Value(s,cosmo,Stat.Attack);s=Play(s,"22032",cosmo);
            Check(e.Value(s,cosmo,Stat.Attack)==atk+2&&e.HasKeyword(s,cosmo,Keyword.Piercing),"Energy Spear: +2 ATK and piercing on a Guardian ally");
            var h=Start();var mock=NewCard(h,"01083",Zone.Allies);var hp=e.HitPoints(h,mock);h=Play(h,"22035",mock);
            Check(e.HitPoints(h,mock)==hp+1&&e.HasTrait(h,mock,"Guardian"),"Honorary Guardian: +1 hit point and the Guardian trait");
            var d=Start(false);var training=NewCard(d,"22034",Zone.Supports);d.Cards[training].Counters["training"]=2;var ev=NewCard(d,"01077",Zone.PlayerDiscard);
            d=Settle(Apply(d,new(CommandKind.UseAbility,d.Player.Id,SourceId:training)),ev);Check(d.Zones[Zone.PlayerDeck].Contains(ev)&&d.Cards[training].Counters["training"]==1,"Defensive Training: a Protection event back into the deck");
            var t=Start();var hand=t.Zones[Zone.Hand].Count;NewCard(t,"22002",Zone.Allies);t=Play(t,"22022");Check(t.Zones[Zone.Hand].Count==hand+3+3,"Daughters of Thanos: 3 cards drawn with Gamora in play (3 unspent resources left in hand)");
        });
        Test("Nebula plays to a result: solo against several villains, multi-handed with Gamora (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Nebula(),Nebula("thanos","black_order"),Nebula("collector-infiltrate","menagerie_medley"),Nebula("klaw","masters_of_evil",new SeatSetup("gamora","gamora-aggression"))})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.1-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            Check(new[]{"22004","22007","22010"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Techniques and Lethal Intent were seen");
        });
    }
}
