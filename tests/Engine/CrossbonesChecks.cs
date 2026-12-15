using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// C6.1: Incite, Piercing and Ranged on enemy attacks; the Weapon Master, Hydra Assault and
// Experimental Weapons modular sets against existing villains; the Crossbones scenario.
// Rules: RR v1.8 (Incite X, Piercing, Ranged, Retaliate X), The Rise of Red Skull rulebook,
// FFG rulings 109 (Jet-Trooper), 147 (Weapon Master/Machine Gun), 149 (Hydra Bomber).
static class CrossbonesChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C6.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Start(bool hero=true,string identity="spider-man",string scenario="rhino"){var s=k.Start(k.Setup(identity,scenario),5,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        GameState Apply(GameState s,Command c)=>k.Apply(e.Restore(e.Checkpoint(s)),c);
        GameState Settle(GameState s,string defender="none")=>k.Settle(e.Restore(e.Checkpoint(s)),defender:defender);
        GameState Choose(GameState s,string v)=>k.Choose(e.Restore(e.Checkpoint(s)),v);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(s);}
        GameState Reveal(GameState s,string code){var id=k.Put(s,code,Zone.EncounterDeck);return e.RevealEncounter(e.Restore(e.Checkpoint(s)),id);}
        string Attach(GameState s,string code,string? host=null){var id=k.Put(s,code,Zone.Attachments);s.Cards[id].AttachedTo=host??s.Villain.CardId;return id;}
        string Hero(GameState s)=>s.Player.IdentityId;
        // An enemy attack, answering the defender prompt with `defender` ("none" or a character).
        GameState Attack(GameState s,string enemy,string defender="none")=>Settle(Run(s,new Effect(EffectKind.Activate,enemy,Detail:"attack")),defender);
        void Boost(GameState s,string code)=>k.Top(s,Zone.EncounterDeck,code);
        // The Crossbones scenario with its recommended sets (offered in batch 6; built directly until then).
        GameSetup Crossbones(string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core")=>new(identity,deck,"crossbones",difficulty,["hydra_assault","weap_master","legions_of_hydra"]);
        GameState StartCrossbones(bool hero=true,string difficulty="standard",string identity="spider-man",string deck="spider-man-justice-core"){var s=k.Start(Crossbones(difficulty,identity,deck),7,hero);k.ClearHand(s);s.MainScheme.Limit=100;return s;}
        List<string> Experimental(GameState s)=>s.Zones[Zone.EncounterDeck].Where(c=>s.Cards[c].Pile=="experimental").ToList();
        string OnCrossbones(GameState s,string code)=>s.Zones[Zone.Attachments].FirstOrDefault(a=>e.Definition(s,a).Id==code&&s.Cards[a].AttachedTo==s.Villain.CardId)??"";

        Test("Piercing discards the target's tough status card only when the attack deals damage (RR Piercing)",()=>
        {
            var s=Start();Attach(s,"04148");Boost(s,"01107");s.Player.Status.Tough=1;var hp=s.Player.Health;
            Check(e.Value(s,s.Villain.CardId,Stat.Attack)==e.Definition(s,s.Villain.CardId).Attack+1,"Combat Knife gives +1 ATK");
            s=Attack(s,s.Villain.CardId);Check(s.Player.Status.Tough==0&&s.Player.Health<hp,"Undefended: tough discarded and damage dealt");
            var d=Start();Attach(d,"04148");Boost(d,"01107");d.Player.Status.Tough=1;var ally=k.Put(d,"01083",Zone.Allies);d.Cards[ally].Status.Tough=1;
            d=Attack(d,d.Villain.CardId,ally);Check(d.Cards[ally].Status.Tough==0&&d.Player.Status.Tough==1,"Only the damaged defender loses tough");
            var n=Start();Boost(n,"01107");n.Player.Status.Tough=1;var nh=n.Player.Health;n=Attack(n,n.Villain.CardId);Check(n.Player.Status.Tough==0&&n.Player.Health==nh,"Without piercing, tough prevents the damage");
            // Spider-Man DEF 3 against Rhino's 2 ATK + 1 (Combat Knife) with a boost card without icons: no damage.
            var f=Start();Attach(f,"04148");Boost(f,"01104");f.Player.Status.Tough=1;var fh=f.Player.Health;f=Attack(f,f.Villain.CardId,Hero(f));
            Check(f.Player.Status.Tough==1&&f.Player.Health==fh,"Fully defended: no damage, tough stays");
        });
        Test("Hydra Sidearm and Laser Rifle make the villain's attacks ranged, ignoring retaliate (RR Ranged)",()=>
        {
            foreach(var weapon in new[]{"04149","04072",""})
            {
                var s=Start(identity:"hulk");k.Put(s,"10010",Zone.Upgrades);if(weapon!="")Attach(s,weapon);Boost(s,"01107");var villainHp=s.Villain.Health;
                s=Attack(s,s.Villain.CardId);
                Check(s.Villain.Health==(weapon==""?villainHp-1:villainHp),"Retaliate "+(weapon==""?"hits":"is ignored")+" "+weapon);
            }
            var r=Start();Attach(r,"04072");Check(e.Value(r,r.Villain.CardId,Stat.Attack)==e.Definition(r,r.Villain.CardId).Attack+1,"Laser Rifle +1 ATK");
        });
        Test("Energy Shield gives the villain retaliate 1; Exo-Suit adds ATK and SCH; each weapon's Hero Action needs its printed resources",()=>
        {
            var s=Start();Attach(s,"04073");var hp=s.Player.Health;var vh=s.Villain.Health;
            s=Settle(Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)));Check(s.Player.Health==hp-1&&s.Villain.Health<vh,"Retaliate 1 against the basic attack");
            var x=Start();Attach(x,"04075");var d=e.Definition(x,x.Villain.CardId);
            Check(e.Value(x,x.Villain.CardId,Stat.Attack)==d.Attack+1&&e.Value(x,x.Villain.CardId,Stat.Scheme)==d.Scheme+1,"Exo-Suit +1 ATK/+1 SCH");
            // Resource cards: 08010 energy, 08008 mental, 08006 physical.
            foreach(var (code,right,wrong) in new[]{("04072",new[]{"08010","08006"},new[]{"08008","08006"}),("04073",new[]{"08010","08008"},new[]{"08006","08006"}),("04074",new[]{"08008","08006"},new[]{"08010","08010"}),("04075",new[]{"08010","08008","08006"},new[]{"08010","08008","08008"}),("04148",new[]{"08008","08006"},new[]{"08010","08006"}),("04149",new[]{"08008","08006"},new[]{"08010","08008"})})
            {
                var ok=Start();var card=Attach(ok,code);foreach(var r in right)k.Put(ok,r,Zone.Hand);Check(e.CanUseAbility(ok,card),"Hero Action with its resources: "+code);
                var no=Start();var other=Attach(no,code);foreach(var r in wrong)k.Put(no,r,Zone.Hand);Check(!e.CanUseAbility(no,other),"Not with other resources: "+code);
                var ae=Start(false);var inAe=Attach(ae,code);foreach(var r in right)k.Put(ae,r,Zone.Hand);Check(!e.CanUseAbility(ae,inAe),"Hero form only: "+code);
            }
        });
        Test("Power Gauntlets: after the villain attacks and damages you, discard a chosen card; not when an ally defends",()=>
        {
            var s=Start();Attach(s,"04074");Boost(s,"01107");var keep=k.Put(s,"01090",Zone.Hand);var lose=k.Put(s,"01089",Zone.Hand);var offered=0;
            s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
            s=k.Settle(e.Restore(e.Checkpoint(s)),choose:st=>{if(st.Decision!.Options.Any(o=>o.Value==lose)){offered=st.Decision.Options.Count;return lose;}return null;});
            Check(offered==2,"A choice of the two cards");Check(s.Cards[lose].Zone==Zone.PlayerDiscard&&s.Cards[keep].Zone==Zone.Hand,"The chosen card is discarded");
            var a=Start();Attach(a,"04074");Boost(a,"01107");k.Put(a,"01090",Zone.Hand);var ally=k.Put(a,"01083",Zone.Allies);a=Attack(a,a.Villain.CardId,ally);Check(a.Zones[Zone.Hand].Count==1,"Ally defense: no discard");
        });
        Test("Weapon Master: the villain attacks or schemes, then surges only while armed",()=>
        {
            foreach(var (hero,armed) in new[]{(true,true),(true,false),(false,true),(false,false)})
            {
                var s=Start(hero);if(armed)Attach(s,"04149");var next=k.Top(s,Zone.EncounterDeck,"01107");Boost(s,"01107");var threat=s.MainScheme.Threat;
                s=Reveal(s,"04150");s=Settle(s);
                Check(s.EncounterReveals.Contains(next)==armed,$"Surge {(armed?"":"not ")}revealed (hero {hero})");
                if(!hero)Check(s.MainScheme.Threat>threat,"Alter-ego: the villain schemed");
            }
        });
        Test("Weapon Master does not count Charge, which prints no trait, as a Weapon (card corrections)",()=>
        {
            var s=Start(false);Attach(s,"01099");var next=k.Top(s,Zone.EncounterDeck,"01107");Boost(s,"01107");
            s=Settle(Reveal(s,"04150"));Check(!s.EncounterReveals.Contains(next),"No surge with only Charge attached");
        });
        Test("Concussion Grenade: confuse or stun, doubled when already so",()=>
        {
            foreach(var already in new[]{false,true})
            {
                var s=Start(false);s.Player.Status.Confused=already?1:0;var threat=s.MainScheme.Threat;s=Settle(Reveal(s,"04151"));
                Check(s.Player.Status.Confused==1&&s.MainScheme.Threat==threat+(already?2:1),"Alter-ego, already "+already);
                var h=Start();h.Player.Status.Stunned=already?1:0;var hp=h.Player.Health;h=Settle(Reveal(h,"04151"));
                Check(h.Player.Status.Stunned==1&&h.Player.Health==hp-(already?2:1),"Hero, already "+already);
            }
        });
        Test("Hydra Flame-Soldier: undefended attacks and its boost during an undefended attack discard a chosen support",()=>
        {
            var s=Start();var soldier=k.Put(s,"04145",Zone.Minions);var tower=k.Put(s,"01091",Zone.Supports);var carrier=k.Put(s,"01092",Zone.Supports);
            s=Run(s,new Effect(EffectKind.Activate,soldier,Detail:"attack"));
            while(s.Activation?.AwaitingDefender!=true&&s.Acknowledgment is not null)s=k.Ack(s);
            s=Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation!.Id));
            for(var i=0;i<20&&s.Decision is null&&(s.Acknowledgment is not null||s.Window is not null);i++)s=s.Acknowledgment is not null?k.Ack(s):Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window!.Id));
            Check(s.Decision?.Options.Count==2,"Choose which support");s=Settle(Choose(s,carrier));Check(s.Cards[carrier].Zone==Zone.PlayerDiscard&&s.Cards[tower].Zone==Zone.Supports,"Chosen support discarded");
            var d=Start();var minion=k.Put(d,"04145",Zone.Minions);k.Put(d,"01091",Zone.Supports);var ally=k.Put(d,"01083",Zone.Allies);d=Attack(d,minion,ally);Check(d.Zones[Zone.Supports].Count==1,"Defended: nothing discarded");
            var b=Start();k.Put(b,"01091",Zone.Supports);Boost(b,"04145");b=Attack(b,b.Villain.CardId);Check(b.Zones[Zone.Supports].Count==0,"Boost during an undefended villain attack");
            var bd=Start();k.Put(bd,"01091",Zone.Supports);Boost(bd,"04145");var guard=k.Put(bd,"01083",Zone.Allies);bd=Attack(bd,bd.Villain.CardId,guard);Check(bd.Zones[Zone.Supports].Count==1,"Boost during a defended attack does nothing");
        });
        Test("Hydra Jet-Trooper: its boost makes the villain attack again, before retaliate, with no boost cards (ruling 109)",()=>
        {
            var s=Start(identity:"hulk");k.Put(s,"10010",Zone.Upgrades);Boost(s,"04146");var deck=s.Zones[Zone.EncounterDeck].Count;var vh=s.Villain.Health;
            s=Attack(s,s.Villain.CardId);
            var attacks=s.Events.Count(x=>x.Kind=="Activation"&&x.SourceId==s.Villain.CardId);
            Check(attacks>=2,"The villain attacked twice ("+attacks+")");
            Check(s.Zones[Zone.EncounterDeck].Count==deck-1,"Only the first attack took a boost card");
            Check(s.Villain.Health==vh-2,"Retaliate against both attacks");
            var a=Start(false);Boost(a,"04146");var before=a.Events.Count;a=Run(a,new Effect(EffectKind.Activate,a.Villain.CardId,Detail:"scheme"));a=Settle(a);
            Check(!a.Events.Skip(before).Any(x=>x.Kind=="Activation"&&x.Message.Contains("attacks")),"Alter-ego: no attack");
        });
        Test("Hydra Jet-Trooper has quickstrike; Hail Hydra! (Hydra Assault) makes engaged Hydra minions attack, or searches",()=>
        {
            var s=Start();var hp=s.Player.Health;var jet=k.Put(s,"04146",Zone.EncounterDeck);s=Settle(e.RevealEncounter(e.Restore(e.Checkpoint(s)),jet));
            Check(s.Player.Health<hp&&s.Zones[Zone.Minions].Contains(jet),"Quickstrike attack on entry");
            var h=Start();k.Put(h,"04145",Zone.EncounterDeck);var health=h.Player.Health;h=Settle(Reveal(h,"04147"));
            Check(h.Zones[Zone.Minions].Any(m=>e.HasTrait(h,m,"Hydra"))&&h.Player.Health==health,"No Hydra minion engaged: search and put one into play");
            var g=Start();var engaged=k.Put(g,"04145",Zone.Minions);var ghp=g.Player.Health;g=Settle(Reveal(g,"04147"));
            Check(g.Player.Health<ghp&&g.Zones[Zone.Minions].Count(m=>e.HasTrait(g,m,"Hydra"))==1,"An engaged Hydra minion attacks instead");
        });

        Test("Crossbones setup: Standard stages I-II with the Experimental Weapons deck apart; Expert starts with II armed",()=>
        {
            var s=StartCrossbones(false);
            Check(e.Definition(s,s.Villain.CardId).Id=="04058"&&e.Definition(s,s.MainScheme.CardId).Id=="04061b","Crossbones I and Attack on Mount Athena 1B");
            var experimental=Experimental(s);Check(experimental.Count==4&&experimental.All(c=>e.HasTrait(s,c,"Experimental")),"Four Experimental cards in their own deck");
            var sets=s.Zones[Zone.EncounterDeck].Where(c=>s.Cards[c].Pile==null).Select(c=>e.Definition(s,c).SetCode).ToHashSet();
            Check(sets.SetEquals(["crossbones","hydra_assault","weap_master","legions_of_hydra","standard"])||sets.IsSupersetOf(["crossbones","hydra_assault","weap_master","legions_of_hydra","standard"]),"Scenario, modular and standard sets in the encounter deck: "+string.Join(",",sets));
            Check(!sets.Contains("exper_weapon"),"No Experimental card among ordinary encounter cards");
            var restored=e.Restore(e.Checkpoint(s));Check(Experimental(restored).SequenceEqual(experimental),"The separate deck survives a checkpoint");
            Check(!GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Any(c=>experimental.Contains(c)),"Ordinary draws never take Experimental cards");
            var x=StartCrossbones(false,"expert");var gun=OnCrossbones(x,"04064");
            Check(e.Definition(x,x.Villain.CardId).Id=="04059"&&gun!=""&&x.Cards[gun].Counters["ammo"]==2,"Crossbones II attaches the Machine Gun with 2 ammo per player at setup");
            Check(x.Zones[Zone.SetAside].Any(c=>e.Definition(x,c).Id=="04060")&&x.Zones[Zone.EncounterDeck].Concat(x.Zones[Zone.EncounterDiscard]).All(c=>e.Definition(x,c).Id!="04064"),"Stage III waits; the gun left the deck");
        });
        Test("The Infinity Stone, The Getaway and Crossbones III reveal the top Experimental Weapon, which then belongs to the encounter deck",()=>
        {
            var s=StartCrossbones(false);var top=Experimental(s)[0];s.MainScheme.Threat=s.MainScheme.Limit=5;s.MainScheme.Threat=5;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,s.MainScheme.CardId,1)));
            Check(e.Definition(s,s.MainScheme.CardId).Id=="04062b","Stage 2 revealed");
            Check(s.Cards[top].Pile==null&&(s.Cards[top].AttachedTo==s.Villain.CardId||s.Cards[top].Zone==Zone.EncounterDiscard),"The top Experimental card entered play (or found no host)");
            Check(Experimental(s).Count==3,"Three left in the Experimental deck");
            if(s.Cards[top].Zone==Zone.Attachments){s=Run(s,new Effect(EffectKind.Discard,s.Villain.CardId,top));Check(s.Cards[top].Zone==Zone.EncounterDiscard&&s.Cards[top].Pile==null,"Discarded to the encounter discard pile");}
            var x=StartCrossbones(false,"expert");var next=Experimental(x)[0];x.Villains[0].Health=1;
            x=Settle(Run(x,new Effect(EffectKind.Damage,x.Player.IdentityId,x.Villain.CardId,1,Detail:"damage")));
            Check(e.Definition(x,x.Villain.CardId).Id=="04060"&&x.Cards[next].Pile==null&&x.Cards[next].Zone!=Zone.EncounterDeck,"Crossbones III reveals the next Experimental Weapon");
            var empty=StartCrossbones(false);foreach(var c in Experimental(empty))Move(empty,c,Zone.Removed);empty.MainScheme.Threat=empty.MainScheme.Limit=5;
            empty=Settle(Run(empty,new Effect(EffectKind.AddThreat,empty.Villain.CardId,empty.MainScheme.CardId,1)));Check(e.Definition(empty,empty.MainScheme.CardId).Id=="04062b","An empty Experimental deck reveals nothing");
        });
        Test("Completing The Getaway loses; earlier stages advance",()=>
        {
            var s=StartCrossbones(false);foreach(var id in s.Zones[Zone.MainSchemeDeck].ToArray())Move(s,id,Zone.Removed);
            var getaway=k.Put(s,"04063b",Zone.MainScheme);Move(s,s.MainScheme.CardId,Zone.Removed);s.MainScheme.CardId=getaway;s.MainScheme.Limit=5;s.MainScheme.Threat=5;
            s=Settle(Run(s,new Effect(EffectKind.AddThreat,s.Villain.CardId,getaway,1)));Check(s.Phase==Phase.GameOver&&s.Result=="Defeat","The Getaway completed");
        });
        Test("Crossbones' attacks gain piercing only while he has a Weapon attachment",()=>
        {
            foreach(var armed in new[]{true,false})
            {
                var s=StartCrossbones();if(armed)Attach(s,"04148");Boost(s,"04068");s.Player.Status.Tough=1;var hp=s.Player.Health;
                // Tough is discarded either way: piercing before the damage, or by preventing it.
                s=Attack(s,s.Villain.CardId);Check(s.Player.Status.Tough==0&&(s.Player.Health<hp)==armed,"Armed "+armed);
            }
            var armor=StartCrossbones();Attach(armor,"04065");Check(!e.HasKeyword(armor,armor.Villain.CardId,Keyword.Piercing),"Armor is not a Weapon");
        });
        Test("Crossbones' Machine Gun: each attack against you spends ammo for boost-icon indirect damage; empty, it is discarded, before Weapon Master checks (ruling 147)",()=>
        {
            var s=StartCrossbones();s.Villain.Status=new();var gun=Attach(s,"04064");s.Cards[gun].Counters["ammo"]=2;Boost(s,"04068");var top=k.Top(s,Zone.EncounterDeck,"04067");var hp=s.Player.Health;
            s=Attack(s,s.Villain.CardId);Check(s.Cards[gun].Counters["ammo"]==1&&s.Cards[top].Zone==Zone.EncounterDiscard,"One ammo spent, one card discarded");
            Check(s.Player.Health==hp-3&&s.Villain.Status.Tough==1,"Indirect damage for the discarded boost icons (2), before the boost card (Hard as Nails: tough, 0 icons) and the 1 ATK attack");
            var w=StartCrossbones();var last=Attach(w,"04064");w.Cards[last].Counters["ammo"]=1;var surge=k.Top(w,Zone.EncounterDeck,"01107");k.Top(w,Zone.EncounterDeck,"04068");k.Top(w,Zone.EncounterDeck,"04068");
            w=Settle(Reveal(w,"04150"));Check(w.Cards[last].Zone==Zone.EncounterDiscard,"The empty gun is discarded");
            Check(!w.EncounterReveals.Contains(surge),"Weapon Master finds no Weapon after the gun's interrupt: no surge");
            var ae=StartCrossbones(false);var idle=Attach(ae,"04064");ae.Cards[idle].Counters["ammo"]=2;Boost(ae,"04068");ae=Settle(Run(ae,new Effect(EffectKind.Activate,ae.Villain.CardId,Detail:"scheme")));
            Check(ae.Cards[idle].Counters["ammo"]==2,"No ammo spent when Crossbones schemes");
        });
        Test("Hydra Bomber: take 2 damage or place 1 threat, and a tough player may choose the damage (ruling 149)",()=>
        {
            foreach(var option in new[]{"damage","threat"})
            {
                var s=StartCrossbones();var hp=s.Player.Health;var threat=s.MainScheme.Threat;var bomber=k.Put(s,"04066",Zone.EncounterDeck);
                s=e.RevealEncounter(e.Restore(e.Checkpoint(s)),bomber);while(s.Decision is null&&s.Acknowledgment is not null)s=k.Ack(s);
                s=Settle(Choose(s,option));Check(option=="damage"?s.Player.Health==hp-2:s.MainScheme.Threat==threat+1,option);
            }
            var t=StartCrossbones();t.Player.Status.Tough=1;var th=t.Player.Health;var b=k.Put(t,"04066",Zone.EncounterDeck);t=e.RevealEncounter(e.Restore(e.Checkpoint(t)),b);while(t.Decision is null&&t.Acknowledgment is not null)t=k.Ack(t);
            Check(t.Decision!.Options.Any(o=>o.Value=="damage"),"Tough may still choose damage");t=Settle(Choose(t,"damage"));Check(t.Player.Status.Tough==0&&t.Player.Health==th,"Tough prevents it");
        });
        Test("Full Auto: surge in alter-ego; in hero form discard Crossbones' ATK in cards for indirect damage",()=>
        {
            var a=StartCrossbones(false);var next=k.Top(a,Zone.EncounterDeck,"01107");a=Settle(Reveal(a,"04067"));Check(a.EncounterReveals.Contains(next),"Surge");
            var s=StartCrossbones();var atk=e.Value(s,s.Villain.CardId,Stat.Attack);var tops=Enumerable.Range(0,atk).Select(_=>k.Top(s,Zone.EncounterDeck,"04067")).ToList();var hp=s.Player.Health;
            s=Settle(Reveal(s,"04067"));Check(tops.All(c=>s.Cards[c].Zone==Zone.EncounterDiscard),"X = ATK cards discarded");Check(s.Player.Health==hp-tops.Sum(c=>e.Definition(s,c).Boost),"Indirect damage per boost icon");
        });
        Test("Hard as Nails: tough, or heal 3 when already tough; the boost does the same",()=>
        {
            var s=StartCrossbones();s=Settle(Reveal(s,"04068"));Check(s.Villain.Status.Tough==1,"Tough");
            var h=StartCrossbones();h.Villain.Status.Tough=1;h.Villains[0].Health-=5;var vh=h.Villain.Health;h=Settle(Reveal(h,"04068"));Check(h.Villain.Health==vh+3,"Heal 3");
            var b=StartCrossbones();Boost(b,"04068");b=Attack(b,b.Villain.CardId);Check(b.Villain.Status.Tough==1,"Boost gives tough");
        });
        Test("Raid the Armory: incite 1 first, then discard until a Weapon attachment and reveal it",()=>
        {
            var s=StartCrossbones();var threat=s.MainScheme.Threat;var junk=k.Top(s,Zone.EncounterDeck,"04067");k.Top(s,Zone.EncounterDeck,"04068");
            var weapon=s.Zones[Zone.EncounterDeck].First(c=>s.Cards[c].Pile==null&&e.HasTrait(s,c,"Weapon")&&e.Definition(s,c).Type=="attachment");
            s.Zones[Zone.EncounterDeck].Remove(weapon);s.Zones[Zone.EncounterDeck].Insert(2,weapon);
            s=Settle(Reveal(s,"04069"));Check(s.MainScheme.Threat>=threat+1,"Incite 1");
            Check(s.Cards[weapon].AttachedTo==s.Villain.CardId&&s.Cards[junk].Zone==Zone.EncounterDiscard,"Discarded until the Weapon, which is revealed and attached");
            Check(s.Events.FindIndex(x=>x.Kind=="Thwart"||x.Message.Contains("threat"))>=0,"Threat event recorded");
        });
        Test("Crossbones' Assault: when defeated, Crossbones activates against the player; Cornered Staff adds threat per boost icon",()=>
        {
            var s=StartCrossbones();var scheme=k.Put(s,"04070",Zone.SideSchemes);s.Cards[scheme].Counters["threat"]=1;Boost(s,"04068");var hp=s.Player.Health;
            s=Settle(Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:scheme)));Check(s.Cards[scheme].Zone==Zone.EncounterDiscard&&s.Player.Health<hp,"Defeat triggers an attack in hero form");
            var a=StartCrossbones(false);var sa=k.Put(a,"04070",Zone.SideSchemes);a.Cards[sa].Counters["threat"]=1;Boost(a,"04068");var threat=a.MainScheme.Threat;
            a=Settle(Run(a,new Effect(EffectKind.RemoveThreat,a.Player.IdentityId,sa,1)));Check(a.Cards[sa].Zone==Zone.EncounterDiscard&&a.MainScheme.Threat>threat,"In alter-ego it schemes");
            var c=StartCrossbones();var icons=new[]{"04067","04067"};k.Top(c,Zone.EncounterDeck,icons[0]);var boost=e.Catalog.Definitions[icons[0]].Boost;
            c=Settle(Reveal(c,"04071"));var staff=c.Zones[Zone.SideSchemes].First(x=>e.Definition(c,x).Id=="04071");
            Check(c.Cards[staff].Counters["threat"]==e.Catalog.Definitions["04071"].BaseThreat+boost,"Base threat plus the discarded boost icons");
        });

        Test("Crossbones plays to a result in Standard and Expert with two heroes (fuzz, 10 seeds each)",()=>
        {
            var fuzzer=new Fuzzer(e);var coverage=new Fuzzer.Coverage();
            foreach(var difficulty in new[]{"standard","expert"})foreach(var (identity,deck) in new[]{("spider-man","spider-man-justice-core"),("hulk","hulk-aggression")})
                foreach(var seed in Enumerable.Range(1,10).Select(i=>(uint)i))
                {var result=fuzzer.Play(Crossbones(difficulty,identity,deck),seed,coverage,failureDirectory:".local/evidence/c6.1-fuzz-failures");Check(result.Passed,$"{identity} {difficulty} seed {seed}: {result.Failure}");}
        });

        Test("Defeating Crossbones' last stage wins in Standard (II) and Expert (III)",()=>
        {
            foreach(var (difficulty,last) in new[]{("standard","04059"),("expert","04060")})
            {
                var s=StartCrossbones(true,difficulty);
                for(var i=0;i<3&&e.Definition(s,s.Villain.CardId).Id!=last&&s.Phase!=Phase.GameOver;i++)
                {s.Villains[0].Health=1;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));}
                Check(e.Definition(s,s.Villain.CardId).Id==last&&s.Phase!=Phase.GameOver,"Reached the last stage "+difficulty);
                s.Villains[0].Health=1;s=Settle(Run(s,new Effect(EffectKind.Damage,s.Player.IdentityId,s.Villain.CardId,1,Detail:"damage")));
                Check(s.Phase==Phase.GameOver&&s.Result=="Victory","Victory "+difficulty);
            }
        });
    }
}
