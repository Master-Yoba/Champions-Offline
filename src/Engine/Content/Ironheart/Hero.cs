using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Ironheart;

// Ironheart / Riri Williams (C13.2): a progressing identity of three versions. Version 1 begins the game; Level Up! removes 6
// progress counters to swap in the next version, the same identity card taking the new faces (PlayerState.Version), so
// damage, counters, status cards and attachments stay on it (rulesheet).
internal static class Riri
{
    public const string Counter = "progress", Set = "ironheart";
    public const string Hero1 = "29001a", Alter1 = "29001b", Hero2 = "29002a", Alter2 = "29002b", Hero3 = "29003a", Alter3 = "29003b";
    // Ironheart's [[version]] number (1 to 3).
    public static int Version(GameState s) => s.Player.Version + 1;
    public static int Progress(GameState s) => s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault(Counter);
    public static void Place(GameState s, int amount, string source)
    {
        var id = s.Player.IdentityId;
        s.Cards[id].Counters[Counter] = Progress(s) + amount;
        Emit(s, "Counter", $"{amount} progress counter(s) placed on {GameEngine.Printed(s.Cards[id].DefinitionId)?.Name} ({Progress(s)}).", source, id, amount);
    }
    public static bool Remove(GameState s, int amount)
    {
        if (Progress(s) < amount) return false;
        s.Cards[s.Player.IdentityId].Counters[Counter] = Progress(s) - amount; return true;
    }
}
// Level Up! (Versions 1 and 2) — Action: remove 6 progress counters from Ironheart → ready her (Version 2: and give her a
// tough status card) and swap her with the next version.
internal abstract class LevelUp : CardScript
{
    protected virtual bool Tough => false;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => id == s.Player.IdentityId && s.Player.Form == Form.Hero && Riri.Progress(s) >= 6;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => $"Level Up!: remove 6 progress counters, become Version {Riri.Version(s) + 1}";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (!Riri.Remove(s, 6)) return;
        if (CanReady(s, id)) Ready(s, id);
        if (Tough) s.Player.Status.Tough = Math.Max(1, s.Player.Status.Tough);
        s.Player.Version++;
        s.Cards[id] = s.Cards[id] with { DefinitionId = e.Identity(s).FaceFor(s.Player.Form) };
        e.RefreshPlayerHitPoints(s);
        Emit(s, "Identity", $"Level Up!: Ironheart becomes Version {Riri.Version(s)}.", id);
    }
}
[Card(Riri.Hero1)] internal sealed class IronheartV1 : LevelUp;
[Card(Riri.Hero2)] internal sealed class IronheartV2 : LevelUp { protected override bool Tough => true; }
// Version 3. Maximum Efficiency — Hero Action: remove 1 progress counter from Ironheart → deal 2 damage to an enemy. No
// limit: once for each counter (FFG ruling 182).
[Card(Riri.Hero3)]
internal sealed class IronheartV3 : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => id == s.Player.IdentityId && s.Player.Form == Form.Hero && Riri.Progress(s) >= 1 && e.EnemyTargets(s).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Maximum Efficiency: remove a progress counter, deal 2 damage";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (Riri.Remove(s, 1)) e.QueueTarget(s, id, EffectKind.Damage, 2, "damage");
    }
}
// Child Prodigy — Action: spend [a cost] → place 1 progress counter on Riri Williams. (Limit once per round.) Version 1: a
// [mental]; Version 2: a [mental] or 2 resources of any type; Version 3: 1 resource of any type. The limit is the instance's:
// changing to alter-ego form again, as a new version or the same one, gives a new instance (FFG ruling 19, June 9, 2022).
internal abstract class ChildProdigy : CardScript
{
    protected abstract int Cost(GameEngine e, GameState s);
    protected abstract string? Symbol(GameEngine e, GameState s);
    static string Limit(GameState s) => "child-prodigy:" + s.Player.Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.FormChanged && id == s.Player.IdentityId && s.Player.Form == Form.AlterEgo && s.RoundUses.ContainsKey(Limit(s)))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => s.RoundUses.Remove(Limit(s)));
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && (Symbol(e, s) is { } symbol ? e.SingleResourceSources(s, id, symbol).Count > 0 : e.CanAfford(s, id, Cost(e, s)));
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => Cost(e, s);
    public override string? AbilityRequiredSymbolFor(GameEngine e, GameState s, string id) => Symbol(e, s);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && s.Player.Form == Form.AlterEgo && s.RoundUses.GetValueOrDefault(Limit(s)) == 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        UseLimit(s.RoundUses, Limit(s));
        Riri.Place(s, 1, id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Child Prodigy: place 1 progress counter";
}
[Card(Riri.Alter1)] internal sealed class RiriV1 : ChildProdigy { protected override int Cost(GameEngine e, GameState s) => 1; protected override string? Symbol(GameEngine e, GameState s) => "Mental"; }
// Version 2: a [mental] when she can spend one, else 2 resources of any type.
[Card(Riri.Alter2)]
internal sealed class RiriV2 : ChildProdigy
{
    static bool Mental(GameEngine e, GameState s) => e.SingleResourceSources(s, s.Player.IdentityId, "Mental").Count > 0;
    protected override int Cost(GameEngine e, GameState s) => Mental(e, s) ? 1 : 2;
    protected override string? Symbol(GameEngine e, GameState s) => Mental(e, s) ? "Mental" : null;
}
[Card(Riri.Alter3)] internal sealed class RiriV3 : ChildProdigy { protected override int Cost(GameEngine e, GameState s) => 1; protected override string? Symbol(GameEngine e, GameState s) => null; }

