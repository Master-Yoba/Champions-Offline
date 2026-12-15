using MarvelChampions.Local.Engine.Content.TheHood;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis scenario #3, Master Mold (docs/rules/mutant-genesis-rules.md), with the Sentinels set it requires. Master Mold
// and both main schemes bring SENTINEL minions into play by discarding from the encounter deck; the Magneto ally (the campaign
// card Enemy of My Enemy's back) begins in play under the first player's control.
internal static class SentinelFactory
{
    public const string MagnetoAlly = "32172b";
    public static bool SentinelMinion(CardDefinition d) => d.Type == "minion" && d.Traits.Contains(Sentinels.Trait);
    // "Discard cards from the encounter deck until a SENTINEL minion is discarded, then put it into play engaged with you." It
    // ends at the first encounter deck reset without one (RR Encounter Deck).
    public static void DiscardIntoPlay(GameEngine e, GameState s, string source)
    {
        if (e.DiscardUntil(s, SentinelMinion) is { } minion) e.PutMinionIntoPlay(s, minion);
        else Emit(s, "Search", $"{e.Definition(s, source).Name}: no Sentinel minion is discarded.", source);
    }
    // "Each player discards …, then puts it into play engaged with them", in player order.
    public static void Each(GameEngine e, GameState s, string source) => GameEngine.EachPlayer(s, source, () => DiscardIntoPlay(e, s, source));
    public static int GuardFor(GameState s, string target, Keyword keyword) => keyword == Keyword.Guard && Sentinels.IsMinion(s, target) ? 1 : 0;
}
// Master Mold (I)–(III). Stalwart. Toughness. Forced Interrupt: when Master Mold schemes against you, discard cards from the
// encounter deck until a SENTINEL minion is discarded and put it into play engaged with you. Do not give Master Mold a boost card
// for this activation, whether a minion was found or not (FFG ruling 278). The minion activates as usual in the minion step.
[Card("32109", "32110", "32111")]
internal sealed class MasterMold : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeInitiated && ev.SourceId == id && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
            {
                if (s.Activation is { } a && a.EnemyId == id) { a.SkipBaseBoost = true; a.NoBoostCards = true; }
                SentinelFactory.DiscardIntoPlay(e, s, id);
            });
    }
}
// The Sentinel Factory 1A. Setup: put the Magneto ally into play under the first player's control (also outside the campaign).
[Card("32112a")]
internal sealed class SentinelFactorySetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == SentinelFactory.MagnetoAlly) is not { } magneto) return;
        var first = s.Players[s.FirstPlayer];
        s.Cards[magneto] = s.Cards[magneto] with { ControllerId = first.Id };
        Move(s, magneto, Zone.Allies); s.Cards[magneto].Ready = true; e.EntersPlay(s, magneto);
        Emit(s, "Ally", $"Magneto enters play under {e.DisplayName(s, first.IdentityId)}'s control.", magneto);
    }
}
// The Sentinel Factory 1B. Each SENTINEL minion gains guard. When Revealed: each player discards cards from the encounter deck
// until they discard a SENTINEL minion, then puts it into play engaged with them (at setup too, with Sentinel Mark VIII's Forced
// Response: FFG ruling 281).
[Card("32112b")]
internal sealed class TheSentinelFactory : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => SentinelFactory.GuardFor(s, target, keyword);
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id) => SentinelFactory.Each(e, s, id);
}
// Master Mold's Agenda 2A. When Revealed: shuffle the encounter discard pile into the encounter deck; then each player discards
// until a SENTINEL minion and puts it into play engaged with them.
[Card("32113a")]
internal sealed class MasterMoldsAgendaReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        foreach (var card in s.Zones[Zone.EncounterDiscard].ToArray()) Move(s, card, Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Shuffle", "Master Mold's Agenda: the encounter discard pile is shuffled into the encounter deck.", id);
        SentinelFactory.Each(e, s, id);
    }
}
// Master Mold's Agenda 2B. Each SENTINEL minion gains guard. If this stage is completed, the players lose (the last stage).
[Card("32113b")]
internal sealed class MasterMoldsAgenda : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => SentinelFactory.GuardFor(s, target, keyword);
}
// Magneto (ally; Enemy of My Enemy's back). Victory 1. The first player controls him; he does not count against your ally limit.
// Response: after Magneto attacks and defeats a SENTINEL minion, heal 1 damage from him. Two-sided: defeated, he goes to the
// victory display (FFG ruling 259); leaving play otherwise, he is removed from the game.
[Card(SentinelFactory.MagnetoAlly)]
internal sealed class MagnetoAlly : CardScript
{
    public override bool LeavesPlayRemoved => true;
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == id && !ev.ByIdentity && ev.Amount == 1 && ev.TargetId is { } beaten
            && SentinelFactory.SentinelMinion(e.Definition(s, beaten)) && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Heal, id, id, 1)]);
    }
}
// Sentinel Mark VIII. Forced Response: after this minion engages you, attach the topmost SENTINEL attachment from the encounter
// discard pile to it. Its "attach to" text is ignored (Energy Barrier gives no tough status card: FFG rulings 53, 66).
[Card("32114")]
internal sealed class SentinelMarkVIII : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && GameEngine.EngagedWithYou(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                // The discard pile's top is its last card.
                var found = s.Zones[Zone.EncounterDiscard].LastOrDefault(c => e.Definition(s, c).Type == "attachment" && e.HasTrait(s, c, Sentinels.Trait));
                if (found is null || !s.Zones[Zone.Minions].Contains(id)) { Emit(s, "Search", "Sentinel Mark VIII: no Sentinel attachment is in the discard pile.", id); return; }
                if (s.Cards[found].DefinitionId == ZeroTolerance.EnergyBarrier) s.Cards[found].Counters[SentinelEnergyBarrier.ByEffect] = 1;
                e.AttachEncounterCard(s, found, id);
            });
    }
}
// Unit Upgrade. Attach to a SENTINEL minion; otherwise this card gains surge. Attached minion gets +2 hit points and gains
// retaliate 1 (+1 SCH, +1 ATK printed). [star] Boost: attach this card to a SENTINEL minion.
[Card("32115")]
internal sealed class UnitUpgrade : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [.. s.Zones[Zone.Minions].Where(m => Sentinels.IsMinion(s, m))];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 2 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var minions = AttachmentTargets(e, s, id);
        if (minions.Count == 0) { Emit(s, "Boost", "Unit Upgrade: no Sentinel minion to attach to.", id); return; }
        if (minions.Count == 1) { e.AttachEncounterCard(s, id, minions[0]); return; }
        e.Pause(s, id, "Unit Upgrade: attach to which Sentinel minion?", minions.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m, Detail: "attach") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "attach") { base.HandleEffect(e, s, effect); return; }
        if (effect.TargetId is { } m && Sentinels.IsMinion(s, m) && s.Cards[effect.SourceId].Zone is Zone.Boost or Zone.Resolving) e.AttachEncounterCard(s, effect.SourceId, m);
    }
}
// Stun Beam. Attach to a SENTINEL minion without Stun Beam attached; otherwise this card gains surge (+1 ATK printed). [star]
// Forced Response: after attached minion attacks and damages a character, stun that character.
[Card("32116")]
internal sealed class StunBeam : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        [.. s.Zones[Zone.Minions].Where(m => Sentinels.IsMinion(s, m) && !s.Zones[Zone.Attachments].Any(a => a != id && s.Cards[a].AttachedTo == m && s.Cards[a].DefinitionId == "32116"))];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && s.Zones[Zone.Attachments].Contains(id) && ev.SourceId == s.Cards[id].AttachedTo && ev.Amount > 0 && ev.TargetId is { } hit && Friendly.InPlay(s, hit))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (!Friendly.InPlay(s, hit)) return;
                GameEngine.CharacterStatus(s, hit).Stunned = 1; Emit(s, "Status", "Stun Beam stuns " + e.TargetName(s, hit) + ".", id, hit);
            });
    }
}
// Master Mold's Children. When Revealed (Alter-Ego): each minion engaged with you schemes; if you are not engaged with a minion,
// Master Mold schemes. When Revealed (Hero): each minion engaged with you attacks you; if none, Master Mold attacks you.
[Card("32117")]
internal sealed class MasterMoldsChildren : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var how = s.Player.Form == Form.Hero ? "attack" : "scheme";
        var engaged = s.Zones[Zone.Minions].Where(m => GameEngine.EngagedWithYou(s, m)).ToList();
        if (engaged.Count == 0) { e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: how)); return; }
        e.Prepend(s, [.. engaged.Select(m => new Effect(EffectKind.Activate, m, id, Detail: how))]);
    }
}
// Shields Up. When Revealed: give each SENTINEL minion engaged with you a tough status card; otherwise this card gains surge.
// [star] Boost: give the villain a tough status card.
[Card("32118")]
internal sealed class ShieldsUp : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var sentinels = s.Zones[Zone.Minions].Where(m => Sentinels.IsMinion(s, m) && GameEngine.EngagedWithYou(s, m)).ToList();
        if (sentinels.Count == 0) { e.Surge(s, id); return; }
        foreach (var m in sentinels) e.GiveTough(s, m);
        Emit(s, "WhenRevealed", "Shields Up: each Sentinel minion engaged with you is tough.", id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (e.GiveTough(s, s.Villain.CardId)) Emit(s, "Boost", "Shields Up: the villain is tough.", id);
    }
}
// Intruder Alert! When Defeated: the player who defeated this scheme discards cards from the encounter deck until they discard a
// SENTINEL minion, then puts it into play engaged with them.
[Card("32119")]
internal sealed class IntruderAlert : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => SentinelFactory.DiscardIntoPlay(e, s, id));
    }
}
// Insert Virus Program. Hinder 2 per player. Victory 1. When Defeated: deal 2 damage to each SENTINEL enemy (Master Mold too).
[Card("32120")]
internal sealed class InsertVirusProgram : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                var targets = e.EnemyTargets(s).Where(t => e.HasTrait(s, t, Sentinels.Trait) || Sentinels.IsMinion(s, t)).ToList();
                Emit(s, "WhenDefeated", $"Insert Virus Program: 2 damage to each Sentinel enemy ({targets.Count}).", id);
                e.Prepend(s, [.. targets.Select(t => new Effect(EffectKind.Damage, id, t, 2))]);
            });
    }
}
