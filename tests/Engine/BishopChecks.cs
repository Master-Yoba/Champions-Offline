using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class BishopChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C19.2 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(bool hero = true, string scenario = "rhino")
        {
            var s = k.Start(e.Catalog.FirstSetup((h,_) => h == "bishop",scenario)!,11,hero);
            k.ClearHand(s);
            return s;
        }
        GameState Use(GameState s,string id) => k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Play(GameState s,string code,string? target,params string[] cost)
        {
            var card = k.Put(s,code,Zone.Hand);
            var paid = cost.Select(c => k.Put(s,c,Zone.Hand)).ToList();
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card,target));
            return s.Payment == null ? s : k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,target,CardIds:paid));
        }
        GameState Resolve(GameState s) => k.Settle(e.Restore(e.Checkpoint(s)),x => x.Decision!.Options[0].Value);
        foreach (var scenario in new[]{"rhino","sandman"})
            Test("Energy Absorption filters attack damage against " + scenario, () =>
            {
                var s = Start(scenario:scenario);
                var hp = s.Player.Health;
                var eventCard = k.Top(s,Zone.PlayerDeck,"45007");
                var resource = k.Top(s,Zone.PlayerDeck,"45010");
                var before = s.Zones[Zone.PlayerDeck].Count;
                s = Resolve(e.ActivateEnemy(s,s.Villain.CardId,true));
                Kit.Check(hp > s.Player.Health && s.Cards[resource].Zone == Zone.Hand && s.Cards[eventCard].Zone == Zone.PlayerDiscard,"resource filtering");
                Kit.Check(before - s.Zones[Zone.PlayerDeck].Count == hp - s.Player.Health,"discarded actual damage");
            });
        Test("Tough prevents Energy Absorption", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 1;
            var top = k.Top(s,Zone.PlayerDeck,"45010");
            s = Resolve(e.ActivateEnemy(s,s.Villain.CardId,true));
            Kit.Check(s.Zones[Zone.PlayerDeck][0] == top && s.Player.Status.Tough == 0,"no damage");
        });
        Test("Lucas recovers a Temporal card", () =>
        {
            var s = Start();
            var card = k.Put(s,"45004",Zone.PlayerDiscard);
            s.TurnUses.Clear();
            s = Resolve(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            Kit.Check(s.Cards[card].Zone == Zone.Hand,"Temporal");
        });
        Test("Rifle counts resource cards once and opens Directed Force", () =>
        {
            var s = Start();
            var rifle = k.Put(s,"45004",Zone.Upgrades);
            k.Put(s,"45022",Zone.Hand);
            k.Put(s,"45010",Zone.Hand);
            var force = k.Put(s,"41019",Zone.Hand);
            var before = s.Villain.Health;
            s = Use(s,rifle);
            Kit.Check(s.Window?.Kind == WindowKind.AbilityAttack && e.InterruptOptions(s).Contains(force),"ranged");
            s = k.Settle(s,useInterrupt:true);
            Kit.Check(before - s.Villain.Health == 4 && !s.Cards[rifle].Ready,"2 plus 2");
        });
        Test("Super-Charged converts printed icons into a basic attack", () =>
        {
            var s = Start();
            var upgrade = k.Put(s,"45006",Zone.Upgrades);
            k.Put(s,"45022",Zone.Hand);
            s = Resolve(Use(s,upgrade));
            var before = s.Villain.Health;
            var atk = e.Value(s,s.Player.IdentityId,Stat.Attack);
            s = k.Settle(k.Apply(s,new(CommandKind.Attack,s.Player.Id,TargetId:s.Villain.CardId)),useInterrupt:true);
            Kit.Check(before - s.Villain.Health == atk + 4 && s.Cards[upgrade].Zone == Zone.PlayerDiscard,"charge");
        });
        Test("Resource payment readies Bishop after Concussive Blast", () =>
        {
            var s = Start();
            Exhaust(s,s.Player.IdentityId);
            var hp = s.Villain.Health;
            s = Resolve(Play(s,"45007",s.Villain.CardId,"45010","45008"));
            Kit.Check(s.Cards[s.Player.IdentityId].Ready && s.Villain.Health == hp-6,"ready and damage");
        });
        Test("Sidekick accepts only a controlled signature ally", () =>
        {
            var s = Start();
            var ally = k.Put(s,"45002",Zone.Allies);
            k.Put(s,"45011",Zone.Allies);
            var upgrade = k.Put(s,"45015",Zone.Hand);
            Kit.Check(e.PlayTargets(s,upgrade).SequenceEqual([ally]),"eligibility");
        });
        Test("Suit Up can find an upgrade for a different ally", () =>
        {
            var s = Start(false);
            var cable = k.Find(s,"45011");
            var sidekick = k.Put(s,"45015",Zone.PlayerDiscard);
            s = k.Settle(Play(s,"45017",null,"45022"),x => x.Decision!.Options.First(o => o.Value == cable || o.Value == sidekick).Value);
            Kit.Check(s.Cards[cable].Zone == Zone.Hand && s.Cards[sidekick].Zone == Zone.Hand,"errata");
        });
        Test("Bantam finds Portal Through Time from set-aside", () =>
        {
            var s = Start();
            var portal = k.Find(s,"45027");
            s = Resolve(e.RevealEncounter(s,k.Find(s,"45028")));
            Kit.Check(s.Cards[portal].Zone == Zone.SideSchemes,"reveal");
        });
        Test("Overkill past a defending ally counts only identity damage", () =>
        {
            var s = Start();
            var ally = k.Put(s,"45002",Zone.Allies);
            s.Cards[ally].Damage = e.Value(s,ally,Stat.HitPoints)-1;
            var hp = s.Player.Health;
            var deck = s.Zones[Zone.PlayerDeck].Count;
            s.Queue.Add(new(EffectKind.Activate,s.Villain.CardId,Detail:"attack-overkill"));
            s.Acknowledgment = new(NextId(s),"Test","Attack",[]);
            s = k.Settle(s,x => x.Decision!.Options[0].Value,defender:ally);
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.Player.Health < hp &&
                hp - s.Player.Health == deck - s.Zones[Zone.PlayerDeck].Count,"overkill only");
        });
        Test("Energy Conversion shuffles resources and caps incoming damage", () =>
        {
            var s = Start();
            var hp = s.Player.Health;
            var card = k.Put(s,"45010",Zone.PlayerDiscard);
            k.Put(s,"45009",Zone.Hand);
            s.Queue.Add(new(EffectKind.Activate,s.Villain.CardId,Amount:4,Detail:"attack"));
            s.Acknowledgment = new(NextId(s),"Test","Attack",[]);
            s = k.Settle(s,useInterrupt:true);
            Kit.Check(hp - s.Player.Health == 3 && s.Cards[card].Zone == Zone.PlayerDeck,"damage limit");
        });
        Test("Goldballs chooses actual discards and modifies the pending ally attack", () =>
        {
            var s = Start();
            var ally = k.Put(s,"45041",Zone.Allies);
            var hp = s.Villain.Health;
            var atk = e.Value(s,ally,Stat.Attack);
            var deck = s.Zones[Zone.PlayerDeck].Count;
            s = k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)),
                x => x.Decision!.Options.FirstOrDefault(o => o.Value == "2")?.Value,useInterrupt:true);
            Kit.Check(deck-s.Zones[Zone.PlayerDeck].Count == 2 && hp-s.Villain.Health == atk+2,"Goldballs");
        });
        Test("Tempus cancels a scheme before boost cards", () =>
        {
            var s = Start(false);
            var ally = k.Put(s,"45042",Zone.Allies);
            var threat = s.MainScheme.Threat;
            s = k.Settle(e.ActivateEnemy(s,s.Villain.CardId,false),useInterrupt:true);
            Kit.Check(s.Cards[ally].Zone == Zone.PlayerDiscard && s.MainScheme.Threat == threat && s.Zones[Zone.DealtEncounter].Count == 1,"Tempus");
        });
        tests.Add(("C19.2 Undo Energy Absorption at deck reset",async () =>
        {
            var s = Start();
            foreach (var c in s.Zones[Zone.PlayerDeck].Skip(1).ToArray()) Move(s,c,Zone.PlayerDiscard);
            s = e.ActivateEnemy(s,s.Villain.CardId,true);
            while (s.Decision == null)
            {
                if (s.Acknowledgment != null) s = k.Ack(s);
                else if (s.Activation?.AwaitingDefender == true) s = k.Apply(s,new(CommandKind.Defend,s.Player.Id,TargetId:"none",DecisionId:s.Activation.Id));
                else if (s.Window != null) s = k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,DecisionId:s.Window.Id));
                else throw new Exception("No absorption offer");
            }
            var choice = s.Decision.Options.Single(o => o.Value == "absorb");
            var session = new SessionCoordinator(e,e.Restore(e.Checkpoint(s)));
            var first = await session.ExecuteAsync(new(CommandKind.Choose,s.Player.Id,DecisionId:s.Decision.Id,ChoiceId:choice.Id));
            Kit.Check(first.Accepted && first.State.Zones[Zone.DealtEncounter].Count == 1,"deck reset");
            var undo = await session.UndoAsync(s.Player.Id);
            Kit.Check(undo.Accepted && undo.State.Zones[Zone.DealtEncounter].Count == 0 &&
                undo.State.Zones[Zone.PlayerDeck].SequenceEqual(s.Zones[Zone.PlayerDeck]) &&
                undo.State.Random.State == s.Random.State,"undo reset");
        }));
        Test("Imported box decks across aspects and an earlier identity", () =>
        {
            foreach (var aspect in DeckRules.Aspects) CheckDeck(e,"bishop",aspect);
            foreach (var aspect in new[]{"leadership","aggression"}) CheckDeck(e,"phoenix",aspect);
        });
    }

    internal static void CheckDeck(GameEngine e,string identity,string aspect)
    {
        var c = e.Catalog;
        var cards = DeckRules.Signature(c,identity);
        var heroSets = c.Definitions.Values.Where(d => d.Type == "hero").Select(d => d.SetCode).ToHashSet();
        var pool = c.Definitions.Values.Where(d => c.Supported.Contains(d.Id) && !heroSets.Contains(d.SetCode) &&
            (d.Aspect == aspect || d.Aspect == "basic") && DeckRules.TeamUp(d) == null)
            .OrderByDescending(d => d.PackCode == "aoa").ThenByDescending(d => d.Aspect == aspect).DistinctBy(d => d.Name);
        foreach (var d in pool)
        {
            if (cards.Where(p => !c.Definitions[p.Key].Permanent).Sum(p => p.Value) >= 40) break;
            if (d.PackCode == "aoa" || d.Type == "event") cards[d.Id] = 1;
        }
        var result = DeckRules.Validate(c,identity,aspect,cards);
        Kit.Check(result.IsValid,string.Join(", ",result.Errors));
        var setup = c.FirstSetup((h,_) => h == identity,"rhino")! with { DeckList = new("Box",aspect,cards) };
        var played = new Fuzzer(e).Play(setup,11,new Fuzzer.Coverage());
        Kit.Check(played.Passed,played.Failure ?? aspect);
    }
}
