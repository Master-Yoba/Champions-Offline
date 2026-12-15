using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C11.2: War Machine. Rules: his cards (Locked and Loaded, ammo counters), the rulesheet, RR v1.8 (Alliance), and the FFG
// rulings recorded in docs/rules/rulings.md (Gauntlet Gun: rulings 28, 48, 87).
static class WarMachineChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C11.2 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameSetup Rhodey(string scenario="rhino",string module="bomb_scare",params SeatSetup[] seats)=>new("war-machine","war-machine-leadership",scenario,"standard",[module],Seats:seats.Length>0?[.. seats]:null);
        GameState Start(bool hero=true){var s=k.Start(Rhodey(),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Two(){var s=e.Create("two",7,setup:Rhodey(seats:new SeatSetup("star-lord","star-lord-leadership")));for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));s=k.Settle(s);
            if(s.Player.Form!=Form.Hero)s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(Fresh(s),c);
        GameState Settle(GameState s,string? take=null,bool use=false)=>k.Settle(Fresh(s),choose:take is null?null:x=>x.Decision!.Options.FirstOrDefault(o=>o.Value==take||o.Value.Contains(take,StringComparison.Ordinal)||o.Label.Contains(take,StringComparison.OrdinalIgnoreCase))?.Value,useInterrupt:use);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        string NewCard(GameState s,string code,Zone zone){var id=NextId(s);s.Cards[id]=new(id,code,s.Player.Id,zone);s.Zones[zone].Add(id);if(zone is Zone.Upgrades or Zone.Supports or Zone.Allies)s.Cards[id].Ready=true;return id;}
        int Ammo(GameState s)=>s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault("ammo");
        void SetAmmo(GameState s,int n)=>s.Cards[s.Player.IdentityId].Counters["ammo"]=n;
        GameState Pay(GameState s,string card,string? target,IEnumerable<string> cards,IEnumerable<string>? abilities=null)
        {
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:card,TargetId:target));
            return s.Payment is null?s:Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:card,TargetId:target,CardIds:[.. cards],ResourceAbilityIds:abilities is null?null:[.. abilities]));
        }
        GameState Play(GameState s,string code,string? target=null,string? take=null)
        {
            var id=NewCard(s,code,Zone.Hand);var res=Enumerable.Range(0,4).Select(_=>NewCard(s,"01089",Zone.Hand)).ToList();
            Check(e.CanPlay(s,id,out var why),code+" playable: "+why);
            s=Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,SourceId:id,TargetId:target));
            if(s.Payment is {} p)s=Apply(s,new(CommandKind.PlayCard,s.Player.Id,SourceId:id,TargetId:target,CardIds:res.Take(p.Cost).ToList()));
            return Settle(s,take);
        }

        Test("his printed Leadership starter (MarvelCDB 39667) is legal",()=>
        {
            var deck=e.Catalog.Decks["war-machine-leadership"];
            Check(deck.MarvelCdbDeckId==39667&&DeckRules.Validate(e.Catalog,"war-machine","leadership",deck.Cards) is {IsValid:true,Count:40},"40 cards, legal");
        });
        Test("Locked and Loaded: 5 ammo counters on changing to hero form; James Rhodes discards them and shuffles a War Machine card back",()=>
        {
            var s=Start(false);s=Settle(Apply(s,new(CommandKind.ChangeForm,s.Player.Id)),"load");Check(s.Player.Form==Form.Hero&&Ammo(s)==5,"5 ammo counters");
            var a=Start();SetAmmo(a,3);a.TurnUses.Clear();a.RoundUses.Clear();a=Settle(Apply(a,new(CommandKind.ChangeForm,a.Player.Id)));Check(Ammo(a)==0,"Changing to James Rhodes discards every ammo counter");
            var r=Start(false);var beam=NewCard(r,"23008",Zone.PlayerDiscard);r=Settle(Apply(r,new(CommandKind.UseAbility,r.Player.Id,r.Player.IdentityId)),beam);
            Check(r.Zones[Zone.PlayerDeck].Contains(beam),"James Rhodes shuffles Repulsor Beam into his deck");
            Check(!e.CanUseAbility(r,r.Player.IdentityId),"Once per phase");
        });
        Test("ammo events: Repulsor Beam, Targeted Strike, Scorched Earth, Full Auto; a Gauntlet Gun's ammo pays the same event (ruling 28), only for a War Machine event (rulings 48, 87)",()=>
        {
            var s=Start();SetAmmo(s,1);var vh=s.Villain.Health;s=Play(s,"23008",s.Villain.CardId);Check(Ammo(s)==0&&s.Villain.Health==vh-4,"Repulsor Beam: 1 ammo, 4 damage");
            var z=Start();var beam=NewCard(z,"23008",Zone.Hand);Check(!e.CanPlay(z,beam,out _),"No ammo, no Gauntlet Gun: not playable");
            var gun=NewCard(z,"23005",Zone.Upgrades);Check(e.CanPlay(z,beam,out _),"A ready Gauntlet Gun could supply the ammo");
            var r1=NewCard(z,"01089",Zone.Hand);var refused=e.Apply(Fresh(Apply(z,new(CommandKind.InitiatePlay,z.Player.Id,SourceId:beam,TargetId:z.Villain.CardId))),new(CommandKind.PlayCard,z.Player.Id,SourceId:beam,TargetId:z.Villain.CardId,CardIds:[r1]));
            Check(!refused.Accepted,"Paid without the Gun, the ammo is missing: refused");
            var zh=z.Villain.Health;z=Settle(Pay(z,beam,z.Villain.CardId,[],[gun]));Check(z.Villain.Health==zh-4&&Ammo(z)==0&&!z.Cards[gun].Ready,"Paid with the Gun: its ammo pays the event");
            var o=Start();var g2=NewCard(o,"23005",Zone.Upgrades);var other=NewCard(o,"01067",Zone.Hand);
            Check(!e.ResourceAbilities(o,other).Any(a=>a.Id==g2),"The Gun's resource is not offered for another card");
            var t=Start();SetAmmo(t,1);t.MainScheme.Threat=5;t=Play(t,"23009",t.MainScheme.CardId);Check(t.MainScheme.Threat==2,"Targeted Strike: 3 threat");
            var x=Start();SetAmmo(x,3);var m=k.Put(x,"02038",Zone.Minions);x.Cards[m].AssignedTo=x.Player.Id;var xh=x.Villain.Health;x=Play(x,"23010");Check(x.Villain.Health==xh-3&&x.Cards[m].Damage==3&&x.Zones[Zone.Minions].Contains(m),"Scorched Earth: 3 to each enemy (Scorpion, 7 hit points, survives)");
            var f=Start();SetAmmo(f,4);var fh=f.Villain.Health;f=Play(f,"23011",f.Villain.CardId);Check(f.Villain.Health==fh-8&&Ammo(f)==0,"Full Auto: 4 ammo, 8 damage");
        });
        Test("his upgrades and support: Missile Launcher, Shoulder Cannon, Munitions Bunker, Upgraded Chassis, Iron Man",()=>
        {
            var s=Start();SetAmmo(s,2);var ml=NewCard(s,"23006",Zone.Upgrades);var vh=s.Villain.Health;s=Settle(Apply(s,new(CommandKind.UseAbility,s.Player.Id,SourceId:ml)),s.Villain.CardId);
            Check(s.Villain.Health==vh-2&&Ammo(s)==1&&!s.Cards[ml].Ready,"Missile Launcher: 1 ammo, 2 damage");
            var c=Start();SetAmmo(c,1);var sc=NewCard(c,"23007",Zone.Upgrades);c=Settle(Apply(c,new(CommandKind.UseAbility,c.Player.Id,SourceId:sc)),"ready");
            Check(c.Cards[sc].Ready&&Ammo(c)==0,"Shoulder Cannon: 1 damage, 1 ammo to ready it again");
            var b=Start(false);var bunker=NewCard(b,"23003",Zone.Supports);b=Settle(Apply(b,new(CommandKind.UseAbility,b.Player.Id,SourceId:bunker,AbilityIndex:0)));
            Check(b.Cards[bunker].Counters["ammo"]==2,"Munitions Bunker: 2 ammo counters placed on it");
            var h=Start();var bunker2=NewCard(h,"23003",Zone.Supports);h.Cards[bunker2].Counters["ammo"]=4;SetAmmo(h,1);h=Settle(Apply(h,new(CommandKind.UseAbility,h.Player.Id,SourceId:bunker2,AbilityIndex:1)));
            Check(Ammo(h)==5&&h.Cards[bunker2].Counters.GetValueOrDefault("ammo")==0,"Its hero action moves them to War Machine");
            var u=Start(false);NewCard(u,"23004",Zone.Upgrades);u=Apply(u,new(CommandKind.ChangeForm,u.Player.Id));
            for(var n=0;n<6&&(u.Decision is not null||u.Acknowledgment is not null||u.Window is not null);n++)
                u=u.Decision is {} dd?k.Choose(Fresh(u),dd.Options.FirstOrDefault(o=>o.Label.Contains("tough",StringComparison.OrdinalIgnoreCase))?.Value??dd.Options.FirstOrDefault(o=>o.Value=="pass")?.Value??dd.Options[0].Value):Settle(u);
            Check(e.HasTrait(u,u.Player.IdentityId,"Aerial"),"Upgraded Chassis: War Machine gains Aerial");
            Check(u.Player.Status.Tough==1,"Upgraded Chassis: a tough card on changing to hero form");
            var i=Start();var tech=k.Put(i,"23006",Zone.PlayerDeck);i=Play(i,"23002",take:"search");i=Settle(i,tech);Check(i.Zones[Zone.Hand].Any(c=>e.Definition(i,c).Type=="upgrade"&&e.HasTrait(i,c,"Tech")),"Iron Man finds a Tech upgrade");
        });
        Test("Alliance: another seat's hand card and resource ability pay for As One!; As One! and Stand Together exhaust an Avenger and a Guardian",()=>
        {
            var s=Two();var me=s.CurrentPlayer;var other=1-me;
            var asOne=NewCard(s,"23032",Zone.Hand);
            var theirs=AsPlayer(s,other,()=>{var id=NextId(s);s.Cards[id]=new(id,"01089",s.Player.Id,Zone.Hand);s.Zones[Zone.Hand].Add(id);return id;});
            var mine=NewCard(s,"01089",Zone.Hand);
            // A Guardian character of the other seat: a Cosmo ally under Star-Lord's player.
            var starLord=AsPlayer(s,other,()=>{var id=NextId(s);s.Cards[id]=new(id,"17020",s.Player.Id,Zone.Allies);s.Zones[Zone.Allies].Add(id);s.Cards[id].Ready=true;return id;});
            var x=e.Value(s,s.Player.IdentityId,Stat.Attack)+AsPlayer(s,other,()=>e.Value(s,starLord,Stat.Attack));
            s.Cards[s.Player.IdentityId].Ready=true;
            Check(e.CanPlay(s,asOne,out var why),"As One! playable with the other seat's help: "+why);
            var vh=s.Villain.Health;s=Pay(s,asOne,null,[mine,theirs]);
            Check(s.Cards[theirs].Zone==Zone.PlayerDiscard&&s.Cards[mine].Zone==Zone.PlayerDiscard,"Both seats' cards paid for As One!");
            s=Settle(s,s.Villain.CardId);
            Check(vh-s.Villain.Health==x&&!s.Cards[starLord].Ready&&!s.Cards[s.Player.IdentityId].Ready,$"As One!: the combined ATK ({vh-s.Villain.Health} of {x}); both exhausted");
            var t=Two();var together=NewCard(t,"23034",Zone.Hand);for(var n=0;n<4;n++)NewCard(t,"01089",Zone.Hand);AsPlayer(t,1-t.CurrentPlayer,()=>{var id=NextId(t);t.Cards[id]=new(id,"17020",t.Player.Id,Zone.Allies);t.Zones[Zone.Allies].Add(id);t.Cards[id].Ready=true;return id;});t.Cards[t.Player.IdentityId].Ready=true;
            var hp=t.Player.Health;k.Top(t,Zone.EncounterDeck,"01104");t=Run(t,new Effect(EffectKind.Activate,t.Villain.CardId,Detail:"attack"));
            for(var n=0;n<8&&!(t.Window is {Kind:WindowKind.AttackDamage});n++)t=t.Acknowledgment is not null?k.Ack(Fresh(t)):t.Activation?.AwaitingDefender==true?Apply(t,new(CommandKind.Defend,t.Player.Id,TargetId:"none",DecisionId:t.Activation.Id)):t.Window is {} w?Apply(t,new(CommandKind.Interrupt,t.Player.Id,DecisionId:w.Id)):t;
            Check(t.Window is {Kind:WindowKind.AttackDamage}&&e.InterruptOptions(t).Contains(together),"Stand Together is offered as the attack would deal damage");
            var th=t.Villain.Health;t=Apply(t,new(CommandKind.Interrupt,t.Player.Id,SourceId:together,CardIds:t.Zones[Zone.Hand].Where(c=>c!=together).Take(4).ToList(),DecisionId:t.Window!.Id));t=Settle(t);
            Check(t.Player.Health==hp&&t.Villain.Health<th,"Stand Together: no damage taken, dealt back to the villain");
        });
        Test("the Leadership cards: Black Panther, Sneak Attack, Save the Day, Go Down Swinging, Command Team, Captain Marvel, Two Against the World",()=>
        {
            var s=Start();var save=NewCard(s,"23018",Zone.PlayerDiscard);s=Play(s,"23012",take:"attach");s=Settle(s,save);
            var bp=s.Zones[Zone.Allies].First(c=>s.Cards[c].DefinitionId=="23012");NewCard(s,"01089",Zone.Hand);Check(s.Cards[save].Zone==Zone.Captured&&s.Cards[save].AttachedTo==bp&&e.CanPlay(s,save,out _),"Black Panther: a Leadership event attached facedown, playable from him");
            var a=Start();var ally=NewCard(a,"01051",Zone.Hand);a=Play(a,"23017",take:ally);Check(a.Zones[Zone.Allies].Contains(ally),"Sneak Attack: an ally sharing a trait put into play");
            a=Settle(k.EndTurn(Fresh(a)));Check(a.Cards[ally].Zone!=Zone.Allies,"Discarded at the end of the phase");
            var d=Start();var mock=NewCard(d,"01083",Zone.Allies);d.MainScheme.Threat=6;d=Play(d,"23018",take:mock);d=Settle(d,d.MainScheme.CardId);
            Check(d.Cards[mock].Zone==Zone.PlayerDiscard&&d.MainScheme.Threat==6-e.Catalog.Definitions["01083"].Cost,"Save the Day: threat equal to the ally's printed cost");
            var g=Start();var mock2=NewCard(g,"01083",Zone.Allies);var gh=g.Villain.Health;g=Play(g,"23019",take:mock2);g=Settle(g,g.Villain.CardId);Check(gh-g.Villain.Health==e.Catalog.Definitions["01083"].Cost,"Go Down Swinging: damage equal to the cost");
            var c=Start();var team=NewCard(c,"23016",Zone.Supports);c.Cards[team].Counters["command"]=3;var tired=NewCard(c,"01083",Zone.Allies);c.Cards[tired].Ready=false;
            c=Settle(Apply(c,new(CommandKind.UseAbility,c.Player.Id,SourceId:team)),tired);Check(c.Cards[tired].Ready&&c.Cards[team].Counters["command"]==2,"Command Team readies an ally");
            var m=Start();foreach(var code in new[]{"01088","01088","01089","01090"})k.Top(m,Zone.PlayerDeck,code);var mh=m.Villain.Health;m=Play(m,"23013",take:"discard");m=Settle(m,m.Villain.CardId);
            Check(mh-m.Villain.Health==3&&m.Villain.Status.Stunned==1,"Captain Marvel: two printed energy resources: 3 damage and a stun");
            var w=Start();var tech=k.Put(w,"23006",Zone.PlayerDeck);var im=NewCard(w,"23002",Zone.Allies);w.Cards[im].Ready=false;w.Cards[w.Player.IdentityId].Ready=false;w=Play(w,"23024",take:tech);
            Check(w.Zones[Zone.Upgrades].Any(c=>e.HasTrait(w,c,"Tech")),"Two Against the World: a Tech upgrade into play");
            Check(w.Cards[im].Ready&&w.Cards[w.Player.IdentityId].Ready,"Two Against the World: Iron Man and War Machine readied");
        });
        Test("his nemesis set and obligation: Living Laser, Deadly Light Show, Laser Strike, Equipment Malfunction",()=>
        {
            var s=Start();var laser=k.Put(s,"23029",Zone.Minions);Check(e.HasKeyword(s,laser,Keyword.Piercing)&&e.HasKeyword(s,laser,Keyword.Quickstrike),"Living Laser: quickstrike, piercing");
            var d=Start();var show=k.Put(d,"23030",Zone.SideSchemes);d.Cards[show].Counters["threat"]=1;var hp=d.Player.Health;d=Settle(Run(d,new Effect(EffectKind.RemoveThreat,d.Player.IdentityId,show,1)));
            Check(d.Player.Health==hp-1,"Deadly Light Show defeated: 1 damage to each identity");
            var l=Start();var up=NewCard(l,"23006",Zone.Upgrades);var strike=k.Put(l,"23031",Zone.EncounterDeck);l=Settle(e.RevealEncounter(Fresh(l),strike));Check(l.Cards[up].Zone==Zone.PlayerDiscard,"Laser Strike discards an upgrade");
            var o=Start(false);SetAmmo(o,2);var em=k.Put(o,"23028",Zone.EncounterDeck);o=Settle(e.RevealEncounter(Fresh(o),em),"consequence");
            Check(Ammo(o)==0||o.Cards[em].Zone==Zone.Removed,"Equipment Malfunction: the ammo removed (or James Rhodes exhausts)");
        });
        Test("War Machine plays to a result: solo against several villains, two-handed with Star-Lord (fuzz)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var setup in new[]{Rhodey(),Rhodey("ultron","under_attack"),Rhodey("loki","enchantress"),Rhodey("klaw","masters_of_evil",new SeatSetup("star-lord","star-lord-leadership"))})
                foreach(var seed in Enumerable.Range(1,8).Select(i=>(uint)i))
                {var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c11.2-fuzz-failures");Check(result.Passed,$"{setup.Identity} vs {setup.Scenario} seed {seed}: {result.Failure}");}
            Check(new[]{"23008","23017"}.All(c=>coverage.DefinitionsSeen.ContainsKey(c)),"Repulsor Beam and Sneak Attack were seen");
        });
    }
}
