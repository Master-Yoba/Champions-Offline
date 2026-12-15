using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class LeadershipChecks
{
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add(("C3a " + name, () => { run(); return Task.CompletedTask; }));
        GameState Apply(GameState s, Command c) => k.Apply(e.Restore(e.Checkpoint(s)), c);
        GameState Start(bool hero = false) { var s = k.Start(CaptainMarvelChecks.Setup, 4, hero); k.ClearHand(s); s.Player.MaxHealth = s.Player.Health = 100; s.Villain.MaxHealth = s.Villain.Health = 100; s.MainScheme.Limit = 100; return s; }
        string Energy(GameState s) => k.Put(s, "01014", Zone.Hand);
        GameState Play(GameState s, string id, List<string>? pay = null, string? target = null)
        {
            s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, target, CardIds: pay ?? []));
        }
        GameState Choose(GameState s, string value) => Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: s.Decision!.Id, ChoiceId: s.Decision.Options.Single(o => o.Value == value).Id));
        GameState Settle(GameState s) => k.Settle(e.Restore(e.Checkpoint(s)));
        GameState Interrupt(GameState s, string? id) => Apply(s, new(CommandKind.Interrupt, s.Player.Id, id, DecisionId: s.Window!.Id));
        GameState Reveal(GameState s, string code) => e.RevealEncounter(s, k.Put(s, code, Zone.EncounterDeck));
        string Ally(GameState s, string code = "01068") => k.Put(s, code, Zone.Allies);

        Test("End-of-phase effects created during the villain phase expire when the round ends", () =>
        {
            var s = k.EndTurn(Start(true));
            Check(s.Phase == Phase.Villain && s.Acknowledgment is not null, "Paused in the villain phase");
            s.LastingEffects.Add(new(LastingKind.StatModifier, s.Player.IdentityId, 1, Expiry.EndOfPhase, s.Player.IdentityId, Stat.Attack));
            var attack = e.Value(s, s.Player.IdentityId, Stat.Attack);
            s = Settle(s);
            Check(s.Phase == Phase.Player && s.Round == 2 && s.LastingEffects.Count == 0 && e.Value(s, s.Player.IdentityId, Stat.Attack) == attack - 1, "Expired with the villain phase, not carried into the next turn");
        });

        Test("Hawkeye starts with arrows, responds to reveal, stays after the fourth arrow and may pass", () =>
        {
            var s = Start(); var hawk = k.Put(s, "01066", Zone.Hand); s = Play(s, hawk, [Energy(s)]); Check(s.Cards[hawk].Counters["arrow"] == 4, "Four counters");
            for (var i = 0; i < 4; i++)
            {
                var minion = k.Put(s, "01101", Zone.EncounterDeck); s = k.Ack(e.RevealEncounter(s, minion));
                Check(s.Window?.Kind == WindowKind.MinionEntered, "Response after entry");
                s = Settle(Interrupt(s, hawk)); Check(s.Cards[hawk].Counters["arrow"] == 3 - i && s.Cards[minion].Damage == 2, "Arrow spent, minion damaged");
            }
            Check(s.Zones[Zone.Allies].Contains(hawk), "Not Uses; stays in play at zero");
            s = Settle(Reveal(s, "01101")); Check(s.Cards[hawk].Counters["arrow"] == 0, "No response at zero");
            s.Cards[hawk].Counters["arrow"] = 1; s = k.Ack(Reveal(s, "01101")); s = Settle(Interrupt(s, null)); Check(s.Cards[hawk].Counters["arrow"] == 1, "Pass keeps arrow");
        });

        Test("Hawkeye responds to put-into-play and boost entries; Tough prevents damage", () =>
        {
            var s = Start(true); var hawk = Ally(s, "01066"); s.Cards[hawk].Counters["arrow"] = 4;
            k.Top(s, Zone.EncounterDeck, "01120"); // Armored Guard: Toughness
            var stage = k.Put(s, "01128", Zone.EncounterDeck); // Masters of Evil searches; stack Tiger Shark instead below.
            k.Top(s, Zone.EncounterDeck, "01131");
            s = k.Ack(e.RevealEncounter(s, stage)); Check(s.Window?.Kind == WindowKind.MinionEntered, "Put into play response");
            var entered = s.Window!.TargetId; s.Cards[entered].Status.Tough = 1; s = Settle(Interrupt(s, hawk));
            Check(s.Cards[entered].Damage == 0 && s.Cards[entered].Status.Tough == 0 && s.Cards[hawk].Counters["arrow"] == 3, "Arrow spent through Tough");
            k.Top(s, Zone.EncounterDeck, "01121"); // Weapons Runner enters as a boost.
            s = e.ActivateEnemy(s, s.Villain.CardId, true); s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: "none", DecisionId: s.Activation!.Id));
            s = k.Ack(s); Check(s.Window?.Kind == WindowKind.MinionEntered, "Boost entry response before attack damage");
            s = Settle(Interrupt(s, hawk)); Check(s.Cards[hawk].Counters["arrow"] == 2, "Boost entry spent one arrow");
        });

        Test("Maria Hill optional draw and Get Ready target restrictions, ally Stunned interaction", () =>
        {
            foreach (var draw in new[] { false, true })
            {
                var s = Start(); var maria = k.Put(s, "01067", Zone.Hand); s = Play(s, maria, [Energy(s)]); s = Choose(s, draw ? "draw" : "pass"); Check(s.Zones[Zone.Hand].Count == (draw ? 1 : 0), "Optional draw");
            }
            var r = Start(); var ally = Ally(r); var card = k.Put(r, "01069", Zone.Hand); Check(!e.CanPlay(r, card, out _), "Ready ally cannot be readied");
            Exhaust(r, ally); r.Cards[ally].Status.Stunned = 1; r = Play(r, card); r = Choose(r, ally); Check(r.Cards[ally].Ready && r.Cards[ally].Status.Stunned == 1, "Ready does not remove status");
            r = Apply(r, new(CommandKind.AllyAttack, r.Player.Id, ally, r.Villain.CardId)); Check(!r.Cards[ally].Ready && r.Cards[ally].Status.Stunned == 0 && r.Villain.Health == 100, "Stun replaces attack");
        });

        Test("Vision chooses either stat, pays energy/wild once per round without exhausting, expires at phase end", () =>
        {
            foreach (var stat in new[] { Stat.Attack, Stat.Thwart })
            {
                var s = Start(true); var vision = Ally(s); var resource = k.Put(s, "01072", Zone.Hand); var bad = k.Put(s, "01090", Zone.Hand);
                s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, vision)); k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, vision, CardIds: [bad]));
                s = Apply(s, new(CommandKind.PlayCard, s.Player.Id, vision, CardIds: [resource])); s = Choose(s, stat.ToString());
                Check(e.Value(s, vision, stat) == (stat == Stat.Attack ? 4 : 3) && s.Cards[vision].Ready && !e.CanUseAbility(s, vision), "+2 chosen stat, limit and no exhaust");
                s = Apply(s, new(CommandKind.EndTurn, s.Player.Id)); Check(e.Value(s, vision, stat) == (stat == Stat.Attack ? 4 : 3), "Lasts through discard/draw step (RR Player Phase)");
                while (s.Phase == Phase.Discard && s.Zones[Zone.Hand].Count > e.HandSize(s)) s = Apply(s, new(CommandKind.DiscardCard, s.Player.Id, s.Zones[Zone.Hand][0]));
                if (s.Phase == Phase.Discard) s = Apply(s, new(CommandKind.ConfirmDiscard, s.Player.Id));
                Check(e.Value(s, vision, stat) == (stat == Stat.Attack ? 2 : 1), "Expired before villain phase");
            }
        });

        Test("Lead from the Front stacks, affects later allies and survives source leaving the discard pile", () =>
        {
            var s = Start(true); var ally = Ally(s); var lead = k.Put(s, "01070", Zone.Hand); s = Play(s, lead, [Energy(s)]);
            Check(e.Value(s, s.Player.IdentityId, Stat.Attack) == 3 && e.Value(s, ally, Stat.Thwart) == 2, "Hero and ally boosted");
            Move(s, lead, Zone.PlayerDeck); var later = Ally(s, "01066"); Check(e.Value(s, later, Stat.Attack) == e.Definition(s, later).Attack + 1, "RR Lasting Effects: later entrants included");
            var second = k.Put(s, "01070", Zone.Hand); s = Play(s, second, [Energy(s)]); Check(e.Value(s, ally, Stat.Attack) == 4, "Stacks");
            s.TurnUses.Remove("change-form"); s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id)); Check(e.Value(s, ally, Stat.Thwart) == 3, "Persists after source form change");
            s = k.EndTurn(s); Check(e.Value(s, ally, Stat.Attack) == 2, "Expires before villain phase");
        });

        Test("Make the Call pays printed ally cost with matching Power resources and preserves Helicarrier", () =>
        {
            var s = Start(); var maria = k.Put(s, "01067", Zone.PlayerDiscard); var power = k.Put(s, "01072", Zone.Hand); var call = k.Put(s, "01071", Zone.Hand);
            // Apply discount after the event's zero-cost play to verify the ally payment itself cannot consume it.
            s = Play(s, call); s = Choose(s, maria); Check(s.Payment is { RecruitSource: not null, Cost: 2 }, "Ally payment");
            s.LastingEffects.Add(new(LastingKind.CostReduction, call, 1, Expiry.NextPaidCard));
            s = Apply(s, new(CommandKind.PlayCard, s.Player.Id, maria, CardIds: [power])); s = Choose(s, "draw");
            Check(s.Zones[Zone.Allies].Contains(maria) && s.Zones[Zone.Hand].Count == 1 && e.PendingCostReductions(s) == 1, "Power doubles, enter-play response, discount kept");
            var r = Start(); var spider = k.Put(r, "01011", Zone.PlayerDiscard); power = k.Put(r, "01072", Zone.Hand); Energy(r); call = k.Put(r, "01071", Zone.Hand);
            r = Play(r, call, target: spider); k.Reject(r, new(CommandKind.PlayCard, r.Player.Id, spider, CardIds: [power]));
            r = Apply(r, new(CommandKind.CancelPayment, r.Player.Id)); Check(r.Zones[Zone.Hand].Contains(call) && r.Zones[Zone.PlayerDiscard].Contains(spider), "Cancelled recruitment restores event");
            Check(e.ResourceValue(r, power, spider) == 1, "Power does not double for hero ally");
        });

        Test("Make the Call forbids duplicate unique allies and unaffordable targets, resets replayed ally", () =>
        {
            var s = Start(); var call = k.Put(s, "01071", Zone.Hand); var hawk = k.Put(s, "01066", Zone.PlayerDiscard);
            Check(!e.CanPlay(s, call, out _), "Cannot recruit without resources"); Energy(s);
            s.Cards[hawk].Damage = 1; s.Cards[hawk].Counters["arrow"] = 0; s.Cards[hawk].Status.Stunned = 1;
            s = Play(s, call, target: hawk); s = Apply(s, new(CommandKind.PlayCard, s.Player.Id, hawk, CardIds: s.Zones[Zone.Hand].ToList()));
            Check(s.Cards[hawk].Ready && s.Cards[hawk].Damage == 0 && s.Cards[hawk].Status.Stunned == 0 && s.Cards[hawk].Counters["arrow"] == 4, "Re-entry reset");
            var duplicate = NextId(s); s.Cards[duplicate] = new(duplicate, "01066", s.Player.Id, Zone.PlayerDiscard); s.Zones[Zone.PlayerDiscard].Add(duplicate);
            call = k.Put(s, "01071", Zone.Hand); Energy(s); Check(!e.PlayTargets(s, call).Contains(duplicate), "Duplicate unique not offered");
        });

        Test("Triskelion permits fourth ally, enforces limit before responses and on leaving play", () =>
        {
            var s = Start(); var tri = k.Put(s, "01073", Zone.Supports); Ally(s); Ally(s, "01066"); Ally(s, "01011");
            var maria = k.Put(s, "01067", Zone.Hand); s = Play(s, maria, [Energy(s)]); Check(s.Decision!.Prompt.StartsWith("Maria Hill"), "Fourth ally allowed"); s = Choose(s, "pass");
            // Caught Off Guard discards a chosen support/upgrade; removing Triskelion rechecks the limit.
            s = k.Ack(Reveal(s, "01188")); s = Choose(s, tri); Check(s.Decision!.Options.Count == 4 && s.Decision.Prompt.Contains("limit 3"), "Limit drops immediately");
            s = Choose(s, maria); s = Settle(s); Check(s.Zones[Zone.Allies].Count == 3 && s.Zones[Zone.PlayerDiscard].Contains(maria), "Excess ally discarded");
            var fourth = k.Put(s, "01067", Zone.Hand); s = Play(s, fourth, [Energy(s)]); Check(s.Decision!.Prompt.Contains("limit 3"), "Limit before response"); s = Choose(s, fourth); Check(s.Decision is null, "Discarded Maria cannot trigger");
        });

        Test("Inspired max one per ally, derived stats and attachment cleanup on return/defeat", () =>
        {
            var s = Start(); var ally = Ally(s, "01020"); var inspired = k.Put(s, "01074", Zone.Hand); s = Play(s, inspired, [Energy(s)], ally);
            Check(s.Cards[inspired].AttachedTo == ally && e.Value(s, ally, Stat.Attack) == e.Definition(s, ally).Attack + 1, "Attachment adds ATK");
            Check(e.Value(s, ally, Stat.Thwart) == e.Definition(s, ally).Thwart + 1, "Attachment adds THW");
            var second = NextId(s); s.Cards[second] = new(second, "01074", s.Player.Id, Zone.Hand); s.Zones[Zone.Hand].Add(second); Energy(s); Check(!e.CanPlay(s, second, out _), "Max one per ally");
            s = Apply(s, new(CommandKind.UseAbility, s.Player.Id, ally)); Check(s.Zones[Zone.Hand].Contains(ally) && s.Zones[Zone.PlayerDiscard].Contains(inspired), "Return discards attachment");
            var target = Ally(s, "01066"); s = Play(s, second, [s.Zones[Zone.Hand].First(id => e.Definition(s, id).Id == "01014")], target);
            s.Cards[target].Damage = e.HitPoints(s, target) - 1;
            s = Settle(Apply(s, new(CommandKind.AllyAttack, s.Player.Id, target, s.Villain.CardId)));
            Check(s.Zones[Zone.PlayerDiscard].Contains(target) && s.Zones[Zone.PlayerDiscard].Contains(second), "Consequential defeat discards attachment");
        });
    }
}
