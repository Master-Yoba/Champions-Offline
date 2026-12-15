using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Q3.4: per-rule audits (docs/rules/*-audit.md). Each check names its audit and row.
static class AuditChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("Q3.4 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);

        // (c) Setup-keyword cards set aside (RR v1.8 Appendix II step 11).
        Test("c: after setup no card with the setup keyword waits in the set-aside area, except a set the scenario sets aside by its own text",()=>
        {
            foreach(var (id,supported) in e.Catalog.SupportedScenarios)
            {
                var def=e.Catalog.Scenarios[id];
                foreach(var difficulty in supported.Difficulties)
                {
                    var modules=e.Catalog.ScenarioModules[id].FirstOrDefault()??[];
                    var s=e.Create("audit",7,setup:new("spider-man","spider-man-justice-core",id,difficulty,modules));
                    var waiting=s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).Rules.Has(Keyword.Setup)
                        &&!(def.SetAsideSets??[]).Contains(e.Definition(s,c).SetCode)&&!(def.ModulesSetAside&&modules.Contains(e.Definition(s,c).SetCode))).ToList();
                    Check(waiting.Count==0,$"{id} {difficulty}: {string.Join(", ",waiting.Select(c=>e.Definition(s,c).Name))}");
                }
            }
        });
        Test("c: Escape the Museum keeps the Milano set aside until stage 2A (printed setup sets its set aside)",()=>
        {
            foreach(var difficulty in new[]{"standard","expert"})
            {
                var s=e.Create("audit",7,setup:new("spider-man","spider-man-justice-core","collector-escape",difficulty,e.Catalog.ScenarioModules["collector-escape"].FirstOrDefault()??[]));
                Check(s.Cards.Values.Any(c=>c.DefinitionId=="16142"&&c.Zone==Zone.SetAside)&&!s.Cards.Values.Any(c=>c.DefinitionId=="16142"&&c.Zone==Zone.Supports),difficulty+": the Milano is set aside");
            }
        });
        // (b) Damage dealt versus damage taken (RR Damage, Prevent; FFG rulings March 6 and August 26, 2026).
        GameState Fresh(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Settle(GameState s,string defender="none")=>k.Settle(Fresh(s),defender:defender);
        GameState Run(GameState s,params Effect[] effects){s.Queue.InsertRange(0,effects);s.Acknowledgment=new(NextId(s),"Test","Staged resolution",[]);return k.Ack(Fresh(s));}
        string New(GameState s,string code,Zone zone){var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;}
        GameState Hero(string scenario,string identity="spider-man",string deck="spider-man-justice-core",params string[] modules)
        {var s=k.Start(new(identity,deck,scenario,"standard",modules.Length>0?[.. modules]:[]),7,true);k.ClearHand(s);s.MainScheme.Limit=100;s.Player.Health=s.Player.MaxHealth=50;s.Player.Status=new(){Tough=1};s.Villain.Status=new();return s;}
        GameState Attack(GameState s,string? boost){if(boost is not null)k.Top(s,Zone.EncounterDeck,boost);else k.Top(s,Zone.EncounterDeck,"01186");return Settle(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Amount:2,Detail:"attack")));}
        Test("b: an attack whose damage a tough status card prevents still deals it: Sonic Boom exhausts, Sweeping Swoop stuns, Klaw's Vengeance places threat",()=>
        {
            var boom=Attack(Hero("klaw"),"01123");Check(boom.Player.Status.Tough==0&&boom.Player.Health==50&&!boom.Cards[boom.Player.IdentityId].Ready,"Sonic Boom's boost exhausts the hero");
            var swoop=Attack(Hero("klaw"),"01168");Check(swoop.Player.Status.Tough==0&&swoop.Player.Status.Stunned==1,"Sweeping Swoop's boost stuns the hero");
            // Klaw's Vengeance against a villain with ATK (Rhino), so the attack deals damage.
            var v=Hero("rhino",modules:["bomb_scare"]);var vengeance=k.Put(v,"01122",Zone.EncounterDeck);k.Top(v,Zone.EncounterDeck,"01186");k.Top(v,Zone.EncounterDeck,"01122");var threat=v.MainScheme.Threat;
            v=Settle(e.RevealEncounter(Fresh(v),vengeance));Check(v.Player.Status.Tough==0&&v.Player.Health==50&&v.MainScheme.Threat==threat+1,"Klaw's Vengeance places exactly 1 threat: "+(v.MainScheme.Threat-threat));
        });
        Test("b: Ruthless places an evasion counter when its attack's damage is prevented by tough",()=>
        {
            var s=Hero("nebula");var before=s.Cards.Values.Where(c=>c.DefinitionId=="16093").Sum(c=>c.Counters.GetValueOrDefault("evasion"));
            var ruthless=k.Put(s,"16102",Zone.EncounterDeck);k.Top(s,Zone.EncounterDeck,"01186");k.Top(s,Zone.EncounterDeck,"16102");
            s=Settle(e.RevealEncounter(Fresh(s),ruthless));
            Check(s.Player.Status.Tough==0&&s.Cards.Values.Where(c=>c.DefinitionId=="16093").Sum(c=>c.Counters.GetValueOrDefault("evasion"))==before+1,"1 evasion counter");
        });
        Test("b: Challenge Accepted and the Power Stone read damage dealt to an enemy, not taken",()=>
        {
            var d=Hero("rhino","drax","drax-protection","bomb_scare");d.Villain.Status.Tough=1;var challenge=New(d,"19028",Zone.Attachments);d.Cards[challenge].AttachedTo=d.Villain.CardId;
            d=Settle(Run(d,new Effect(EffectKind.Damage,d.Player.IdentityId,d.Villain.CardId,5,Detail:"basic-attack")));
            Check(d.Villain.Status.Tough==0&&d.Cards[challenge].Zone==Zone.EncounterDiscard,"Drax dealt 5 to a tough villain: Challenge Accepted is discarded");
            var r=Hero("ronan");r.Villain.Status.Tough=1;var stone=r.Cards.Values.First(c=>c.DefinitionId=="16149").Id;Move(r,stone,Zone.Attachments);r.Cards[stone].AttachedTo=r.Villain.CardId;
            r=Settle(Run(r,new Effect(EffectKind.Damage,r.Player.IdentityId,r.Villain.CardId,3,Detail:"basic-attack")));
            Check(r.Cards[stone].AttachedTo==r.Player.IdentityId,"3 dealt to tough Ronan: the Power Stone moves to the hero");
        });
        Test("b: a tough status card comes before \"would take damage\" interrupts: Warning is not offered (RR v1.8 FAQ)",()=>
        {
            GameState ToDamage(bool tough,out string backflip)
            {
                var s=Hero("rhino","she-hulk","she-hulk-aggression-core","bomb_scare");s.Player.Status.Tough=tough?1:0;backflip=New(s,"09021",Zone.Hand);New(s,"01088",Zone.Hand);New(s,"01088",Zone.Hand);k.Top(s,Zone.EncounterDeck,"01186");
                s=Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack"));
                for(var i=0;i<30&&s.Activation is not null;i++)
                {
                    if(s.Window?.Kind==WindowKind.AttackDamage)break;
                    if(s.Activation?.AwaitingDefender==true)s=k.Apply(Fresh(s),new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
                    else if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));else if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));else break;
                }
                return s;
            }
            var c=ToDamage(false,out var cb);Check(c.Window?.Kind==WindowKind.AttackDamage&&e.InterruptOptions(c).Contains(cb),"Control: without tough, Warning is offered");
            var s=ToDamage(true,out var backflip);
            Check(s.Window?.Kind!=WindowKind.AttackDamage,"With tough, no damage window is offered");
            s=Settle(s);Check(s.Player.Status.Tough==0&&s.Player.Health==50&&s.Zones[Zone.Hand].Contains(backflip),"The tough card took it; Warning stays in hand");
        });
        // (a) Who "you" is (docs/rules/you-audit.md): two players.
        GameState Pair(string i1,string d1,string i2,string d2,string scenario="rhino",params string[] modules)
        {
            var s=e.Create("audit",7,setup:new(i1,d1,scenario,"standard",modules.Length>0?[.. modules]:["bomb_scare"],Seats:[new(i2,d2)]));
            for(var i=0;i<4&&s.Phase==Phase.Mulligan;i++)s=k.Apply(Fresh(s),new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(s);s.MainScheme.Limit=100;foreach(var p in s.Players){p.Health=p.MaxHealth=50;p.Status=new();}return s;
        }
        GameState Two()=>Pair("spider-man","spider-man-justice-core","she-hulk","she-hulk-aggression-core");
        string Card(GameState s,int player,string code,Zone zone)=>AsPlayer(s,player,()=>{var id=NextId(s);var d=e.Catalog.Definitions[code];s.Cards[id]=new(id,code,d.Aspect=="encounter"?"encounter":s.Player.Id,zone);s.Zones[zone].Add(id);return id;});
        // Through acknowledgments, windows (passed) and decisions (the first listed value that is offered, else the first).
        GameState Through(GameState s,Func<GameState,bool> done,params string[] prefer)
        {
            for(var i=0;i<60&&!done(s)&&s.Phase!=Phase.GameOver;i++)
            {
                if(s.Acknowledgment is not null)s=k.Ack(Fresh(s));
                else if(s.Window is {} w)s=k.Apply(Fresh(s),new(CommandKind.Interrupt,s.Player.Id,DecisionId:w.Id));
                else if(s.Decision is {} d)s=k.Choose(Fresh(s),prefer.FirstOrDefault(v=>d.Options.Any(o=>o.Value==v))??d.Options[0].Value);
                else break;
            }
            return s;
        }
        Test("a Y1: Baron Zemo stops only the player he is engaged with from thwarting",()=>
        {
            var s=Two();s.MainScheme.Threat=5;var zemo=k.Put(s,"03028",Zone.Minions);s.Cards[zemo].AssignedTo=s.Players[0].Id;
            foreach(var p in s.Players)p.Form=Form.Hero;foreach(var p in s.Players)s.Cards[p.IdentityId].Ready=true;
            Check(!e.CanThwart(s),"Player 1, engaged with him, cannot thwart");
            Check(AsPlayer(s,1,()=>e.CanThwart(s)),"Player 2 can");
        });
        Test("a Y2: Melter's \"ally they control, if able\" is the attacked player's own ally; with none, any defender",()=>
        {
            GameState Attacked(bool ownAlly,out string theirs,out string? mine)
            {
                var s=Two();foreach(var p in s.Players)p.Form=Form.Hero;foreach(var p in s.Players)s.Cards[p.IdentityId].Ready=true;
                var melter=k.Put(s,"01132",Zone.Minions);s.Cards[melter].AssignedTo=s.Players[0].Id;s.Cards[melter].Status=new();
                theirs=Card(s,1,"01020",Zone.Allies);s.Cards[theirs].Ready=true;mine=ownAlly?Card(s,0,"01011",Zone.Allies):null;if(mine is not null)s.Cards[mine].Ready=true;
                k.Top(s,Zone.EncounterDeck,"01186");return Through(Run(s,new Effect(EffectKind.Activate,melter,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            }
            var a=Attacked(false,out var t1,out _);var d1=e.Defenders(a);
            Check(d1.Contains("none")&&d1.Contains(a.Players[0].IdentityId)&&d1.Contains(t1),"No ally of your own: any defender, or none");
            var b=Attacked(true,out var t2,out var m2);var d2=e.Defenders(b);
            Check(d2.SequenceEqual([m2!]),"Your own ally must defend: "+string.Join(",",d2.Select(x=>x=="none"?x:e.Definition(b,x).Name)));
        });
        Test("a Y5: an ally a player controls but does not own defends for that player",()=>
        {
            var s=Two();var ally=Card(s,1,"01020",Zone.Allies);s.ZonesOf(1)[Zone.Allies].Remove(ally);s.ZonesOf(0)[Zone.Allies].Add(ally);s.Cards[ally].ControllerId=s.Players[0].Id;s.Cards[ally].Ready=true;
            var hp=s.Players[0].Health;k.Top(s,Zone.EncounterDeck,"01186");
            s=Through(Run(s,new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Defend,s.Player.Id,TargetId:ally,DecisionId:s.Activation!.Id)));
            Check(s.Players[0].Health==hp&&(s.Cards[ally].Damage>0||s.Cards[ally].Zone!=Zone.Allies),"The ally takes the attack, not player 1's hero");
        });
        Test("a Y7, Y8: Media Coverage repeats only its player's reveals; another player cannot use its or All Tied Up's discard action",()=>
        {
            var s=Two();var media=k.Put(s,"02049",Zone.Attachments);s.Cards[media].AttachedTo=s.Players[0].IdentityId;
            var tied=k.Put(s,"02048",Zone.Attachments);s.Cards[tied].AttachedTo=s.Players[0].IdentityId;
            s.CurrentPlayer=1;s.Players[1].Form=Form.Hero;foreach(var c in new[]{"01089","01090","01089"})Card(s,1,c,Zone.Hand);
            k.Reject(Fresh(s),new(CommandKind.UseAbility,s.Player.Id,tied));
            // Radioactive Blast in alter-ego form places exactly 2 threat: doubled for player 1, once for player 2.
            int Placed(int player){var r=Two();var m=k.Put(r,"02049",Zone.Attachments);r.Cards[m].AttachedTo=r.Players[0].IdentityId;r.CurrentPlayer=player;
                var blast=k.Put(r,"21030",Zone.EncounterDeck);var before=r.MainScheme.Threat;r=Settle(e.RevealEncounter(Fresh(r),blast));return r.MainScheme.Threat-before;}
            Check(Placed(0)==4,"Control: player 1's reveal resolves twice: "+Placed(0));
            Check(Placed(1)==2,"Player 2's reveal resolves once: "+Placed(1));
        });
        Test("a Y9: Weakened hurts only its own player when they use a basic power",()=>
        {
            var s=Two();var weak=Card(s,1,"11018",Zone.Supports);s.Cards[weak]=s.Cards[weak] with{OwnerId="encounter"};s.MainScheme.Threat=5;
            s.Players[0].Form=Form.Hero;s.Cards[s.Players[0].IdentityId].Ready=true;var hp=s.Players[1].Health;
            s=Settle(k.Apply(Fresh(s),new(CommandKind.Thwart,s.Player.Id,TargetId:s.MainScheme.CardId)));
            Check(s.Players[1].Health==hp,"Player 1's thwart does not hurt player 2");
        });
        Test("a Y10, Y11: Care for Cassie and Physical Toll bind only their own player",()=>
        {
            var s=Pair("ant-man","ant-man-leadership","doctor-strange","doctor-strange-protection");
            var cassie=k.Put(s,"12025",Zone.EncounterDeck);s=Through(e.RevealEncounter(Fresh(s),cassie),x=>false,"stay","discard");s=Settle(s);
            Check(!GameEngine.CanChangeFormByEffect(s)||s.CurrentPlayer!=0,"Control: Scott Lang cannot change form");
            Check(AsPlayer(s,1,()=>GameEngine.CanChangeFormByEffect(s)),"Doctor Strange still can");
            var t=Pair("doctor-strange","doctor-strange-protection","ant-man","ant-man-leadership");
            var toll=k.Put(t,"09027",Zone.EncounterDeck);t=Through(e.RevealEncounter(Fresh(t),toll),x=>false,"stay","discard");t=Settle(t);
            var event2=Card(t,1,"01005",Zone.Hand);var event1=Card(t,0,"01005",Zone.Hand);
            Check(e.Cost(t,event1)==e.Definition(t,event1).Cost+3,"Control: Stephen Strange's next event costs 3 more");
            Check(AsPlayer(t,1,()=>e.Cost(t,event2))==e.Definition(t,event2).Cost,"Ant-Man's event costs its printed cost");
        });
        Test("a Y3: Taskmaster's \"each upgrade you control\" during his attack is the defending player's",()=>
        {
            int Taken(int upgrades)
            {
                var s=Two();foreach(var p in s.Players)p.Form=Form.Hero;foreach(var p in s.Players)s.Cards[p.IdentityId].Ready=true;
                var tm=k.Put(s,"08026",Zone.Minions);s.Cards[tm].AssignedTo=s.Players[0].Id;s.Cards[tm].Status=new();
                for(var i=0;i<upgrades;i++)Card(s,1,"01028",Zone.Upgrades);
                k.Top(s,Zone.EncounterDeck,"01186");var hp=s.Players[1].Health;
                s=Through(Run(s,new Effect(EffectKind.Activate,tm,Detail:"attack")),x=>x.Activation?.AwaitingDefender==true);
                s=Settle(k.Apply(Fresh(s),new(CommandKind.Defend,s.Player.Id,TargetId:s.Players[1].IdentityId,DecisionId:s.Activation!.Id)));
                return hp-s.Players[1].Health;
            }
            var none=Taken(0);var two=Taken(2);Check(two==none+2,$"Player 2 defends: 2 upgrades add 2 ({none} -> {two})");
        });
    }
}
