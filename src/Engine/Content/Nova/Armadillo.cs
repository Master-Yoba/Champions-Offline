using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nova;

// Armadillo, the modular set of the Nova hero pack (C13.1): a minion that can have any number of tough status cards (the
// rulesheet's stacking rule: one is discarded to prevent each damage), and the cards that give them.
internal static class Dillo
{
    public const string Code = "28029";
    public static string? InPlay(GameState s) => s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Code);
}
// Armored Assault. Each enemy with a tough status card gets +3 ATK.
[Card("28028")]
internal sealed class ArmoredAssault : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.SideSchemes].Contains(source) && e.EnemyTargets(s).Contains(target) && e.EnemyStatus(s, target).Tough > 0 ? 3 : 0;
}
// Armadillo. Toughness (printed). Armadillo can have any number of tough status cards. [star] Forced Response: after
// Armadillo activates against you, give him a tough status card.
[Card(Dillo.Code)]
internal sealed class Armadillo : CardScript
{
    public override bool StacksTough => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (s.Zones[Zone.Minions].Contains(id) && e.GiveTough(s, id)) Emit(s, "Status", $"Armadillo gets a tough status card ({s.Cards[id].Status.Tough}).", id);
            });
    }
}
// Rollin', Rollin' (+2 ATK, printed). Attach to Armadillo. If he is not in play, search the encounter deck and discard pile
// for him, put him into play engaged with you and attach this card to him (shuffle). [star] While Armadillo has a tough
// status card, characters cannot defend against his attacks.
[Card("28030")]
internal sealed class RollinRollin : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => Dillo.InPlay(s) is { } armadillo ? [armadillo] : [];
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Dillo.InPlay(s) is { } armadillo) { e.AttachEncounterCard(s, id, armadillo); return; }
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Dillo.Code);
        if (found is not null)
        {
            e.PutMinionIntoPlay(s, found);
            if (s.Zones[Zone.Minions].Contains(found)) e.AttachEncounterCard(s, id, found);
        }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
    public override bool PreventsDefenseOf(GameEngine e, GameState s, string id) =>
        s.Cards[id].AttachedTo is { } armadillo && s.Zones[Zone.Minions].Contains(armadillo) && s.Cards[armadillo].Status.Tough > 0;
}
// Tough and Tumble. When Revealed (Alter-Ego): each enemy with a tough status card schemes. When Revealed (Hero): each enemy
// with a tough status card attacks you. Either way, if no enemy activated, this card gains surge.
[Card("28031")]
internal sealed class ToughAndTumble : CardScript
{
    const string Activated = "internal:activated";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var tough = e.EnemyTargets(s).Where(t => e.EnemyStatus(s, t).Tough > 0).ToList();
        if (tough.Count == 0) { e.Surge(s, id); return; }
        var how = s.Player.Form == Form.Hero ? "attack" : "scheme";
        s.Cards[id].Counters.Remove(Activated);
        e.Prepend(s, [.. tough.Select(t => new Effect(EffectKind.Activate, t, id, Detail: how)), new Effect(EffectKind.Chosen, id, Detail: "check")]);
    }
    // A stunned or confused enemy's activation is replaced by discarding the status card: it did not activate.
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) => s.Cards[id].Counters[Activated] = 1;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "check") return;
        if (!s.Cards[effect.SourceId].Counters.Remove(Activated)) e.Surge(s, effect.SourceId);
    }
}
// Tough It Out. When Revealed: give Armadillo and the villain each a tough status card. If 1 or fewer were given this way,
// this card gains surge.
[Card("28032")]
internal sealed class ToughItOut : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var given = 0;
        if (Dillo.InPlay(s) is { } armadillo && e.GiveTough(s, armadillo)) { given++; Emit(s, "Status", $"Tough It Out: Armadillo gets a tough status card ({s.Cards[armadillo].Status.Tough}).", id, armadillo); }
        if (e.GiveTough(s, s.Villain.CardId)) { given++; Emit(s, "Status", $"Tough It Out: {e.DisplayName(s, s.Villain.CardId)} gets a tough status card.", id, s.Villain.CardId); }
        if (given <= 1) e.Surge(s, id);
    }
}
