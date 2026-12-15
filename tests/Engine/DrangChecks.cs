using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C8.1: The Galaxy's Most Wanted scenario #1, Brotherhood of Badoon, with Band of Badoon and Ship Command. Rules: RR v1.8
// (Hinder X, Patrol, Peril, Stalwart, Amplify Icon, Hazard Icon, First Player, Ownership and Control), the rulebook
// (docs/rules/galaxys-most-wanted-rules.md: keywords, Ship Command FAQ, stalwart FAQ) and the printed cards.
static class DrangChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C8.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Drang(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core",params SeatSetup[] seats)=>
            new(identity,deck,"drang",difficulty,["band_of_badoon"],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true,string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core"){var s=k.Start(Drang(difficulty,identity,deck),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Two(){var s=e.Create("mp",7,setup:Drang(seats:new SeatSetup("she-hulk","she-hulk-aggression-core")));for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));return k.Settle(s);}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(Fresh(s),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(Fresh(s),id);}
        // Reveal a card and pass the windows before its first choice.
        GameState RevealToChoice(GameState s,string code){s=Reveal(s,code);for(var n=0;n<20&&s.Decision is null;n++){if(s.Window is {} w)s=Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else if(s.Acknowledgment is not null)s=k.Ack(s);else break;}return s;}
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        string Ship(GameState s)=>s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId=="16063");
        string Milano(GameState s)=>s.Cards.Values.Single(c=>c.DefinitionId=="16142").Id;
        int Barrage(GameState s)=>s.Cards[Ship(s)].Counters.GetValueOrDefault("barrage");
        string Side(GameState s,string code)=>s.Zones[Zone.SideSchemes].Single(c=>s.Cards[c].DefinitionId==code);
        int Threat(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault("threat");
        string Attach(GameState s,string code){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=s.Villain.CardId;return id;}
        GameState Activate(GameState s,string enemy,string detail,string defender="none")=>Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:detail)),defender);
        bool MilanoAction(GameState s,string id)=>e.LegalActions(s).Any(a=>a.Kind==CommandKind.UseAbility&&a.SourceId==id);

        Test("setup: Badoon Ship and the Milano in play, the Milano under the first player's control; starting threat and the expert stages",()=>
        {
            var s=Start();
            Check(s.Zones[Zone.Environments].Any(c=>s.Cards[c].DefinitionId=="16063"),"Badoon Ship is in play");
            var milano=Milano(s);
            Check(s.Zones[Zone.Supports].Contains(milano)&&s.Cards[milano].OwnerId=="encounter"&&s.Cards[milano].ControllerId==s.Player.Id&&s.Cards[milano].Ready,"The Milano is the first player's, owned by the scenario");
            Check(!s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Any(c=>s.Cards[c].DefinitionId is "16063" or "16142"),"Neither stays in the encounter deck");
            Check(s.MainScheme.Threat==2&&s.MainScheme.Limit==100,"Terrestrial Invasion starts with 2 threat solo");
            Check(e.Catalog.Setups.Any(x=>x.Scenario=="drang"&&x.Difficulty=="expert"&&x.Modules.SequenceEqual(["band_of_badoon"])),"Standard and expert offered with Band of Badoon");
            Check(e.Catalog.ScenarioModules["drang"].All(m=>!m.Contains("ship_command")&&!m.Contains("brotherhood_of_badoon")),"Its own sets are not module choices");
            var x=Start(difficulty:"expert");Check(e.Definition(x,x.Villain.CardId).Stage=="II"&&x.Zones[Zone.SetAside].Any(c=>x.Cards[c].DefinitionId=="16060"),"Expert: Drang (II), then (III)");
            Check(x.Zones[Zone.Attachments].Any(c=>x.Cards[c].DefinitionId=="16064"),"Expert setup reveals Drang (II): Drang's Spear attached");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("multi-handed: starting threat per player, the Milano follows the first player token and gives any player a wild resource",()=>
        {
            var s=Two();
            Check(s.MainScheme.Threat==4,"2 per player: 4 threat with two players");
            var milano=Milano(s);
            Check(s.ZonesOf(0)[Zone.Supports].Contains(milano)&&e.Catalog.Definitions["16142"].Rules.Has(Keyword.Permanent),"The first player controls the Milano");
            // Player 2 pays with the Milano's wild resource.
            Check(s.CurrentPlayer==0,"Player 1 acts first");
            s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));s=Settle(s);
            Check(s.CurrentPlayer==1,"Player 2's turn");
            Check(e.ResourceAbilities(s).Any(a=>a.Id==milano&&a.Symbol=="Wild"),"Player 2 can generate the Milano's wild resource");
            Check(!MilanoAction(s,s.MainScheme.CardId),"Only the first player may use a First Player Action");
            // End the round: the first player token passes and the Milano with it.
            for(var n=0;n<40&&s.Round==1&&s.Phase!=Phase.GameOver;n++)
            {
                if(s.Phase==Phase.Discard){foreach(var c in s.Zones[Zone.Hand].Skip(e.HandSize(s)).ToList())s=Apply(s,new(CommandKind.DiscardCard,s.Player.Id,SourceId:c));s=Apply(s,new(CommandKind.ConfirmDiscard,s.Player.Id));continue;}
                if(s.Phase==Phase.Player){s=Apply(s,new(CommandKind.EndTurn,s.Player.Id));continue;}
                if(s.Phase==Phase.VillainBoundary){s=e.CompleteRound(s);continue;}
                s=Settle(s);
            }
            Check(s.FirstPlayer==1&&s.ZonesOf(1)[Zone.Supports].Contains(milano)&&s.Cards[milano].ControllerId==s.Players[1].Id,"The Milano moved to the new first player");
            Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Checkpoint roundtrip");
        });
        Test("Charge Up: after Drang schemes and after villain phase step one, a barrage counter; at 4, 2 indirect damage and the counters removed",()=>
        {
            var s=Start();Boost(s,"01104");var before=Barrage(s);
            s=Activate(s,s.Villain.CardId,"scheme");Check(Barrage(s)==before+1,"After Drang schemes");
            s.Cards[Ship(s)].Counters["barrage"]=3;var hp=s.Player.Health;Boost(s,"01104");
            s=Activate(s,s.Villain.CardId,"scheme");Check(Barrage(s)==0&&s.Player.Health==hp-2,"Fourth counter: 2 indirect damage, counters removed");
            var a=Start();Boost(a,"01104");var b=Barrage(a);a=Activate(a,a.Villain.CardId,"attack");Check(Barrage(a)==b,"Drang (I) attacking: no Charge Up");
            // Step one of the villain phase on Terrestrial Invasion 1B and Bombardment.
            var v=Start();k.Put(v,"16067",Zone.SideSchemes);v.Cards[Side(v,"16067")].Counters["threat"]=3;var c0=Barrage(v);
            v=Run(v,new Effect(EffectKind.StartVillainPhase,v.Villain.CardId));
            for(var n=0;n<50&&v.Phase==Phase.Villain&&!v.Events.Any(x=>x.Kind=="Activation");n++)v=Settle(v);
            Check(Barrage(v)>=c0+2,"Terrestrial Invasion and Bombardment each resolve Charge Up after step one");
        });
        Test("Hinder: side schemes enter with their hinder threat on top of their starting threat, per player",()=>
        {
            foreach(var (code,threat) in new[]{("16066",4),("16068",4),("16144",4),("16069",3),("16067",3)})
            {
                var s=Start();s=Settle(Reveal(s,code));Check(Threat(s,Side(s,code))==threat,$"{code}: {threat} threat solo");
            }
            Check(e.Catalog.Definitions["16068"].Rules.Get(Keyword.Hinder) is {Value:3,Detail:KeywordParser.PerPlayer},"Oppressive Armada's hinder parses despite its reminder text");
            var two=Two();var put=k.Put(two,"16066",Zone.EncounterDeck);two=e.RevealEncounter(Fresh(two),put);two=Settle(two);
            Check(Threat(two,Side(two,"16066"))==6,"Blockade: 2 + 2 per player with two players");
        });
        Test("First Player Action: exhaust the Milano to remove 3 threat, even under crisis (the scheme removes it); Protect the Planet also offers 3 damage to a minion",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var main=s.MainScheme.CardId;
            Check(MilanoAction(s,main),"The main scheme's First Player Action is offered");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:main));s=Settle(s);
            Check(s.MainScheme.Threat==2&&!s.Cards[Milano(s)].Ready,"3 threat removed, the Milano exhausted");
            Check(!MilanoAction(s,main),"Not again while the Milano is exhausted");
            var c=Start();c.MainScheme.Threat=5;c=Settle(Reveal(c,"16066"));var blockade=Side(c,"16066");
            Check(MilanoAction(c,c.MainScheme.CardId)&&MilanoAction(c,blockade)&&!e.SchemeTargets(c,c.Player.IdentityId).Contains(c.MainScheme.CardId),"Blockade's crisis stops the players' thwarts, not the scheme's own action (FFG ruling, Nov 2024, Library Labyrinth)");
            c=Apply(c,new(CommandKind.UseAbility,c.Player.Id,SourceId:blockade));c=Settle(c);Check(Threat(c,blockade)==1,"Blockade: 4 - 3");
            var p=Start();p=Run(p,new Effect(EffectKind.CompleteScheme,p.MainScheme.CardId));p=Settle(p);
            Check(p.Cards[p.MainScheme.CardId].DefinitionId=="16062b","Protect the Planet");
            var grunt=k.Put(p,"16118",Zone.Minions);p.Cards[grunt].AssignedTo=p.Player.Id;p.MainScheme.Threat=5;
            p=Apply(p,new(CommandKind.UseAbility,p.Player.Id,SourceId:p.MainScheme.CardId));
            Check(p.Decision is {} d&&d.Options.Any(o=>o.Value=="threat")&&d.Options.Any(o=>o.Value==grunt),"Threat or a minion");
            p=Choose(p,grunt);p=Settle(p);Check(!p.Zones[Zone.Minions].Contains(grunt),"3 damage defeats Badoon Grunt");
        });
        Test("Patrol: a patrol minion engaged with you stops thwarting the main scheme, not the Milano's action",()=>
        {
            var s=Start();s.MainScheme.Threat=5;var lt=k.Put(s,"16119",Zone.Minions);s.Cards[lt].AssignedTo=s.Player.Id;
            Check(!e.SchemeTargets(s,s.Player.IdentityId).Contains(s.MainScheme.CardId)&&!e.CanThwart(s),"No basic thwart against the main scheme");
            Check(MilanoAction(s,s.MainScheme.CardId),"The Milano's action is not a thwart");
            var ally=k.Put(s,"01083",Zone.Allies);Check(!e.SchemeTargets(s,ally).Contains(s.MainScheme.CardId),"Allies cannot thwart it either");
            Move(s,lt,Zone.EncounterDiscard);Check(e.CanThwart(s),"Gone: thwarting returns");
        });
        Test("Stalwart: Drang's Spear removes and prevents stun and confuse; its Hero Action needs [mental][physical][physical]",()=>
        {
            var s=Start();var status=s.Villain.Status;status.Stunned=1;status.Confused=1;var spear=Attach(s,"16064");
            s=Settle(Run(s,new Effect(EffectKind.Acknowledge,s.Villain.CardId,Detail:"Gains stalwart.")));
            Check(s.Villain.Status is {Stunned:0,Confused:0},"Gaining stalwart removes the status cards (rulebook FAQ)");
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==e.Definition(s,s.Villain.CardId).Attack+1,"+1 ATK");
            s=Run(s,new Effect(EffectKind.Stun,s.Player.IdentityId,s.Villain.CardId));Check(s.Villain.Status.Stunned==0,"Cannot be stunned");
            foreach(var r in new[]{"08008","08006","08006"})k.Put(s,r,Zone.Hand);Check(e.CanUseAbility(s,spear),"Hero Action with its resources");
            var w=Start();Exhaust(w,Milano(w));var sp=Attach(w,"16064");foreach(var r in new[]{"08008","08008","08006"})k.Put(w,r,Zone.Hand);Check(!e.CanUseAbility(w,sp),"Not with other resources (the Milano exhausted)");
        });
        Test("Drang (II) reveals Drang's Spear, or gives a facedown boost card if it is in play; Drang (III) puts discarded minions into play",()=>
        {
            var s=Start();var spear=k.Put(s,"16064",Zone.EncounterDiscard);s=Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,s.Villain.Health));s=Settle(s);
            Check(e.Definition(s,s.Villain.CardId).Stage=="II"&&s.Cards[spear].Zone==Zone.Attachments&&s.Cards[spear].AttachedTo==s.Villain.CardId,"Drang (II) finds the Spear in the discard pile");
            var b=Start();var held=Attach(b,"16064");var boosts=b.Zones[Zone.Boost].Count;b=Run(b,new Effect(EffectKind.Damage,b.Player.IdentityId,b.Villain.CardId,b.Villain.Health));b=Settle(b);
            Check(b.Zones[Zone.Boost].Count(c=>b.Cards[c].AttachedTo==b.Villain.CardId)==1,"Spear already in play: one facedown boost card");
            var x=Start(difficulty:"expert");foreach(var m in x.Zones[Zone.Minions].ToList())Move(x,m,Zone.EncounterDiscard);
            foreach(var code in new[]{"01104","16118","16120","01104"})k.Top(x,Zone.EncounterDeck,code);
            x=Run(x,new Effect(EffectKind.Damage,x.Player.IdentityId,x.Villain.CardId,x.Villain.Health));x=Settle(x);
            Check(e.Definition(x,x.Villain.CardId).Stage=="III","Drang (III)");
            Check(x.Zones[Zone.Minions].Count(m=>x.Cards[m].DefinitionId is "16118" or "16120")==2,"Both discarded minions enter play");
            // FFG ruling (Nov 2024): all engage, then quickstrike attacks, then responses. Badoon Assassin is discarded first,
            // but Hydra Jet-Trooper's quickstrike attack comes before the Assassin's response attack.
            var q=Start(difficulty:"expert");foreach(var m in q.Zones[Zone.Minions].ToList())Move(q,m,Zone.EncounterDiscard);
            foreach(var code in new[]{"01104","01104","04146","16117"})k.Top(q,Zone.EncounterDeck,code);
            var seen=q.Events.Count;q=Run(q,new Effect(EffectKind.Damage,q.Player.IdentityId,q.Villain.CardId,q.Villain.Health));q=Settle(q);
            var attacks=q.Events.Skip(seen).Where(x=>x.Kind=="Activation").Select(x=>x.Message).ToList();
            Check(attacks.Count>=2&&attacks[0].StartsWith("Hydra Jet-Trooper")&&attacks[1].StartsWith("Badoon Assassin"),"Quickstrike before the response attack: "+string.Join(" / ",attacks));
        });
        Test("Amplify: each amplify icon in play adds a boost icon to every boost card of an enemy activation",()=>
        {
            var s=Start();Boost(s,"01104");var hp=s.Player.Health;var atk=e.Value(s,s.Villain.CardId,Stat.Attack);
            s=Activate(s,s.Villain.CardId,"attack");var plain=hp-s.Player.Health;
            var a=Start();a=Settle(Reveal(a,"16069"));a=Settle(Reveal(a,"16144"));Boost(a,"01104");var hp2=a.Player.Health;
            Check(e.AmplifyIcons(a)==2,"Spatial Positioning and Cannonade: two amplify icons");
            a=Activate(a,a.Villain.CardId,"attack");Check(hp2-a.Player.Health==plain+2,"Two more damage from the boost card");
        });
        Test("Badoon Engineer resolves Charge Up when it engages you, after it activates, and as a boost",()=>
        {
            var s=Start();var c0=Barrage(s);s=Settle(Reveal(s,"16065"));Check(Barrage(s)==c0+1,"Engages you");
            var eng=s.Zones[Zone.Minions].Single(m=>s.Cards[m].DefinitionId=="16065");s=Activate(s,eng,"attack");Check(Barrage(s)==c0+2,"After it activates");
            var b=Start();Boost(b,"16065");var c1=Barrage(b);b=Activate(b,b.Villain.CardId,"scheme");Check(Barrage(b)==c1+2,"Boost and Drang's scheme response");
        });
        Test("Band of Badoon: Assassin's +2 attack and boost keywords, Grunt's dealt card and boost entry, Lieutenant, Sentry and Warlord boost icons",()=>
        {
            var s=Start();var hp=s.Player.Health;s=Settle(Reveal(s,"16117"));Check(hp-s.Player.Health==3,"Assassin attacks with 1+2 ATK when it engages your hero (undefended)");
            var ae=Start(hero:false);var hpa=ae.Player.Health;ae=Settle(Reveal(ae,"16117"));Check(ae.Player.Health==hpa,"Not against an alter-ego");
            var p=Start();p.Player.Status.Tough=1;Boost(p,"16117");var assassin=p.Zones[Zone.Boost].Count;var hpp=p.Player.Health;p=Activate(p,p.Villain.CardId,"attack");
            Check(p.Player.Status.Tough==0&&p.Player.Health<hpp,"Boost: piercing discards tough before damage");
            var g=Start();foreach(var m in g.Zones[Zone.Minions].ToList())Move(g,m,Zone.EncounterDiscard);var dealt=g.Zones[Zone.DealtEncounter].Count;g=Settle(Reveal(g,"16118"));
            Check(g.Zones[Zone.DealtEncounter].Count==dealt+1,"Grunt alone: a facedown encounter card");
            var g2=Start();foreach(var m in g2.Zones[Zone.Minions].ToList())Move(g2,m,Zone.EncounterDiscard);var other=k.Put(g2,"16120",Zone.Minions);g2.Cards[other].AssignedTo=g2.Player.Id;var dealt2=g2.Zones[Zone.DealtEncounter].Count;
            g2=Settle(Reveal(g2,"16118"));Check(g2.Zones[Zone.DealtEncounter].Count==dealt2,"Not with another minion engaged");
            // FFG ruling 315: the card Grunt deals during the villain phase is revealed in that phase.
            var gv=Start();foreach(var m in gv.Zones[Zone.Minions].ToList())Move(gv,m,Zone.EncounterDiscard);
            var next=k.Top(gv,Zone.EncounterDeck,"16066");k.Top(gv,Zone.EncounterDeck,"16118");k.Top(gv,Zone.EncounterDeck,"01104");k.Top(gv,Zone.EncounterDeck,"01104");
            gv=Run(gv,new Effect(EffectKind.StartVillainPhase,gv.Villain.CardId));
            for(var n=0;n<80&&gv.Phase==Phase.Villain;n++)gv=Settle(gv);
            Check(gv.Zones[Zone.DealtEncounter].Count==0&&gv.Zones[Zone.SideSchemes].Contains(next),"Grunt's dealt card (Blockade) was revealed in the same villain phase");
            var gb=Start();Boost(gb,"16118");gb=Activate(gb,gb.Villain.CardId,"scheme");Check(gb.Zones[Zone.Minions].Any(m=>gb.Cards[m].DefinitionId=="16118"),"Grunt's boost: it enters play");
            foreach(var (code,attack,extra) in new[]{("16119",false,2),("16119",true,0),("16121",true,2),("16121",false,0)})
            {
                var b=Start();Boost(b,code);var before=b.MainScheme.Threat;var hpb=b.Player.Health;
                b=Activate(b,b.Villain.CardId,attack?"attack":"scheme");
                var printed=e.Catalog.Definitions[code].Boost;
                if(attack)Check(hpb-b.Player.Health==e.Value(b,b.Villain.CardId,Stat.Attack)+printed+extra-Math.Min(0,0),$"{code} attack: +{extra}");
                else Check(b.MainScheme.Threat-before==e.Value(b,b.Villain.CardId,Stat.Scheme)+printed+extra,$"{code} scheme: +{extra}");
            }
            var t=Start();Boost(t,"16120");t=Activate(t,t.Villain.CardId,"scheme");Check(t.Villain.Status.Tough==1,"Sentry: the villain gets tough");
            var t2=Start();t2.Villain.Status.Tough=1;Boost(t2,"16120");var before2=t2.MainScheme.Threat;t2=Activate(t2,t2.Villain.CardId,"scheme");
            Check(t2.MainScheme.Threat-before2==e.Value(t2,t2.Villain.CardId,Stat.Scheme)+1+2,"Already tough: +2 boost icons");
            var w=Start();var lord=k.Put(w,"16121",Zone.Minions);w.Cards[lord].AssignedTo=w.Player.Id;Check(e.HasKeyword(w,lord,Keyword.Overkill),"Warlord's attacks gain overkill");
        });
        Test("Ship Command treacheries: exhaust the Milano, spend the printed resources or the first player's consequence",()=>
        {
            var s=Start();s=RevealToChoice(s,"16146");Check(s.Decision is {} d&&d.Options.Select(o=>o.Value).SequenceEqual(["milano","alternative"]),"Hull Breach without mental resources: the Milano or 3 damage");
            s=Choose(s,"milano");s=Settle(s);Check(!s.Cards[Milano(s)].Ready,"The Milano exhausted");
            var d3=Start();var hp=d3.Player.Health;d3=RevealToChoice(d3,"16146");d3=Choose(d3,"alternative");d3=Settle(d3);Check(d3.Player.Health==hp-3,"3 damage to the first player");
            var st=Start();Move(st,Milano(st),Zone.Supports);Exhaust(st,Milano(st));st=RevealToChoice(st,"16145");Check(st.Decision!.Options.All(o=>o.Value!="milano"),"No Milano option while it is exhausted");
            st=Choose(st,"alternative");st=Settle(st);Check(st.Player.Status.Stunned==1,"Blind Side stuns the first player");
            var pay=Start();foreach(var r in new[]{"08010","08010"})k.Put(pay,r,Zone.Hand);pay=RevealToChoice(pay,"16147");Check(pay.Decision!.Options.Any(o=>o.Value=="pay"),"Power Siphon: spend [energy][energy]");
            var rd=Start();foreach(var r in new[]{"01089","01090"})k.Put(rd,r,Zone.Hand);var hand=rd.Zones[Zone.Hand].Count;rd=RevealToChoice(rd,"16147");rd=Choose(rd,"alternative");rd=Settle(rd);Check(rd.Zones[Zone.Hand].Count==hand-1,"A random discard from the first player's hand");
            Check(e.Catalog.Definitions["16145"].Rules.Has(Keyword.Peril),"Peril parsed");
        });
        Test("Peril: while one player resolves a peril card, other players are not offered their abilities",()=>
        {
            var s=Two();var hull=k.Put(s,"16146",Zone.EncounterDeck);
            Move(s,hull,Zone.Resolving);Check(e.PerilActive(s),"A peril card resolving");
            Move(s,hull,Zone.EncounterDiscard);Check(!e.PerilActive(s),"Not once it is gone");
        });
        Test("Special Delivery: exhaust the Milano, or the villain schemes (alter-ego) or attacks (hero) with +1",()=>
        {
            var s=Start(hero:false);var before=s.MainScheme.Threat;Boost(s,"01104");s=RevealToChoice(s,"16148");s=Choose(s,"villain");s=Settle(s);
            Check(s.MainScheme.Threat-before==e.Value(s,s.Villain.CardId,Stat.Scheme)+1,"Schemes with +1 SCH");
            var m=Start();m=RevealToChoice(m,"16148");m=Choose(m,"milano");m=Settle(m);Check(!m.Cards[Milano(m)].Ready,"Or the Milano exhausts");
        });
        Test("Rogue Vessel: 1 damage to each player as the villain phase ends; its First Player Action is paid without the Milano's own resource",()=>
        {
            var s=Start();s=Settle(Reveal(s,"16143"));var vessel=s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId=="16143");
            Check(!MilanoAction(s,vessel),"Needs 2 resources: the Milano's own does not count");
            foreach(var r in new[]{"01089","01090"})k.Put(s,r,Zone.Hand);Check(MilanoAction(s,vessel),"With 2 resources in hand");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:vessel));
            s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:vessel,CardIds:s.Zones[Zone.Hand].ToList()));s=Settle(s);
            Check(s.Cards[vessel].Zone==Zone.EncounterDiscard&&!s.Cards[Milano(s)].Ready,"Discarded; the Milano exhausted");
            var r2=Start();r2=Settle(Reveal(r2,"16143"));var hp=r2.Player.Health;r2.Phase=Phase.VillainBoundary;r2=e.CompleteRound(r2);r2=Settle(r2);
            Check(r2.Player.Health==hp-1,"1 damage as the round ends");
        });
        Test("Brotherhood of Badoon with two, three and four heroes, and Ship Command with another villain, play to a result (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            var seats=new SeatSetup[]{new("she-hulk","she-hulk-aggression-core"),new("hulk","hulk-aggression"),new("ms-marvel","ms-marvel-protection")};
            var setups=new List<GameSetup>();
            foreach(var count in new[]{1,2,3})foreach(var difficulty in new[]{"standard","expert"})setups.Add(new("spider-man","spider-man-justice-core","drang",difficulty,["band_of_badoon"],Seats:[.. seats.Take(count)]));
            setups.Add(new("thor","thor-aggression","red-skull","standard",["ship_command","band_of_badoon"],Seats:[new("wasp","wasp-aggression")]));
            foreach(var setup in setups)
                foreach(var seed in Enumerable.Range(1,6).Select(i=>(uint)i))
                {
                    var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c8.1-fuzz-failures");
                    Check(result.Passed,$"{setup.Identity}+{setup.Seats!.Count} vs {setup.Scenario} {setup.Difficulty} seed {seed}: {result.Failure}");
                }
            Check(coverage.DefinitionsSeen.ContainsKey("16142"),"The Milano was seen");
        });
        Test("Ship Command with another villain: the Milano begins the game in play through its Setup keyword",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","rhino","standard",["ship_command"]),7);
            Check(s.Zones[Zone.Supports].Any(c=>s.Cards[c].DefinitionId=="16142"),"The Milano in the first player's play area");
            Check(e.Catalog.Setups.Any(x=>x.Scenario=="klaw"&&x.Modules.SequenceEqual(["band_of_badoon"])),"Band of Badoon offered with other villains");
        });
    }
}
