using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40070a","40070b","40071a","40071b","40072a","40072b","40073a","40073b",
    "40074a","40074b","40075a","40075b","40076a","40076b",
    "40094","40095","40096","40097","40098","40099","40100")]
internal sealed class Marauder : CardScript
{
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => Captor.Flip(e, s, id) || Siege.Route(e, s, id);
    public override bool SchemesInsteadOfAttacking(GameState s, string id) =>
        s.Zones[Zone.Attachments].Any(c => s.Cards[c].AttachedTo == id && s.Cards[c].DefinitionId is "40105a" or "40105b") &&
        s.Zones[Zone.Minions].Any(m => GameEngine.EngagedWithYou(s,m) && GameEngine.Script(s,m) is Marauder);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }

    static List<string> Highest(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades])
            .Where(c => e.CanLeavePlay(s, c)).GroupBy(c => e.Definition(s, c).Cost)
            .OrderByDescending(g => g.Key).FirstOrDefault()?.ToList() ?? [];

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (s.Activation is not {} a || a.EnemyId != id) return;
        var d = e.Definition(s, id);
        var expert = d.Id.EndsWith('b');
        var harpoon = d.Name == "Harpoon" && d.Type == "villain";
        switch (effect.Detail)
        {
            case "stun": GameEngine.CharacterStatus(s, effect.TargetId!).Stunned = 1; return;
            case "confuse": GameEngine.CharacterStatus(s, effect.TargetId!).Confused = 1; return;
            case "tough": e.EnemyStatus(s, id).Tough = 1; return;
            case "spend":
                var source = effect.TargetId!;
                int paid = 1;
                if (s.Zones[Zone.Hand].Contains(source))
                {
                    paid = e.HandResources(s, source).Where(r => r.Symbol is "Wild" or "Mental").Sum(r => r.Amount);
                    e.SpendOne(s, id, source, "Mental");
                }
                else e.SpendAbilityResource(s, source);
                if (paid < effect.Amount) Mental(e, s, id, effect.Amount - paid);
                return;
            case "pay": Mental(e, s, id, effect.Amount); return;
            case "increase":
                if (harpoon)
                {
                    if (e.TakeEncounter(s, Zone.Boost) is {} boost) a.BoostIds.Add(boost);
                    if (expert) a.Overkill = true;
                }
                else
                {
                    a.Amount += effect.Amount;
                    if (d.Name == "Blockbuster" && expert) a.Overkill = true;
                    if (d.Name == "Riptide" && expert) a.Ranged = a.Piercing = true;
                    if (d.Name == "Harpoon") a.Piercing = true;
                }
                return;
        }
        var options = new List<(string, string, List<Effect>)>();
        int bonus = 2;
        switch (d.Name)
        {
            case "Arclight": case "Vertigo":
                var stun = d.Name == "Vertigo";
                var stat = stun ? Stat.Attack : Stat.Thwart;
                var characters = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).ToList();
                var highest = characters.Max(c => e.Value(s, c, stat));
                foreach (var c in characters)
                {
                    if (expert && e.Value(s, c, stat) != highest || e.HasKeyword(s, c, Keyword.Stalwart)) continue;
                    var status = GameEngine.CharacterStatus(s, c);
                    if ((stun ? status.Stunned : status.Confused) > 0) continue;
                    options.Add((c, (stun ? "Stun " : "Confuse ") + e.TargetName(s, c),
                        [new(EffectKind.Chosen, id, c, Detail: stun ? "stun" : "confuse")]));
                }
                break;
            case "Blockbuster":
                if (e.EnemyStatus(s, id).Tough == 0) options.Add(("tough", "Give Blockbuster tough", [new(EffectKind.Chosen, id, Detail: "tough")]));
                break;
            case "Chimera":
                var n = expert ? 2 : 1;
                if (e.CanPaySymbols(s, Enumerable.Repeat("Mental", n)))
                    options.Add(("pay", $"Spend {n} mental", [new(EffectKind.Chosen, id, Amount: n, Detail: "pay")]));
                break;
            case "Greycrow":
                var cards = Highest(e, s);
                bonus = cards.Count > 0 ? e.Definition(s, cards[0]).Cost : 0;
                if (expert && cards.Count > 0)
                    options.Add(("discard", "Discard all highest-cost cards", cards.Select(c => new Effect(EffectKind.Discard, id, c)).ToList()));
                else foreach (var c in cards) options.Add((c, "Discard " + e.Definition(s, c).Name, [new(EffectKind.Discard, id, c)]));
                break;
            case "Harpoon":
                int damage = expert ? 3 : 2;
                options.Add(("damage", $"Take {damage} indirect damage", [new(EffectKind.IndirectDamage, id, Amount: damage)]));
                break;
            case "Riptide":
                options.Add(("threat", $"Place {(expert ? 3 : 2)} threat on the main scheme and 1 on each side scheme",
                    [new(EffectKind.AddThreat, id, s.MainScheme.CardId, expert ? 3 : 2),
                     .. s.Zones[Zone.SideSchemes].Select(c => new Effect(EffectKind.AddThreat, id, c, 1))]));
                break;
        }
        if (bonus > 0 || options.Count == 0)
            options.Add(("increase", harpoon ? "Give an additional boost card" : $"+{bonus} ATK this attack",
                [new(EffectKind.Chosen, id, Amount: bonus, Detail: "increase")]));
        if (options.Count == 1) e.Prepend(s, [.. options[0].Item3]);
        else e.Pause(s, id, d.Name + " attacks: choose one.", options);
    }

    static void Mental(GameEngine e, GameState s, string id, int remaining)
    {
        var options = e.SingleResourceSources(s, id, "Mental").Select(c => (c.Id, c.Label,
            new List<Effect> { new(EffectKind.Chosen, id, c.Id, remaining, Detail: "spend") })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Chimera: spend mental resources.", options);
    }
}

[Card("40101")]
internal sealed class MutantSlayers : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Quickstrike && s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s, target, "Marauder") ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        s.Cards[id].Counters["threat"] += GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s))
            .Count(c => e.Traits(s, c).Any(t => t is "Mutant" or "X-Factor" or "X-Force" or "X-Men"));
}

[Card("40102")]
internal sealed class BoundByBusiness : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var names = GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s)).Select(c => e.Definition(s, c).Name).ToHashSet();
        if (e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains("Marauder") && !names.Contains(d.Name)) is {} minion)
            e.PutMinionIntoPlay(s, minion);
    }
}