// Brawn (Amadeus Cho). While Brawn is exhausted, he gains "Resource: generate a [mental] resource. (Limit once per phase.)"
[Card("29004")]
internal sealed class Brawn : CardScript
{
    static string Limit(GameState s, string id) => $"brawn:{id}:{s.Phase}";
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        !s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && s.RoundUses.GetValueOrDefault(Limit(s, id)) == 0 ? ["Mental"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => UseLimit(s.RoundUses, Limit(s, id));
    public override CardPresentation Presentation => new(ResourceAbility: new("Mental", "Generate a mental resource (while Brawn is exhausted; once per phase).", "Requires an exhausted Brawn."));
}
// Fly Over (thwart). Hero Action: remove 3 threat from a scheme and place 1 progress counter on Ironheart (2 instead if this
// thwart removes the last threat from that scheme).
[Card("29005")]
internal sealed class FlyOver : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        var schemes = e.SchemeTargets(s, id);
        if (schemes.Count == 0) { Riri.Place(s, 1, id); return; }
        e.Pause(s, id, "Fly Over: remove 3 threat from a scheme.", schemes.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.RemoveThreat, id, c, 3), new(EffectKind.Chosen, id, c, Detail: "progress") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var scheme = effect.TargetId!;
        var cleared = GameEngine.MainSchemeOf(s, scheme) is { } main ? main.Threat == 0 : !s.Zones[Zone.SideSchemes].Contains(scheme) || s.Cards[scheme].Counters.GetValueOrDefault("threat") == 0;
        Riri.Place(s, cleared ? 2 : 1, effect.SourceId);
    }
}
// Photon Beam (attack). Hero Action: deal 4 damage to an enemy and place 1 progress counter on Ironheart (2 instead if this
// attack defeats that enemy).
[Card("29006")]
internal sealed class PhotonBeam : CardScript
{
    const string Defeated = "defeated:";
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is null) { e.Pause(s, id, "Photon Beam: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "hit") })).ToList()); return; }
        Hit(e, s, id, target);
    }
    static void Hit(GameEngine e, GameState s, string id, string target) =>
        e.Prepend(s, new Effect(EffectKind.Damage, id, target, 4, Detail: "attack"), new Effect(EffectKind.Chosen, id, target, Detail: Defeated + s.Cards[target].DefinitionId));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "hit" && e.EnemyTargets(s, true).Contains(effect.TargetId!)) { Hit(e, s, effect.SourceId, effect.TargetId!); return; }
        if (effect.Detail?.StartsWith(Defeated, StringComparison.Ordinal) != true) return;
        var target = effect.TargetId!;
        var defeated = !(e.EnemyTargets(s).Contains(target) && s.Cards[target].DefinitionId == effect.Detail[Defeated.Length..]);
        Riri.Place(s, defeated ? 2 : 1, effect.SourceId);
    }
}
// New and Improved. Hero Action: choose X different options, where X is Ironheart's version number: search your deck for an
// Ironheart card and add it to your hand (shuffle); give Ironheart a tough status card; ready Ironheart.
[Card("29007")]
internal sealed class NewAndImproved : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Offer(e, s, id, Riri.Version(s), []);
    static void Offer(GameEngine e, GameState s, string id, int left, List<string> done)
    {
        var options = new[] { ("search", "Search your deck for an Ironheart card"), ("tough", "Give Ironheart a tough status card"), ("ready", "Ready Ironheart") }
            .Where(o => !done.Contains(o.Item1)).ToList();
        if (left <= 0 || options.Count == 0) return;
        if (options.Count <= left) { foreach (var o in options) e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: o.Item1)); return; }
        e.Pause(s, id, $"New and Improved: choose {left} more option(s).", options.Select(o => (o.Item1, o.Item2,
            new List<Effect> { new(EffectKind.Chosen, id, Detail: o.Item1), new(EffectKind.Chosen, id, Amount: left - 1, Detail: "next:" + string.Join(",", done.Append(o.Item1))) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "search":
                var cards = s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s, c) is { SetCode: Riri.Set, Aspect: "hero" }).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
                if (cards.Count > 0)
                    e.Pause(s, id, "New and Improved: add an Ironheart card to your hand.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
                else Shuffle(s, Zone.PlayerDeck, e.Rng);
                break;
            case "take":
                if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.Hand); Emit(s, "Search", $"New and Improved adds {e.Definition(s, effect.TargetId!).Name} to your hand.", id, effect.TargetId); }
                Shuffle(s, Zone.PlayerDeck, e.Rng);
                break;
            case "tough": s.Player.Status.Tough = Math.Max(1, s.Player.Status.Tough); Emit(s, "Status", "New and Improved: Ironheart is tough.", id); break;
            case "ready": if (CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId); Emit(s, "Ready", "New and Improved readies Ironheart.", id); break;
            default:
                if (effect.Detail?.StartsWith("next:", StringComparison.Ordinal) == true) Offer(e, s, id, effect.Amount, [.. effect.Detail[5..].Split(',')]);
                break;
        }
    }
}
// Sector Scan. Reduce its cost by Ironheart's version number. Hero Action: until the end of the round, you may look at the
// top card of the encounter deck at any time (the client shows it).
[Card("29008")]
internal sealed class SectorScan : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => -Riri.Version(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, GameEngine.PeekEncounterThisRound + s.Player.Id);
        Emit(s, "Lasting", "Sector Scan: until the end of the round, you may look at the top card of the encounter deck.", id);
    }
}
// Stroke of Genius. Response: after you spend this card, place 1 progress counter on your identity and draw 1 card.
[Card("29009")]
internal sealed class StrokeOfGenius : CardScript
{
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        Riri.Place(s, 1, id); e.DrawCards(s, 1);
    }
}
// Ronnie Williams. Alter-Ego Action: exhaust Ronnie Williams → choose: heal 2 damage from Riri Williams, or place 1 progress
// counter on her.
[Card("29010")]
internal sealed class RonnieWilliams : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Heal 2 or place a progress counter";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = new List<(string, string, List<Effect>)> { ("progress", "Place 1 progress counter on Riri Williams", [new(EffectKind.Chosen, id, Detail: "progress")]) };
        if (s.Player.Health < s.Player.MaxHealth) options.Insert(0, ("heal", "Heal 2 damage from Riri Williams", [new(EffectKind.Heal, id, s.Player.IdentityId, 2)]));
        e.Pause(s, id, "Ronnie Williams: choose.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "progress") Riri.Place(s, 1, effect.SourceId); }
}
// Tony Stark A.I. Action: exhaust Tony Stark A.I. → look at the top 2 cards of your deck. Add 1 to your hand and discard the
// other.
[Card("29011")]
internal sealed class TonyStarkAI : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Zones[Zone.PlayerDeck].Count + s.Zones[Zone.PlayerDiscard].Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Look at the top 2 cards: keep 1, discard 1";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var top = s.Zones[Zone.PlayerDeck].Take(2).ToList();
        if (top.Count == 0) return;
        e.Pause(s, id, "Tony Stark A.I.: add 1 to your hand; the other is discarded.", top.Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "keep", Cards: top) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var c in effect.Cards ?? [])
        {
            if (!s.Zones[Zone.PlayerDeck].Contains(c)) continue;
            if (c == effect.TargetId) { Move(s, c, Zone.Hand); Emit(s, "Draw", $"Tony Stark A.I.: {e.Definition(s, c).Name} to your hand.", effect.SourceId, c); }
            else { Move(s, c, Zone.PlayerDiscard); Emit(s, "Discard", $"Tony Stark A.I.: {e.Definition(s, c).Name} discarded.", effect.SourceId, c); }
        }
    }
}
// Photon Blasters and Propulsion Jets: you get +2 hit points. Hero Action: exhaust → deal damage to an enemy (Photon
// Blasters) or remove threat from a scheme (Propulsion Jets) equal to Ironheart's version number.
internal abstract class VersionUpgrade : CardScript
{
    protected abstract bool Damage { get; }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) && Controls(s, source) ? 2 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready && (Damage ? e.EnemyTargets(s).Count > 0 : e.SchemeTargets(s, id).Count > 0);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => Damage ? $"Deal {Riri.Version(s)} damage" : $"Remove {Riri.Version(s)} threat";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.QueueTarget(s, id, Damage ? EffectKind.Damage : EffectKind.RemoveThreat, Riri.Version(s), Damage ? "damage" : "scheme");
}
[Card("29012")] internal sealed class PhotonBlasters : VersionUpgrade { protected override bool Damage => true; }
[Card("29013")] internal sealed class PropulsionJets : VersionUpgrade { protected override bool Damage => false; }
// A Minor Setback. Give to the Riri Williams player. Remove 1 progress counter from your identity, then discard this card. If
// none was removed, deal yourself 1 facedown encounter card, then shuffle this card into the encounter deck.
[Card("29028")]
internal sealed class AMinorSetback : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Riri.Remove(s, 1)) { Emit(s, "Obligation", "A Minor Setback: 1 progress counter removed.", id); return; }
        Emit(s, "Obligation", "A Minor Setback: no progress counter to remove; a facedown encounter card is dealt and it is shuffled back.", id);
        e.DealEncounter(s);
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "shuffle"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "shuffle") return;
        var id = effect.SourceId;
        if (s.Cards[id].Zone is Zone.EncounterDiscard or Zone.Resolving) { Move(s, id, Zone.EncounterDeck); e.ShuffleEncounterPile(s, s.Villain.Pile!); }
    }
}
