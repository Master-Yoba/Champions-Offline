using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.3: the Taskmaster scenario (Hunting Down Heroes, Captive allies, Captured by Hydra) with its required
// Hydra Patrol set and the Weapon Master modular. Rules: The Rise of Red Skull rulebook (Taskmaster, and its
// Shadow of the Past clarification), RR Ownership and Control, RR Unique Icon, FFG ruling 90 (Photographic
// Reflexes), FFG ruling on Moon Knight's wild resource.
static class TaskmasterChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.3 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameSetup Setup(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core",string module="weap_master")=>new(identity,deck,"taskmaster",difficulty,[module]);
        GameState Start(bool hero=true,string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core")
        {var s=k.Start(Setup(difficulty,identity,deck),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=100;return s;}
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Revealed(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return Settle(e.RevealEncounter(Fresh(s),id));}
        GameState Attack(GameState s,string? boost=null,string defender="none")
        {k.Top(s,Zone.EncounterDeck,boost??"01104");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),defender);}
        string Attach(GameState s,string code){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=s.Villain.CardId;return id;}
        List<string> Captive(GameState s)=>s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).Type=="ally").ToList();
        // Reveal Captured by Hydra and defeat it by thwarting; returns the state.
        GameState Rescue(GameState s,out string scheme)
        {
            scheme=k.Put(s,"04107",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),scheme));
            s.Cards[scheme].Counters["threat"]=1;s.Cards[s.Player.IdentityId].Ready=true;
            return Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:scheme)));
        }
        GameState Play(GameState s,string id,params string[] pay){s=k.Apply(Fresh(s),new(CommandKind.InitiatePlay,s.Player.Id,id));return s.Payment is null?s:k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:pay.ToList()));}

        Test("setup: Captive allies set aside, Hydra Patrol in play, the physical recipe, Expert II deals an encounter card",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("setup",7,setup:Setup(difficulty));
                Check(Captive(s).Select(c=>e.Definition(s,c).Id).Order().SequenceEqual(new[]{"04097","04098","04099","04100"}),"Four Captive allies set aside (not the database's extra Shang-Chi 10098)");
                Check(!s.Cards.Values.Any(c=>c.DefinitionId=="10098"),"No 10098");
                Check(s.Zones[Zone.SideSchemes].Select(c=>e.Definition(s,c).Id).SequenceEqual(new[]{"04154"}),"Hydra Patrol put into play");
                var set=s.Cards.Values.Where(c=>e.Definition(s,c.Id).SetCode=="taskmaster"&&c.Zone!=Zone.SetAside&&e.Definition(s,c.Id).Type is not ("villain" or "main_scheme")).ToList();
                Check(set.Count==15,"15 Taskmaster encounter cards: "+set.Count);
                Check(s.Cards.Values.Count(c=>e.Definition(s,c.Id).SetCode=="hydra_patrol")==6&&s.Cards.Values.Count(c=>e.Definition(s,c.Id).SetCode=="weap_master")==5,"Hydra Patrol 6 and Weapon Master 5 cards");
                Check(e.Definition(s,s.Villain.CardId).Id==(difficulty=="expert"?"04094":"04093"),"Starting stage");
                Check(s.Zones[Zone.DealtEncounter].Count==(difficulty=="expert"?1:0),"Taskmaster II deals an encounter card at setup");
                Check(s.MainScheme.Threat==e.Definition(s,s.MainScheme.CardId).BaseThreat&&s.MainScheme.Limit==12,"Hunting Down Heroes threat");
                Check(e.Checkpoint(s)==e.Checkpoint(Fresh(s)),"Setup checkpoint roundtrip");
            }
            var modules=e.Catalog.ScenarioModules["taskmaster"];
            Check(modules[0].SequenceEqual(new[]{"weap_master"})&&modules.All(m=>m.Count==1&&m[0]!="hydra_patrol"),"One module, Weapon Master by default, Hydra Patrol never a choice");
        });
        Test("Taskmaster: after changing to hero form, discard the top encounter card and take its boost icons as damage",()=>
        {
            foreach(var stage in new[]{"standard","expert"})
            {
                var s=Start(false,stage);k.Top(s,Zone.EncounterDeck,"04107");var hp=s.Player.Health;
                s=Settle(k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id)));
                Check(s.Player.Health==hp-2&&s.Zones[Zone.EncounterDiscard].Any(c=>e.Definition(s,c).Id=="04107"),"Two boost icons, two damage ("+stage+")");
                s.Cards[s.Player.IdentityId].Ready=true;s.RoundUses.Clear();s.TurnUses.Clear();k.Top(s,Zone.EncounterDeck,"04107");hp=s.Player.Health;
                s=Settle(k.Apply(Fresh(s),new(CommandKind.ChangeForm,s.Player.Id)));Check(s.Player.Form==Form.AlterEgo&&s.Player.Health==hp,"No response to alter-ego");
            }
            var t=Start(false);t.Player.Status.Tough=1;k.Top(t,Zone.EncounterDeck,"04107");var th=t.Player.Health;
            t=Settle(k.Apply(Fresh(t),new(CommandKind.ChangeForm,t.Player.Id)));Check(t.Player.Health==th&&t.Player.Status.Tough==0,"Tough prevents it");
        });
        Test("Taskmaster II and III deal each player an encounter card when revealed",()=>
        {
            var s=Start();s.Villain.Status.Tough=0;s.Villains[0].Health=1;var dealt=s.Zones[Zone.DealtEncounter].Count;
            s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));
            Check(e.Definition(s,s.Villain.CardId).Id=="04094","Stage II");
            Check(s.Zones[Zone.DealtEncounter].Count==dealt+1,"One card dealt");
        });
        Test("Hunting Down Heroes: after villain phase step one, a hero chooses 1 threat or 1 damage; tough may take the damage; alter-ego nothing",()=>
        {
            var scheme=(GameState s)=>s.MainScheme.CardId;
            var t=Start();var threat=t.MainScheme.Threat;t=Run(t,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme(t)));
            Check(t.Decision is {} d&&d.Options.Select(o=>o.Value).SequenceEqual(new[]{"threat","damage"}),"Choice offered");
            t=k.Choose(Fresh(t),"threat");Check(t.MainScheme.Threat==threat+1,"Threat placed on Hunting Down Heroes");
            var d2=Start();var hp=d2.Player.Health;d2=k.Choose(Fresh(Run(d2,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme(d2)))),"damage");d2=Settle(d2);Check(d2.Player.Health==hp-1,"1 damage");
            var tough=Start();tough.Player.Status.Tough=1;var th=tough.Player.Health;tough=Settle(k.Choose(Fresh(Run(tough,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme(tough)))),"damage"));
            Check(tough.Player.Health==th&&tough.Player.Status.Tough==0,"Tough prevents the chosen damage");
            var ae=Start(false);var at=ae.MainScheme.Threat;ae=Run(ae,new Effect(EffectKind.VillainPhaseStepOneEnded,scheme(ae)));Check(ae.Decision is null&&ae.MainScheme.Threat==at,"Alter-ego: nothing");
            // The whole villain phase: the prompt comes after step one's threat.
            var v=Start();v.MainScheme.Limit=100;k.Top(v,Zone.EncounterDeck,"04152");k.Top(v,Zone.EncounterDeck,"01104");var before=v.MainScheme.Threat;
            v=k.EndTurn(v);var seen=false;
            v=k.Settle(v,choose:st=>{if(st.Decision!.Options.Any(o=>o.Value=="threat")){seen=true;Check(st.MainScheme.Threat>before,"Step one threat placed first");return "threat";}return null;});
            Check(seen,"The prompt appears in the villain phase");
        });
        Test("Captured by Hydra holds a random set-aside Captive ally; defeating it gives that ally to the player, who owns it, and removes the scheme",()=>
        {
            var s=Start();var scheme=k.Put(s,"04107",Zone.EncounterDeck);s=Settle(e.RevealEncounter(Fresh(s),scheme));
            var held=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==scheme).ToList();
            Check(held.Count==1&&Captive(s).Count==3&&e.Definition(s,held[0]).Traits.Contains("Captive"),"One Captive ally facedown beneath it");
            Check(s.Cards[scheme].Counters["threat"]==5,"Five threat");
            s.Cards[scheme].Counters["threat"]=1;s=Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:scheme)));
            Check(s.Cards[scheme].Zone==Zone.Removed,"Scheme removed from the game");
            Check(s.Cards[held[0]].Zone==Zone.Hand&&s.Cards[held[0]].OwnerId==s.Player.Id&&s.Cards[held[0]].AttachedTo is null,"The player takes the ally into hand and owns it");
            Check(s.Events.Any(x=>x.Kind=="Rescue"&&x.SourceId==held[0]),"The rescue is logged for the campaign");
            // Played, defeated: to the player's discard pile.
            s=Play(s,held[0]);Check(s.Zones[Zone.Allies].Contains(held[0]),"Played as an ally");
            s=Settle(s);s.Cards[held[0]].Damage=2;s=Settle(Run(s,new Effect(EffectKind.DamageFriendly,s.Villain.CardId,held[0],5)));
            Check(s.Cards[held[0]].Zone==Zone.PlayerDiscard,"Defeated rescued ally goes to its owner's discard pile");
            // Randomness: several games hold different allies; none left beneath a fifth scheme.
            var names=new HashSet<string>();
            foreach(var seed in Enumerable.Range(1,12)){var r=k.Start(Setup(),(uint)seed,true);r.MainScheme.Limit=100;var sc=k.Put(r,"04107",Zone.EncounterDeck);r=Settle(e.RevealEncounter(Fresh(r),sc));names.Add(r.Cards[r.Zones[Zone.Captured].Single()].DefinitionId);}
            Check(names.Count>1,"A random Captive ally");
            var empty=Start();foreach(var c in Captive(empty))Move(empty,c,Zone.Removed);var ex=k.Put(empty,"04107",Zone.EncounterDeck);empty=Settle(e.RevealEncounter(Fresh(empty),ex));
            Check(empty.Zones[Zone.Captured].Count==0&&empty.Zones[Zone.SideSchemes].Contains(ex),"No Captive left: the scheme enters with nothing beneath");
            empty.Cards[ex].Counters["threat"]=1;empty=Settle(Run(empty,new Effect(EffectKind.RemoveThreat,empty.Player.IdentityId,ex,1)));Check(empty.Cards[ex].Zone==Zone.Removed,"Still removed from the game");
        });
        Test("Captive allies: after you play them from hand, spend the printed resource type for their effect; the offer needs that resource",()=>
        {
            GameState Rescued(string code,out string ally,params string[] hand)
            {
                var s=Start();foreach(var c in Captive(s).Where(c=>e.Definition(s,c).Id!=code).ToList())Move(s,c,Zone.Removed);
                s=Rescue(s,out _);ally=s.Zones[Zone.Hand].Single(c=>e.Definition(s,c).Id==code);foreach(var h in hand)k.Put(s,h,Zone.Hand);return s;
            }
            // Moon Knight: a wild resource from any source (FFG ruling) draws 2.
            var m=Rescued("04097",out var moon,"01044");var hand=m.Zones[Zone.Hand].Count;m=Play(m,moon);
            Check(m.Window?.Kind==WindowKind.AllyPlayed&&e.InterruptOptions(m).Contains(moon),"Response offered");
            m=k.Apply(Fresh(m),new(CommandKind.Interrupt,m.Player.Id,SourceId:moon,DecisionId:m.Window!.Id,CardIds:[m.Zones[Zone.Hand].Single(c=>e.Definition(m,c).Id=="01044")]));m=Settle(m);
            Check(m.Zones[Zone.Hand].Count==hand-2+2,"Spent Vibranium, drew 2");
            var nm=Rescued("04097",out var moon2,"01090");nm=Play(nm,moon2);Check(nm.Window is null||!e.InterruptOptions(nm).Contains(moon2),"A physical resource cannot pay the wild cost");
            // Elektra: physical → 3 damage to an enemy.
            var el=Rescued("04100",out var elektra,"01090");var vh=el.Villain.Health;el=Play(el,elektra);
            el=k.Apply(Fresh(el),new(CommandKind.Interrupt,el.Player.Id,SourceId:elektra,DecisionId:el.Window!.Id,CardIds:[el.Zones[Zone.Hand].Single(c=>e.Definition(el,c).Id=="01090")]));
            el=k.Settle(Fresh(el),choose:st=>st.Decision!.Options.Any(o=>o.Value==st.Villain.CardId)?st.Villain.CardId:null);Check(el.Villain.Health==vh-3,"3 damage");
            // Shang-Chi: energy → stun an enemy.
            var sc=Rescued("04098",out var shang,"01088");sc=Play(sc,shang);
            sc=k.Apply(Fresh(sc),new(CommandKind.Interrupt,sc.Player.Id,SourceId:shang,DecisionId:sc.Window!.Id,CardIds:[sc.Zones[Zone.Hand].Single(c=>e.Definition(sc,c).Id=="01088")]));sc=Settle(sc);
            Check(sc.Villain.Status.Stunned==1,"Stunned");
            // White Tiger: mental → remove 3 threat from a scheme.
            var wt=Rescued("04099",out var tiger,"01089");wt.MainScheme.Threat=5;
            // Hydra Patrol's crisis icon would block removing threat from the main scheme.
            foreach(var patrol in wt.Zones[Zone.SideSchemes].ToArray())Move(wt,patrol,Zone.Removed);wt=Play(wt,tiger);
            wt=k.Apply(Fresh(wt),new(CommandKind.Interrupt,wt.Player.Id,SourceId:tiger,DecisionId:wt.Window!.Id,CardIds:[wt.Zones[Zone.Hand].Single(c=>e.Definition(wt,c).Id=="01089")]));
            wt=k.Settle(Fresh(wt),choose:st=>st.Decision!.Options.Any(o=>o.Value==st.MainScheme.CardId)?st.MainScheme.CardId:null);Check(wt.MainScheme.Threat==2,"3 threat removed");
            // Passing keeps the resource.
            var p=Rescued("04100",out var el2,"01090");p=Play(p,el2);p=k.Apply(Fresh(p),new(CommandKind.Interrupt,p.Player.Id,DecisionId:p.Window!.Id));Check(p.Zones[Zone.Hand].Count==1,"Pass spends nothing");
            // Played from hand only: an ordinary ally play opens no window.
            var o=Start();var other=k.Put(o,"01083",Zone.Hand);k.Put(o,"01090",Zone.Hand);k.Put(o,"01089",Zone.Hand);k.Put(o,"01088",Zone.Hand);o=Play(o,other,o.Zones[Zone.Hand].Where(c=>c!=other).Take(e.Definition(o,other).Cost).ToArray());
            Check(o.Window?.Kind!=WindowKind.AllyPlayed,"Other allies open no window");
        });
        Test("Hydra Hunter: attacks gain piercing and ranged; boost damages a hero or adds threat in alter-ego",()=>
        {
            var s=Start();var hunter=k.Put(s,"04101",Zone.Minions);
            Check(e.HasKeyword(s,hunter,Keyword.Piercing)&&e.HasKeyword(s,hunter,Keyword.Ranged),"Piercing and ranged");
            var b=Start();var hp=b.Player.Health;b=Attack(b,"04101",b.Player.IdentityId);Check(b.Player.Health==hp-1,"Boost: 1 damage in hero form (defended attack)");
            var a=Start(false);var threat=a.MainScheme.Threat;a=Settle(Run(a,new Effect(EffectKind.Activate,a.Villain.CardId,Detail:"scheme")));
            var a2=Start(false);var t2=a2.MainScheme.Threat;k.Top(a2,Zone.EncounterDeck,"04101");a2=Settle(Run(a2,new Effect(EffectKind.Activate,a2.Villain.CardId,Detail:"scheme")));
            var a3=Start(false);var t3=a3.MainScheme.Threat;k.Top(a3,Zone.EncounterDeck,"01104");a3=Settle(Run(a3,new Effect(EffectKind.Activate,a3.Villain.CardId,Detail:"scheme")));
            Check(a2.MainScheme.Threat-t2==a3.MainScheme.Threat-t3+e.Catalog.Definitions["04101"].Boost-e.Catalog.Definitions["01104"].Boost+1,"Boost: 1 more threat on the main scheme in alter-ego");
        });
        Test("Taskmaster's Sword and Shield: piercing, retaliate 1, +1 ATK; the Hero Action exhausts the hero and spends mental and physical",()=>
        {
            var s=Start();var sword=Attach(s,"04102");Check(e.HasKeyword(s,s.Villain.CardId,Keyword.Piercing)&&e.Value(s,s.Villain.CardId,Stat.Attack)==e.Definition(s,s.Villain.CardId).Attack+1,"Sword: piercing, +1 ATK");
            var shield=Attach(s,"04103");Check(e.KeywordValue(s,s.Villain.CardId,Keyword.Retaliate)==1,"Shield: retaliate 1");
            Check(!e.CanUseAbility(s,sword),"Needs resources");
            var mental=k.Put(s,"01089",Zone.Hand);var physical=k.Put(s,"01090",Zone.Hand);Check(e.CanUseAbility(s,sword),"Mental and physical");
            s=k.Apply(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,sword));s=k.Apply(Fresh(s),new(CommandKind.PlayCard,s.Player.Id,sword,CardIds:[mental,physical]));
            Check(s.Cards[sword].Zone==Zone.EncounterDiscard&&!s.Cards[s.Player.IdentityId].Ready,"Discarded; hero exhausted");
            k.Put(s,"01089",Zone.Hand);k.Put(s,"01090",Zone.Hand);Check(!e.CanUseAbility(s,shield),"Not with an exhausted hero");
            var two=Start();var sh=Attach(two,"04103");k.Put(two,"01090",Zone.Hand);k.Put(two,"01090",Zone.Hand);Check(!e.CanUseAbility(two,sh),"Two physical cannot pay mental and physical");
            var ae=Start(false);var aeSword=Attach(ae,"04102");k.Put(ae,"01089",Zone.Hand);k.Put(ae,"01090",Zone.Hand);Check(!e.CanUseAbility(ae,aeSword),"Hero form only");
            // Weapon Master surges while Taskmaster holds a Weapon.
            var w=Start();Attach(w,"04102");var next=k.Top(w,Zone.EncounterDeck,"04152");k.Top(w,Zone.EncounterDeck,"01104");w=Revealed(w,"04150");Check(w.EncounterReveals.Contains(next),"Weapon Master gains surge");
        });
        Test("Photographic Reflexes: an attack's damage to Taskmaster goes to the attacking player's identity instead, then it is discarded",()=>
        {
            var s=Start();var reflexes=Attach(s,"04104");var vh=s.Villain.Health;var hp=s.Player.Health;var atk=e.Value(s,s.Player.IdentityId,Stat.Attack);
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));
            Check(s.Villain.Health==vh&&s.Player.Health==hp-atk&&s.Cards[reflexes].Zone==Zone.EncounterDiscard,"Basic attack redirected; discarded");
            // Before tough: the villain's tough status card stays.
            var t=Start();Attach(t,"04104");t.Villain.Status.Tough=1;var th=t.Player.Health;t=Settle(k.Apply(Fresh(t),new(CommandKind.Attack,t.Player.Id,TargetId:t.Villain.CardId)));
            Check(t.Villain.Status.Tough==1&&t.Player.Health<th,"Tough stays; the identity takes the damage");
            // An ally's attack: its controller's identity takes the damage.
            var a=Start();Attach(a,"04104");var ally=k.Put(a,"01083",Zone.Allies);var ah=a.Player.Health;var av=a.Villain.Health;
            a=Settle(k.Apply(Fresh(a),new(CommandKind.AllyAttack,a.Player.Id,ally,a.Villain.CardId)));
            Check(a.Villain.Health==av&&a.Player.Health==ah-e.Value(a,ally,Stat.Attack),"Ally attack redirected to the identity");
            // Two copies: one answers the attack, the other stays for the next.
            var two=Start();var r1=Attach(two,"04104");var r2=Attach(two,"04104");two=Settle(k.Apply(Fresh(two),new(CommandKind.Attack,two.Player.Id,TargetId:two.Villain.CardId)));
            Check(new[]{r1,r2}.Count(r=>two.Cards[r].Zone==Zone.Attachments)==1,"One copy discarded per attack");
            // Damage that is not an attack is dealt normally.
            var n=Start();var nr=Attach(n,"04104");var nv=n.Villain.Health;n=Settle(Run(n,new Effect(EffectKind.Damage,n.Player.IdentityId,n.Villain.CardId,2,Detail:"damage")));
            Check(n.Villain.Health==nv-2&&n.Cards[nr].Zone==Zone.Attachments,"Non-attack damage is not prevented");
        });
        Test("Mimicry: discard the top 5 of your deck; an Attack card (hero) makes Taskmaster attack, a Thwart card (alter-ego) makes him scheme",()=>
        {
            string Card(string trait)=>e.Catalog.Definitions.Values.First(d=>d.Type=="event"&&d.Traits.Contains(trait)&&d.PackCode=="core").Id;
            var s=Start();for(var i=0;i<4;i++)k.Top(s,Zone.PlayerDeck,"01088");k.Top(s,Zone.PlayerDeck,Card("Attack"));var hp=s.Player.Health;
            s=Revealed(s,"04105");Check(s.Player.Health<hp&&s.Zones[Zone.PlayerDiscard].Count>=5,"Attack card: Taskmaster attacks");
            var n=Start();for(var i=0;i<5;i++)k.Top(n,Zone.PlayerDeck,"01088");var nh=n.Player.Health;n=Revealed(n,"04105");Check(n.Player.Health==nh,"No Attack card: nothing");
            var a=Start(false);for(var i=0;i<4;i++)k.Top(a,Zone.PlayerDeck,"01088");k.Top(a,Zone.PlayerDeck,Card("Thwart"));var threat=a.MainScheme.Threat;
            a=Revealed(a,"04105");Check(a.MainScheme.Threat>threat,"Thwart card: Taskmaster schemes");
            var short_=Start();foreach(var c in short_.Zones[Zone.PlayerDeck].ToArray())Move(short_,c,Zone.Removed);k.Top(short_,Zone.PlayerDeck,"01088");short_=Revealed(short_,"04105");
            Check(short_.Events.Any(x=>x.Kind=="Discard"&&x.Message.Contains("top 1 card")),"A short deck discards what it has (RR Player Deck)");
        });
        Test("Hunted by Hydra: incite 1; each hero takes 1 damage and discards 1 card at random",()=>
        {
            var s=Start();k.Put(s,"01088",Zone.Hand);var threat=s.MainScheme.Threat;var hp=s.Player.Health;s=Revealed(s,"04106");
            Check(s.MainScheme.Threat==threat+1&&s.Player.Health==hp-1&&s.Zones[Zone.Hand].Count==0,"Incite 1, damage, random discard");
            var a=Start(false);k.Put(a,"01088",Zone.Hand);var at=a.MainScheme.Threat;var ah=a.Player.Health;a=Revealed(a,"04106");
            Check(a.MainScheme.Threat==at+1&&a.Player.Health==ah&&a.Zones[Zone.Hand].Count==1,"Alter-ego: only incite");
        });
        Test("Taskmaster's Training Camp gives each minion entering play a tough status card, by reveal or search",()=>
        {
            var s=Start();k.Put(s,"04108",Zone.SideSchemes);s=Revealed(s,"04101");var hunter=s.Zones[Zone.Minions].Single();Check(s.Cards[hunter].Status.Tough==1,"Revealed minion tough");
            var patrol=s.Zones[Zone.SideSchemes].First(c=>e.Definition(s,c).Id=="04154");s.Cards[patrol].Counters["threat"]=1;s.Cards[s.Player.IdentityId].Ready=true;
            s=k.Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:patrol)));
            Check(s.Zones[Zone.Minions].Count==2&&s.Zones[Zone.Minions].All(m=>s.Cards[m].Status.Tough==1),"Hydra Patrol's minion put into play is tough too");
            var none=Start();none=Revealed(none,"04101");Check(none.Cards[none.Zones[Zone.Minions].Single()].Status.Tough==0,"Without the camp, no tough");
        });
        Test("Black Widow against Taskmaster: Shadow of the Past discards her nemesis Taskmaster, deals her a facedown card and gains no surge (FFG rulings, December 2025 and September 25, 2026)",()=>
        {
            var s=Start(true,"standard","black-widow","black-widow-justice");var nemesis=s.Cards.Values.Single(c=>c.DefinitionId=="08026").Id;
            s=Revealed(s,"01190");
            Check(s.Cards[nemesis].Zone==Zone.EncounterDiscard&&s.Events.Any(x=>x.Kind=="Unique"),"The nemesis Taskmaster is discarded, and she is dealt a facedown encounter card");
            Check(s.Zones[Zone.SideSchemes].Any(c=>e.Definition(s,c).Id=="08027"),"Her nemesis side scheme is revealed");
            Check(!s.Events.Any(x=>x.Kind=="Surge"&&e.Definition(s,x.SourceId!).Id=="01190")&&s.Zones[Zone.EncounterDiscard].Any(c=>e.Definition(s,c).Id=="01190"),"Shadow of the Past is discarded without surge");
            Check(!s.Zones[Zone.EncounterDeck].Contains(nemesis),"Not shuffled into the encounter deck");
            var r=k.Start(new("black-widow","black-widow-justice","rhino","standard",["bomb_scare"]),7,true);r.MainScheme.Limit=100;var rn=r.Cards.Values.Single(c=>c.DefinitionId=="08026").Id;r=Revealed(r,"01190");
            Check(r.Zones[Zone.Minions].Contains(rn)&&!r.Events.Any(x=>x.Kind=="Surge"&&e.Definition(r,x.SourceId!).Id=="01190"),"Against another villain she still enters, without surge");
        });
        Test("Defeating Taskmaster's last stage wins; completing Hunting Down Heroes loses",()=>
        {
            foreach(var (difficulty,last) in new[]{("standard","04094"),("expert","04095")})
            {
                var s=Start(true,difficulty);
                for(var i=0;i<3&&s.Phase!=Phase.GameOver;i++){s.Villain.Status.Tough=0;s.Villains[0].Health=1;foreach(var r in s.Zones[Zone.Attachments].ToArray())Move(s,r,Zone.Removed);s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));}
                Check(s.Result=="Victory","Victory in "+difficulty);
            }
            var l=Start();l.MainScheme.Limit=12;l.MainScheme.Threat=11;l=Settle(Run(l,new Effect(EffectKind.AddThreat,l.Villain.CardId,l.MainScheme.CardId,1)));Check(l.Result=="Defeat","Completing the scheme loses");
        });
        Test("Taskmaster plays to a result in Standard and Expert with two heroes (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var difficulty in new[]{"standard","expert"})foreach(var (identity,deck) in new[]{("spider-man","spider-man-justice-core"),("black-widow","black-widow-justice")})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(Setup(difficulty,identity,deck),seed,coverage,failureDirectory:".local/evidence/c6.3-fuzz-failures");Check(result.Passed,$"{identity} {difficulty} seed {seed}: {result.Failure}");}
        });
    }
}
