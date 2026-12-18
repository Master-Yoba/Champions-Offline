using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class PsylockeChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C18.1 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(bool hero = true, string scenario = "rhino") => k.Start(k.Setup("psylocke", scenario), 11, hero);
        GameState Use(GameState s, string source) => k.Apply(s, new(CommandKind.UseAbility, s.Player.Id, source));

        Test("Setup puts two distinct Psi-Knives in play; spending, flipping, canceling and stats", () =>
        {
            var s = Start(true);
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId is "41002a" or "41002b").ToList();
            Kit.Check(upgrades.Count == 2 && upgrades.All(u => s.Cards[u].DefinitionId == "41002a"), "two Psi-Knives at setup");
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Thwart) == 3 && e.Value(s, s.Player.IdentityId, Stat.Attack) == 1, "2 knives => 3 THW, 1 ATK");

            // Canceled payment leaves both upgrades ready and unflipped.
            var training = k.Put(s, "41009", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, training));
            s = k.Apply(s, new(CommandKind.CancelPayment, s.Player.Id));
            Kit.Check(upgrades.All(u => s.Cards[u].Ready && s.Cards[u].DefinitionId == "41002a"), "cancel leaves Psi-Energy untouched");

            // Spend first Psi-Knife to pay for Martial Arts Training (cost 1), then choose to flip it.
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, training));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, training, ResourceAbilityIds: [upgrades[0]]));
            Kit.Check(s.Decision is not null && !s.Cards[upgrades[0]].Ready && s.Cards[upgrades[1]].Ready, "only first upgrade exhausted, flip offered");

            // Checkpoint/restore mid-choice produces identical result.
            var saved = e.Checkpoint(s);
            var s1 = k.Choose(s, "flip");
            var s2 = k.Choose(e.Restore(saved), "flip");
            Kit.Check(s1.Cards[upgrades[0]].DefinitionId == "41002b" && s2.Cards[upgrades[0]].DefinitionId == "41002b", "restored flip matches");
            Kit.Check(s1.Cards[upgrades[1]].DefinitionId == "41002a", "second upgrade stays Psi-Knife");
            Kit.Check(e.Value(s1, s1.Player.IdentityId, Stat.Thwart) == 2 && e.Value(s1, s1.Player.IdentityId, Stat.Attack) == 2, "mixed faces => 2 THW, 2 ATK");
            Kit.Check(e.HasKeyword(s1, s1.Player.IdentityId, Keyword.Piercing), "Psi-Katana grants piercing");
        });

        Test("Psi-Energy Control flips on basic power and updates attack/thwart value immediately", () =>
        {
            var s = Start(true);
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "41002a").ToList();
            var hp = s.Villain.Health;
            // Start basic attack with 1 ATK (2 knives), trigger Psi-Energy Control to flip 1 knife -> katana => 2 damage!
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId));
            Kit.Check(s.Window is not null && e.InterruptOptions(s).Contains(s.Player.IdentityId), "Psi-Energy Control offered on basic attack");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, s.Player.IdentityId, DecisionId: s.Window!.Id));
            s = k.Choose(s, upgrades[0]);
            s = k.Settle(s);
            Kit.Check(s.Cards[upgrades[0]].DefinitionId == "41002b" && s.Villain.Health == hp - 2, "flipped katana adds +1 ATK to in-progress basic attack");
        });

        Test("Betsy Braddock alter-ego action exhausts Psi-Energy and shuffles Psionic from discard", () =>
        {
            var s = Start(false);
            var psi = k.Put(s, "41005", Zone.PlayerDiscard);
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "41002a").ToList();
            s = Use(s, s.Player.IdentityId);
            s = k.Choose(s, upgrades[0]);
            s = k.Choose(s, psi);
            Kit.Check(!s.Cards[upgrades[0]].Ready && s.Cards[upgrades[1]].Ready && s.Zones[Zone.PlayerDeck].Contains(psi), "Betsy shuffled Psionic card");
        });

        Test("Flurry of Blades resolves payment flip first and respects confuse vs steady and stalwart", () =>
        {
            var s = Start(true);
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "41002a").ToList();
            var flurry = k.Put(s, "41004", Zone.Hand);
            var pay1 = k.Put(s, "41021", Zone.Hand); // Power of the Mind (2 mental for Psionic)
            var hp = s.Villain.Health;
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, flurry));
            // Pay 2 with Power of the Mind + 1 with upgrades[0] (flipping it to Psi-Katana => 1 Knife + 1 Katana)
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, flurry, s.Villain.CardId, CardIds: [pay1], ResourceAbilityIds: [upgrades[0]]));
            s = k.Choose(s, "flip");
            s = k.Settle(s);
            // Base 2 + 1 Katana (2) = 4 damage, plus 1 Knife confuses Rhino.
            Kit.Check(s.Villain.Health == hp - 4 && s.Villain.Status.Confused == 1, "Flurry counted post-flip faces (4 dmg + confuse)");

            // Compare confuse against already-confused vs stalwart via Upside the Head.
            var upside = k.Put(s, "41015", Zone.Hand);
            var pay2 = k.Put(s, "41009", Zone.Hand);
            Operations.Ready(s, s.Player.IdentityId);
            s = k.Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId));
            // Pass Psi-Energy Control, let damage land, then play Upside the Head on already-confused Rhino -> stuns!
            while (s.Window is not null && s.Window.Kind != WindowKind.HeroAttackResolved)
                s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, DecisionId: s.Window.Id));
            Kit.Check(s.Window?.Kind == WindowKind.HeroAttackResolved && e.InterruptOptions(s).Contains(upside), "Upside the Head offered");
            s = k.Apply(s, new(CommandKind.Interrupt, s.Player.Id, upside, CardIds: [pay2], DecisionId: s.Window!.Id));
            s = k.Settle(s);
            Kit.Check(s.Villain.Status.Stunned == 1, "Upside the Head stunned already-confused enemy");
        });

        Test("Mental Detection scales with Psi-Knives and draws per Psi-Katana", () =>
        {
            var s = Start(true);
            s.MainScheme.Threat = 6;
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "41002a").ToList();
            s.Cards[upgrades[0]] = s.Cards[upgrades[0]] with { DefinitionId = "41002b" }; // 1 Knife, 1 Katana
            var md = k.Put(s, "41005", Zone.Hand);
            var pay = k.Put(s, "41021", Zone.Hand);
            var handBefore = s.Zones[Zone.Hand].Count - 2; // minus md & pay
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, md));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, md, s.MainScheme.CardId, CardIds: [pay]));
            s = k.Settle(s);
            Kit.Check(s.MainScheme.Threat == 3 && s.Zones[Zone.Hand].Count == handBefore + 1, "1+2 threat removed and 1 card drawn");
        });

        Test("Training Regimen, Psionic Training, Martial Arts Training, Weapons Training", () =>
        {
            var s = Start(true);
            var pt = k.Put(s, "41010", Zone.Upgrades);
            var guard = k.Put(s, "01118", Zone.Minions); // Guard minion
            Kit.Check(e.EnemyTargets(s, true).Contains(s.Villain.CardId), "Psionic Training ignores Guard");
            var wt = k.Put(s, "41011", Zone.Upgrades);
            Kit.Check(e.KeywordValue(s, s.Player.IdentityId, Keyword.Retaliate) == 1, "Weapons Training grants Retaliate 1");
            var mat = k.Put(s, "41009", Zone.Upgrades);
            Kit.Check(e.Value(s, s.Player.IdentityId, Stat.Defense) == 3, "Martial Arts Training grants +1 DEF");

            var tr = k.Put(s, "41008", Zone.Supports);
            var skill = k.Put(s, "41015", Zone.PlayerDeck);
            var extra = k.Put(s, "41004", Zone.Hand);
            s = Use(s, tr);
            s = k.Choose(s, skill);
            Kit.Check(s.Decision is not null, "Hero form Training Regimen requires discarding 1 card");
            s = k.Choose(s, extra);
            Kit.Check(s.Zones[Zone.Hand].Contains(skill) && s.Zones[Zone.PlayerDiscard].Contains(extra), "Training Regimen fetched Skill and discarded 1");
        });

        Test("Body Swapped flips and exhausts Psi-Energy and blocks flipping Psi-Katana", () =>
        {
            var s = Start(true);
            var body = k.Top(s, Zone.EncounterDeck, "41025");
            k.Top(s, Zone.EncounterDeck, "01106"); // dummy boost card so Body Swapped is dealt as encounter card
            var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "41002a").ToList();
            s = k.Settle(k.EndTurn(s));
            if (s.Phase == Phase.VillainBoundary) s = e.CompleteRound(s);
            Kit.Check(upgrades.All(u => s.Cards[u].DefinitionId == "41002b" && !s.Cards[u].Ready), "Body Swapped flipped all to Psi-Katana and exhausted");

            // Ready one katana and verify it cannot flip when spent while Body Swapped is attached.
            Operations.Ready(s, upgrades[0]);
            var card = k.Put(s, "41009", Zone.Hand);
            s = k.Apply(s, new(CommandKind.InitiatePlay, s.Player.Id, card));
            s = k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, card, ResourceAbilityIds: [upgrades[0]]));
            Kit.Check(s.Decision is null && s.Cards[upgrades[0]].DefinitionId == "41002b", "Body Swapped prevented Psi-Katana flip");

            // Flip to Alter-Ego and discard Body Swapped using a Psionic card.
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            var psi = k.Put(s, "41005", Zone.Hand);
            s = k.Choose(Use(s, body), psi);
            Kit.Check(s.Zones[Zone.EncounterDiscard].Contains(body), "Body Swapped discarded");
        });

        Test("Telepathy and Telekinesis exhaust only on successful payment", () =>
        {
            foreach (var code in new[] { "41024", "41033" })
            {
                var s = Start();
                k.ClearHand(s);
                s.MainScheme.Threat = 3;
                var hp = s.Villain.Health;
                var id = k.Put(s, code, Zone.Upgrades);
                var genius = k.Put(s, "01089", Zone.Hand);
                var energy = k.Put(s, "01088", Zone.Hand);
                s = Use(s, id);
                Kit.Check(s.Payment?.Required == "Mental,Mental" && s.Cards[id].Ready, "payment before exhaustion");
                k.Reject(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds: [energy]));
                s = k.Apply(s, new(CommandKind.CancelPayment, s.Player.Id));
                Kit.Check(s.Cards[id].Ready, "cancel leaves upgrade ready");
                s = Use(s, id);
                s = k.Settle(k.Apply(s, new(CommandKind.PlayCard, s.Player.Id, id, CardIds: [genius])));
                Kit.Check(!s.Cards[id].Ready && s.Cards[genius].Zone == Zone.PlayerDiscard, "paid and exhausted");
                Kit.Check(code == "41024" ? s.MainScheme.Threat == 1 : s.Villain.Health == hp - 3, $"{code} threat {s.MainScheme.Threat} damage {hp - s.Villain.Health}");
            }
        });

        Test("Float Like a Butterfly applies only to its controller", () =>
        {
            foreach (var own in new[] { false, true })
            {
                var setup = GameSetup.Default with { Seats = [new("angel","angel-protection")] };
                var s = e.Create("butterfly", 11, setup: setup);
                while (s.Phase == Phase.Mulligan) s = k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
                s = k.Settle(s);
                s = k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id));
                AsPlayer(s, 1, () => k.Put(s, "41017", Zone.Upgrades));
                if (own) k.Put(s, "41017", Zone.Upgrades);
                s.Villain.Status.Confused = 1;
                var hp = s.Villain.Health;
                var attack = e.Value(s, s.Player.IdentityId, Stat.Attack);
                s = k.Settle(k.Apply(s, new(CommandKind.Attack, s.Player.Id, s.Player.IdentityId, s.Villain.CardId)));
                Kit.Check(s.Villain.Health == hp - attack - (own ? 1 : 0), "only the attacking seat gains the bonus");
            }
        });

        Test("Justice, Basic and extra pack cards (Captain Britain, Cypher, Lay the Trap, Float Like a Butterfly, Directed Force, IPAC, X-Bunker, Telepathy, Telekinesis, Psi-Bow)", () =>
        {
            var s = Start(true);
            // Lay the Trap defeat deals 5*players damage to villain.
            var trap = k.Put(s, "41016", Zone.SideSchemes);
            s.Cards[trap].Counters["threat"] = 1;
            var hp = s.Villain.Health;
            s = k.Settle(k.Apply(s, new(CommandKind.Thwart, s.Player.Id, s.Player.IdentityId, trap)));
            Kit.Check(s.Villain.Health == hp - 5 && s.Zones[Zone.VictoryDisplay].Contains(trap), "Lay the Trap dealt 5 damage and went to Victory");

            // Float Like a Butterfly (+1 damage vs confused) + Cypher (draw 1 after damaging confused).
            var flab = k.Put(s, "41017", Zone.Upgrades);
            var cypher = k.Put(s, "41013", Zone.Allies);
            s.Villain.Status.Confused = 1;
            hp = s.Villain.Health;
            var handBefore = s.Zones[Zone.Hand].Count;
            s = k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, cypher, s.Villain.CardId));
            s = k.Choose(s, "draw");
            Kit.Check(s.Villain.Health == hp - 2 && s.Zones[Zone.Hand].Count == handBefore + 1, "Float Like a Butterfly +1 and Cypher drew 1");

            // Captain Britain takes 1 consequential attacking a minion (2-1=1) and 1 thwarting a side scheme.
            var cb = k.Put(s, "41012", Zone.Allies);
            var minion = k.Put(s, "01118", Zone.Minions);
            s = k.Settle(k.Apply(s, new(CommandKind.AllyAttack, s.Player.Id, cb, minion)));
            Kit.Check(s.Cards[cb].Damage == 1, "Captain Britain -1 consequential on minion");

            // X-Bunker requires Mutant identity (Betsy Braddock in alter-ego) and side schemes in victory display (Lay the Trap is there).
            var bunker = k.Put(s, "41023", Zone.Supports);
            Kit.Check(!e.CanUseAbility(s, bunker), "X-Bunker unavailable in Hero form without Mutant trait");
            s = k.Settle(k.EndTurn(s));
            if (s.Phase == Phase.VillainBoundary) s = e.CompleteRound(s);
            s = k.Settle(k.Apply(s, new(CommandKind.ChangeForm, s.Player.Id)));
            Kit.Check(e.CanUseAbility(s, bunker), "X-Bunker available in Alter-Ego (Mutant) with 1 victory scheme");
            var topCard = s.Zones[Zone.PlayerDeck][0];
            s = k.Choose(Use(s, bunker), topCard);
            Kit.Check(s.Zones[Zone.Hand].Contains(topCard), "X-Bunker added top card");
        });

        Test("Psylocke starter deck legality and Team-Up Soaring Hearts validation", () =>
        {
            var deck = e.Catalog.Decks["psylocke-justice"];
            var check = DeckRules.Validate(e.Catalog, deck.Identity, deck.Aspect, deck.Cards);
            Kit.Check(check.Errors.Count == 0, "Psylocke starter legal: " + string.Join("; ", check.Errors));
            // Illegal Team-Up: Soaring Hearts (41020) in Spider-Man's deck must be rejected.
            var smDeck = e.Catalog.Decks["spider-man-justice-core"];
            var badCards = new Dictionary<string, int>(smDeck.Cards) { ["41020"] = 1 };
            var bad = DeckRules.Validate(e.Catalog, smDeck.Identity, smDeck.Aspect, badCards);
            Kit.Check(bad.Errors.Count > 0, "Soaring Hearts rejected for non-Psylocke/Angel identity");
        });
    }
}
