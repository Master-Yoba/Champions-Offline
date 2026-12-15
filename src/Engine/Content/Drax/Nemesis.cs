using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Drax;

// Drax's obligation and nemesis set (MC19). Yotat the Destroyer's guard and retaliate are keywords.

// Obligation. You may flip to alter-ego form. Choose: exhaust your alter-ego → remove Memories of Another Life from the
// game; or you are stunned (if you already are, this card gains surge), then discard this.
[Card("19025")]
internal sealed class MemoriesOfAnotherLife : ObligationCard
{
    protected override string ConsequenceLabel => "You are stunned";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) e.Surge(s, id);
        s.Player.Status.Stunned = 1; Emit(s, "Status", "Memories of Another Life: you are stunned.", id);
    }
}
// Each enemy gets +2 ATK.
[Card("19026")]
internal sealed class CullTheWeak : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.SideSchemes].Contains(source) && (GameEngine.IsVillain(s, target) || s.Zones[Zone.Minions].Contains(target)) ? 2 : 0;
}
// Surge. Attach to the enemy with the highest ATK (+2 ATK, printed). Forced Response: after Drax deals 4 or more damage to
// attached enemy with a single attack (his basic attack or an attack event), discard this card.
[Card("19028")]
internal sealed class ChallengeAccepted : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var enemies = e.EnemyTargets(s);
        if (enemies.Count == 0) return [];
        var top = enemies.Max(t => e.Value(s, t, Stat.Attack));
        return enemies.Where(t => e.Value(s, t, Stat.Attack) == top).ToList();
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // "Deals 4 or more damage": damage dealt, whatever the enemy takes (Q3.4 b).
        if (ev.Kind != EventKind.EnemyDealtDamage || !ev.Attack || ev.Amount < 4 || ev.TargetId != s.Cards[id].AttachedTo || !Destroyer.IsDrax(s)
            || ev.SourceId is not { } source || s.Cards[source].Zone == Zone.Allies) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => { if (s.Zones[Zone.Attachments].Contains(id)) e.Discard(s, id); });
    }
}
// When Revealed (Alter-Ego): this card gains surge. When Revealed (Hero): Yotat the Destroyer attacks you with +1 ATK. If no
// attack was made this way (he is not in play, or stunned), the villain attacks you.
[Card("19029")]
internal sealed class IWillDestroyYou : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) { e.Surge(s, id); return; }
        var yotat = s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Destroyer.Yotat);
        if (yotat is not null && s.Cards[yotat].Status.Stunned == 0) { e.Prepend(s, new Effect(EffectKind.Activate, yotat, id, 1, Detail: "attack")); return; }
        if (yotat is not null) { s.Cards[yotat].Status.Stunned--; Emit(s, "Status", "Yotat the Destroyer is stunned: no attack.", yotat); }
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
}
