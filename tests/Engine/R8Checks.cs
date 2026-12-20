using MarvelChampions.Local.Engine;

static class R8Checks
{
    public static void Register(GameEngine engine, List<(string Name, Func<Task> Run)> tests)
    {
        var catalog = engine.Catalog;
        var kit = new Kit(engine);
        void Test(string name, Action body) => tests.Add((name, () => { body(); return Task.CompletedTask; }));
        void Report(bool ok, string detail) => Kit.Check(ok, detail);
        GameSetup Setup(string hero, string scenario) => catalog.FirstSetup((i, _) => i == hero, scenario)!;
        GameState Pair(string first, string second, string scenario, uint seed)
        {
            var other = Setup(second, scenario);
            var setup = Setup(first, scenario) with { Seats = [new(other.Identity, other.Deck)] };
            var s = engine.Create("review", seed, setup: setup);
            for (int i = 0; i < 2; i++) s = kit.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
            return kit.Settle(kit.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
        }
        foreach (var (name, seed) in new[] {
            ("bishop/bishop-leadership/black-widow-villain/standard/a.i.m._abduction+a.i.m._science", 80u),
            ("iron-man/iron-man-aggression-core/thunderbolts/expert/gravitational_pull+hard_sound", 43u) })
            Test($"R8.4 depleted scheme {name} seed {seed}", () =>
            {
                var result = new Fuzzer(engine).Play(Kit.FromName(catalog, name)!, seed, new Fuzzer.Coverage());
                Report(result.Passed, $"{result.Failure}");
            });
        Test("R8.0 two-seat fixture survives restore", () =>
        {
            var s = Pair("hawkeye", "spider-man", "rhino", 5);
            var checkpoint = engine.Checkpoint(s);
            Report(engine.Checkpoint(engine.Restore(checkpoint)) == checkpoint, "Fixture round trip");
        });
        Test("R8.1 setup round trips preserve edition and module order", () =>
        {
            foreach (var scenario in new[] { "hood", "wrecking-crew", "crossbones", "rhino" })
            {
                var setup = kit.Setup("nick-fury", scenario);
                var name = Kit.Name(setup);
                Report(Kit.FromName(catalog, name) is {} parsed && Kit.Name(parsed) == name, name);
            }
            Report(Kit.FromName(catalog, "bad/name") == null, "Invalid name accepted");
        });
        Test("R8.1 small slice agrees with ordered exhaustive selection", () =>
        {
            SupportedIdentity[] heroes = [new("a",["one","two"]),new("b",["three"])];
            SupportedScenario[] scenarios = [new("empty",["standard"]),new("zero",["standard"]),
                new("pair",["standard","expert"]),new("single",["standard"])];
            var choices = new Dictionary<string,IReadOnlyList<List<string>>> {
                ["empty"]=[], ["zero"]=[[]], ["pair"]=[["y","x"],["x","z"],["y","z"],["w","x"]], ["single"]=[["q"],["r"]] };
            var all = (from h in heroes from deck in h.Decks from sc in scenarios from diff in sc.Difficulties
                       from set in choices[sc.Scenario] select new GameSetup(h.Identity,deck,sc.Scenario,diff,set)).ToList();
            var kept = all.Where(x=>!x.Modules.SequenceEqual(new[]{"y","z"})).ToList();
            var exhaustive = Kit.OneRoundSlice(heroes,scenarios,choices,all);
            Report(exhaustive.Select(Kit.Name).SequenceEqual(kept.Select(Kit.Name)), "Exhaustive branch");
            var defaults = all.DistinctBy(x=>(x.Deck,x.Scenario,x.Difficulty));
            var rotation = kept.GroupBy(x=>(x.Scenario,x.Difficulty,string.Join("+",x.Modules)))
                .Select((group,index)=>group.ElementAt(index%3));
            var expected = defaults.Concat(rotation).Select(Kit.Name).Distinct().ToList();
            var actual = Kit.OneRoundSlice(heroes,scenarios,choices,null).Select(Kit.Name).ToList();
            Report(expected.SequenceEqual(actual),"Default order and rotation");
        });
        Test("R8.2 ranged attack classification", () =>
        {
            // RR v1.8 Ranged. Vibration Resistance reduces damage from each attack by one.
            foreach (var code in new[] { "41030", "50037" })
            foreach (var resistant in new[] { false, true })
            {
                var s = kit.Start(Setup(code == "41030" ? "psylocke" : "nick-fury", "rhino"), 11, hero: true);
                kit.ClearHand(s);
                if (resistant)
                {
                    var resistance = kit.Put(s, "14027", Zone.Attachments);
                    s.Cards[resistance].AttachedTo = s.Villain.CardId;
                }
                var id = kit.Put(s, code, Zone.Hand);
                var pay = kit.Put(s, "01088", Zone.Hand);
                var health = s.Villain.Health;
                s = kit.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id));
                s = kit.Settle(kit.Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, s.Villain.CardId, CardIds: [pay])));
                var damage = health - s.Villain.Health;
                var attacks = s.TurnUses.GetValueOrDefault("player-attacks");
                Report(damage == (resistant ? 3 : 4) && attacks == 1,
                    $"{catalog.Definitions[code].Name}, resistance={resistant}, damage={damage}, attacks recorded={attacks}");
            }
        });
        Test("R8.2 typed and legacy decisions preserve piercing, ranged and retaliation", () =>
        {
            foreach(var legacy in new[]{true,false})
            foreach(var ranged in new[]{true,false})
            foreach(var piercing in new[]{true,false})
            {
                var s=kit.Start(Setup("spider-man","rhino"),11,true);
                kit.ClearHand(s);
                var enemy=kit.Put(s,"01184",Zone.Minions);
                s.Cards[enemy].Status.Tough=1;
                var hp=s.Player.Health;
                var id=s.Player.IdentityId;
                var label="attack"+(piercing?"-piercing":"")+(ranged?"-ranged":"");
                Effect hit = new(EffectKind.Damage,id,enemy,2,Detail:legacy?label:null)
                    { Damage=legacy?null:new(DamageOrigin.Ability,ranged,piercing) };
                s.Decision=new("pending",s.Player.Id,id,"Attack",TimingWindow.Response,EffectKind.Target,
                    [new("pending:0","Attack","hit",[hit])]);
                var direct=kit.Settle(kit.Choose(s,"hit"));
                var restored=kit.Settle(kit.Choose(engine.Restore(engine.Checkpoint(s)),"hit"));
                Report(engine.Checkpoint(direct)==engine.Checkpoint(restored),"Restored resolution diverged");
                Report(restored.Cards[enemy].Damage==(piercing?2:0) && restored.Cards[enemy].Status.Tough==0 &&
                    hp-restored.Player.Health==(ranged?0:2) && restored.TurnUses[GameEngine.PlayerAttacks]==1,label);
                foreach(var invalid in new[]{hit with {Damage=new(DamageOrigin.Other,Piercing:true)},
                    hit with {Damage=null,Detail="attack-misspelled"}})
                {
                    var copy=engine.Restore(engine.Checkpoint(s));
                    copy.Decision!.Options[0]=copy.Decision.Options[0] with {Effects=[invalid]};
                    kit.Reject(copy,new(CommandKind.Choose,copy.Player.Id,DecisionId:"pending",ChoiceId:"pending:0"));
                }
            }
        });
        Test("R8.2 one attack for repeated Flurry hits", () =>
        {
            var s = kit.Start(Setup("psylocke","rhino"),11,true);
            var knife = s.Zones[Zone.Upgrades].First(u => s.Cards[u].DefinitionId == "41002a");
            var card = kit.Put(s,"41004",Zone.Hand);
            var pay = kit.Put(s,"41021",Zone.Hand);
            var hp = s.Villain.Health;
            s = kit.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s = kit.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,s.Villain.CardId,CardIds:[pay],ResourceAbilityIds:[knife]));
            s = kit.Settle(kit.Choose(engine.Restore(engine.Checkpoint(s)),"flip"));
            Report(hp - s.Villain.Health == 4 && s.TurnUses[GameEngine.PlayerAttacks] == 1, "Two hits, one attack");
        });
        Test("R8.2 Flurry preserves defeat and excess per enemy through a saved target choice", () =>
        {
            var s=kit.Start(Setup("psylocke","rhino"),11,true);
            kit.ClearHand(s);
            s.MainScheme.Threat=3;
            s.Player.Health-=2;
            var first=kit.Put(s,"01103",Zone.Minions);
            var second=kit.Put(s,"01110",Zone.Minions);
            s.Cards[first].Damage=engine.HitPoints(s,first)-1;
            s.Cards[second].Damage=engine.HitPoints(s,second)-2;
            var knife=s.Zones[Zone.Upgrades].First(u=>s.Cards[u].DefinitionId=="41002a");
            var card=kit.Put(s,"41004",Zone.Hand);
            var pay=kit.Put(s,"41021",Zone.Hand);
            var chase=kit.Put(s,"01052",Zone.Hand);
            var triumph=kit.Put(s,"12030",Zone.Hand);
            s=kit.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s=kit.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,first,CardIds:[pay],ResourceAbilityIds:[knife]));
            s=kit.Choose(s,"flip");
            Report(!s.Zones[Zone.Minions].Contains(first),"First hit defeated the wounded minion");
            s=kit.Choose(engine.Restore(engine.Checkpoint(s)),s.Villain.CardId);
            s=kit.Choose(s,second);
            Report(s.Window is {Defeated:true,Amount:1} && s.Window.TargetId==first,"First defeat dealt one excess");
            var options=engine.WindowOptions(s);
            Report(options.Any(o=>o.CardId==chase) && options.Any(o=>o.CardId==triumph),"Both defeat responses offered");
            var hp=s.Player.Health;
            s=kit.Apply(s,new(CommandKind.Interrupt,s.Player.Id,triumph,DecisionId:s.Window!.Id));
            Report(s.Player.Health==hp+1,"Moment of Triumph healed the excess");
            if(s.Window?.TargetId==first) s=kit.Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window.Id));
            Report(s.Window is {Defeated:true,Amount:0} && s.Window.TargetId==second &&
                engine.WindowOptions(s).Any(o=>o.CardId==chase),"Only the second minion was defeated exactly");
            Report(s.TurnUses[GameEngine.PlayerAttacks]==1,"One attack across both defeats");
        });
        Test("R8.3 optional response control", () =>
        {
            // RR v1.8 First Player and Response. Extend LC-86 by giving each seat a ready copy.
            foreach (var both in new[] { false, true })
            {
                var s = kit.Settle(kit.EndTurn(Pair("hawkeye", "spider-man", "rhino", 5)));
                s = kit.Settle(kit.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
                foreach (int p in new[] { 0, 1 }) Operations.AsPlayer(s, p, () =>
                {
                    kit.ClearHand(s);
                    if (p == 1 && !both) return;
                    var id = Operations.NextId(s);
                    s.Cards[id] = new(id, "04047", s.Player.Id, Zone.Upgrades);
                    s.Zones[Zone.Upgrades].Add(id);
                });
                var scheme = kit.Put(s, "01107", Zone.SideSchemes);
                s.Cards[scheme].Counters["threat"] = 1;
                s = kit.Apply(s, new(CommandKind.Thwart, s.Player.Id, TargetId: scheme));
                s = engine.Restore(engine.Checkpoint(s));
                var seat = s.Players.FindIndex(p => p.Id == s.Decision?.OwnerId) + 1;
                var labels = string.Join(", ", s.Decision!.Options.Select(o => o.Label));
                if (both)
                {
                    kit.Reject(s, new(CommandKind.Choose,s.Players[1].Id,DecisionId:s.Decision.Id,ChoiceId:s.Decision.Options[0].Id));
                    foreach (var first in new[]{"draw","pass"})
                    foreach (var second in new[]{"draw","pass"})
                    {
                        var after = kit.Choose(s,first);
                        Report(after.CurrentPlayer == 1, "Seat two next");
                        after = kit.Choose(engine.Restore(engine.Checkpoint(after)),second);
                        // A response opens another opportunity for a player who passed.
                        if (first == "pass" && second == "draw") after = kit.Choose(after,"pass");
                        Report(after.Decision == null && after.CurrentPlayer == 1 && after.Perspectives == null, "Return to seat two");
                        for (var p=0; p<2; p++)
                        {
                            var used = (p==0 ? first : second) == "draw";
                            Report(after.ZonesOf(p)[Zone.Hand].Count == (used ? 1 : 0) &&
                                after.Cards[after.ZonesOf(p)[Zone.Upgrades].Single()].Ready != used, "Controller cost and draw");
                        }
                    }
                }
                var passed = kit.Choose(s, "pass");
                var next = passed.Players.FindIndex(p => p.Id == passed.Decision?.OwnerId) + 1;
                Report(seat == 1 && next == (both ? 2 : 0),
                    $"Skilled Investigator, copies={(both ? 2 : 1)}, asked seat {seat} [{labels}], next seat after pass={next} (0 means no decision)");
            }
        });
        Test("R8.3 first player order, spent costs and unavailable seats", () =>
        {
            var starter = Setup("hawkeye","rhino");
            var seats = new[]{"captain-marvel","spider-man","iron-man"}.Select(hero =>
                new SeatSetup(hero,Setup(hero,"rhino").Deck)).ToList();
            var game = engine.Create("rotation",5,setup:starter with {Seats=seats});
            for(int i=0;i<4;i++) game=kit.Apply(game,new(CommandKind.Mulligan,game.Player.Id,CardIds:[]));
            var sources=new List<string>();
            for(int i=0;i<4;i++)
            {
                if(i>0) game=kit.Settle(kit.EndTurn(game));
                game=kit.Settle(kit.Apply(game,new(CommandKind.ChangeForm,game.Player.Id)));
                kit.ClearHand(game);
                var id=Operations.NextId(game);
                game.Cards[id]=new(id,"04047",game.Player.Id,Zone.Upgrades);
                game.Zones[Zone.Upgrades].Add(id);
                sources.Add(id);
            }
            game.FirstPlayer=2;
            var scheme=kit.Put(game,"01107",Zone.SideSchemes);
            game.Cards[scheme].Counters["threat"]=1;
            var start=engine.Checkpoint(game);
            foreach(var mode in new[]{"normal","spent","eliminated","area","peril"})
            {
                var s=engine.Restore(start);
                if(mode=="eliminated") s.Players[0].Eliminated=true;
                if(mode=="area") s.Players[0].Area=1;
                if(mode=="peril") kit.Put(s,"16146",Zone.Resolving);
                s=kit.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:scheme));
                if(mode=="spent") s.Cards[sources[0]].Ready=false;
                int[] expected=mode switch { "normal"=>[2,3,0,1],"peril"=>[3],_=>[2,3,1] };
                foreach(int seat in expected)
                {
                    Report(s.CurrentPlayer==seat && s.Decision?.SourceId==sources[seat],$"{mode}: expected {seat}, got {s.CurrentPlayer}");
                    s=kit.Choose(engine.Restore(engine.Checkpoint(s)),"pass");
                }
                Report(s.Decision==null && s.CurrentPlayer==3 && s.Perspectives==null,mode);
            }
        });
        Test("R8.3 legacy combined response invalidates old choices", () =>
        {
            var s=kit.Settle(kit.EndTurn(Pair("hawkeye","spider-man","rhino",5)));
            s=kit.Settle(kit.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            TriggerOffer Offer(int seat)
            {
                var id=Operations.NextId(s);
                s.Cards[id]=new(id,"04047",s.Players[seat].Id,Zone.Upgrades);
                s.ZonesOf(seat)[Zone.Upgrades].Add(id);
                List<Effect> effects=[new(EffectKind.Chosen,id)];
                if(seat==0) effects=[new(EffectKind.SetPlayer,id,Amount:0,Detail:"perspective"),..effects,
                    new(EffectKind.SetPlayer,id,Detail:"perspective-end")];
                return new(id,"Draw?", "draw","Draw 1 card",effects);
            }
            var a=Offer(1);
            var b=Offer(0);
            DecisionOption Option(TriggerOffer chosen,TriggerOffer other,string index) =>
                new("old:"+index,chosen.Label,index,[..chosen.Effects,new(EffectKind.OfferTriggers,chosen.SourceId,Offers:[other])]);
            s.Decision=new("old",s.Player.Id,a.SourceId,"Choose a response to resolve, or pass the remaining responses.",
                TimingWindow.Resolution,EffectKind.Target,[Option(a,b,"0"),Option(b,a,"1"),new("old:2","Pass","pass",[])],true);
            s=engine.Restore(engine.Checkpoint(s));
            Report(s.CurrentPlayer==0 && s.Decision is {Options.Count:2} && s.Decision.Id!="old","Converted question");
            kit.Reject(s,new(CommandKind.Choose,s.Player.Id,DecisionId:"old",ChoiceId:"old:0"));
            s=kit.Choose(s,"pass");
            Report(s.CurrentPlayer==1 && s.Decision?.SourceId==a.SourceId,"Other seat still eligible");
        });
        Test("R8.3 Spider-Sense keeps its interrupt presentation after the forced Morlock choice", () =>
        {
            var s=engine.CreateSandbox("routed",new("routed","Rout a Marauder","",
                new("spider-man","morlock-siege"),MainSchemeStage:2,VillainDamage:12,Hand:[]));
            s=kit.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId));
            Report(s.Decision?.Options.Count==2,"Choose a Morlock before the interrupt");
            var target=s.Decision!.Options[1].Value;
            s=kit.Choose(engine.Restore(engine.Checkpoint(s)),target);
            Report(s.Decision?.Offered is not null && s.Decision.SourceId==s.Player.IdentityId,"Interrupt presentation lost");
            s=kit.Choose(s,"pass");
            Report(s.Activation?.AwaitingDefender==true,"Defense follows Spider-Sense");
        });
        Test("R8.4 attachment departure", () =>
        {
            // RR v1.8 Attach To. The same upgrade must leave play whichever seat defeats Wrecker.
            foreach (var ownerAttacks in new[] { true, false })
            {
                var s = ownerAttacks ? Pair("spider-man", "captain-marvel", "wrecking-crew", 7)
                                     : Pair("captain-marvel", "spider-man", "wrecking-crew", 7);
                var web = kit.Put(s, "01009", Zone.Upgrades);
                var enemy = s.Villain.CardId;
                s.Cards[web].AttachedTo = enemy;
                s.Villain.Health = 1;
                var command = new Command(CommandKind.Attack, s.Player.Id, TargetId:enemy);
                var session = new SessionCoordinator(engine,s);
                var first = session.ExecuteAsync(command).GetAwaiter().GetResult();
                Report(first.Accepted,"Accepted attack");
                var undo = session.UndoAsync(s.Player.Id).GetAwaiter().GetResult();
                Report(undo.Accepted && undo.State.Cards[web].AttachedTo==enemy &&
                    undo.State.Cards[web].Zone==Zone.Upgrades && undo.State.Villain.Health==1,"Undo restored the host");
                s = kit.Settle(kit.Apply(undo.State, command));
                Report(s.Players.SelectMany((_,seat)=>s.ZonesOf(seat)[Zone.PlayerDiscard]).Count(id=>id==web)==1
                    && s.Cards[web].AttachedTo==null,"Single discard without a stale link");
                Report(s.Cards[web].Zone == Zone.PlayerDiscard, "Upgrade must leave before restore");
                var events = s.Events.Count;
                Operations.Move(s,web,Zone.Upgrades);
                s.Cards[web].AttachedTo = enemy;
                s = engine.Restore(engine.Checkpoint(s));
                Report(s.Events.Count == events, "Old saves must not replay triggers");
                Report(s.Cards[enemy].Zone == Zone.Removed && s.ZonesOf(ownerAttacks ? 0 : 1)[Zone.PlayerDiscard].Contains(web)
                    && s.Cards[web].AttachedTo == null,
                    $"Webbed Up, owner attacks={ownerAttacks}, host={s.Cards[enemy].Zone}, web={s.Cards[web].Zone}, attached={s.Cards[web].AttachedTo != null}");
            }
        });
    }
}
