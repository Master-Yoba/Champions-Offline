using MarvelChampions.Local.Engine;

// Each recommended deck owns one quarter of the encounters. Inject one reveal at
// a time so rare cards are covered even when the games end in the first round.
static class CivilWarReveals
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        foreach (var sc in e.Catalog.Scenarios.Values.Where(x => x.MainSchemeStage1Options != null))
        foreach (var hero in new[] { false, true })
        {
            var setup = GameSetup.Default with { Scenario = sc.Id, Modules = sc.DefaultModules,
                MainSchemeStage1 = sc.MainSchemeStage1Options!.Keys.ElementAt(1), MainSchemeStage2 = sc.MainSchemeStage2Options!.Keys.Last() };
            tests.Add(($"C24.6 isolated reveals {sc.Id} {(hero ? "hero" : "alter ego")}", () =>
            {
                var opening = e.Create("reveal", 56, setup: setup);
                var deck = opening.Zones[Zone.EncounterDeck].Where(c => e.Definition(opening, c).PackCode is "cw" or "synthezoid")
                    .DistinctBy(c => opening.Cards[c].DefinitionId).ToArray();
                // The printed recommendations partition the MC56 and MC57 encounter definitions.
                var (start, end, extra) = sc.Id switch
                {
                    "iron-man-villain" => (56065, 56091, Array.Empty<string>()),
                    "captain-marvel-villain" => (56098, 56120, Array.Empty<string>()),
                    "captain-america-villain" => (56143, 56167, Array.Empty<string>()),
                    "spider-woman-villain" => (56174, 56198, Array.Empty<string>()),
                    "she-hulk-villain" => (57007, 57031, Array.Empty<string>()),
                    "vision-villain" => (57047, 57073, new[] { "57046a" }),
                    _ => throw new Exception("Missing Civil War encounter inventory")
                };
                var expected = Enumerable.Range(start, end - start + 1).Select(n => n.ToString()).Concat(extra).ToHashSet();
                var setupCards = new[] { Zone.Attachments, Zone.SideSchemes }.SelectMany(z => opening.Zones[z]);
                var found = deck.Concat(setupCards).Select(c => opening.Cards[c].DefinitionId).ToHashSet();
                Kit.Check(found.SetEquals(expected), "Encounter inventory mismatch " +
                    string.Join(", ", expected.Except(found).Concat(found.Except(expected))));
                foreach (var card in deck)
                {
                    var d = e.Definition(opening, card);
                    try
                    {
                        var s = e.Restore(e.Checkpoint(opening));
                        Operations.Move(s, card, Zone.Resolving);
                        if (hero) s = k.Settle(k.Apply(s, new(CommandKind.Mulligan, s.Player.Id, CardIds: [])));
                        k.Put(s, "01002", Zone.Allies);
                        k.Put(s, "01006", Zone.Upgrades);
                        s.Queue.Add(new(EffectKind.RevealCard, card));
                        s = k.Apply(s, hero ? new(CommandKind.ChangeForm, s.Player.Id) : new(CommandKind.Mulligan, s.Player.Id, CardIds: []));
                        var checkpoint = e.Checkpoint(s);
                        s = k.Settle(e.Restore(checkpoint));
                        Kit.Check(e.Checkpoint(s) == e.Checkpoint(k.Settle(e.Restore(checkpoint))), "Replay changed the result");
                        Kit.Check(s.Phase == Phase.GameOver || s.Cards[card].Zone != Zone.Resolving && s.Queue.Count == 0,
                            "Unfinished reveal");
                        if (s.Phase == Phase.GameOver) continue;
                        if (d.Type == "side_scheme") Kit.Check(s.Cards[card].Zone == Zone.SideSchemes &&
                            s.Cards[card].Counters.GetValueOrDefault("threat") > 0, "Missing side scheme threat");
                        if (d.Type == "minion") Kit.Check(s.Cards[card].Zone == Zone.Minions &&
                            s.Cards[card].AssignedTo == s.Player.Id, "Minion did not engage");
                        if (d.Type == "attachment" && s.Cards[card].Zone == Zone.Attachments)
                            Kit.Check(s.Cards[card].AttachedTo is {} host && s.Cards.ContainsKey(host), "Missing attachment host");
                    }
                    catch (Exception ex) { throw new Exception($"{d.Id} {d.Name}: {ex.Message}", ex); }
                }
                return Task.CompletedTask;
            }));
        }
    }
}
