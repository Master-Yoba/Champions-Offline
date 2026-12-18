using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40024")]
internal sealed class Deadpool : CardScript
{
    public override bool ReplaceConsequentialDefeat(GameEngine e, GameState s, string id)
    {
        e.Heal(s, id, 3);
        e.PlaceAccelerationToken(s);
        return s.Cards[id].Damage < e.HitPoints(s, id);
    }
}

[Card("40025")]
internal sealed class Deathlok : CardScript
{
    static IEnumerable<string> Upgrades(GameEngine e, GameState s, string id) =>
        GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.PlayerDiscard])
            .Where(c => e.Definition(s, c) is {Type:"upgrade", Cost: <= 1} && e.CanPutPermanent(s, c) && e.PlayTargets(s, c).Contains(id));

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Player.Form == Form.Hero && Upgrades(e, s, id).Any())
            yield return new(id, AbilityType.Response, Offer: ("Use Deathlok?", "attach", "Attach an upgrade from a discard pile"),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.TargetId is {} card)
        {
            e.PutPlayerCard(s, card, id);
            e.GiveControl(s, card, s.Player.Id);
            return;
        }
        var options = Upgrades(e, s, id).Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Deathlok: choose an upgrade.", options);
    }
}

[Card("40026","44031")]
internal sealed class Frenemies : CardScript
{
    static string? Character(GameEngine e, GameState s, string name) =>
        GameEngine.FriendlyCharacters(s).FirstOrDefault(c => e.Definition(s, c).Name == name);

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        Character(e, s, "Cable") != null && Character(e, s, "Deadpool") != null &&
        (s.Player.Status.Confused > 0 || e.SchemeTargets(s, id).Count > 0);
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Confused(s, id)) return;
        foreach (var name in new[] { "Cable", "Deadpool" })
            if (Character(e, s, name) is {} c)
                s.Queue.AddRange(GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, id, c, 1)));
        s.Queue.Add(new(EffectKind.Chosen, id, target, Detail: "first"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "first")
        {
            var schemes = e.SchemeTargets(s, id);
            if (schemes.Count == 0) return;
            List<Effect> Remove(string scheme) => [new(EffectKind.RemoveThreat, id, scheme, 3), new(EffectKind.Chosen, id, scheme)];
            if (effect.TargetId is {} target && schemes.Contains(target)) e.Prepend(s, [.. Remove(target)]);
            else if (schemes.Count == 1) e.Prepend(s, [.. Remove(schemes[0])]);
            else e.Pause(s, id, "Frenemies: choose the first scheme.", schemes.Select(c => (c, e.TargetName(s, c), Remove(c))).ToList());
            return;
        }
        var options = e.SchemeTargets(s, id).Where(c => c != effect.TargetId)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.RemoveThreat, id, c, 3) })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Frenemies: remove threat from a different scheme.", options);
    }
}

[Card("40028", "41021")]
internal sealed class PowerOfTheMind : CardScript
{
    public override int ResourceMultiplier(GameEngine e, GameState s, string id, string payingFor) =>
        e.HasTrait(s, payingFor, "Psionic") ? 2 : 1;
}

// An upgrade in play attacks an enemy without acquiring an attachment target when played.
internal static class UpgradeAttack
{
    internal static void Attack(GameEngine e, GameState s, string id, string target, int damage)
    {
        e.OpenAfterWindow(s, WindowKind.AbilityAttack, id, target, amount: damage);
        if (s.Window is null) e.Prepend(s, new Effect(EffectKind.Damage, id, target, damage, Detail: "attack"));
    }
    internal static void Resolve(GameEngine e, GameState s, string id, int damage)
    {
        if (Wasp.Sting.Stunned(s, id)) return;
        var targets = e.EnemyTargets(s, true);
        if (targets.Count == 0) return;
        if (targets.Count == 1) Attack(e, s, id, targets[0], damage);
        else e.Pause(s, id, e.TargetName(s, id) + ": choose a target.", targets.Select(target =>
            (target, e.TargetName(s, target), new List<Effect> { new(EffectKind.Chosen, id, target, damage, Detail: "ability-attack") })).ToList());
    }
}

[Card("40029")]
internal sealed class Psimitar : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardPlayed && ev.SourceId is {} card && card != id &&
            s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Cards[card].OwnerId == s.Player.Id &&
            e.HasTrait(s, card, "Psionic") && (e.EnemyTargets(s, true).Count > 0 || s.Player.Status.Stunned > 0))
            yield return new(id, AbilityType.Response, Offer: ("Exhaust Psimitar?", "attack", "Deal 2 damage to an enemy"),
                Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ability-attack") { UpgradeAttack.Attack(e, s, effect.SourceId, effect.TargetId!, effect.Amount); return; }
        Exhaust(s, effect.SourceId);
        UpgradeAttack.Resolve(e, s, effect.SourceId, 2);
    }
}

// The deck-building ally is a distinct card from the scenario ally in the Hope Summers set.
[Card("40204")]
internal sealed class HopeSummersBasic : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == target && s.Zones[Zone.Allies].Contains(source) ? e.Traits(s, s.Player.IdentityId) : [];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && ev.Amount == 1)
            yield return new(id, AbilityType.Response, Offer: ("Use Hope Summers?", "search", "Search for a Superpower"),
                Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "search")
            Venom.Symbiote.Search(e, s, effect.SourceId, c => e.HasTrait(s, c, "Superpower"), "Hope Summers: choose a Superpower.");
        else Venom.Symbiote.Found(e, s, effect);
    }
}
