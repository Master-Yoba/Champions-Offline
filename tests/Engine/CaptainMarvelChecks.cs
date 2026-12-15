using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Rules Reference v1.8: Costs, Then, Lasting Effects, Status Cards, Enters Play;
// Make the Call / Power of [Aspect] FAQ. Every pause below is checkpointed before answering.
static class CaptainMarvelChecks
{
    public static readonly GameSetup Setup = new("captain-marvel", "captain-marvel-leadership-core", "rhino", "standard", ["bomb_scare"]);
    public static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Check(bool ok, string message) => Kit.Check(ok, message);
        void Test(string name, Action run) => tests.Add(("C3a " + name, () => { run(); return Task.CompletedTask; }));
        GameState Resume(GameState s) { var json = e.Checkpoint(s); var restored = e.Restore(json); Check(e.Checkpoint(restored) == json, "Checkpoint changed"); return restored; }
        GameState Apply(GameState s, Command c) => k.Apply(Resume(s), c);
        GameState Start(bool hero = false) { var s = k.Start(Setup, 7, hero); k.ClearHand(s); s.MainScheme.Limit = 100; s.Player.MaxHealth = s.Player.Health = 100; s.Villain.MaxHealth = s.Villain.Health = 100; return s; }
        GameState Choose(GameState s, string value) { var d = s.Decision!; return Apply(s, new(CommandKind.Choose, s.Player.Id, DecisionId: d.Id, ChoiceId: d.Options.Single(o => o.Value == value).Id)); }
        GameState Play(GameState s, string id, List<string>? pay = null, string? target = null)
        {
            s = Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, id, target));
            return Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, target, CardIds: pay ?? []));
        }
        GameState Use(GameState s, string id, int index = 0) => Apply(s, new(CommandKind.UseAbility, s.Player.Id, id, AbilityIndex: index));
        GameState Pay(GameState s, params string[] cards) => Apply(s, new(CommandKind.PlayCard, s.Player.Id, s.Payment!.CardId, CardIds: cards.ToList()));
        GameState Window(GameState s, string? id = null) => Apply(s, new(CommandKind.Interrupt, s.Player.Id, id, DecisionId: s.Window!.Id));
        GameState Settle(GameState s) => k.Settle(Resume(s));
        string Resource(GameState s, string code = "01088") => k.Put(s, code, Zone.Hand);
        GameState Reveal(GameState s, string code) { var id = k.Put(s, code, Zone.EncounterDeck); return e.RevealEncounter(Resume(s), id); }

        Test("Captain Marvel recipe, printed values and independent once-per-round identity actions", () =>
        {
            var s = k.Start(Setup); Check(s.Player.MaxHealth == 12 && e.HandSize(s) == 6 && e.Value(s, s.Player.IdentityId, Stat.Recovery) == 4, "Carol values");
            var recipes = e.Catalog.Recipes(Setup); Check(recipes.Player.Values.Sum() == 40, "40-card deck");
            var hand = s.Zones[Zone.Hand].Count; s = Use(s, s.Player.IdentityId);
            Check(s.Zones[Zone.Hand].Count == hand + 1 && s.Cards[s.Player.IdentityId].Ready && !e.CanUseAbility(s, s.Player.IdentityId), "Commander draw and limit, no exhaust");
            s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
            Check(e.HandSize(s) == 5 && e.Value(s, s.Player.IdentityId, Stat.Attack) == 2 && !e.CanUseAbility(s, s.Player.IdentityId), "Hero values and no healing cost at full health");
            s.Player.Health--; var energy = Resource(s); s = Use(s, s.Player.IdentityId);
            s = Apply(s, new(CommandKind.CancelPayment, s.Player.Id)); Check(s.Player.Health == 11 && s.RoundUses.GetValueOrDefault("rechannel") == 0, "Cancel costs nothing");
            s = Use(s, s.Player.IdentityId); var mental = Resource(s, "01089"); k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, s.Player.IdentityId, CardIds: [mental]));
            hand = s.Zones[Zone.Hand].Count; s = Pay(s, energy);
            Check(s.Player.Health == 12 && s.Zones[Zone.Hand].Count == hand && s.RoundUses["rechannel"] == 1, "Heal/draw, separate limit");
            s.Player.Health--; Check(!e.CanUseAbility(s, s.Player.IdentityId), "Rechannel limit");
            StartRoundLimits(s); Check(e.CanUseAbility(s, s.Player.IdentityId), "Round reset");
        });

        Test("Spider-Woman optional confuse works when played and respects existing Confused", () =>
        {
            var s = Start(); var ally = k.Put(s, "01011", Zone.Hand); s = Play(s, ally, [Resource(s, "01014")]);
            Check(s.Decision is not null, "Response offered"); s = Choose(s, "use"); Check(s.Villain.Status.Confused == 1, "Confused");
            s = e.BeginScheme(s, 3); Check(s.Villain.Status.Confused == 0 && s.MainScheme.Threat == 0, "Confused replaces scheme");
            var pass = Start(); ally = k.Put(pass, "01011", Zone.Hand); pass = Choose(Play(pass, ally, [Resource(pass, "01014")]), "pass"); Check(pass.Villain.Status.Confused == 0, "Pass");
            var already = Start(); already.Villain.Status.Confused = 1; ally = k.Put(already, "01011", Zone.Hand); already = Play(already, ally, [Resource(already, "01014")]); Check(already.Decision is null && already.Villain.Status.Confused == 1, "No second status");
        });

        Test("Crisis Interdiction Aerial, different schemes, Then and Confused", () =>
        {
            foreach (var aerial in new[] { false, true }) foreach (var threat in new[] { 1, 2 })
            {
                var s = Start(true); s.MainScheme.Threat = threat; var side = k.Put(s, "01107", Zone.SideSchemes); s.Cards[side].Counters["threat"] = 4;
                if (aerial) k.Put(s, "01017", Zone.Upgrades);
                var card = k.Put(s, "01012", Zone.Hand); s = Play(s, card, [Resource(s)], s.MainScheme.CardId);
                if (aerial && threat == 2) { Check(s.Decision!.Options.All(o => o.Value != s.MainScheme.CardId), "Different scheme"); s = Choose(s, side); }
                Check(s.MainScheme.Threat == 0 && s.Cards[side].Counters["threat"] == (aerial && threat == 2 ? 2 : 4), "Then requires full removal");
            }
            var confused = Start(true); confused.MainScheme.Threat = 3; confused.Player.Status.Confused = 1; k.Put(confused, "01017", Zone.Upgrades);
            var eventId = k.Put(confused, "01012", Zone.Hand); confused = Play(confused, eventId, [Resource(confused)]);
            Check(confused.MainScheme.Threat == 3 && confused.Player.Status.Confused == 0 && confused.Decision is null, "Whole thwart replaced");
        });

        Test("Photonic Blast paid energy/wild bonus, other resources, Stunned and Tough", () =>
        {
            foreach (var code in new[] { "01088", "01089", "01090", "01072" })
            {
                var s = Start(true); var card = k.Put(s, "01013", Zone.Hand); var pay = Enumerable.Range(0, 3).Select(_ => Resource(s, code)).ToList();
                s = Settle(Play(s, card, pay, s.Villain.CardId));
                Check(s.Villain.Health == 95 && s.Zones[Zone.Hand].Count == (code is "01088" or "01072" ? 1 : 0), "Damage and paid-symbol draw");
            }
            foreach (var stun in new[] { false, true })
            {
                var s = Start(true); s.Player.Status.Stunned = stun ? 1 : 0; s.Villain.Status.Tough = 1;
                var card = k.Put(s, "01013", Zone.Hand); s = Settle(Play(s, card, [Resource(s, "01014")], s.Villain.CardId));
                Check(s.Villain.Health == 100 && s.Villain.Status.Tough == (stun ? 1 : 0) && s.Zones[Zone.Hand].Count == 1 && s.Player.Status.Stunned == 0, "Stun replaces only the attack and Tough only the damage; the energy draw resolves");
            }
        });

        Test("Alpha Flight Station discards a chosen card and draws by form without exhausting identity", () =>
        {
            foreach (var hero in new[] { false, true })
            {
                var s = Start(hero); var station = k.Put(s, "01015", Zone.Supports);
                Check(!e.CanUseAbility(s, station), "Empty hand cannot pay"); var discard = Resource(s);
                s = Use(s, station); s = Choose(s, discard);
                Check(s.Zones[Zone.Hand].Count == (hero ? 1 : 2) && !s.Cards[station].Ready && s.Cards[s.Player.IdentityId].Ready, "Discard and draw by form");
                Check(!e.CanUseAbility(s, station), "Exhausted station");
            }
        });

        Test("Cosmic Flight grants hero Aerial and Helmet changes DEF when it leaves play", () =>
        {
            var s = Start(); var flight = k.Put(s, "01017", Zone.Upgrades); k.Put(s, "01016", Zone.Upgrades);
            Check(!e.HasTrait(s, s.Player.IdentityId, "Aerial"), "Carol does not gain hero trait");
            s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id)); Check(e.HasTrait(s, s.Player.IdentityId, "Aerial") && e.Value(s, s.Player.IdentityId, Stat.Defense) == 3, "Aerial +2 DEF");
            s = Window(e.BeginAttack(s, s.Villain.CardId, 5), flight);
            Check(s.Player.Health == 98 && !e.HasTrait(s, s.Player.IdentityId, "Aerial") && e.Value(s, s.Player.IdentityId, Stat.Defense) == 2, "Prevents 3, loses trait and 1 DEF");
        });

        Test("Cosmic Flight prevents other damage, allows pass and respects Tough", () =>
        {
            foreach (var tough in new[] { false, true }) foreach (var use in new[] { false, true })
            {
                var s = Start(true); var flight = k.Put(s, "01017", Zone.Upgrades); s.Player.Status.Tough = tough ? 1 : 0;
                var treachery = k.Put(s, "01104", Zone.EncounterDeck); // Stage generic non-attack damage.
                s.Queue.Add(new(EffectKind.DamageFriendly, treachery, s.Player.IdentityId, 2));
                s = Play(s, k.Put(s, "01018", Zone.Hand));
                if (!tough) { Check(s.Window?.Kind == WindowKind.CharacterDamage, "Other damage interrupt"); s = Window(s, use ? flight : null); }
                Check(s.Player.Health == (tough || use ? 100 : 98), "Damage prevented or passed");
                Check(s.Zones[Zone.Upgrades].Contains(flight) == (tough || !use), "Tough prevents first; optional discard only when used");
            }
        });

        Test("Energy Channel variable payments, two actions, Guard, Stunned, cap and cancellation", () =>
        {
            var s = Start(); var channel = k.Put(s, "01018", Zone.Upgrades); var energy = Resource(s, "01014"); var wild = Resource(s, "01072"); var physical = Resource(s, "01090");
            s = Use(s, channel); Check(s.Payment is { Variable: true, Required: "Energy" }, "Variable payment");
            k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, channel, CardIds: [physical]));
            k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, channel, CardIds: [energy, physical]));   // "Spend X [energy]": every resource must be energy
            s = Apply(s, new(CommandKind.CancelPayment, s.Player.Id)); Check(s.Cards[channel].Counters.Count == 0 && s.Zones[Zone.Hand].Contains(energy), "Cancel unchanged");
            s = Pay(Use(s, channel), energy, wild); Check(s.Cards[channel].Counters["energy"] == 4 && s.Cards[channel].Ready, "3 energy + wild, no exhaust");
            k.Reject(s, new(CommandKind.UseAbility, s.Player.Id, channel, AbilityIndex: 1));
            s = Apply(s, new(CommandKind.ChangeForm, s.Player.Id)); var guard = k.Put(s, "01101", Zone.Minions);
            s = Use(s, channel, 1); Check(s.Decision!.Options.All(o => o.Value != s.Villain.CardId), "Guard blocks villain"); s = Choose(s, guard);
            Check(s.Zones[Zone.PlayerDiscard].Contains(channel) && s.Zones[Zone.EncounterDiscard].Contains(guard), "Discard to attack");
            foreach (var stunned in new[] { false, true })
            {
                var cap = Start(true); channel = k.Put(cap, "01018", Zone.Upgrades); cap.Cards[channel].Counters["energy"] = 8; cap.Player.Status.Stunned = stunned ? 1 : 0;
                cap = Use(cap, channel, 1); if (!stunned) cap = Choose(cap, cap.Villain.CardId);
                Check(cap.Villain.Health == (stunned ? 100 : 90) && cap.Player.Status.Stunned == 0 && cap.Zones[Zone.PlayerDiscard].Contains(channel), "Max 10 and stun still pays discard cost");
            }
        });

        Test("Captain Marvel wins across both villain stages and sole indexed action works without an index", () =>
        {
            var s = k.Start(Setup, 7, true); s.Villain.Health = 1;
            s = Settle(Apply(s, new(CommandKind.Attack, s.Player.Id, TargetId: s.Villain.CardId)));
            Check(s.Villain.Stage == 2, "Stage advanced");
            foreach(var minion in s.Zones[Zone.Minions].ToArray()) Move(s,minion,Zone.EncounterDiscard);
            k.ClearHand(s); var channel=k.Put(s,"01018",Zone.Upgrades);s.Cards[channel].Counters["energy"]=5;s.Villain.Health=10;
            Check(e.LegalActions(s).Single(a=>a.SourceId==channel).AbilityIndex==1,"Only attack enabled");
            s=Apply(s,new(CommandKind.UseAbility,s.Player.Id,channel));s=Choose(s,s.Villain.CardId);
            Check(s.Result=="Victory"&&s.Phase==Phase.GameOver,"Final-stage victory");
        });

        Test("Captain Marvel signature restrictions and Energy Absorption printed triple energy", () =>
        {
            var s = Start(); var channel = k.Put(s, "01018", Zone.Upgrades); var copy = NextId(s); s.Cards[copy] = new(copy, "01018", s.Player.Id, Zone.Hand); s.Zones[Zone.Hand].Add(copy);
            Check(!e.CanPlay(s, copy, out _), "Max 1 per player");
            foreach (var code in new[] { "01012", "01013" }) { var card = k.Put(s, code, Zone.Hand); Resource(s, "01014"); Check(!e.CanPlay(s, card, out _), "Hero-only event"); }
            Check(e.Definition(s, Resource(s, "01014")).Resources.Single().Amount == 3, "Energy Absorption");
            k.Reject(s, new(CommandKind.UseAbility, s.Player.Id, channel, AbilityIndex: 2));
        });

        Test("Family Emergency flip/remove and stun/surge choices survive checkpoints", () =>
        {
            var s = Start(true); s = k.Ack(Reveal(s, "01175")); s = Choose(s, "flip"); s = Choose(s, "remove"); s = Settle(s);
            Check(s.Player.Form == Form.AlterEgo && !s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Removed].Any(id => e.Definition(s, id).Id == "01175"), "Exhaust and remove");
            s = Start(true); s = k.Ack(Reveal(s, "01175")); s = Choose(s, "stay"); s = Choose(s, "discard");
            Check(s.Player.Status.Stunned == 1 && s.Events.Any(x => x.Kind == "Surge"), "Stun and surge");
        });

        Test("Psyche-Magnitron and Yon-Rogg after-attack threat, absent scheme and Stunned", () =>
        {
            var s = Settle(Reveal(Start(true), "01176")); var scheme = s.Zones[Zone.SideSchemes].Single(); Check(s.Cards[scheme].Counters["threat"] == e.Definition(s, scheme).BaseThreat + 1, "Additional per-player threat");
            var yon = k.Put(s, "01177", Zone.Minions); var before = s.Cards[scheme].Counters["threat"];
            s = Settle(e.ActivateEnemy(s, yon, true)); Check(s.Cards[scheme].Counters["threat"] == before + 1, "Attack adds threat");
            s.Cards[yon].Status.Stunned = 1; s = Settle(e.ActivateEnemy(s, yon, true)); Check(s.Cards[scheme].Counters["threat"] == before + 1, "Stunned prevents response");
            Move(s, scheme, Zone.EncounterDiscard); s = Settle(e.ActivateEnemy(s, yon, true)); Check(s.MainScheme.Threat == 0, "Absent scheme does nothing");
        });

        Test("Kree Manipulator reveal surge and undefended villain boost condition", () =>
        {
            var s = Start(); s = k.Ack(Reveal(s, "01178")); Check(s.MainScheme.Threat == 1 && s.EncounterReveals.Count == 2, "1 threat and surge");
            foreach (var defend in new[] { false, true })
            {
                s = Start(true); k.Top(s, Zone.EncounterDeck, "01178"); s = e.ActivateEnemy(s, s.Villain.CardId, true);
                s = Apply(s, new(CommandKind.Defend, s.Player.Id, TargetId: defend ? s.Player.IdentityId : "none", DecisionId: s.Activation!.Id)); s = Settle(s);
                Check(s.MainScheme.Threat == (defend ? 0 : 1), "Only undefended attack gets threat");
            }
        });

        Test("Yon-Rogg's Treason discards printed energy including multi-resource cards, not wild", () =>
        {
            foreach (var energy in new[] { false, true })
            {
                var s = Start(); var wild = Resource(s, "01072"); var mental = Resource(s, "01089"); string? resource = energy ? Resource(s, "01014") : null;
                s = k.Ack(Reveal(s, "01179"));
                Check(s.Zones[Zone.Hand].Contains(wild) && s.Zones[Zone.Hand].Contains(mental), "Wild/mental kept");
                Check(energy ? s.Zones[Zone.PlayerDiscard].Contains(resource!) : s.Events.Any(x => x.Kind == "Surge"), "Energy discarded or surge");
            }
        });
    }
}
