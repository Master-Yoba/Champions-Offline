using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Wasp;

// Wasp's obligation and nemesis set (Beetle).

// Obligation. You may flip to alter-ego form. Choose: exhaust Nadia Van Dyne → remove this card from the game; or discard
// each card with a printed [mental] resource from your hand and take 1 damage.
[Card("13026")]
internal sealed class RedDreams : ObligationCard
{
    protected override string ConsequenceLabel => "Discard each [mental] card from your hand and take 1 damage";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        foreach (var card in s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Resources.Any(r => r.Symbol == "Mental")).ToArray())
        { Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", "Red Dreams discarded " + e.Definition(s, card).Name + ".", card); }
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
    }
}
// As an additional cost for each hero to make a basic attack, that hero must spend 1 resource of any type.
[Card("13027")]
internal sealed class MothersOrders : CardScript
{
    public override int BasicAttackCost(GameEngine e, GameState s, string id) => s.Zones[Zone.SideSchemes].Contains(id) ? 1 : 0;
    // Checked while its payment is open: the hero must still be able to attack.
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[s.Player.IdentityId].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols, string target)
    {
        Emit(s, "Payment", "Mother's Orders: 1 resource spent for the basic attack.", id);
        if (e.EnemyTargets(s, true).Contains(target)) e.ResumeBasicAttack(s, target);
    }
    public override string? PaidAbilityName(GameEngine e, GameState s, string id) => "Mother's Orders: basic attack";
}
// Guard. Forced Interrupt: when Beetle is defeated, the player who defeated him spends a [physical] resource or shuffles
// Beetle into the encounter deck (FFG ruling 223).
[Card("13028")]
internal sealed class Beetle : CardScript
{
    static List<string> Physical(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.Definition(s, c).Resources.Any(r => r.Symbol is "Physical" or "Wild")).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, id, Detail: "ask")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "ask")
        {
            var options = Physical(e, s).Select(c => (c, "Spend " + e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "spend") })).ToList();
            options.Add(("shuffle", "Shuffle Beetle into the encounter deck", [new(EffectKind.Chosen, id, id, Detail: "shuffle")]));
            e.Pause(s, id, "Beetle is defeated: spend a [physical] resource or shuffle him into the encounter deck.", options); return;
        }
        if (effect.Detail == "spend" && effect.TargetId is { } card && s.Zones[Zone.Hand].Contains(card))
        { Move(s, card, Zone.PlayerDiscard); GameEngine.Script(s, card).OnSpent(e, s, card, id); Emit(s, "Spend", $"Spent {e.Definition(s, card).Name} for Beetle.", card); return; }
        if (effect.Detail == "shuffle") { e.ShuffleEncounterCard(s, id); Emit(s, "Shuffle", "Beetle is shuffled into the encounter deck.", id); }
    }
}
// Attach to Beetle, if able; if you cannot, attach to the villain. The attached character gets +4 hit points.
[Card("13029")]
internal sealed class BeetleArmorMkIV : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => s.Cards[m].DefinitionId == "13028").ToList() is { Count: > 0 } beetles ? beetles : [s.Villain.CardId];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 4 : 0;
}
// When Revealed (Alter-Ego): this card gains surge. When Revealed (Hero): Beetle attacks you with +1 ATK; if no attack is
// made this way, this card gains surge.
[Card("13030")]
internal sealed class BeetleMania : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var beetle = s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == "13028");
        if (s.Player.Form != Form.Hero || beetle is null || s.Cards[beetle].Status.Stunned > 0) { e.Surge(s, id); return; }
        e.Prepend(s, new Effect(EffectKind.Activate, beetle, id, 1, Detail: "attack"));
    }
}
