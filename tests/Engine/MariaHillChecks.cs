using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MariaHillChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C21.2 " + name, () => { body(); return Task.CompletedTask; }));

        Test("Hill starter and all-or-nothing off-aspect titles", () =>
        {
            var catalog = e.Catalog;
            var starter = DeckRules.Signature(catalog,"maria-hill");
            foreach (var n in Enumerable.Range(12,17))
                starter[$"50{n:000}"] = n is 14 or 15 or 16 or 28 ? 3 : 1;
            Kit.Check(starter.OrderBy(c=>c.Key).SequenceEqual(catalog.Decks["maria-hill-leadership"].Cards.OrderBy(c=>c.Key)),"Printed starter");
            DeckCheck CheckDeck(string? aspect) => DeckRules.Validate(catalog,"maria-hill",aspect,starter);
            var result = CheckDeck(null);
            Kit.Check(result.IsValid && result.Aspect == "leadership" && result.Count == 40,string.Join(", ",result.Errors));
            var import = DeckImport.Parse(catalog,System.Text.Json.JsonSerializer.Serialize(new {hero_code="50001a",slots=starter}));
            Kit.Check(import.IsValid,string.Join(", ",import.AllErrors));
            var engine = e;
            var kit = new Kit(engine);
            var setup = GameSetup.Default with {Identity="maria-hill",Deck="maria-hill-leadership",
                DeckList=new("Maria Hill","leadership",starter)};
            var game = kit.Start(setup,11,hero:true);
            Kit.Check(engine.Definition(game,game.Player.IdentityId).Id == "50001a","Hero face");
            var ally = kit.Put(game,"50002",Zone.Allies);
            var spies = kit.Put(game,"50024",Zone.Hand);
            var support = kit.Put(game,"50008",Zone.Supports);
            var paid = Enumerable.Range(0,engine.Cost(game,spies)).Select(_ => kit.Put(game,"46003",Zone.Hand)).ToList();
            game = kit.Apply(game,new(CommandKind.InitiatePlay,game.Player.Id,spies));
            if (game.Payment != null) game = kit.Apply(game,new(CommandKind.PlayCard,game.Player.Id,spies,CardIds:paid));
            for (int i=0;i<3;i++) game = kit.Choose(engine.Restore(engine.Checkpoint(game)),support);
            Kit.Check(game.Cards[support].Counters["staff"] == 3,"Team-Up counters");
            var other = kit.Put(game,"01084",Zone.Hand);
            Kit.Check(!engine.CanPlay(game,other,out _,true),"Nick Fury already in play");
            foreach (var code in new[]{"01067","01084"})
            {
                starter[code] = 1;
                Kit.Check(CheckDeck("leadership").Errors.Any(x => x.Contains("unique") || x.Contains("matches the identity")),"Uniqueness "+code);
                starter.Remove(code);
            }
            foreach (var count in Enumerable.Range(0,4))
            {
                var deck = starter.Where(c => !new[]{"50018","50019","50020"}.Skip(count).Contains(c.Key)).ToDictionary();
                var check = DeckRules.Validate(catalog,"maria-hill","leadership",deck);
                Kit.Check(check.Errors.Any(x => x.Contains("exactly 3 distinct")) == (count is 1 or 2),"Title count "+count);
            }
            starter["01052"] = 1;
            Kit.Check(!CheckDeck("leadership").IsValid,"Non-SHIELD off-aspect card");
            starter.Remove("01052");
            foreach (var code in new[]{"50012","50013","50014","50015"}) starter.Remove(code);
            Kit.Check(CheckDeck("aggression").Errors.Any(x => x.Contains("exactly 3 distinct")),"Four titles");
            starter.Remove("50017");
            starter["50016"] = 2;
            Kit.Check(CheckDeck("aggression").Errors.Any(x => x.Contains("maximum 3")),"Incomplete Command Team");
        });

        Test("Hill searches and grants traits only as hero", () =>
        {
            var s = k.Start();
            var id = s.Player.IdentityId;
            s.Cards[id] = s.Cards[id] with {DefinitionId="50001b"};
            var ally = k.Put(s,"01002",Zone.Allies);
            var card = k.Put(s,"50009",Zone.PlayerDeck);
            Kit.Check(!e.HasTrait(s,ally,"S.H.I.E.L.D"),"Alter ego");
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
            s = k.Choose(e.Restore(e.Checkpoint(s)),card);
            Kit.Check(!s.Cards[id].Ready && s.Cards[card].Zone == Zone.Hand,"Search");
            s.Cards[id] = s.Cards[id] with {DefinitionId="50001a"};
            s.Player.Form = Form.Hero;
            Kit.Check(e.HasTrait(s,ally,"S.H.I.E.L.D"),"Hero");
        });

        GameState Play(GameState s, string code)
        {
            var card = k.Put(s,code,Zone.Hand);
            var paid = Enumerable.Range(0,e.Cost(s,card)).Select(_ => k.Put(s,"46003",Zone.Hand)).ToList();
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            return s.Payment == null ? s : k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:paid));
        }

        Test("Bulletin repeats a target after restore", () =>
        {
            var s = k.Start(hero:true);
            k.Put(s,"50008",Zone.Supports);
            k.Put(s,"50009",Zone.Supports);
            var hp = s.Villain.Health;
            s = Play(s,"50003");
            s = k.Choose(s,s.Villain.CardId);
            s = k.Choose(e.Restore(e.Checkpoint(s)),s.Villain.CardId);
            Kit.Check(s.Villain.Health == hp-2,"Two damage");
        });

        Test("Bulletin splits damage and threat removal", () =>
        {
            var s = k.Start(hero:true);
            k.Put(s,"50008",Zone.Supports);
            k.Put(s,"50009",Zone.Supports);
            s.MainScheme.Threat = 2;
            var hp = s.Villain.Health;
            s = Play(s,"50003");
            s = k.Choose(s,s.MainScheme.CardId);
            s = k.Choose(e.Restore(e.Checkpoint(s)),s.Villain.CardId);
            Kit.Check(s.Villain.Health == hp-1 && s.MainScheme.Threat == 1,"Separate targets");
        });

        GameState Launch(GameState s, string code)
        {
            var vehicle = k.Put(s,code,Zone.Supports);
            e.PlaceCounters(s,s.Player.IdentityId,vehicle,1);
            return k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,vehicle));
        }

        Test("Circe puts an ally into play", () =>
        {
            var s = k.Start(hero:true);
            var ally = k.Put(s,"50002",Zone.Hand);
            s = Launch(s,"50017");
            s = k.Choose(e.Restore(e.Checkpoint(s)),ally);
            Kit.Check(s.Cards[ally].Zone == Zone.Allies,"Deployed");
        });

        Test("Bellerophon strips tough before damage", () =>
        {
            var s = k.Start(hero:true);
            var hp = s.Villain.Health;
            s.Villain.Status.Tough = 1;
            s = Launch(s,"50018");
            Kit.Check(s.Villain.Health == hp-3 && s.Villain.Status.Tough == 0,"Missiles");
        });

        Test("Douglass removes threat", () =>
        {
            var s = k.Start(hero:true);
            s.MainScheme.Threat = 3;
            s = Launch(s,"50019");
            Kit.Check(s.MainScheme.Threat == 1,"Operations");
        });

        Test("Pericles gives two status cards", () =>
        {
            var s = k.Start(hero:true);
            var ally = k.Put(s,"50002",Zone.Allies);
            s = Launch(s,"50020");
            s = k.Choose(s,s.Villain.CardId+":stunned");
            s = k.Choose(e.Restore(e.Checkpoint(s)),ally+":tough");
            Kit.Check(s.Villain.Status.Stunned == 1 && s.Cards[ally].Status.Tough == 1,"Supply");
        });

        Test("Iliad spends its final mission", () =>
        {
            var s = k.Start(hero:true);
            var hp = s.Villain.Health;
            s = Launch(s,"50009");
            s = k.Choose(s,s.Villain.CardId);
            Kit.Check(s.Villain.Health == hp-5 && s.Cards[k.Find(s,"50009")].Zone == Zone.PlayerDiscard,"Mission");
        });

        GameState Resolve(GameState s, Effect effect)
        {
            s.Queue.Insert(0,effect);
            s.Acknowledgment = new(NextId(s),"Test","Resolve",[]);
            return k.Settle(k.Ack(e.Restore(e.Checkpoint(s))));
        }

        Test("Controlled Innocents replaces player cards and penalizes defeat", () =>
        {
            var s = k.Start(hero:true);
            var environment = k.Put(s,"50032",Zone.SetAside);
            var scheme = k.Put(s,"50031",Zone.Resolving);
            s = Resolve(s,new(EffectKind.RevealCard,scheme));
            Kit.Check(s.Cards[environment].Zone == Zone.Environments,"Found environment");
            var minion = s.Zones[Zone.PlayerDeck][0];
            var staff = k.Put(s,"50008",Zone.Supports);
            e.PlaceCounters(s,s.Player.IdentityId,staff,1);
            var discs = k.Put(s,"50033",Zone.Resolving);
            s = Resolve(s,new(EffectKind.WhenRevealed,discs));
            Kit.Check(s.Cards[staff].Zone == Zone.PlayerDiscard && e.HasTrait(s,minion,"Controlled"),"Lost staff and gained minion");
            var threat = s.MainScheme.Threat;
            s = Resolve(s,new(EffectKind.Damage,s.Player.IdentityId,minion,1,Detail:"damage"));
            Kit.Check(s.Cards[minion].Zone == Zone.PlayerDiscard && s.MainScheme.Threat == threat+1,"Controlled defeat");
        });

        Test("Grant Ward cannot defend and leaves after unpaid treachery", () =>
        {
            var s = k.Start(hero:true);
            k.ClearHand(s);
            var ward = k.Put(s,"50022",Zone.Allies);
            Kit.Check(!e.Defenders(s).Contains(ward),"Cannot defend");
            var treachery = k.Put(s,"01190",Zone.Resolving);
            var hp = s.Player.Health;
            s = Resolve(s,new(EffectKind.FinishReveal,treachery));
            Kit.Check(s.Cards[ward].Zone == Zone.Removed && s.Player.Health < hp,"Unpaid response");
        });

        GameState TwoPlayers()
        {
            var s = k.Start(GameSetup.Default with { Seats = [new SeatSetup("she-hulk","she-hulk-aggression-core")] });
            return k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
        }

        Test("Slingshot checks the receiving player's ally limit", () =>
        {
            var s = TwoPlayers();
            AsPlayer(s,1,() => {
                foreach (var code in new[]{"50022","50023","50036"}) k.Put(s,code,Zone.Allies);
            });
            var ally = k.Put(s,"50013",Zone.Hand);
            var energy = k.Put(s,"01088",Zone.Hand);
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,ally));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:[energy]));
            s = k.Choose(s,"player:2");
            Kit.Check(s.CurrentPlayer == 1 && s.Decision?.Options.Count == 4,"Recipient must discard one of four allies");
            s = k.Choose(e.Restore(e.Checkpoint(s)),ally);
            Kit.Check(s.ZonesOf(1)[Zone.Allies].Count == 3 && s.CurrentPlayer == 0,"Recipient limit and perspective restored");
        });

        Test("Intelligence can swap the next player's deal before it happens", () =>
        {
            var s = TwoPlayers();
            k.Put(s,"50051",Zone.Upgrades);
            var first = s.Zones[Zone.EncounterDeck][0];
            var second = s.Zones[Zone.EncounterDeck][1];
            s.Queue.Insert(0,new(EffectKind.DealEncounters,s.Villain.CardId));
            s.Acknowledgment = new(NextId(s),"Test","Deal",[]);
            s = k.Ack(s);
            Kit.Check(s.Decision != null && s.Zones[Zone.DealtEncounter].Count == 1,"Pause after first deal");
            s = k.Choose(s,"look");
            s = k.Choose(s,first);
            s = k.Choose(s,second);
            s = k.Choose(e.Restore(e.Checkpoint(s)),"done");
            Kit.Check(s.Cards[first].AssignedTo == s.Players[1].Id && s.Cards[second].AssignedTo == s.Players[0].Id,"Swapped card dealt next");
        });

        Test("Intelligence responds to Maze of Mirrors dealing from the player deck", () =>
        {
            var s = k.Start(k.Setup(scenario:"mysterio"));
            k.Put(s,"50051",Zone.Upgrades);
            var card = k.Top(s,Zone.PlayerDeck,"01186");
            s.Queue.Insert(0,new(EffectKind.Draw,s.Player.IdentityId,Amount:1));
            s.Acknowledgment = new(NextId(s),"Test","Draw",[]);
            s = k.Ack(s);
            Kit.Check(s.Cards[card].Zone == Zone.DealtEncounter && s.Decision?.Options.Any(o=>o.Value=="look")==true,"Offer Intelligence");
        });

        Test("Slingshot enters from hand and returns at phase end", () =>
        {
            var s = k.Start(hero:true);
            var ally = k.Put(s,"50013",Zone.Hand);
            var energy = k.Put(s,"01088",Zone.Hand);
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,ally));
            s = k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:[energy]));
            Kit.Check(s.Cards[ally].Zone == Zone.Allies,"Entered play");
            s = k.EndTurn(s);
            while (s.Acknowledgment != null && s.Cards[ally].Zone == Zone.Allies) s = k.Ack(s);
            Kit.Check(s.Cards[ally].Zone == Zone.Hand,"Returned to hand");
        });

        foreach (var encounter in new[]{"11021","40158"})
            Test("Front Organization protects an upgrade from "+encounter, () =>
            {
                var s=k.Start(hero:true);
                var front=k.Put(s,"50028",Zone.Supports);
                var upgrade=k.Put(s,"01093",Zone.Upgrades);
                var cause=k.Put(s,encounter,Zone.EncounterDeck);
                var extra=k.Top(s,Zone.EncounterDeck,"01102");
                s=k.Settle(e.RevealEncounter(s,cause),game=>game.Decision!.Options.FirstOrDefault(o=>o.Value=="replace")?.Value);
                Kit.Check(s.Cards[front].Zone==Zone.PlayerDiscard && s.Cards[upgrade].Zone==Zone.Upgrades,"Protected upgrade");
                if(encounter=="40158") Kit.Check(s.EncounterReveals.Contains(extra),"Surge after replacement");
            });

        foreach (var replace in new[]{true,false})
            Test("Front Organization replacement "+replace, () =>
            {
                var s = k.Start(hero:true);
                var front = k.Put(s,"50028",Zone.Supports);
                var staff = k.Put(s,"50008",Zone.Supports);
                var cause = k.Put(s,"01188",Zone.Resolving);
                s.Queue.Insert(0,new(EffectKind.Discard,cause,staff));
                s.Acknowledgment = new(NextId(s),"Test","Discard",[]);
                s = k.Choose(k.Ack(s),replace ? "replace" : "pass");
                Kit.Check(s.Cards[replace ? front : staff].Zone == Zone.PlayerDiscard &&
                    s.Cards[replace ? staff : front].Zone == Zone.Supports,"Discard exactly one");
            });

        Test("Special Funding adds a staff counter after entry", () =>
        {
            var s = k.Start(hero:true);
            var staff = k.Put(s,"50008",Zone.Hand);
            var funding = k.Put(s,"50007",Zone.Hand);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,staff));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,staff,CardIds:[funding]));
            s = k.Settle(s,t => t.Decision!.Options.First(o => o.Value != "pass").Value);
            Kit.Check(s.Cards[staff].Counters["staff"] == 4,"Fourth counter");
        });

        Test("Organizational Support defers exhaustion until payment", () =>
        {
            var s = k.Start(hero:true);
            var hero = s.Player.IdentityId;
            s.Cards[hero] = s.Cards[hero] with {DefinitionId="50001a"};
            var ally = k.Put(s,"50002",Zone.Allies);
            var staff = k.Put(s,"50008",Zone.Supports);
            var resource = k.Put(s,"50014",Zone.Hand);
            var card = k.Put(s,"50016",Zone.Hand);
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,resource));
            s = k.Choose(s,ally);
            s = k.Choose(s,"done");
            Kit.Check(s.Cards[ally].Ready && e.ResourceValue(s,resource,card) == 2,"Selected resource");
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s = k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,card,CardIds:[resource]));
            Kit.Check(!s.Cards[ally].Ready && s.Cards[staff].Ready && s.Cards[card].Zone == Zone.Supports,"Exhaust only selected ally");
        });

        Test("Support Staff requires a SHIELD identity", () =>
        {
            var s = k.Start(hero:true);
            var staff = k.Put(s,"50008",Zone.Supports);
            e.PlaceCounters(s,s.Player.IdentityId,staff,1);
            Kit.Check(!e.ResourceAbilities(s).Any(x => x.Id == staff),"Ordinary identity");
            s.Cards[s.Player.IdentityId] = s.Cards[s.Player.IdentityId] with {DefinitionId="50001a"};
            Kit.Check(e.ResourceAbilities(s).Contains((staff,"Wild")),"SHIELD identity");
            var card = k.Put(s,"50005",Zone.Hand);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,ResourceAbilityIds:[staff]));
            Kit.Check(s.Cards[staff].Zone == Zone.PlayerDiscard,"Last staff spent");
        });

        Test("Hard Call discards and damages all enemies", () =>
        {
            var s = k.Start(hero:true);
            var support = k.Put(s,"50008",Zone.Supports);
            var minion = k.Put(s,"01129",Zone.Minions);
            var hp = s.Villain.Health;
            s = Play(s,"50006");
            s = k.Choose(s,support);
            Kit.Check(s.Cards[support].Zone == Zone.PlayerDiscard && s.Villain.Health == hp-1 && s.Cards[minion].Damage == 1,"Area damage");
        });

        foreach (var code in new[]{"50004","50005"})
            Test(code+" limits combined printed cost", () =>
            {
                var s = k.Start(hero:true);
                var a = k.Put(s,"50009",Zone.Supports);
                var b = k.Put(s,"50008",Zone.Supports);
                Exhaust(s,a);
                Exhaust(s,b);
                s = Play(s,code);
                s = k.Choose(e.Restore(e.Checkpoint(s)),a);
                Kit.Check(code == "50004" ? s.Cards[a].Ready && !s.Cards[b].Ready :
                    s.Cards[a].Counters["mission"] == 1 && s.Cards[b].Counters.Count == 0,"Six cost limit");
            });
    }
}
